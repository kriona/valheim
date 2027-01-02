using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_scanharbors console command - measures the whole world on a grid for spots a harbor could stand on (see
	/// HarborSites), a few milliseconds a frame, then writes to the console and the log whether the world has room for
	/// HarborSites.HarborCount of them, where they'd go, how deep their water is, how far off their nearest hunting
	/// ground and infested mine are, and what turned the other spots down
	/// </summary>
	internal static class HarborSiteScan
	{
		/// <summary>
		/// The command's name
		/// </summary>
		internal const string Command = "vv_scanharbors";

		/// <summary>
		/// The sizes of harbor the command can look for, by how far they reach from their middle, and the closest the
		/// spots looked at can be, in meters
		/// </summary>
		private const float LeastReach = 40f;
		private const float MostReach = 160f;
		private const float LeastStep = 20f;

		/// <summary>
		/// The console the command was given in, the size of harbor looked for and how far apart the spots are, in meters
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
		private static HarborSites.World world;

		/// <summary>
		/// The harbor vv_tryharbor builds, which every spot found has room for
		/// </summary>
		private static HarborTryLayout harbor;
		private static readonly List<HarborSites.Survey> found = new List<HarborSites.Survey>();
		private static readonly Dictionary<string, int> turnedDown = new Dictionary<string, int>();
		private static long ticks;
		private static int nextProgress;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[reach] [step] - looks over the whole world for spots a Mistlands harbor could stand on, with room for the one " + HarborTryCommand.Command + " builds, reaching " + HarborSites.DefaultReach + " meters from its middle or as far as the reach says, every " + CitySites.SearchStep + " meters or as far apart as the step says, and says whether there's room for " + HarborSites.HarborCount + ", where they'd go, how deep their water is and how far they'd go to hunt and to the nearest infested mine", Run, isCheat: true);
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
			if (!Number(args, 1, HarborSites.DefaultReach, out reach) || reach < LeastReach || reach > MostReach)
			{
				args.Context.AddString("The reach has to be a number of meters from " + LeastReach + " to " + MostReach);
				return;
			}
			if (!Number(args, 2, CitySites.SearchStep, out step) || step < LeastStep)
			{
				args.Context.AddString("The step has to be a number of meters, at least " + LeastStep);
				return;
			}
			string problem = ((ZNetScene.instance == null) ? "Load a world first" : HarborTryCommand.LayOutFull(out harbor));
			if (problem != null)
			{
				args.Context.AddString(problem);
				return;
			}
			context = args.Context;
			spots = CitySiteSearch.Grid(step, CitySites.WorldReach);
			next = 0;
			ticks = 0L;
			nextProgress = 1;
			found.Clear();
			turnedDown.Clear();
			world = new HarborSites.World
			{
				Water = ZoneSystem.instance.m_waterLevel,
				Height = (float x, float z) => WorldGenerator.instance.GetHeight(x, z),
				Biome = (float x, float z) => WorldGenerator.instance.GetBiome(x, z),
				Boils = (float x, float z) => WorldGenerator.GetAshlandsOceanGradient(x, z) > 0f,
				Harbor = harbor
			};
			HarborGround built = new HarborGround(world.Biome, (Heightmap.Biome biome, float x, float z) => WorldGenerator.instance.GetBiomeHeight(biome, x, z, out Color _));
			HarborLanes lanes = HarborTryCommand.OpenLanes(harbor);
			float floor = world.Water - harbor.Deepest();
			world.Ground = built.Height;
			world.Sails = (Vector3 origin, Quaternion turn) => lanes.Open((Vector2 at) =>
			{
				Vector3 point = origin + turn * new Vector3(at.x, 0f, at.y);
				return(built.Height(point.x, point.z) <= floor);
			}) && lanes.EndAtSea((Vector2 at) => HarborSites.RunsToSea(origin + turn * new Vector3(at.x, 0f, at.y), world));
			Say("Scanning " + spots.Count + " spots " + step + " meters apart across the world for harbors reaching " + reach + " meters - it can take a few minutes");
		}

		/// <summary>
		/// Reads a number from the command line
		/// </summary>
		/// <param name="args">The command line</param>
		/// <param name="index">Which of its words it is</param>
		/// <param name="fallback">The number when it isn't given</param>
		/// <param name="value">Set to the number</param>
		/// <returns>False when what's given isn't a number</returns>
		internal static bool Number(Terminal.ConsoleEventArgs args, int index, float fallback, out float value)
		{
			value = fallback;
			return(args.Length <= index || float.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out value));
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
				HarborSites.Survey survey = HarborSites.Measure(spots[next], reach, world);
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
			harbor = null;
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
			List<CitySites.Tier> tiers = HarborSites.TiersOf(found);
			List<Vector2> cities = CitySites.All().ConvertAll((ZDO zdo) => new Vector2(zdo.GetPosition().x, zdo.GetPosition().z));
			Say(found.Count + " spots will do, " + tiers[0].Spots.Count + " of them good. How many harbors they have room for, away from the world's " + cities.Count + " cities and the locations cities keep:");
			foreach (float gap in new[] { CitySites.CityGap, CitySites.NearCityGap, CitySites.LeastCityGap })
			{
				Say("  " + Mathf.RoundToInt(gap) + " meters apart: " + Room(tiers[0].Spots, cities, gap) + " on good spots, " + Room(tiers[1].Spots, cities, gap) + " on any");
			}
			List<string> why = new List<string>();
			List<Vector2> taken = new List<Vector2>(cities);
			List<System.Predicate<Vector2>> rules = new List<System.Predicate<Vector2>>
			{
				(Vector2 spot) => IsClear(spot) && CitySites.ZonesFit(CitySites.At(spot), true),
				(Vector2 spot) => IsClear(spot) && CitySites.NothingBuilt(CitySites.At(spot))
			};
			CitySites.PickInTiers(tiers, taken, rules, cities.Count + HarborSites.HarborCount, why);
			int picked = taken.Count - cities.Count;
			Say("This world has room for " + ((picked >= HarborSites.HarborCount) ? "all " : picked + " of the ") + HarborSites.HarborCount + " harbors" + ((picked > 0) ? ", each with room for the one " + HarborTryCommand.Command + " builds - run it once the goto by a spot has taken you there" : ""));
			for (int i = 0; i < picked; i++)
			{
				Vector2 spot = taken[cities.Count + i];
				HarborSites.Survey survey = found.Find((HarborSites.Survey one) => one.Spot == spot);
				Say("  goto " + Where(survey.Stand) + " - " + why[i] + ", " + Mathf.RoundToInt(survey.WaterShare * 100f) + "% over water, " + survey.Depth.ToString("F0") + " m deep, " + survey.Deepest.ToString("F0") + " m at the deepest, its middle at " + Where(survey.Harbor) + ", ground on land at " + Where(survey.Land) + " rising and falling " + survey.LandRise.ToString("F1") + " m, the Gate's stairs at " + Where(survey.Gate) + " with ground past them rising and falling " + survey.GateRise.ToString("F1") + " m, the nearest hunting ground " + Away(spot, QuestKind.Hunt) + " and the nearest infested mine " + Away(spot, QuestKind.RaidInfestedMines));
			}
		}

		/// <summary>
		/// Describes how far a quest from a harbor would have to go, by the places its quests look for (see
		/// QuestTargets.FindAll)
		/// </summary>
		/// <param name="spot">The harbor's middle, seen from above</param>
		/// <param name="kind">The quest</param>
		/// <returns>The distance in a straight line, like "214 m away", or "not found"</returns>
		private static string Away(Vector2 spot, QuestKind kind)
		{
			List<QuestPlaces.Place> places = QuestTargets.FindAll(kind, "", CitySites.At(spot), ResourceBook.Mistlands).Places;
			// In a world without the kind of place it goes to, a quest looks for ground of its biome instead
			bool site = (QuestTargets.LocationOf(kind) != null);
			if (places.Count == 0 || (site && places[0].Biome >= 0))
			{
				return("not found");
			}
			return(Mathf.RoundToInt(TravelRoad.Flat(CitySites.At(spot), places[0].Spot)) + " m away");
		}

		/// <summary>
		/// Counts how many harbors could go on spots at once, each a gap from the others and from the world's cities, and
		/// clear of the locations cities keep, taking them in order
		/// </summary>
		/// <param name="among">The spots, the easiest to build on first</param>
		/// <param name="cities">Where the world's cities stand, seen from above</param>
		/// <param name="gap">How far apart they keep, in meters</param>
		/// <returns>How many</returns>
		private static int Room(List<Vector2> among, List<Vector2> cities, float gap)
		{
			List<Vector2> taken = new List<Vector2>(cities);
			CitySites.Pick(among, taken, IsClear, int.MaxValue, gap);
			return(taken.Count - cities.Count);
		}

		/// <summary>
		/// Checks whether a harbor at a spot keeps clear of the locations cities keep, around the spot and around where
		/// vv_tryharbor's goes
		/// </summary>
		/// <param name="spot">The spot, seen from above, one of those found</param>
		/// <returns>True when it does</returns>
		private static bool IsClear(Vector2 spot)
		{
			if (!CitySites.AwayFromLocations(CitySites.At(spot), reach + HarborSites.LandBeyond + HarborSites.LandRadius))
			{
				return(false);
			}
			Vector2 middle = found.Find((HarborSites.Survey survey) => survey.Spot == spot).Harbor;
			return(CitySites.AwayFromLocations(CitySites.At(middle), harbor.Room().magnitude / 2f));
		}

		/// <summary>
		/// Writes a spot the way the goto command takes it
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <returns>The words</returns>
		internal static string Where(Vector2 spot)
		{
			return(Mathf.RoundToInt(spot.x) + " " + Mathf.RoundToInt(spot.y));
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
			Plugin.Log.LogInfo("Harbor scan: " + line);
		}
	}
}
