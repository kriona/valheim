using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_scancities console command - looks over the whole world on a grid for spots a city's ground fits on
	/// (see CitySites.GroundProblem), a few milliseconds a frame, then writes to the console and the log what turned the
	/// spots down, how many fit, and how many would fit with the ground allowed to rise and fall more, with the best
	/// spots found to go and look at
	/// </summary>
	internal static class CitySiteScan
	{
		/// <summary>
		/// The command's name
		/// </summary>
		internal const string Command = "kri_vv_scancities";

		/// <summary>
		/// How far apart the spots looked at are, unless the command says, and the closest it can say, in meters
		/// </summary>
		private const float DefaultStep = 100f;
		private const float LeastStep = 20f;

		/// <summary>
		/// How long the scan runs each frame, in milliseconds
		/// </summary>
		private const double FrameBudget = 8.0;

		/// <summary>
		/// The limits the report also counts fits for - how much the ground inside a city's walls, and across all of its
		/// ground, may rise and fall, in meters - the first of each being the ones cities are placed by
		/// </summary>
		internal static readonly float[] WalledLimits = { CitySites.WalledRise, 8f, 10f, 12f };
		internal static readonly float[] SiteLimits = { CitySites.SiteRise, 15f, 20f };

		/// <summary>
		/// How many of the best spots the report lists
		/// </summary>
		private const int BestShown = 10;

		/// <summary>
		/// What the scan found at a spot
		/// </summary>
		internal struct Measure
		{
			/// <summary>
			/// Where the city's plaza would stand, seen from above
			/// </summary>
			public Vector2 Spot;

			/// <summary>
			/// Why a city can't go there whatever the limits - its ground reaching into another biome or the water - or null
			/// when it's all Plains above the water
			/// </summary>
			public string Failed;

			/// <summary>
			/// How much the ground rises and falls inside where its walls go, and across all of its ground, in meters
			/// </summary>
			public float WalledRise;
			public float SiteRise;

			/// <summary>
			/// Whether its ground keeps clear of the world's locations (see CitySites.AwayFromLocations)
			/// </summary>
			public bool ClearOfLocations;
		}

		/// <summary>
		/// The console the command was given in, the spots left to look at and the next of them, what was found at each
		/// spot that's all Plains above the water, how many were turned down for each reason, and when the next progress
		/// line is due
		/// </summary>
		private static Terminal context;
		private static List<Vector2> spots;
		private static int next;
		private static float step;
		private static readonly List<Measure> found = new List<Measure>();
		private static readonly Dictionary<string, int> turnedDown = new Dictionary<string, int>();
		private static int nextProgress;
		private static long ticks;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[step] - looks over the whole world for spots a city fits on, every 100 meters or as far apart as the step says, and says what turned the rest down, how many would fit with the ground allowed to rise and fall more, and the best spots found", Run, isCheat: true);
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
			if (spots != null)
			{
				args.Context.AddString("Still scanning - " + next + " of " + spots.Count + " spots looked at");
				return;
			}
			step = DefaultStep;
			if (args.Length > 1 && (!float.TryParse(args[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out step) || step < LeastStep))
			{
				args.Context.AddString("The step has to be a number of meters, at least " + LeastStep);
				return;
			}
			context = args.Context;
			spots = Grid(step, CitySites.WorldReach);
			next = 0;
			found.Clear();
			turnedDown.Clear();
			nextProgress = 1;
			ticks = 0L;
			Say("Scanning " + spots.Count + " spots " + step + " meters apart across the world for cities - a few seconds to a minute or two");
		}

		/// <summary>
		/// Lists the spots on a grid across the world, out to a reach from its middle
		/// </summary>
		/// <param name="gap">How far apart they are</param>
		/// <param name="reach">How far from the world's middle they go</param>
		/// <returns>The spots, seen from above</returns>
		internal static List<Vector2> Grid(float gap, float reach)
		{
			List<Vector2> grid = new List<Vector2>();
			for (float x = -reach; x <= reach; x += gap)
			{
				for (float z = -reach; z <= reach; z += gap)
				{
					if (x * x + z * z <= reach * reach)
					{
						grid.Add(new Vector2(x, z));
					}
				}
			}
			return(grid);
		}

		/// <summary>
		/// Looks at the next spots for FrameBudget milliseconds, writing the report once they're all looked at - call it
		/// from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (spots == null)
			{
				return;
			}
			if (WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				spots = null;
				return;
			}
			long start = Stopwatch.GetTimestamp();
			long budget = (long)(FrameBudget * Stopwatch.Frequency / 1000.0);
			while (next < spots.Count && Stopwatch.GetTimestamp() - start < budget)
			{
				Look(spots[next]);
				next++;
			}
			ticks += Stopwatch.GetTimestamp() - start;
			if (next * 10 >= nextProgress * spots.Count && next < spots.Count)
			{
				Say("Scanned " + (nextProgress * 10) + "%");
				nextProgress++;
			}
			if (next >= spots.Count)
			{
				Report();
				spots = null;
			}
		}

		/// <summary>
		/// Looks at a spot, noting why it's turned down or what was found there
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		private static void Look(Vector2 spot)
		{
			Measure measure = Take(spot);
			if (measure.Failed != null)
			{
				turnedDown.TryGetValue(measure.Failed, out int count);
				turnedDown[measure.Failed] = count + 1;
				return;
			}
			found.Add(measure);
		}

		/// <summary>
		/// Measures the ground across a city's spot the way CitySites.GroundProblem checks it, but going on past the
		/// rise and fall it allows, to say how much they are
		/// </summary>
		/// <param name="spot">Where the city's plaza would stand, seen from above</param>
		/// <returns>What was found</returns>
		private static Measure Take(Vector2 spot)
		{
			WorldGenerator world = WorldGenerator.instance;
			Measure measure = new Measure { Spot = spot };
			Heightmap.Biome middle = world.GetBiome(spot.x, spot.y);
			if (middle != Heightmap.Biome.Plains)
			{
				measure.Failed = "its middle is in the " + middle;
				return(measure);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			float walledLow = float.MaxValue;
			float walledHigh = float.MinValue;
			float low = float.MaxValue;
			float high = float.MinValue;
			for (float x = -CitySites.SiteReach; x <= CitySites.SiteReach; x += CitySites.SampleStep)
			{
				for (float z = -CitySites.SiteReach; z <= CitySites.SiteReach; z += CitySites.SampleStep)
				{
					Heightmap.Biome biome = world.GetBiome(spot.x + x, spot.y + z);
					if (biome != Heightmap.Biome.Plains)
					{
						measure.Failed = "its ground reaches into the " + biome;
						return(measure);
					}
					float height = world.GetHeight(spot.x + x, spot.y + z);
					if (height < water + CitySites.AboveWater)
					{
						measure.Failed = "its ground reaches into the water";
						return(measure);
					}
					low = Mathf.Min(low, height);
					high = Mathf.Max(high, height);
					if (Mathf.Abs(x) <= CitySites.WalledReach && Mathf.Abs(z) <= CitySites.WalledReach)
					{
						walledLow = Mathf.Min(walledLow, height);
						walledHigh = Mathf.Max(walledHigh, height);
					}
				}
			}
			foreach (Vector2 corner in CitySites.ZoneCorners(spot))
			{
				Heightmap.Biome biome = world.GetBiomeSector(corner.x, corner.y).Biome;
				if (biome != Heightmap.Biome.Plains)
				{
					measure.Failed = "a zone under its ground takes in the " + biome + " from a corner";
					return(measure);
				}
			}
			measure.WalledRise = walledHigh - walledLow;
			measure.SiteRise = high - low;
			measure.ClearOfLocations = CitySites.AwayFromLocations(new Vector3(spot.x, 0f, spot.y));
			return(measure);
		}

		/// <summary>
		/// Checks whether what was found at a spot fits a city with the limits given
		/// </summary>
		/// <param name="measure">What was found</param>
		/// <param name="walled">How much the ground inside its walls may rise and fall</param>
		/// <param name="site">How much the ground across all of it may</param>
		/// <returns>True when it fits</returns>
		internal static bool Fits(Measure measure, float walled, float site)
		{
			return(measure.Failed == null && measure.WalledRise <= walled && measure.SiteRise <= site);
		}

		/// <summary>
		/// Counts how many cities could go on the spots at once, each a gap from the others - taking the spots in the order
		/// given and each one that keeps the gap from those taken before it
		/// </summary>
		/// <param name="sites">The spots, the best first</param>
		/// <param name="gap">How far apart cities keep</param>
		/// <returns>How many</returns>
		internal static int Spread(List<Vector2> sites, float gap)
		{
			List<Vector2> taken = new List<Vector2>();
			foreach (Vector2 site in sites)
			{
				if (!taken.Exists((Vector2 other) => Vector2.Distance(other, site) < gap))
				{
					taken.Add(site);
				}
			}
			return(taken.Count);
		}

		/// <summary>
		/// Writes what the scan found
		/// </summary>
		private static void Report()
		{
			found.Sort((Measure a, Measure b) => (a.WalledRise != b.WalledRise) ? a.WalledRise.CompareTo(b.WalledRise) : a.SiteRise.CompareTo(b.SiteRise));
			Say("Scanned " + spots.Count + " spots " + step + " meters apart in " + StepTimer.Format(ticks * 1000.0 / Stopwatch.Frequency));
			List<KeyValuePair<string, int>> reasons = new List<KeyValuePair<string, int>>(turnedDown);
			reasons.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => b.Value.CompareTo(a.Value));
			foreach (KeyValuePair<string, int> reason in reasons)
			{
				Say("  " + reason.Value + " turned down: " + reason.Key);
			}
			Say(found.Count + " spots have all of their ground in the Plains above the water - how many of them fit, with the ground inside the walls and across all of it allowed to rise and fall as much as this, and how many cities " + CitySites.CityGap + " meters apart they'd make room for (the world gets " + CitySites.CityCount + "):");
			foreach (float walled in WalledLimits)
			{
				foreach (float site in SiteLimits)
				{
					List<Vector2> fits = new List<Vector2>();
					List<Vector2> clear = new List<Vector2>();
					foreach (Measure measure in found)
					{
						if (Fits(measure, walled, site))
						{
							fits.Add(measure.Spot);
							if (measure.ClearOfLocations)
							{
								clear.Add(measure.Spot);
							}
						}
					}
					bool used = (walled == CitySites.WalledRise && site == CitySites.SiteRise);
					Say("  walls " + walled + " m, all " + site + " m" + (used ? " (what cities use)" : "") + ": " + fits.Count + " spots, room for " + Spread(fits, CitySites.CityGap) + " cities - clear of the world's locations " + clear.Count + ", room for " + Spread(clear, CitySites.CityGap));
				}
			}
			if (found.Count == 0)
			{
				return;
			}
			Say("The best spots, flattest inside the walls first - go and look with: goto x z");
			for (int i = 0; i < found.Count && i < BestShown; i++)
			{
				Measure measure = found[i];
				Say("  " + Mathf.RoundToInt(measure.Spot.x) + " " + Mathf.RoundToInt(measure.Spot.y) + " - walls " + measure.WalledRise.ToString("F1") + " m, all " + measure.SiteRise.ToString("F1") + " m" + (measure.ClearOfLocations ? "" : ", too near a location"));
			}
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
