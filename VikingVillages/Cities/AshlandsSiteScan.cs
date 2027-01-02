using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_scanashlands console command - measures the whole world on a grid for spots an Ashlands city could stand on
	/// (see AshlandsSites), a few milliseconds a frame, then writes to the console and the log what turned the other spots
	/// down, how many cities there's room for, and the best spots with how much lava and how even the ground at each is
	/// </summary>
	internal static class AshlandsSiteScan
	{
		/// <summary>
		/// The command's name
		/// </summary>
		internal const string Command = "vv_scanashlands";

		/// <summary>
		/// The sizes of city the command can look for, by how far they reach from their plaza, the closest the spots looked
		/// at can be, in meters, and how many of the best spots the report lists at most
		/// </summary>
		private const float LeastReach = 40f;
		private const float MostReach = 160f;
		private const float LeastStep = 20f;
		private const int BestShown = 10;

		/// <summary>
		/// The console the command was given in, the size of city looked for and how far apart the spots are, in meters
		/// </summary>
		private static Terminal context;
		private static float reach;
		private static float step;

		/// <summary>
		/// The spots to measure, or null while no scan runs, the next of them, the world's plan they're measured by, what
		/// was found at those that will do, how many were turned down for each reason, the time taken and when the next
		/// progress line is due
		/// </summary>
		private static List<Vector2> spots;
		private static int next;
		private static AshlandsSites.World world;
		private static readonly List<AshlandsSites.Survey> found = new List<AshlandsSites.Survey>();
		private static readonly Dictionary<string, int> turnedDown = new Dictionary<string, int>();
		private static long ticks;
		private static int nextProgress;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[reach] [step] - looks over the whole world for spots an Ashlands city could stand on, its ground reaching " + AshlandsSites.DefaultReach + " meters from its plaza or as far as the reach says, every " + CitySites.SearchStep + " meters or as far apart as the step says, and says how many cities there's room for and where the best spots are, with how much lava each has", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command, starting the scan, or saying how far along one is
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			if (WorldGenerator.instance == null || ZoneSystem.instance == null || ZNet.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (!ZNet.instance.IsServer())
			{
				args.Context.AddString("Only the server knows the world's locations, so this works in single player or for the host");
				return;
			}
			if (!ZoneSystem.instance.LocationsGenerated || !CitySites.Done)
			{
				args.Context.AddString("The world's cities are still being placed - try again in a minute");
				return;
			}
			if (spots != null)
			{
				args.Context.AddString("Still scanning - " + next + " of " + spots.Count + " spots looked at");
				return;
			}
			if (!HarborSiteScan.Number(args, 1, AshlandsSites.DefaultReach, out reach) || reach < LeastReach || reach > MostReach)
			{
				args.Context.AddString("The reach has to be a number of meters from " + LeastReach + " to " + MostReach);
				return;
			}
			if (!HarborSiteScan.Number(args, 2, CitySites.SearchStep, out step) || step < LeastStep)
			{
				args.Context.AddString("The step has to be a number of meters, at least " + LeastStep);
				return;
			}
			context = args.Context;
			spots = CitySiteSearch.Grid(step, CitySites.WorldReach);
			next = 0;
			ticks = 0L;
			nextProgress = 1;
			found.Clear();
			turnedDown.Clear();
			world = new AshlandsSites.World
			{
				Water = ZoneSystem.instance.m_waterLevel,
				Height = (float x, float z) => WorldGenerator.instance.GetHeight(x, z),
				Biome = (float x, float z) => WorldGenerator.instance.GetBiome(x, z),
				Lava = IsLava
			};
			Say("Scanning " + spots.Count + " spots " + step + " meters apart across the world for Ashlands cities reaching " + reach + " meters from their plaza");
		}

		/// <summary>
		/// Checks whether the world's plan has lava at a point
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">Its z</param>
		/// <returns>True when it does</returns>
		private static bool IsLava(float x, float z)
		{
			if (WorldGenerator.instance.GetBiome(x, z) != Heightmap.Biome.AshLands)
			{
				return(false);
			}
			WorldGenerator.instance.GetHeight(x, z, out Color mask);
			return(mask.a > AshlandsSites.LavaMask);
		}

		/// <summary>
		/// Measures the next spots for CitySites.FrameBudget milliseconds, writing the report once they're all measured -
		/// call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (spots == null)
			{
				return;
			}
			if (WorldGenerator.instance == null || ZoneSystem.instance == null || ZDOMan.instance == null)
			{
				Stop();
				return;
			}
			long start = Stopwatch.GetTimestamp();
			long until = start + (long)(CitySites.FrameBudget * Stopwatch.Frequency / 1000.0);
			while (next < spots.Count && Stopwatch.GetTimestamp() < until)
			{
				AshlandsSites.Survey survey = AshlandsSites.Measure(spots[next], reach, world);
				if (survey.Failed == null)
				{
					found.Add(survey);
				}
				else
				{
					turnedDown.TryGetValue(survey.Failed, out int count);
					turnedDown[survey.Failed] = count + 1;
				}
				next++;
			}
			ticks += Stopwatch.GetTimestamp() - start;
			if (next >= spots.Count)
			{
				Report();
				Stop();
			}
			else if (next * 10L >= nextProgress * (long)spots.Count)
			{
				Say("Scanned " + (nextProgress * 10) + "%");
				nextProgress++;
			}
		}

		/// <summary>
		/// Ends the scan and lets go of what it found
		/// </summary>
		private static void Stop()
		{
			spots = null;
			world = null;
			found.Clear();
			turnedDown.Clear();
		}

		/// <summary>
		/// Writes what the scan found
		/// </summary>
		private static void Report()
		{
			Say("Scanned " + spots.Count + " spots " + step + " meters apart in " + StepTimer.Format(ticks * 1000.0 / Stopwatch.Frequency));
			List<KeyValuePair<string, int>> reasons = new List<KeyValuePair<string, int>>(turnedDown);
			reasons.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => b.Value.CompareTo(a.Value));
			foreach (KeyValuePair<string, int> reason in reasons)
			{
				Say("  " + reason.Value + " turned down: " + reason.Key);
			}
			float corners = reach * 1.42f;
			List<AshlandsSites.Survey> clear = found.FindAll((AshlandsSites.Survey survey) => CitySites.AwayFromLocations(CitySites.At(survey.Spot), corners));
			Say("  " + (found.Count - clear.Count) + " turned down: too near a charred fortress or another location cities keep");
			List<CitySites.Tier> tiers = AshlandsSites.TiersOf(clear);
			List<Vector2> cities = CitySites.All().ConvertAll((ZDO zdo) => new Vector2(zdo.GetPosition().x, zdo.GetPosition().z));
			Say(clear.Count + " spots will do, " + tiers[0].Spots.Count + " of them good, with lava on at most " + Mathf.RoundToInt(AshlandsSites.LavaWanted * 100f) + "% of the ground and the ground around it at most " + CitySites.BankRise + " m from its height, and " + clear.FindAll((AshlandsSites.Survey survey) => survey.LavaShare == 0f).Count + " with no lava. How many cities they have room for, away from the world's " + cities.Count + " cities:");
			foreach (float gap in new[] { CitySites.CityGap, CitySites.NearCityGap })
			{
				Say("  " + Mathf.RoundToInt(gap) + " meters apart: " + Room(tiers[0].Spots, cities, gap) + " on good spots, " + Room(tiers[1].Spots, cities, gap) + " on any");
			}
			List<string> why = new List<string>();
			List<Vector2> taken = new List<Vector2>(cities);
			List<System.Predicate<Vector2>> rules = new List<System.Predicate<Vector2>>
			{
				(Vector2 spot) => CitySites.ZonesFit(CitySites.At(spot), true, reach),
				(Vector2 spot) => CitySites.NothingBuilt(CitySites.At(spot), corners)
			};
			CitySites.PickInTiers(tiers, taken, rules, cities.Count + BestShown, why);
			if (taken.Count == cities.Count)
			{
				return;
			}
			Say("The best spots, picked as they would be for cities - go and look with: goto x z");
			for (int i = cities.Count; i < taken.Count; i++)
			{
				Vector2 spot = taken[i];
				AshlandsSites.Survey survey = clear.Find((AshlandsSites.Survey one) => one.Spot == spot);
				Say("  " + HarborSiteScan.Where(spot) + " - " + why[i - cities.Count] + ", " + Mathf.RoundToInt(survey.LavaShare * 100f) + "% lava, its ground at most " + survey.GroundRise.ToString("F1") + " m from its height and the ground around it " + survey.BankRise.ToString("F1") + " m");
			}
		}

		/// <summary>
		/// Counts how many cities could go on spots at once, each a gap from the others and from the world's cities, taking
		/// them in order
		/// </summary>
		/// <param name="among">The spots, the best first</param>
		/// <param name="cities">Where the world's cities stand, seen from above</param>
		/// <param name="gap">How far apart they keep, in meters</param>
		/// <returns>How many</returns>
		private static int Room(List<Vector2> among, List<Vector2> cities, float gap)
		{
			List<Vector2> taken = new List<Vector2>(cities);
			CitySites.Pick(among, taken, null, int.MaxValue, gap);
			return(taken.Count - cities.Count);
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
			Plugin.Log.LogInfo("Ashlands scan: " + line);
		}
	}
}
