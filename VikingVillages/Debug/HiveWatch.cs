using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Checks, for the test log and in debug mode, that the beehives of the loaded villages - a city's Brewery's among
	/// them - are making honey, every CheckInterval: writing an error when a hive's bees aren't happy, the way a player
	/// checking it is told (see Beehive.Interact) - outside a biome they live in, or with too much around it blocking them
	/// in (see Beehive.HaveFreeSpace) - or when its honey has stopped building up though they are. Each is written once,
	/// and again only when it changes, with a line when the hive is making honey again. A hive full of honey, which makes
	/// no more until it's taken, is warned of as soon as it's seen full, with who takes the village's honey and what
	/// they're doing, and written again once it's emptied, with how long it stood full and who emptied it
	/// </summary>
	internal static class HiveWatch
	{
		/// <summary>
		/// Seconds between checks on the beehives, longer than the game's 10 between a hive's updates (see
		/// Beehive.UpdateBees), so a hive making honey has always moved on by the next
		/// </summary>
		private const float CheckInterval = 60f;

		/// <summary>
		/// The game day's length in seconds when there's no EnvMan to read it from
		/// </summary>
		private const double DefaultDayLength = 1800.0;

		/// <summary>
		/// How many of the things blocking a covered hive's bees in are named, the most first
		/// </summary>
		private const int CoverListed = 3;

		/// <summary>
		/// What's known of a hive from the last check - its honey, how far its next honey had got, when it was checked,
		/// since when it has stood full by the network time in seconds, and what was last written of it
		/// </summary>
		private class HiveState
		{
			public int Level;
			public float Product;
			public float CheckedAt;
			public double FullSince = -1.0;
			public string Problem;
		}

		/// <summary>
		/// The hives checked this run, by their ZDOs
		/// </summary>
		private static readonly Dictionary<ZDOID, HiveState> hives = new Dictionary<ZDOID, HiveState>();

		/// <summary>
		/// Who last took the honey from each hive since its last check, by its ZDO (see NoteTaken)
		/// </summary>
		private static readonly Dictionary<ZDOID, string> takers = new Dictionary<ZDOID, string>();

		/// <summary>
		/// When the next check is due, by Time.time
		/// </summary>
		private static float nextCheck;

		/// <summary>
		/// Forgets the hives checked, for a new run
		/// </summary>
		public static void Clear()
		{
			hives.Clear();
			takers.Clear();
			nextCheck = 0f;
		}

		/// <summary>
		/// Checks the beehives in debug mode while no test run is going, which checks them itself (see TestLog.Update),
		/// and forgets them once debug mode is off or the world is left
		/// </summary>
		public static void Update()
		{
			if (TestLog.On)
			{
				return;
			}
			if (!Player.m_debugMode || ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null)
			{
				if (hives.Count > 0 || takers.Count > 0)
				{
					Clear();
				}
				return;
			}
			Check();
		}

		/// <summary>
		/// Notes who took the honey from a hive, for the line written once a full hive is seen emptied
		/// </summary>
		/// <param name="hive">The hive's ZDO</param>
		/// <param name="who">Who took it, for the log, like "Dag Greycloak at (2430 -2442 40) (Honey)"</param>
		public static void NoteTaken(ZDOID hive, string who)
		{
			takers[hive] = who;
		}

		/// <summary>
		/// Works out how long a hive has stood full, as the checks saw it
		/// </summary>
		/// <param name="hive">The hive's ZDO</param>
		/// <returns>The network time in seconds, or -1 when it isn't known to be full</returns>
		public static double FullFor(ZDOID hive)
		{
			if (ZNet.instance == null || !hives.TryGetValue(hive, out HiveState state) || state.FullSince < 0.0)
			{
				return(-1.0);
			}
			return(ZNet.instance.GetTimeSeconds() - state.FullSince);
		}

		/// <summary>
		/// Puts a stretch of the network time in game hours, by the world's day length
		/// </summary>
		/// <param name="seconds">The stretch, in seconds</param>
		/// <returns>The words, like "8.0 game hours"</returns>
		public static string GameHours(double seconds)
		{
			return(GameHours(seconds, ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : DefaultDayLength)));
		}

		/// <summary>
		/// Puts a stretch of the network time in game hours
		/// </summary>
		/// <param name="seconds">The stretch, in seconds</param>
		/// <param name="dayLength">The game day's length, in seconds</param>
		/// <returns>The words, like "8.0 game hours"</returns>
		internal static string GameHours(double seconds, double dayLength)
		{
			double hours = seconds / System.Math.Max(1.0, dayLength) * 24.0;
			return(hours.ToString("F1") + ((hours.ToString("F1") == "1.0") ? " game hour" : " game hours"));
		}

		/// <summary>
		/// Checks every loaded village's beehives once CheckInterval has passed since the last check - called every tick
		/// of the test log, and every frame in debug mode (see Update)
		/// </summary>
		public static void Check()
		{
			if (Time.time < nextCheck)
			{
				return;
			}
			nextCheck = Time.time + CheckInterval;
			foreach (Beehive hive in Object.FindObjectsByType<Beehive>(FindObjectsSortMode.None))
			{
				if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid())
				{
					continue;
				}
				Vector3 position = hive.transform.position;
				Village village = Village.Find(position);
				if (village != null && village.OwnsPiece(position))
				{
					CheckHive(hive, village);
				}
			}
		}

		/// <summary>
		/// Checks one of a village's beehives, and writes what's wrong with it when that's changed since the last check,
		/// or that it's making honey again, and when it fills or is emptied (see CheckFull)
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <param name="village">Its village</param>
		private static void CheckHive(Beehive hive, Village village)
		{
			ZDO zdo = hive.m_nview.GetZDO();
			int level = hive.GetHoneyLevel();
			float product = zdo.GetFloat(ZDOVars.s_product);
			bool known = hives.TryGetValue(zdo.m_uid, out HiveState state);
			if (!known)
			{
				state = new HiveState();
				hives[zdo.m_uid] = state;
			}
			string hiveName = "the beehive at " + Coords.Of(hive.transform.position, "F1") + " in " + TestLog.VillageLabel(village);
			CheckFull(hive, zdo.m_uid, village, state, known, level, hiveName);
			string problem = null;
			string detail = null;
			if (!hive.CheckBiome())
			{
				problem = "outside a biome its bees live in";
				detail = "it stands in the " + Heightmap.FindBiome(hive.transform.position) + ", and its bees live in the " + hive.m_biome;
			}
			else if (!hive.HaveFreeSpace())
			{
				problem = "too covered";
				detail = CoverNote(hive);
			}
			else if (known && Stalled(state.Level, state.Product, level, product, hive.m_maxHoney))
			{
				problem = "its honey not building up";
				detail = "its honey hasn't built up in the " + (Time.time - state.CheckedAt).ToString("F0") + "s since the last check though its bees are happy - " + level + " of " + hive.m_maxHoney + " honey, " + product.ToString("F0") + " of the " + hive.m_secPerUnit.ToString("F0") + "s to the next, " + OwnerNote(zdo);
			}
			state.Level = level;
			state.Product = product;
			state.CheckedAt = Time.time;
			if (problem == state.Problem)
			{
				return;
			}
			if (problem == null)
			{
				Plugin.Log.LogInfo("Hive: " + hiveName + " is making honey again, after being " + state.Problem);
			}
			else
			{
				TestLog.Count("Beehives not making honey, by why", problem);
				Plugin.Log.LogError("Hive: " + hiveName + " isn't making honey, " + problem + " - " + detail);
			}
			state.Problem = problem;
		}

		/// <summary>
		/// Writes a warning as soon as a hive is seen full of honey - noting whether it filled while watched or was full as
		/// it loaded, and who takes the village's honey and what they're doing - and a line once it's emptied, with how
		/// long it stood full and who emptied it
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <param name="id">Its ZDO</param>
		/// <param name="village">Its village</param>
		/// <param name="state">What's known of it from the last check</param>
		/// <param name="known">Whether it was checked before</param>
		/// <param name="level">Its honey now</param>
		/// <param name="hiveName">The hive for the log, like "the beehive at (2430.3 -2440.8 40.2) in Jarlstad at (2450 -2550 36)"</param>
		private static void CheckFull(Beehive hive, ZDOID id, Village village, HiveState state, bool known, int level, string hiveName)
		{
			double now = ZNet.instance.GetTimeSeconds();
			bool full = (level >= hive.m_maxHoney);
			if (full && state.FullSince < 0.0)
			{
				state.FullSince = now;
				string how = (known ? "filled while watched" : "already full as it loaded");
				TestLog.Count("Beehives not making honey, by why", "full of honey");
				TestLog.Count("Beehives full, by how", how);
				Plugin.Log.LogWarning("Hive: " + hiveName + " isn't making honey, full of honey, " + how + " - " + level + " of " + hive.m_maxHoney + " honey; " + VillageLife.DescribeHoneyTakers(village));
			}
			else if (!full && state.FullSince >= 0.0)
			{
				string who = (takers.TryGetValue(id, out string taker) ? "by " + taker : "with no viking noted taking its honey");
				TestLog.Count("Full beehives emptied, by who", (takers.ContainsKey(id) ? "a viking" : "none noted"));
				Plugin.Log.LogInfo("Hive: " + hiveName + " was emptied after standing full for " + GameHours(now - state.FullSince) + ", " + who + " - " + level + " honey now");
				state.FullSince = -1.0;
			}
			takers.Remove(id);
		}

		/// <summary>
		/// Checks whether a hive's honey has stopped building up between two checks - it isn't full, and neither its
		/// honey nor how far its next honey has got has moved, which every update of a hive making honey moves (see
		/// Beehive.UpdateBees)
		/// </summary>
		/// <param name="lastLevel">Its honey at the last check</param>
		/// <param name="lastProduct">How far its next honey had got at the last check, in seconds</param>
		/// <param name="level">Its honey now</param>
		/// <param name="product">How far its next honey has got now, in seconds</param>
		/// <param name="maxHoney">The most honey it holds</param>
		/// <returns>True when it has stopped</returns>
		internal static bool Stalled(int lastLevel, float lastProduct, int level, float product, int maxHoney)
		{
			return(level < maxHoney && level == lastLevel && product == lastProduct);
		}

		/// <summary>
		/// Describes for the log how covered a hive is and what covers it - the share of the game's cover rays blocked
		/// against the most its bees allow, how far out they reach, from the shortest to the longest (see
		/// CoverRays.Reach), whether it's under a roof, and what the rays hit, the most first
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <returns>The words, like "62% blocked around it within 30-52m, more than the 25% its bees allow, under a roof -
		/// by wood_roof 9, the ground 4, stone_wall_4x2 3"</returns>
		private static string CoverNote(Beehive hive)
		{
			Vector3 point = hive.m_coverPoint.position;
			Cover.GetCoverForPoint(point, out float cover, out bool roof, CoverRays.StartOut);
			return(cover.ToString("P0") + " blocked around it within " + CoverRays.Reach.ToString("F0") + "-" + CoverRays.FarReach.ToString("F0") + "m, more than the " + hive.m_maxCover.ToString("P0") + " its bees allow, " + (roof ? "under a roof" : "open above") + " - by " + CoverRays.ListHits(CoverRays.CountHits(CoverRays.Cast(point)), CoverListed));
		}

		/// <summary>
		/// Describes for the log who owns a hive's ZDO, since only its owner moves its honey on (see Beehive.UpdateBees)
		/// </summary>
		/// <param name="zdo">The hive's ZDO</param>
		/// <returns>The words, like "owned by this client"</returns>
		private static string OwnerNote(ZDO zdo)
		{
			long owner = zdo.GetOwner();
			if (owner == 0L)
			{
				return("owned by no one");
			}
			return((owner == ZDOMan.GetSessionID()) ? "owned by this client" : "owned by peer " + owner);
		}
	}
}
