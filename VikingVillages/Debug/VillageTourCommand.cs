using System.Collections.Generic;
using System.Globalization;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_tourvillages console command - takes the player to one village nobody has been to after another, waiting
	/// beside each until it's set up, and lists how far each one's bonfire stands from its middle, for checking how
	/// villages are laid out across a whole world
	/// </summary>
	/// <remarks>
	/// Only the server knows every farm the world plans, so it works in single player and for the host. Each village is
	/// set up the way any is as a player comes near (see VillageAhead)
	/// </remarks>
	internal static class VillageTourCommand
	{
		/// <summary>
		/// The command's name, and the word that ends a tour
		/// </summary>
		internal const string Command = "vv_tourvillages";
		private const string StopWord = "stop";

		/// <summary>
		/// How many villages a tour goes to when the command doesn't say
		/// </summary>
		internal const int DefaultCount = 10;

		/// <summary>
		/// How far from a village's middle the player is put, in meters - past its houses and fields - and how many ways
		/// out from it are looked at for the highest ground to put them on
		/// </summary>
		internal const float StandOut = 65f;
		private const int StandWays = 16;

		/// <summary>
		/// How far over the ground or the water the player is put, in meters, so they drop onto it
		/// </summary>
		private const float StandLift = 1f;

		/// <summary>
		/// The most seconds the player waits beside a village for it to be set up before the tour goes on
		/// </summary>
		private const float WaitMax = 180f;

		/// <summary>
		/// How far from a village's middle its bonfire is looked for, in meters
		/// </summary>
		private const float FireReach = 60f;

		/// <summary>
		/// What was found at a village the tour went to
		/// </summary>
		internal struct Visit
		{
			public Vector3 Farm;
			public string Biome;

			/// <summary>
			/// How far its bonfire stands from its middle, in meters, or null when it has none
			/// </summary>
			public float? FireAway;

			/// <summary>
			/// Why it isn't set up, or "" when it is
			/// </summary>
			public string Trouble;
		}

		/// <summary>
		/// The farms of the villages to go to in order, or null while no tour runs, and what was found at those done with
		/// </summary>
		private static List<Vector3> route;
		private static readonly List<Visit> visits = new List<Visit>();

		/// <summary>
		/// Whether the player has set out for the next village, and when they got there, in Time.time seconds, or -1 before
		/// they have
		/// </summary>
		private static bool setOut;
		private static float arrived = -1f;

		/// <summary>
		/// Where the player stood as the tour began, which it ends at
		/// </summary>
		private static Vector3 startSpot;
		private static Quaternion startTurn;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "[biome] [count]|stop - takes you to the nearest villages nobody has been to, " + DefaultCount + " or as many as the count says, waits for each to be set up and lists how far its bonfire is from its middle (single player or host)", Run, isCheat: true);
		}

		/// <summary>
		/// Ends the tour without a word, as the world is left or the mod is turned off
		/// </summary>
		public static void Forget()
		{
			route = null;
			visits.Clear();
			setOut = false;
			arrived = -1f;
		}

		/// <summary>
		/// Runs the command - starting a tour, or ending the one going on where the player is
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			List<string> words = new List<string>();
			for (int i = 1; i < args.Length; i++)
			{
				words.Add(args[i]);
			}
			if (words.Count == 1 && words[0].ToLowerInvariant() == StopWord)
			{
				if (route == null)
				{
					args.Context.AddString("No tour is going on");
					return;
				}
				End("Tour stopped");
				return;
			}
			if (route != null)
			{
				args.Context.AddString("A tour is going on, with " + visits.Count + " of " + route.Count + " villages done - " + Command + " " + StopWord + " ends it");
				return;
			}
			if (!ZNet.instance.IsServer())
			{
				args.Context.AddString("Only the server knows the world's villages, so this works in single player or for the host");
				return;
			}
			if (VillageSites.Placing)
			{
				args.Context.AddString("The world's cities and villages are still being placed - try again in a moment");
				return;
			}
			if (!Parse(words, out int biome, out int count))
			{
				args.Context.AddString("Usage: " + Command + " [biome] [count], like " + Command + " swamp 15, or " + Command + " " + StopWord);
				return;
			}
			List<Vector3> farms = FarmSpawns.PlannedFarms().FindAll((Vector3 farm) => !IsDone(farm, out string _) && (biome < 0 || VillageCooking.BiomeAt(farm) == biome));
			string kind = ((biome >= 0) ? VikingGear.BiomeName(biome) + " " : "");
			if (farms.Count == 0)
			{
				args.Context.AddString("This world has no " + kind + "villages left that nobody has been to");
				return;
			}
			Forget();
			route = Route(player.transform.position, farms, count);
			startSpot = player.transform.position;
			startTurn = player.transform.rotation;
			Say("Touring " + route.Count + " of the " + farms.Count + " " + kind + "villages nobody has been to");
		}

		/// <summary>
		/// Reads the biome and the count from the words after the command, in either order
		/// </summary>
		/// <param name="words">The words</param>
		/// <param name="biome">Set to the biome's index in VikingGear's tables, or -1 for any</param>
		/// <param name="count">Set to how many villages to go to</param>
		/// <returns>False when a word is neither, or there are two of one</returns>
		internal static bool Parse(List<string> words, out int biome, out int count)
		{
			biome = -1;
			count = DefaultCount;
			bool counted = false;
			foreach (string word in words)
			{
				if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
				{
					if (counted || number < 1)
					{
						return(false);
					}
					count = number;
					counted = true;
					continue;
				}
				Heightmap.Biome named = VikingSpawnCommand.ParseBiome(word);
				if (biome >= 0 || named == Heightmap.Biome.None)
				{
					return(false);
				}
				biome = VikingGear.IndexOf(named);
			}
			return(true);
		}

		/// <summary>
		/// Orders the villages to go to - the nearest to the player first, and then always the nearest to the last
		/// </summary>
		/// <param name="from">Where the player stands</param>
		/// <param name="farms">The villages' farms</param>
		/// <param name="count">The most to go to</param>
		/// <returns>The farms in order</returns>
		internal static List<Vector3> Route(Vector3 from, List<Vector3> farms, int count)
		{
			List<Vector3> left = new List<Vector3>(farms);
			List<Vector3> ordered = new List<Vector3>();
			while (ordered.Count < count && VillageAhead.Nearest(from, float.MaxValue, left, out Vector3 nearest))
			{
				ordered.Add(nearest);
				left.Remove(nearest);
				from = nearest;
			}
			return(ordered);
		}

		/// <summary>
		/// Finds where to put the player beside a village - on the highest ground StandOut from its middle, so they're out
		/// of the water where they can be
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="ground">The ground's height at a place east and north</param>
		/// <param name="waterLevel">The water's height</param>
		/// <returns>The spot, StandLift over the ground or the water</returns>
		internal static Vector3 StandSpot(Vector3 farm, System.Func<float, float, float> ground, float waterLevel)
		{
			Vector3 best = Vector3.zero;
			float highest = float.MinValue;
			for (int i = 0; i < StandWays; i++)
			{
				float angle = i * 2f * Mathf.PI / StandWays;
				float x = farm.x + Mathf.Sin(angle) * StandOut;
				float z = farm.z + Mathf.Cos(angle) * StandOut;
				float height = ground(x, z);
				if (height > highest)
				{
					highest = height;
					best = new Vector3(x, Mathf.Max(height, waterLevel) + StandLift, z);
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether a village is done with - set up, or found to have no village to set up
		/// </summary>
		/// <param name="farm">Where its farm stands</param>
		/// <param name="trouble">Set to why it has no village, or "" when it has one</param>
		/// <returns>True when it is</returns>
		private static bool IsDone(Vector3 farm, out string trouble)
		{
			trouble = "";
			if (!ZoneSystem.instance.IsZoneGenerated(ZoneSystem.GetZone(farm)))
			{
				return(false);
			}
			ZDO generator = VillageRespawn.FindGenerator(farm);
			if (PortalVillageQueue.IsSetUp(generator))
			{
				return(true);
			}
			trouble = PortalVillageQueue.NoVillage(generator, farm);
			return(trouble.Length > 0);
		}

		/// <summary>
		/// Moves the tour on each frame - to the next village, and on once it's done with
		/// </summary>
		public static void Update()
		{
			if (route == null)
			{
				return;
			}
			Player player = Player.m_localPlayer;
			if (player == null || player.IsDead())
			{
				End("Tour ended, as you died");
				return;
			}
			if (player.IsTeleporting())
			{
				return;
			}
			if (visits.Count >= route.Count)
			{
				// The game turns a teleport down for a moment after the last, so it's tried until it goes through
				if (player.TeleportTo(startSpot, startTurn, true))
				{
					End("Tour done");
				}
				return;
			}
			Vector3 farm = route[visits.Count];
			// A village near the last one can be set up by the time its turn comes
			if (IsDone(farm, out string trouble))
			{
				Note(farm, trouble);
				return;
			}
			if (!setOut)
			{
				Vector3 spot = StandSpot(farm, (float x, float z) => WorldGenerator.instance.GetHeight(x, z), ZoneSystem.instance.m_waterLevel);
				Vector3 toward = new Vector3(farm.x - spot.x, 0f, farm.z - spot.z);
				setOut = player.TeleportTo(spot, Quaternion.LookRotation(toward), true);
				return;
			}
			if (arrived < 0f)
			{
				arrived = Time.time;
			}
			if (Time.time - arrived >= WaitMax)
			{
				Note(farm, "it wasn't set up in " + WaitMax.ToString("F0") + " seconds");
			}
		}

		/// <summary>
		/// Notes what's found at a village and has the tour go on to the next
		/// </summary>
		/// <param name="farm">Where its farm stands</param>
		/// <param name="trouble">Why it isn't set up, or "" when it is</param>
		private static void Note(Vector3 farm, string trouble)
		{
			Visit visit = new Visit { Farm = farm, Biome = VikingGear.BiomeName(VillageCooking.BiomeAt(farm)), FireAway = FireAway(farm), Trouble = trouble };
			visits.Add(visit);
			setOut = false;
			arrived = -1f;
			Say(visits.Count + " of " + route.Count + ": " + Describe(visit));
		}

		/// <summary>
		/// Measures how far a village's bonfire stands from its middle
		/// </summary>
		/// <param name="farm">Where its farm stands</param>
		/// <returns>The distance across the ground, in meters, or null when it has none</returns>
		private static float? FireAway(Vector3 farm)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(farm, FireReach, zdos);
			float? nearest = null;
			foreach (ZDO zdo in zdos)
			{
				float away = Utils.DistanceXZ(zdo.GetPosition(), farm);
				if (away <= FireReach && (nearest == null || away < nearest) && zdo.GetBool(VillagePaths.BonfireKey))
				{
					nearest = away;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether a village's bonfire stands in its middle, on the ground kept clear of houses for it
		/// </summary>
		/// <param name="visit">What was found at the village</param>
		/// <returns>True when it does</returns>
		internal static bool InMiddle(Visit visit)
		{
			return(visit.FireAway != null && visit.FireAway <= VillageLayout.PlazaRadius);
		}

		/// <summary>
		/// Describes what was found at a village, like "the Swamp village at (3201 -256 30) has its bonfire 1.4m from the
		/// middle"
		/// </summary>
		/// <param name="visit">What was found</param>
		/// <returns>The description</returns>
		internal static string Describe(Visit visit)
		{
			string fire = ((visit.FireAway != null) ? "has its bonfire " + visit.FireAway.Value.ToString("F1", CultureInfo.InvariantCulture) + "m from the middle" : "has no bonfire");
			return("the " + visit.Biome + " village at " + Coords.Of(visit.Farm) + " " + fire + ((visit.Trouble.Length > 0) ? " - " + visit.Trouble : ""));
		}

		/// <summary>
		/// Sums up a tour - how many villages have their bonfire in the middle, and those that don't or weren't set up,
		/// each with the command that goes there
		/// </summary>
		/// <param name="found">What was found at each village</param>
		/// <returns>The lines</returns>
		internal static List<string> Summary(List<Visit> found)
		{
			List<string> lines = new List<string> { found.FindAll(InMiddle).Count + " of " + found.Count + " villages have their bonfire in the middle, within " + VillageLayout.PlazaRadius.ToString("F0") + "m" };
			foreach (Visit visit in found)
			{
				if (!InMiddle(visit) || visit.Trouble.Length > 0)
				{
					lines.Add("  goto " + Mathf.RoundToInt(visit.Farm.x) + " " + Mathf.RoundToInt(visit.Farm.z) + " - " + Describe(visit));
				}
			}
			return(lines);
		}

		/// <summary>
		/// Ends the tour and says what it found
		/// </summary>
		/// <param name="how">How it ended</param>
		private static void End(string how)
		{
			Say(how);
			foreach (string line in Summary(visits))
			{
				Say(line);
			}
			Forget();
		}

		/// <summary>
		/// Writes a line to the console and the log
		/// </summary>
		/// <param name="line">The line</param>
		private static void Say(string line)
		{
			Plugin.Log.LogInfo("Tour: " + line);
			if (Console.instance != null)
			{
				Console.instance.Print(line);
			}
		}
	}
}
