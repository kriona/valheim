using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Kriona.Areas;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Extra logging for a test run spent watching a village get by on its own, started and stopped with the
	/// vv_testlog command (see TestLogCommand) - the time and the game's day on every line, why each viking died and
	/// the hits it took before, a snapshot of every village and viking every SnapshotInterval seconds, raids starting and
	/// ending, vikings leaving the village, ending up under the ground, in the water, badly hurt, hungry with no food or
	/// with broken gear, creatures killed around the village, beehives not making honey (see HiveWatch), loot that
	/// despawned before a viking put it away, each kind
	/// of exception once, and frames that hitch, where the time goes with each snapshot (see PerfLog), the groups of vikings the server keeps on the road with each snapshot,
	/// every village's resources each game day (see ResourceLedger), what each city's coins came in from and went out to
	/// (see GoldLedger), what each city viking did over its workday as it
	/// goes to bed (see VillageLife.LogWorkdayTick) - and totals of what the vikings did and what
	/// happened to them, written with each snapshot and as the run ends
	/// </summary>
	/// <remarks>
	/// It all runs on the client that owns the vikings, which is the only one that knows what they're doing. The totals
	/// count from when the run started. Every line the plugin writes while a run is going goes to BepInEx's log and to
	/// the run's own file too, which is named by a number so no earlier run's file is written over. The file is written
	/// to disk with each snapshot and as the run ends - by the command, on leaving the world or as the game closes
	/// </remarks>
	internal static class TestLog
	{
		/// <summary>
		/// The folder in BepInEx's the runs' files are saved in
		/// </summary>
		private const string FolderName = "VikingVillagesTestLog";

		/// <summary>
		/// Seconds between checks on the vikings and raids, and between snapshots
		/// </summary>
		private const float TickInterval = 1f;
		private const float SnapshotInterval = 900f;

		/// <summary>
		/// Whether a run is going
		/// </summary>
		private static bool running;

		/// <summary>
		/// Whether the run has no village yet, and waits to take up the first one near the player, as it's set up
		/// </summary>
		private static bool runAdopting;

		/// <summary>
		/// The run's village as it's named in the file, the biome it's in, and the file the run is saved to
		/// </summary>
		private static string runVillage;
		private static string runBiome;
		private static string runFile;

		/// <summary>
		/// The warning that the run's city no longer lines up with its plan, found as the run started (see
		/// CityPlanCheck), or null
		/// </summary>
		private static string runCityWarning;

		/// <summary>
		/// The plugin's BepInEx log, whose lines are copied to the run's file, and the file being written while a run is
		/// going
		/// </summary>
		private static BepInEx.Logging.ManualLogSource source;
		private static StreamWriter writer;
		private static readonly object writerLock = new object();

		/// <summary>
		/// When the run started, and the game's day and time it started at
		/// </summary>
		private static DateTime runStarted;
		private static string runStartedGame;

		/// <summary>
		/// How long a frame takes to count as a hitch, and how long after a hitch line no other is written, keeping the
		/// longest hitch of that time for the next line instead, in seconds
		/// </summary>
		private const float HitchTime = 0.25f;
		private const float HitchQuiet = 10f;

		/// <summary>
		/// How far past a village's edge a creature's death still counts as near the village, in meters
		/// </summary>
		private const float KillReach = 20f;

		/// <summary>
		/// When the next check and the next snapshot are due, by Time.time
		/// </summary>
		private static float nextTick;
		private static float nextSnapshot;

		/// <summary>
		/// The frames since the last snapshot - how many, how long they took together, the longest, and how many hitched
		/// </summary>
		private static int frames;
		private static float frameTime;
		private static float worstFrame;
		private static int hitches;

		/// <summary>
		/// When TimeFrame last timed a frame, as a Stopwatch timestamp, or 0 before the run's first frame
		/// </summary>
		private static long frameEndedAt;

		/// <summary>
		/// Which hitches are written, by Time.unscaledTime (see SlowLines), started anew with each run
		/// </summary>
		private static SlowLines hitchLines = new SlowLines(HitchQuiet, "hitches");

		/// <summary>
		/// Each kind of exception seen (see ExceptionKey) and how many times it came up again since the last snapshot
		/// </summary>
		private static readonly Dictionary<string, int> exceptionRepeats = new Dictionary<string, int>();

		/// <summary>
		/// Whether an exception is being written, so a line the log itself sends back to Unity isn't taken up again
		/// </summary>
		private static bool writingException;

		/// <summary>
		/// What the vikings did and what happened to them, counted since the run started
		/// </summary>
		private static TestTotals totals = new TestTotals();

		/// <summary>
		/// The viking whose village life is running, set by VillageLife.Idle while it runs, so what's counted meanwhile
		/// is added to what it made or brought in during its workday too (see VillageLife.LogWorkdayCount) - null while
		/// none is
		/// </summary>
		internal static VillageLife Working;

		/// <summary>
		/// The raids on, by the farm of the village they're on
		/// </summary>
		private static readonly Dictionary<Vector3, RaidWatch> raids = new Dictionary<Vector3, RaidWatch>();

		/// <summary>
		/// The zombie vikings already written as coming near a village this run (see CheckZombies)
		/// </summary>
		private static readonly HashSet<ZDOID> zombiesSeen = new HashSet<ZDOID>();

		/// <summary>
		/// What's kept of a raid on a village while it's on, for the line when it ends
		/// </summary>
		private class RaidWatch
		{
			public float StartedAt;
			public int Vikings;
			public int VikingDeaths;
			public int Kills;
		}

		/// <summary>
		/// Whether a run is going, which is when the test log writes and counts
		/// </summary>
		public static bool On
		{
			get
			{
				return(running);
			}
		}

		/// <summary>
		/// Starts taking up Unity's exceptions, which are only written while a run is going
		/// </summary>
		/// <param name="log">The plugin's BepInEx log, whose lines are copied to a run's file</param>
		public static void Start(BepInEx.Logging.ManualLogSource log)
		{
			source = log;
			Application.logMessageReceived += OnUnityLog;
		}

		/// <summary>
		/// Ends the run as the game closes, and stops taking up Unity's exceptions
		/// </summary>
		public static void Stop()
		{
			EndRun("as the game closed");
			Application.logMessageReceived -= OnUnityLog;
		}

		/// <summary>
		/// Starts a run, with the totals from nothing, creating its file with a header and copying the plugin's lines to
		/// it from now on, then writing a first snapshot to start from. A run started with no village near takes up the
		/// first village set up near the player, so the village's generation and setup are in its file
		/// </summary>
		/// <param name="village">The village the player is in or near, or null when there's none yet</param>
		/// <param name="position">Where the player stands, for the biome when there's no village</param>
		/// <returns>The file the run is saved to</returns>
		public static string BeginRun(Village village, Vector3 position)
		{
			Vector3 at = ((village != null) ? village.Farm : position);
			Heightmap.Biome biome = ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetBiome(at) : Heightmap.Biome.None);
			runAdopting = (village == null);
			runVillage = ((village != null) ? VillageLabel(village) : "no village yet, started at " + Coords.Of(position));
			runBiome = ((biome != Heightmap.Biome.None) ? biome.ToString() : "Unknown");
			runStarted = DateTime.Now;
			runStartedGame = GameTime();
			string folder = Path.Combine(BepInEx.Paths.BepInExRootPath, FolderName);
			Directory.CreateDirectory(folder);
			runFile = FreeFile(folder, File.Exists);
			lock (writerLock)
			{
				writer = new StreamWriter(runFile, false, new UTF8Encoding(false));
				writer.WriteLine("Viking Villages test run of " + runVillage + ", in the " + runBiome);
				writer.WriteLine("Started: " + runStarted.ToString("yyyy-MM-dd HH:mm:ss") + ", game " + runStartedGame);
				writer.WriteLine();
			}
			if (source != null)
			{
				source.LogEvent += OnLogLine;
			}
			running = true;
			totals = new TestTotals();
			frames = 0;
			frameTime = 0f;
			worstFrame = 0f;
			hitches = 0;
			hitchLines = new SlowLines(HitchQuiet, "hitches");
			frameEndedAt = 0L;
			ScriptLog.Start();
			PerfLog.Clear();
			FrameLog.Start();
			exceptionRepeats.Clear();
			raids.Clear();
			zombiesSeen.Clear();
			FightLog.Clear();
			PenWatch.Clear();
			HiveWatch.Clear();
			BoatLog.Forget();
			FoodLedger.Clear();
			GoldLedger.Clear();
			CityOrderLog.Clear();
			CityWatchLog.Clear();
			ResourceLedger.Clear();
			GoalLedger.Clear();
			VillageCountWait.Clear();
			VillageLife.ForgetFoodLow();
			nextTick = 0f;
			nextSnapshot = Time.time + SnapshotInterval;
			foreach (VillageLife life in VillageLife.All)
			{
				if (life != null)
				{
					life.LogReset();
				}
			}
			Plugin.Log.LogInfo("Test run started in " + runVillage + ", in the " + runBiome + ", saving to " + runFile);
			// A city checked before the run has its warning only in BepInEx's log, so every city is checked again
			CityPlanCheck.Forget();
			runCityWarning = CityPlanCheck.Check(village);
			PerfLog.ReportCollector();
			ScriptLog.ReportStart();
			Snapshot();
			return(runFile);
		}

		/// <summary>
		/// Ends the run, when one is going, writing its totals and closing its file
		/// </summary>
		/// <param name="how">How it ended, for the log</param>
		public static void EndRun(string how)
		{
			// First, so the game's player loop and the scripts are clear of the run's timing whatever goes wrong after
			FrameLog.Stop();
			ScriptLog.Stop();
			if (running)
			{
				WriteKeptHitch(true);
				TestLogSlow.WriteKept(true);
				foreach (VillageLife life in VillageLife.All)
				{
					if (life != null)
					{
						life.LogWorkdayEnd();
					}
				}
				PerfLog.Report();
				PieceGone.WriteSum();
				MageShieldLog.WriteRest();
				WriteTotals("as the run ended " + how);
				Plugin.Log.LogInfo("Test run ended " + how + ", saved to " + runFile);
			}
			running = false;
			if (source != null)
			{
				source.LogEvent -= OnLogLine;
			}
			lock (writerLock)
			{
				if (writer == null)
				{
					return;
				}
				try
				{
					writer.WriteLine();
					writer.WriteLine("Ended: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ", game " + GameTime() + ", after " + (DateTime.Now - runStarted).TotalMinutes.ToString("F0") + " minutes");
					writer.Dispose();
				}
				catch (Exception exception)
				{
					source?.LogWarning("Couldn't finish the test run's file " + runFile + ": " + exception.Message);
				}
				writer = null;
			}
		}

		/// <summary>
		/// How far the game runs things from the middle of the player's zone, in zones, the way ZNetScene's
		/// PointInsideActiveArea judges it - out to this far in a square, and with a near simulation distance of 2 that
		/// isn't the classic one, no farther than RoundReach in a circle too
		/// </summary>
		private const float RoundReach = 1.75f;

		/// <summary>
		/// How far across the square the game runs things in reaches from the middle of the player's zone, in zones, the
		/// way ZNetScene's PointInsideActiveArea judges it
		/// </summary>
		/// <param name="nearDistance">The near simulation distance, in zones</param>
		/// <returns>The reach</returns>
		internal static float SquareReach(int nearDistance)
		{
			return((nearDistance == 1) ? 1f : 1.5f);
		}

		/// <summary>
		/// Measures how far a point is from another across a square, seen from above - the farther of the two ways along
		/// the ground, the way the game measures its simulated area
		/// </summary>
		/// <param name="middle">The square's middle</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters</returns>
		internal static float SquareDistance(Vector3 middle, Vector3 point)
		{
			return(Mathf.Max(Mathf.Abs(point.x - middle.x), Mathf.Abs(point.z - middle.z)));
		}

		/// <summary>
		/// Measures how far a point is past the edge of the nearest of some circles, seen from above
		/// </summary>
		/// <param name="circles">Each circle's middle and radius</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters - less than 0 inside one, float.MaxValue with no circles</returns>
		internal static float PastCircles(List<KeyValuePair<Vector3, float>> circles, Vector3 point)
		{
			float nearest = float.MaxValue;
			foreach (KeyValuePair<Vector3, float> circle in circles)
			{
				nearest = Mathf.Min(nearest, AreaCircles.DistanceXZ(circle.Key, point) - circle.Value);
			}
			return(nearest);
		}

		/// <summary>
		/// Measures how far a point is past the edge of the nearest of some squares of the same size, across the square
		/// (see SquareDistance)
		/// </summary>
		/// <param name="middles">Each square's middle</param>
		/// <param name="reach">How far each square reaches from its middle, in meters</param>
		/// <param name="point">The point</param>
		/// <returns>The distance, in meters - less than 0 inside one, float.MaxValue with no squares</returns>
		internal static float PastSquares(List<Vector3> middles, float reach, Vector3 point)
		{
			float nearest = float.MaxValue;
			foreach (Vector3 middle in middles)
			{
				nearest = Mathf.Min(nearest, SquareDistance(middle, point) - reach);
			}
			return(nearest);
		}

		/// <summary>
		/// Describes a distance past an edge for the log
		/// </summary>
		/// <param name="past">How far past the edge, in meters - less than 0 inside it</param>
		/// <returns>The description, like "12m past" or "5m inside"</returns>
		internal static string PastOrInside(float past)
		{
			return(((past > 0f) ? past.ToString("F0") + "m past" : Mathf.Abs(past).ToString("F0") + "m inside"));
		}

		/// <summary>
		/// Describes where a point stands against the area the game runs things in around this client's player - how far
		/// it is from the middle of the player's zone, against how far the area reaches, and where the player is - then
		/// against what this client runs through the Viking wards and cities it reaches (see DescribeWardArea) and the
		/// village its player is in (see DescribeCover)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The description</returns>
		public static string DescribeSimulatedArea(Vector3 point)
		{
			if (ZNet.instance == null || ZoneSystem.instance == null)
			{
				return("the simulated area isn't known");
			}
			Vector3 middle = ZoneSystem.GetZonePos(ZoneSystem.GetZone(ZNet.instance.GetReferencePosition()));
			SimulationDistance distance = ZNet.instance.GetSyncedSimulationDistance();
			float zoneSize = ZoneSystem.instance.m_zoneSize;
			string text = SquareDistance(middle, point).ToString("F0") + "m out on a square reaching " + (SquareReach(distance.NearSimulationDistance) * zoneSize).ToString("F0") + "m";
			if (distance.NearSimulationDistance == 2 && !distance.IsClassic)
			{
				text += " and " + Utils.DistanceXZ(middle, point).ToString("F0") + "m out on a circle reaching " + (RoundReach * zoneSize).ToString("F0") + "m";
			}
			Player player = Player.m_localPlayer;
			text += ", from " + Coords.Of(middle) + ", the middle of the zone " + ((player != null) ? "of the player at " + Coords.Of(player.transform.position) : "this client runs around");
			return(text + "; " + DescribeWardArea(point, SquareReach(distance.NearSimulationDistance) * zoneSize) + "; " + DescribeCover(point));
		}

		/// <summary>
		/// Describes where a point stands against what this client runs through the Viking wards and cities it reaches
		/// (see AreaRunner.Local) - how far past the circles of the cities run whole and the squares around the wards it
		/// is, whether it's in a village they leave out, and whether its zone is among those they load, where everything
		/// is made though only what's in a circle or square is run
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far the square around each ward reaches from the middle of its zone, in meters</param>
		/// <returns>The description</returns>
		private static string DescribeWardArea(Vector3 point, float reach)
		{
			AreaRunner.Area area = AreaRunner.Local();
			if (area.Centers.Count == 0 && area.Whole.Count == 0)
			{
				return("no Viking ward or city reached");
			}
			List<string> parts = new List<string>();
			if (area.Whole.Count > 0)
			{
				parts.Add(PastOrInside(PastCircles(area.Whole, point)) + " the nearest of the " + area.Whole.Count + " city circles run whole");
			}
			if (area.Centers.Count > 0)
			{
				List<Vector3> middles = area.Centers.ConvertAll((Vector3 center) => ZoneSystem.GetZonePos(ZoneSystem.GetZone(center)));
				parts.Add(PastOrInside(PastSquares(middles, reach, point)) + " the square around the nearest of the " + area.Centers.Count + " wards reached");
			}
			if (AreaCircles.InAny(area.Excluded, point))
			{
				parts.Add("in a village the wards leave out");
			}
			bool loaded = AreaCircles.InZones(area.ZoneSet, area.Excluded, ZoneSystem.GetZone(point), point);
			parts.Add("its zone " + (loaded ? "among" : "not among") + " the " + area.Zones.Count + " zones they load");
			return("through the wards: " + string.Join(", ", parts));
		}

		/// <summary>
		/// Describes where a point stands against the village this client's player is in, whose ground this client runs
		/// as far as it's loaded (see VillageSimulation.CoversRun)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The description</returns>
		private static string DescribeCover(Vector3 point)
		{
			if (ZDOMan.instance == null || !VillageSimulation.LocalCover(out Vector3 middle, out float radius))
			{
				return("the player in no village, so no cover");
			}
			float reach = radius + VillageSimulation.CoverMargin;
			bool covered = VillageSimulation.CoversRun(point, ZNet.instance.GetReferencePosition(), ZDOMan.GetSessionID());
			return("cover: " + PastOrInside(AreaCircles.DistanceXZ(middle, point) - reach) + " the " + reach.ToString("F0") + "m around the middle of the village the player is in, at " + Coords.Of(middle) + " - " + (covered ? "run here through it" : "not run through it"));
		}

		/// <summary>
		/// Names a village for the run's file, its status and its lines
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Its name and where its farm stands</returns>
		internal static string VillageLabel(Village village)
		{
			string name = VillageNames.Get(village);
			return(((name.Length > 0) ? name + " at " : "the village at ") + Coords.Of(village.Farm));
		}

		/// <summary>
		/// Takes up the first village near the player for a run started with none - or, on a dedicated server, which has
		/// no player, near where the server runs the world (see ServerVillageRun)
		/// </summary>
		private static void Adopt()
		{
			Player player = Player.m_localPlayer;
			Vector3 at = ((player != null) ? player.transform.position : ZNet.instance.GetReferencePosition());
			Village village = Village.Find(at);
			if (village == null)
			{
				return;
			}
			runAdopting = false;
			runVillage = VillageLabel(village);
			Plugin.Log.LogInfo("Test run took up " + runVillage + ", as it was set up near " + ((player != null) ? "the player" : "where the server runs the world"));
		}

		/// <summary>
		/// Copies a line the plugin wrote to the run's file, with its level, and the time in front of it when the line
		/// doesn't start with it already (see StampedLog)
		/// </summary>
		/// <param name="sender">The log</param>
		/// <param name="args">The line</param>
		private static void OnLogLine(object sender, BepInEx.Logging.LogEventArgs args)
		{
			WriteLine(args.Level, ((args.Data != null) ? args.Data.ToString() : ""));
		}

		/// <summary>
		/// Writes a line to the run's file, when one is going, with its level, and the time in front of it when the line
		/// doesn't start with it already (see StampedLog)
		/// </summary>
		/// <param name="level">The line's level</param>
		/// <param name="text">The line</param>
		internal static void WriteLine(BepInEx.Logging.LogLevel level, string text)
		{
			lock (writerLock)
			{
				if (writer == null)
				{
					return;
				}
				writer.WriteLine("[" + level + "] " + (IsStamped(text) ? text : Stamp() + text));
			}
		}

		/// <summary>
		/// Writes an info line to the run's file alone, when one is going, the way the plugin's info lines are written
		/// there - for the snapshot's, the totals' and the perf report's lines, hundreds at a time, which would hold up the
		/// frame they're written in going through the BepInEx console and LogOutput.log as well
		/// </summary>
		/// <param name="text">The line</param>
		internal static void WriteInfo(string text)
		{
			WriteLine(BepInEx.Logging.LogLevel.Info, text);
		}

		/// <summary>
		/// Checks whether a line starts with the time, the way Stamp writes it, like "[14:02:37 "
		/// </summary>
		/// <param name="text">The line</param>
		/// <returns>True when it does</returns>
		internal static bool IsStamped(string text)
		{
			if (text == null || text.Length < 10 || text[0] != '[' || text[3] != ':' || text[6] != ':' || text[9] != ' ')
			{
				return(false);
			}
			foreach (int index in StampDigits)
			{
				if (!char.IsDigit(text[index]))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Where the digits of the time stand in a line that starts with it, like "[14:02:37 " (see IsStamped)
		/// </summary>
		private static readonly int[] StampDigits = { 1, 2, 4, 5, 7, 8 };

		/// <summary>
		/// Writes what's been copied to the run's file out to disk
		/// </summary>
		private static void Flush()
		{
			lock (writerLock)
			{
				try
				{
					writer?.Flush();
				}
				catch (Exception exception)
				{
					source?.LogWarning("Couldn't write the test run's file " + runFile + ": " + exception.Message);
				}
			}
		}

		/// <summary>
		/// Describes the run going, for the command
		/// </summary>
		/// <returns>The description</returns>
		public static string Status()
		{
			if (!running)
			{
				return("No test run is going - vv_testlog start begins one in the village you're in, or for the next one set up near you");
			}
			return("Testing " + runVillage + ", in the " + runBiome + ", for " + (DateTime.Now - runStarted).TotalMinutes.ToString("F0") + " minutes, saving to " + runFile);
		}

		/// <summary>
		/// The file the run is saved to
		/// </summary>
		public static string RunFile
		{
			get
			{
				return(runFile);
			}
		}

		/// <summary>
		/// The warning that the city the run started in no longer lines up with its plan, or null when it does, the run
		/// started in no city or the city couldn't be checked yet
		/// </summary>
		public static string RunCityWarning
		{
			get
			{
				return(runCityWarning);
			}
		}

		/// <summary>
		/// Checks each loaded city not checked yet this run against its plan (see CityPlanCheck)
		/// </summary>
		private static void CheckPlans()
		{
			foreach (Village village in Village.Loaded())
			{
				CityPlanCheck.Check(village);
			}
		}

		/// <summary>
		/// Finds the first name for a run's file that's free, numbered from 1
		/// </summary>
		/// <param name="folder">The folder the files are in</param>
		/// <param name="exists">Checks whether a file is there</param>
		/// <returns>The path, like "testlog-1.log" in the folder</returns>
		internal static string FreeFile(string folder, Func<string, bool> exists)
		{
			for (int number = 1; ; number++)
			{
				string path = Path.Combine(folder, "testlog-" + number + ".log");
				if (!exists(path))
				{
					return(path);
				}
			}
		}

		/// <summary>
		/// Writes the game's day and time of day
		/// </summary>
		/// <returns>Like "day 41 22:10", or "unknown" outside a world</returns>
		private static string GameTime()
		{
			if (EnvMan.instance == null || ZNet.instance == null)
			{
				return("unknown");
			}
			return("day " + EnvMan.instance.GetDay() + " " + Clock(DayClock.Now()));
		}

		/// <summary>
		/// Times the frame, writes the longest hitch and the slowest lists and updates kept once their quiet stretch is
		/// over (see WriteKeptHitch and TestLogSlow.WriteKept), ends the run as the world is left, and every TickInterval takes up a village for a run that
		/// has none yet and checks on the cities' plans (see CheckPlans), the raids, the zombie vikings coming near villages, the livestock getting out of
		/// their pens (see PenWatch), the beehives not making honey (see HiveWatch), the villages due their day's food,
		/// gold and resource lines (see FoodLedger, GoldLedger and ResourceLedger), the cities' work orders and watch (see
		/// CityOrderLog and CityWatchLog) and the vikings this client runs, and every
		/// SnapshotInterval writes a snapshot
		/// </summary>
		public static void Update()
		{
			if (!On)
			{
				return;
			}
			if (ZNet.instance == null || ZNetScene.instance == null || ZDOMan.instance == null)
			{
				EndRun("on leaving the world");
				return;
			}
			TimeFrame();
			WriteKeptHitch(false);
			TestLogSlow.WriteKept(false);
			Guarded(FightLog.Update);
			if (Time.time < nextTick)
			{
				return;
			}
			nextTick = Time.time + TickInterval;
			if (runAdopting)
			{
				Guarded(Adopt);
			}
			Guarded(CheckPlans);
			Guarded(CheckRaids);
			Guarded(CheckZombies);
			Guarded(PenWatch.Check);
			Guarded(HiveWatch.Check);
			Guarded(VillageLife.CheckFoodLow);
			Guarded(FoodLedger.CheckDay);
			Guarded(GoldLedger.CheckDay);
			Guarded(CityOrderLog.Check);
			Guarded(CityWatchLog.Check);
			Guarded(ResourceLedger.CheckDay);
			Guarded(GoalLedger.Check);
			foreach (VillageLife life in new List<VillageLife>(VillageLife.All))
			{
				if (life != null)
				{
					Guarded(life.LogRunner);
					Guarded(life.LogCheck);
				}
			}
			if (Time.time >= nextSnapshot)
			{
				nextSnapshot = Time.time + SnapshotInterval;
				Guarded(Snapshot);
			}
		}

		/// <summary>
		/// Runs one of the test log's checks, so a check that throws costs only itself rather than every check after it
		/// - its exception is taken up like any other (see Caught)
		/// </summary>
		/// <param name="check">The check</param>
		private static void Guarded(Action check)
		{
			try
			{
				check();
			}
			catch (Exception exception)
			{
				Caught(exception);
			}
		}

		/// <summary>
		/// Hands an exception the test log caught to Unity's log, so OnUnityLog writes it the first time and counts it
		/// after that, like the exceptions nothing catches
		/// </summary>
		/// <param name="exception">The exception</param>
		internal static void Caught(Exception exception)
		{
			Debug.LogException(exception);
		}

		/// <summary>
		/// Describes one part of a snapshot or of a day's line, or says it couldn't when describing it throws, handing
		/// the exception on
		/// </summary>
		/// <param name="describe">Describes the part</param>
		/// <param name="part">The part's name, like "food"</param>
		/// <param name="caught">Takes up the exception when describing throws, like Caught</param>
		/// <returns>The description, or the part's name and the exception's kind, ending in a line break</returns>
		internal static string Described(Func<string> describe, string part, Action<Exception> caught)
		{
			try
			{
				return(describe());
			}
			catch (Exception exception)
			{
				caught(exception);
				return(part + ": couldn't be described - " + exception.GetType().Name + "\n");
			}
		}

		/// <summary>
		/// Adds to a total, while the test log is on, and to the workday of the viking whose village life is running,
		/// when there is one (see Working)
		/// </summary>
		/// <param name="category">The category, like "Jobs started"</param>
		/// <param name="key">What's counted, like the kind of job</param>
		/// <param name="amount">How much to add</param>
		public static void Count(string category, string key, double amount = 1.0)
		{
			if (!On || amount == 0.0)
			{
				return;
			}
			totals.Add(category, key, amount);
			if (Working != null)
			{
				Working.LogWorkdayCount(category, key, amount);
			}
		}

		/// <summary>
		/// Names an item for the log and the totals, as players see it
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its name</returns>
		public static string ItemName(ItemDrop.ItemData item)
		{
			if (item == null || item.m_shared == null)
			{
				return("nothing");
			}
			return((Localization.instance != null) ? Localization.instance.Localize(item.m_shared.m_name) : item.m_shared.m_name);
		}

		/// <summary>
		/// Writes the totals, a line for each category, and how the fights went (see FightLog), to the run's file alone
		/// (see WriteInfo)
		/// </summary>
		/// <param name="when">When they're written, for the first line</param>
		private static void WriteTotals(string when)
		{
			double minutes = (DateTime.Now - runStarted).TotalMinutes;
			WriteInfo("Totals " + when + ", over the " + minutes.ToString("F0") + " minutes since " + runStarted.ToString("HH:mm:ss") + ":");
			foreach (string line in totals.Lines())
			{
				WriteInfo("Totals - " + line);
			}
			FightLog.Write();
		}

		/// <summary>
		/// Gets what goes in front of each line - the time of day and the game's day and time, while a run is going
		/// </summary>
		/// <returns>The stamp, ending in a space, or "" while no run is going</returns>
		public static string Stamp()
		{
			if (!On)
			{
				return("");
			}
			return("[" + DateTime.Now.ToString("HH:mm:ss") + " " + GameTime() + "] ");
		}

		/// <summary>
		/// Writes the time of day the game's day has reached as hours and minutes
		/// </summary>
		/// <param name="fraction">How far through the day it is, 0 at midnight and 0.5 at noon</param>
		/// <returns>The time, like "06:30"</returns>
		internal static string Clock(float fraction)
		{
			int minutes = Mathf.FloorToInt(Mathf.Repeat(fraction, 1f) * 1440f) % 1440;
			return((minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00"));
		}

		/// <summary>
		/// Names a creature and where it is, for the log - a viking by its name
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="format">How to write its position</param>
		/// <returns>The name and position</returns>
		public static string Name(Character character, string format = "F0")
		{
			if (character == null)
			{
				return("nothing");
			}
			return(Label(character) + " at " + Coords.Of(character.transform.position, format));
		}

		/// <summary>
		/// Names a viking from its ZDO, for the log
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>Its name, or "a viking" when it has none</returns>
		public static string Name(ZDO zdo)
		{
			string name = VikingNames.Get(zdo);
			return((name.Length > 0) ? name : "a viking");
		}

		/// <summary>
		/// Names a creature, for the log - a player by their name, a viking by its name, and anything else by its prefab,
		/// marked as a zombie or tamed when it is
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>The name</returns>
		public static string Label(Character character)
		{
			if (character is Player player)
			{
				return("player " + player.GetPlayerName());
			}
			if (VikingCore.IsPlayerLikeViking(character))
			{
				string name = VikingNames.Get(character);
				return((name.Length > 0) ? name : "a nameless viking");
			}
			string prefab = Utils.GetPrefabName(character.gameObject);
			if (VikingCore.IsZombieViking(character))
			{
				string name = VikingNames.Get(character);
				return(prefab + ((name.Length > 0) ? " '" + name + "'" : ""));
			}
			if (ZombieState.IsZombie(character))
			{
				return(prefab + " (zombie)");
			}
			return(prefab + (character.IsTamed() ? " (tamed)" : ""));
		}

		/// <summary>
		/// Describes where a hit came from and how much it dealt - who dealt it, with its stars when it has any, or what
		/// kind of hit it was when no one did
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>The description</returns>
		public static string Source(HitData hit)
		{
			Character attacker = hit.GetAttacker();
			int stars = ((attacker != null) ? attacker.GetLevel() - 1 : 0);
			string starred = ((stars > 0) ? ", " + stars + ((stars == 1) ? " star" : " stars") : "");
			return(Dealer(hit) + starred + " (" + hit.m_hitType + ", " + hit.GetTotalDamage().ToString("F1") + " damage)");
		}

		/// <summary>
		/// Names who dealt a hit - a player or viking by name, and a creature by its prefab
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>The name, or "no one" for a hit from no creature</returns>
		private static string Dealer(HitData hit)
		{
			Character attacker = hit.GetAttacker();
			if (attacker != null)
			{
				return(Label(attacker));
			}
			if (!hit.m_attacker.IsNone())
			{
				ZDO zdo = ZDOMan.instance.GetZDO(hit.m_attacker);
				GameObject prefab = ((zdo != null) ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null);
				return((prefab != null) ? prefab.name : "something no longer there");
			}
			return("no one");
		}

		/// <summary>
		/// Names where a hit came from for the totals - the kind of creature that dealt it, or the kind of hit when no
		/// creature did, like a fall or drowning
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>The name</returns>
		private static string SourceKey(HitData hit)
		{
			Character attacker = hit.GetAttacker();
			if (attacker != null)
			{
				if (attacker.IsPlayer())
				{
					return("players");
				}
				if (VikingCore.IsPlayerLikeViking(attacker))
				{
					return("vikings");
				}
				return(Utils.GetPrefabName(attacker.gameObject));
			}
			if (!hit.m_attacker.IsNone())
			{
				return(Dealer(hit));
			}
			return(hit.m_hitType.ToString());
		}

		/// <summary>
		/// Notes a hit a PC viking took, for the hits listed when it dies, and writes a fall that hurt it, with where it
		/// fell from (see VillageLife.LogFall), and a hit by a monster it keeps clear of (see VillageLife.LogKiteHit)
		/// </summary>
		/// <param name="character">The creature hit</param>
		/// <param name="hit">The hit, after its modifiers</param>
		/// <param name="before">Its health before the hit</param>
		public static void OnHit(Character character, HitData hit, float before)
		{
			if (!On || !VikingCore.IsPlayerLikeViking(character))
			{
				return;
			}
			VillageLife life = character.GetComponent<VillageLife>();
			if (life == null)
			{
				return;
			}
			float after = Mathf.Max(0f, character.GetHealth());
			Count("Damage taken by vikings", SourceKey(hit), before - after);
			life.NoteHit(Source(hit) + " at " + Coords.Of(character.transform.position, "F1") + ", " + before.ToString("F0") + " -> " + after.ToString("F0") + "/" + character.GetMaxHealth().ToString("F0"));
			if (hit.m_hitType == HitData.HitType.Fall && character is LivingVikingBody body)
			{
				life.LogFall(body.LastFall, before, after);
			}
			life.LogKiteHit(hit.GetAttacker(), before, after);
			if (hit.m_pushForce > 0f)
			{
				life.WatchFling(hit, Source(hit));
			}
		}

		/// <summary>
		/// Writes a creature's death - a PC viking's with why it died and how it was doing, and any other creature's
		/// in or near a village with what killed it - and counts it toward a raid on the village, and notes it for whoever
		/// was hunting it (see VillageLife.NotePreyDied)
		/// </summary>
		/// <param name="character">The creature dying</param>
		public static void OnDeath(Character character)
		{
			if (!On || character == null || character.m_nview == null || !character.m_nview.IsValid() || character.IsPlayer())
			{
				return;
			}
			VillageLife.NotePreyDied(character);
			HitData hit = character.m_lastHit;
			Character burner = FightDamage.KillerOf(character, hit);
			string cause = ((hit != null) ? "last hit by " + Source(hit) : "no hit noted") + ((burner != null) ? ", most of it from " + Label(burner) : "");
			if (VikingCore.IsPlayerLikeViking(character))
			{
				VillageLife life = character.GetComponent<VillageLife>();
				// A viking thrown to its death is written as flung first, though its second isn't up
				if (life != null)
				{
					life.LogFling();
				}
				string report = ((life != null) ? life.DeathReport() : "");
				Plugin.Log.LogWarning("Death: " + Name(character) + " died - " + cause + report);
				Count("Viking deaths by cause", (hit != null) ? SourceKey(hit) : "unknown");
				Count("Viking deaths by job", (life != null) ? life.LogJobName() : "no village life");
				if (VillageRespawn.FarmOf(character, out Vector3 farm) && raids.TryGetValue(farm, out RaidWatch raid))
				{
					raid.VikingDeaths++;
					Count("Raids", "viking deaths in them");
				}
				return;
			}
			Vector3 position = character.transform.position;
			Village village = Village.Find(position);
			if (village == null || village.DistanceOutside(position) > KillReach)
			{
				return;
			}
			string where = (village.Contains(position) ? " in" : " near");
			Plugin.Log.LogInfo("Kill: " + Name(character) + where + " the village at " + Coords.Of(village.Farm) + " - " + cause);
			Character killer = ((burner != null) ? burner : hit?.GetAttacker());
			bool byViking = (killer != null && VikingCore.IsPlayerLikeViking(killer));
			Count(byViking ? "Killed by vikings" : "Killed near villages by others", Utils.GetPrefabName(character.gameObject));
			VillageLife killerLife = (byViking ? killer.GetComponent<VillageLife>() : null);
			if (killerLife != null)
			{
				killerLife.LogWorkdayKill(Utils.GetPrefabName(character.gameObject));
			}
			if (raids.TryGetValue(village.Farm, out RaidWatch watch))
			{
				watch.Kills++;
				Count("Raids", "creatures killed in them");
			}
		}

		/// <summary>
		/// Writes loot that despawned before a viking put it away, with why they left it, and counts it
		/// </summary>
		/// <param name="left">The loot and why it was left (see VillageLife.LootLeftReport)</param>
		public static void OnDespawn(VillageLife.LootLeft left)
		{
			Plugin.Log.LogWarning("Despawned: " + left.Report);
			Count("Loot despawned, by why it was left", left.Reason, left.Stack);
			Count("Loot despawned, by item", left.Item, left.Stack);
		}

		/// <summary>
		/// Gets how long a frame took, from the last call's timestamp to this one's, so it covers the same window as the
		/// wear and AI time taken with it
		/// </summary>
		/// <param name="last">The last call's Stopwatch timestamp, or 0 when there was none</param>
		/// <param name="now">This call's Stopwatch timestamp</param>
		/// <param name="frequency">Stopwatch ticks per second</param>
		/// <param name="fallback">The seconds to give when there was no last call, like Time.unscaledDeltaTime</param>
		/// <returns>The frame's length, in seconds</returns>
		internal static float FrameSeconds(long last, long now, long frequency, float fallback)
		{
			return((last > 0L && frequency > 0L) ? (float)((double)(now - last) / frequency) : fallback);
		}

		/// <summary>
		/// Starts a hitch's line, up to the note of how many hitches it was the longest of (see SlowLines)
		/// </summary>
		/// <param name="seconds">How long the frame took, in seconds</param>
		/// <param name="at">When it ended, like "23:52:52 day 2 11:32", for a line written later, or null for one written at
		/// once</param>
		/// <returns>Like "Hitch: a frame took 1770ms at 23:52:52 day 2 11:32"</returns>
		internal static string HitchHead(float seconds, string at)
		{
			return("Hitch: a frame took " + (seconds * 1000f).ToString("F0") + "ms" + ((at != null) ? " at " + at : ""));
		}

		/// <summary>
		/// Writes the longest hitch kept since the last hitch line once HitchQuiet seconds have passed since it, or at once
		/// as the run ends
		/// </summary>
		/// <param name="ending">Whether the run is ending</param>
		private static void WriteKeptHitch(bool ending)
		{
			string hitch = hitchLines.Take(Time.unscaledTime, ending);
			if (hitch != null)
			{
				Plugin.Log.LogWarning(hitch);
			}
		}

		/// <summary>
		/// Times the frame for the snapshot, from the last call to this one, and writes a hitch - at once after a quiet
		/// stretch, or as the longest of those in the HitchQuiet seconds after a line, with when it came (see SlowLines) -
		/// with how much of it the game spent updating its pieces' wear and support (see TestLogWearPatch) and the
		/// vikings' AI (see PerfLog) - both added up over the same window - the garbage collections that fell in it and the
		/// managed heap
		/// </summary>
		private static void TimeFrame()
		{
			double wear = TestLogSlow.TakeWearTime();
			double vikings = PerfLog.EndFrame();
			long now = System.Diagnostics.Stopwatch.GetTimestamp();
			float frame = FrameSeconds(frameEndedAt, now, System.Diagnostics.Stopwatch.Frequency, Time.unscaledDeltaTime);
			frameEndedAt = now;
			frames++;
			frameTime += frame;
			worstFrame = Mathf.Max(worstFrame, frame);
			// Loading screens hitch on their own
			if (frame < HitchTime || Player.m_localPlayer == null)
			{
				return;
			}
			hitches++;
			Count("Game", "hitches");
			int collections = PerfLog.FrameCollections;
			if (collections > 0)
			{
				Count("Game", "hitches with a garbage collection in them");
			}
			SlowLines.Outcome outcome = hitchLines.Note(frame, Time.unscaledTime);
			if (outcome == SlowLines.Outcome.Count)
			{
				return;
			}
			string tail = " - " + VillageLife.All.Count + " vikings and " + ((ZNetScene.instance != null) ? ZNetScene.instance.m_instances.Count : 0) + " objects loaded, " + (wear * 1000.0).ToString("F0") + "ms of it updating the pieces' wear and support and " + (vikings * 1000.0).ToString("F0") + "ms the vikings' AI" + TestLogSlow.CollectionNote(collections) + " - " + PerfLog.HeapNow();
			if (outcome == SlowLines.Outcome.Keep)
			{
				hitchLines.Keep(frame, HitchHead(frame, DateTime.Now.ToString("HH:mm:ss") + " " + GameTime()), tail);
				return;
			}
			Plugin.Log.LogWarning(HitchHead(frame, null) + tail);
		}

		/// <summary>
		/// Writes each zombie viking the first time it comes within KillReach of a village this run - its stars, health,
		/// weapon and armor, and whether it's a night spawn that leaves at dawn, which tells one of the world's night
		/// zombies from a village's dead risen or one from an abandoned house or a body pile - counting each by which
		/// </summary>
		private static void CheckZombies()
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character.IsDead() || !VikingCore.IsZombieViking(character) || character.m_nview == null || !character.m_nview.IsValid())
				{
					continue;
				}
				ZDOID id = character.GetZDOID();
				if (zombiesSeen.Contains(id))
				{
					continue;
				}
				Vector3 position = character.transform.position;
				Village village = Village.Find(position);
				if (village == null || village.DistanceOutside(position) > KillReach)
				{
					continue;
				}
				zombiesSeen.Add(id);
				int stars = character.GetLevel() - 1;
				string starred = ((stars > 0) ? stars + ((stars == 1) ? " star" : " stars") : "no stars");
				MonsterAI ai = character.GetBaseAI() as MonsterAI;
				bool night = (ai != null && ai.DespawnInDay());
				string where = (village.Contains(position) ? " in" : " near");
				Plugin.Log.LogInfo("Zombie: " + Name(character) + " came" + where + " the village at " + Coords.Of(village.Farm) + " - " + starred + ", health " + character.GetHealth().ToString("F0") + "/" + character.GetMaxHealth().ToString("F0") + ", wielding " + ZombieWeapon(character) + ", armor " + character.GetBodyArmor().ToString("F0") + ", " + (night ? "a night spawn that leaves at dawn" : "not a night spawn, so it stays past dawn"));
				Count("Zombie vikings near villages", night ? "night spawns" : "not night spawns");
			}
		}

		/// <summary>
		/// Describes the weapon a zombie viking has in its hands, for the log
		/// </summary>
		/// <param name="character">The zombie viking</param>
		/// <returns>The weapon's name and quality, or "its fists"</returns>
		private static string ZombieWeapon(Character character)
		{
			Humanoid humanoid = character as Humanoid;
			ItemDrop.ItemData weapon = ((humanoid != null) ? humanoid.GetCurrentWeapon() : null);
			ItemDrop.ItemData fists = ((humanoid != null && humanoid.m_unarmedWeapon != null) ? humanoid.m_unarmedWeapon.m_itemData : null);
			if (weapon == null || weapon == fists)
			{
				return("its fists");
			}
			return(ItemName(weapon) + " q" + weapon.m_quality);
		}

		/// <summary>
		/// Writes raids starting and ending on the loaded villages, and ends those on villages that unloaded
		/// </summary>
		private static void CheckRaids()
		{
			HashSet<Vector3> loaded = new HashSet<Vector3>();
			foreach (Village village in Village.Loaded())
			{
				Vector3 farm = village.Farm;
				loaded.Add(farm);
				bool on = VillageRaids.On(village);
				raids.TryGetValue(farm, out RaidWatch raid);
				if (on && raid == null)
				{
					int vikings = village.Vikings().Count;
					raids[farm] = new RaidWatch { StartedAt = Time.time, Vikings = vikings };
					Count("Raids", "started");
					Plugin.Log.LogWarning("Raid: started on the village at " + Coords.Of(farm) + ", with " + vikings + " vikings loaded - " + Flatten(VillageRaids.Describe(village)));
				}
				else if (!on && raid != null)
				{
					EndRaid(farm, raid, "ended", village.Vikings().Count.ToString());
				}
			}
			foreach (Vector3 farm in new List<Vector3>(raids.Keys))
			{
				if (!loaded.Contains(farm))
				{
					EndRaid(farm, raids[farm], "stopped being watched as the village unloaded", "unknown");
				}
			}
		}

		/// <summary>
		/// Writes a raid's end and stops watching it
		/// </summary>
		/// <param name="farm">The farm of the village it was on</param>
		/// <param name="raid">The raid</param>
		/// <param name="how">How it ended</param>
		/// <param name="vikings">How many vikings are loaded now</param>
		private static void EndRaid(Vector3 farm, RaidWatch raid, string how, string vikings)
		{
			raids.Remove(farm);
			Count("Minutes", "in raids", (Time.time - raid.StartedAt) / 60f);
			Plugin.Log.LogWarning("Raid: " + how + " on the village at " + Coords.Of(farm) + " after " + (Time.time - raid.StartedAt).ToString("F0") + "s - " + raid.VikingDeaths + " vikings died, " + raid.Kills + " creatures killed in or near it, " + vikings + " vikings loaded now, " + raid.Vikings + " at the start");
		}

		/// <summary>
		/// Writes a line on how the game runs - frames, hitches, objects and exceptions since the last one - then one for
		/// each loaded village and each viking this client has loaded, and then the totals, and writes the run's file out
		/// to disk - then how long it took, and how long its villages and vikings took by their own parts (see
		/// SnapshotClock). Its info lines go to the run's file alone (see WriteInfo)
		/// </summary>
		private static void Snapshot()
		{
			long started = System.Diagnostics.Stopwatch.GetTimestamp();
			float average = ((frames > 0) ? frameTime / frames : 0f);
			string fps = ((average > 0f) ? (1f / average).ToString("F0") : "?");
			WriteInfo("Snapshot: " + fps + " fps on average, slowest frame " + (worstFrame * 1000f).ToString("F0") + "ms, " + hitches + " hitches - " + ZDOMan.instance.NrOfObjects() + " ZDOs, " + ZNetScene.instance.m_instances.Count + " objects loaded, " + ItemDrop.s_instances.Count + " items lying loaded, " + VillageLife.All.Count + " vikings loaded - " + PlayerPlace());
			frames = 0;
			frameTime = 0f;
			worstFrame = 0f;
			hitches = 0;
			Guarded(WriteSounds);
			long[] parts = new long[SnapshotParts.Length];
			int part = 0;
			long at = System.Diagnostics.Stopwatch.GetTimestamp();
			parts[part++] = at - started;
			Guarded(PerfLog.Report);
			at = SnapshotPart(parts, ref part, at);
			foreach (KeyValuePair<string, int> entry in exceptionRepeats)
			{
				if (entry.Value > 0)
				{
					Plugin.Log.LogWarning("Snapshot: this exception came up " + entry.Value + " more times - " + entry.Key);
				}
			}
			foreach (string key in new List<string>(exceptionRepeats.Keys))
			{
				exceptionRepeats[key] = 0;
			}
			at = SnapshotPart(parts, ref part, at);
			long[] villageParts = new long[SnapshotClock.VillageParts.Length];
			SnapshotClock.Begin(villageParts);
			foreach (Village village in Village.Loaded())
			{
				string line = "Snapshot of the village at " + Coords.Of(village.Farm) + ": " + DescribeVillage(village);
				SnapshotClock.Switch(SnapshotClock.VillageWriting);
				WriteInfo(line);
				SnapshotClock.Switch(-1);
			}
			SnapshotClock.End();
			at = SnapshotPart(parts, ref part, at);
			long[] vikingParts = new long[SnapshotClock.VikingParts.Length];
			SnapshotClock.Begin(vikingParts);
			foreach (VillageLife life in VillageLife.All)
			{
				if (life != null)
				{
					SnapshotClock.Switch(SnapshotClock.VikingSummaryRest);
					string line = "Snapshot of " + life.LogName() + ": " + Described(life.LogSnapshot, "summary", Caught);
					SnapshotClock.Switch(SnapshotClock.VikingWriting);
					WriteInfo(line);
					SnapshotClock.Switch(-1);
				}
			}
			SnapshotClock.End();
			at = SnapshotPart(parts, ref part, at);
			Guarded(() =>
			{
				string walksBack = VillageLife.DescribeCityReturns();
				if (walksBack.Length > 0)
				{
					WriteInfo("Snapshot of walks back: " + walksBack);
				}
			});
			at = SnapshotPart(parts, ref part, at);
			Guarded(() =>
			{
				foreach (string line in VillageTravel.DescribeQueue())
				{
					WriteInfo("Snapshot of travel: " + line);
				}
			});
			at = SnapshotPart(parts, ref part, at);
			Guarded(() =>
			{
				string neighbors = NeighborNews.Describe();
				if (neighbors.Length > 0)
				{
					WriteInfo("Snapshot of neighbor news: " + neighbors);
				}
			});
			at = SnapshotPart(parts, ref part, at);
			Guarded(() => WriteTotals("so far"));
			at = SnapshotPart(parts, ref part, at);
			Flush();
			at = SnapshotPart(parts, ref part, at);
			long frequency = System.Diagnostics.Stopwatch.Frequency;
			WriteInfo("Timing: snapshot took " + DescribeSnapshotTime(at - started, SnapshotParts, parts, frequency));
			WriteInfo("Timing: snapshot's villages took " + DescribeSnapshotTime(parts[System.Array.IndexOf(SnapshotParts, "villages")], SnapshotClock.VillageParts, villageParts, frequency));
			WriteInfo("Timing: snapshot's vikings took " + DescribeSnapshotTime(parts[System.Array.IndexOf(SnapshotParts, "vikings")], SnapshotClock.VikingParts, vikingParts, frequency));
		}

		/// <summary>
		/// Writes how many entries the game's list of looping sounds holds and how many different sounds they are, which
		/// match while each is listed once (see LoopingSoundPatch)
		/// </summary>
		private static void WriteSounds()
		{
			if (AudioMan.instance == null)
			{
				return;
			}
			List<ZSFX> sounds = AudioMan.instance.m_loopingSfx;
			WriteInfo("Perf: the game's list of looping sounds holds " + sounds.Count + " entries for " + new HashSet<ZSFX>(sounds).Count + " different sounds");
		}

		/// <summary>
		/// The parts of a snapshot timed for its timing line, in the order it writes them (see Snapshot)
		/// </summary>
		internal static readonly string[] SnapshotParts = { "frames", "perf report", "exceptions", "villages", "vikings", "walks back", "travel", "neighbor news", "totals", "writing out" };

		/// <summary>
		/// Notes how long a part of the snapshot took, from the end of the last part to now
		/// </summary>
		/// <param name="parts">Each part's time, in Stopwatch ticks, by its place in SnapshotParts</param>
		/// <param name="part">The part's place, moved on to the next part's</param>
		/// <param name="since">When the part started, as a Stopwatch timestamp</param>
		/// <returns>Now, as a Stopwatch timestamp, for the next part to start from</returns>
		private static long SnapshotPart(long[] parts, ref int part, long since)
		{
			long now = System.Diagnostics.Stopwatch.GetTimestamp();
			parts[part++] = now - since;
			return(now);
		}

		/// <summary>
		/// Describes how long a snapshot, or a part of it, took and each of its parts, in milliseconds, like "2532ms -
		/// frames 0ms, perf report 12ms, ..."
		/// </summary>
		/// <param name="total">The whole time, in Stopwatch ticks</param>
		/// <param name="names">The parts' names, like SnapshotParts or SnapshotClock.VillageParts</param>
		/// <param name="parts">Each part's time, in Stopwatch ticks, by its place in names</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <returns>The description</returns>
		internal static string DescribeSnapshotTime(long total, string[] names, long[] parts, long frequency)
		{
			System.Text.StringBuilder text = new System.Text.StringBuilder();
			text.Append(SnapshotMilliseconds(total, frequency)).Append("ms -");
			for (int i = 0; i < parts.Length && i < names.Length; i++)
			{
				text.Append((i > 0) ? ", " : " ").Append(names[i]).Append(' ').Append(SnapshotMilliseconds(parts[i], frequency)).Append("ms");
			}
			return(text.ToString());
		}

		/// <summary>
		/// Turns Stopwatch ticks into whole milliseconds, written the same whatever the culture
		/// </summary>
		/// <param name="ticks">The ticks</param>
		/// <param name="frequency">Stopwatch ticks a second</param>
		/// <returns>The milliseconds, as text</returns>
		private static string SnapshotMilliseconds(long ticks, long frequency)
		{
			return((ticks * 1000.0 / frequency).ToString("F0", System.Globalization.CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Describes where the player is for the snapshot, and how far that is from the middle of the village they're in
		/// or near
		/// </summary>
		/// <returns>The description</returns>
		private static string PlayerPlace()
		{
			Player player = Player.m_localPlayer;
			if (player == null)
			{
				return("no player");
			}
			Vector3 position = player.transform.position;
			Village village = Village.Find(position);
			string near = ((village != null) ? ", " + Utils.DistanceXZ(position, village.Farm).ToString("F0") + "m from the middle of " + VillageLabel(village) : "");
			return("the player at " + Coords.Of(position) + near);
		}

		/// <summary>
		/// Describes a village for the snapshot - its debug summary, its food, a city's work orders, its food and gold flows, its chests, the items lying around it and its
		/// pieces - and then each of its fields and pens on a line of its own (see FarmDebug.DescribeFarm), each part
		/// timed for the snapshot's timing line of its villages (see SnapshotClock). A part that throws is written as one
		/// that couldn't be described, leaving the rest (see Described)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The description, on one line, then a line for each field and pen</returns>
		private static string DescribeVillage(Village village)
		{
			string farm = Described(() => FarmDebug.DescribeFarm(village), "fields and pens", Caught).TrimEnd('\n');
			int was = SnapshotClock.Switch(SnapshotClock.VillageSummaryRest);
			string summary = Described(() => VillageDebug.Describe(village), "summary", Caught);
			SnapshotClock.Switch(SnapshotClock.VillageFood);
			summary += Described(() => VillageLife.DescribeFood(village), "food", Caught);
			summary += (village.IsCity() ? Described(() => VillageLife.DescribePlan(village) + "\n", "plan", Caught) : "");
			SnapshotClock.Switch(SnapshotClock.VillageFoodFlow);
			summary += Described(() => FoodLedger.TakeSnapshot(village), "food flow", Caught);
			SnapshotClock.Switch(SnapshotClock.VillageGoldFlow);
			summary += Described(() => GoldLedger.TakeSnapshot(village), "gold flow", Caught);
			SnapshotClock.Switch(SnapshotClock.VillageChests);
			summary += Described(() => VillageLife.DescribeChests(village), "chests", Caught);
			SnapshotClock.Switch(SnapshotClock.VillageLyingLoot);
			summary += Described(() => VillageLife.DescribeLyingLoot(village), "lying loot", Caught);
			SnapshotClock.Switch(SnapshotClock.VillagePieces);
			summary += Described(() => PiecesIn(village), "pieces", Caught);
			SnapshotClock.Switch(was);
			return(Flatten(summary) + ((farm.Length > 0) ? "\n  " + farm.Replace("\n", "\n  ") : ""));
		}

		/// <summary>
		/// Counts the building pieces loaded in a village, to set beside the pieces it has noted (see VillageRecords), and
		/// names those that aren't any of its noted pieces (see DescribeUnnoted)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break</returns>
		private static string PiecesIn(Village village)
		{
			List<Piece> pieces = new List<Piece>();
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece != null && village.Contains(piece.transform.position))
				{
					pieces.Add(piece);
				}
			}
			List<KeyValuePair<string, Vector3>> unnoted = new List<KeyValuePair<string, Vector3>>();
			foreach (Piece piece in VillageRecords.Unnoted(village, pieces))
			{
				unnoted.Add(new KeyValuePair<string, Vector3>(Utils.GetPrefabName(piece.gameObject), piece.transform.position));
			}
			return("Pieces loaded in it: " + pieces.Count + DescribeUnnoted(unnoted) + "\n");
		}

		/// <summary>
		/// How many prefabs of the pieces a village hasn't noted the snapshot names, the most first
		/// </summary>
		internal const int UnnotedListed = 5;

		/// <summary>
		/// Describes the pieces in a village that aren't any of its noted pieces - how many, and up to UnnotedListed of
		/// their prefabs, the most first, each with the spot most of them stand at, to the decimeter, when more than one
		/// does - so pieces piling up in one place show
		/// </summary>
		/// <param name="unnoted">Each piece not noted, by its prefab name and where it stands</param>
		/// <returns>The description, starting ", ", or "" when there are none</returns>
		internal static string DescribeUnnoted(List<KeyValuePair<string, Vector3>> unnoted)
		{
			if (unnoted.Count == 0)
			{
				return("");
			}
			Dictionary<string, Dictionary<Vector3Int, int>> spots = new Dictionary<string, Dictionary<Vector3Int, int>>();
			Dictionary<string, int> counts = new Dictionary<string, int>();
			foreach (KeyValuePair<string, Vector3> piece in unnoted)
			{
				if (!spots.TryGetValue(piece.Key, out Dictionary<Vector3Int, int> byCell))
				{
					byCell = new Dictionary<Vector3Int, int>();
					spots[piece.Key] = byCell;
				}
				Vector3 scaled = piece.Value * 10f;
				Vector3Int cell = new Vector3Int(Mathf.RoundToInt(scaled.x), Mathf.RoundToInt(scaled.y), Mathf.RoundToInt(scaled.z));
				byCell.TryGetValue(cell, out int atCell);
				byCell[cell] = atCell + 1;
				counts.TryGetValue(piece.Key, out int count);
				counts[piece.Key] = count + 1;
			}
			List<KeyValuePair<string, int>> order = new List<KeyValuePair<string, int>>(counts);
			order.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			List<string> parts = new List<string>();
			for (int i = 0; i < order.Count && i < UnnotedListed; i++)
			{
				string part = order[i].Key + " " + order[i].Value;
				KeyValuePair<Vector3Int, int> most = new KeyValuePair<Vector3Int, int>(Vector3Int.zero, 0);
				foreach (KeyValuePair<Vector3Int, int> cell in spots[order[i].Key])
				{
					if (cell.Value > most.Value)
					{
						most = cell;
					}
				}
				if (most.Value > 1)
				{
					part += ", " + most.Value + " of them at (" + (most.Key.x / 10f).ToString("F1") + ", " + (most.Key.y / 10f).ToString("F1") + ", " + (most.Key.z / 10f).ToString("F1") + ")";
				}
				parts.Add(part);
			}
			string more = ((order.Count > UnnotedListed) ? "; " + (order.Count - UnnotedListed) + " more kinds" : "");
			return(", " + unnoted.Count + " of them not noted - " + string.Join("; ", parts) + more);
		}

		/// <summary>
		/// Turns a multi-line description into one line, without its rich text
		/// </summary>
		/// <param name="text">The description</param>
		/// <returns>Its lines, joined by " | "</returns>
		public static string Flatten(string text)
		{
			List<string> lines = new List<string>();
			foreach (string line in text.RemoveRichTextTags().Split('\n'))
			{
				string trimmed = line.Trim();
				if (trimmed.Length > 0)
				{
					lines.Add(trimmed);
				}
			}
			return(string.Join(" | ", lines));
		}

		/// <summary>
		/// Writes each kind of exception Unity logs the first time it comes up, and counts it after that for the snapshot
		/// </summary>
		/// <param name="condition">The exception's message</param>
		/// <param name="stackTrace">Where it was thrown</param>
		/// <param name="type">What kind of log message it is</param>
		private static void OnUnityLog(string condition, string stackTrace, LogType type)
		{
			if (type != LogType.Exception || writingException || !On)
			{
				return;
			}
			Count("Game", "exceptions");
			string key = ExceptionKey(condition, stackTrace);
			if (exceptionRepeats.TryGetValue(key, out int repeats))
			{
				exceptionRepeats[key] = repeats + 1;
				return;
			}
			exceptionRepeats[key] = 0;
			Count("Game", "kinds of exception");
			writingException = true;
			try
			{
				Plugin.Log.LogWarning("Exception, written once and counted in the snapshots after: " + condition + "\n" + (stackTrace ?? "").TrimEnd());
			}
			finally
			{
				writingException = false;
			}
		}

		/// <summary>
		/// Works out what tells one kind of exception from another - its message and the first place in its stack trace
		/// outside UnityEngine, or the first place when every one is UnityEngine's. An exception from a destroyed Unity
		/// object is thrown from UnityEngine's own helpers wherever the code that touched it is, so the place after them
		/// tells those apart
		/// </summary>
		/// <param name="condition">The exception's message</param>
		/// <param name="stackTrace">Where it was thrown</param>
		/// <returns>The key</returns>
		internal static string ExceptionKey(string condition, string stackTrace)
		{
			string first = "";
			string place = "";
			foreach (string line in (stackTrace ?? "").Split('\n'))
			{
				string trimmed = line.Trim();
				if (trimmed.Length == 0)
				{
					continue;
				}
				if (first.Length == 0)
				{
					first = trimmed;
				}
				if (!trimmed.StartsWith("UnityEngine."))
				{
					place = trimmed;
					break;
				}
			}
			if (place.Length == 0)
			{
				place = first;
			}
			return((condition ?? "").Trim() + ((place.Length > 0) ? " @ " + place : ""));
		}
	}
}
