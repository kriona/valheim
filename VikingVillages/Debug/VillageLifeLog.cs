using System.Collections.Generic;
using System.Text;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// What the test log (see TestLog) watches in a viking's life on the client that owns it - leaving the village,
	/// ending up under the ground or in the water, being badly hurt, going hungry with no food in the chests, its gear
	/// breaking, the hits it took before it died - and why loot that despawned was left lying
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many of the viking's last hits are kept for its death line
		/// </summary>
		private const int LogHitsKept = 6;

		/// <summary>
		/// How far past the village's edge the viking has to go to be written as having left it, in meters
		/// </summary>
		private const float LogLeaveMargin = 5f;

		/// <summary>
		/// How far under the ground the viking has to be to be written as under it, in meters
		/// </summary>
		private const float LogUnderDepth = 1f;

		/// <summary>
		/// How far above a point what's under it is looked for, straight down to as far below it (see DescribeUnder), in
		/// meters
		/// </summary>
		private const float LogUnderLook = 1.5f;

		/// <summary>
		/// The layers what's under a point is looked for on - the ground and the solid pieces and things standing on it,
		/// with no creatures - set on first use
		/// </summary>
		private static int logUnderMask;

		/// <summary>
		/// Where each viking stood as it last unloaded, by its ZDO's ID, kept while the test log is on, so the next time
		/// it loads tells where it was left
		/// </summary>
		private static readonly Dictionary<ZDOID, Vector3> logUnloadedAt = new Dictionary<ZDOID, Vector3>();

		/// <summary>
		/// The viking's ZDO's ID, and what the test log noted as it loaded - when, by Time.time, or -1 when the test log
		/// was off, where it stood, what was under it then (see DescribeUnder) and where it stood as it last unloaded -
		/// and whether it was written as sunk into a piece at the last check
		/// </summary>
		private ZDOID logId = ZDOID.None;
		private float logLoadedTime = -1f;
		private Vector3 logLoadedAt;
		private string logLoadedOn = "";
		private string logLastUnloaded = "";
		private bool logInside;

		/// <summary>
		/// Whether the viking's first AI update since it loaded has looked for it standing on top of furniture (see
		/// LogLoadedOnTop)
		/// </summary>
		private bool logTopChecked;

		/// <summary>
		/// The share of its health the viking has to fall below to be written as badly hurt, and climb back to before it
		/// counts as recovered
		/// </summary>
		private const float LogLowShare = 0.3f;
		private const float LogRecoveredShare = 0.6f;

		/// <summary>
		/// Seconds between checks on whether the viking has food, which looks through the village's chests
		/// </summary>
		private const float LogFoodInterval = 10f;

		/// <summary>
		/// The fewest seconds between lines about the viking dropping its job to get off a roof or out of a pen (see
		/// LogEscape)
		/// </summary>
		private const float LogEscapeInterval = 30f;

		/// <summary>
		/// The viking's last hits, each with when it was taken, by Time.time
		/// </summary>
		private readonly List<KeyValuePair<float, string>> logHits = new List<KeyValuePair<float, string>>();

		/// <summary>
		/// How long after a hit that pushes it the viking is watched for being flung, in seconds, and how far across the
		/// ground it has to end up from where it was hit to be written as flung, in meters - farther than it can run in
		/// that time, about 9 meters at full Run skill, so it's thrown rather than running
		/// </summary>
		private const float LogFlingTime = 1f;
		private const float LogFlingDistance = 10f;

		/// <summary>
		/// The hit the viking is watched after for being flung (see WatchFling) - what dealt it and how hard it pushed,
		/// or null when it isn't watched, and the kind of creature that dealt it for the totals - with where it stood and
		/// when, by Time.time, and the farthest it has ended up from there across the ground, and where that was
		/// </summary>
		private string logFlingHit;
		private string logFlingBy;
		private Vector3 logFlingFrom;
		private float logFlingAt;
		private float logFlingFarthest;
		private Vector3 logFlingFarthestAt;

		/// <summary>
		/// What the viking was last written as - out of the village, under the ground, swimming, badly hurt, hungry with
		/// no food - and since when, the farthest it has been out of the village this time, and its health at the last
		/// check, or float.MaxValue before the first
		/// </summary>
		private bool logOutside;
		private float logOutsideSince;
		private float logFarthest;
		private bool logUnder;
		private bool logSwimming;
		private float logSwimmingSince;
		private bool logLow;
		private float logHealth = float.MaxValue;
		private bool logHungry;
		private float logHungrySince;
		private float logFoodCheckAt;

		/// <summary>
		/// When the viking may next be written as dropping its job to get off a roof or out of a pen, by Time.time
		/// </summary>
		private float logEscapeAt;

		/// <summary>
		/// How many seconds the viking goes without fire hurting it before the next time it does is written as a new burn
		/// (see LogBurn)
		/// </summary>
		private const float LogBurnGap = 10f;

		/// <summary>
		/// When fire last hurt the viking, and when the game's motion update last ran for it (see AfterMotion), by
		/// Time.time
		/// </summary>
		private float logBurnAt = float.MinValue;
		private float motionAt;

		/// <summary>
		/// Seconds between checks on whether the viking has got onto a roof, and how many seconds back a hit counts as
		/// having hurt it just now, for the line about it (see LogOnRoof)
		/// </summary>
		private const float LogRoofInterval = 1f;
		private const float LogRoofHurtTime = 10f;

		/// <summary>
		/// Whether the viking stood on a roof at the last check, and when it next checks
		/// </summary>
		private bool logOnRoof;
		private float logRoofCheckAt;

		/// <summary>
		/// The viking's equipped gear that was broken at the last check
		/// </summary>
		private HashSet<ItemDrop.ItemData> logBroken = new HashSet<ItemDrop.ItemData>();

		/// <summary>
		/// The job the viking was last counted as doing, so each one is counted once as it starts
		/// </summary>
		private Job logJob;

		/// <summary>
		/// Who runs the viking, as the test log last saw it, and since when
		/// </summary>
		private Runner logRunner = Runner.Unknown;
		private float logRunnerSince;

		/// <summary>
		/// Who runs a viking - this client, another one, or none, when it's out of every player's simulated area
		/// </summary>
		private enum Runner
		{
			Unknown,
			Here,
			Elsewhere,
			Nobody
		}

		/// <summary>
		/// Where the viking was at the last check, for the meters it walks, and whether that's known yet
		/// </summary>
		private Vector3 logLastPosition;
		private bool logPositioned;

		/// <summary>
		/// The farthest the viking can move between two checks and still count as walking, in meters - more is a
		/// teleport or a respawn
		/// </summary>
		private const float LogWalkMax = 30f;

		/// <summary>
		/// Loot about to despawn that the vikings could have put away, for the test log
		/// </summary>
		internal class LootLeft
		{
			/// <summary>
			/// The line for the log, why the vikings left it in a few words for the totals, its name and how many there
			/// were
			/// </summary>
			public string Report;
			public string Reason;
			public string Item;
			public int Stack;
		}

		/// <summary>
		/// What the viking carries back to the chests left over from crafting, so the totals tell it from loot it found
		/// </summary>
		private readonly HashSet<ItemDrop.ItemData> logLeftovers = new HashSet<ItemDrop.ItemData>();

		/// <summary>
		/// Notes an item the viking carries back to the chests left over from crafting, while the test log is on,
		/// forgetting what it no longer carries
		/// </summary>
		/// <param name="item">The item</param>
		private void LogCraftLeftover(ItemDrop.ItemData item)
		{
			if (!TestLog.On)
			{
				return;
			}
			Inventory inventory = humanoid.GetInventory();
			logLeftovers.RemoveWhere((ItemDrop.ItemData carried) => !inventory.ContainsItem(carried));
			logLeftovers.Add(item);
		}

		/// <summary>
		/// Checks whether loot the viking puts in a chest is left over from crafting, forgetting it
		/// </summary>
		/// <param name="loot">The loot</param>
		/// <returns>True when it is</returns>
		private bool LoggedCraftLeftover(ItemDrop.ItemData loot)
		{
			return(logLeftovers.Remove(loot));
		}

		/// <summary>
		/// Names the viking and where it is, for the log
		/// </summary>
		/// <returns>The name and position</returns>
		public string LogName()
		{
			return(TestLog.Name(humanoid));
		}

		/// <summary>
		/// Forgets what the test log noted about the viking, as a run starts, so the run counts its job and its troubles
		/// from now
		/// </summary>
		public void LogReset()
		{
			logHits.Clear();
			logFlingHit = null;
			logOutside = false;
			logUnder = false;
			logInside = false;
			logSwimming = false;
			logLow = false;
			logHealth = float.MaxValue;
			logHungry = false;
			logFoodCheckAt = 0f;
			logBroken = new HashSet<ItemDrop.ItemData>();
			LogResetGear();
			logJob = null;
			logPositioned = false;
			logRunner = Runner.Unknown;
			workday.Clear();
			workdayTickAt = 0f;
		}

		/// <summary>
		/// Writes the viking changing hands - stopping being run when it's out of every player's simulated area, where
		/// it stands frozen, being run by another client, or being run here again - with where it stands against the
		/// area the game runs around the player
		/// </summary>
		public void LogRunner()
		{
			if (nview == null || !nview.IsValid() || humanoid == null)
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			Runner runner = (nview.IsOwner() ? Runner.Here : (zdo.HasOwner() ? Runner.Elsewhere : Runner.Nobody));
			if (runner == logRunner)
			{
				return;
			}
			Runner was = logRunner;
			float minutes = (Time.time - logRunnerSince) / 60f;
			logRunner = runner;
			logRunnerSince = Time.time;
			if (was == Runner.Unknown)
			{
				return;
			}
			if (was == Runner.Nobody)
			{
				TestLog.Count("Minutes", "frozen, run by nobody", minutes);
			}
			string area = TestLog.DescribeSimulatedArea(transform.position);
			if (runner == Runner.Nobody)
			{
				TestLog.Count("Troubles", "frozen, run by nobody");
				Plugin.Log.LogWarning("Frozen: " + LogName() + " is run by nobody, out of every player's simulated area - " + area + " - " + LogDoing());
			}
			else if (runner == Runner.Elsewhere)
			{
				Plugin.Log.LogInfo("Runner: " + LogName() + " is run by another client now - " + area);
			}
			else
			{
				Plugin.Log.LogInfo("Runner: " + LogName() + " is run by this client again, after " + (minutes * 60f).ToString("F0") + "s " + ((was == Runner.Nobody) ? "frozen" : "run by another client") + " - " + area);
			}
		}

		/// <summary>
		/// Names the viking's job for the totals, by its kind
		/// </summary>
		/// <returns>The kind, like "Fuel", or "no job"</returns>
		public string LogJobName()
		{
			return(JobName(job));
		}

		/// <summary>
		/// Describes the viking's job for the log, the way its debug hover text does
		/// </summary>
		/// <returns>The description, like "job: Stroll", or "job: none"</returns>
		public string LogJob()
		{
			return("job: " + ((job != null) ? job.Describe() : "none"));
		}

		/// <summary>
		/// Names the viking holding a bed, chair, fire or cooking station, for the village's summary - with what it's
		/// doing when this client runs it
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>The viking, like "Asny at (749, 99, 25) (Cook, ...)", or "" when no viking holds it</returns>
		internal static string ClaimHolder(ZNetView view)
		{
			if (view == null || !view.IsValid())
			{
				return("");
			}
			ZDO zdo = view.GetZDO();
			ZDOID holder = zdo.GetZDOID(ClaimKey);
			if (holder == ZDOID.None || zdo.GetLong(ClaimUntilKey) <= NetTime.Now() || !ClaimantAlive(holder))
			{
				return("");
			}
			foreach (VillageLife life in All)
			{
				if (life != null && life.nview != null && life.nview.IsValid() && life.nview.GetZDO().m_uid == holder)
				{
					return(life.LogName() + " (" + ((life.job != null) ? life.job.Describe() : "no job") + ")");
				}
			}
			return(TestLog.Name((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(holder) : null) + " (not run here)");
		}

		/// <summary>
		/// Writes the viking taking burnt food off a cooking station, with what it did since it took the station on -
		/// its last trip to a chest, or none - and counts the pieces by that
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="burnt">How many burnt pieces came off</param>
		/// <param name="afterTrip">Whether it went to a chest since it took the station on</param>
		/// <param name="trip">What it did since it took the station on, for the line</param>
		private void LogBurnt(CookingStation station, int burnt, bool afterTrip, string trip)
		{
			if (burnt <= 0)
			{
				return;
			}
			TestLog.Count("Burnt taken off, by the cook's last trip", (afterTrip ? "after a trip to a chest" : "no trip to a chest"), burnt);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Burnt: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") took " + burnt + ((burnt == 1) ? " burnt piece" : " burnt pieces") + " off " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - " + trip);
			}
		}

		/// <summary>
		/// Names a kind of job for the totals - its class without "Job" at the end, or what its mod calls it for one another
		/// mod added
		/// </summary>
		/// <param name="kind">The job</param>
		/// <returns>The kind, like "Fuel", or "no job"</returns>
		private static string JobName(Job kind)
		{
			if (kind == null)
			{
				return("no job");
			}
			if (kind is AddedJob added)
			{
				return(added.Name);
			}
			string name = kind.GetType().Name;
			return(name.EndsWith("Job") ? name.Substring(0, name.Length - 3) : name);
		}

		/// <summary>
		/// Counts the viking's job as started the first time it carries it on
		/// </summary>
		private void LogJobTick()
		{
			if (job == logJob || !TestLog.On)
			{
				return;
			}
			logJob = job;
			TestLog.Count("Jobs started", JobName(job));
		}

		/// <summary>
		/// Counts a job ending, as finished or as given up or interrupted before it was, and the time spent on it, and adds
		/// it to a city viking's workday (see LogWorkdayEnded)
		/// </summary>
		/// <param name="ending">The job</param>
		/// <param name="done">Whether it finished</param>
		private void LogJobStopped(Job ending, bool done)
		{
			if (!TestLog.On)
			{
				return;
			}
			string name = JobName(ending);
			TestLog.Count(done ? "Jobs finished" : "Jobs stopped before finishing", name);
			TestLog.Count("Minutes spent on jobs", name, (Time.time - ending.StartedAt) / 60f);
			LogWorkdayEnded(ending, done);
		}

		/// <summary>
		/// Counts the viking's job as interrupted, by the job and why, as it's interrupted (see Interrupt)
		/// </summary>
		/// <param name="why">Why it's interrupted, like "a pen"</param>
		private void LogInterrupt(string why)
		{
			if (job == null || !TestLog.On)
			{
				return;
			}
			TestLog.Count("Jobs interrupted, by why", JobName(job) + " - " + why);
		}

		/// <summary>
		/// Writes the viking dropping its job to get off a roof or out of a pen, just before it does - once every
		/// LogEscapeInterval at most, and only when it has a job to drop
		/// </summary>
		/// <param name="what">What it gets off or out of, like "out of a pen"</param>
		/// <param name="toward">Where it walks to get there</param>
		/// <param name="rallyFrom">For the village's rally point, what it is (see Village.RallyPoint), which adds how it
		/// stands (see RallyNote), or null for anywhere else</param>
		/// <param name="note">More about why it gets out, like where its path toward the open ground ends (see
		/// PenPathNote), or null</param>
		private void LogEscape(string what, Vector3 toward, string rallyFrom = null, string note = null)
		{
			if (job == null || !(TestLog.On || Player.m_debugMode) || Time.time < logEscapeAt)
			{
				return;
			}
			logEscapeAt = Time.time + LogEscapeInterval;
			float below = transform.position.y - toward.y;
			string rally = ((rallyFrom != null) ? " - " + RallyNote(toward, rallyFrom) : "");
			Plugin.Log.LogInfo("Escape: " + TestLog.Name(humanoid, "F1") + " drops its job: " + job.Describe() + ", for " + (Time.time - job.StartedAt).ToString("F0") + "s, to get " + what + ", walking to " + Coords.Of(toward, "F1") + ", " + Utils.DistanceXZ(transform.position, toward).ToString("F1") + "m away and " + Mathf.Abs(below).ToString("F1") + "m " + ((below >= 0f) ? "lower" : "higher") + rally + ((note != null) ? "; " + note : ""));
		}

		/// <summary>
		/// Describes for the log where the path from a viking taken for penned toward the open ground ends (see
		/// PenPaths.WhereItEnds) - whether it's whole, partial or not found, where it ends and how far that is from
		/// the viking and the open ground, how far its end lies from the nearest navmesh tile edge and how long ago the
		/// tiles either side of that edge were built, the tiles over the ground around the viking that FreeSpot looks
		/// over, whether the viking stands in one of its village's pens or fenced in, and how long ago the zones under it
		/// and the open ground were loaded here (see ZonesLoadedNote) - so a viking shut in a pen can be told from one cut
		/// off where two tiles meet, or on tiles built before everything around them had loaded
		/// </summary>
		/// <param name="open">The open ground it gets out to (see PenOpenGround)</param>
		/// <param name="where">Set to where the path ends, for the totals</param>
		/// <returns>The description</returns>
		private string PenPathNote(Vector3 open, out string where)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			Pathfinding.AgentSettings settings = ((pathfinding != null) ? pathfinding.GetSettings(Pathfinding.AgentType.Humanoid) : null);
			if (settings == null)
			{
				where = "no navmesh";
				return("no navmesh to look for its path on");
			}
			Vector3 feet = transform.position;
			NavMeshPathStatus status = PathStatus(feet, open, new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask }, out Vector3 end);
			float size = pathfinding.m_tileSize;
			float edge = CityWallTops.TileEdgeDistance(end, size);
			NavmeshPoints.TilesAcrossEdge(end, size, out Vector2Int near, out Vector2Int far);
			bool inPen = InOwnPen(feet);
			bool fenced = Village.FencedIn(feet);
			where = PenPaths.WhereItEnds(status != NavMeshPathStatus.PathInvalid, status == NavMeshPathStatus.PathComplete, inPen || fenced, edge);
			string pen = "the viking " + (inPen ? "in one of the village's pens" : "in none of the village's pens") + " and " + (fenced ? "fenced in" : "not fenced in");
			return("its path toward the open ground " + StatusName(status) + ", " + where + ", ending at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(feet, end).ToString("F1") + "m from the viking and " + Utils.DistanceXZ(end, open).ToString("F1") + "m short of the open ground, " + edge.ToString("F1") + "m from the edge between tile " + near + " (" + NavmeshPoints.DescribeTile(near, Pathfinding.AgentType.Humanoid) + ") and tile " + far + " (" + NavmeshPoints.DescribeTile(far, Pathfinding.AgentType.Humanoid) + "); over the ground within " + FreeReach.ToString("F0") + "m of the viking, " + NavmeshPoints.DescribeTiles(feet, FreeReach, -1f, Pathfinding.AgentType.Humanoid) + "; " + pen + "; " + ZonesLoadedNote(open, "the open ground's", false));
		}

		/// <summary>
		/// Checks whether a spot lies inside the fence of one of the viking's village's pens, as its farm planned them
		/// (see FarmPens.EnclosureReach)
		/// </summary>
		/// <param name="ground">The spot, on the ground</param>
		/// <returns>True when it does</returns>
		private bool InOwnPen(Vector3 ground)
		{
			if (village == null)
			{
				return(false);
			}
			foreach (FarmPens.Pen pen in village.Pens)
			{
				if (FarmPens.EnclosureReach(pen, ground) > 0f)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Describes for the log how long ago this game found loaded the zones under the viking and a spot, and the
		/// village's rally point (see VillageRespawn.DescribeZoneLoaded) - so a navmesh tile built soon after its ground
		/// loaded, before all that stands on it had arrived, shows
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="spotName">What the spot is, possessive, like "the spot's"</param>
		/// <param name="withRally">True to add the zone under the village's rally point</param>
		/// <returns>The description, like "the zones loaded here: the viking's 40s ago, the spot's 40s ago"</returns>
		private string ZonesLoadedNote(Vector3 spot, string spotName, bool withRally)
		{
			string rally = ((withRally && village != null) ? ", the rally point's " + VillageRespawn.DescribeZoneLoaded(village.RallyPoint()) : "");
			return("the zones loaded here: the viking's " + VillageRespawn.DescribeZoneLoaded(transform.position) + ", " + spotName + " " + VillageRespawn.DescribeZoneLoaded(spot) + rally);
		}

		/// <summary>
		/// Describes the village's rally point for the log - what it is, how far it is from the navmesh, whether this
		/// game keeps it and the viking's spot loaded (see VillageSimulation.KeptHere) and the navmesh tiles over it
		/// </summary>
		/// <param name="rally">The rally point</param>
		/// <param name="from">What it is (see Village.RallyPoint)</param>
		/// <returns>The description, like "the rally point beside the fire at ..., on the navmesh 0.1m off, ..."</returns>
		private string RallyNote(Vector3 rally, string from)
		{
			string navmesh = (NavmeshPoints.FindValidPoint(out Vector3 onMesh, rally, FreeStep, Pathfinding.AgentType.Humanoid) ? "on the navmesh " + Vector3.Distance(rally, onMesh).ToString("F1") + "m off" : "with no navmesh within " + FreeStep.ToString("F1") + "m");
			bool feetKept = VillageSimulation.KeptHere(transform.position);
			bool rallyKept = VillageSimulation.KeptHere(rally);
			string kept = ((feetKept && rallyKept) ? "both it and the viking's spot kept loaded" : (feetKept ? "it" : (rallyKept ? "the viking's spot" : "both it and the viking's spot")) + " not kept loaded");
			return("the rally point " + from + ", " + navmesh + ", " + kept + ", " + NavmeshPoints.DescribeTiles(rally, 0f, -1f, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// How far from the middle of a city's gateway someone counts as standing in it, for the log, in meters
		/// </summary>
		private const float LogGatewayReach = 4f;

		/// <summary>
		/// Writes a city viking that has been walking back into where its profession keeps it for CityReturnNoteAfter
		/// seconds - where it set off from and heads, the job it was walked back from and where that job was walking it
		/// (see NoteCityReturnJob), what moves it, how long it has got no nearer, whether it waits at a
		/// door, the vikings in its way ahead and who stands in the city's gateway nearest it - and counts it among the
		/// troubles
		/// </summary>
		private void LogLongCityReturn()
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			TestLog.Count("Troubles", "walking back to where its profession keeps it for " + CityReturnNoteAfter.ToString("F0") + "s");
			Vector3 position = transform.position;
			string held = ((stuckSince > 0f) ? ", no nearer for " + (Time.time - stuckSince).ToString("F0") + "s" : "");
			string door = (VikingDoors.IsWaiting(humanoid) ? ", waiting at a door" : "");
			Plugin.Log.LogInfo("Walk back: " + TestLog.Name(humanoid, "F1") + " has walked back toward where its profession keeps it for " + (Time.time - cityReturnSince).ToString("F0") + "s, from " + Coords.Of(cityReturnFrom, "F1") + " to " + Coords.Of(cityReturnTo, "F1") + ", " + Utils.DistanceXZ(position, cityReturnTo).ToString("F1") + "m away, moved by " + mover + held + door + " - " + DescribeInWayAhead(position) + "; " + DescribeGateway(position) + ((cityReturnJobWalk != null) ? "; walked back " + cityReturnJobWalk : ""));
		}

		/// <summary>
		/// Writes a city viking whose job has asked CityRefusalsNoteAfter times in a row to walk somewhere its profession
		/// keeps it from (see CityRefuses) - its job, where it stands, the spot and its range - and counts it among the
		/// troubles, by job
		/// </summary>
		/// <param name="target">The spot it last asked to walk to</param>
		private void LogCityRefusals(Vector3 target)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			TestLog.Count("Troubles", "walks kept inside the city " + CityRefusalsNoteAfter + " times in a row, " + LogJobName());
			Plugin.Log.LogInfo("City range: " + TestLog.Name(humanoid, "F1") + " (" + LogJob() + ", moved by " + mover + ") was kept from " + CityRefusalsNoteAfter + " walks in a row, to " + Coords.Of(target, "F1") + ", " + Utils.DistanceXZ(transform.position, target).ToString("F1") + "m away, outside where its profession keeps it (" + CityRangeNow() + ")");
		}

		/// <summary>
		/// Describes the vikings standing in the viking's way ahead, toward where it's walking next (see InWayAhead), for
		/// the log
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <returns>The description, like "in its way Kol at (...) (job: Watch)"</returns>
		private string DescribeInWayAhead(Vector3 position)
		{
			Vector3 heading = walkToward - position;
			heading.y = 0f;
			if (heading.sqrMagnitude < 0.01f)
			{
				return("no way ahead noted");
			}
			heading.Normalize();
			List<string> ahead = new List<string>();
			foreach (VillageLife other in All)
			{
				if (other != null && other != this && InWayAhead(position, heading, other.transform.position))
				{
					ahead.Add(TestLog.Name(other.humanoid, "F1") + " (" + other.LogDoing() + ")");
				}
			}
			return((ahead.Count > 0) ? "in its way " + string.Join(", ", ahead) : "no one in its way");
		}

		/// <summary>
		/// Describes who stands in the gateway of the viking's city nearest it, within LogGatewayReach of its middle, for
		/// the log
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <returns>The description, like "the gate at (...), 12.0m away, has in its gateway Kol at (...)"</returns>
		private string DescribeGateway(Vector3 position)
		{
			if (village == null || !village.IsCity() || !CityGates.NearestGate(village, position, out Vector3 gate))
			{
				return("no city gate found");
			}
			List<string> standing = new List<string>();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character != humanoid && !character.IsDead() && Utils.DistanceXZ(character.transform.position, gate) <= LogGatewayReach)
				{
					standing.Add(TestLog.Name(character, "F1"));
				}
			}
			string who = ((standing.Count > 0) ? "in its gateway " + string.Join(", ", standing) : "no one in its gateway");
			return("the gate at " + Coords.Of(gate, "F1") + ", " + Utils.DistanceXZ(position, gate).ToString("F1") + "m away, has " + who);
		}

		/// <summary>
		/// Describes the city vikings this client runs that are walking back into where their profession keeps them, for
		/// the snapshot - how many, and each with how long it has walked back and where it heads
		/// </summary>
		/// <returns>The line, or an empty string when no city is loaded</returns>
		public static string DescribeCityReturns()
		{
			bool anyCity = false;
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity())
				{
					anyCity = true;
					break;
				}
			}
			if (!anyCity)
			{
				return("");
			}
			List<string> walking = new List<string>();
			foreach (VillageLife life in All)
			{
				if (life != null && life.cityReturning)
				{
					walking.Add(TestLog.Name(life.humanoid, "F1") + " for " + (Time.time - life.cityReturnSince).ToString("F0") + "s, from " + Coords.Of(life.cityReturnFrom, "F1") + " to " + Coords.Of(life.cityReturnTo, "F1") + ", moved by " + life.mover);
				}
			}
			string count = walking.Count + " city vikings walking back into where their profession keeps them";
			return((walking.Count > 0) ? count + " - " + string.Join("; ", walking) : count);
		}

		/// <summary>
		/// Writes the viking getting onto a roof, checked every LogRoofInterval while the test log or debug mode is on -
		/// once each time it newly stands on one, with its job, what moved it there, its target, whether it's alerted and
		/// whether it was hurt in the last LogRoofHurtTime seconds - and counts it by whether it was fighting, alerted,
		/// hurt or calm, and what moved it - left out in a city, whose vikings walk its roofs (see VikingCore.AvoidsRoofs)
		/// </summary>
		/// <param name="moved">What moved the viking this AI update</param>
		private void LogOnRoof(string moved)
		{
			if (!(TestLog.On || Player.m_debugMode) || Time.time < logRoofCheckAt || ai == null || OfCity())
			{
				return;
			}
			logRoofCheckAt = Time.time + LogRoofInterval;
			bool onRoof = (attachPoint == null && NavmeshRoofs.OnRoof(transform.position));
			if (onRoof == logOnRoof)
			{
				return;
			}
			logOnRoof = onRoof;
			if (!onRoof)
			{
				return;
			}
			Character target = ai.GetTargetCreature();
			bool alerted = ai.IsAlerted();
			bool hurt = (ai.m_timeSinceHurt < LogRoofHurtTime);
			string state = ((target != null) ? "fighting" : (alerted ? "alerted" : (hurt ? "hurt" : "calm")));
			TestLog.Count("Got onto a roof, by how", state + ", " + moved);
			Plugin.Log.LogInfo("Roof: " + TestLog.Name(humanoid, "F1") + " got onto " + RoofPiece(transform.position) + " - job: " + ((job != null) ? job.Describe() : "none") + ", moved by " + moved + ", target: " + ((target != null) ? TestLog.Label(target) + " at " + Coords.Of(target.transform.position) : "none") + ", alerted " + alerted + ", " + (hurt ? "hurt " + ai.m_timeSinceHurt.ToString("F0") + "s ago" : "not hurt in the last " + LogRoofHurtTime.ToString("F0") + "s"));
		}

		/// <summary>
		/// Names the roof piece under a point, with where it stands, for the log
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The piece, like "wood_roof at (5280.0, 33.5, 1642.0)", or "a roof" when none is found</returns>
		private static string RoofPiece(Vector3 point)
		{
			WearNTear roof = NavmeshRoofs.RoofUnder(point);
			return((roof != null) ? Utils.GetPrefabName(roof.gameObject) + " at " + Coords.Of(roof.transform.position, "F1") : "a roof");
		}

		/// <summary>
		/// Writes the viking starting to run out of flames (see UpdateFlames), in test or debug mode, and counts it by
		/// its job and what moved it - how far it stands from the flames' middle and how far they reach, whether it was
		/// making way for another, and its path's next corner, how far that stands from their middle and how long ago
		/// the path was found
		/// </summary>
		/// <param name="middle">The middle of the fire the flames are part of (see FireSafety.FlamesNear)</param>
		/// <param name="reach">How far the flames reach from it, in meters</param>
		private void LogFlames(Vector3 middle, float reach)
		{
			string moved = ((Time.time < makeWayUntil) ? "making way, " : "") + mover;
			TestLog.Count("Ran from the flames, by job and what moved it", LogJobName() + " - " + moved);
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			string corner = "no path corner left";
			if (ai.m_path.Count > 0)
			{
				Vector3 next = ai.m_path[0];
				corner = "its path's next corner at " + Coords.Of(next, "F1") + ", " + Utils.DistanceXZ(next, middle).ToString("F2") + "m from their middle, the path found " + (Time.time - ai.m_lastFindPathTime).ToString("F1") + "s ago";
			}
			Plugin.Log.LogInfo("Flames: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") runs from the flames around " + Coords.Of(middle, "F1") + ", standing " + Utils.DistanceXZ(transform.position, middle).ToString("F2") + "m from their middle with them reaching " + reach.ToString("F1") + "m, moved by " + moved + ", " + corner);
		}

		/// <summary>
		/// Writes the viking getting no farther running out of flames (see StalledInFlames), in test or debug mode, and
		/// counts it by what it does about it - how far it stands from the flames' middle, how long it has been running
		/// and what it does
		/// </summary>
		/// <param name="middle">The middle of the fire the flames are part of (see FireSafety.FlamesNear)</param>
		/// <param name="outcome">What it does, counted, like "turned along the edge"</param>
		/// <param name="what">What it does, written, like "so it turns along their edge toward (5280.0, 33.5, 1642.0)"</param>
		private void LogFlamesStalled(Vector3 middle, string outcome, string what)
		{
			TestLog.Count("Flame escapes blocked, by outcome", outcome);
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Plugin.Log.LogInfo("Flames: " + TestLog.Name(humanoid, "F1") + " is blocked running from the flames around " + Coords.Of(middle, "F1") + ", standing " + Utils.DistanceXZ(transform.position, middle).ToString("F2") + "m from their middle after running " + (Time.time - flameEscapeSince).ToString("F1") + "s, getting no farther for " + (Time.time - flameMoveAt).ToString("F1") + "s, " + what);
		}

		/// <summary>
		/// Writes fire hurting the viking - a fire's flames hitting it or its burning ticking - once for each burn, the
		/// first time and again only after LogBurnGap seconds without, in test or debug mode. It says how far it stands
		/// from the nearest fire's middle and how far that fire's flames reach, whether the look for flames that has it
		/// run out of them (see UpdateFlames) finds them from where it stands, whether it's running out of them already,
		/// what moved it last, what keeps that look from running (on a seat, jumping a fence, on a road), and how long ago
		/// its AI and the game's motion update last ran for it, counted by whether the look found the flames
		/// </summary>
		/// <param name="what">What hurt it, like "a fire hit"</param>
		/// <param name="damage">How much fire damage it was</param>
		public void LogBurn(string what, float damage)
		{
			float since = Time.time - logBurnAt;
			logBurnAt = Time.time;
			if (since < LogBurnGap || !(TestLog.On || Player.m_debugMode) || humanoid == null)
			{
				return;
			}
			Vector3 center = humanoid.GetCenterPoint();
			float radius = FireSafety.Body(humanoid) + (escapingFlames ? FlameClear : FlameStep);
			bool found = FireSafety.FlamesNear(center, radius, out Vector3 flamesAt, out float _);
			TestLog.Count("Burns, by the look for flames", (found ? "found them" : "found none"));
			string fire = "no fire loaded";
			if (FireSafety.NearestFire(transform.position, out Fireplace nearest, out float reach))
			{
				fire = Utils.DistanceXZ(transform.position, nearest.transform.position).ToString("F1") + "m from the " + (nearest.IsBurning() ? "lit " : "unlit ") + Utils.GetPrefabName(nearest.gameObject) + " at " + Coords.Of(nearest.transform.position, "F1") + ", its flames reaching " + reach.ToString("F1") + "m";
			}
			string look = (found ? "finds flames whose middle is " + Utils.DistanceXZ(center, flamesAt).ToString("F1") + "m away" : "finds none");
			List<string> skips = new List<string>();
			if (attachPoint != null)
			{
				skips.Add("on a seat");
			}
			if (hopPhase != HopPhase.None)
			{
				skips.Add("jumping a fence");
			}
			if (road != Road.None)
			{
				skips.Add("on a road");
			}
			Plugin.Log.LogInfo("Burning: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") took " + damage.ToString("F1") + " fire damage from " + what + ", " + fire + " - the look for flames within " + radius.ToString("F2") + "m of its middle " + look + ", " + (escapingFlames ? "running out of them" : "not running out of them") + ", moved by " + lastMover + ((skips.Count > 0) ? ", " + string.Join(", ", skips) : "") + ", its AI last ran " + (Time.time - stillCheckedAt).ToString("F1") + "s ago and its motion " + (Time.time - motionAt).ToString("F1") + "s ago");
		}

		/// <summary>
		/// Notes a hit the viking took, keeping the last LogHitsKept
		/// </summary>
		/// <param name="line">What hit it and how much it took</param>
		public void NoteHit(string line)
		{
			logHits.Add(new KeyValuePair<float, string>(Time.time, line));
			if (logHits.Count > LogHitsKept)
			{
				logHits.RemoveAt(0);
			}
		}

		/// <summary>
		/// Writes a hit on the viking by the monster it's keeping clear of (see UpdateKite) - how far off the monster is
		/// and its reach, whether the viking was the lure, whether it was backing away, since when and from how far off,
		/// or how near the monster has to come for it to, what moved it, how much nearer its own steps took it over the
		/// last TwitchWindow seconds to where the monster hit it from, and how fast both run - and counts it by what it did.
		/// One charging it, holding it off behind its shield or taking cover from it isn't keeping out of its reach
		/// </summary>
		/// <param name="attacker">Who hit it, or null</param>
		/// <param name="before">Its health before the hit</param>
		/// <param name="after">Its health after it</param>
		public void LogKiteHit(Character attacker, float before, float after)
		{
			if (attacker == null || ai == null || attacker != ai.m_targetCreature || attacker != toughChecked || attacker != keptOff || !toughResult || holdingOff || takingCover)
			{
				return;
			}
			string role = (keptOffLure ? "luring it" : "not luring it");
			TestLog.Count("Hits by a monster they kept clear of, by what the vikings did", role + ", " + keptOffDid);
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			float distance = Utils.DistanceXZ(attacker.transform.position, transform.position);
			bool backing = (keptOffDid == KiteBacks || keptOffDid == KiteStands);
			string backs = (backing ? ", having started to back away " + (Time.time - backingSince).ToString("F1") + "s ago with it " + backingFrom.ToString("F1") + "m off" : "");
			// With the mover as it was left, nothing else in the fight moved the viking, so the game's AI did
			bool byAI = ((keptOffDid == KiteLeaves || keptOffDid == KiteStands) && lastMover == keptOffMover);
			string moved = (byAI ? "the AI's own update" : lastMover);
			string steps = "";
			if (moveSamples.Count > 0)
			{
				MoveSample oldest = moveSamples.Peek();
				float nearer = Utils.DistanceXZ(oldest.Position, attacker.transform.position) - distance;
				steps = ", its own steps taking it " + Mathf.Abs(nearer).ToString("F1") + "m " + ((nearer >= 0f) ? "nearer to" : "farther from") + " there in " + (Time.time - oldest.Time).ToString("F1") + "s";
			}
			Plugin.Log.LogInfo("Kite hit: " + LogName() + " is hit by " + TestLog.Name(attacker) + " while keeping clear of it, " + before.ToString("F0") + " -> " + after.ToString("F0") + "/" + humanoid.GetMaxHealth().ToString("F0") + " health - " + distance.ToString("F1") + "m off, its reach " + MonsterThreat.Reach(attacker).ToString("F1") + "m, and the viking backs away within " + keptOffNear.ToString("F1") + "m - " + role + ", " + keptOffDid + backs + ", last checked " + (Time.time - keptOffAt).ToString("F1") + "s ago, moved by " + moved + steps + " - it runs at " + SpeedOf(attacker).ToString("F1") + " m/s against the viking's " + OwnSpeed().ToString("F1") + " - " + LogDoing());
		}

		/// <summary>
		/// Writes a fall that hurt the viking - how far it fell and how long it was in the air, where it left the ground
		/// and what it stood on there, how far from there it landed and on what, the damage and its health, its job and
		/// what moved it as it landed, and whether it was running and climbing a slope - and counts it by what it fell
		/// from and by that job
		/// </summary>
		/// <param name="fall">The fall (see LivingVikingBody.LastFall)</param>
		/// <param name="before">Its health before the fall's hit</param>
		/// <param name="after">Its health after it</param>
		public void LogFall(LivingVikingBody.Fall fall, float before, float after)
		{
			TestLog.Count("Falls, by what they fell from", FallPiece(fall.FromCollider));
			TestLog.Count("Falls, by job", fall.JobName ?? LogJobName());
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Fall: " + TestLog.Name(humanoid, "F1") + " fell " + fall.Height.ToString("F1") + "m after " + fall.AirTime.ToString("F1") + "s in the air, from " + Coords.Of(fall.From, "F1") + " on " + DescribeCollider(fall.FromCollider) + ", " + Utils.DistanceXZ(fall.From, transform.position).ToString("F1") + "m away, onto " + DescribeCollider(fall.LandedOn) + " - " + (before - after).ToString("F1") + " damage, " + before.ToString("F0") + " -> " + after.ToString("F0") + "/" + humanoid.GetMaxHealth().ToString("F0") + " - " + (fall.Job ?? LogJob()) + ", moved by " + (fall.Mover ?? lastMover) + ", " + (fall.Running ? "running" : "not running") + ", " + (fall.Climbing ? "climbing a slope" : "not climbing a slope"));
			}
		}

		/// <summary>
		/// Notes on a fall what the viking was doing as it landed, before the fall's hit drops its job for being hurt -
		/// its job, what last moved it and whether it was climbing a slope (see VikingCore.Climbing), for its line in the
		/// test log (see LogFall)
		/// </summary>
		/// <param name="fall">The fall it's landing from</param>
		public void NoteLanding(ref LivingVikingBody.Fall fall)
		{
			fall.Job = LogJob();
			fall.JobName = LogJobName();
			fall.Mover = lastMover;
			fall.Climbing = (viking != null && viking.Climbing());
		}

		/// <summary>
		/// Names what a viking fell from for the totals - its piece's prefab, the ground or nothing
		/// </summary>
		/// <param name="collider">What it last stood on</param>
		/// <returns>The name, like "stone_wall_2x1" or "the ground"</returns>
		private static string FallPiece(Collider collider)
		{
			if (collider == null)
			{
				return("nothing");
			}
			if (collider.GetComponentInParent<Heightmap>() != null)
			{
				return("the ground");
			}
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			return(Utils.GetPrefabName((view != null) ? view.gameObject : collider.gameObject));
		}

		/// <summary>
		/// Starts watching the viking for LogFlingTime after a hit that pushes it, to write it as flung when it ends up
		/// LogFlingDistance or more from where it was hit (see CheckFling) - with the hit's push, the viking's body mass
		/// and the speed the game pushes it at (see Character.ApplyPushback), which the hit has already set. A hit
		/// while it's watched after another ends that watch first
		/// </summary>
		/// <param name="hit">The hit, after its modifiers</param>
		/// <param name="source">What dealt it and how much (see TestLog.Source)</param>
		public void WatchFling(HitData hit, string source)
		{
			LogFling();
			float mass = ((humanoid.m_body != null) ? humanoid.m_body.mass : 0f);
			logFlingHit = source + ", pushing with " + hit.m_pushForce.ToString("F1") + " against a body mass of " + mass.ToString("F1") + ", for a push of " + humanoid.m_pushForce.magnitude.ToString("F1") + " m/s";
			Character attacker = hit.GetAttacker();
			logFlingBy = ((attacker != null) ? Utils.GetPrefabName(attacker.gameObject) : hit.m_hitType.ToString());
			logFlingFrom = transform.position;
			logFlingAt = Time.time;
			logFlingFarthest = 0f;
			logFlingFarthestAt = logFlingFrom;
		}

		/// <summary>
		/// Follows the viking after a hit it's watched after for being flung, noting the farthest it ends up from where it
		/// was hit across the ground, and ends the watch LogFlingTime after the hit
		/// </summary>
		private void CheckFling()
		{
			if (logFlingHit == null)
			{
				return;
			}
			Vector3 position = transform.position;
			float distance = Utils.DistanceXZ(position, logFlingFrom);
			if (distance > logFlingFarthest)
			{
				logFlingFarthest = distance;
				logFlingFarthestAt = position;
			}
			if (Time.time - logFlingAt >= LogFlingTime)
			{
				LogFling();
			}
		}

		/// <summary>
		/// Ends watching the viking after a hit for being flung, writing it as flung when it ended up LogFlingDistance or
		/// more from where it was hit - how far, how fast, how far it dropped, and the hit that did it - counted by what
		/// dealt the hit
		/// </summary>
		public void LogFling()
		{
			if (logFlingHit == null)
			{
				return;
			}
			string hit = logFlingHit;
			logFlingHit = null;
			if (logFlingFarthest < LogFlingDistance)
			{
				return;
			}
			float seconds = Time.time - logFlingAt;
			float drop = logFlingFrom.y - logFlingFarthestAt.y;
			Plugin.Log.LogWarning("Flung: " + LogName() + " was thrown " + logFlingFarthest.ToString("F1") + "m across the ground within " + seconds.ToString("F1") + "s of a hit at " + Coords.Of(logFlingFrom, "F1") + ", to " + Coords.Of(logFlingFarthestAt, "F1") + ", " + ((drop >= 0f) ? drop.ToString("F1") + "m lower" : (-drop).ToString("F1") + "m higher") + " - hit by " + hit + " - " + LogDoing());
			TestLog.Count("Flung, by what hit it", logFlingBy);
		}

		/// <summary>
		/// Checks whether the viking has just become badly hurt - its health is below LogLowShare of its max and fell
		/// since the last check. Eating raises its max health at once while its health only heals over time, so a viking
		/// low only against a max that just rose isn't hurt
		/// </summary>
		/// <param name="health">Its health now</param>
		/// <param name="before">Its health at the last check, or float.MaxValue before the first</param>
		/// <param name="max">Its max health now</param>
		/// <returns>True when it is</returns>
		internal static bool BadlyHurtNow(float health, float before, float max)
		{
			return(max > 0f && health < max * LogLowShare && health < before);
		}

		/// <summary>
		/// Checks whether the viking is coming to its village from outside it - come and yet to start walking in, walking
		/// in, or riding in on its animal - so the test log doesn't write it as leaving
		/// </summary>
		/// <returns>True when it is</returns>
		private bool LogArriving()
		{
			ZDO zdo = nview.GetZDO();
			return(zdo.GetBool(ArrivingKey) || (returning && walkingIn) || (zdo.GetBool(TravelerPets.RidingKey) && !zdo.GetBool(TravelerPets.LeavingKey)));
		}

		/// <summary>
		/// Notes for the test log, as the viking loads, where it stands, what's under it (see DescribeUnder) and where
		/// it stood as it last unloaded, for the line about it sunk into a piece (see LogLoad) - or again once it's moved
		/// to where it starts, for a viking moving into a city (see CityStartSpots.MoveIn)
		/// </summary>
		internal void LogLoaded()
		{
			if (nview == null || nview.GetZDO() == null)
			{
				return;
			}
			logId = nview.GetZDO().m_uid;
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			logLoadedTime = Time.time;
			logLoadedAt = transform.position;
			logLoadedOn = DescribeUnder(logLoadedAt);
			logLastUnloaded = (logUnloadedAt.TryGetValue(logId, out Vector3 left) ? "last unloaded at " + Coords.Of(left, "F2") : "not unloaded before in this game");
		}

		/// <summary>
		/// Describes for the log how the viking loaded (see LogLoaded)
		/// </summary>
		/// <returns>The description, like "loaded 3.0s ago at (...), under it the stone_floor_2x2 at (...)'s top at
		/// 59.20, +0.00m from its feet, last unloaded at (...)"</returns>
		private string LogLoad()
		{
			if (logLoadedTime < 0f)
			{
				return("loaded before the test log started");
			}
			return("loaded " + (Time.time - logLoadedTime).ToString("F1") + "s ago at " + Coords.Of(logLoadedAt, "F2") + ", " + logLoadedOn + ", " + logLastUnloaded);
		}

		/// <summary>
		/// Writes the viking found on top of a bed, chair, bench or table in its first AI update since it loaded (see
		/// FurnitureTops) - what it's on, how far above the piece's floor, whether it's lying or sitting there or
		/// standing on it, and how it loaded (see LogLoad) - and counts it by which, so the test log shows whether loading
		/// puts vikings up there
		/// </summary>
		private void LogLoadedOnTop()
		{
			if (logTopChecked)
			{
				return;
			}
			logTopChecked = true;
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Vector3 feet = transform.position;
			if (!Physics.Raycast(feet + Vector3.up * LogUnderLook, Vector3.down, out RaycastHit hit, LogUnderLook * 2f, UnderMask(), QueryTriggerInteraction.Ignore))
			{
				return;
			}
			WearNTear piece = hit.collider.GetComponentInParent<WearNTear>();
			if (!FurnitureTops.Furniture(piece) || !FurnitureTops.OnTop(feet.y, piece.transform.position.y))
			{
				return;
			}
			bool held = (attachPoint != null || humanoid.IsAttached());
			string how = (held ? (inBed ? "lying in it" : "held on it") : "standing on it");
			TestLog.Count("Loaded on top of furniture, by how", how);
			Plugin.Log.LogInfo("Loaded: " + TestLog.Name(humanoid, "F1") + " is on top of " + DescribeCollider(hit.collider) + " in its first update since it loaded, " + how + ", its feet " + (feet.y - piece.transform.position.y).ToString("F2") + "m above the piece's floor and " + (feet.y - hit.point.y).ToString("+0.00;-0.00") + "m from its top, " + (humanoid.IsOnGround() ? "on the ground" : "not on the ground yet") + " - " + LogLoad() + " - " + LogDoing());
		}

		/// <summary>
		/// Describes for the log what's under a point - the first solid thing straight down from LogUnderLook above it
		/// to as far below it, and how far its top is from the point
		/// </summary>
		/// <param name="point">The point, like a viking's feet</param>
		/// <returns>The description, like "under it the stone_floor_2x2 at (...)'s top at 59.20, +0.00m from its
		/// feet"</returns>
		internal static string DescribeUnder(Vector3 point)
		{
			if (!Physics.Raycast(point + Vector3.up * LogUnderLook, Vector3.down, out RaycastHit hit, LogUnderLook * 2f, UnderMask(), QueryTriggerInteraction.Ignore))
			{
				return("nothing under it within " + LogUnderLook.ToString("F1") + "m");
			}
			return("under it " + DescribeCollider(hit.collider) + "'s top at " + hit.point.y.ToString("F2") + ", " + (hit.point.y - point.y).ToString("+0.00;-0.00") + "m from its feet");
		}

		/// <summary>
		/// Names what a collider belongs to, for the log - a piece or other object by its prefab and where it stands, or
		/// the ground
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <returns>The name, like "the stone_floor_2x2 at (...)" or "the ground"</returns>
		private static string DescribeCollider(Collider collider)
		{
			if (collider == null)
			{
				return("nothing");
			}
			if (collider.GetComponentInParent<Heightmap>() != null)
			{
				return("the ground");
			}
			ZNetView view = collider.GetComponentInParent<ZNetView>();
			GameObject owner = ((view != null) ? view.gameObject : collider.gameObject);
			return("the " + Utils.GetPrefabName(owner) + " at " + Coords.Of(owner.transform.position, "F1"));
		}

		/// <summary>
		/// Gets the layers what's under a point is looked for on (see logUnderMask)
		/// </summary>
		/// <returns>The layer mask</returns>
		private static int UnderMask()
		{
			if (logUnderMask == 0)
			{
				logUnderMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return(logUnderMask);
		}

		/// <summary>
		/// Notes where the viking stands as it unloads, while the test log is on, for the next time it loads (see
		/// LogLoaded), and writes it unloading while the test log has it under the ground, since it stays where it was,
		/// under the ground, until it's loaded again
		/// </summary>
		public void LogUnloaded()
		{
			if ((TestLog.On || Player.m_debugMode) && logId != ZDOID.None && humanoid != null)
			{
				logUnloadedAt[logId] = transform.position;
			}
			if (!logUnder || humanoid == null)
			{
				return;
			}
			logUnder = false;
			if (TestLog.On || Player.m_debugMode)
			{
				TestLog.Count("Troubles", "unloaded under the ground");
				Plugin.Log.LogWarning("Under: " + LogName() + " is unloaded while still under the ground, staying there until it's loaded again");
			}
		}

		/// <summary>
		/// Checks the viking for what the test log writes as it starts and ends - leaving the village, when it isn't
		/// coming to it from outside (see LogArriving), being under the ground, its feet sunk into a piece (see SunkPieces),
		/// when it's held on no bed or seat, swimming, being badly hurt, its gear left
		/// worn, its equipped gear breaking, having eaten nothing with no food in the chests, and the tally of its shots
		/// at an enemy it's done with (see LogShotTallyCheck) - and adds to a city
		/// viking's workday (see LogWorkdayTick), on the client that runs its life
		/// </summary>
		public void LogCheck()
		{
			if (!active || village == null || humanoid == null || nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead())
			{
				return;
			}
			LogWorkdayTick();
			Vector3 position = transform.position;
			if (logPositioned)
			{
				float walked = Utils.DistanceXZ(position, logLastPosition);
				if (walked <= LogWalkMax)
				{
					TestLog.Count("Meters walked, by job", LogJobName(), walked);
				}
			}
			logLastPosition = position;
			logPositioned = true;
			string farm = Coords.Of(village.Farm);
			float outside = village.DistanceOutside(position);
			if (!logOutside && outside > LogLeaveMargin && !LogArriving())
			{
				logOutside = true;
				logOutsideSince = Time.time;
				logFarthest = outside;
				TestLog.Count("Troubles", "left the village");
				TestLog.Count("Left the village, by job", LogJobName());
				Plugin.Log.LogInfo("Left: " + LogName() + " left the village at " + farm + " - " + LogDoing());
			}
			else if (logOutside)
			{
				logFarthest = Mathf.Max(logFarthest, outside);
				if (outside <= 0f)
				{
					logOutside = false;
					TestLog.Count("Minutes", "outside the village", (Time.time - logOutsideSince) / 60f);
					Plugin.Log.LogInfo("Back: " + LogName() + " is back in the village at " + farm + " after " + (Time.time - logOutsideSince).ToString("F0") + "s, " + logFarthest.ToString("F0") + "m out at the farthest - " + LogDoing());
				}
			}
			if (ZoneSystem.instance != null)
			{
				float depth = ZoneSystem.instance.GetGroundHeight(position) - position.y;
				bool under = (depth > LogUnderDepth);
				if (under != logUnder)
				{
					logUnder = under;
					if (under)
					{
						TestLog.Count("Troubles", "under the ground");
						Plugin.Log.LogWarning("Under: " + LogName() + " is " + depth.ToString("F1") + "m under the ground - " + LogDoing() + " - " + LogFooting());
					}
					else
					{
						Plugin.Log.LogInfo("Under: " + LogName() + " is back above the ground");
					}
				}
			}
			if (attachPoint == null && !humanoid.IsAttached())
			{
				bool inside = SunkPieces.Find(position, out Collider piece, out float top);
				if (inside != logInside)
				{
					logInside = inside;
					if (inside)
					{
						TestLog.Count("Troubles", "sunk into a piece");
						Plugin.Log.LogWarning("Inside: " + TestLog.Name(humanoid, "F2") + " has its feet " + (top - position.y).ToString("F2") + "m under the top of " + DescribeCollider(piece) + ", at " + top.ToString("F2") + " - " + LogLoad() + " - " + LogDoing() + " - " + LogFooting());
					}
					else
					{
						Plugin.Log.LogInfo("Inside: " + TestLog.Name(humanoid, "F2") + " is back out of the pieces");
					}
				}
			}
			bool swimming = humanoid.IsSwimming();
			if (swimming != logSwimming)
			{
				logSwimming = swimming;
				if (swimming)
				{
					logSwimmingSince = Time.time;
					TestLog.Count("Troubles", "swimming");
					Plugin.Log.LogInfo("Swim: " + LogName() + " is swimming, " + outside.ToString("F0") + "m outside the village - " + LogDoing());
				}
				else
				{
					TestLog.Count("Minutes", "swimming", (Time.time - logSwimmingSince) / 60f);
					Plugin.Log.LogInfo("Swim: " + LogName() + " is out of the water after " + (Time.time - logSwimmingSince).ToString("F0") + "s");
				}
			}
			float max = humanoid.GetMaxHealth();
			float now = humanoid.GetHealth();
			float before = logHealth;
			logHealth = now;
			float share = ((max > 0f) ? now / max : 1f);
			string health = now.ToString("F0") + "/" + max.ToString("F0");
			if (!logLow && BadlyHurtNow(now, before, max))
			{
				logLow = true;
				TestLog.Count("Troubles", "badly hurt");
				HitData hit = humanoid.m_lastHit;
				string ago = ((logHits.Count > 0) ? ", " + (Time.time - logHits[logHits.Count - 1].Key).ToString("F0") + "s ago" : "");
				Plugin.Log.LogWarning("Hurt: " + LogName() + " is down to " + health + " health, " + ((hit != null) ? "last hit by " + TestLog.Source(hit) + ago : "no hit noted") + " - " + LogDoing());
			}
			else if (logLow && share >= LogRecoveredShare)
			{
				logLow = false;
				Plugin.Log.LogInfo("Hurt: " + LogName() + " is back up to " + health + " health");
			}
			LogWornGear();
			LogBrokenGear();
			LogHunger();
			LogShotTallyCheck();
		}

		/// <summary>
		/// Writes the viking's equipped gear that broke since the last check, with what kept it from being repaired, how
		/// long it was worn and when the viking last repaired anything (see GearRepairWhy)
		/// </summary>
		private void LogBrokenGear()
		{
			HashSet<ItemDrop.ItemData> broken = new HashSet<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetEquippedItems())
			{
				if (!item.m_shared.m_useDurability || item.m_durability > 0f)
				{
					continue;
				}
				broken.Add(item);
				if (!logBroken.Contains(item))
				{
					TestLog.Count("Troubles", "gear broken");
					TestLog.Count("Gear broken", TestLog.ItemName(item));
					string why = GearRepairWhy(item, out GearRepairRules.Block block);
					TestLog.Count("Gear broken, by why", GearRepairRules.Name(block));
					Plugin.Log.LogWarning("Broke: " + LogName() + " has broken its " + Localization.instance.Localize(item.m_shared.m_name) + " - " + why + LogWornFor(item) + " - " + LogDoing());
				}
			}
			logBroken = broken;
		}

		/// <summary>
		/// Writes the viking having eaten nothing with no food in the village's chests it can eat, and having food again,
		/// every LogFoodInterval seconds
		/// </summary>
		private void LogHunger()
		{
			if (Time.time < logFoodCheckAt)
			{
				return;
			}
			logFoodCheckAt = Time.time + LogFoodInterval;
			bool hungry = (body.Food.FoodHealth() <= 0f && FindFoodChest(false) == null);
			if (hungry == logHungry)
			{
				return;
			}
			logHungry = hungry;
			if (hungry)
			{
				logHungrySince = Time.time;
				TestLog.Count("Troubles", "hungry with no food");
				Plugin.Log.LogWarning("Hungry: " + LogName() + " has eaten nothing, and none of the " + UsableChests().Count + " chests it can use holds food it can eat" + LeftFood() + " - " + LogDoing());
			}
			else
			{
				TestLog.Count("Minutes", "hungry with no food", (Time.time - logHungrySince) / 60f);
				Plugin.Log.LogInfo("Hungry: " + LogName() + " has food again after " + (Time.time - logHungrySince).ToString("F0") + "s - eaten: " + body.Food.Describe());
			}
		}

		/// <summary>
		/// Describes the village's chests holding food the viking can eat now that it leaves out of the chests it uses
		/// (see Usable) - left alone after it couldn't get to them, held by a player, or open for another viking - with
		/// the nearest of them, counting each kind for the test log
		/// </summary>
		/// <returns>The description, starting " - ", or an empty string when there are none</returns>
		private string LeftFood()
		{
			int avoidedChests = 0;
			int heldChests = 0;
			int openChests = 0;
			Container nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Container chest in LoadedChests())
			{
				if (chest == null || !IsVillageChest(village, chest) || Usable(chest) || FoodIn(chest, false) == null)
				{
					continue;
				}
				if (Avoided(chest.m_nview.GetZDO().m_uid))
				{
					avoidedChests++;
					TestLog.Count("Food left alone while hungry", "couldn't get to it");
				}
				else if (HeldByPlayer(chest))
				{
					heldChests++;
					TestLog.Count("Food left alone while hungry", "held by a player");
				}
				else
				{
					openChests++;
					TestLog.Count("Food left alone while hungry", "open for another viking");
				}
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearest = chest;
				}
			}
			return(DescribeLeftFood(avoidedChests, heldChests, openChests, ((nearest != null) ? Coords.Of(nearest.transform.position) : "")));
		}

		/// <summary>
		/// Describes the chests holding food a hungry viking can eat that it leaves alone, for the log (see LeftFood)
		/// </summary>
		/// <param name="avoidedChests">How many it couldn't get to lately</param>
		/// <param name="heldChests">How many a player holds</param>
		/// <param name="openChests">How many are open for another viking</param>
		/// <param name="nearest">Where the nearest of them stands</param>
		/// <returns>The description, starting " - ", or an empty string when there are none</returns>
		internal static string DescribeLeftFood(int avoidedChests, int heldChests, int openChests, string nearest)
		{
			int total = avoidedChests + heldChests + openChests;
			if (total == 0)
			{
				return("");
			}
			List<string> kinds = new List<string>();
			if (avoidedChests > 0)
			{
				kinds.Add(avoidedChests + " it couldn't get to lately");
			}
			if (heldChests > 0)
			{
				kinds.Add(heldChests + " held by a player");
			}
			if (openChests > 0)
			{
				kinds.Add(openChests + " open for another viking");
			}
			return(" - " + total + " more " + ((total == 1) ? "does" : "do") + ", which it leaves alone (" + string.Join(", ", kinds) + "), " + ((total == 1) ? "at " : "the nearest at ") + nearest);
		}

		/// <summary>
		/// Describes what the viking is doing, for the log - its job, what it's fighting, the animal it rides or the bed or
		/// seat it's on and where it's held there, and whether it's fleeing, taking cover, walking back, in a raid or out
		/// at night
		/// </summary>
		/// <returns>The description</returns>
		internal string LogDoing()
		{
			StringBuilder text = new StringBuilder();
			text.Append("job: " + ((job != null) ? job.Describe() : "none"));
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			if (target != null)
			{
				text.Append(", fighting " + TestLog.Name(target));
			}
			if (ridden != null)
			{
				text.Append(", riding its " + Utils.GetPrefabName(ridden.gameObject) + " at " + Coords.Of(ridden.transform.position, "F1"));
			}
			else if (attachPoint != null)
			{
				Piece seat = attachPoint.GetComponentInParent<Piece>();
				string what = ((seat != null) ? Utils.GetPrefabName(seat.gameObject) + " at " + Coords.Of(seat.transform.position, "F1") : "something");
				text.Append(", " + (inBed ? "in bed on " : "seated on ") + what + ", held at " + Coords.Of(attachPoint.position, "F1"));
			}
			if (fleeing)
			{
				text.Append(", fleeing");
			}
			if (TakingCover())
			{
				text.Append(", taking cover");
			}
			if (returning)
			{
				text.Append(", walking back to the village");
			}
			if (cityReturning)
			{
				text.Append(", walking back to where its profession keeps it for " + (Time.time - cityReturnSince).ToString("F0") + "s");
			}
			if (VillageRaids.On(village))
			{
				text.Append(", raid on");
			}
			if (IsNight())
			{
				text.Append(", at night");
			}
			return(text.ToString());
		}

		/// <summary>
		/// Describes what keeps the viking on the floor and the ground, for the log - whether it's held on a bed or seat,
		/// on none, or has had its bed or seat taken from under it with that one's colliders still ignored, whether the
		/// game counts it as attached, its collider's layer, its gravity and velocity, and how long ago the game's motion
		/// update last ran for it
		/// </summary>
		/// <returns>The description</returns>
		private string LogFooting()
		{
			string seat = "on no bed or seat";
			if (attachPoint != null)
			{
				seat = "held at " + Coords.Of(attachPoint.position, "F1");
			}
			else if (attachColliders != null)
			{
				seat = "its bed or seat gone with its colliders still ignored, last held at " + Coords.Of(heldAt, "F1");
			}
			Collider collider = humanoid.m_collider;
			string layer = ((collider != null) ? LayerMask.LayerToName(collider.gameObject.layer) : "no");
			Rigidbody physics = humanoid.m_body;
			string moving = ((physics != null) ? "gravity " + (physics.useGravity ? "on" : "off") + ", velocity " + Coords.Of(physics.linearVelocity, "F1") : "no body");
			return(seat + ", " + (humanoid.IsAttached() ? "attached" : "not attached") + " for the game, on the " + layer + " layer, " + moving + ", its motion last ran " + (Time.time - motionAt).ToString("F1") + "s ago");
		}

		/// <summary>
		/// Describes how the viking was doing as it died, for its death line - what it was doing, where it was, what it
		/// had eaten, how rested it was, and its last hits
		/// </summary>
		/// <returns>The description, starting with "; ", or "" when its life doesn't run here</returns>
		public string DeathReport()
		{
			if (!active || village == null)
			{
				return("");
			}
			StringBuilder text = new StringBuilder();
			float outside = village.DistanceOutside(transform.position);
			text.Append("; " + LogDoing());
			text.Append("; " + ((outside > 0f) ? outside.ToString("F0") + "m outside" : "inside") + " the village at " + Coords.Of(village.Farm));
			text.Append("; max health " + humanoid.GetMaxHealth().ToString("F0") + ", eaten: " + body.Food.Describe() + ", rest: " + body.Rest.Describe());
			text.Append("; gear: " + LogGear());
			if (logHits.Count > 0)
			{
				List<string> hits = new List<string>();
				foreach (KeyValuePair<float, string> hit in logHits)
				{
					hits.Add((Time.time - hit.Key).ToString("F1") + "s before: " + hit.Value);
				}
				text.Append("; last hits, oldest first: " + string.Join(" / ", hits));
			}
			return(text.ToString());
		}

		/// <summary>
		/// Describes the viking for the snapshot - a city viking's profession (see LogWorkdayRole), its debug summary and
		/// its gear, its profession and gear each timed for the snapshot's timing line of its vikings (see SnapshotClock)
		/// </summary>
		/// <returns>The line</returns>
		public string LogSnapshot()
		{
			if (viking == null)
			{
				return("no viking core");
			}
			if (nview == null || !nview.IsValid())
			{
				return("not loaded");
			}
			if (!nview.IsOwner())
			{
				string area = TestLog.DescribeSimulatedArea(transform.position);
				return((nview.GetZDO().HasOwner() ? "run by another client" : "run by nobody, frozen out of every player's simulated area") + " - " + area);
			}
			int was = SnapshotClock.Switch(SnapshotClock.VikingRole);
			string role = LogWorkdayRole();
			SnapshotClock.Switch(was);
			string summary = TestLog.Flatten(viking.DebugSummary());
			SnapshotClock.Switch(SnapshotClock.VikingGear);
			string gear = LogGear();
			SnapshotClock.Switch(was);
			return(role + summary + " | Gear: " + gear);
		}

		/// <summary>
		/// Describes the viking's equipped gear, with how worn each piece is, its arrows and inventory, and the loot it
		/// carries for a chest when it carries any
		/// </summary>
		/// <returns>The description</returns>
		private string LogGear()
		{
			Inventory inventory = humanoid.GetInventory();
			List<string> gear = new List<string>();
			foreach (ItemDrop.ItemData item in inventory.GetEquippedItems())
			{
				string worn = (item.m_shared.m_useDurability ? " " + Mathf.RoundToInt(item.GetDurabilityPercentage() * 100f) + "%" : "");
				gear.Add(Localization.instance.Localize(item.m_shared.m_name) + " q" + item.m_quality + worn);
			}
			int arrows = 0;
			List<KeyValuePair<string, int>> loot = new List<KeyValuePair<string, int>>();
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
				if ((type == ItemDrop.ItemData.ItemType.Ammo || type == ItemDrop.ItemData.ItemType.AmmoNonEquipable) && !VikingItems.IsCarried(item))
				{
					arrows += item.m_stack;
				}
				if (IsCarriedFor(item, CarryLoot))
				{
					loot.Add(new KeyValuePair<string, int>(TestLog.ItemName(item), item.m_stack));
				}
			}
			string equipped = ((gear.Count > 0) ? string.Join(", ", gear) : "nothing equipped");
			string carried = ((loot.Count > 0) ? ", carrying for a chest: " + DescribeStacks(loot) : "");
			return(equipped + ", " + arrows + " ammo, " + inventory.GetAllItems().Count + "/" + (inventory.GetWidth() * inventory.GetHeight()) + " slots used" + carried);
		}

		/// <summary>
		/// Describes stacks of items for the log, each kind once with how many there are in all, in the order each kind
		/// first comes - e.g. "Wolf Meat x4, Leather Scraps x2"
		/// </summary>
		/// <param name="stacks">Each stack's item name and size</param>
		/// <returns>The description, or an empty string when there are none</returns>
		internal static string DescribeStacks(List<KeyValuePair<string, int>> stacks)
		{
			List<string> names = new List<string>();
			Dictionary<string, int> counts = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> stack in stacks)
			{
				if (!counts.ContainsKey(stack.Key))
				{
					names.Add(stack.Key);
					counts[stack.Key] = 0;
				}
				counts[stack.Key] += stack.Value;
			}
			return(string.Join(", ", names.ConvertAll((string name) => name + " x" + counts[name])));
		}

		/// <summary>
		/// Describes the items lying in and around a village for the snapshot - how many, how many of them are loot the
		/// vikings would put away, and how long the oldest of that has lain
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break</returns>
		public static string DescribeLyingLoot(Village village)
		{
			int lying = 0;
			int loot = 0;
			double oldest = 0.0;
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view == null || !view.IsValid() || village.DistanceOutside(view.transform.position) > LootReach)
				{
					continue;
				}
				lying++;
				if (IsLoot(view))
				{
					loot++;
					oldest = System.Math.Max(oldest, drop.GetTimeSinceSpawned());
				}
			}
			return("Items lying within " + LootReach.ToString("F0") + "m: " + lying + ", " + loot + " of them loot" + ((loot > 0) ? ", the oldest lying " + (oldest / 60.0).ToString("F0") + " minutes" : "") + "\n");
		}

		/// <summary>
		/// How many kinds of item the snapshot names among what takes the most slots in a village's chests
		/// </summary>
		private const int ChestKindsNamed = 10;

		/// <summary>
		/// Describes a village's chests for the snapshot - how many there are, how many are out of reach lately and how
		/// many one of its vikings loaded here may use, their slots used, empty, kept for wood or food (see
		/// ReservedSlots) and free for loot, how many pieces of gear they hold, and what takes the most slots - so a run
		/// shows what fills them when loot finds no room
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break</returns>
		public static string DescribeChests(Village village)
		{
			List<Container> chests = VillageChests(village);
			int slots = 0;
			int used = 0;
			int lootFree = 0;
			int outOfReach = 0;
			int gear = 0;
			Dictionary<string, int> kindSlots = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				Inventory store = chest.GetInventory();
				slots += store.m_width * store.m_height;
				used += store.m_inventory.Count;
				lootFree += LootSlotsFree(chest);
				outOfReach += (ChestOutOfReach(chest) ? 1 : 0);
				foreach (ItemDrop.ItemData item in store.GetAllItems())
				{
					gear += (IsGear(item) ? 1 : 0);
					string name = TestLog.ItemName(item);
					kindSlots[name] = (kindSlots.TryGetValue(name, out int count) ? count : 0) + 1;
				}
			}
			VillageLife looker = null;
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == village)
				{
					looker = life;
					break;
				}
			}
			string usable = ((looker != null) ? looker.UsableChests().Count + " usable to " + looker.LogName() : "no viking loaded to use them");
			int empty = slots - used;
			List<KeyValuePair<string, int>> kinds = new List<KeyValuePair<string, int>>(kindSlots);
			kinds.Sort((KeyValuePair<string, int> a, KeyValuePair<string, int> b) => ((a.Value != b.Value) ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key)));
			List<string> named = new List<string>();
			int restSlots = 0;
			for (int i = 0; i < kinds.Count; i++)
			{
				if (i < ChestKindsNamed)
				{
					named.Add(kinds[i].Key + " " + kinds[i].Value);
				}
				else
				{
					restSlots += kinds[i].Value;
				}
			}
			if (kinds.Count > ChestKindsNamed)
			{
				named.Add((kinds.Count - ChestKindsNamed) + " more kinds in " + restSlots + " slots");
			}
			string most = ((named.Count > 0) ? ", most slots: " + string.Join(", ", named) : "");
			return("Chests: " + chests.Count + ", " + outOfReach + " out of reach lately, " + usable + " - " + used + "/" + slots + " slots used, " + empty + " empty, " + Mathf.Max(0, empty - lootFree) + " of them kept for wood or food, " + lootFree + " free for loot - " + gear + " pieces of gear" + most + "\n");
		}

		/// <summary>
		/// Describes a village's food for the snapshot - the food in its chests within reach against its vikings loaded
		/// and whether it's low, and the food left out in chests out of reach (see FoodLow), the raw food in its chests,
		/// its livestock alive, whether wild prey that drops food is near, as one of its loaded vikings sees it (see
		/// WildFoodNear), and how long its chests have been short since its last quest for food (see FoodShortTime) - so
		/// a run shows whether its vikings could hunt or slaughter for food, and how near it is to going out for more. A
		/// city's food is its meals against the days they last its vikings instead (see CityFood), as the city counts it
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, ending in a line break</returns>
		public static string DescribeFood(Village village)
		{
			int raw = 0;
			foreach (Container chest in VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					raw += (VillageCooking.IsRaw(item) ? item.m_stack : 0);
				}
			}
			int livestock = 0;
			foreach (Character creature in Character.GetAllCharacters())
			{
				if (creature != null && !creature.IsDead() && FarmSpawns.IsLivestock(creature) && !ZombieState.IsZombie(creature) && village.OwnsPiece(creature.transform.position))
				{
					livestock++;
				}
			}
			VillageLife looker = null;
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == village)
				{
					looker = life;
					break;
				}
			}
			bool? wildFood = ((looker != null) ? looker.WildFoodNear() : (bool?)null);
			if (village.IsCity())
			{
				// Counted the way FoodLow counts it, at most every few seconds
				CityFood.Of(village);
				bool counted = CityFood.LastCount(village, out CityFood.Level level, out CityFood.Count count);
				return(DescribeCityFoodFor(counted, level, count, VillageRespawn.Settled(village), raw, livestock, wildFood, FoodShortTime(village)) + "\n");
			}
			int food = ChestFoodWithinReach(village, out int outOfReach);
			return(DescribeFoodFor(food, outOfReach, village.Eaters(), raw, livestock, wildFood, VillageRespawn.Settled(village), FoodShortTime(village)) + "\n");
		}

		/// <summary>
		/// Describes a city's work orders for the snapshot (see CityWorkOrders), each claimed one with who holds it
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Like "Plan: Make Bread 40 (Baker, urgent), Stock LoxMeat 12 (Maintenance Worker) claimed by Sigrid"</returns>
		public static string DescribePlan(Village village)
		{
			List<CityWorkOrders.Order> orders = CityWorkOrders.Of(village);
			List<CityOrderClaims.Claim> claims = CityOrderClaims.Of(village.Zdo);
			long now = NetTime.Now();
			List<string> parts = new List<string>();
			foreach (CityWorkOrders.Order order in orders)
			{
				string part = CityWorkOrders.Describe(new List<CityWorkOrders.Order> { order });
				ZDOID holder = CityOrderClaims.Holder(claims, order.Key(), now);
				if (holder != ZDOID.None)
				{
					ZDO zdo = ZDOMan.instance.GetZDO(holder);
					part += " claimed by " + ((zdo != null) ? TestLog.Name(zdo) : holder.ToString());
				}
				parts.Add(part);
			}
			return("Plan: " + ((parts.Count > 0) ? string.Join(", ", parts) : "none"));
		}

		/// <summary>
		/// Describes a village's food for the snapshot from what's been counted (see DescribeFood) - food short while
		/// the village is still loading counts as enough (see FoodShort)
		/// </summary>
		/// <param name="food">How much food the chests within reach hold</param>
		/// <param name="outOfReach">How much food the chests out of reach hold, left out of it</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <param name="raw">How much raw food the chests hold</param>
		/// <param name="livestock">How many of its livestock are alive</param>
		/// <param name="wildFood">Whether wild prey that drops food is near, or null with no viking loaded to look</param>
		/// <param name="settled">Whether every zone the village reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <param name="shortSeconds">How long the chests have been short of food in all since the village's last quest
		/// for food (see FoodShortTime), in seconds, left out at 0</param>
		/// <returns>The description, on one line</returns>
		internal static string DescribeFoodFor(int food, int outOfReach, int vikings, int raw, int livestock, bool? wildFood, bool settled, float shortSeconds)
		{
			int needed = Mathf.Max(1, vikings) * SpareMeals;
			string shortBy = (needed - food) + " short of " + needed;
			string enough = (FoodEnough(food, vikings) ? "enough" : (FoodShort(food, vikings, settled) ? "low, " + shortBy : "counted as enough while the village loads, " + shortBy));
			string leftOut = ((outOfReach > 0) ? " (" + outOfReach + " more left out, in chests a viking couldn't get to lately)" : "");
			return("Food: " + food + " in the chests" + leftOut + " for " + vikings + " vikings loaded, " + enough + DescribeFoodAround(raw, livestock, wildFood, shortSeconds));
		}

		/// <summary>
		/// Describes a city's food for the snapshot from its last count (see DescribeFood) - its level and meals against
		/// the days of them it wants (see CityFood), the same as the line about it running low - food short while the
		/// city is still loading counts as enough (see FoodLow)
		/// </summary>
		/// <param name="counted">Whether the city's food has been counted against its vikings (see
		/// CityFood.LastCount)</param>
		/// <param name="level">Its food level when it was last counted</param>
		/// <param name="count">Its meals and vikings when it was last counted</param>
		/// <param name="settled">Whether every zone the city reaches across has settled (see
		/// VillageRespawn.Settled)</param>
		/// <param name="raw">How much raw food the chests hold</param>
		/// <param name="livestock">How many of its livestock are alive</param>
		/// <param name="wildFood">Whether wild prey that drops food is near, or null with no viking loaded to look</param>
		/// <param name="shortSeconds">How long the city has been low on food in all since its last quest for food (see
		/// FoodShortTime), in seconds, left out at 0</param>
		/// <returns>The description, on one line</returns>
		internal static string DescribeCityFoodFor(bool counted, CityFood.Level level, CityFood.Count count, bool settled, int raw, int livestock, bool? wildFood, float shortSeconds)
		{
			if (!counted)
			{
				return("Food: not counted yet, with none of its vikings loaded" + DescribeFoodAround(raw, livestock, wildFood, shortSeconds));
			}
			string loading = ((!settled && level != CityFood.Level.Enough) ? ", counted as enough while the city loads" : "");
			return("Food: " + CityFood.DescribeCount(level, count) + ", wanting " + CityFood.LowDays.ToString("F1") + " days" + loading + DescribeFoodAround(raw, livestock, wildFood, shortSeconds));
		}

		/// <summary>
		/// Describes what a village's snapshot says of its food past its count (see DescribeFoodFor and
		/// DescribeCityFoodFor) - the raw food in its chests, its livestock alive, whether wild prey that drops food is
		/// near, and how long its chests have been short since its last quest for food
		/// </summary>
		/// <param name="raw">How much raw food the chests hold</param>
		/// <param name="livestock">How many of its livestock are alive</param>
		/// <param name="wildFood">Whether wild prey that drops food is near, or null with no viking loaded to look</param>
		/// <param name="shortSeconds">How long the chests have been short of food in all since the village's last quest
		/// for food (see FoodShortTime), in seconds, left out at 0</param>
		/// <returns>The description, starting with ", "</returns>
		internal static string DescribeFoodAround(int raw, int livestock, bool? wildFood, float shortSeconds)
		{
			string wild = ((wildFood == null) ? "no viking loaded to look for wild prey" : (wildFood.Value ? "wild prey that drops food near" : "no wild prey that drops food near"));
			string shortFor = ((shortSeconds > 0f) ? ", short for " + VillageArrivals.Span(shortSeconds) + " in all since its last quest for food" : "");
			return(", " + raw + " raw, " + livestock + " livestock, " + wild + shortFor);
		}

		/// <summary>
		/// Describes loot about to despawn that the vikings of a village could have put away - lying within LootReach of
		/// it - and why they left it
		/// </summary>
		/// <param name="drop">The item</param>
		/// <returns>The report, or null when it's not loot near a village</returns>
		public static LootLeft LootLeftReport(ItemDrop drop)
		{
			ZNetView view = drop.m_nview;
			if (view == null || !IsLoot(view))
			{
				return(null);
			}
			Vector3 position = view.transform.position;
			Village village = Village.Find(position);
			if (village == null)
			{
				return(null);
			}
			float outside = village.DistanceOutside(position);
			if (outside > LootReach)
			{
				return(null);
			}
			List<VillageLife> lives = new List<VillageLife>();
			foreach (VillageLife life in All)
			{
				if (life != null && life.active && life.village == village)
				{
					lives.Add(life);
				}
			}
			ItemDrop.ItemData item = drop.m_itemData;
			string name = TestLog.ItemName(item);
			string where = ((outside > 0f) ? outside.ToString("F0") + "m outside" : "inside") + " the village at " + Coords.Of(village.Farm);
			string why = LootLeftWhy(drop, lives, position, outside, out string reason);
			LootLeft left = new LootLeft();
			left.Report = name + " x" + item.m_stack + " at " + Coords.Of(position) + ", " + where + ", after lying " + (drop.GetTimeSinceSpawned() / 60.0).ToString("F0") + " minutes - " + why;
			left.Reason = reason;
			left.Item = name;
			left.Stack = item.m_stack;
			return(left);
		}

		/// <summary>
		/// Works out why a village's vikings left loot lying, the way FindLoot judges it
		/// </summary>
		/// <param name="drop">The loot</param>
		/// <param name="lives">The village's vikings whose lives run on this client</param>
		/// <param name="position">Where the loot lies</param>
		/// <param name="outside">How far past the village's edge it lies, in meters</param>
		/// <param name="reason">Set to why in a few words, the same for every item left for the same reason</param>
		/// <returns>Why, with the vikings it's about</returns>
		private static string LootLeftWhy(ItemDrop drop, List<VillageLife> lives, Vector3 position, float outside, out string reason)
		{
			if (lives.Count == 0)
			{
				reason = "no viking of the village here";
				return("none of the village's vikings run on this client");
			}
			if (CityMoat.DownInMoat(position))
			{
				reason = "in the moat";
				return("it lies down in the city's moat, where no viking goes");
			}
			ItemDrop.ItemData item = drop.m_itemData;
			List<Container> chests = lives[0].UsableChests();
			if (chests.Count == 0)
			{
				reason = "no usable chests";
				return("the village has no chests its vikings can use");
			}
			bool mayLeave = lives.Exists((VillageLife life) => life.MayLeave());
			if (outside > 0f && !mayLeave)
			{
				reason = "outside, none may leave";
				return("it lies outside the village while no viking may leave it");
			}
			bool carriesOut = TakesOut(lives[0].village, item, lives.Exists((VillageLife life) => life.CarriesOut()));
			int coming = LootOnTheWay(lives[0].village, PrefabNames.Of(item));
			if (!WantsLoot(item, chests, carriesOut, 0, coming) && !lives[0].NeededToRebuild(item))
			{
				if (coming > 0 && WantsLoot(item, chests, carriesOut, 0, 0))
				{
					reason = "chest room left to what others carry";
					return("the chests have no room for it past the " + coming + " the village's vikings are carrying there");
				}
				if (TakesOut(lives[0].village, item, mayLeave) && !carriesOut && KindOf(item) == StoreKind.Other)
				{
					reason = "carried out by day";
					return("no chest has room for it, and the vikings only carry it out of the village by day");
				}
				reason = "no chest room";
				return("no chest has room for it");
			}
			if (lives[0].WaitsForMorning(item, false))
			{
				reason = "its chest is outside the walls at night";
				return("only a chest outside the city's walls has room for it, where the vikings take nothing at night");
			}
			if (!lives.Exists((VillageLife life) => life.CarryRoom(item, CarryLoot) > 0))
			{
				reason = "no carrying room";
				return("no viking has room to carry it");
			}
			ZDOID id = drop.m_nview.GetZDO().m_uid;
			int avoiding = lives.FindAll((VillageLife life) => life.Avoided(id)).Count;
			if (avoiding > 0)
			{
				reason = "unreachable";
				return(avoiding + " of " + lives.Count + " vikings gave up on reaching it");
			}
			VillageLife holder = ClaimHolder(id);
			if (holder != null)
			{
				reason = "claimed but not taken";
				return(holder.LogName() + " has claimed it - " + holder.LogDoing());
			}
			if (outside > 0f && lives[0].DangerNear(position))
			{
				reason = "monster near it";
				return("it lies outside the village with a monster near it");
			}
			List<string> doing = new List<string>();
			foreach (VillageLife life in lives)
			{
				doing.Add(life.LogName() + " (" + ((life.job != null) ? life.job.Describe() : "no job") + ")");
			}
			reason = "vikings busy";
			return("the vikings would take it but never got to it - " + string.Join(", ", doing));
		}

		/// <summary>
		/// Writes to the log why the viking couldn't get to a chest - how far its eyes are from it and what its reach ray
		/// met first (see DescribeReach), or that the chest stands past ChestCloseReach of its feet, counting which, where
		/// it walks to use it (see ChestStand), or with
		/// no spot to stand at, whether the nearest navmesh on the chest's floor or under it is past a wall from the chest
		/// and what blocks each sight line between them, looked along at that navmesh's height (see FindChestStand and
		/// VikingDoors.DescribeSight), how that spot stands toward the chest's house and the viking (see
		/// DescribeMiss), how the spot - or with none, the nearest navmesh - stands toward the chest's rooms and whether
		/// it sees the chest past building pieces, like the wall it stands against, and whether the miss leaves the
		/// chest's food out of the village's (see ChestMissCounts) - and counts what was wrong, noting it for the chest's
		/// hover in debug mode (see ChestMisses). A chest it got to and found nothing in isn't written
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="counted">Whether the miss leaves the chest's food out of the village's</param>
		/// <param name="notCounted">Why the miss says nothing about the chest (see TryNotCounted), or null when it
		/// does</param>
		private void LogChestMiss(Container chest, bool counted, string notCounted)
		{
			if (chest == null || !(TestLog.On || Player.m_debugMode) || AtChest(chest))
			{
				return;
			}
			Vector3 target = chest.transform.position;
			bool hasStand = ChestStand(chest, out Vector3 stand);
			Vector3 nearest = target;
			if (!hasStand)
			{
				FindChestStand(target, out Vector3 _, out nearest);
			}
			bool pastWall = (!hasStand && nearest != target);
			string none = (pastWall ? "has no spot to stand within " + ChestStandSearch.ToString("F1") + "m of it or of the floor under it in its room or in sight of it - the nearest navmesh on its floor or under it, at " + Coords.Of(nearest, "F1") + ", is past a wall from it (" + VikingDoors.DescribeSight(nearest, ChestAtStand(target, nearest)) + ")" : "has no navmesh on its floor or under it within " + ChestStandSearch.ToString("F1") + "m of it or of the floor under it");
			string standing = (hasStand ? "walks to " + Coords.Of(stand, "F1") + " to use it, " + Utils.DistanceXZ(stand, target).ToString("F1") + "m from it and " + (stand.y - target.y).ToString("F1") + "m above its floor" : none + ", so walks at the chest itself");
			Vector3 spot = (hasStand ? stand : target);
			string detail = DescribeMiss(spot, target, out string trouble);
			TestLog.Count("Chests out of reach, by what's wrong", (hasStand ? trouble : (pastWall ? "no spot to stand but past a wall" : "no spot to stand")));
			float toFeet = Vector3.Distance(target, transform.position);
			bool close = WithinChestClose(toFeet);
			Reaches(chest.gameObject);
			string reach = DescribeReach() + (close ? "" : ", and " + toFeet.ToString("F1") + "m from its feet, past the " + ChestCloseReach.ToString("F0") + "m a chest stays open within");
			TestLog.Count("Chests out of reach, by the viking's reach", (close ? ReachMissWhy() : "past " + ChestCloseReach.ToString("F0") + "m from its feet"));
			string forVillage = (counted ?"counted for the village's food" : ((notCounted != null) ? "not counted for the village's food - " + notCounted : "not counted for the village's food - its " + chestMissesInRow + " misses in a row without opening a chest"));
			// With no spot to stand at, the spot is the chest itself, so the rooms are described from the nearest navmesh
			string rooms = (pastWall ? "the nearest navmesh and the chest " + VikingDoors.DescribeRooms(nearest, ChestAtStand(target, nearest)) : "the spot and the chest " + VikingDoors.DescribeRooms(spot, (hasStand ? ChestAtStand(target, stand) : target)));
			string why = "it " + standing + "; " + reach + "; the spot is " + detail + "; " + rooms + "; " + forVillage;
			ChestMisses.Note(chest, TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") couldn't get to it; " + why);
			Plugin.Log.LogInfo("Chest: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") couldn't get to " + Utils.GetPrefabName(chest.gameObject) + " at " + Coords.Of(target, "F1") + " - " + why);
		}

		/// <summary>
		/// Writes to the log why the viking couldn't get within reach of something to forage (see CanReach) - how far it
		/// is from the viking, where it and the viking stand toward the village (see ForageMissWhere), how the navmesh
		/// tiles by it and over the way there have been built (see NavmeshPoints.DescribeTiles) and how long ago the
		/// village was generated - and counts what was wrong (see ForageMissTrouble)
		/// </summary>
		/// <param name="pickable">What it couldn't reach</param>
		/// <param name="why">Why CanReach found it couldn't</param>
		/// <param name="noPath">Whether there was a spot near enough to stand at, and only the whole path there was
		/// missing</param>
		private void LogForageMiss(Pickable pickable, string why, bool noPath)
		{
			if (pickable == null || !(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Vector3 point = pickable.transform.position;
			Vector3 position = transform.position;
			float distance = Utils.DistanceXZ(position, point);
			Vector3 middle = (position + point) * 0.5f;
			float way = distance * 0.5f + PickReach;
			int notBuilt = (noPath ? NavmeshPoints.TilesNotBuilt(middle, way, Pathfinding.AgentType.Humanoid) : NavmeshPoints.TilesNotBuilt(point, PickReach, Pathfinding.AgentType.Humanoid));
			TestLog.Count("Forage out of reach, by what's wrong", ForageMissTrouble(noPath, notBuilt > 0));
			float since = ((village != null) ? VillagePaths.SinceGenerated(village.Farm) : -1f);
			string generated = ((since >= 0f) ? "; the village was generated " + since.ToString("F0") + "s ago" : "");
			Plugin.Log.LogInfo("Forage: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? LogJobName() : "choosing a job") + ") couldn't reach " + Utils.GetPrefabName(pickable.gameObject) + " at " + Coords.Of(point, "F1") + " - " + why + "; it's " + distance.ToString("F1") + "m from the viking and " + ForageMissWhere(point) + ", the viking " + ForageMissWhere(position) + "; by it, " + NavmeshPoints.DescribeTiles(point, PickReach, -1f, Pathfinding.AgentType.Humanoid) + "; over the way there, " + NavmeshPoints.DescribeTiles(middle, way, -1f, Pathfinding.AgentType.Humanoid) + generated);
		}

		/// <summary>
		/// Describes for the log where a point stands toward the viking's village - inside it or how far outside, and in
		/// a city, whether it's inside the walls and moat, by a farm, or outside both (see CityRange), whether or not a
		/// raid keeps the vikings inside the walls
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The description</returns>
		private string ForageMissWhere(Vector3 point)
		{
			if (village == null)
			{
				return("with no village");
			}
			float outside = village.DistanceOutside(point);
			string text = ((outside > 0f) ? outside.ToString("F0") + "m outside the village" : "inside the village");
			CityPlan plan = (village.IsCity() ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null)
			{
				return(text);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 local = new Vector2(point.x - anchor.x, point.z - anchor.z);
			if (CityRange.Allows(plan, CityRange.Range.City, local))
			{
				return(text + ", inside the walls");
			}
			return(text + (CityRange.Allows(plan, CityRange.Range.CityAndFarm, local) ? ", by a farm" : ", outside the walls and farms"));
		}

		/// <summary>
		/// Works out what kept a viking from something to forage, for the totals - with no spot near enough to stand at
		/// or with only the whole path there missing, each told apart by whether the navmesh it needed was there to
		/// look at: the tiles by the thing for a spot to stand at, and the tiles over the way there for the path
		/// </summary>
		/// <param name="noPath">Whether only the whole path was missing</param>
		/// <param name="tilesNotBuilt">Whether any of the tiles it needed were never built</param>
		/// <returns>What was wrong</returns>
		internal static string ForageMissTrouble(bool noPath, bool tilesNotBuilt)
		{
			if (noPath)
			{
				return(tilesNotBuilt ? "no whole path, tiles on the way not built" : "no whole path, the tiles on the way built");
			}
			return(tilesNotBuilt ? "no navmesh by it, its tiles not built" : "no navmesh within reach of it, its tiles built");
		}

		/// <summary>
		/// Writes to the log a shopkeeper or Tavernkeeper minding its shop or tavern from outside it - one that got to its
		/// spot, or gave up on the way, standing outside the building's bounds, on its roof or not indoors (see Indoors) -
		/// with where it stands against its spot and the building's middle, how and when the spot was picked (see
		/// FloorSpot), whether the city's range refuses it, and how the navmesh tiles over the building have been built,
		/// and counts what was wrong (see ShopMissTrouble)
		/// </summary>
		/// <param name="shop">The shop or tavern</param>
		/// <param name="spot">The viking's spot in it</param>
		/// <param name="gaveUp">True when it gave up on the way, false when it got there</param>
		private void LogShopMiss(VillagePaths.House shop, Vector3 spot, bool gaveUp)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			Vector3 position = transform.position;
			bool inBounds = Village.InHouse(shop, position, -0.5f);
			bool onRoof = NavmeshRoofs.OnRoof(position);
			bool hasDoors = Village.HasDownstairsDoor(shop, Village.Doors(shop));
			bool underRoof = VikingWeather.UnderRoof(position + Vector3.up * IndoorRoofHeight);
			bool inRoom = (!hasDoors || VikingDoors.InRoom(position));
			if (inBounds && !onRoof && underRoof && inRoom)
			{
				return;
			}
			float distance = Utils.DistanceXZ(position, spot);
			float rise = position.y - spot.y;
			TestLog.Count("Minding the shop outside, by why", ShopMissTrouble(gaveUp, shopSpotIndoors, !OnHouseFloor(position.y, spot.y), distance > ArriveReach));
			string standing = (inBounds ? "inside its bounds" : "outside its bounds") + (onRoof ? ", on its roof" : "") + (underRoof ? ", under a roof" : ", not under a roof") + (hasDoors ? (inRoom ? ", in a door's room" : ", not in a door's room") : ", with no doors downstairs");
			string range = (CityReaches(spot) ? "" : "; the city's range refuses the spot");
			Plugin.Log.LogInfo("Shop: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ", " + CityProfessions.Of(nview.GetZDO()) + ") " + (gaveUp ? "gave up on the way to its spot, by " + mover : "got to its spot") + " and stands " + standing + ", " + distance.ToString("F1") + "m from the spot and " + rise.ToString("F1") + "m above it; the spot is at " + Coords.Of(spot, "F1") + ", picked " + (shopSpotIndoors ? "indoors" : "outdoors") + " " + (Time.time - shopSpotPicked).ToString("F0") + "s ago - " + shopSpotHow + "; the building's middle is at " + Coords.Of(shop.Center, "F1") + ", " + Utils.DistanceXZ(position, shop.Center).ToString("F1") + "m away" + range + "; over the building, " + NavmeshPoints.DescribeTiles(shop.Center, shop.HalfSize, -1f, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// Works out what had a shopkeeper or Tavernkeeper minding its shop or tavern from outside it, for the totals - it
		/// gave up on the way, its spot was picked outdoors, or it got to a spot picked indoors but stands off its height,
		/// short of it, or at it
		/// </summary>
		/// <param name="gaveUp">Whether it gave up on the way</param>
		/// <param name="spotIndoors">Whether its spot was picked indoors</param>
		/// <param name="offHeight">Whether it stands more than FloorSpotHeight above or below its spot</param>
		/// <param name="shortOf">Whether it stands farther than ArriveReach from its spot, seen from above</param>
		/// <returns>What was wrong</returns>
		internal static string ShopMissTrouble(bool gaveUp, bool spotIndoors, bool offHeight, bool shortOf)
		{
			if (gaveUp)
			{
				return(spotIndoors ? "gave up on the way to a spot indoors" : "gave up on the way to a spot outdoors");
			}
			if (!spotIndoors)
			{
				return("its spot picked outdoors");
			}
			if (offHeight)
			{
				return("by its indoor spot, off its height");
			}
			return(shortOf ? "short of its indoor spot" : "at its indoor spot, which isn't indoors");
		}

		/// <summary>
		/// Writes to the log why a viking of a village that keeps a butcher knife sets about slaughtering without it, or
		/// leaves the slaughter for later while the dead rise - its knife worn out, the chest it went for the knife in
		/// and why it came away without it, another viking holding it, no chest holding one, the nearest chest holding
		/// it being avoided or in use, or no slot or weight to spare for it - and what it wields instead. One that
		/// slaughters with a silver weapon (see SlaughtersWithSilver) isn't written
		/// </summary>
		/// <param name="tried">The chest its run for the knife went to, or null when it set out for none</param>
		/// <param name="missed">Why it came away from that chest without the knife (see ItemRun.Missed), or null</param>
		/// <param name="leaves">Whether it leaves the slaughter for later (see SlaughterWouldRise)</param>
		private void LogSlaughterWithoutKnife(Container tried, string missed, bool leaves)
		{
			if (!(TestLog.On || Player.m_debugMode) || OwnButcherKnife(true) != null || !VillageKeepsKnife() || SlaughtersWithSilver())
			{
				return;
			}
			Container chest = null;
			ItemDrop.ItemData knife = null;
			float nearest = float.MaxValue;
			foreach (Container each in LoadedChests())
			{
				if (each == null || !IsVillageChest(village, each))
				{
					continue;
				}
				ItemDrop.ItemData held = each.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsButcherKnife(item) && !VikingItems.IsCarried(item));
				float distance = Vector3.Distance(each.transform.position, transform.position);
				if (held != null && distance < nearest)
				{
					chest = each;
					knife = held;
					nearest = distance;
				}
			}
			string why;
			if (OwnButcherKnife(false) != null)
			{
				why = "the knife it holds is worn out";
			}
			else if (tried != null && tried.m_nview != null && tried.m_nview.IsValid())
			{
				why = "it went for the knife in the " + Utils.GetPrefabName(tried.gameObject) + " at " + Coords.Of(tried.transform.position, "F1") + " and came away without it - " + (missed ?? "no reason noted");
			}
			else if (chest == null)
			{
				Character holder = village.Vikings().Find((Character other) => other != humanoid && other is Humanoid held && held.GetInventory().GetAllItems().Exists(IsButcherKnife));
				why = ((holder != null) ? TestLog.Name(holder, "F1") + " holds the village's knife" : "no chest of the village holds a knife and none of its vikings carries one");
			}
			else
			{
				string where = Utils.GetPrefabName(chest.gameObject) + " at " + Coords.Of(chest.transform.position, "F1");
				if (!Usable(chest))
				{
					why = "the " + where + " that holds the knife isn't free - " + UnusableWhy(chest);
				}
				else if (humanoid.GetInventory().FindEmptySlot(false).x < 0)
				{
					why = "it has no empty slot for the knife from the " + where;
				}
				else if (WeightRoom(knife) < 1)
				{
					why = "it can't carry the weight of the knife from the " + where;
				}
				else
				{
					why = "no chest it may use held the knife as it set out, though the " + where + " holds it now";
				}
			}
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			string wields = ((weapon != null && weapon.m_dropPrefab != null) ? "holding " + weapon.m_dropPrefab.name : "nothing drawn yet");
			string does = (leaves ? " leaves the slaughter for later, with neither the village's butcher knife nor a silver weapon to keep the animal from rising - " : " slaughters without the village's butcher knife - ");
			Plugin.Log.LogInfo("Butcher: " + TestLog.Name(humanoid, "F1") + does + why + " - " + wields);
		}

		/// <summary>
		/// Describes for the log why the viking may not use a chest (see Usable) - one kept from the vikings, one it's
		/// leaving alone after failing to use it, or who has it open (see ChestHolder)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>The words, like "it was open by Astrid at (...) (Loot) for 2s"</returns>
		private string UnusableWhy(Container chest)
		{
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid())
			{
				return("it's gone");
			}
			if (!IsVillageChest(village, chest))
			{
				return("it's kept from the vikings");
			}
			if (Avoided(chest.m_nview.GetZDO().m_uid))
			{
				return("it's leaving it alone a while, having failed to use it");
			}
			return("it was " + ChestHolder(chest, out string _));
		}

		/// <summary>
		/// How long a viking goes after the livestock it's slaughtering before the log writes how the slaughter goes (see
		/// LogLongSlaughter), in seconds, and how far past the animal's size another character counts as beside it, in
		/// meters
		/// </summary>
		private const float SlaughterLogAfter = 30f;
		private const float SlaughterCrowdReach = 1.5f;

		/// <summary>
		/// The livestock and the job the viking's slaughter is followed for the log for, when it went after the animal,
		/// the animal's health then, the swings the viking has started at it and how often the animal lost health since,
		/// and whether the log has written the slaughter as a long one
		/// </summary>
		private Character slaughterAnimal;
		private Job slaughterJob;
		private float slaughterSince;
		private float slaughterStartHealth;
		private int slaughterSwings;
		private int slaughterHurts;
		private bool slaughterLogged;

		/// <summary>
		/// The characters LogSlaughterSwings looks through for those beside the animal
		/// </summary>
		private static readonly List<Character> slaughterCrowd = new List<Character>();

		/// <summary>
		/// Starts following the viking's slaughter of an animal for the log when it's a new one - another animal, or
		/// another job
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <param name="health">The animal's health now</param>
		private void KeepSlaughterLog(Character animal, float health)
		{
			if (animal == slaughterAnimal && job == slaughterJob)
			{
				return;
			}
			slaughterAnimal = animal;
			slaughterJob = job;
			slaughterSince = Time.time;
			slaughterStartHealth = health;
			slaughterSwings = 0;
			slaughterHurts = 0;
			slaughterLogged = false;
		}

		/// <summary>
		/// Describes for the log how the viking's slaughter of an animal has gone - how long it has gone after it, the
		/// swings it started, how often the animal lost health and its health from then to now, what the viking wields
		/// and its durability, how far off it is, how much higher the animal stands, how far from the way the animal faces
		/// the viking is - 0 at its head, 90 at its side and 180 at its tail - and who stands beside the animal
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <returns>The words</returns>
		private string LogSlaughterSwings(Character animal)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			string wields = "nothing drawn";
			if (weapon != null && weapon.m_dropPrefab != null)
			{
				float max = weapon.GetMaxDurability();
				wields = TestLog.ItemName(weapon) + ((weapon.m_shared.m_useDurability && max > 0f) ? " at " + Mathf.RoundToInt(weapon.m_durability / max * 100f) + "% durability" : "");
			}
			slaughterCrowd.Clear();
			Character.GetCharactersInRange(animal.transform.position, animal.GetRadius() + SlaughterCrowdReach, slaughterCrowd);
			List<string> beside = new List<string>();
			foreach (Character other in slaughterCrowd)
			{
				if (other != null && other != animal && other != humanoid && !other.IsDead())
				{
					beside.Add(TestLog.Name(other));
				}
			}
			float distance = Utils.DistanceXZ(transform.position, animal.transform.position);
			Vector3 toViking = transform.position - animal.transform.position;
			float higher = -toViking.y;
			toViking.y = 0f;
			string stands = "the animal standing " + Mathf.Abs(higher).ToString("F1") + "m " + ((higher < 0f) ? "lower" : "higher") + " with the viking " + Vector3.Angle(animal.transform.forward, toViking).ToString("F0") + " degrees off the way it faces, ";
			return("after " + (Time.time - slaughterSince).ToString("F0") + "s, " + slaughterSwings + " swings started, it lost health " + slaughterHurts + " times, from " + slaughterStartHealth.ToString("F0") + " to " + animal.GetHealth().ToString("F0") + " of " + animal.GetMaxHealth().ToString("F0") + ", wielding " + wields + ", " + distance.ToString("F1") + "m off, " + stands + ((beside.Count > 0) ? "beside it " + string.Join(", ", beside) : "no one else beside it"));
		}

		/// <summary>
		/// Describes for the log what the game's AI knows of the livestock the viking is slaughtering - whether it sees or
		/// hears the animal, the spot it takes the animal to be at, which it walks to while it does neither, and how far
		/// the animal is from there - with what moved the viking last and its last path search (see DescribeGamePath)
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		/// <returns>The words</returns>
		private string DescribeSlaughterAim(Character animal)
		{
			Vector3 known = ai.m_lastKnownTargetPos;
			string senses = (ai.CanSeeTarget(animal) ? "sees" : "doesn't see") + " and " + (ai.CanHearTarget(animal) ? "hears" : "doesn't hear") + " it";
			string spot = "takes it to be at " + Coords.Of(known, "F1") + ", " + Utils.DistanceXZ(known, animal.transform.position).ToString("F1") + "m from where it is, " + (ai.m_beenAtLastPos ? "and has been there" : "and hasn't been there yet");
			return("its AI " + senses + ", " + spot + "; moved by " + lastMover + "; " + DescribeGamePath());
		}

		/// <summary>
		/// Writes to the log, once a slaughter, a viking that has gone after the livestock it's slaughtering for
		/// SlaughterLogAfter seconds without killing it, with how the slaughter has gone (see LogSlaughterSwings) and where
		/// its AI takes the animal to be (see DescribeSlaughterAim)
		/// </summary>
		/// <param name="animal">The livestock it's slaughtering</param>
		private void LogLongSlaughter(Character animal)
		{
			if (!(TestLog.On || Player.m_debugMode) || slaughterLogged || animal != slaughterAnimal || Time.time - slaughterSince < SlaughterLogAfter)
			{
				return;
			}
			slaughterLogged = true;
			TestLog.Count("Troubles", "slaughter going long");
			Plugin.Log.LogWarning("Slaughter: " + LogName() + " hasn't killed " + TestLog.Name(animal) + " yet - " + LogSlaughterSwings(animal) + " - " + DescribeSlaughterAim(animal) + " - " + LogDoing());
		}

		/// <summary>
		/// How far from a point beside a bed or other furniture (see BedSides) the navmesh is looked for, and the most it
		/// can stand above the piece's floor - less than a bed's top, so the navmesh on the piece isn't taken for the
		/// floor - in meters
		/// </summary>
		private const float BedSideProbe = 0.5f;
		private const float BedSideRise = 0.3f;

		/// <summary>
		/// Describes, for the line written when the viking couldn't reach a bed, the spot it walked to and how the floor
		/// beside the bed stands (see FloorBeside and DescribeMiss) - or the spot itself when the floor beside it has no
		/// navmesh - how far across and above or below it stood from the bed's nearest edge and what its reach found
		/// (see Reaches), and counts what was wrong. The bed's spawn point lies on the bed's top, whose navmesh no path
		/// reaches, so the paths are tested to the floor beside it. For the spot the viking's walk headed for - the
		/// floor beside the bed found when it set off, or the bed's own spot when that had no navmesh (see RestJob.AimAt)
		/// - it adds the viking's route there through the doors worked out again (see VikingDoors.DescribeRouteFor) and
		/// how the spot stands toward its house's doors (see VikingDoors.DescribeHouseDoors), counting what the route
		/// came to
		/// </summary>
		/// <param name="bed">The bed</param>
		/// <param name="spot">Where it walked to, to lie down in it</param>
		/// <returns>The description, starting with " - ", or nothing when the test log is off and it isn't debug mode</returns>
		private string DescribeBedMiss(Bed bed, Vector3 spot)
		{
			if (bed == null || !(TestLog.On || Player.m_debugMode))
			{
				return("");
			}
			bool beside = FloorBeside(bed, out Vector3 floor, out int side);
			string detail = DescribeMiss((beside ? floor : spot), bed.transform.position, out string trouble);
			string besideText = (beside ? "the floor beside it at " + Coords.Of(floor, "F1") + ", " + ((side == 0) ? "on the side facing the viking" : "on side " + side + " of 4, with none on the side facing the viking") + ", is " : "with no navmesh on the floor beside it within " + BedSideProbe.ToString("F1") + "m of " + (BedSides.Out + BedSideProbe).ToString("F1") + "m out from its sides, the spot is ");
			TestLog.Count("Beds out of reach, by what's wrong", trouble);
			TestLog.Count("Beds out of reach, by the floor beside them", (beside ? "navmesh beside it" : "no navmesh beside it"));
			WearNTear piece = bed.GetComponent<WearNTear>();
			string edge = "";
			if (piece != null)
			{
				Vector3 feet = transform.position;
				Vector3 nearest = NearestPoint(piece, feet);
				float rise = nearest.y - feet.y;
				Reaches(bed.gameObject);
				edge = ", and the bed's nearest edge " + Utils.DistanceXZ(nearest, feet).ToString("F1") + "m from the viking across and " + Mathf.Abs(rise).ToString("F1") + "m " + ((rise >= 0f) ? "above" : "below") + " its feet, " + DescribeReach();
			}
			string route = VikingDoors.DescribeRouteFor(humanoid, spot, out string outcome);
			TestLog.Count("Beds out of reach, by the route worked out again", outcome);
			string houseDoors = "";
			if (village != null && village.HouseAround(spot, 0f, out VillagePaths.House house))
			{
				houseDoors = ", " + VikingDoors.DescribeHouseDoors(spot, house, out int _, out bool _);
			}
			string own = "; for the spot it walked to, " + route + houseDoors;
			return(" - it walked to " + Coords.Of(spot, "F1") + ", " + Utils.DistanceXZ(spot, bed.transform.position).ToString("F1") + "m from the bed, and " + besideText + detail + edge + own);
		}

		/// <summary>
		/// Finds a point on the navmesh on the floor beside a bed or other piece of furniture - at one of the points
		/// beside its solid colliders' bounds (see BedSides.Points), the side facing the viking first, within
		/// BedSideProbe of it and no more than BedSideRise above or below the floor the piece stands on, which is where
		/// the piece itself stands, and in sight of the piece's middle on that floor (see VikingDoors.InSight). A piece
		/// against a wall has a point past the wall, which can have navmesh at the same height, like a balcony outside
		/// an upstairs room. The first that joins the floor of the house the piece is in is taken (see JoinsFloorOf), or
		/// with none that does, the first of them
		/// </summary>
		/// <param name="piece">The bed or other piece</param>
		/// <param name="point">Given the point, or the piece's position when there's none</param>
		/// <param name="side">Given which of the points it was - 0 for the side facing the viking, and 1 to 4 for the
		/// piece's sides - or -1 when there's none</param>
		/// <returns>False when the floor beside the piece has no navmesh</returns>
		private bool FloorBeside(Component piece, out Vector3 point, out int side)
		{
			point = piece.transform.position;
			side = -1;
			bool any = false;
			Bounds bounds = new Bounds(point, Vector3.zero);
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				if (!any)
				{
					bounds = collider.bounds;
					any = true;
				}
				else
				{
					bounds.Encapsulate(collider.bounds);
				}
			}
			float floor = piece.transform.position.y;
			Vector3 feet = transform.position;
			List<Vector3> points = BedSides.Points(bounds.center, bounds.extents, floor, feet);
			// With the viking right over the bed's middle there's no side facing it, so the sides are numbered from the
			// first point
			int first = ((points.Count > 4) ? 0 : 1);
			Vector3 middle = new Vector3(bounds.center.x, floor, bounds.center.z);
			for (int i = 0; i < points.Count; i++)
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 valid, points[i], BedSideProbe, Pathfinding.AgentType.Humanoid) || Mathf.Abs(valid.y - floor) > BedSideRise)
				{
					continue;
				}
				if (!VikingDoors.InSight(middle, valid, null))
				{
					continue;
				}
				bool joins = JoinsFloorOf(valid, piece.transform.position);
				if (joins || side < 0)
				{
					point = valid;
					side = i + first;
				}
				if (joins)
				{
					return(true);
				}
			}
			return(side >= 0);
		}

		/// <summary>
		/// Describes for the log a spot the viking couldn't get to on its way to something - how far it is, whether it's
		/// within the bounds of the house the thing stands in (see Village.HouseAround), whether the viking has a whole
		/// path to it, with the navmesh the path starts from when that's away from the viking (see PathCorners.StartNote),
		/// and to the village's open ground, whether the spot has one to the open ground and, when it hasn't,
		/// how long ago its navmesh tile was built (see NavmeshPoints.DescribeTiles) and where its own patch of navmesh
		/// ends toward the open ground (see DescribePatchEnd), how long ago the zones under the
		/// viking, the spot and the rally point were loaded here (see ZonesLoadedNote), whether the viking stands off its
		/// navmesh, what moved it last, the door its way goes through, and when it was walking to that door, its way to
		/// the point before it (see VikingDoors.DescribeApproach) and the game AI's last path search (see
		/// DescribeGamePath), counting how the way there stood, how the viking and the spot stand toward the houses' rooms
		/// (see VikingDoors.DescribeRooms), for a spot inside the house, how it stands toward the house's doors and the
		/// door nearest it (see VikingDoors.DescribeHouseDoors), counting whether the path from any outer door reaches it,
		/// the other house it was held up at, when it was (see HeldUpAtOtherHouse), and what stands in front of it (see
		/// InFrontNote)
		/// </summary>
		/// <param name="spot">The spot it walked to</param>
		/// <param name="thing">Where the thing it was after stands</param>
		/// <param name="trouble">Given what was wrong, for the totals (see MissTrouble)</param>
		/// <returns>The description</returns>
		private string DescribeMiss(Vector3 spot, Vector3 thing, out string trouble)
		{
			Vector3 position = transform.position;
			Pathfinding pathfinding = Pathfinding.instance;
			bool toSpot = (pathfinding != null && pathfinding.HavePath(position, spot, Pathfinding.AgentType.Humanoid));
			bool toOpen = (pathfinding != null && village != null && pathfinding.HavePath(position, village.RallyPoint(), Pathfinding.AgentType.Humanoid));
			bool spotToOpen = (pathfinding != null && village != null && pathfinding.HavePath(spot, village.RallyPoint(), Pathfinding.AgentType.Humanoid));
			// A spot cut off from the open ground is either shut in, by a door or a way in that isn't on the navmesh, or
			// on a tile built before what joins it went up
			string spotOpen = (spotToOpen ? "a whole path from the spot to the open ground" : "no whole path from the spot to the open ground (" + NavmeshPoints.DescribeTiles(spot, 0f, -1f, Pathfinding.AgentType.Humanoid) + ")" + DescribePatchEnd(spot));
			bool offMesh = OffItsNavmesh();
			VillagePaths.House house = new VillagePaths.House();
			bool hasHouse = (village != null && village.HouseAround(thing, 0f, out house));
			bool spotInside = (hasHouse && Village.InHouse(house, spot, 0f));
			string where = (hasHouse ? (spotInside ? "within" : "outside") + " the bounds of the house at " + Coords.Of(house.Center) : "where no house is");
			bool elsewhere = HeldUpAtOtherHouse(thing, out VillagePaths.House held);
			string heldAt = (elsewhere ? ", the viking held up at another house, the one at " + Coords.Of(held.Center) : "");
			string door = VikingDoors.DebugLine(humanoid).Trim();
			string approach = VikingDoors.DescribeApproach(humanoid, out string approachWay);
			if (approachWay != null)
			{
				TestLog.Count("Walks to a door held up, by the way to the point before it", approachWay);
				approach += ", " + DescribeGamePath();
			}
			trouble = MissTrouble(offMesh, elsewhere, toOpen, hasHouse && !spotInside, toSpot, VikingDoors.InOneRoom(position, spot));
			string houseDoors = "";
			if (spotInside)
			{
				houseDoors = ", " + VikingDoors.DescribeHouseDoors(spot, house, out int outer, out bool wholeFromDoor);
				TestLog.Count("Spots in a house out of reach, by the way from its outer doors", HouseWayTrouble(outer, wholeFromDoor));
			}
			return(Utils.DistanceXZ(position, spot).ToString("F1") + "m from the viking, " + where + ", with " + (toSpot ? "a" : "no") + " whole path from the viking to it" + PathCorners.StartNote(Pathfinding.AgentType.Humanoid, position) + " and " + (toOpen ? "a" : "no") + " whole path from the viking to the open ground, " + spotOpen + ", " + ZonesLoadedNote(spot, "the spot's", true) + ", the viking " + (offMesh ? "off" : "on") + " its navmesh, moved by " + mover + ", " + ((door.Length > 0) ? door : "no door on its way") + approach + ", the viking and the spot " + VikingDoors.DescribeRooms(position, spot) + houseDoors + heldAt + InFrontNote(spot));
		}

		/// <summary>
		/// How near a tile edge or a ladder run's foot or head the end of a spot's patch of navmesh has to be to be put
		/// down to it, for DescribePatchEnd, in meters
		/// </summary>
		private const float PatchEdgeNear = 2f;
		private const float PatchLadderNear = 2f;

		/// <summary>
		/// The corners of the way DescribePatchEnd finds from a spot toward the open ground
		/// </summary>
		private static readonly List<Vector3> patchWay = new List<Vector3>();

		/// <summary>
		/// Describes for the log how far a spot cut off from the village's open ground has a way toward it - where its own
		/// patch of navmesh reaches nearest the open ground, how far that is from the nearest tile edge (see
		/// NavmeshPoints.NearestTileEdge), whose navmesh only links join (see SeamLinks), and the ladder run whose foot or
		/// head is nearest there within PatchLadderNear (see LadderLinks.NearestRunEnd), and the ladder runs of the house
		/// around the spot (see DescribeHouseRuns) - and counts which of those the patch ends by (see PatchEndKind),
		/// telling a seam left unjoined from a ladder left unlinked from a gap in what's built
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The description, starting with ", ", or nothing when there's no village or pathfinding</returns>
		private string DescribePatchEnd(Vector3 spot)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null || village == null)
			{
				return("");
			}
			Vector3 open = village.RallyPoint();
			if (!pathfinding.GetPath(spot, open, patchWay, Pathfinding.AgentType.Humanoid, false, false, true) || patchWay.Count == 0)
			{
				TestLog.Count("Spots cut off from the open ground, by where their patch ends", PatchEndKind(false, false, false));
				return(", with no way found from it toward the open ground");
			}
			Vector3 end = patchWay[patchWay.Count - 1];
			float edge = NavmeshPoints.NearestTileEdge(end, pathfinding.m_tileSize, out bool acrossX, out float line);
			LadderLinks.RunNote run = LadderLinks.NearestRunEnd(end, PatchLadderNear, out bool head, out float ladderDistance);
			string ladder;
			if (run == null)
			{
				ladder = "no ladder run's foot or head within " + PatchLadderNear.ToString("F0") + "m of it";
			}
			else
			{
				string linked = ((run.Why != null) ? "left unlinked, " + run.Why : "linked " + run.Made + " times");
				ladder = "the " + (head ? "head" : "foot") + " of the ladder run from " + Coords.Of(run.Run.Foot, "F1") + " to " + Coords.Of(run.Run.Head, "F1") + " " + ladderDistance.ToString("F1") + "m from it, " + linked;
			}
			TestLog.Count("Spots cut off from the open ground, by where their patch ends", PatchEndKind(true, edge <= PatchEdgeNear, run != null));
			return(", its own patch reaching toward the open ground as far as " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(spot, end).ToString("F1") + "m from the spot and " + Utils.DistanceXZ(end, open).ToString("F1") + "m short of the open ground, " + edge.ToString("F1") + "m from the tile edge at " + (acrossX ? "x" : "z") + " = " + line.ToString("F0") + ", with " + ladder + DescribeHouseRuns(spot));
		}

		/// <summary>
		/// Describes for the log the ladder runs of the last look (see LadderLinks.Notes) with a foot or head within the
		/// bounds of the house around a spot cut off from the open ground - each run's foot and head, whether it was
		/// linked or why not, and whether a path from the spot reaches its foot and its head - and counts whether the
		/// spot's patch reaches the head or foot of any of them, telling stairs left unjoined to the spot's floor from a
		/// floor cut off some other way
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The description, starting with "; ", or nothing when the spot isn't in a house</returns>
		private string DescribeHouseRuns(Vector3 spot)
		{
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null || village == null || !village.HouseAround(spot, 0f, out VillagePaths.House house))
			{
				return("");
			}
			List<string> runs = new List<string>();
			bool reached = false;
			foreach (LadderLinks.RunNote note in LadderLinks.Notes())
			{
				if (!Village.InHouse(house, note.Run.Foot, 0f) && !Village.InHouse(house, note.Run.Head, 0f))
				{
					continue;
				}
				bool toFoot = pathfinding.HavePath(spot, note.Run.Foot, Pathfinding.AgentType.Humanoid);
				bool toHead = pathfinding.HavePath(spot, note.Run.Head, Pathfinding.AgentType.Humanoid);
				reached |= (toFoot || toHead);
				string linked = ((note.Why != null) ? "left unlinked, " + note.Why : "linked " + note.Made + " times");
				runs.Add("from " + Coords.Of(note.Run.Foot, "F1") + " to " + Coords.Of(note.Run.Head, "F1") + ", " + linked + ", the spot with " + (toFoot ? "a" : "no") + " whole path to its foot and " + (toHead ? "a" : "no") + " whole path to its head");
			}
			TestLog.Count("Spots cut off from the open ground in a house, by its ladder runs", ((runs.Count == 0) ? "no runs" : (reached ? "a run's end on the spot's patch" : "no run's end on the spot's patch")));
			if (runs.Count == 0)
			{
				return("; the house at " + Coords.Of(house.Center) + " has no ladder run");
			}
			return("; the ladder runs of the house at " + Coords.Of(house.Center) + ": " + string.Join(" | ", runs));
		}

		/// <summary>
		/// Names, for the totals, where the patch of navmesh of a spot cut off from the open ground ends (see
		/// DescribePatchEnd)
		/// </summary>
		/// <param name="found">Whether a way toward the open ground was found from the spot at all</param>
		/// <param name="nearEdge">Whether the patch ends within PatchEdgeNear of a tile edge</param>
		/// <param name="nearLadder">Whether it ends within PatchLadderNear of a ladder run's foot or head</param>
		/// <returns>What the patch ends by</returns>
		internal static string PatchEndKind(bool found, bool nearEdge, bool nearLadder)
		{
			if (!found)
			{
				return("no way found from the spot");
			}
			if (nearEdge && nearLadder)
			{
				return("by a tile edge and a ladder run's end");
			}
			if (nearEdge)
			{
				return("by a tile edge");
			}
			if (nearLadder)
			{
				return("by a ladder run's end");
			}
			return("away from tile edges and ladders");
		}

		/// <summary>
		/// Describes for the log the game AI's last path search, which leaves out the areas the viking keeps off - where
		/// it was looking for, how long ago, and whether it found a path, with how many corners and where it ends
		/// </summary>
		/// <returns>The description, like "the game AI's last search, for (...) 0.4s ago, found a path of 3 corners
		/// ending at (...), 0.2m from where it was looking for"</returns>
		private string DescribeGamePath()
		{
			string search = "the game AI's last search, for " + Coords.Of(ai.m_lastFindPathTarget, "F1") + " " + (Time.time - ai.m_lastFindPathTime).ToString("F1") + "s ago, ";
			if (!ai.m_lastFindPathResult)
			{
				return(search + "found no path");
			}
			if (ai.m_path.Count == 0)
			{
				return(search + "found a path, all of it walked");
			}
			Vector3 end = ai.m_path[ai.m_path.Count - 1];
			return(search + "found a path of " + ai.m_path.Count + " corners left ending at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(end, ai.m_lastFindPathTarget).ToString("F1") + "m from where it was looking for and " + (ai.m_lastFindPathTarget.y - end.y).ToString("F1") + "m below it");
		}

		/// <summary>
		/// Names, for the totals, how a spot inside a house that a viking couldn't get to stands toward the house's outer
		/// doors (see VikingDoors.DescribeHouseDoors)
		/// </summary>
		/// <param name="outer">How many outer doors the house has</param>
		/// <param name="whole">Whether the path from inside any of them reaches the spot (see
		/// VikingDoors.DescribeHouseDoors)</param>
		/// <returns>"no outer door", "a whole path from an outer door" or "no whole path from any outer door"</returns>
		internal static string HouseWayTrouble(int outer, bool whole)
		{
			if (outer == 0)
			{
				return("no outer door");
			}
			return((whole ? "a whole path from an outer door" : "no whole path from any outer door"));
		}

		/// <summary>
		/// Works out what kept a viking from a spot, for the totals, the first of these that holds: the viking off its
		/// navmesh, the viking held up at another house than the thing's (see HeldUpAtOtherHouse), no whole path to a
		/// spot in its own room, no way out to the open ground, the spot outside the thing's house, no whole path to the
		/// spot, or else none of those. A shut door cuts a room's navmesh off from the open ground, so a viking with no
		/// way out of the room it shares with the spot is held up by the path to the spot instead
		/// </summary>
		/// <param name="offMesh">Whether the viking stands off its navmesh</param>
		/// <param name="elsewhere">Whether the viking is held up at another house than the thing's</param>
		/// <param name="toOpen">Whether it has a whole path to the village's open ground</param>
		/// <param name="outsideHouse">Whether the spot lies outside the bounds of the house the thing stands in</param>
		/// <param name="toSpot">Whether it has a whole path to the spot</param>
		/// <param name="oneRoom">Whether it and the spot are in one of the same rooms</param>
		/// <returns>What was wrong</returns>
		internal static string MissTrouble(bool offMesh, bool elsewhere, bool toOpen, bool outsideHouse, bool toSpot, bool oneRoom)
		{
			if (offMesh)
			{
				return("the viking off its navmesh");
			}
			if (elsewhere)
			{
				return("the viking held up at another house");
			}
			if (oneRoom && !toSpot)
			{
				return("no whole path to the spot");
			}
			if (!toOpen)
			{
				return("the viking with no way to the open ground");
			}
			if (outsideHouse)
			{
				return("the spot outside the house");
			}
			if (!toSpot)
			{
				return("no whole path to the spot");
			}
			return("a whole path to the spot");
		}
	}
}
