using System.Collections.Generic;
using Kriona.Areas;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps each village's head count - how many PC vikings it was generated with - and brings back the ones it's
	/// missing after they die, one at a time
	/// </summary>
	/// <remarks>
	/// Whoever owns a village's generator looks after it, and everything it keeps track of is in the generator's ZDO,
	/// so it carries over reloads and owner changes. A viking's death is reported to every client, and only the one
	/// that owns the generator notes it. The next viking comes back a game day after the last one did or after its
	/// death, whichever is later - three days when a player killed it - once no enemy is near the village, at a spot no
	/// player is near or can see outside the farm's fence, and walks in. Enemies that hold the village past EnemyPatience
	/// have the vikings due come back together once they outnumber them. A viking that went missing without its death
	/// being noted is counted as dying when it's found missing
	/// </remarks>
	internal static class VillageRespawn
	{
		/// <summary>
		/// On a farm's generator, how many PC vikings its village was generated with, and that its houses were
		/// given their planned number of vikings each, so its head count can be worked out from them
		/// </summary>
		public static readonly int HeadCountKey = "kriona.VikingVillages.villageHeadCount".GetStableHashCode();
		public static readonly int PlannedKey = "kriona.VikingVillages.villagePlanned".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, that its village has had every viking it starts with
		/// </summary>
		public static readonly int PopulatedKey = "kriona.VikingVillages.villagePopulated".GetStableHashCode();

		/// <summary>
		/// On a viking, that it's one of those its village started with, rolled up together as the village was first
		/// populated - so they share the village's pockets out between them (see VikingCore.ShareTrinkets)
		/// </summary>
		public static readonly int StarterKey = "kriona.VikingVillages.vikingStarter".GetStableHashCode();

		/// <summary>
		/// On a farm's generator, the deaths waiting for a viking to come back in their place - when each happened and
		/// whether a player killed it - and when the last viking came back, in ZNet time ticks
		/// </summary>
		public static readonly int DeathsKey = "kriona.VikingVillages.villageDeaths".GetStableHashCode();
		public static readonly int LastRespawnKey = "kriona.VikingVillages.villageLastRespawn".GetStableHashCode();

		/// <summary>
		/// The routed RPC that tells every client a PC viking died, with where its village's farm stands, when it
		/// died in ZNet time ticks and whether a player killed it
		/// </summary>
		public const string DeathRpc = "kriona.VikingVillages.VillageDeath";

		/// <summary>
		/// The fewest and most PC vikings a house is planned to hold
		/// </summary>
		private const int HouseHeadsMin = 2;
		private const int HouseHeadsMax = 2;


		/// <summary>
		/// Seconds between looks at which zones are loaded, and between looks after the villages this client owns
		/// </summary>
		private const float ZoneInterval = 1f;
		private const float CheckInterval = 5f;

		/// <summary>
		/// Seconds between looks after the villages this client owns while one is still being set up, and the fewest
		/// milliseconds a step of setting one up has to take to be written to the log (see Timed)
		/// </summary>
		private const float SetupInterval = 1f;
		private const double TimingLogMin = 10.0;

		/// <summary>
		/// How many steps setting up a settled village takes (see SetUpStep), and how long they may take in one look after
		/// it before the rest wait for the next frame, in milliseconds
		/// </summary>
		private const int SetUpStepCount = 10;
		private const double SetUpBudget = 15.0;

		/// <summary>
		/// How long spawning the vikings a village starts with may take in one look after it before the rest wait for the
		/// next frame, in milliseconds - at least one comes each frame, and a city's take a second or two
		/// </summary>
		private const double SpawnBudget = 4.0;

		/// <summary>
		/// The villages partway through spawning the vikings they start with, which go on next frame, by their ZDOs - their
		/// pens tamed and a city's walls cleared as they started
		/// </summary>
		private static readonly HashSet<ZDOID> spawningIn = new HashSet<ZDOID>();

		/// <summary>
		/// The step each village's setting up stopped at for the time spent, by its generator's ZDO (see SetUpSteps)
		/// </summary>
		private static readonly Dictionary<ZDOID, int> setUpStepAt = new Dictionary<ZDOID, int>();

		/// <summary>
		/// Seconds a zone has to have been loaded before what's in it is judged, so its objects have all arrived
		/// </summary>
		private const float SettleTime = 15f;

		/// <summary>
		/// Seconds a village's vikings have to keep not adding up to its head count before it's put right, so a death
		/// on its way to being noted isn't counted twice
		/// </summary>
		private const float MismatchTime = 20f;

		/// <summary>
		/// How far past the village's edge an enemy keeps a viking from coming back, how far from where it would come
		/// from one keeps it from coming there, how far from every player it comes back, and how far past the edge its
		/// vikings are counted, in meters
		/// </summary>
		public const float EnemyReach = 10f;
		private const float ArrivalClear = 20f;
		private const float PlayerClearance = 20f;
		private const float StrayReach = 100f;

		/// <summary>
		/// How many game days a viking takes to come back, and how many when a player killed it
		/// </summary>
		private const float RespawnDays = 1f;
		private const float PlayerKillDays = 3f;

		/// <summary>
		/// How many open spots are tried for one out of every player's sight, and how long a village looks for one
		/// before a viking comes where a player is near or can see it, in seconds
		/// </summary>
		private const int HiddenTries = 5;
		private const float SpotPatience = 120f;

		/// <summary>
		/// Since when each village has been looking for a spot for a viking coming to it, and when it last looked, by its
		/// generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, float> searchingSince = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> lastSearch = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Since when an enemy has been in or near each village while a viking was due to come to it, and when one was
		/// last found there, by its generator's ZDO, by Time.time on this client
		/// </summary>
		private static readonly Dictionary<ZDOID, float> enemySince = new Dictionary<ZDOID, float>();
		private static readonly Dictionary<ZDOID, float> enemyLastSeen = new Dictionary<ZDOID, float>();

		/// <summary>
		/// How long a village can go unlooked at for enemies before the wait for them to leave starts over, in seconds -
		/// a village is only looked at while a viking is due to come to it, so a longer gap means a new wait
		/// </summary>
		internal const float EnemyWaitGap = CheckInterval * 3f;

		/// <summary>
		/// How long an enemy in or near a village keeps a viking from coming to it, in seconds - after that it comes
		/// anyway, from a spot clear of enemies (see FindArrivalSpot), rather than waiting on monsters a raid left behind
		/// that may never go - unless a raid is still on. Vikings coming back then come together (see TryRespawn)
		/// </summary>
		internal const float EnemyPatience = 600f;

		/// <summary>
		/// How far from the first of a group of vikings coming back together the others start, in meters
		/// </summary>
		private const float GroupSpread = 2f;

		/// <summary>
		/// Why each village's vikings due back haven't come yet - no spot for them to come from, or enough of them still to
		/// be due to come back together - by its generator's ZDO, for the debug hover text (see TryRespawn)
		/// </summary>
		private static readonly Dictionary<ZDOID, string> dueWaits = new Dictionary<ZDOID, string>();

		/// <summary>
		/// How far from the spot a viking notes as its village the generator can stand, and how far from a house's
		/// middle a viking's noted home can be and still be that house, in meters
		/// </summary>
		private const float FarmReach = 16f;
		private const float HomeMatch = 1f;

		/// <summary>
		/// The most deaths a village keeps waiting
		/// </summary>
		private const int MaxDeaths = 64;

		/// <summary>
		/// A death waiting for a viking to come back in its place
		/// </summary>
		internal struct Death
		{
			public long Time;
			public bool ByPlayer;
		}

		/// <summary>
		/// A village's vikings not adding up to its head count - since when, and whether there were too few or too many
		/// </summary>
		private struct Mismatch
		{
			public float Since;
			public int Sign;
		}

		private static readonly int PlayerPrefabHash = "Player".GetStableHashCode();

		private static int sightMask;
		private static float nextZoneCheck;
		private static float nextCheck;

		/// <summary>
		/// When each loaded zone was found loaded, by Time.time
		/// </summary>
		private static readonly Dictionary<Vector2s, float> zoneLoadedSince = new Dictionary<Vector2s, float>();

		/// <summary>
		/// The zones this client generated in the world being played (see NoteGenerated)
		/// </summary>
		private static readonly HashSet<Vector2s> generatedHere = new HashSet<Vector2s>();

		/// <summary>
		/// The villages whose vikings don't add up to their head count
		/// </summary>
		private static readonly Dictionary<ZDOID, Mismatch> mismatches = new Dictionary<ZDOID, Mismatch>();

		/// <summary>
		/// How often a village still waiting for the vikings it starts with logs why, in seconds, and when each last did,
		/// by its generator's ZDO, by Time.time on this client
		/// </summary>
		private const float UnpopulatedLogInterval = 30f;
		private static readonly Dictionary<ZDOID, float> unpopulatedLogged = new Dictionary<ZDOID, float>();

		/// <summary>
		/// When each village waiting for the vikings it starts with last logged that it hasn't all loaded, by its
		/// generator's ZDO, by Time.time on this client (see LogUnsettled)
		/// </summary>
		private static readonly Dictionary<ZDOID, float> unsettledLogged = new Dictionary<ZDOID, float>();

		/// <summary>
		/// The loaded villages Update looks after, copied before it goes through them, since what it does to one can
		/// load or forget another
		/// </summary>
		private static readonly List<Village> checking = new List<Village>();

		/// <summary>
		/// Notes which zones around the loaded villages are loaded every ZoneInterval seconds, and looks after the
		/// villages this client owns every CheckInterval seconds, or SetupInterval while one is still being set up or
		/// moved into, or the next frame while one's set-up steps wait for time (see SetUpSteps) - noting their houses, records and head counts, putting
		/// right the deaths they're missing and bringing back the vikings they're due - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (ZNetScene.instance == null || ZoneSystem.instance == null || ZNet.instance == null || ZDOMan.instance == null || !ServerCheck.Active)
			{
				return;
			}
			if (Time.time >= nextZoneCheck)
			{
				nextZoneCheck = Time.time + ZoneInterval;
				TrackZones();
			}
			if (Time.time < nextCheck)
			{
				return;
			}
			// While a village is still being set up, it's looked after every SetupInterval, so each step follows the last
			// without waiting out CheckInterval
			bool settingUp = false;
			bool soon = false;
			checking.Clear();
			checking.AddRange(Village.Loaded());
			foreach (Village village in checking)
			{
				if (!village.IsOwner())
				{
					continue;
				}
				if (village.NeedsAllHouses())
				{
					RecordAllHouses(village);
					settingUp = true;
					continue;
				}
				// Nothing is set up and no viking comes until the bonfire is built, since a farm with no room for one stays
				// abandoned. A village a player started has no houses until its beds bring them
				if (village.Houses.Count == 0 && !village.IsFounded())
				{
					continue;
				}
				if (!VillagePaths.Laid(village.Zdo))
				{
					settingUp = true;
					continue;
				}
				VillageNames.TryAutoName(village);
				Timed("supporting pieces", village, () => VillageSupport.TrySupport(village));
				bool settled = Settled(village);
				bool noted = VillageRecords.IsNoted(village);
				settingUp |= (!settled || !noted);
				if (settled && !SetUpSteps(village, noted))
				{
					settingUp = true;
					soon = true;
					continue;
				}
				if (!settled)
				{
					LogUnsettled(village);
				}
				if (!EnsureHeadCount(village, settled) || !settled)
				{
					continue;
				}
				CityPlanCheck.Check(village);
				// Those at a city's farm in the Meadows count too, so nobody takes their place before the farm has loaded
				if (village.IsCity() && !CityOutpostBuilder.Arrived(village.Zdo))
				{
					settingUp = true;
					continue;
				}
				List<ZDO> vikings = Census(village);
				if (!Populated(village, vikings, out bool spawning))
				{
					settingUp = true;
					soon |= spawning;
					continue;
				}
				VillageBeds.Update(village, vikings);
				VillageBeds.AssignBeds(village, vikings);
				VillageTravel.Arrive(village, vikings);
				CityDeaths.Settle(village, vikings);
				CheckCount(village, vikings);
				TryRespawn(village, vikings);
				CityJoining.Update(village, vikings);
				CityStandIns.Update(village, vikings);
			}
			nextCheck = (soon ? Time.time : Time.time + (settingUp ? SetupInterval : CheckInterval));
		}

		/// <summary>
		/// Runs the steps of setting up a settled village, in order, from the one it stopped at the last time, until they
		/// have all run or SetUpBudget is spent - a step putting up a lot of pieces, like a city's, can take tens of
		/// milliseconds, so a new city's steps are spread over frames. Once a village is set up the steps find little
		/// left to do, so they mostly all run in one look
		/// </summary>
		/// <param name="village">The village, settled and owned by this client</param>
		/// <param name="noted">Whether its pieces were noted as the look after it started</param>
		/// <returns>True when every step has run, false when it stopped for the time spent, to go on next frame</returns>
		private static bool SetUpSteps(Village village, bool noted)
		{
			ZDOID id = village.Zdo.m_uid;
			int from = (setUpStepAt.TryGetValue(id, out int at) ? at : 0);
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			int stopped = RunSteps(from, SetUpStepCount, () => watch.Elapsed.TotalMilliseconds >= SetUpBudget, (int step) => SetUpStep(village, step, noted));
			if (stopped < SetUpStepCount)
			{
				setUpStepAt[id] = stopped;
				return(false);
			}
			setUpStepAt.Remove(id);
			return(true);
		}

		/// <summary>
		/// Runs steps in order from one of them, until they've all run or the time is spent - the first always running,
		/// so each call gets one further
		/// </summary>
		/// <param name="from">The step to start at</param>
		/// <param name="count">How many steps there are</param>
		/// <param name="spent">Whether the time is spent, asked before each step after the first</param>
		/// <param name="run">Runs a step, given its place among them</param>
		/// <returns>The step it stopped before, or the count once they've all run</returns>
		internal static int RunSteps(int from, int count, System.Func<bool> spent, System.Action<int> run)
		{
			for (int step = from; step < count; step++)
			{
				if (step > from && spent())
				{
					return(step);
				}
				run(step);
			}
			return(count);
		}

		/// <summary>
		/// Runs one step of setting up a settled village (see SetUpSteps). It's furnished first, so the signs, beds,
		/// furniture and sitting logs are noted among the village's pieces, its standing torches are
		/// settled onto the ground before they're noted, so they're noted where they stand at the ground, and its boat is
		/// moored after they're noted, so it's never one of them
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="step">The step, from 0 to SetUpStepCount - 1</param>
		/// <param name="noted">Whether its pieces were noted as the look after it started</param>
		private static void SetUpStep(Village village, int step, bool noted)
		{
			switch (step)
			{
				case 0:
					Timed("putting up signs", village, () => VillageSigns.TrySwap(village));
					break;
				case 1:
					Timed("making beds real", village, () => VillageBeds.TryMakeReal(village));
					break;
				case 2:
					Timed("furnishing", village, () => VillageFurnishing.TryFurnish(village));
					break;
				case 3:
					Timed("placing sitting logs", village, () => VillageSeats.TryPlace(village));
					break;
				case 4:
					Timed("moving sitting logs", village, () => VillageSeats.TryMove(village));
					break;
				case 5:
					Timed("settling torches", village, () => VillageLighting.SettleTorches(village));
					break;
				case 6:
					Timed("noting pieces", village, () => VillageRecords.TrySnapshot(village));
					if (!noted && VillageRecords.IsNoted(village))
					{
						LogSetUp(village, "set up");
					}
					break;
				case 7:
					if (VillageRecords.IsNoted(village))
					{
						Timed("mooring a boat", village, () => VillageShoreBoat.TryPlace(village));
						Timed("looking after its boats", village, () => BoatHomes.Update(village));
					}
					break;
				case 8:
					Timed("marking the Player House's sale signs sold", village, () => CityPlayerHouse.MarkSold(village));
					break;
				case 9:
					Timed("leaving the Player House to its owner", village, () => CityPlayerHouse.LeaveToOwner(village));
					break;
			}
		}

		/// <summary>
		/// Runs a step of setting a village up, writing to the log how long it took when it took TimingLogMin or longer,
		/// so a step that holds up the game can be found
		/// </summary>
		/// <param name="step">What the step does, like "furnishing"</param>
		/// <param name="village">The village</param>
		/// <param name="action">The step</param>
		public static void Timed(string step, Village village, System.Action action)
		{
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			action();
			watch.Stop();
			if (watch.Elapsed.TotalMilliseconds >= TimingLogMin)
			{
				Plugin.Log.LogInfo("Timing: " + step + " in the village at " + Coords.Of(village.Farm) + " took " + watch.Elapsed.TotalMilliseconds.ToString("F0") + "ms");
			}
		}

		/// <summary>
		/// Writes to the log how long after its farm was generated on this client a village reached a step of being set
		/// up, when it was generated here
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="step">The step reached, like "set up"</param>
		public static void LogSetUp(Village village, string step)
		{
			float since = VillagePaths.SinceGenerated(village.Farm);
			if (since >= 0f)
			{
				Plugin.Log.LogInfo("Timing: the village at " + Coords.Of(village.Farm) + " was " + step + " " + since.ToString("F1") + "s after its farm was generated");
			}
		}

		/// <summary>
		/// Gives a village the vikings it starts with that it hasn't had yet, once its bonfire is built - every viking of
		/// its core, since none are spawned as the farm is generated, when there may be no room for its bonfire and the
		/// houses close by its farmhouses aren't known yet. They come in the village, on open ground beside its core's
		/// houses (see Village.SpawnSpot), whether or not a player can see them, rather than waiting their turn like a
		/// viking that died - a city's then moving to where their schedule has them (see CityStartSpots). They come over
		/// a few frames, as many each frame as SpawnBudget allows, since making a viking and its first update cost
		/// milliseconds each, and a city's sixty in one frame would stall the game. The animals its pens spawned are
		/// tamed first, so the vikings never see them as wild ones to fight, and a city's walls are cleared of the wild
		/// creatures that came while it was being built (see CityClearing.ClearWalls)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns, with everything across it loaded</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to as they come</param>
		/// <param name="spawning">Set to whether it stopped for the time spent, with more to come next frame</param>
		/// <returns>True once the village has had every viking it starts with</returns>
		private static bool Populated(Village village, List<ZDO> vikings, out bool spawning)
		{
			spawning = false;
			ZDO zdo = village.Zdo;
			if (zdo.GetBool(PopulatedKey))
			{
				return(true);
			}
			int heads = zdo.GetInt(HeadCountKey);
			if (vikings.Count < heads && VillageRecords.StandingCore(village).Count == 0)
			{
				LogUnpopulated(village, vikings.Count, heads, "none of the " + village.CoreHouses.Count + " houses of its core stands");
				return(false);
			}
			if (vikings.Count < heads && !spawningIn.Contains(zdo.m_uid))
			{
				VillageLivestock.TamePens(village);
				if (village.IsCity())
				{
					CityClearing.ClearWalls(village);
				}
			}
			spawningIn.Remove(zdo.m_uid);
			List<ZDO> newcomers = new List<ZDO>();
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			while (vikings.Count < heads)
			{
				if (newcomers.Count > 0 && watch.Elapsed.TotalMilliseconds >= SpawnBudget)
				{
					// Moved before their first update, which comes next frame
					CityStartSpots.MoveIn(village, newcomers);
					spawningIn.Add(zdo.m_uid);
					spawning = true;
					return(false);
				}
				Village.OpenMisses misses = new Village.OpenMisses();
				if (!village.SpawnSpot(out Vector3 spot, misses))
				{
					CityStartSpots.MoveIn(village, newcomers);
					LogUnpopulated(village, vikings.Count, heads, "no open spot was found for the next one, " + misses.Describe());
					return(false);
				}
				ZDO spawned = SpawnVillager(village, vikings, spot, null);
				if (spawned == null)
				{
					CityStartSpots.MoveIn(village, newcomers);
					LogUnpopulated(village, vikings.Count, heads, "the next one couldn't be spawned at " + Coords.Of(spot, "F1") + ", as its prefab wasn't found");
					return(false);
				}
				vikings.Add(spawned);
				newcomers.Add(spawned);
			}
			CityStartSpots.MoveIn(village, newcomers);
			CityStartSpots.MovedIn(village);
			zdo.Set(PopulatedKey, true);
			if (village.IsCity())
			{
				CityMages.Note(village, vikings);
				CityMarriage.WedWaiting(village, vikings);
			}
			unpopulatedLogged.Remove(zdo.m_uid);
			return(true);
		}

		/// <summary>
		/// Logs why a village is still waiting for the vikings it starts with, the first time and then at most every
		/// UnpopulatedLogInterval seconds, so a village that never gets them says why
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="count">How many vikings it has</param>
		/// <param name="heads">Its head count</param>
		/// <param name="reason">Why the next one hasn't come</param>
		private static void LogUnpopulated(Village village, int count, int heads, string reason)
		{
			ZDOID id = village.Zdo.m_uid;
			if (unpopulatedLogged.TryGetValue(id, out float last) && Time.time - last < UnpopulatedLogInterval)
			{
				return;
			}
			unpopulatedLogged[id] = Time.time;
			Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " has " + count + " of the " + heads + " vikings it starts with, as " + reason);
		}

		/// <summary>
		/// Logs that a village still waiting for the vikings it starts with hasn't all loaded long enough to have them,
		/// the first time and then at most every UnpopulatedLogInterval seconds - how many of its zones have settled,
		/// and the first that hasn't, whether it's loaded and how far it is from the player
		/// </summary>
		/// <param name="village">The village, not settled (see Settled)</param>
		private static void LogUnsettled(Village village)
		{
			if ((!TestLog.On && !Player.m_debugMode) || village.IsFounded() || village.Zdo.GetBool(PopulatedKey))
			{
				return;
			}
			ZDOID id = village.Zdo.m_uid;
			if (unsettledLogged.TryGetValue(id, out float last) && Time.time - last < UnpopulatedLogInterval)
			{
				return;
			}
			unsettledLogged[id] = Time.time;
			Plugin.Log.LogInfo("Unsettled: the village at " + Coords.Of(village.Farm) + " gets the vikings it starts with once all of it has loaded - " + DescribeUnsettled(village));
		}

		/// <summary>
		/// Describes how much of a village has settled for the log - how many of its zones have, and the first that
		/// hasn't, whether it's loaded and how far it is from the player
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Like "20 of its 22 zones have settled, and the zone at (3520, 0, -448) isn't loaded, 165m from the
		/// player"</returns>
		internal static string DescribeUnsettled(Village village)
		{
			List<Vector2s> zones = Zones(village);
			int settled = 0;
			Vector2s? first = null;
			foreach (Vector2s zone in zones)
			{
				if (ZoneSettled(ZoneSystem.GetZonePos(zone)))
				{
					settled++;
				}
				else if (first == null)
				{
					first = zone;
				}
			}
			string reason = "";
			if (first != null)
			{
				Vector3 at = ZoneSystem.GetZonePos(first.Value);
				string state = (ZoneSystem.instance.IsZoneLoaded(first.Value) ? "has been loaded " + (zoneLoadedSince.TryGetValue(first.Value, out float since) ? (Time.time - since).ToString("F0") : "0") + "s of the " + SettleTime.ToString("F0") + " it takes" : "isn't loaded");
				reason = ", and the zone at " + Coords.Of(at) + " " + state + ", " + Utils.DistanceXZ(at, ZNet.instance.GetReferencePosition()).ToString("F0") + "m from the player";
			}
			return(settled + " of its " + zones.Count + " zones have settled" + reason);
		}

		/// <summary>
		/// Describes a village's head count and the vikings it's waiting to get back, for the debug hover text of its
		/// fire - with its core houses only while some are down, and its respawns only while it's waiting for any
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="text">The text, added to a line at a time</param>
		public static void Describe(Village village, System.Text.StringBuilder text)
		{
			ZDO zdo = village.Zdo;
			text.Append("Head count: " + zdo.GetInt(HeadCountKey) + ", planned " + PlannedTotal(village) + (zdo.GetBool(PopulatedKey) ? ", populated" : (VillagePaths.Laid(zdo) ? ", not populated yet" : ", not populated until its bonfire is built")) + (Settled(village) ? "" : ", still loading") + ((VillageDeparted.Returning(village) > 0) ? ", " + VillageDeparted.Returning(village) + " that left coming back" : "") + "\n");
			int standing = VillageRecords.StandingCore(village).Count;
			if (standing < village.CoreHouses.Count)
			{
				text.Append("Core houses standing: " + standing + "/" + village.CoreHouses.Count + "\n");
			}
			List<Death> deaths = ReadDeaths(zdo);
			if (deaths.Count == 0 || EnvMan.instance == null)
			{
				return;
			}
			if (standing == 0)
			{
				text.Append("Respawns: " + deaths.Count + " waiting, none until a core house is rebuilt\n");
				return;
			}
			int byPlayers = deaths.FindAll((Death death) => death.ByPlayer).Count;
			long due = DueAt(zdo.GetLong(LastRespawnKey, 0L), deaths[0], EnvMan.instance.m_dayLengthSec);
			float hours = (float)(due - NetTime.Now()) / System.TimeSpan.TicksPerSecond / EnvMan.instance.m_dayLengthSec * 24f;
			string when = "next due";
			if (hours > 0f)
			{
				when = "next in " + hours.ToString("F1") + " game hours";
			}
			else if (EnemyHoldsBack(village, village.FindHoldingEnemy(EnemyReach), false))
			{
				when = "next due, waiting for enemies to leave";
			}
			else if (dueWaits.TryGetValue(zdo.m_uid, out string wait))
			{
				when = "next due, " + wait;
			}
			text.Append("Respawns: " + deaths.Count + " waiting" + ((byPlayers > 0) ? " (" + byPlayers + " killed by players)" : "") + ", " + when + "\n");
		}

		/// <summary>
		/// Registers the routed RPC that reports PC vikings' deaths
		/// </summary>
		public static void RegisterRpc()
		{
			ZRoutedRpc.instance?.Register<Vector3, long, bool>(DeathRpc, OnDeathReported);
		}

		/// <summary>
		/// Works out how many PC vikings a house is planned to hold, the same every time for the same house
		/// </summary>
		/// <remarks>
		/// The number comes from where the house stands and the world's seed, so the village's head count can be added
		/// up from its houses whichever order they're generated in
		/// </remarks>
		/// <param name="center">The house's middle</param>
		/// <returns>How many vikings it holds</returns>
		public static int PlannedHeads(Vector3 center)
		{
			int seed = ((WorldGenerator.instance != null) ? WorldGenerator.instance.GetSeed() : 0);
			int hash = unchecked((Mathf.RoundToInt(center.x) * 73856093) ^ (Mathf.RoundToInt(center.z) * 19349663) ^ (seed * 83492791));
			uint mixed = unchecked((uint)hash * 2654435761u);
			return(HouseHeadsMin + (int)((mixed >> 16) % (uint)(HouseHeadsMax - HouseHeadsMin + 1)));
		}

		/// <summary>
		/// Works out how many PC vikings a house of a village is home to - one for each bed of a house built from a
		/// blueprint (see VillageBlueprints.BedsIn), and its planned number for any other (see PlannedHeads)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="house">The house</param>
		/// <returns>How many vikings it's home to</returns>
		internal static int HeadsFor(Village village, VillagePaths.House house)
		{
			return(VillageBlueprints.BedsIn(village.Zdo, house, out int beds) ? beds : PlannedHeads(house.Center));
		}

		/// <summary>
		/// Notes in a farm's generator, as it's generated, that its houses were given their planned number of vikings
		/// </summary>
		/// <param name="farm">The farm's planned spot</param>
		public static void MarkPlanned(Vector3 farm)
		{
			ZDO generator = FindGenerator(farm);
			if (generator == null)
			{
				Plugin.Log.LogWarning("Couldn't find the generator of the farm at " + Coords.Of(farm) + " to note its head count");
				return;
			}
			generator.Set(PlannedKey, true);
		}

		/// <summary>
		/// Reports a PC viking's death to every client as it dies on its owner, so the owner of its village's
		/// generator can note it - and for a city's, has its place handed on first (see CityDeaths), wherever it died
		/// </summary>
		/// <param name="character">The dying creature</param>
		public static void OnVikingDeath(Character character)
		{
			if (character == null || !VikingCore.IsPlayerLikeViking(character) || !character.m_nview.IsOwner() || ZRoutedRpc.instance == null)
			{
				return;
			}
			if (!FarmOf(character, out Vector3 farm))
			{
				return;
			}
			// A city's dead viking's place is taken up, and its widow or widower remarried, before the new viking comes
			Village village = Village.ForFarm(farm);
			ZDO zdo = character.m_nview.GetZDO();
			if (village != null && village.IsCity())
			{
				CityOrderClaims.GiveBackAll(village, zdo.m_uid);
				CityJarlTrip.Clear(zdo);
			}
			CityDeaths.OnDeath(farm, village, CityDeaths.Of(zdo), zdo);
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, DeathRpc, farm, NetTime.Now(), KilledByPlayer(character));
			NeighborNews.Report(NeighborEvent.Death, farm, VillageNames.Get(Village.ForFarm(farm)), VikingNames.Get(character));
		}

		/// <summary>
		/// Finds where the farm of a PC viking's village stands - the village it notes, or else the one it's in. One
		/// leaving a disbanded village or on the road to another belongs to none, even passing through one, and a
		/// traveler or one of a Dvergr envoy belongs to none, even the village it visits
		/// </summary>
		/// <param name="character">The viking</param>
		/// <param name="farm">Where the farm stands</param>
		/// <returns>False when it belongs to no village</returns>
		public static bool FarmOf(Character character, out Vector3 farm)
		{
			ZDO zdo = character.m_nview.GetZDO();
			if (zdo.GetBool(VillageFounding.LeavingKey) || VillageTravel.OnRoad(zdo) || Traveler.Is(zdo) || Envoy.Is(zdo))
			{
				farm = Vector3.zero;
				return(false);
			}
			farm = zdo.GetVec3(Village.VillageKey, Vector3.zero);
			if (farm != Vector3.zero)
			{
				return(true);
			}
			Village village = Village.Find(character.transform.position);
			if (village == null || !village.Contains(character.transform.position))
			{
				return(false);
			}
			farm = village.Farm;
			return(true);
		}

		/// <summary>
		/// Checks whether a player dealt a creature's last hit
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when a player did</returns>
		private static bool KilledByPlayer(Character character)
		{
			HitData hit = character.m_lastHit;
			if (hit == null)
			{
				return(false);
			}
			Character attacker = hit.GetAttacker();
			if (attacker != null)
			{
				return(attacker.IsPlayer());
			}
			ZDO zdo = (hit.m_attacker.IsNone() ? null : ZDOMan.instance.GetZDO(hit.m_attacker));
			return(zdo != null && zdo.GetPrefab() == PlayerPrefabHash);
		}

		/// <summary>
		/// Notes a PC or NPC viking's death in its village's generator when this client owns it - or, on the server, when
		/// no one does, taking it over to note the death
		/// </summary>
		/// <param name="sender">The client the viking died on</param>
		/// <param name="farm">Where the viking's village's farm stands</param>
		/// <param name="time">When it died, in ZNet time ticks</param>
		/// <param name="byPlayer">Whether a player killed it</param>
		private static void OnDeathReported(long sender, Vector3 farm, long time, bool byPlayer)
		{
			ZDO generator = FindGenerator(farm);
			if (generator == null)
			{
				return;
			}
			if (!generator.IsOwner())
			{
				if (!ZNet.instance.IsServer() || generator.HasOwner())
				{
					return;
				}
				generator.SetOwner(ZDOMan.GetSessionID());
			}
			CityCelebration.OnDeath(generator);
			List<Death> deaths = ReadDeaths(generator);
			Death death = new Death();
			death.Time = time;
			death.ByPlayer = byPlayer;
			InsertByTime(deaths, death);
			WriteDeaths(generator, deaths);
			Plugin.Log.LogInfo("A viking of the village at " + Coords.Of(farm) + " died" + (byPlayer ? " by a player's hand" : "") + ", " + deaths.Count + " waiting to come back");
		}

		/// <summary>
		/// Adds a death to a village's waiting deaths in order of when they happened, after those that happened at the
		/// same time
		/// </summary>
		/// <param name="deaths">The deaths, earliest first, added to</param>
		/// <param name="death">The death</param>
		internal static void InsertByTime(List<Death> deaths, Death death)
		{
			int index = deaths.Count;
			while (index > 0 && deaths[index - 1].Time > death.Time)
			{
				index--;
			}
			deaths.Insert(index, death);
		}

		/// <summary>
		/// Finds the generator of a farm in the ZDOs this client has - or the anchor of a village a player started -
		/// nearest to a point
		/// </summary>
		/// <param name="farm">Where the generator stands, or the farm's planned spot</param>
		/// <returns>The generator's ZDO, or null</returns>
		public static ZDO FindGenerator(Vector3 farm)
		{
			List<ZDO> zdos = new List<ZDO>();
			ZdosNear(farm, FarmReach, zdos);
			ZDO nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (ZDO zdo in zdos)
			{
				if (!Village.IsAnchorPrefab(zdo.GetPrefab()))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(zdo.GetPosition(), farm);
				if (distance <= FarmReach && distance < nearestDistance)
				{
					nearest = zdo;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Adds the ZDOs this client has in every zone within a distance of a point to a list
		/// </summary>
		/// <param name="center">The point</param>
		/// <param name="reach">How far from it to look, in meters</param>
		/// <param name="found">The list, added to</param>
		public static void ZdosNear(Vector3 center, float reach, List<ZDO> found)
		{
			if (ZDOMan.instance == null || ZDOMan.instance.m_objectsBySector == null)
			{
				return;
			}
			ZonesNear(center, reach, out Vector2s min, out Vector2s max);
			for (int x = min.x; x <= max.x; x++)
			{
				for (int y = min.y; y <= max.y; y++)
				{
					ZdosInZone(x, y, found);
				}
			}
		}

		/// <summary>
		/// Finds the zones within a distance of a point, as the corners of the block of zones they make
		/// </summary>
		/// <param name="center">The point</param>
		/// <param name="reach">How far from it to look, in meters</param>
		/// <param name="min">Set to the zone at the block's southwest corner</param>
		/// <param name="max">Set to the zone at the block's northeast corner</param>
		public static void ZonesNear(Vector3 center, float reach, out Vector2s min, out Vector2s max)
		{
			min = ZoneSystem.GetZone(center - new Vector3(reach, 0f, reach));
			max = ZoneSystem.GetZone(center + new Vector3(reach, 0f, reach));
		}

		/// <summary>
		/// Adds the ZDOs this client has in one zone to a list, portals among them, which the game keeps apart from the
		/// zone's others (see ZDOMan.FindObjects)
		/// </summary>
		/// <param name="x">The zone's index east</param>
		/// <param name="y">The zone's index north</param>
		/// <param name="found">The list, added to</param>
		public static void ZdosInZone(int x, int y, List<ZDO> found)
		{
			if (ZDOMan.instance == null || ZDOMan.instance.m_objectsBySector == null)
			{
				return;
			}
			ZoneSystem.SectorIndex index = ZoneSystem.SectorToIndex(x, y);
			uint sector = index.Sector;
			if (sector < ZDOMan.instance.m_objectsBySector.Length && ZDOMan.instance.m_objectsBySector[sector] != null)
			{
				found.AddRange(ZDOMan.instance.m_objectsBySector[sector]);
			}
			if (ZDOMan.instance.m_portalObjects.TryGetValue(index, out List<ZDO> portals))
			{
				found.AddRange(portals);
			}
		}

		/// <summary>
		/// The loaded zones as TrackZones gathers them, kept to fill again
		/// </summary>
		private static readonly Dictionary<Vector2s, float> trackedZones = new Dictionary<Vector2s, float>();

		/// <summary>
		/// Notes when each loaded zone was found loaded, forgetting the zones that aren't - every one, not just those a
		/// loaded village reaches across, so a village that comes to be in zones loaded a while ago, like one just
		/// generated or spawned there, finds them settled already
		/// </summary>
		private static void TrackZones()
		{
			Dictionary<Vector2s, float> loaded = trackedZones;
			loaded.Clear();
			foreach (Vector2s zone in ZoneSystem.instance.m_zones.Keys)
			{
				loaded[zone] = (zoneLoadedSince.TryGetValue(zone, out float since) ? since : Time.time);
			}
			zoneLoadedSince.Clear();
			foreach (KeyValuePair<Vector2s, float> zone in loaded)
			{
				zoneLoadedSince[zone.Key] = zone.Value;
			}
		}

		/// <summary>
		/// Forgets the zones, head count mismatches and waits for vikings due back noted in the world being left
		/// </summary>
		public static void Forget()
		{
			zoneLoadedSince.Clear();
			generatedHere.Clear();
			setUpStepAt.Clear();
			spawningIn.Clear();
			dueWaits.Clear();
			VillageSupport.Forget();
			VillageSnow.Forget();
			CityFood.Forget();
			CityFields.Forget();
			VillageLife.ForgetFieldLooks();
			CityStartSpots.Forget();
			mismatches.Clear();
			checking.Clear();
		}

		/// <summary>
		/// Lists the zones a village reaches across - those its circle touches
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The zones</returns>
		private static List<Vector2s> Zones(Village village)
		{
			return(AreaCircles.ZonesTouching(village.Middle, village.Radius, ZoneSystem.instance.m_zoneSize));
		}

		/// <summary>
		/// Checks whether the zone a point is in has been loaded long enough for everything in it to have arrived
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it has</returns>
		public static bool ZoneSettled(Vector3 point)
		{
			return(ZoneSettled(ZoneSystem.GetZone(point)));
		}

		/// <summary>
		/// Describes for the log how long ago this game found the zone a point is in loaded - noting a zone it generated
		/// itself, which had everything in it placed at once
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The description, like "40s ago" or "not loaded"</returns>
		internal static string DescribeZoneLoaded(Vector3 point)
		{
			if (ZoneSystem.instance == null)
			{
				return("with no zones");
			}
			Vector2s zone = ZoneSystem.GetZone(point);
			if (!ZoneSystem.instance.IsZoneLoaded(zone))
			{
				return("not loaded");
			}
			string generated = (generatedHere.Contains(zone) ? ", generated here" : "");
			if (!zoneLoadedSince.TryGetValue(zone, out float since))
			{
				return("not noted yet" + generated);
			}
			return((Time.time - since).ToString("F0") + "s ago" + generated);
		}

		/// <summary>
		/// Checks whether a zone has been loaded long enough for everything in it to have arrived
		/// </summary>
		/// <param name="zone">The zone</param>
		/// <returns>True when it has</returns>
		public static bool ZoneSettled(Vector2s zone)
		{
			if (!ZoneSystem.instance.IsZoneLoaded(zone))
			{
				return(false);
			}
			// A zone this client generated was filled in all at once, so there's nothing more to arrive
			return(generatedHere.Contains(zone) || (zoneLoadedSince.TryGetValue(zone, out float since) && Time.time - since >= SettleTime));
		}

		/// <summary>
		/// Notes a zone this client just generated, with everything in it placed at once, so it counts as settled right
		/// away (see ZoneSettled), and looks after the villages again soon, since one may have just been generated
		/// </summary>
		/// <param name="zone">The zone</param>
		public static void NoteGenerated(Vector2s zone)
		{
			generatedHere.Add(zone);
			CheckSoon();
		}

		/// <summary>
		/// Looks after the villages this client owns on the next update, rather than waiting out CheckInterval, as one
		/// moves on to its next step of being set up
		/// </summary>
		public static void CheckSoon()
		{
			nextCheck = 0f;
		}

		/// <summary>
		/// Checks whether every zone a village reaches across has been loaded long enough for everything in it to have
		/// arrived
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when they all have</returns>
		internal static bool Settled(Village village)
		{
			foreach (Vector2s zone in Zones(village))
			{
				if (!ZoneSettled(ZoneSystem.GetZonePos(zone)))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Notes every house of a village whose generator only notes its farmhouses, once the houses near it have all
		/// been generated
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		private static void RecordAllHouses(Village village)
		{
			byte[] bytes = village.Zdo.GetByteArray(VillagePaths.HousesKey);
			if (bytes == null)
			{
				return;
			}
			List<VillagePaths.House> houses = VillagePaths.ReadHouses(bytes);
			if (VillageLocations.FindOutposts(village.Zdo, village.Farm, houses))
			{
				Village.RecordHouses(village.Zdo, houses);
			}
		}

		/// <summary>
		/// Notes a village's head count in its generator when it has none yet - added up from its houses' planned
		/// numbers for a village generated with them, or else counted from the vikings it has, at least one for each
		/// house - and raises a village's head count to its houses' planned numbers when it's lower, so the vikings it's
		/// short are brought back. A village a player started only has the vikings its beds bring, none to begin with
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="settled">Whether everything across the village has loaded, so its vikings can be counted</param>
		/// <returns>True when the village has a head count</returns>
		private static bool EnsureHeadCount(Village village, bool settled)
		{
			if (village.IsFounded())
			{
				return(true);
			}
			ZDO zdo = village.Zdo;
			int noted = zdo.GetInt(HeadCountKey);
			if (noted > 0)
			{
				int planned = (zdo.GetBool(PlannedKey) ? PlannedTotal(village) : 0);
				if (planned > noted)
				{
					zdo.Set(HeadCountKey, planned);
					Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " now has " + planned + " PC vikings, up from " + noted);
				}
				return(true);
			}
			int heads;
			if (zdo.GetBool(PlannedKey))
			{
				heads = PlannedTotal(village);
			}
			else if (settled)
			{
				heads = CountedTotal(village);
			}
			else
			{
				return(false);
			}
			heads = Mathf.Max(1, heads);
			zdo.Set(HeadCountKey, heads);
			Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " has " + heads + " vikings");
			return(true);
		}

		/// <summary>
		/// Adds up how many vikings the houses of a village's core are home to (see HeadsFor), where its vikings live - its
		/// farmhouses, and the houses close by them, leaving out the outposts and the houses added for players' beds,
		/// whose vikings the beds bring (see VillageBeds)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Its head count</returns>
		private static int PlannedTotal(Village village)
		{
			int heads = 0;
			foreach (VillagePaths.House house in village.CoreHouses)
			{
				if (!VillageBeds.IsAdded(village, house))
				{
					heads += HeadsFor(village, house);
				}
			}
			return(heads);
		}

		/// <summary>
		/// Counts the PC vikings of a village generated without planned numbers, at least one for each house
		/// </summary>
		/// <param name="village">The village, with everything across it loaded</param>
		/// <returns>Its head count</returns>
		private static int CountedTotal(Village village)
		{
			List<ZDO> vikings = Census(village);
			int heads = 0;
			int housed = 0;
			foreach (VillagePaths.House house in village.Houses)
			{
				int claims = Claims(house, vikings);
				housed += claims;
				heads += Mathf.Max(1, claims);
			}
			return(heads + Mathf.Max(0, vikings.Count - housed));
		}

		/// <summary>
		/// The ZDOs around a village Census looks through, kept from one census to the next since a city has tens of
		/// thousands
		/// </summary>
		private static readonly List<ZDO> censusNear = new List<ZDO>();

		/// <summary>
		/// Adds the PC and NPC vikings this client has at a city's farm in the Meadows (see CityOutpost) to a list of the
		/// ZDOs around the city
		/// </summary>
		/// <param name="village">The village, which may have no such farm</param>
		/// <param name="found">The list, added to</param>
		internal static void AddVikingsAtFarm(Village village, List<ZDO> found)
		{
			Vector3 site = CityOutpost.SiteOf(village.Zdo);
			if (site == Vector3.zero)
			{
				return;
			}
			List<ZDO> there = new List<ZDO>();
			ZdosNear(site, CityOutpost.Reach, there);
			foreach (ZDO zdo in there)
			{
				if (VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) && !found.Contains(zdo))
				{
					found.Add(zdo);
				}
			}
		}

		/// <summary>
		/// Lists the PC and NPC vikings this client has that belong to a village - those that note it as their village,
		/// and those inside it that note none, which are taken in when this client owns them - but not by a city, which
		/// only takes one in to a dead viking's place (see CityJoining) - and never a traveler or one of a Dvergr envoy,
		/// which only visit (see Traveler and Envoy)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The vikings' ZDOs</returns>
		internal static List<ZDO> Census(Village village)
		{
			List<ZDO> zdos = censusNear;
			zdos.Clear();
			ZdosNear(village.Middle, village.Radius + StrayReach, zdos);
			AddVikingsAtFarm(village, zdos);
			List<ZDO> vikings = new List<ZDO>();
			List<ZDO> homeless = new List<ZDO>();
			foreach (ZDO zdo in zdos)
			{
				if (!VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) || zdo.GetBool(VillageFounding.LeavingKey) || Traveler.Is(zdo) || Envoy.Is(zdo))
				{
					continue;
				}
				Vector3 farm = zdo.GetVec3(Village.VillageKey, Vector3.zero);
				if (farm != Vector3.zero)
				{
					if (Utils.DistanceXZ(farm, village.Farm) <= FarmReach)
					{
						vikings.Add(zdo);
					}
				}
				else if (village.Contains(zdo.GetPosition()))
				{
					homeless.Add(zdo);
				}
			}
			zdos.Clear();
			// One on its way to another village passes through, and one that comes before the village has every viking it
			// starts with waits outside, so it doesn't take a new viking's place
			homeless.RemoveAll((ZDO zdo) => village.IsCity() || !VillageTravel.Bound(zdo, village) || !VillageTravel.Takes(village));
			foreach (ZDO zdo in homeless)
			{
				// A village a player started has no house to give one until its beds bring them
				if (zdo.IsOwner() && village.Houses.Count > 0)
				{
					village.Adopt(zdo, RoomiestHome(village, vikings));
				}
				vikings.Add(zdo);
			}
			return(vikings);
		}

		/// <summary>
		/// Counts the vikings that call a house home
		/// </summary>
		/// <param name="house">The house</param>
		/// <param name="vikings">The vikings' ZDOs</param>
		/// <returns>How many do</returns>
		private static int Claims(VillagePaths.House house, List<ZDO> vikings)
		{
			int claims = 0;
			foreach (ZDO zdo in vikings)
			{
				Vector3 home = zdo.GetVec3(Village.HomeKey, Vector3.zero);
				if (home != Vector3.zero && Utils.DistanceXZ(home, house.Center) <= HomeMatch)
				{
					claims++;
				}
			}
			return(claims);
		}

		/// <summary>
		/// Finds the house of a village's core with the most room left for a viking, among those still standing when any
		/// are - the most it's home to (see HeadsFor) less the vikings that call it home, so a blueprint house with more
		/// beds takes more, and of those alike the one the fewest call home. The vikings don't live in its outposts
		/// </summary>
		/// <param name="village">The village, with at least one house</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <returns>The house</returns>
		internal static VillagePaths.House RoomiestHome(Village village, List<ZDO> vikings)
		{
			List<VillagePaths.House> standing = VillageRecords.StandingCore(village);
			List<VillagePaths.House> homes = ((standing.Count > 0) ? standing : ((village.CoreHouses.Count > 0) ? village.CoreHouses : village.Houses));
			VillagePaths.House best = homes[0];
			int bestRoom = int.MinValue;
			int bestClaims = int.MaxValue;
			foreach (VillagePaths.House house in homes)
			{
				int claims = Claims(house, vikings);
				int room = HeadsFor(village, house) - claims;
				if (room > bestRoom || (room == bestRoom && claims < bestClaims))
				{
					best = house;
					bestRoom = room;
					bestClaims = claims;
				}
			}
			return(best);
		}

		/// <summary>
		/// Counts a village's dead whose places no one has taken yet, those out on its quests keeping theirs (see
		/// VillageQuests.AwayCount)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <param name="vacancies">Set to how many there are</param>
		/// <returns>False while a viking is missing from it that isn't noted as dead (see CheckCount)</returns>
		internal static bool FindVacancies(Village village, List<ZDO> vikings, out int vacancies)
		{
			int deaths = ReadDeaths(village.Zdo).Count;
			int room = village.Zdo.GetInt(HeadCountKey) - vikings.Count - VillageQuests.AwayCount(village, vikings);
			vacancies = Mathf.Clamp(room, 0, deaths);
			return(room <= deaths);
		}

		/// <summary>
		/// Forgets the latest of a village's waiting deaths, as a viking from outside took the dead viking's place
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		internal static void FillVacancy(Village village)
		{
			List<Death> deaths = ReadDeaths(village.Zdo);
			Reconcile(deaths, -1, NetTime.Now());
			WriteDeaths(village.Zdo, deaths);
		}

		/// <summary>
		/// Puts right a village whose vikings and waiting deaths have kept not adding up to its head count for
		/// MismatchTime - noting a death now, not by a player, for each viking gone missing, or forgetting the latest
		/// deaths when there are too many. Its vikings out on a quest count as its own (see VillageQuests.AwayCount)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs</param>
		private static void CheckCount(Village village, List<ZDO> vikings)
		{
			ZDOID id = village.Zdo.m_uid;
			List<Death> deaths = ReadDeaths(village.Zdo);
			int gap = village.Zdo.GetInt(HeadCountKey) - vikings.Count - deaths.Count - VillageQuests.AwayCount(village, vikings);
			if (gap == 0)
			{
				mismatches.Remove(id);
				return;
			}
			int sign = ((gap > 0) ? 1 : -1);
			if (!mismatches.TryGetValue(id, out Mismatch mismatch) || mismatch.Sign != sign)
			{
				mismatch = new Mismatch();
				mismatch.Since = Time.time;
				mismatch.Sign = sign;
				mismatches[id] = mismatch;
				return;
			}
			if (Time.time - mismatch.Since < MismatchTime)
			{
				return;
			}
			mismatches.Remove(id);
			Reconcile(deaths, gap, NetTime.Now());
			if (gap > 0)
			{
				Plugin.Log.LogInfo("The village at " + Coords.Of(village.Farm) + " is missing " + gap + " vikings");
			}
			WriteDeaths(village.Zdo, deaths);
		}

		/// <summary>
		/// Puts right a village's waiting deaths for how far its vikings and deaths fall short of its head count -
		/// noting a death now, not by a player, for each one short, or forgetting the latest deaths for each one over, as
		/// many as there are
		/// </summary>
		/// <param name="deaths">The deaths, earliest first, changed</param>
		/// <param name="gap">How many the vikings and deaths fall short of the head count, or less than 0 for how many
		/// over</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		internal static void Reconcile(List<Death> deaths, int gap, long now)
		{
			if (gap > 0)
			{
				for (int i = 0; i < gap; i++)
				{
					Death death = new Death();
					death.Time = now;
					death.ByPlayer = false;
					deaths.Add(death);
				}
			}
			else
			{
				deaths.RemoveRange(Mathf.Max(0, deaths.Count + gap), Mathf.Min(deaths.Count, -gap));
			}
		}

		/// <summary>
		/// Brings back a village's viking for its earliest waiting death once it's due, when no enemy is near and there's
		/// a spot out of every player's sight - a new viking that calls the house with the most room home (see
		/// RoomiestHome).
		/// Once enemies have held the village past EnemyPatience, the vikings due come back together instead, as soon as
		/// they and those at home outnumber the enemies or every viking waiting is due (see GroupNeeded), so none is sent
		/// in alone against more than it can take. A city's come by its own clock instead (see CityRespawns), and a city's
		/// new viking brings its spouse with it (see BringSpouse)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs</param>
		private static void TryRespawn(Village village, List<ZDO> vikings)
		{
			ZDOID id = village.Zdo.m_uid;
			List<Death> deaths = ReadDeaths(village.Zdo);
			if (deaths.Count == 0 || EnvMan.instance == null)
			{
				dueWaits.Remove(id);
				return;
			}
			// A village with none of its core standing gets no one back until a house of it is rebuilt, and its vikings out
			// on a quest are still its own
			int room = village.Zdo.GetInt(HeadCountKey) - vikings.Count - VillageQuests.AwayCount(village, vikings);
			if (room <= 0 || VillageRecords.StandingCore(village).Count == 0)
			{
				dueWaits.Remove(id);
				return;
			}
			long now = NetTime.Now();
			// A city's new vikings leave the places kept for those on their way to it (see CityJoining)
			bool city = village.IsCity();
			int unfilled = Mathf.Min(deaths.Count, room);
			int waiting = (city ? CityJoining.UnkeptCount(village, vikings, unfilled) : unfilled);
			if (waiting <= 0)
			{
				dueWaits[id] = "their places kept for vikings on the road to it";
				return;
			}
			// A city's new vikings come the morning or afternoon after the deaths, by day and a few a day (see
			// CityRespawns), each spouse arriving with them (see BringSpouse)
			int today = EnvMan.instance.GetDay();
			int due = (city ? CityRespawns.DueCount(deaths.ConvertAll((Death death) => CityRespawns.Seconds(death.Time)), EnvMan.instance.m_dayLengthSec, CityRespawns.Seconds(now), waiting, CityRespawns.ArrivedOn(village.Zdo, today)) : DueCount(village.Zdo.GetLong(LastRespawnKey, 0L), deaths, EnvMan.instance.m_dayLengthSec, now, waiting));
			if (due == 0)
			{
				dueWaits.Remove(id);
				return;
			}
			if (city && CityDeaths.AnyWaiting(village))
			{
				dueWaits[id] = "waiting for a dead viking's place to be handed on";
				return;
			}
			if (!ReadyToArrive(village, out Vector3 spot, out bool outside, out string why))
			{
				dueWaits[id] = why;
				return;
			}
			// Past ReadyToArrive, an enemy still here has held the village past EnemyPatience
			int enemies = village.FindHoldingEnemies(EnemyReach).Count;
			int needed = GroupNeeded(enemies, vikings.Count, waiting);
			if (due < needed)
			{
				dueWaits[id] = "coming back together once enough are due - " + due + " of the " + needed + " needed due, against " + enemies + " hostiles";
				return;
			}
			dueWaits.Remove(id);
			float heldFor = EnemyWaitedFor(id);
			int coming = ((enemies > 0) ? due : 1);
			int came = 0;
			for (int i = 0; i < coming && came < waiting; i++)
			{
				ZDO spawned = SpawnVillager(village, vikings, ((came == 0) ? spot : GroupSpot(village, spot)), null, city, (city ? CityJoining.Unkept(village, vikings, unfilled - came) : null));
				if (spawned == null)
				{
					break;
				}
				spawned.Set(VillageLife.ArrivingKey, outside);
				vikings.Add(spawned);
				came++;
				if (city && BringSpouse(village, vikings, spawned, spot, outside, waiting - came, CityJoining.Unkept(village, vikings, unfilled - came)))
				{
					came++;
				}
			}
			if (came == 0)
			{
				return;
			}
			deaths.RemoveRange(0, came);
			WriteDeaths(village.Zdo, deaths);
			village.Zdo.Set(LastRespawnKey, now);
			if (city)
			{
				CityRespawns.NoteArrived(village.Zdo, today, came);
			}
			if (enemies == 0)
			{
				return;
			}
			TestLog.Count("Came back past enemies", ((came > 1) ? "together" : "alone"), came);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Came back past enemies: " + ((came > 1) ? came + " vikings together" : "1 viking") + " to the village at " + Coords.Of(village.Farm) + ", " + vikings.Count + " in all against " + enemies + " hostiles" + ((heldFor >= 0f) ? " that held them back for " + (heldFor / 60f).ToString("F1") + " minutes" : "") + ", " + deaths.Count + " still waiting");
			}
		}

		/// <summary>
		/// Finds a spot beside where a group of vikings coming back together starts for another of them - open ground
		/// within GroupSpread of it, or else the spot itself
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where the first of them starts</param>
		/// <returns>The spot</returns>
		private static Vector3 GroupSpot(Village village, Vector3 spot)
		{
			Vector2 offset = Random.insideUnitCircle * GroupSpread;
			if (village.OpenSpotNear(spot + new Vector3(offset.x, 0f, offset.y), out Vector3 open) && Utils.DistanceXZ(open, spot) <= GroupSpread * 2f)
			{
				return(open);
			}
			return(spot);
		}

		/// <summary>
		/// Brings a city's new viking's spouse in beside it, when another of the city's dead is waiting and the city is
		/// short of a profession on the other side of a marriage (see CityMarriage.SpouseSide), the spouse taking the most
		/// needed of them - the two arriving together, married to each other, outside the day's arrivals and whenever the
		/// spouse's own death is due. Without one, the new viking marries one already in the city waiting for a spouse, if
		/// any
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs, the new viking among them</param>
		/// <param name="zdo">The new viking's ZDO</param>
		/// <param name="spot">Where the new viking came</param>
		/// <param name="outside">Whether it came from outside the walls</param>
		/// <param name="waiting">How many more of the city's dead are waiting to be replaced</param>
		/// <param name="unkept">Which places the spouse may take (see CityJoining.Unkept)</param>
		/// <returns>True when a spouse came</returns>
		private static bool BringSpouse(Village village, List<ZDO> vikings, ZDO zdo, Vector3 spot, bool outside, int waiting, System.Predicate<CityProfessions.Role> unkept)
		{
			ZDO spouse = null;
			System.Predicate<CityProfessions.Role> side = null;
			if (waiting > 0 && !CityMarriage.IsWed(zdo))
			{
				side = CityMarriage.SpouseSide(CityKind.Of(village), CityProfessions.RoleOf(zdo));
				System.Predicate<CityProfessions.Role> open = (CityProfessions.Role role) => side(role) && unkept(role);
				if (side != null && CityProfessions.MostNeeded(CityKind.Of(village), CityProfessions.FilledIn(village, vikings), open, out CityProfessions.Slot _))
				{
					spouse = SpawnVillager(village, vikings, GroupSpot(village, spot), null, true, open);
				}
			}
			if (spouse == null)
			{
				CityMarriage.Wed(village, zdo, vikings);
				return(false);
			}
			spouse.Set(VillageLife.ArrivingKey, outside);
			vikings.Add(spouse);
			// One coming back from leaving the city keeps the profession it had, which may not marry the new viking
			if (!CityMarriage.IsWed(spouse) && side(CityProfessions.RoleOf(spouse)))
			{
				CityMarriage.Marry(village, zdo, spouse);
				TestLog.Count("City couples", "arrived together");
			}
			else
			{
				CityMarriage.Wed(village, zdo, vikings);
				CityMarriage.Wed(village, spouse, vikings);
			}
			return(true);
		}

		/// <summary>
		/// Counts how many of a village's waiting deaths are due a viking back now, each due a day after the one before it
		/// was due or after it happened, whichever is later (see DueAt) - so vikings held back pile up one a day
		/// </summary>
		/// <param name="lastRespawn">When the last viking came back, in ZNet time ticks, or 0 when none has</param>
		/// <param name="deaths">The deaths, earliest first</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="most">The most to count</param>
		/// <returns>How many are due</returns>
		internal static int DueCount(long lastRespawn, List<Death> deaths, long dayLength, long now, int most)
		{
			int count = 0;
			long last = lastRespawn;
			while (count < deaths.Count && count < most)
			{
				long due = DueAt(last, deaths[count], dayLength);
				if (due > now)
				{
					break;
				}
				last = due;
				count++;
			}
			return(count);
		}

		/// <summary>
		/// Works out how many vikings have to be due before they come back to a village enemies hold - enough that with
		/// those at home they outnumber the enemies, but never more than are waiting, so all come once all are due
		/// </summary>
		/// <param name="enemies">The hostile creatures in the village or within EnemyReach of it</param>
		/// <param name="home">The village's PC vikings there</param>
		/// <param name="waiting">The vikings waiting to come back, as many as there's room for</param>
		/// <returns>How many have to be due, at least 1</returns>
		internal static int GroupNeeded(int enemies, int home, int waiting)
		{
			return(System.Math.Max(1, System.Math.Min(enemies + 1 - home, waiting)));
		}

		/// <summary>
		/// Finds how long enemies have held back the vikings due to come to a village, for the log
		/// </summary>
		/// <param name="id">The village's generator's ZDO</param>
		/// <returns>The seconds, or -1 when no wait is noted</returns>
		public static float EnemyWaitedFor(ZDOID id)
		{
			if (!enemySince.TryGetValue(id, out float since) || !enemyLastSeen.TryGetValue(id, out float lastSeen) || Time.time - lastSeen > EnemyWaitGap)
			{
				return(-1f);
			}
			return(Time.time - since);
		}

		/// <summary>
		/// Works out when a viking is due back for a death - RespawnDays after the death or after the last viking came
		/// back, whichever is later, or PlayerKillDays when a player killed it
		/// </summary>
		/// <param name="lastRespawn">When the last viking came back, in ZNet time ticks, or 0 when none has</param>
		/// <param name="next">The death</param>
		/// <param name="dayLength">How long a game day is, in seconds</param>
		/// <returns>When it's due, in ZNet time ticks</returns>
		internal static long DueAt(long lastRespawn, Death next, long dayLength)
		{
			long delay = NetTime.Ticks(dayLength * (next.ByPlayer ? PlayerKillDays : RespawnDays));
			return(System.Math.Max(lastRespawn, next.Time) + delay);
		}

		/// <summary>
		/// Brings a new viking to a village to call a house home, when no enemy is near and there's a spot out of
		/// every player's sight for it to walk in from (see FindArrivalSpot)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="home">The house it calls home</param>
		/// <param name="dvergr">Whether it's a Dvergr, rather than a Viking</param>
		/// <param name="why">Set to why it couldn't come yet, for the debug hover text</param>
		/// <returns>Its ZDO, or null when it couldn't come yet</returns>
		public static ZDO Invite(Village village, List<ZDO> vikings, VillagePaths.House home, bool dvergr, out string why)
		{
			if (!ReadyToArrive(village, out Vector3 spot, out bool outside, out why))
			{
				return(null);
			}
			ZDO zdo = SpawnVillager(village, vikings, spot, home, false, null, dvergr);
			if (zdo != null)
			{
				zdo.Set(VillageLife.ArrivingKey, outside);
				vikings.Add(zdo);
			}
			return(zdo);
		}

		/// <summary>
		/// Checks whether an enemy in or near a village keeps vikings from coming to it - while a raid is on, or for
		/// EnemyPatience after the wait for it to leave started (see WaitStart) - noting the wait when asked to, and
		/// forgetting it once there's no enemy
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="enemy">The enemy in the village or within EnemyReach of it, or null</param>
		/// <param name="note">Whether to note the wait, which only a viking due to come does, so describing the village
		/// leaves it as it was</param>
		/// <returns>True when it does</returns>
		private static bool EnemyHoldsBack(Village village, Character enemy, bool note)
		{
			ZDOID id = village.Zdo.m_uid;
			if (enemy == null)
			{
				if (note)
				{
					ForgetEnemyWait(id);
				}
				return(false);
			}
			float since = 0f;
			float lastSeen = 0f;
			bool known = (enemySince.TryGetValue(id, out since) && enemyLastSeen.TryGetValue(id, out lastSeen));
			since = WaitStart(known, since, lastSeen, Time.time);
			if (note)
			{
				enemySince[id] = since;
				enemyLastSeen[id] = Time.time;
			}
			return(HoldsBack(since, Time.time, VillageRaids.On(village)));
		}

		/// <summary>
		/// Works out since when vikings have waited for enemies to leave a village - since the wait already noted, when
		/// an enemy was last found there no more than EnemyWaitGap ago, or else from now, so a wait broken off by a
		/// viking coming, the village unloading or no viking being due starts over
		/// </summary>
		/// <param name="known">Whether a wait is noted for the village</param>
		/// <param name="since">When the noted wait started, by Time.time</param>
		/// <param name="lastSeen">When an enemy was last found there, by Time.time</param>
		/// <param name="now">The time now, by Time.time</param>
		/// <returns>When the wait started, by Time.time</returns>
		internal static float WaitStart(bool known, float since, float lastSeen, float now)
		{
			return((known && now - lastSeen <= EnemyWaitGap) ? since : now);
		}

		/// <summary>
		/// Checks whether an enemy keeps vikings from coming to a village - while a raid is on, or until it has held them
		/// back for EnemyPatience
		/// </summary>
		/// <param name="since">When the wait for it to leave started, by Time.time</param>
		/// <param name="now">The time now, by Time.time</param>
		/// <param name="raid">Whether a raid is on</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsBack(float since, float now, bool raid)
		{
			return(raid || now - since < EnemyPatience);
		}

		/// <summary>
		/// Forgets a village's wait for enemies to leave, once there's no enemy or a viking has come
		/// </summary>
		/// <param name="id">The village's generator's ZDO</param>
		private static void ForgetEnemyWait(ZDOID id)
		{
			enemySince.Remove(id);
			enemyLastSeen.Remove(id);
		}

		/// <summary>
		/// Checks whether a viking can come to a village now - with no enemy in it or within EnemyReach of its edge that
		/// holds it back (see Village.FindHoldingEnemy), or for a city none inside its walls and no raid on, or none for
		/// longer than EnemyPatience with no raid on (see EnemyHoldsBack), and a spot to come from (see FindArrivalSpot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where it would come from</param>
		/// <param name="outside">Whether that's outside the fence</param>
		/// <param name="why">Set to why it can't, for the debug hover text, or "" when it can</param>
		/// <returns>True when it can</returns>
		internal static bool ReadyToArrive(Village village, out Vector3 spot, out bool outside, out string why)
		{
			return(ReadyToArrive(village, Vector3.zero, out spot, out outside, out why));
		}

		/// <summary>
		/// Checks whether a viking can come to a village now from a spot of its own, in or out of a player's sight - with
		/// no enemy in the village or within EnemyReach of it that holds it back (see Village.FindHoldingEnemy), or for a
		/// city none inside its walls and no raid on, or none for longer than EnemyPatience with no raid on (see
		/// EnemyHoldsBack), none within ArrivalClear of the spot, for a city none holding its way in from the spot (see
		/// WayInClear), and the spot's zone finished loading
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where it would come from</param>
		/// <param name="why">Set to why it can't, for the log, or "" when it can</param>
		/// <returns>True when it can</returns>
		internal static bool ReadyToArriveAt(Village village, Vector3 spot, out string why)
		{
			if (CityRaided(village, out why))
			{
				return(false);
			}
			Character enemy = village.FindHoldingEnemy(EnemyReach);
			if (EnemyHoldsBack(village, enemy, true))
			{
				why = HeldPhrase(village, enemy);
				return(false);
			}
			if (!ZoneSettled(spot))
			{
				why = "the ground at " + Coords.Of(spot) + " hasn't finished loading";
				return(false);
			}
			Character near = Village.FindEnemyNear(spot, ArrivalClear);
			if (near != null)
			{
				why = "a hostile " + Utils.GetPrefabName(near.gameObject) + " within " + ArrivalClear.ToString("F0") + "m of " + Coords.Of(spot);
				return(false);
			}
			if (!WayInClear(village, spot, ref why))
			{
				return(false);
			}
			why = "";
			return(true);
		}

		/// <summary>
		/// Checks whether a raid on a city keeps vikings from coming to it - its gates shut for it, wherever its enemies
		/// are
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="why">Set to why it does, or "" when it doesn't</param>
		/// <returns>True when it does</returns>
		private static bool CityRaided(Village village, out string why)
		{
			why = ((village.IsCity() && VillageRaids.On(village)) ? "a raid on the city" : "");
			return(why.Length > 0);
		}

		/// <summary>
		/// Says what enemy holds back the vikings due to come to a village (see Village.FindHoldingEnemy)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="enemy">The enemy</param>
		/// <returns>The phrase, like "a hostile Lox in the village or within 10m of it, at (4238 4636 33)"</returns>
		private static string HeldPhrase(Village village, Character enemy)
		{
			string where = (village.IsCity() ? "inside the city's walls" : "in the village or within " + EnemyReach.ToString("F0") + "m of it");
			return("a hostile " + Utils.GetPrefabName(enemy.gameObject) + " " + where + ", at " + Coords.Of(enemy.transform.position));
		}

		/// <summary>
		/// Checks whether the way into a city from a spot outside it is clear - no enemy outside its walls near the gate
		/// nearest the spot or the way there (see CityGates.WayInHeldBy) - so its newcomers and quests coming home come in
		/// by a gate no enemy holds. Any other village's way in is clear
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot outside</param>
		/// <param name="held">Set to what holds the way when it isn't clear, and left as it was when it is</param>
		/// <returns>True when it's clear</returns>
		private static bool WayInClear(Village village, Vector3 spot, ref string held)
		{
			if (!village.IsCity())
			{
				return(true);
			}
			Character enemy = CityGates.WayInHeldBy(village, spot, out Vector3 gate);
			if (enemy == null)
			{
				return(true);
			}
			held = "a hostile " + Utils.GetPrefabName(enemy.gameObject) + " at " + Coords.Of(enemy.transform.position) + " holds the way in from " + Coords.Of(spot) + " through the gate at " + Coords.Of(gate);
			return(false);
		}

		/// <summary>
		/// Finds where a visitor sent from the console with "now" comes from at once (see vv_event) - of HiddenTries spots
		/// outside the fence (see Village.ArrivalSpot), the nearest the local player, in sight or not and whatever enemies
		/// are near, or with none outside the fence, a spot in the village (see Village.SpawnSpot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where it comes from</param>
		/// <param name="outside">Whether that's outside the fence</param>
		/// <returns>False when there's nowhere to come from</returns>
		internal static bool ArriveNow(Village village, out Vector3 spot, out bool outside)
		{
			Vector3 toward = ((Player.m_localPlayer != null) ? Player.m_localPlayer.transform.position : village.Middle);
			outside = true;
			bool found = false;
			Vector3 best = Vector3.zero;
			for (int i = 0; i < HiddenTries; i++)
			{
				if (!village.ArrivalSpot(out Vector3 candidate))
				{
					break;
				}
				if (!found || Utils.DistanceXZ(candidate, toward) < Utils.DistanceXZ(best, toward))
				{
					best = candidate;
					found = true;
				}
			}
			if (found)
			{
				spot = best;
				return(true);
			}
			outside = false;
			return(village.SpawnSpot(out spot));
		}

		/// <summary>
		/// Checks whether a viking can come to a village now, from the side nearest a point when it can (see
		/// FindArrivalSpot)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="toward">The point it comes from, or zero for any side</param>
		/// <param name="spot">Where it would come from</param>
		/// <param name="outside">Whether that's outside the fence</param>
		/// <param name="why">Set to why it can't, for the debug hover text, or "" when it can</param>
		/// <returns>True when it can</returns>
		private static bool ReadyToArrive(Village village, Vector3 toward, out Vector3 spot, out bool outside, out string why)
		{
			spot = Vector3.zero;
			outside = false;
			if (CityRaided(village, out why))
			{
				return(false);
			}
			Character enemy = village.FindHoldingEnemy(EnemyReach);
			if (EnemyHoldsBack(village, enemy, true))
			{
				why = HeldPhrase(village, enemy);
				return(false);
			}
			if (!FindArrivalSpot(village, toward, out spot, out outside, out string held))
			{
				why = "no spot out of every player's sight and " + ArrivalClear.ToString("F0") + "m from every enemy" + ((held.Length > 0) ? ", with a way in through a gate no enemy holds," : "") + " for it to come from yet" + ((held.Length > 0) ? " - " + held : "");
				return(false);
			}
			why = "";
			return(true);
		}

		/// <summary>
		/// Finds a spot out of every player's sight for a viking coming to a village to start from - outside the farm's
		/// fence, so it walks in, or beside one of the houses of its core when there's no open ground outside, like a
		/// village with nothing but water or cliffs around its fence - with no enemy within ArrivalClear of it. When
		/// there's open ground outside but a player can see every spot tried, it waits for another look - for up to
		/// SpotPatience seconds, after which any spot clear of enemies will do, near a player or in their sight. A city's
		/// spot outside also needs its way in through the gate nearest it clear (see WayInClear), so its vikings come in by
		/// a gate no enemy holds. A viking coming from a point comes from the spot nearest it of those tried
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="toward">The point it comes from, or zero for any side</param>
		/// <param name="spot">The spot</param>
		/// <param name="outside">Whether it's outside the fence</param>
		/// <param name="held">Set to what held the way in from the last spot passed over for it, or "" when none was</param>
		/// <returns>False when none was found</returns>
		private static bool FindArrivalSpot(Village village, Vector3 toward, out Vector3 spot, out bool outside, out string held)
		{
			held = "";
			ZDOID id = village.Zdo.m_uid;
			// A search broken off, by the village unloading or an enemy coming near, starts over
			if (!searchingSince.TryGetValue(id, out float since) || !lastSearch.TryGetValue(id, out float last) || Time.time - last > CheckInterval * 3f)
			{
				since = Time.time;
				searchingSince[id] = since;
			}
			lastSearch[id] = Time.time;
			// A viking that has waited too long for a spot out of sight comes where a player is near or can see it
			bool anywhere = (Time.time - since >= SpotPatience);
			outside = true;
			bool open = false;
			bool found = false;
			Vector3 best = Vector3.zero;
			for (int i = 0; i < HiddenTries; i++)
			{
				if (!village.ArrivalSpot(out spot))
				{
					break;
				}
				open = true;
				if ((anywhere || Hidden(spot)) && Village.FindEnemyNear(spot, ArrivalClear) == null && WayInClear(village, spot, ref held))
				{
					if (toward == Vector3.zero)
					{
						searchingSince.Remove(id);
						CountOtherGate(held);
						return(true);
					}
					if (!found || Utils.DistanceXZ(spot, toward) < Utils.DistanceXZ(best, toward))
					{
						best = spot;
					}
					found = true;
				}
			}
			if (found)
			{
				spot = best;
				searchingSince.Remove(id);
				CountOtherGate(held);
				return(true);
			}
			if (open)
			{
				spot = Vector3.zero;
				return(false);
			}
			outside = false;
			if (((anywhere && village.SpawnSpot(out spot)) || FindHiddenSpot(village, out spot)) && Village.FindEnemyNear(spot, ArrivalClear) == null)
			{
				searchingSince.Remove(id);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Counts a city's spot to come from found by another gate than one an enemy holds (see FindArrivalSpot)
		/// </summary>
		/// <param name="held">What held the way in from a spot passed over, or "" when none was</param>
		private static void CountOtherGate(string held)
		{
			if (held.Length > 0)
			{
				TestLog.Count("Vikings", "spot to come to a city from found by another gate than one an enemy holds");
			}
		}

		/// <summary>
		/// Spawns a PC or NPC viking of a village at a spot, never starred, calling a house of its core home - the one
		/// given, or else the one with the most room (see RoomiestHome) - as the next viking that left a village disbanded
		/// where it stands when there's one coming back (see VillageDeparted), the same kind it was, or else a new one, an
		/// NPC viking when that keeps one in every NPCVikings.NPCEvery of the village's vikings one (see
		/// NPCVikings.NextIsNPC) and a Dvergr when one is asked for or a Dvergr's bed is short of one (see
		/// VillageBeds.NextIsDvergr), or in a city the kind of the profession it takes (see CityFolk.KindFor), marked
		/// as one of the city's, a PC viking marked to be given a ranged weapon when no viking of the village has one,
		/// marked to start with a hammer when no viking of the village has one (see VikingHammers.NeedsKey), and named for
		/// its place among the village's first vikings when it's one of those it starts with (see VikingNames.FirstVikings), or
		/// in a city for its profession (see ArendelleFolk)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="vikings">Its PC and NPC vikings' ZDOs</param>
		/// <param name="spot">Where it comes</param>
		/// <param name="chosen">The house it calls home, or null to pick one</param>
		/// <param name="holdWedding">Whether a city's new viking is left unmarried, for one arriving with it to marry</param>
		/// <param name="allowed">Which places a city's new viking may take, or null for any</param>
		/// <param name="dvergr">Whether it's a Dvergr or a Viking, one coming back included, or null for either</param>
		/// <returns>Its ZDO, or null when it couldn't be spawned</returns>
		private static ZDO SpawnVillager(Village village, List<ZDO> vikings, Vector3 spot, VillagePaths.House? chosen, bool holdWedding = false, System.Predicate<CityProfessions.Role> allowed = null, bool? dvergr = null)
		{
			int kind = VillageDeparted.NextReturningPrefab(village, dvergr);
			CityProfessions.Profession profession = CityProfessions.Profession.None;
			if (kind == 0 && village.IsCity())
			{
				kind = CityFolk.KindFor(village, vikings, allowed, out profession);
			}
			else if (kind == 0)
			{
				int npcs = vikings.FindAll((ZDO other) => VikingCore.IsNPCPrefab(other.GetPrefab())).Count;
				kind = VikingSpawnCommand.PrefabFor(NPCVikings.NextIsNPC(vikings.Count, npcs), dvergr ?? VillageBeds.NextIsDvergr(village, vikings));
			}
			GameObject prefab = ZNetScene.instance.GetPrefab(kind);
			if (prefab == null)
			{
				return(null);
			}
			GameObject instance = Object.Instantiate(prefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
			ZDO zdo = instance.GetComponent<ZNetView>().GetZDO();
			// The mark only gives a viking a ranged weapon as its gear is first rolled, and one coming back already has
			// its gear, so it's left to the next new viking when no one in the village has a ranged weapon
			bool returned = VillageDeparted.TakeReturning(village, zdo, dvergr);
			if (!returned && kind == VikingCore.PCPrefabHash && !vikings.Exists((ZDO other) => VikingCore.HasRanged(other)))
			{
				zdo.Set(VikingCore.NeedsRangedKey, true);
			}
			// Marked after its ranged weapon, since one of a city's Watch that needs one never becomes a mage
			if (village.IsCity())
			{
				CityFolk.Mark(village, zdo, profession, vikings);
			}
			// The first viking of a village, and a new one of a village none of whose vikings has a hammer, starts with one
			if (!returned && !vikings.Exists((ZDO other) => VikingHammers.Has(other)))
			{
				zdo.Set(VikingHammers.NeedsKey, true);
			}
			// The vikings a village starts with come in order, and the first of some villages' have names of their own
			if (!returned && !village.Zdo.GetBool(PopulatedKey))
			{
				if (village.IsCity())
				{
					ArendelleFolk.NameNew(village, zdo);
				}
				else
				{
					VikingNames.PresetFirst(zdo, VillageNames.Typed(village), vikings.Count);
				}
				zdo.Set(StarterKey, true);
			}
			// A city's viking calls its profession's building home, when the city has it (see CityHomes)
			VillagePaths.House? cityHome = ((!chosen.HasValue && village.IsCity()) ? CityHomes.For(village, zdo, vikings) : null);
			VillagePaths.House home = (chosen.HasValue ? chosen.Value : (cityHome.HasValue ? cityHome.Value : RoomiestHome(village, vikings)));
			village.Adopt(zdo, home);
			// A city's new viking marries one waiting for a spouse, and the candidate of the two moves in with the other
			if (village.IsCity() && !holdWedding)
			{
				CityMarriage.Wed(village, zdo, vikings);
			}
			ForgetEnemyWait(village.Zdo.m_uid);
			TestLog.Count("Vikings", (returned ? "came back to a village" : "came to a village"));
			// Read back after the wedding, which can move it into its spouse's house
			Vector3 homeCenter = zdo.GetVec3(Village.HomeKey, home.Center);
			Plugin.Log.LogInfo(TestLog.Name(zdo) + (returned ? " came back" : " came") + " to the village at " + Coords.Of(village.Farm) + ", calling the house at " + Coords.Of(homeCenter) + " home");
			return(zdo);
		}

		/// <summary>
		/// Brings a viking that was on the road into a village as it was - walking in from the side it came from, when no
		/// enemy is near and there's a spot out of every player's sight, and calling the house with the most room home
		/// (see RoomiestHome), the same as a stray taken in. One coming home from a quest calls its own house home again,
		/// when it still stands, and isn't new to the village - and comes back inside a village that was trapped when it
		/// left, at the spot it left from
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="from">Where it comes from</param>
		/// <param name="why">Set to why it couldn't come yet, for the log, or "" when it came</param>
		/// <returns>Its ZDO, or null when it couldn't come yet</returns>
		public static ZDO SpawnArrival(Village village, List<ZDO> vikings, byte[] snapshot, Vector3 from, out string why)
		{
			if (!ArrivalSpotFor(village, snapshot, from, out Vector3 spot, out bool outside, out why))
			{
				return(null);
			}
			ZDO zdo = SpawnArrivalAt(village, vikings, snapshot, spot, outside);
			why = ((zdo == null) ? "a viking's prefab wasn't found" : "");
			return(zdo);
		}

		/// <summary>
		/// Finds where a viking that was on the road comes into a village - a spot out of every player's sight on the side
		/// it came from, when no enemy is near (see ReadyToArrive), or for one coming home from a quest of a village that
		/// was trapped when it left, or that left through a portal of the village and comes home out of it, the spot it
		/// left from, inside the village, once it's clear there (see ClearToComeInside)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="from">Where it comes from</param>
		/// <param name="spot">Set to where it comes in</param>
		/// <param name="outside">Set to whether that's outside the fence</param>
		/// <param name="why">Set to why it can't come yet, for the log, or "" when it can</param>
		/// <returns>False when it can't come yet</returns>
		public static bool ArrivalSpotFor(Village village, byte[] snapshot, Vector3 from, out Vector3 spot, out bool outside, out string why)
		{
			spot = Vector3.zero;
			outside = false;
			// A village a player started has no house to give one until its beds bring them
			if (village.Houses.Count == 0)
			{
				why = "the village has no house to give them yet";
				return(false);
			}
			if (VillageQuests.ComingHome(snapshot, village) && VillageQuests.TrappedSpot(village, out Vector3 inside))
			{
				spot = inside;
				return(ClearToComeInside(village, spot, out why));
			}
			// A quest that left through a portal of the village comes home out of it
			if (VillageQuests.ComingHome(snapshot, village) && VillageQuests.ComingHomeByPortal(snapshot))
			{
				spot = from;
				return(ClearToComeInside(village, spot, out why));
			}
			return(ReadyToArrive(village, from, out spot, out outside, out why));
		}

		/// <summary>
		/// Checks whether vikings can come in at a spot inside a village - those coming home from a quest at the spot they
		/// left a trapped village from, or out of the portal they left through, and a city's travelers and traders out of
		/// its hub's portal - with no raid on and no hostile creature within ArrivalClear of the spot, wherever else around
		/// the village one is
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">Where they come in</param>
		/// <param name="why">Set to why they can't come yet, for the log, or "" when they can</param>
		/// <returns>True when they can</returns>
		internal static bool ClearToComeInside(Village village, Vector3 spot, out string why)
		{
			if (VillageRaids.On(village))
			{
				why = "a raid on the village";
				return(false);
			}
			Character enemy = Village.FindEnemyNear(spot, ArrivalClear);
			if (enemy != null)
			{
				why = "a hostile " + Utils.GetPrefabName(enemy.gameObject) + " at " + Coords.Of(enemy.transform.position) + ", within " + ArrivalClear.ToString("F0") + "m of where they come in at " + Coords.Of(spot);
				return(false);
			}
			why = "";
			return(true);
		}

		/// <summary>
		/// Brings a viking that was on the road into a village as it was, at a spot already found for it (see
		/// ArrivalSpotFor and SpawnArrival)
		/// </summary>
		/// <param name="village">The village, whose generator this client owns</param>
		/// <param name="vikings">Its PC vikings' ZDOs, added to</param>
		/// <param name="snapshot">The viking's values (see VillageDeparted.SnapshotOf)</param>
		/// <param name="spot">Where it comes in</param>
		/// <param name="outside">Whether that's outside the fence, so it walks in</param>
		/// <returns>Its ZDO, or null when it couldn't be spawned or a city has no place for it (see CityJoining)</returns>
		public static ZDO SpawnArrivalAt(Village village, List<ZDO> vikings, byte[] snapshot, Vector3 spot, bool outside)
		{
			bool questHome = VillageQuests.ComingHome(snapshot, village);
			int kind = VillageDeparted.PrefabOf(snapshot);
			GameObject prefab = ZNetScene.instance.GetPrefab(kind);
			// Any but a city's own takes a dead viking's place there
			bool newToCity = (village.IsCity() && !questHome);
			if (prefab == null || (newToCity && CityJoining.FindPlace(village, vikings, kind) == CityProfessions.Profession.None))
			{
				return(null);
			}
			GameObject instance = Object.Instantiate(prefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
			BaseAI ai = instance.GetComponent<BaseAI>();
			if (ai != null)
			{
				ai.SetPatrolPoint();
			}
			ZDO zdo = instance.GetComponent<ZNetView>().GetZDO();
			if (!VillageDeparted.ApplySnapshot(snapshot, zdo))
			{
				Plugin.Log.LogWarning("Couldn't read a viking arriving from the road at the village at " + Coords.Of(village.Farm) + ", so a new one came in its place");
			}
			VillagePaths.House home = RoomiestHome(village, vikings);
			if (questHome)
			{
				// Noted as the village's already, so it isn't taken in as new to it
				zdo.Set(Village.VillageKey, village.Farm);
				Vector3 ownHome = zdo.GetVec3(VillageQuests.QuestHomeKey, Vector3.zero);
				foreach (VillagePaths.House house in VillageRecords.StandingCore(village))
				{
					if (ownHome != Vector3.zero && Utils.DistanceXZ(house.Center, ownHome) <= HomeMatch)
					{
						home = house;
					}
				}
			}
			if (!newToCity || !CityJoining.TakePlace(village, zdo, vikings))
			{
				village.Adopt(zdo, home);
			}
			ForgetEnemyWait(village.Zdo.m_uid);
			zdo.Set(VillageLife.ArrivingKey, outside);
			vikings.Add(zdo);
			TestLog.Count("Vikings", (questHome ? "came home from a quest" : "arrived at a village from the road"));
			if (!questHome)
			{
				NeighborNews.Report(NeighborEvent.Newcomer, village.Farm, VillageNames.Get(village), VikingNames.Get(zdo));
			}
			Plugin.Log.LogInfo(TestLog.Name(zdo) + (questHome ? " came home from a quest to the village at " : " arrived from the road at the village at ") + Coords.Of(village.Farm) + ", coming in at " + Coords.Of(spot) + ", calling the house at " + Coords.Of(zdo.GetVec3(Village.HomeKey, home.Center)) + " home");
			return(zdo);
		}

		/// <summary>
		/// Finds an open spot in a village more than PlayerClearance from every player and out of the sight of every
		/// player loaded on this client
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when none was found</returns>
		private static bool FindHiddenSpot(Village village, out Vector3 spot)
		{
			for (int i = 0; i < HiddenTries; i++)
			{
				if (village.SpawnSpot(out spot) && Hidden(spot))
				{
					return(true);
				}
			}
			spot = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// Checks whether a spot is more than PlayerClearance from every player - those loaded here, and on the server
		/// every client's reference position - and out of the sight of every player loaded here
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>True when it is</returns>
		public static bool Hidden(Vector3 spot)
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null)
				{
					continue;
				}
				if (Vector3.Distance(player.transform.position, spot) <= PlayerClearance || Sees(player, spot))
				{
					return(false);
				}
			}
			if (ZNet.instance.IsServer())
			{
				foreach (ZNetPeer peer in ZNet.instance.GetPeers())
				{
					if (peer != null && Vector3.Distance(peer.m_refPos, spot) <= PlayerClearance)
					{
						return(false);
					}
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a player can see a viking standing at a spot - its legs or its head
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>True when nothing solid is between the player's eyes and either</returns>
		private static bool Sees(Player player, Vector3 spot)
		{
			Vector3 eye = player.GetEyePoint();
			return(!Physics.Linecast(eye, spot + Vector3.up * 0.5f, SightMask()) || !Physics.Linecast(eye, spot + Vector3.up * 1.7f, SightMask()));
		}

		/// <summary>
		/// Gets the layers a player can't see through
		/// </summary>
		/// <returns>The layer mask</returns>
		private static int SightMask()
		{
			if (sightMask == 0)
			{
				sightMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return(sightMask);
		}

		/// <summary>
		/// Reads the deaths waiting in a village's generator, earliest first
		/// </summary>
		/// <param name="generator">The generator's ZDO</param>
		/// <returns>The deaths</returns>
		private static List<Death> ReadDeaths(ZDO generator)
		{
			byte[] bytes = generator.GetByteArray(DeathsKey);
			return((bytes != null) ? DecodeDeaths(bytes) : new List<Death>());
		}

		/// <summary>
		/// Reads the deaths waiting in a village as EncodeDeaths wrote them
		/// </summary>
		/// <param name="bytes">The bytes</param>
		/// <returns>The deaths, earliest first, or none when the bytes are cut short or don't hold deaths</returns>
		internal static List<Death> DecodeDeaths(byte[] bytes)
		{
			List<Death> deaths = new List<Death>();
			try
			{
				ZPackage pkg = new ZPackage(bytes);
				int count = pkg.ReadInt();
				for (int i = 0; i < count; i++)
				{
					Death death = new Death();
					death.Time = pkg.ReadLong();
					death.ByPlayer = pkg.ReadBool();
					deaths.Add(death);
				}
			}
			catch (System.Exception)
			{
				deaths.Clear();
			}
			return(deaths);
		}

		/// <summary>
		/// Writes the deaths waiting in a village's generator (see EncodeDeaths)
		/// </summary>
		/// <param name="generator">The generator's ZDO, owned by this client</param>
		/// <param name="deaths">The deaths, earliest first</param>
		private static void WriteDeaths(ZDO generator, List<Death> deaths)
		{
			generator.Set(DeathsKey, EncodeDeaths(deaths));
		}

		/// <summary>
		/// Writes the deaths waiting in a village, keeping the earliest MaxDeaths - their count, then when each happened
		/// and whether a player killed it
		/// </summary>
		/// <param name="deaths">The deaths, earliest first</param>
		/// <returns>The bytes</returns>
		internal static byte[] EncodeDeaths(List<Death> deaths)
		{
			int count = Mathf.Min(deaths.Count, MaxDeaths);
			ZPackage pkg = new ZPackage();
			pkg.Write(count);
			for (int i = 0; i < count; i++)
			{
				pkg.Write(deaths[i].Time);
				pkg.Write(deaths[i].ByPlayer);
			}
			return(pkg.GetArray());
		}
	}
}
