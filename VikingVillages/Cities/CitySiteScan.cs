using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_scancities console command - measures the whole world on a grid for spots a city's ground fits on the
	/// way the world's cities are picked (see CitySiteSearch and CitySites.Measure), a few milliseconds a frame, then
	/// writes to the console and the log what turned the spots down, how many fit, how many would fit with the ground
	/// around the walls and past the farms allowed to stand nearer or farther from the city's height, where the world's
	/// cities would go, and the flattest spots to go and look at
	/// </summary>
	internal static class CitySiteScan
	{
		/// <summary>
		/// The command's name
		/// </summary>
		internal const string Command = "vv_scancities";

		/// <summary>
		/// How far apart the spots looked at are, unless the command says, and the closest it can say, in meters
		/// </summary>
		private const float DefaultStep = CitySites.SearchStep;
		private const float LeastStep = 20f;

		/// <summary>
		/// The limits the report also counts fits for - how far the ground around a city's walls, and past its farms'
		/// sides, may stand from its height, in meters - less than, as much as and more than cities allow
		/// </summary>
		internal static readonly float[] BankLimits = { CitySites.BankRise - 4f, CitySites.BankRise, CitySites.BankRise + 4f };
		internal static readonly float[] FarmLimits = { CitySites.FarmRise - 4f, CitySites.FarmRise, CitySites.FarmRise + 4f };

		/// <summary>
		/// How many of the flattest spots the report lists
		/// </summary>
		private const int BestShown = 10;

		/// <summary>
		/// The console the command was given in, the working out of how large a city may be and then the search, while each
		/// runs, and when the next progress line is due
		/// </summary>
		private static Terminal context;
		private static CitySizing sizing;
		private static CitySiteSearch search;
		private static float step;
		private static int nextProgress;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[step] - looks over the whole world for spots a city fits on, the way the world's cities are picked, every " + DefaultStep + " meters or as far apart as the step says, and says what turned the rest down, how many would fit with the ground around the walls and past the farms allowed to stand nearer or farther from the city's height, where the world's cities would go and the flattest spots found", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command, starting the scan, or saying how far along one is
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (sizing != null)
			{
				args.Context.AddString("Still working out how much room the added buildings need");
				return;
			}
			if (search != null)
			{
				args.Context.AddString("Still scanning - " + search.Measured + " of " + search.Count + " spots looked at");
				return;
			}
			step = DefaultStep;
			if (args.Length > 1 && (!float.TryParse(args[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out step) || step < LeastStep))
			{
				args.Context.AddString("The step has to be a number of meters, at least " + LeastStep);
				return;
			}
			context = args.Context;
			sizing = new CitySizing(CityKind.Plains, CitySites.CityCount);
			if (!sizing.Done)
			{
				Say("Working out how much room the buildings other mods and content packs add need");
			}
		}

		/// <summary>
		/// Starts measuring the spots, once how large a city may be has been worked out
		/// </summary>
		private static void StartSearch()
		{
			search = new CitySiteSearch(step, sizing.Result());
			sizing = null;
			nextProgress = 1;
			Say("Scanning " + search.Count + " spots " + step + " meters apart across the world for cities" + ((search.Size.Room > 0) ? " up to " + search.Size.Room + " meters larger each way than usual, for the buildings other mods and content packs add" : "") + " - a few seconds to a minute or two");
		}

		/// <summary>
		/// Measures the next spots for CitySites.FrameBudget milliseconds, writing the report once they're all measured -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (search == null && sizing == null)
			{
				return;
			}
			if (WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				sizing = null;
				search = null;
				return;
			}
			if (sizing != null)
			{
				if (sizing.Done)
				{
					StartSearch();
				}
				return;
			}
			bool finished = search.Step(CitySites.FrameBudget);
			if (!finished && search.Measured * 10 >= nextProgress * search.Count)
			{
				Say("Scanned " + (nextProgress * 10) + "%");
				nextProgress++;
			}
			if (finished)
			{
				Report();
				search = null;
			}
		}

		/// <summary>
		/// Writes what the scan found
		/// </summary>
		private static void Report()
		{
			Say("Scanned " + search.Count + " spots " + step + " meters apart in " + StepTimer.Format(search.Ticks * 1000.0 / Stopwatch.Frequency));
			List<KeyValuePair<string, int>> reasons = new List<KeyValuePair<string, int>>(search.TurnedDown);
			reasons.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => b.Value.CompareTo(a.Value));
			foreach (KeyValuePair<string, int> reason in reasons)
			{
				Say("  " + reason.Value + " turned down: " + reason.Key);
			}
			List<KeyValuePair<string, int>> flaws = new List<KeyValuePair<string, int>>(search.Flawed);
			flaws.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => b.Value.CompareTo(a.Value));
			foreach (KeyValuePair<string, int> flaw in flaws)
			{
				Say("  " + flaw.Value + " kept only for when the world has too few others: " + flaw.Key);
			}
			Say(search.Usable(CitySites.NoFlaw).Count + " spots have Plains above the water under their walls, moat and " + CitySites.FarmSidesNeeded + " farms - how many of them fit, with the ground around the walls and past the farms' sides allowed to stand as far from the city's height as this, and how many cities " + CitySites.CityGap + " meters apart they'd make room for (the world gets " + CitySites.CityCount + "), with those clear of the locations cities keep in brackets:");
			foreach (float bank in BankLimits)
			{
				List<string> counts = new List<string>();
				foreach (float farm in FarmLimits)
				{
					List<Vector2> fits = search.Fitting(bank, farm);
					List<Vector2> clear = fits.FindAll((Vector2 spot) => CitySites.AwayFromLocations(new Vector3(spot.x, 0f, spot.y), search.Size.SiteRadius));
					bool used = (bank == CitySites.BankRise && farm == CitySites.FarmRise);
					counts.Add("farms " + farm + " m" + (used ? " (what cities use)" : "") + ": " + fits.Count + " spots, " + Room(fits) + " cities (" + clear.Count + ", " + Room(clear) + ")");
				}
				Say("  around the walls " + bank + " m - " + string.Join("; ", counts));
			}
			List<string> why = new List<string>();
			List<Vector2> cities = CitySites.PickCities(CitySites.TiersOf(search, search.Size), new List<Vector2>(), why, search.Size);
			Say("Where the world's cities would go, picked as they are for a new world" + ((cities.Count == 0) ? ": nowhere" : " - go and look with: goto x z"));
			for (int i = 0; i < cities.Count; i++)
			{
				string rises = (search.Found(cities[i], out CitySites.Survey survey) ? " - around the walls " + survey.BankRise.ToString("F1") + " m, farms " + survey.FarmRise.ToString("F1") + " m" : "");
				Say("  " + Mathf.RoundToInt(cities[i].x) + " " + Mathf.RoundToInt(cities[i].y) + " - " + why[i] + rises);
			}
			List<CitySites.Survey> flattest = search.Flattest();
			if (flattest.Count == 0)
			{
				return;
			}
			Say("The flattest spots, whether they fit or not, with how far the ground around the walls and past the farms' sides stands from the city's height - go and look with: goto x z");
			for (int i = 0; i < flattest.Count && i < BestShown; i++)
			{
				CitySites.Survey survey = flattest[i];
				string problem = CitySites.Problem(survey);
				Say("  " + Mathf.RoundToInt(survey.Spot.x) + " " + Mathf.RoundToInt(survey.Spot.y) + " - around the walls " + survey.BankRise.ToString("F1") + " m, farms " + survey.FarmRise.ToString("F1") + " m - " + ((problem == null) ? "fits" : "doesn't fit: " + problem) + KeptLocationNote(survey.Spot));
			}
		}

		/// <summary>
		/// Says which of the locations cities keep clear of a spot is too near, for the end of its line in a list
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <returns>The words, or nothing when it keeps clear of them all</returns>
		private static string KeptLocationNote(Vector2 spot)
		{
			string near = CitySites.KeptLocationWords(new Vector3(spot.x, 0f, spot.y), search.Size.SiteRadius);
			return((near == null) ? "" : " - too near " + near);
		}
		/// <summary>
		/// Counts how many cities could go on spots at once, each CityGap from the others, taking them in order
		/// </summary>
		/// <param name="spots">The spots, the flattest first</param>
		/// <returns>How many</returns>
		private static int Room(List<Vector2> spots)
		{
			List<Vector2> taken = new List<Vector2>();
			CitySites.Pick(spots, taken, null, int.MaxValue, CitySites.CityGap);
			return(taken.Count);
		}

		/// <summary>
		/// Writes a line to the console the command was given in and to the log
		/// </summary>
		/// <param name="line">The line</param>
		private static void Say(string line)
		{
			if (context != null)
			{
				context.AddString(line);
			}
			Plugin.Log.LogInfo("City scan: " + line);
		}
	}
}
