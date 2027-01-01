using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A boat vikings on the road built to cross the sea in the world - a real ship of the game's, which drops nothing
	/// when it breaks, sails itself along the sea legs of their road with a fair wind of its own, and has a viking at
	/// the helm and the rest of its crew on board, a seat each (see VillageLife's crossing)
	/// </summary>
	/// <remarks>
	/// Everything about the boat is kept in its ZDO, so it sails on whichever client owns it - the one that built it,
	/// or a player's who boards it - and carries on after the world is saved and loaded again. It waits while its crew
	/// boards, and once they're all on, waits for a player near to come aboard too - asking after AskAfter seconds and
	/// again every AskEvery, setting off DepartAfter seconds after they're all on, or SwimmerWait for a player swimming
	/// out to it, with a farewell to whoever it leaves behind, or at once with no player near. It
	/// steers for each waypoint in turn, backing off when it's stuck, and once it's near the shore its crew jumps off and
	/// swims to land, and one of them breaks it up - waiting for any player on board to get off, for up to BreakWait
	/// seconds. One sailing home to its village's dock backs into its berth there and is left in it (see DockIn). A player
	/// can ride along, but not take the helm (see VikingBoatPatches), and not even that on the way to the Ashlands (see
	/// OffLimits)
	/// </remarks>
	internal partial class VikingBoat : MonoBehaviour
	{
		/// <summary>
		/// What the boat is doing - waiting for its crew to board, for a player to come aboard, sailing, or letting its
		/// crew off at the far shore
		/// </summary>
		internal enum Phase
		{
			Boarding,
			Waiting,
			Sailing,
			Landing
		}

		/// <summary>
		/// On a boat, the group of vikings it carries and which of their boats it is, its crew's IDs, helm first, its road
		/// - from where it was launched across the sea legs of their road - the waypoint it's heading for, the spot ashore
		/// it makes for after the last, the index of the first sea leg and of the waypoint ashore in the vikings' road,
		/// what it's doing and since when, in ZNet time ticks, and when one of its crew asked for it to be broken up, or 0
		/// </summary>
		public static readonly int GroupKey = "kriona.VikingVillages.boatGroup".GetStableHashCode();
		public static readonly int IndexKey = "kriona.VikingVillages.boatIndex".GetStableHashCode();
		public static readonly int CrewKey = "kriona.VikingVillages.boatCrew".GetStableHashCode();
		public static readonly int RouteKey = "kriona.VikingVillages.boatRoute".GetStableHashCode();
		public static readonly int LegKey = "kriona.VikingVillages.boatLeg".GetStableHashCode();
		public static readonly int LandKey = "kriona.VikingVillages.boatLand".GetStableHashCode();
		public static readonly int SeaStartKey = "kriona.VikingVillages.boatSeaStart".GetStableHashCode();
		public static readonly int AshoreKey = "kriona.VikingVillages.boatAshore".GetStableHashCode();
		public static readonly int PhaseKey = "kriona.VikingVillages.boatPhase".GetStableHashCode();
		public static readonly int PhaseAtKey = "kriona.VikingVillages.boatPhaseAt".GetStableHashCode();
		public static readonly int BreakAtKey = "kriona.VikingVillages.boatBreakAt".GetStableHashCode();

		/// <summary>
		/// On a boat, that its crew leaves it for the village they came to rather than breaking it up (see DecideKept)
		/// </summary>
		public static readonly int KeptKey = "kriona.VikingVillages.boatKept".GetStableHashCode();

		/// <summary>
		/// On a quest's boat sailing home to its village's dock, where its middle goes in its berth there, its road ending
		/// where it turns to back in to it (see VillageDocks.WayIn), or zero for a boat with no berth
		/// </summary>
		public static readonly int BerthKey = "kriona.VikingVillages.boatBerth".GetStableHashCode();

		/// <summary>
		/// On a quest's boat setting out, where its crew pushes it off the shore to and turns it out to sea before it sails,
		/// or zero once they have or for one that sails from where it lies (see PushOff)
		/// </summary>
		public static readonly int PushOffKey = "kriona.VikingVillages.boatPushOff".GetStableHashCode();

		/// <summary>
		/// Whether the boat has been backed off the shore, and turns where it is
		/// </summary>
		private bool offShore;

		/// <summary>
		/// The longest a boat takes to get into its berth, waiting for another at the same dock to get into theirs
		/// included, before it lands by the dock instead, in seconds, and how far apart two berths at one dock can be at
		/// most, in meters
		/// </summary>
		private const float DockMost = 180f;
		private const float SameDockReach = 40f;

		/// <summary>
		/// How fast a boat its crew moves into its berth changes how fast it turns, in radians a second each second
		/// </summary>
		private const float DockTurnGain = 0.5f;

		/// <summary>
		/// Since when the boat has been coming in to its berth, in Time.time seconds, or -1 (see DockIn)
		/// </summary>
		private float dockSince = -1f;

		/// <summary>
		/// On a boat, that it's a Sailing event's ship (see SailingShip) - what it came for, one more than
		/// SailingEvent.Kind - or 0 for any other
		/// </summary>
		public static readonly int SailingKey = "kriona.VikingVillages.boatSailing".GetStableHashCode();

		/// <summary>
		/// How far past a village's edge the far shore can be for the village to count as on the shore, and the boat to
		/// be left for it, in meters - as far out as a village's own boat is moored (see VillageBoatSite)
		/// </summary>
		private const float ShoreVillageReach = 80f;

		/// <summary>
		/// On a boat a quest sails in (see VillageQuests.PlanBoats), the quest's ID, or "", whether it's sailing home from
		/// it rather than setting out, and whether it's one of the village's own, which goes back to being a ship like any
		/// other if the quest never sails in it
		/// </summary>
		public static readonly int QuestKey = "kriona.VikingVillages.boatQuest".GetStableHashCode();
		public static readonly int HomewardKey = "kriona.VikingVillages.boatHomeward".GetStableHashCode();
		public static readonly int VillageOwnedKey = "kriona.VikingVillages.boatVillageOwned".GetStableHashCode();

		/// <summary>
		/// On a quest's boat, where the village it sails from stands, so the boat finds the quest there and sets off with
		/// the quest's other boats (see LookAtQuest)
		/// </summary>
		public static readonly int QuestFarmKey = "kriona.VikingVillages.boatQuestFarm".GetStableHashCode();

		/// <summary>
		/// On a quest's boat setting out, that its crew goes back ashore by the village - to walk out on the quest the way
		/// they would without a boat, when it got stuck within BoatRules.QuestSailAway of where it set sail or never set
		/// off, or back to their lives, when the quest was called off (see TurnedBack)
		/// </summary>
		public static readonly int TurnedBackKey = "kriona.VikingVillages.boatTurnedBack".GetStableHashCode();

		/// <summary>
		/// How far out a quest's boat has to be with nobody left on it to count as gone with the quest, in meters - any
		/// nearer, it's left at the shore
		/// </summary>
		private const float QuestGoneOut = 40f;

		/// <summary>
		/// What a quest's boat waiting at the shore last found out about its quest, when it looks again, in Time.time
		/// seconds, how often it does, in seconds, since when the village isn't loaded, or -1 while it is, and since when
		/// the village no longer has the quest, or -1 while it does (see LookAtQuest)
		/// </summary>
		private BoatRules.QuestLaunch launch;
		private float nextQuestLook;
		private const float QuestLookInterval = 1f;
		private float unseenSince = -1f;
		private float calledOffSince = -1f;

		/// <summary>
		/// On a PC viking, the boat it's crossing the sea in, as its group and the boat's index, or "", and how far
		/// along its crossing it is (see Crossing and BoardOf)
		/// </summary>
		public static readonly int BoatKey = "kriona.VikingVillages.vikingBoat".GetStableHashCode();
		public static readonly int BoardKey = "kriona.VikingVillages.vikingBoard".GetStableHashCode();

		/// <summary>
		/// Reads how far along crossing the sea a viking is from its ZDO (see BoardKey)
		/// </summary>
		/// <param name="viking">The viking's ZDO, or null</param>
		/// <returns>How far along it is, Crossing.None for null</returns>
		public static Crossing BoardOf(ZDO viking)
		{
			return((viking != null) ? (Crossing)viking.GetInt(BoardKey) : Crossing.None);
		}

		/// <summary>
		/// The longest the boat comes about for any one person overboard before it sails on without them, in seconds - so
		/// one it can't reach, past land or rocks, doesn't hold it at sea for good
		/// </summary>
		private const float RescueMost = 180f;

		/// <summary>
		/// The RPC a viking asks the boat's owner to break it up with
		/// </summary>
		private const string BreakRpc = "kriona_VikingVillages_BoatBreak";

		/// <summary>
		/// How long the crew has to board before those still off it are put on board, how long after they're all on the
		/// boat asks a player standing near to come aboard and sets off without them, how near a player has to be to be
		/// waited for, in meters, and how long the boat waits on a player standing on it before it's broken up anyway
		/// </summary>
		public const float BoardTime = 30f;
		private const float AskAfter = 5f;
		private const float DepartAfter = 20f;

		/// <summary>
		/// How often the boat asks a player near it to come aboard again while it waits, and how long it waits in all for
		/// one swimming out to it, in seconds - longer than for one standing ashore, who can choose to stay
		/// </summary>
		private const float AskEvery = 15f;
		private const float SwimmerWait = 90f;

		/// <summary>
		/// How long the boat waits once a player is on board and no other is still off it, before it sets off, in seconds -
		/// so a player who just climbed aboard finds their feet first
		/// </summary>
		private const float BoardedDelay = 2f;
		private const float PlayerReach = 40f;
		private const float BreakWait = 60f;

		/// <summary>
		/// How near a waypoint the boat has to come to make for the next, in meters, and how near the end of its way a
		/// Sailing ship sails at half sail
		/// </summary>
		private const float WaypointReach = 20f;
		private const float SlowReach = 60f;

		/// <summary>
		/// For a boat coming in to the far shore (see BoatRules.ComingIn), the nearest it has got to the spot ashore and since
		/// when it has been no nearer, in Time.time seconds (see BoatRules.Beached)
		/// </summary>
		private float beachBest = float.MaxValue;
		private float beachSince = -1f;

		/// <summary>
		/// How the boat gets itself unstuck - every StuckCheck seconds, if it hasn't got StuckGain meters nearer where it's
		/// heading, it backs off for BackTime seconds, and gives up and lets its crew off where it is after StuckLimit tries
		/// </summary>
		private const float StuckCheck = 10f;
		private const float StuckGain = 3f;
		private const float BackTime = 4f;
		private const int StuckLimit = 4;

		/// <summary>
		/// How long a boat loaded mid-voyage holds still for its crew and the player to load onto it, in seconds, and how
		/// long a sailing boat goes with no crew on board before it lets them off
		/// </summary>
		private const float SettleTime = 10f;
		private const float CrewlessTime = 20f;

		/// <summary>
		/// Below what height the game's water level means it found no water at a point (see Floating.GetWaterLevel), and
		/// how many seconds of the game's sail update a Sailing ship's sail is given as it's built, enough to raise it and
		/// swing it any way round (see SetUnderWay)
		/// </summary>
		private const float NoWater = -1000f;
		private const float SailSnapTime = 10f;

		/// <summary>
		/// How the seats on deck are laid out on a ship not of the game's, with no plan in BoatSeats - rows along it and
		/// columns across it, as shares of its length and breadth, and how near the helm a seat can be, in meters
		/// </summary>
		private static readonly float[] SeatRows = { 0.3f, 0.15f, 0f, -0.15f, -0.3f };
		private static readonly float[] SeatColumns = { -0.22f, 0.22f };
		private const float HelmClearance = 1.5f;

		/// <summary>
		/// On a boat, that it's moored for the vv_spawnboat command, so it never sets off and its crew stays on board
		/// until it's broken
		/// </summary>
		public static readonly int MooredKey = "kriona.VikingVillages.boatMoored".GetStableHashCode();

		/// <summary>
		/// Every boat loaded on this client
		/// </summary>
		public static readonly List<VikingBoat> All = new List<VikingBoat>();

		/// <summary>
		/// Every ship loaded on this client, the vikings' and players' alike, for a viking in the water to climb onto (see
		/// Ships)
		/// </summary>
		private static readonly List<Ship> ships = new List<Ship>();

		/// <summary>
		/// Notes a ship as it loads (see VikingBoatAwakePatch)
		/// </summary>
		/// <param name="ship">The ship</param>
		public static void NoteShip(Ship ship)
		{
			if (ship != null && !ships.Contains(ship))
			{
				ships.Add(ship);
			}
		}

		/// <summary>
		/// Notes every ship loaded and takes up the vikings' boats among them again, for when the mod is turned on, as
		/// those that woke while it was off weren't - turning back on the boats it turned off (see TurnOffAll)
		/// </summary>
		public static void TakeLoaded()
		{
			foreach (Ship ship in Object.FindObjectsByType<Ship>(FindObjectsSortMode.None))
			{
				NoteShip(ship);
				VikingBoat boat = ship.GetComponent<VikingBoat>();
				if (boat != null)
				{
					boat.enabled = true;
				}
				else
				{
					Take(ship);
				}
			}
		}

		/// <summary>
		/// Turns off every vikings' boat loaded, for when the mod is turned off, leaving each an ordinary ship with its sail
		/// down, as its crew is gone - kept rather than taken away, so it picks up where it left off, with the players it
		/// carried and those it was coming about for, once the mod is turned back on (see TakeLoaded). A Sailing drakkar
		/// leaves the world instead (see SailingShip.GoneWithMod)
		/// </summary>
		public static void TurnOffAll()
		{
			foreach (VikingBoat boat in new List<VikingBoat>(All))
			{
				if (boat == null || (boat.Sailing != null && boat.Sailing.GoneWithMod()))
				{
					continue;
				}
				boat.enabled = false;
				if (boat.Valid() && boat.nview.IsOwner() && boat.Ship != null)
				{
					boat.Ship.m_speed = Ship.Speed.Stop;
				}
			}
		}

		/// <summary>
		/// Lists every ship loaded on this client, forgetting those gone since
		/// </summary>
		/// <returns>The ships</returns>
		public static List<Ship> Ships()
		{
			ships.RemoveAll((Ship ship) => ship == null);
			return(ships);
		}

		/// <summary>
		/// Where a free spot on a ship's deck is looked for (see DeckSpot) - rows along the ship and columns across it, as
		/// shares of its hull's length and breadth, how far above the hull's top a spot can be and still be its deck, in
		/// meters, how much the surface can lean and still be sat on, as the least upward share of its normal, and how far
		/// anyone else has to be from a spot for it to be free, in meters
		/// </summary>
		private static readonly float[] SpotRows = { 0.35f, 0.25f, 0.15f, 0.05f, -0.05f, -0.15f, -0.25f, -0.35f };
		private static readonly float[] SpotColumns = { -0.25f, 0f, 0.25f };
		private const float DeckAboveHull = 1f;
		private const float DeckFlat = 0.7f;
		private const float SpotClear = 0.9f;

		/// <summary>
		/// Finds a free spot on a ship's deck for a viking to sit at that isn't its seat - riding along on a ship not its
		/// own, or moved off its seat by a player already there - the one nearest a point of a grid across the ship's hull
		/// that's on the deck itself, not up the mast or on its rail, with room to sit and nothing of the ship there (see
		/// Roomy), and nobody else within SpotClear. Its middle, or a little fore or aft of it, when none is
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="near">Where the spot is wanted near, like the ladder it climbed</param>
		/// <param name="self">The viking it's for, who doesn't count as in the way</param>
		/// <param name="deck">Set to the spot</param>
		/// <returns>False when no deck was found at all</returns>
		public static bool DeckSpot(Ship ship, Vector3 near, Character self, out Vector3 deck)
		{
			deck = Vector3.zero;
			BoxCollider hull = ship.m_floatCollider;
			if (hull != null)
			{
				float top = hull.bounds.max.y + DeckAboveHull;
				float best = float.MaxValue;
				foreach (float row in SpotRows)
				{
					foreach (float column in SpotColumns)
					{
						Vector3 local = hull.center + new Vector3(hull.size.x * column, 0f, hull.size.z * row);
						Vector3 above = hull.transform.TransformPoint(local) + Vector3.up * 5f;
						if (!ShipSurfaceBelow(ship, above, out Vector3 spot, out Vector3 normal) || spot.y > top || normal.y < DeckFlat || !RoomToSit(ship, spot) || Taken(spot, self))
						{
							continue;
						}
						float distance = Vector3.Distance(spot, near);
						if (distance < best)
						{
							best = distance;
							deck = spot;
						}
					}
				}
				if (best < float.MaxValue)
				{
					return(true);
				}
			}
			foreach (float along in new[] { 0f, -1.5f, 1.5f, -3f })
			{
				if (ShipSurfaceBelow(ship, ship.transform.position + ship.transform.forward * along + Vector3.up * 6f, out deck, out Vector3 _))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the top of a ship below a point - the first of its solid colliders a ray straight down meets
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="above">The point, above the ship</param>
		/// <param name="surface">Set to where the ray meets the ship</param>
		/// <param name="normal">Set to which way the ship's surface faces there</param>
		/// <returns>False when the ship isn't below it</returns>
		private static bool ShipSurfaceBelow(Ship ship, Vector3 above, out Vector3 surface, out Vector3 normal)
		{
			surface = Vector3.zero;
			normal = Vector3.up;
			float nearest = float.MaxValue;
			foreach (RaycastHit hit in Physics.RaycastAll(above, Vector3.down, 12f))
			{
				if (hit.collider != null && !hit.collider.isTrigger && hit.collider.transform.IsChildOf(ship.transform) && hit.distance < nearest)
				{
					nearest = hit.distance;
					surface = hit.point;
					normal = hit.normal;
				}
			}
			return(nearest < float.MaxValue);
		}

		/// <summary>
		/// Checks whether a viking sitting at a spot on a ship's deck has room - nothing of the ship, like its mast, its
		/// chest or its cargo, where it would sit (see Roomy)
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="deck">The spot</param>
		/// <returns>True when it has</returns>
		private static bool RoomToSit(Ship ship, Vector3 deck)
		{
			foreach (Collider collider in Physics.OverlapSphere(deck + ship.transform.up * SitRoomHeight, SitRoom))
			{
				if (collider != null && !collider.isTrigger && collider.transform.IsChildOf(ship.transform))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Checks whether anyone - a player or a viking - is within SpotClear of a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="self">One who doesn't count, or null</param>
		/// <returns>True when someone is</returns>
		private static bool Taken(Vector3 spot, Character self)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && character != self && !character.IsDead() && Vector3.Distance(character.transform.position, spot) <= SpotClear)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds where a viking in the water climbs onto a ship - the ladder nearest it, or the ship's middle when it has
		/// none
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="from">Where the viking is</param>
		/// <returns>The point</returns>
		public static Vector3 LadderOf(Ship ship, Vector3 from)
		{
			Vector3 best = ship.transform.position;
			float nearest = float.MaxValue;
			foreach (Ladder ladder in ship.GetComponentsInChildren<Ladder>())
			{
				float distance = Vector3.Distance(ladder.transform.position, from);
				if (distance < nearest)
				{
					nearest = distance;
					best = ladder.transform.position;
				}
			}
			return(best);
		}

		/// <summary>
		/// The ship, its view, its seats - the helm's first - each with the pose it's sat in (see
		/// VikingPoses.SetShipPose), and its ladders
		/// </summary>
		public Ship Ship { get; private set; }
		private ZNetView nview;
		private readonly List<Transform> seats = new List<Transform>();
		private readonly List<string> seatPoses = new List<string>();
		private Ladder[] ladders;

		/// <summary>
		/// Until when the boat holds still after loading, in Time.time seconds, when it next asks a player near it to come
		/// aboard, and how it's getting unstuck - when it last looked, how far it was from where it's heading then, until
		/// when it backs off and how many times it has
		/// </summary>
		private float settleUntil;
		private float nextAsk;

		/// <summary>
		/// Since when the boat has had a player on board and none still off it near it, in Time.time seconds, or -1
		/// </summary>
		private float boardedSince = -1f;

		/// <summary>
		/// How the crew talks as the boat sails (see UpdateTalk) - how often it looks at what's around it, in seconds, how
		/// far off a flying monster and a sea serpent can be to count as after them, how near one comes to count however
		/// it's minded, and how far off a leviathan is in sight, in meters
		/// </summary>
		private const float TalkLookInterval = 1f;
		private const float FlyerReach = 40f;
		private const float FlyerNear = 15f;
		private const float SerpentReach = 60f;
		private const float SerpentNear = 30f;
		private const float LeviathanSight = 120f;

		/// <summary>
		/// When the crew next looks at what's around it and next makes small talk, when it last said anything, what was
		/// around it on its last look, and which of the crew spoke last, in Time.time seconds
		/// </summary>
		private float nextTalkLook;
		private float nextTalk = -1f;
		private float lastTalkAt = -100f;
		private BoatTalk.Topic seenTopic = BoatTalk.Topic.Calm;
		private Character lastSpeaker;
		private float stuckLookAt;
		private float stuckDistance = float.MaxValue;
		private float backUntil;
		private int stuckTimes;
		private float crewlessSince = -1f;

		/// <summary>
		/// On its owner, the players who've stood on the boat while it sailed, since one of them in the water is overboard,
		/// and since when it has come about for each person overboard, in Time.time seconds - one it gave up on staying
		/// in it, so it isn't come back for
		/// </summary>
		private readonly HashSet<ZDOID> riders = new HashSet<ZDOID>();
		private readonly Dictionary<ZDOID, float> rescues = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Turns a ship into a vikings' boat, when its ZDO says it's one - as it loads on any client
		/// </summary>
		/// <param name="ship">The ship</param>
		public static void Take(Ship ship)
		{
			ZNetView view = ship.GetComponent<ZNetView>();
			if (view == null || !view.IsValid() || view.GetZDO().GetString(GroupKey, "").Length == 0 || ship.GetComponent<VikingBoat>() != null)
			{
				return;
			}
			ship.gameObject.AddComponent<VikingBoat>();
		}

		/// <summary>
		/// Finds the vikings' boat a ship is, if it's one
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>The boat, or null for a ship of the players'</returns>
		public static VikingBoat Of(Ship ship)
		{
			return((ship != null) ? ship.GetComponent<VikingBoat>() : null);
		}

		/// <summary>
		/// Builds a boat for vikings in the water, facing the way they'll sail, and notes its crew and road on it
		/// </summary>
		/// <param name="prefab">The ship's prefab</param>
		/// <param name="spot">Where it goes, on the water</param>
		/// <param name="facing">Which way it faces</param>
		/// <param name="group">The group of vikings it carries</param>
		/// <param name="index">Which of their boats it is</param>
		/// <param name="crew">Its crew's IDs, helm first</param>
		/// <param name="route">Its road across the sea</param>
		/// <param name="land">Where it lets its crew off, ashore</param>
		/// <param name="seaStart">The index of the first sea leg in the vikings' road</param>
		/// <param name="ashore">The index of the waypoint ashore in the vikings' road</param>
		/// <param name="sailing">For a Sailing event's ship, what it comes for, one more than SailingEvent.Kind, or 0</param>
		/// <returns>The boat, or null when it couldn't be built</returns>
		public static VikingBoat Build(GameObject prefab, Vector3 spot, Vector3 facing, string group, int index, List<string> crew, TravelRoad route, Vector3 land, int seaStart, int ashore, int sailing = 0)
		{
			facing.y = 0f;
			Quaternion rotation = ((facing.sqrMagnitude > 0.01f) ? Quaternion.LookRotation(facing) : Quaternion.identity);
			GameObject instance = Object.Instantiate(prefab, spot, rotation);
			ZNetView view = instance.GetComponent<ZNetView>();
			Ship ship = instance.GetComponent<Ship>();
			if (view == null || !view.IsValid() || ship == null)
			{
				return(null);
			}
			ZDO zdo = view.GetZDO();
			// A Sailing ship is gone from the world, with its crew, once the game unloads it on the client that owns it,
			// and never saved with it - until a player takes it for their own (see Claim)
			if (sailing > 0)
			{
				zdo.Persistent = false;
			}
			zdo.Set(GroupKey, group);
			zdo.Set(IndexKey, index);
			zdo.Set(CrewKey, string.Join(",", crew));
			zdo.Set(RouteKey, route.Encode());
			zdo.Set(LegKey, 1);
			zdo.Set(LandKey, land);
			NoteAshlands(ship, zdo, route, land);
			zdo.Set(SeaStartKey, seaStart);
			zdo.Set(AshoreKey, ashore);
			zdo.Set(PhaseKey, (int)Phase.Boarding);
			zdo.Set(PhaseAtKey, NetTime.Now());
			// Set before Take, so the boat finds it as it wakes and adds the ship's part of the event (see Awake)
			if (sailing > 0)
			{
				zdo.Set(SailingKey, sailing);
			}
			// A Sailing ship comes in under sail from out of sight, so it's put down without the sound of building it
			Piece piece = instance.GetComponent<Piece>();
			if (piece != null && sailing == 0)
			{
				piece.m_placeEffect.Create(spot, rotation, instance.transform);
			}
			Take(ship);
			return(instance.GetComponent<VikingBoat>());
		}

		/// <summary>
		/// Takes over one of a village's own boats for a quest that sails from the village (see VillageQuests.PlanBoats)
		/// - noting its crew and road on it as Build does a new boat's, for this client to sail, and that it's the
		/// village's, so it's left as it was if the quest never sails in it
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <param name="group">The quest's boats' group (see QuestRecord.BoatGroup)</param>
		/// <param name="index">Which of the quest's boats it is</param>
		/// <param name="crew">Its crew's IDs, helm first</param>
		/// <param name="route">Its road across the sea, from where it's moored</param>
		/// <param name="land">The shore past the sea</param>
		/// <param name="quest">The quest's ID</param>
		/// <param name="farm">Where the village stands (see QuestFarmKey)</param>
		/// <param name="pushOff">Where its crew pushes it off to before it sails, or zero to sail from where it lies (see
		/// PushOff)</param>
		/// <returns>The boat, or null when the ship couldn't be taken over</returns>
		public static VikingBoat Enlist(Ship ship, string group, int index, List<string> crew, TravelRoad route, Vector3 land, string quest, Vector3 farm, Vector3 pushOff)
		{
			ZNetView view = ship.GetComponent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			if (!view.IsOwner())
			{
				view.ClaimOwnership();
			}
			ZDO zdo = view.GetZDO();
			zdo.Set(GroupKey, group);
			zdo.Set(IndexKey, index);
			zdo.Set(CrewKey, string.Join(",", crew));
			zdo.Set(RouteKey, route.Encode());
			zdo.Set(LegKey, 1);
			zdo.Set(LandKey, land);
			NoteAshlands(ship, zdo, route, land);
			zdo.Set(SeaStartKey, 0);
			zdo.Set(AshoreKey, 0);
			zdo.Set(PhaseKey, (int)Phase.Boarding);
			zdo.Set(PhaseAtKey, NetTime.Now());
			zdo.Set(QuestKey, quest);
			zdo.Set(QuestFarmKey, farm);
			zdo.Set(HomewardKey, false);
			zdo.Set(VillageOwnedKey, true);
			// One an earlier quest's crew got off again by the village still has this set
			zdo.Set(TurnedBackKey, false);
			zdo.Set(PushOffKey, pushOff);
			Take(ship);
			VikingBoat boat = Of(ship);
			boat.offShore = false;
			boat.LeaveBerth();
			return(boat);
		}

		/// <summary>
		/// Notes on a boat just built that a quest sails in it (see QuestKey)
		/// </summary>
		/// <param name="quest">The quest's ID</param>
		/// <param name="homeward">Whether it sails home from the quest</param>
		/// <param name="owned">Whether it's one of the village's own</param>
		/// <param name="farm">Where the village stands (see QuestFarmKey)</param>
		public void MarkQuest(string quest, bool homeward, bool owned, Vector3 farm)
		{
			if (!Valid())
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			zdo.Set(QuestKey, quest);
			zdo.Set(QuestFarmKey, farm);
			zdo.Set(HomewardKey, homeward);
			zdo.Set(VillageOwnedKey, owned);
		}

		/// <summary>
		/// Notes on a boat just built where its home by its village is (see BoatHomes)
		/// </summary>
		/// <param name="home">Its home, or zero when it has none</param>
		/// <param name="facing">Which way it faces there</param>
		public void SetHome(Vector3 home, Vector3 facing)
		{
			if (Valid() && home != Vector3.zero)
			{
				BoatHomes.SetHome(nview.GetZDO(), home, facing);
			}
		}

		/// <summary>
		/// Sets a boat just built with its crew already on board under way - a quest's vikings coming home, or a Sailing
		/// ship - holding still a moment for them to load onto it
		/// </summary>
		public void StartHomeward()
		{
			if (!Valid())
			{
				return;
			}
			SetPhase(Phase.Sailing);
			settleUntil = Time.time + SettleTime;
		}

		/// <summary>
		/// Lifts or lowers a boat just built to where it rides on the water at rest, as the game's buoyancy holds a ship
		/// (see BoatRules.FloatDepth), so it doesn't drop or bob into place from where it was put
		/// </summary>
		public void Afloat()
		{
			Rigidbody body = ((Ship != null) ? Ship.m_body : null);
			if (!Valid() || body == null)
			{
				return;
			}
			Vector3 center = body.worldCenterOfMass;
			WaterVolume volume = null;
			float water = Floating.GetWaterLevel(center, ref volume);
			if (water < NoWater && ZoneSystem.instance != null)
			{
				water = ZoneSystem.instance.m_waterLevel;
			}
			float rise = water + Ship.m_waterLevelOffset - FloatDepth() - center.y;
			transform.position += Vector3.up * rise;
			body.position = transform.position;
		}

		/// <summary>
		/// Sets a Sailing ship just built under way at once - its sail up and turned to the wind, and already at the speed
		/// that wind holds it at (see BoatRules.CruiseSpeed) - so it comes into sight sailing rather than setting off. Its
		/// crew are seated as it's built, so it has nobody to hold still for (see StartHomeward)
		/// </summary>
		public void SetUnderWay()
		{
			Rigidbody body = ((Ship != null) ? Ship.m_body : null);
			if (!Valid() || body == null)
			{
				return;
			}
			SetPhase(Phase.Sailing);
			settleUntil = 0f;
			Ship.m_speed = Ship.Speed.Full;
			// The game's own sail update, given long enough to raise the sail all the way and swing it round to the wind
			if (EnvMan.instance != null)
			{
				Ship.UpdateSail(SailSnapTime, false);
			}
			Vector3 push = VikingBoatWindPatch.Push(Ship, this, 1f);
			Ship.m_sailForce = push;
			Ship.m_windChangeVelocity = Vector3.zero;
			body.linearVelocity = transform.forward * BoatRules.CruiseSpeed(push.magnitude, Ship.m_dampingForward, FloatDepth(), Ship.m_forceDistance);
			body.angularVelocity = Vector3.zero;
		}

		/// <summary>
		/// Works out how far below its water line the boat rides at rest (see BoatRules.FloatDepth)
		/// </summary>
		/// <returns>The depth, in meters</returns>
		private float FloatDepth()
		{
			return(BoatRules.FloatDepth(-Physics.gravity.y, Ship.m_force, Ship.m_forceDistance, Ship.m_disableLevel));
		}

		/// <summary>
		/// Checks whether a quest sails in the boat, setting out from its village or coming home (see QuestKey)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool OnQuest()
		{
			return(Valid() && nview.GetZDO().GetString(QuestKey, "").Length > 0);
		}

		/// <summary>
		/// Checks whether the boat sails home from a quest, rather than setting out on it
		/// </summary>
		/// <returns>True when it does</returns>
		public bool Homeward()
		{
			return(Valid() && nview.GetZDO().GetBool(HomewardKey));
		}

		/// <summary>
		/// Checks whether the boat is one of a village's own, rather than one its vikings built
		/// </summary>
		/// <returns>True when it is</returns>
		public bool VillageOwned()
		{
			return(Valid() && nview.GetZDO().GetBool(VillageOwnedKey));
		}

		/// <summary>
		/// Gets where the boat set sail from, the start of its road
		/// </summary>
		public Vector3 Launch
		{
			get
			{
				TravelRoad route = (Valid() ? TravelRoad.Decode(nview.GetZDO().GetByteArray(RouteKey)) : new TravelRoad());
				return((route.Count > 0) ? route.Points[0] : transform.position);
			}
		}

		/// <summary>
		/// Checks whether the boat lets its crew off by the shore it was to set sail from, rather than taking them out on
		/// their quest (see TurnedBackKey)
		/// </summary>
		/// <returns>True when it does</returns>
		public bool TurnedBack()
		{
			return(Valid() && nview.GetZDO().GetBool(TurnedBackKey));
		}

		/// <summary>
		/// Lets the crew of a quest's boat stuck by the shore it set sail from off there, to walk out on the quest from the
		/// village (see TurnedBackKey) - a boat of the village's own left where it is for the village, and one they built
		/// broken up as they come ashore
		/// </summary>
		/// <param name="target">The point it was making for</param>
		private void TurnBack(Vector3 target)
		{
			Vector3 way = target - transform.position;
			way.y = 0f;
			Plugin.Log.LogInfo("Boat: " + Key + " is stuck at " + Coords.Of(transform.position) + ", " + Utils.DistanceXZ(transform.position, Launch).ToString("F0") + "m from where it set sail, and lets its crew off to walk out on their quest from the village - facing " + transform.eulerAngles.y.ToString("F0") + " degrees, making for " + Coords.Of(target) + " at " + Quaternion.LookRotation(way).eulerAngles.y.ToString("F0") + " degrees, with " + DepthAhead().ToString("F1") + "m of water ahead of its bow");
			TestLog.Count("Boats", "stuck by their launch, crew walking out");
			LetCrewOffAtLaunch();
		}

		/// <summary>
		/// Has the boat let its crew off by the shore it was to set sail from (see TurnedBackKey), on its owner - a boat of
		/// the village's own kept for the village
		/// </summary>
		private void LetCrewOffAtLaunch()
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(TurnedBackKey, true);
			if (VillageOwned())
			{
				zdo.Set(KeptKey, true);
			}
			SetPhase(Phase.Landing);
		}

		/// <summary>
		/// Looks up the quest the boat waits at the shore to set out on, every QuestLookInterval seconds - whether its
		/// village is loaded and still has it, when its vikings were let go to leave together, and whether any of them is
		/// still getting on board its boats
		/// </summary>
		/// <returns>What the boat knows of its quest, for when it sets off</returns>
		private BoatRules.QuestLaunch LookAtQuest()
		{
			launch.Waited = PhaseSeconds;
			if (Time.time < nextQuestLook)
			{
				return(launch);
			}
			nextQuestLook = Time.time + QuestLookInterval;
			ZDO zdo = nview.GetZDO();
			Village village = Village.ForFarm(zdo.GetVec3(QuestFarmKey, Vector3.zero));
			QuestRecord record = ((village != null) ? VillageQuests.Read(village, zdo.GetString(QuestKey, "")) : null);
			bool calledOff = (village != null && record == null);
			calledOffSince = (calledOff ? ((calledOffSince < 0f) ? Time.time : calledOffSince) : -1f);
			unseenSince = ((village != null) ? -1f : ((unseenSince < 0f) ? Time.time : unseenSince));
			launch.Seen = (village != null);
			launch.UnseenFor = ((village != null) ? 0f : Time.time - unseenSince);
			launch.CalledOffFor = (calledOff ? Time.time - calledOffSince : -1f);
			launch.SinceGo = ((record != null && record.GoAt != 0L) ? Mathf.Max(0f, (NetTime.Now() - record.GoAt) / (float)NetTime.Ticks(1f)) : -1f);
			launch.Boarding = (record != null && AnyBoarding(record));
			return(launch);
		}

		/// <summary>
		/// Checks whether any of a quest's vikings loaded on this client is still getting on board one of its boats, leaving
		/// out those standing frozen (see VillageLife.RunByNobody)
		/// </summary>
		/// <param name="record">The quest</param>
		/// <returns>True when one is</returns>
		private static bool AnyBoarding(QuestRecord record)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && BoardOf(zdo) == Crossing.Boarding && !VillageLife.RunByNobody(character) && record.Members.Contains(VikingIdentity.Get(zdo)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Holds a quest's boat at the shore until its vikings leave together, then sets off along with the quest's other
		/// boats, or lets the crew off when the quest was called off (see BoatRules.QuestLaunch) - a boat of the village's
		/// own left where it is, and one they built broken up
		/// </summary>
		private void UpdateQuestLaunch()
		{
			switch (LookAtQuest().Decide())
			{
				case BoatRules.LaunchCall.Sail:
					nextAsk = 0f;
					if (!launch.Seen)
					{
						Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " sets off after boarding for " + PhaseSeconds.ToString("F0") + "s, its village not loaded to say when");
						TestLog.Count("Boats", "set off on a quest with their village not loaded");
					}
					SetPhase(Phase.Sailing);
					break;
				case BoatRules.LaunchCall.LetOff:
					Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " lets its crew off, " + CrewAboard() + " of " + Crew.Count + " on board, as their quest was called off");
					TestLog.Count("Boats", "crews let off a quest called off");
					LetCrewOffAtLaunch();
					break;
			}
		}

		/// <summary>
		/// Checks whether the boat, setting out on a quest, still boards so long after it was to set off or let its crew
		/// off that it never will (see BoatRules.QuestLaunch.Stalled) - one that isn't running, so its crew would sit on
		/// board for good
		/// </summary>
		/// <returns>True when it does</returns>
		public bool StalledAtLaunch()
		{
			return(Valid() && OnQuest() && !Homeward() && CurrentPhase == Phase.Boarding && LookAtQuest().Stalled());
		}

		/// <summary>
		/// Gives up on setting out in a quest's boat that never set off, taking it over to let its crew off by the shore it
		/// was to set sail from, to walk out on the quest from the village the way a crew whose boat got stuck there does
		/// (see TurnBack), or go back to their lives when the quest was called off
		/// </summary>
		/// <param name="helm">The viking at its helm, who gives up on it</param>
		public void GiveUpLaunch(Character helm)
		{
			if (!Valid())
			{
				return;
			}
			if (!nview.IsOwner())
			{
				nview.ClaimOwnership();
			}
			Plugin.Log.LogInfo("Boat: " + Key + " never set off from " + Coords.Of(transform.position) + ", still boarding after " + PhaseSeconds.ToString("F0") + "s, so " + TestLog.Name(helm) + " at its helm lets its crew off " + ((launch.CalledOffFor >= 0f) ? "their quest, which was called off" : "to walk out on their quest from the village"));
			TestLog.Count("Boats", "never set off, crew let off");
			LetCrewOffAtLaunch();
		}

		/// <summary>
		/// Sets the boat up as it loads - its seats and ladders - holding a boat loaded mid-voyage still for a while
		/// </summary>
		private void Awake()
		{
			Ship = GetComponent<Ship>();
			nview = GetComponent<ZNetView>();
			ladders = GetComponentsInChildren<Ladder>(true);
			MakeSeats();
			All.Add(this);
			if (nview != null && nview.IsValid())
			{
				nview.Register(BreakRpc, RPC_Break);
				SwitchRpcs.Note(BreakRpc);
				if (CurrentPhase == Phase.Sailing)
				{
					settleUntil = Time.time + SettleTime;
				}
				if (nview.GetZDO().GetInt(SailingKey) > 0)
				{
					Sailing = gameObject.AddComponent<SailingShip>();
				}
			}
		}

		/// <summary>
		/// For a Sailing event's ship, what it does beyond any other boat (see SailingShip), or null
		/// </summary>
		public SailingShip Sailing { get; private set; }

		/// <summary>
		/// Steers the boat toward a point at a speed, in place of its way, on its owner - none of it counted as being stuck,
		/// and a Sailing ship steering around what's in its way (see Helm)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="target">The point</param>
		/// <param name="speed">How fast it sails, where Stop holds it still</param>
		internal void SteerTo(float dt, Vector3 target, Ship.Speed speed)
		{
			ForgetStuck();
			if (speed == Ship.Speed.Stop)
			{
				Hold();
				return;
			}
			Helm(dt, target, speed);
		}

		/// <summary>
		/// How fast a boat brakes with its sail down, in meters a second each second - the crew backing water, as a ship
		/// left to itself barely slows
		/// </summary>
		private const float BrakeRate = 3f;

		/// <summary>
		/// Slows the boat to a speed at most, on its owner, by BrakeRate at the quickest, leaving how it rises and falls on
		/// the waves alone
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="most">The speed, in meters a second</param>
		internal void Brake(float dt, float most)
		{
			Rigidbody body = Ship.m_body;
			if (body == null)
			{
				return;
			}
			Vector3 velocity = body.linearVelocity;
			Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
			float speed = flat.magnitude;
			if (speed <= most || speed < 0.001f)
			{
				return;
			}
			flat *= Mathf.MoveTowards(speed, most, BrakeRate * dt) / speed;
			body.linearVelocity = new Vector3(flat.x, velocity.y, flat.z);
		}

		/// <summary>
		/// Gets how fast the boat goes across the water, leaving out how it rises and falls
		/// </summary>
		/// <returns>The speed, in meters a second</returns>
		internal float FlatSpeed()
		{
			Rigidbody body = Ship.m_body;
			return((body != null) ? Utils.LengthXZ(body.linearVelocity) : 0f);
		}

		/// <summary>
		/// Starts counting whether the boat is stuck afresh, as it goes back to its way after steering some other way
		/// </summary>
		private void ForgetStuck()
		{
			stuckLookAt = Time.time + StuckCheck;
			stuckDistance = float.MaxValue;
			stuckTimes = 0;
			backUntil = 0f;
		}

		/// <summary>
		/// Gets the boat's way across the sea
		/// </summary>
		/// <returns>The way</returns>
		internal TravelRoad Route()
		{
			return(TravelRoad.Decode(nview.GetZDO().GetByteArray(RouteKey)));
		}

		/// <summary>
		/// Gives the boat a new way across the sea, on its owner, which it makes for from its first point
		/// </summary>
		/// <param name="road">The way, starting where the boat is</param>
		internal void Reroute(TravelRoad road)
		{
			ZDO zdo = nview.GetZDO();
			zdo.Set(RouteKey, road.Encode());
			zdo.Set(LegKey, 1);
			zdo.Set(LandKey, road.Points[road.Count - 1]);
			NoteAshlands(Ship, zdo, road, road.Points[road.Count - 1]);
			ForgetStuck();
		}

		/// <summary>
		/// Notes players as having stood on the boat, so it comes about for them while they swim - those on board a ship
		/// that went down before it was built again
		/// </summary>
		/// <param name="players">The players' ZDOs</param>
		internal void AddRiders(List<ZDOID> players)
		{
			riders.UnionWith(players);
		}

		/// <summary>
		/// Forgets every player who stood on the boat and has left it, so it doesn't come about for them - one who got
		/// off where it let them off
		/// </summary>
		internal void ForgetRidersOff()
		{
			List<ZDOID> off = new List<ZDOID>();
			foreach (ZDOID id in riders)
			{
				Player player = Player.GetAllPlayers().Find((Player found) => found != null && found.GetZDOID() == id);
				if (player == null || !Ship.IsPlayerInBoat(player))
				{
					off.Add(id);
				}
			}
			foreach (ZDOID id in off)
			{
				riders.Remove(id);
				rescues.Remove(id);
			}
		}

		/// <summary>
		/// Forgets the boat as it unloads, breaks or becomes a ship like any other, taking its RPC off the ship's view - a
		/// ship that stays loaded can be taken up as a vikings' boat again, which registers it afresh (see Awake)
		/// </summary>
		private void OnDestroy()
		{
			All.Remove(this);
			if (nview != null)
			{
				nview.Unregister(BreakRpc);
			}
		}

		/// <summary>
		/// Lays out the boat's seats by its plan (see BoatSeats) - the helm's first - each a point a viking sits at that
		/// moves with the boat, and the pose it sits in there. A ship with no plan has its helm, its chairs and spots along
		/// its deck
		/// </summary>
		private void MakeSeats()
		{
			ShipControlls controls = ((Ship != null) ? Ship.m_shipControlls : null);
			Transform helm = ((controls != null) ? controls.m_attachPoint : null);
			AddSeat(((helm != null) ? helm : transform), ((controls != null) ? controls.m_attachAnimation : VikingPoses.FloorPose));
			Chair[] chairs = GetComponentsInChildren<Chair>(true);
			BoatSeats.Plan[] plan = BoatSeats.For(Utils.GetPrefabName(gameObject));
			if (plan == null)
			{
				MakeOtherSeats(helm, chairs);
				return;
			}
			foreach (BoatSeats.Plan seat in plan)
			{
				if (seat.Chair == BoatSeats.Helm)
				{
					continue;
				}
				if (!seat.OnDeck)
				{
					Chair chair = System.Array.Find(chairs, (Chair found) => found.gameObject.name == seat.Chair && found.m_attachPoint != null);
					if (chair != null && seat.Beside)
					{
						AddBesideSeat(chair, seat.X);
						continue;
					}
					if (chair != null)
					{
						AddSeat(chair.m_attachPoint, chair.m_attachAnimation);
						continue;
					}
					Plugin.Log.LogWarning("Boat: the " + Utils.GetPrefabName(gameObject) + " has no chair called " + seat.Chair + " to seat its crew on");
					continue;
				}
				Vector3 guess = transform.TransformPoint(new Vector3(seat.X, seat.Y, seat.Z));
				AddDeckSeat(DeckBelow(transform.TransformPoint(new Vector3(seat.X, seat.Y + BoatSeats.ProbeAbove, seat.Z)), out Vector3 onDeck) ? onDeck : guess);
			}
		}

		/// <summary>
		/// Lays out the seats of a ship not of the game's - its active chairs but its figurehead's, then spots along its
		/// deck - after its helm
		/// </summary>
		/// <param name="helm">Where its helm is sat at, or null</param>
		/// <param name="chairs">Its chairs</param>
		private void MakeOtherSeats(Transform helm, Chair[] chairs)
		{
			foreach (Chair chair in chairs)
			{
				if (chair.m_attachPoint != null && chair.m_attachPoint != helm && chair.gameObject.activeInHierarchy && chair.m_attachAnimation != "attach_dragon")
				{
					AddSeat(chair.m_attachPoint, chair.m_attachAnimation);
				}
			}
			BoxCollider hull = ((Ship != null) ? Ship.m_floatCollider : null);
			if (hull == null)
			{
				return;
			}
			foreach (float row in SeatRows)
			{
				foreach (float column in SeatColumns)
				{
					Vector3 local = hull.center + new Vector3(hull.size.x * column, 0f, hull.size.z * row);
					Vector3 above = hull.transform.TransformPoint(local) + Vector3.up * 5f;
					if (DeckBelow(above, out Vector3 deck) && (helm == null || Vector3.Distance(deck, helm.position) >= HelmClearance))
					{
						AddDeckSeat(deck);
					}
				}
			}
		}

		/// <summary>
		/// Adds a seat
		/// </summary>
		/// <param name="point">The point a viking sits at</param>
		/// <param name="pose">The pose it sits in there (see VikingPoses.SetShipPose)</param>
		private void AddSeat(Transform point, string pose)
		{
			seats.Add(point);
			seatPoses.Add(pose);
		}

		/// <summary>
		/// Adds a seat in line with one of the ship's chairs, moved across the ship, sat in the same way and facing the
		/// same way
		/// </summary>
		/// <param name="chair">The chair</param>
		/// <param name="x">How far across the ship from its middle the seat is, in meters, to the right</param>
		private void AddBesideSeat(Chair chair, float x)
		{
			Vector3 local = transform.InverseTransformPoint(chair.m_attachPoint.position);
			local.x = x;
			GameObject seat = new GameObject("vikingSeat");
			seat.transform.SetParent(transform, false);
			seat.transform.position = transform.TransformPoint(local);
			seat.transform.rotation = chair.m_attachPoint.rotation;
			AddSeat(seat.transform, chair.m_attachAnimation);
		}

		/// <summary>
		/// Adds a spot on the deck to sit on the boards at, facing the bow
		/// </summary>
		/// <param name="deck">The deck's surface there</param>
		private void AddDeckSeat(Vector3 deck)
		{
			GameObject seat = new GameObject("vikingSeat");
			seat.transform.SetParent(transform, false);
			seat.transform.position = deck;
			seat.transform.rotation = Quaternion.LookRotation(transform.forward);
			AddSeat(seat.transform, VikingPoses.FloorPose);
		}

		/// <summary>
		/// How much higher or lower than a seat's own deck a spot on the boat can be for a viking sitting there to be pushed
		/// onto it - more is a rail, a step or the hull's edge - in meters, and how wide and how high above the deck the room
		/// a viking sitting there takes up is, in meters
		/// </summary>
		private const float PushStep = 0.3f;
		private const float SitRoom = 0.3f;
		private const float SitRoomHeight = 0.6f;

		/// <summary>
		/// Checks whether a viking sitting on the boat's deck can be pushed onto a spot - on the same deck as its seat,
		/// with nothing of the boat's there, like the mast, its chest, its cargo or a stool
		/// </summary>
		/// <param name="local">The spot, in the boat's space</param>
		/// <param name="deckHeight">The height of the seat's deck, in the boat's space</param>
		/// <param name="height">Set to the deck's height at the spot, in the boat's space</param>
		/// <returns>True when it can</returns>
		public bool Roomy(Vector3 local, float deckHeight, out float height)
		{
			height = deckHeight;
			Vector3 above = transform.TransformPoint(new Vector3(local.x, deckHeight + BoatSeats.ProbeAbove, local.z));
			if (!DeckBelow(above, out Vector3 deck))
			{
				return(false);
			}
			height = transform.InverseTransformPoint(deck).y;
			if (Mathf.Abs(height - deckHeight) > PushStep)
			{
				return(false);
			}
			foreach (Collider collider in Physics.OverlapSphere(deck + transform.up * SitRoomHeight, SitRoom))
			{
				if (collider != null && !collider.isTrigger && collider.transform.IsChildOf(transform))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds the boat's deck below a point
		/// </summary>
		/// <param name="above">The point, above the boat</param>
		/// <param name="deck">Set to the deck's surface</param>
		/// <returns>False when the boat isn't below it</returns>
		private bool DeckBelow(Vector3 above, out Vector3 deck)
		{
			deck = Vector3.zero;
			float nearest = float.MaxValue;
			foreach (RaycastHit hit in Physics.RaycastAll(above, Vector3.down, 10f))
			{
				if (hit.collider == null || hit.collider.isTrigger || !hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest)
				{
					continue;
				}
				nearest = hit.distance;
				deck = hit.point;
			}
			return(nearest < float.MaxValue);
		}

		/// <summary>
		/// The boat's group of vikings, its key as a viking notes it, its crew's IDs, what it's doing and for how long, in
		/// seconds
		/// </summary>
		public string Group
		{
			get
			{
				return(Valid() ? nview.GetZDO().GetString(GroupKey, "") : "");
			}
		}
		public string Key
		{
			get
			{
				return(Valid() ? KeyOf(Group, nview.GetZDO().GetInt(IndexKey)) : "");
			}
		}
		public List<string> Crew
		{
			get
			{
				string crew = (Valid() ? nview.GetZDO().GetString(CrewKey, "") : "");
				return((crew.Length > 0) ? new List<string>(crew.Split(',')) : new List<string>());
			}
		}
		public Phase CurrentPhase
		{
			get
			{
				return(Valid() ? (Phase)nview.GetZDO().GetInt(PhaseKey) : Phase.Landing);
			}
		}
		public float PhaseSeconds
		{
			get
			{
				return(Valid() ? (NetTime.Now() - nview.GetZDO().GetLong(PhaseAtKey, 0L)) / (float)NetTime.Ticks(1f) : 0f);
			}
		}

		/// <summary>
		/// Where the boat lets its crew off, ashore, the index of its first sea leg and of the waypoint ashore in its
		/// vikings' road, and the waypoint of its own road it's heading for
		/// </summary>
		public Vector3 Land
		{
			get
			{
				return(Valid() ? nview.GetZDO().GetVec3(LandKey, transform.position) : transform.position);
			}
		}
		public int SeaStart
		{
			get
			{
				return(Valid() ? nview.GetZDO().GetInt(SeaStartKey) : 0);
			}
		}
		public int Ashore
		{
			get
			{
				return(Valid() ? nview.GetZDO().GetInt(AshoreKey) : 0);
			}
		}
		public int Leg
		{
			get
			{
				return(Valid() ? nview.GetZDO().GetInt(LegKey, 1) : 1);
			}
		}

		/// <summary>
		/// Checks whether the boat has passed the last waypoint of its road, making for the spot it lets its crew off at
		/// </summary>
		/// <returns>True when it has</returns>
		public bool OnLastLeg()
		{
			return(Valid() && Leg >= TravelRoad.Decode(nview.GetZDO().GetByteArray(RouteKey)).Count);
		}

		/// <summary>
		/// Checks whether the boat's road ends out at sea, with no shore past it to let its crew off on - like a quest's
		/// road that ends on the water, by the world's plan (see BoatRules.EndsAtSea). A shore under water shallow enough to
		/// wade in, or that the road swims on from, is still a shore
		/// </summary>
		/// <returns>True when it does</returns>
		public bool EndsAtSea()
		{
			if (!Valid() || WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			Vector3 land = Land;
			float depth = ZoneSystem.instance.m_waterLevel - WorldGenerator.instance.GetHeight(land.x, land.z);
			// Checked every frame with a player on board, so the way is only read when the depth leaves it open
			return(BoatRules.TooDeepToLand(depth) && BoatRules.EndsAtSea(Route(), land, depth));
		}

		/// <summary>
		/// Makes the key a viking notes the boat it's crossing in by
		/// </summary>
		/// <param name="group">The boat's group of vikings</param>
		/// <param name="index">Which of their boats it is</param>
		/// <returns>The key</returns>
		public static string KeyOf(string group, int index)
		{
			return(group + "#" + index);
		}

		/// <summary>
		/// Finds the boat a viking crosses in, among those loaded, and its seat on it
		/// </summary>
		/// <param name="group">The viking's group</param>
		/// <param name="id">The viking's ID (see VikingIdentity)</param>
		/// <param name="seat">Set to the index of its seat, the helm being 0</param>
		/// <returns>The boat, or null when none loaded has it on its crew</returns>
		public static VikingBoat FindFor(string group, string id, out int seat)
		{
			seat = -1;
			foreach (VikingBoat boat in All)
			{
				if (boat == null || boat.Group != group)
				{
					continue;
				}
				seat = boat.Crew.IndexOf(id);
				if (seat >= 0)
				{
					return(boat);
				}
			}
			return(null);
		}

		/// <summary>
		/// Lists a group's loaded boats - where each is, and its number (see KeyOf)
		/// </summary>
		/// <param name="group">The group</param>
		/// <param name="numbers">Set to each one's number</param>
		/// <returns>Where each one is, in the same order</returns>
		public static List<Vector3> OfGroup(string group, out List<int> numbers)
		{
			List<Vector3> spots = new List<Vector3>();
			numbers = new List<int>();
			foreach (VikingBoat boat in All)
			{
				if (boat != null && boat.Valid() && boat.Group == group)
				{
					spots.Add(boat.transform.position);
					numbers.Add(boat.nview.GetZDO().GetInt(IndexKey));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Gets a seat of the boat, the helm's for seat 0 - those past the boat's last seat share its last
		/// </summary>
		/// <param name="index">The seat's index</param>
		/// <returns>The point a viking sits at</returns>
		public Transform Seat(int index)
		{
			return(seats[Mathf.Clamp(index, 0, seats.Count - 1)]);
		}

		/// <summary>
		/// Gets the pose a seat of the boat is sat in (see VikingPoses.SetShipPose)
		/// </summary>
		/// <param name="index">The seat's index</param>
		/// <returns>The pose</returns>
		public string SeatPose(int index)
		{
			return(seatPoses[Mathf.Clamp(index, 0, seatPoses.Count - 1)]);
		}

		/// <summary>
		/// Counts the boat's seats
		/// </summary>
		public int SeatCount
		{
			get
			{
				return(seats.Count);
			}
		}

		/// <summary>
		/// Notes the boat's crew, helm first, on its owner
		/// </summary>
		/// <param name="crew">The crew's IDs</param>
		public void SetCrew(List<string> crew)
		{
			if (Valid())
			{
				nview.GetZDO().Set(CrewKey, string.Join(",", crew));
			}
		}

		/// <summary>
		/// Moors the boat for the vv_spawnboat command, so it never sets off, on its owner
		/// </summary>
		public void Moor()
		{
			if (Valid())
			{
				nview.GetZDO().Set(MooredKey, true);
			}
		}

		/// <summary>
		/// Checks whether the boat is moored for the vv_spawnboat command
		/// </summary>
		/// <returns>True when it is</returns>
		public bool Moored()
		{
			return(Valid() && nview.GetZDO().GetBool(MooredKey));
		}

		/// <summary>
		/// Finds where a viking in the water climbs aboard - the ladder nearest it, or the boat's middle
		/// </summary>
		/// <param name="from">Where the viking is</param>
		/// <returns>The point</returns>
		public Vector3 Ladder(Vector3 from)
		{
			Vector3 best = transform.position;
			float nearest = float.MaxValue;
			foreach (Ladder ladder in ladders)
			{
				if (ladder != null && Vector3.Distance(ladder.transform.position, from) < nearest)
				{
					nearest = Vector3.Distance(ladder.transform.position, from);
					best = ladder.transform.position;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the boat sails on its own - setting off, under way, with no player needed on board
		/// </summary>
		/// <returns>True when it does</returns>
		public bool Sails()
		{
			return(CurrentPhase == Phase.Sailing && Time.time >= settleUntil);
		}

		/// <summary>
		/// How often the boat looks again at whether anyone on board is under Moder's power, in seconds
		/// </summary>
		private const float ModerCheckInterval = 1f;

		/// <summary>
		/// Whether anyone on board was under Moder's power when the boat last looked, and when it looks next, in Time.time
		/// seconds
		/// </summary>
		private bool moderWind;
		private float nextModerCheck;

		/// <summary>
		/// Checks whether anyone on board is under Moder's power, turning the wind to blow from behind the boat - one of
		/// its crew sitting on board, on any client, or a player on it, the way the game tells for a player's ship (see
		/// Ship.IsWindControllActive) - looking again every ModerCheckInterval seconds
		/// </summary>
		/// <returns>True when someone is</returns>
		public bool ModerWind()
		{
			if (Time.time < nextModerCheck)
			{
				return(moderWind);
			}
			nextModerCheck = Time.time + ModerCheckInterval;
			moderWind = (Ship != null && Ship.IsWindControllActive());
			string key = Key;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (moderWind)
				{
					break;
				}
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				moderWind = (zdo != null && !character.IsDead() && zdo.GetString(BoatKey, "") == key && BoardOf(zdo) == Crossing.Aboard && VikingPowers.Under(character, VikingPowers.Moder));
			}
			return(moderWind);
		}

		/// <summary>
		/// Checks whether the boat is sailing into a wind that Moder's power would turn for it (see BoatRules.ModerHelps)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool WindAgainst()
		{
			return(EnvMan.instance != null && BoatRules.ModerHelps(Vector3.Dot(EnvMan.instance.GetWindDir(), -transform.forward)));
		}

		/// <summary>
		/// Checks whether the boat's view is there
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Valid()
		{
			return(nview != null && nview.IsValid());
		}

		/// <summary>
		/// Moves the boat on to what it does next, on its owner
		/// </summary>
		/// <param name="phase">What it does next</param>
		private void SetPhase(Phase phase)
		{
			nview.GetZDO().Set(PhaseKey, (int)phase);
			nview.GetZDO().Set(PhaseAtKey, NetTime.Now());
			Plugin.Log.LogInfo("Boat: the " + Utils.GetPrefabName(gameObject) + " of " + Key + " at " + Coords.Of(transform.position) + " is now " + phase.ToString().ToLowerInvariant() + ", with " + CrewAboard() + " of its " + Crew.Count + " crew on board");
			TestLog.Count("Boats", phase.ToString().ToLowerInvariant());
		}

		/// <summary>
		/// Sails the boat on the client that owns it - waiting for its crew and any player near, steering along its road,
		/// and letting its crew off and breaking up at the far shore - and on every client, drops this once the boat is a
		/// ship like any other, and keeps this game's player off it on its way to the Ashlands (see TurnAway)
		/// </summary>
		private void Update()
		{
			if (Valid() && nview.GetZDO().GetString(GroupKey, "").Length == 0)
			{
				Destroy(this);
				return;
			}
			TurnAway();
			if (!Valid() || !nview.IsOwner() || Ship == null || (Game.instance != null && Game.instance.IsShuttingDown()))
			{
				return;
			}
			if (Moored())
			{
				Hold();
				return;
			}
			float dt = Time.deltaTime;
			switch (CurrentPhase)
			{
				case Phase.Boarding:
					Hold();
					WelcomeRiders();
					// A quest's boat waits for all the quest's vikings, and sets off without asking a player along, since
					// its crew is soon gone from the world (see UpdateQuestOutbound)
					if (OnQuest())
					{
						UpdateQuestLaunch();
					}
					else if (CrewAboard() >= Crew.Count || PhaseSeconds > BoardTime + 10f)
					{
						nextAsk = 0f;
						SetPhase(Phase.Waiting);
					}
					break;
				case Phase.Waiting:
					Hold();
					UpdateWaiting();
					break;
				case Phase.Sailing:
					UpdateSailing(dt);
					break;
				case Phase.Landing:
					Hold();
					UpdateLanding();
					break;
			}
		}

		/// <summary>
		/// Keeps the boat where it is - sail down and rudder straight
		/// </summary>
		private void Hold()
		{
			Ship.m_speed = Ship.Speed.Stop;
			Ship.m_rudderValue = Mathf.MoveTowards(Ship.m_rudderValue, 0f, Time.deltaTime);
		}

		/// <summary>
		/// Waits for a player near the boat to come aboard - asking them after AskAfter seconds and again every AskEvery
		/// seconds, and setting off DepartAfter seconds after the crew got on, or SwimmerWait for a player swimming out to
		/// it, with the one at the helm calling out a farewell to whoever it leaves behind - or once no player near is
		/// still off it, BoardedDelay seconds after that with a player on board, and at once with none, or on its way to
		/// the Ashlands, where it takes no player
		/// </summary>
		private void UpdateWaiting()
		{
			Player waiting = (OffLimits ? null : PlayerAshore());
			if (waiting == null)
			{
				if (Ship.m_players.Count > 0)
				{
					boardedSince = ((boardedSince < 0f) ? Time.time : boardedSince);
					if (Time.time - boardedSince < BoardedDelay)
					{
						return;
					}
				}
				boardedSince = -1f;
				SetPhase(Phase.Sailing);
				return;
			}
			boardedSince = -1f;
			Character helm = CrewMember(0);
			if (PhaseSeconds >= (waiting.IsSwimming() ? SwimmerWait : DepartAfter))
			{
				if (helm != null)
				{
					VikingSpeech.SayFirst(helm, VikingRoadSpeech.SailAway(waiting.GetPlayerName()), VikingSpeech.CallTime, VikingSpeech.CallCull);
				}
				Plugin.Log.LogInfo("Boat: " + Key + " sails without " + waiting.GetPlayerName() + ", " + (waiting.IsSwimming() ? "still swimming" : "still ashore") + " " + Vector3.Distance(waiting.transform.position, transform.position).ToString("F0") + "m away");
				TestLog.Count("Boats", "sailed without a player");
				SetPhase(Phase.Sailing);
				return;
			}
			if (PhaseSeconds >= AskAfter && Time.time >= nextAsk)
			{
				nextAsk = Time.time + AskEvery;
				if (helm != null)
				{
					VikingSpeech.Say(helm, VikingRoadSpeech.Coming(waiting.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
			}
		}

		/// <summary>
		/// Finds a player near the boat who isn't on it - one swimming out to it first, since the boat waits longer for
		/// them (see UpdateWaiting). One on board another ship has gone their own way, so isn't waited for
		/// </summary>
		/// <returns>The player, or null when there's none</returns>
		private Player PlayerAshore()
		{
			Player found = null;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null || player.IsDead() || Vector3.Distance(player.transform.position, transform.position) > PlayerReach || Ship.IsPlayerInBoat(player) || OnOtherShip(player))
				{
					continue;
				}
				if (player.IsSwimming())
				{
					return(player);
				}
				found = (found ?? player);
			}
			return(found);
		}

		/// <summary>
		/// Checks whether a player is on board a ship other than this boat - by each ship's own count of the players on
		/// it, which goes for every player loaded on this client, not only the local one
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>True when they are</returns>
		private bool OnOtherShip(Player player)
		{
			return(Ships().Exists((Ship other) => other != Ship && other.IsPlayerInBoat(player)));
		}

		/// <summary>
		/// Steers the boat along its road, a waypoint at a time, then into its berth when it has one at its village's dock
		/// (see DockIn), or for the spot ashore - backing off when it's stuck, giving up its berth when it stays stuck,
		/// and letting its crew off once it's there, or once it has been stuck StuckLimit times, or has had no crew on
		/// board for CrewlessTime seconds. While someone who was on it is overboard, it comes about for them instead (see
		/// ComeAbout), and sails on once they're back on board, ashore or dead
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void UpdateSailing(float dt)
		{
			if (Time.time < settleUntil)
			{
				Hold();
				Rigidbody body = Ship.m_body;
				if (body != null)
				{
					body.linearVelocity = Vector3.zero;
					body.angularVelocity = Vector3.zero;
				}
				return;
			}
			// A player put off a boat on its way to the Ashlands isn't overboard (see TurnAway)
			bool takesRiders = !OffLimits;
			foreach (Player player in Ship.m_players)
			{
				if (player != null && takesRiders)
				{
					riders.Add(player.GetZDOID());
				}
			}
			LogSerpents();
			// Players getting off a Sailing ship where it lets them off aren't overboard
			if (Sailing != null && Sailing.LettingOff)
			{
				ForgetRidersOff();
			}
			Character overboard = FindOverboard();
			if (overboard != null)
			{
				crewlessSince = -1f;
				if (InLane())
				{
					HoldInLane(dt);
					return;
				}
				ComeAbout(dt, overboard);
				return;
			}
			if (UpdateQuestOutbound())
			{
				return;
			}
			BringRidersBack();
			WelcomeRiders();
			// A Sailing ship can steer itself in place of its way (see SailingShip.Steer)
			if (Sailing != null && Sailing.Steer(dt))
			{
				crewlessSince = -1f;
				return;
			}
			if (CrewAboard() == 0)
			{
				crewlessSince = ((crewlessSince < 0f) ? Time.time : crewlessSince);
				if (Time.time - crewlessSince > CrewlessTime)
				{
					// A Sailing ship with nobody left to sail it goes as it came (see SailingShip.Crewless)
					if (Sailing != null)
					{
						Sailing.Crewless();
						return;
					}
					SetPhase(Phase.Landing);
					return;
				}
			}
			else
			{
				crewlessSince = -1f;
			}
			// Between its berth in a harbor and open water, its crew works it along its way there
			if (UpdateLane(dt))
			{
				return;
			}
			TravelRoad route = TravelRoad.Decode(nview.GetZDO().GetByteArray(RouteKey));
			int leg = Leg;
			Vector3 target = ((leg < route.Count) ? route.Points[leg] : Land);
			if (PushOff(dt, target))
			{
				return;
			}
			float distance = Utils.DistanceXZ(transform.position, target);
			// The road of a boat with a berth ends where it turns to back in to it, or in a harbor where its way in starts
			if (leg == route.Count - 1 && Berth(out Vector3 berth) && (distance < BoatRules.ComeInReach || BoatRules.DockGuided(transform.position, berth, target)))
			{
				HarborSail harborWay = HarborWay();
				if (harborWay != null)
				{
					ComeInToHarbor(dt, harborWay, target);
					return;
				}
				DockIn(dt, berth, target);
				return;
			}
			if (leg < route.Count && distance < WaypointReach)
			{
				nview.GetZDO().Set(LegKey, leg + 1);
				stuckDistance = float.MaxValue;
				return;
			}
			// A Sailing ship's way ends past the edge of the world, which it goes over rather than landing
			if (BoatRules.ComingIn(leg >= route.Count, distance) && Sailing == null)
			{
				if (ComeIn(dt, distance, target))
				{
					DecideKept();
					LandHo();
					SetPhase(Phase.Landing);
				}
				return;
			}
			UpdateTalk();
			if (Time.time >= stuckLookAt)
			{
				stuckLookAt = Time.time + StuckCheck;
				if (distance > stuckDistance - StuckGain)
				{
					stuckTimes++;
					backUntil = Time.time + BackTime;
					// A Sailing ship stuck on its way makes for the next point of it, out at sea, rather than letting its
					// crew off
					if (stuckTimes >= StuckLimit && Sailing != null && leg < route.Count)
					{
						Plugin.Log.LogInfo("Boat: Sailing ship " + Key + " is stuck at " + Coords.Of(transform.position) + ", and makes for the next point of its way");
						nview.GetZDO().Set(LegKey, leg + 1);
						stuckTimes = 0;
						stuckDistance = float.MaxValue;
						return;
					}
					if (stuckTimes >= StuckLimit && OnQuest() && !Homeward() && BoatRules.TurnsBack(Utils.DistanceXZ(transform.position, Launch)))
					{
						TurnBack(target);
						return;
					}
					if (stuckTimes >= StuckLimit && Berth(out Vector3 _))
					{
						GiveUpBerth("it's stuck on its way there");
						return;
					}
					if (stuckTimes >= StuckLimit)
					{
						Plugin.Log.LogInfo("Boat: " + Key + " is stuck at " + Coords.Of(transform.position) + ", and lets its crew off there");
						SetPhase(Phase.Landing);
						return;
					}
				}
				stuckDistance = distance;
			}
			if (Time.time < backUntil)
			{
				Ship.m_speed = Ship.Speed.Back;
				float back = -BoatRules.Rudder(transform.forward, target - transform.position);
				Ship.m_rudderValue = Mathf.MoveTowards(Ship.m_rudderValue, back, Ship.m_rudderSpeed * dt * 2f);
				return;
			}
			// A Sailing ship passing a player on a leviathan slows a little as it goes by them
			bool slow = ((leg >= route.Count && distance < SlowReach) || (Sailing != null && Sailing.PassingLeviathan));
			Helm(dt, target, (slow ? Ship.Speed.Half : Ship.Speed.Full));
		}

		/// <summary>
		/// Has the crew of a quest's boat lying at the shore back it off to where it has room to turn, then turn it toward
		/// the first point of its road, before it sails (see PushOffKey and BoatRules.PushOffSpot). They stop once it's
		/// turned, BoatRules.PushOffMost seconds after it set off, or when a player steers it, and it sails from where it is
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="target">The point it makes for</param>
		/// <returns>False when they don't, or are done</returns>
		private bool PushOff(float dt, Vector3 target)
		{
			ZDO zdo = nview.GetZDO();
			Vector3 spot = zdo.GetVec3(PushOffKey, Vector3.zero);
			// Only a boat setting out is pushed off, never one sailing home or to its berth
			if (spot == Vector3.zero || !OnQuest() || Homeward() || TurnedBack())
			{
				return(false);
			}
			bool steered = (Ship.m_shipControlls != null && Ship.m_shipControlls.HaveValidUser());
			// Timed from when it set off, which is kept on the boat, so it ends on time whoever owns it and after a reload
			bool late = (PhaseSeconds >= BoatRules.PushOffMost);
			bool turned = false;
			if (!steered && !late)
			{
				Vector3 facing = (offShore ? target - spot : transform.forward);
				bool there = BoatRules.HarborStep(transform.position, transform.forward, spot, facing, out Vector3 velocity, out float turn);
				turned = (there && offShore);
				offShore = (offShore || there);
				if (!turned)
				{
					ForgetStuck();
					Glide(dt, velocity, turn);
					return(true);
				}
			}
			zdo.Set(PushOffKey, Vector3.zero);
			ForgetStuck();
			TestLog.Count("Boats", (turned ? "pushed off and turned out to sea" : "gave up on pushing off"));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " " + (turned ? "is pushed off the shore and turned out to sea" : "sails without being " + (offShore ? "turned out to sea" : "pushed off to " + Coords.Of(spot)) + ", as " + (steered ? "a player steers it" : "its crew took too long")) + " after " + PhaseSeconds.ToString("F0") + "s, making for " + Coords.Of(target));
			}
			offShore = false;
			return(false);
		}

		/// <summary>
		/// How long a Sailing ship boxed in by what's in its way backs off, in seconds (see SailingShip.Avoid)
		/// </summary>
		private const float AvoidBackTime = 3f;

		/// <summary>
		/// Until when a Sailing ship boxed in by what's in its way backs off, in Time.time seconds
		/// </summary>
		private float avoidBackUntil;

		/// <summary>
		/// Sets the sail and turns the rudder toward a point - a Sailing ship steering around what's in its way on the
		/// water (see SailingShip.Avoid), taking in sail to Slow with it close ahead and backing off for AvoidBackTime
		/// seconds when it's boxed in
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="target">The point</param>
		/// <param name="speed">The sail</param>
		private void Helm(float dt, Vector3 target, Ship.Speed speed)
		{
			if (Sailing != null && speed > Ship.Speed.Back)
			{
				target = Sailing.Avoid(target, out bool close, out bool boxed);
				if (boxed)
				{
					avoidBackUntil = Mathf.Max(avoidBackUntil, Time.time + AvoidBackTime);
				}
				if (close && speed > Ship.Speed.Slow)
				{
					speed = Ship.Speed.Slow;
				}
			}
			float rudder = BoatRules.Rudder(transform.forward, target - transform.position);
			if (Time.time < avoidBackUntil)
			{
				speed = Ship.Speed.Back;
				rudder = -rudder;
			}
			Ship.m_speed = speed;
			Ship.m_rudderValue = Mathf.MoveTowards(Ship.m_rudderValue, rudder, Ship.m_rudderSpeed * dt * 2f);
		}

		/// <summary>
		/// Finds the nearest person overboard the boat comes about for - one of its crew getting back on (see
		/// VillageLife.SwimBack), or a player who stood on it while it sailed and is swimming now - while they're alive
		/// and for up to RescueMost seconds each. A player out of the water, ashore or back on board, is no longer
		/// overboard, and one who died or left is forgotten
		/// </summary>
		/// <returns>The person, or null when no one is overboard</returns>
		private Character FindOverboard()
		{
			Character nearest = null;
			float best = float.MaxValue;
			overboardNow.Clear();
			string key = Key;
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && BoardOf(zdo) == Crossing.Overboard && zdo.GetString(BoatKey, "") == key)
				{
					Consider(character, ref nearest, ref best);
				}
			}
			List<ZDOID> gone = new List<ZDOID>();
			foreach (ZDOID id in riders)
			{
				Player player = Player.GetAllPlayers().Find((Player found) => found != null && found.GetZDOID() == id);
				if (player == null || player.IsDead())
				{
					gone.Add(id);
					continue;
				}
				if (!Ship.IsPlayerInBoat(player) && player.IsSwimming())
				{
					Consider(player, ref nearest, ref best);
				}
				else if (!Ship.IsPlayerInBoat(player))
				{
					// Ashore, or wherever else they went, they've left the boat
					gone.Add(id);
				}
			}
			foreach (ZDOID id in gone)
			{
				riders.Remove(id);
			}
			// One back on board, ashore or dead is no longer come about for, and is come back for if they go over again
			List<ZDOID> done = new List<ZDOID>();
			foreach (ZDOID id in rescues.Keys)
			{
				if (!overboardNow.Contains(id))
				{
					done.Add(id);
				}
			}
			foreach (ZDOID id in done)
			{
				rescues.Remove(id);
			}
			return(nearest);
		}

		/// <summary>
		/// Everyone FindOverboard found overboard on its last look, whether or not the boat still comes about for them
		/// </summary>
		private readonly HashSet<ZDOID> overboardNow = new HashSet<ZDOID>();

		/// <summary>
		/// Takes someone overboard as the one the boat comes about for when they're the nearest so far and it hasn't given
		/// up on them
		/// </summary>
		/// <param name="who">Who's overboard</param>
		/// <param name="nearest">The nearest so far, changed to them when they're nearer</param>
		/// <param name="best">How far the nearest is, in meters, changed along with it</param>
		private void Consider(Character who, ref Character nearest, ref float best)
		{
			ZDOID id = who.GetZDOID();
			overboardNow.Add(id);
			if (rescues.TryGetValue(id, out float since) && Time.time - since > RescueMost)
			{
				if (since >= 0f)
				{
					// Noted as given up on, so it's said once
					rescues[id] = float.NegativeInfinity;
					Plugin.Log.LogInfo("Boat: " + Key + " gives up coming about for " + TestLog.Name(who) + " after " + RescueMost.ToString("F0") + "s, and sails on");
					TestLog.Count("Boats", "gave up on someone overboard");
				}
				return;
			}
			float distance = Utils.DistanceXZ(transform.position, who.transform.position);
			if (distance < best)
			{
				best = distance;
				nearest = who;
			}
		}

		/// <summary>
		/// Comes about for someone overboard - the viking at the helm calling out their name the first time, the boat
		/// turning toward them at half sail, slowing as it closes in and stopping beside them (see BoatRules.RescueSpeed),
		/// so they can swim to its ladder - without counting any of it as being stuck. It gives up on them after
		/// RescueMost seconds (see Consider)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="who">Who's overboard</param>
		private void ComeAbout(float dt, Character who)
		{
			ZDOID id = who.GetZDOID();
			if (!rescues.ContainsKey(id))
			{
				rescues[id] = Time.time;
				string name = ((who is Player player) ? player.GetPlayerName() : VikingNames.Get(who));
				Character caller = SpeakerAboard();
				if (caller != null)
				{
					VikingSpeech.SayFirst(caller, VikingRoadSpeech.Overboard(name), VikingSpeech.CallTime, VikingSpeech.CallCull);
				}
				Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " comes about for " + TestLog.Name(who) + ", overboard " + Utils.DistanceXZ(transform.position, who.transform.position).ToString("F0") + "m away");
				TestLog.Count("Boats", "came about for someone overboard");
			}
			// Coming about isn't being stuck, so the road and coming in to shore pick up afresh after
			stuckLookAt = Time.time + StuckCheck;
			stuckDistance = float.MaxValue;
			backUntil = 0f;
			beachBest = float.MaxValue;
			beachSince = -1f;
			dockSince = -1f;
			float distance = Utils.DistanceXZ(transform.position, who.transform.position);
			Ship.Speed speed = BoatRules.RescueSpeed(distance);
			if (speed == Ship.Speed.Stop)
			{
				Hold();
				return;
			}
			Helm(dt, who.transform.position, speed);
		}

		/// <summary>
		/// How long a quest's boat out at sea holds still with nobody left on it before it's gone with the quest, in
		/// seconds
		/// </summary>
		private const float QuestGoneWait = 3f;

		/// <summary>
		/// The players the one at the helm of a quest's boat setting out has welcomed aboard (see WelcomeRiders)
		/// </summary>
		private readonly HashSet<ZDOID> welcomed = new HashSet<ZDOID>();

		/// <summary>
		/// Has the one at the helm of a quest's boat setting out welcome each player who comes aboard, once, telling them
		/// they'll be put ashore on the far side - with a player on board, its crew rides the boat there rather than being
		/// gone at sea (see VillageLife.SailedAway). A boat whose road ends at sea puts nobody ashore, so it says nothing,
		/// nor does one turned back for the shore it set sail from, or one on its way to the Ashlands, which takes no player
		/// </summary>
		private void WelcomeRiders()
		{
			if (!OnQuest() || Homeward() || TurnedBack() || Ship.m_players.Count == 0 || EndsAtSea() || OffLimits)
			{
				return;
			}
			Character helm = SpeakerAboard();
			if (helm == null)
			{
				return;
			}
			foreach (Player player in Ship.m_players)
			{
				if (player != null && welcomed.Add(player.GetZDOID()))
				{
					VikingSpeech.Say(helm, QuestSpeech.RideAlong(player.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					Plugin.Log.LogInfo("Boat: " + player.GetPlayerName() + " came aboard " + Key + ", setting out on a quest, and rides along to the far shore");
					TestLog.Count("Boats", "players riding along on a quest");
					return;
				}
			}
		}

		/// <summary>
		/// Looks after a quest's boat setting out once nobody of its crew is on it - out at sea, QuestGoneOut from the shore
		/// or farther, its crew gone from the world with the quest (see VillageLife.SailOffOnQuest), it's gone too, or left
		/// as a ship like any other when a player is still on it, as when its road ends at sea, and at the shore, its crew
		/// never having got on, the village's own is left as it was and a new one broken up, after CrewlessTime seconds.
		/// With a player riding along, its crew stays on board to the far shore, lets itself off and breaks it up there as
		/// vikings on the road do (see UpdateLanding)
		/// </summary>
		/// <returns>True when it's crewless, so it holds still</returns>
		private bool UpdateQuestOutbound()
		{
			if (!OnQuest() || Homeward())
			{
				return(false);
			}
			if (CrewAboard() > 0)
			{
				crewlessSince = -1f;
				return(false);
			}
			crewlessSince = ((crewlessSince < 0f) ? Time.time : crewlessSince);
			float crewless = Time.time - crewlessSince;
			Hold();
			bool outAtSea = (Utils.DistanceXZ(transform.position, Launch) >= QuestGoneOut);
			if (outAtSea && crewless >= QuestGoneWait)
			{
				if (Ship.m_players.Count > 0)
				{
					LeaveBehind();
				}
				else
				{
					Vanish();
				}
			}
			else if (!outAtSea && crewless >= CrewlessTime)
			{
				if (VillageOwned())
				{
					LeaveBehind();
				}
				else
				{
					Break();
				}
			}
			return(true);
		}

		/// <summary>
		/// How often the boat logs the sea serpents near it in debug mode or a test run, in seconds, and how near they have
		/// to be, in meters (see LogSerpents)
		/// </summary>
		private const float SerpentLogInterval = 5f;
		private const float SerpentLogReach = 80f;

		/// <summary>
		/// When the boat next logs the sea serpents near it
		/// </summary>
		private float nextSerpentLog;

		/// <summary>
		/// Logs, in debug mode or a test run, every SerpentLogInterval seconds, each sea serpent within SerpentLogReach of
		/// the boat - whether this client runs its AI, what it's after and whether it's alerted, and for each of the boat's
		/// crew in the water, whether it takes them for an enemy and can sense them - to tell why a serpent leaves a viking
		/// overboard alone
		/// </summary>
		private void LogSerpents()
		{
			if ((!TestLog.On && !Player.m_debugMode) || Time.time < nextSerpentLog)
			{
				return;
			}
			nextSerpentLog = Time.time + SerpentLogInterval;
			string key = Key;
			List<Character> swimming = Character.GetAllCharacters().FindAll((Character character) =>
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				return(zdo != null && !character.IsDead() && BoardOf(zdo) == Crossing.Overboard && zdo.GetString(BoatKey, "") == key);
			});
			foreach (Character serpent in Character.GetAllCharacters())
			{
				if (serpent == null || serpent.IsDead() || !VikingNewsLines.Serpents.Contains(Utils.GetPrefabName(serpent.gameObject)) || Vector3.Distance(serpent.transform.position, transform.position) > SerpentLogReach)
				{
					continue;
				}
				MonsterAI ai = serpent.GetBaseAI() as MonsterAI;
				Character target = ((ai != null) ? ai.GetTargetCreature() : null);
				string line = "Boat: a serpent " + Vector3.Distance(serpent.transform.position, transform.position).ToString("F0") + "m from " + key + ", its AI run " + (serpent.m_nview.IsOwner() ? "here" : "elsewhere") + ", after " + ((target != null) ? TestLog.Name(target) + " " + Vector3.Distance(target.transform.position, serpent.transform.position).ToString("F0") + "m off" : "nothing") + ((ai != null && ai.IsAlerted()) ? ", alerted" : ", not alerted");
				foreach (Character crew in swimming)
				{
					line += "; overboard " + TestLog.Name(crew) + " " + Vector3.Distance(crew.transform.position, serpent.transform.position).ToString("F0") + "m off, " + (BaseAI.IsEnemy(serpent, crew) ? "an enemy" : "not an enemy") + ", " + ((ai != null && ai.CanSenseTarget(crew)) ? "sensed" : "not sensed") + (crew.IsSwimming() ? ", swimming" : "");
				}
				Plugin.Log.LogInfo(line);
			}
		}

		/// <summary>
		/// Takes a quest's boat out of the world, gone with its crew - noted on the quest, so it comes back with them (see
		/// QuestRecord.Boats)
		/// </summary>
		private void Vanish()
		{
			Plugin.Log.LogInfo("Boat: " + Key + " sailed away with its quest at " + Coords.Of(transform.position));
			TestLog.Count("Boats", "sailed away on a quest");
			nview.Destroy();
		}

		/// <summary>
		/// Brings the boat in to the far shore from within BoatRules.ComeInReach of the spot ashore, slowing as it nears it
		/// (see BoatRules.ComeInSpeed), so its crew has as little as it can to swim - until it's near the spot, the water
		/// ahead of its bow is about to run it aground, or it's no longer getting nearer (see BoatRules.Beached)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="distance">How far the spot ashore is, in meters</param>
		/// <param name="land">The spot ashore</param>
		/// <returns>True once it has come as near as it can, and holds there</returns>
		private bool ComeIn(float dt, float distance, Vector3 land)
		{
			if (distance < beachBest - 1f || beachSince < 0f)
			{
				beachBest = distance;
				beachSince = Time.time;
			}
			if (BoatRules.Beached(distance, DepthAhead(), Time.time - beachSince))
			{
				Hold();
				beachBest = float.MaxValue;
				beachSince = -1f;
				return(true);
			}
			UpdateTalk();
			float rudder = BoatRules.Rudder(transform.forward, land - transform.position);
			Ship.m_speed = BoatRules.ComeInSpeed(distance);
			Ship.m_rudderValue = Mathf.MoveTowards(Ship.m_rudderValue, rudder, Ship.m_rudderSpeed * dt * 2f);
			return(false);
		}

		/// <summary>
		/// Gets the berth at its village's dock the boat sails home to (see BerthKey)
		/// </summary>
		/// <param name="berth">Set to where its middle goes in it, on the water</param>
		/// <returns>False when it has none</returns>
		public bool Berth(out Vector3 berth)
		{
			berth = (Valid() ? nview.GetZDO().GetVec3(BerthKey, Vector3.zero) : Vector3.zero);
			return(berth != Vector3.zero);
		}

		/// <summary>
		/// Gives a boat just built a berth at its village's dock to sail home to, its road ending where it turns to back in
		/// to it (see BerthKey)
		/// </summary>
		/// <param name="berth">Where its middle goes in it, on the water</param>
		public void SetBerth(Vector3 berth)
		{
			if (Valid())
			{
				nview.GetZDO().Set(BerthKey, berth);
			}
		}

		/// <summary>
		/// Brings the boat in to its berth - slowing as it nears where it turns, then its crew turning it around there and
		/// backing it in beside the dock (see BoatRules.DockStep), and letting them off once it lies there. It waits its
		/// turn while another boat nearer its berth is coming in to the same dock, and gives its berth up when another ship
		/// lies in it or it isn't in it after DockMost seconds
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="berth">Where the boat's middle goes in its berth</param>
		/// <param name="turnAt">Where it turns to back in</param>
		private void DockIn(float dt, Vector3 berth, Vector3 turnAt)
		{
			dockSince = ((dockSince < 0f) ? Time.time : dockSince);
			ForgetStuck();
			if (VillageDocks.ShipNear(berth, Ship))
			{
				GiveUpBerth("another ship lies in it");
				return;
			}
			if (Time.time - dockSince > DockMost)
			{
				GiveUpBerth("it couldn't get into it in " + DockMost.ToString("F0") + "s");
				return;
			}
			UpdateTalk();
			if (WaitsToDock(berth))
			{
				Hold();
				Brake(dt, 0f);
				return;
			}
			if (!BoatRules.DockGuided(transform.position, berth, turnAt))
			{
				float distance = Utils.DistanceXZ(transform.position, turnAt);
				Helm(dt, turnAt, BoatRules.ComeInSpeed(distance));
				Brake(dt, BoatRules.DockApproachSpeed(distance));
				return;
			}
			if (BoatRules.DockStep(transform.position, transform.forward, berth, turnAt, out Vector3 velocity, out float turn))
			{
				Hold();
				LandHo();
				Plugin.Log.LogInfo("Boat: " + Key + " moored at its village's dock at " + Coords.Of(transform.position));
				TestLog.Count("Boats", "moored at the dock");
				SetPhase(Phase.Landing);
				return;
			}
			Glide(dt, velocity, turn);
		}

		/// <summary>
		/// Checks whether the boat waits for another to get into its berth at the same dock first - one still sailing that's
		/// nearer its berth than this one is
		/// </summary>
		/// <param name="berth">This boat's berth</param>
		/// <returns>True when it waits</returns>
		private bool WaitsToDock(Vector3 berth)
		{
			float distance = Utils.DistanceXZ(transform.position, berth);
			return(All.Exists((VikingBoat other) => other != null && other != this && other.CurrentPhase == Phase.Sailing && other.Berth(out Vector3 theirs) && Utils.DistanceXZ(theirs, berth) <= SameDockReach && Utils.DistanceXZ(other.transform.position, theirs) < distance));
		}

		/// <summary>
		/// Moves the boat the way its crew works it into its berth, sail down, leaving how it rises, falls and rolls on the
		/// waves alone
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="velocity">How fast it goes and which way, flat, in meters a second</param>
		/// <param name="turn">How fast it turns, in degrees a second, to the right above 0</param>
		private void Glide(float dt, Vector3 velocity, float turn)
		{
			Hold();
			float ahead = Vector3.Dot(velocity, transform.forward);
			if (Mathf.Abs(ahead) > BoatRules.DockBackSpeed / 2f)
			{
				Ship.m_speed = ((ahead > 0f) ? Ship.Speed.Slow : Ship.Speed.Back);
			}
			Push(Ship, dt, velocity, turn);
		}

		/// <summary>
		/// Brings a ship's own speed and turning toward those given, a little at a time, leaving how it rises, falls and
		/// rolls on the waves alone
		/// </summary>
		/// <param name="ship">The ship, owned by this client</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="velocity">How fast it goes and which way, flat, in meters a second</param>
		/// <param name="turn">How fast it turns, in degrees a second, to the right above 0</param>
		internal static void Push(Ship ship, float dt, Vector3 velocity, float turn)
		{
			Rigidbody body = ship.m_body;
			if (body == null)
			{
				return;
			}
			Vector3 now = body.linearVelocity;
			Vector3 flat = Vector3.MoveTowards(new Vector3(now.x, 0f, now.z), velocity, BrakeRate * dt);
			body.linearVelocity = new Vector3(flat.x, now.y, flat.z);
			Vector3 spin = body.angularVelocity;
			body.angularVelocity = new Vector3(spin.x, Mathf.MoveTowards(spin.y, turn * Mathf.Deg2Rad, DockTurnGain * dt), spin.z);
		}

		/// <summary>
		/// Gives up on the boat's berth, so it makes for the shore beside the dock and lands there as it would on any shore
		/// </summary>
		/// <param name="why">Why, for the log</param>
		private void GiveUpBerth(string why)
		{
			Plugin.Log.LogInfo("Boat: " + Key + " at " + Coords.Of(transform.position) + " gives up its berth at the dock, as " + why + ", and lands beside it");
			TestLog.Count("Boats", "gave up on the dock");
			ZDO zdo = nview.GetZDO();
			zdo.Set(BerthKey, Vector3.zero);
			zdo.Set(LegKey, Route().Count);
			ForgetStuck();
		}

		/// <summary>
		/// Finds how deep the water is just ahead of the boat's bow, by the ground's height there
		/// </summary>
		/// <returns>The depth, in meters, less than 0 over dry ground</returns>
		private float DepthAhead()
		{
			if (ZoneSystem.instance == null)
			{
				return(float.MaxValue);
			}
			BoxCollider hull = Ship.m_floatCollider;
			float half = ((hull != null) ? hull.size.z * hull.transform.lossyScale.z / 2f : 3f);
			Vector3 bow = transform.position + transform.forward * (half + 1f);
			return(ZoneSystem.instance.m_waterLevel - ZoneSystem.instance.GetGroundHeight(bow));
		}

		/// <summary>
		/// Has the crew talk as the boat sails - looking at what's around it every TalkLookInterval seconds (see
		/// BoatTalk.Pick), calling out something new to worry about or marvel at as soon as it's seen, and otherwise
		/// making small talk about it every TalkMin to TalkMax seconds, never two lines within TalkGap of each other
		/// </summary>
		private void UpdateTalk()
		{
			if (Time.time < nextTalkLook)
			{
				return;
			}
			nextTalkLook = Time.time + TalkLookInterval;
			if (nextTalk < 0f)
			{
				nextTalk = Time.time + Random.Range(BoatTalk.TalkMin, BoatTalk.TalkMax) / 2f;
			}
			Character speaker = TalkerAboard();
			if (speaker == null)
			{
				return;
			}
			BoatTalk.Topic topic = BoatTalk.Pick(FlyersAfterUs(speaker), SerpentAfterUs(), VikingNewsWatch.LeviathanInSight(transform.position, LeviathanSight), VikingWeather.Storming(), EnvMan.IsWet(), EnvMan.IsFreezing(), VikingWeather.Foggy(), EnvMan.IsNight());
			bool callOut = BoatTalk.CallsOut(topic, seenTopic);
			seenTopic = topic;
			if (Time.time - lastTalkAt < BoatTalk.TalkGap || (!callOut && Time.time < nextTalk))
			{
				return;
			}
			lastTalkAt = Time.time;
			lastSpeaker = speaker;
			nextTalk = Time.time + Random.Range(BoatTalk.TalkMin, BoatTalk.TalkMax);
			VikingSpeech.Say(speaker, VikingRoadSpeech.Sailing(topic), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			TestLog.Count("Boats", "lines said at sea about " + topic.ToString().ToLowerInvariant());
		}

		/// <summary>
		/// Has one of the crew on board call out the far shore as the boat reaches it, with the name of the village
		/// they're going to
		/// </summary>
		private void LandHo()
		{
			Character speaker = TalkerAboard();
			if (speaker == null)
			{
				return;
			}
			VikingSpeech.SayFirst(speaker, VikingRoadSpeech.LandHo(VillageTravel.DestinationName(speaker.m_nview.GetZDO())), VikingSpeech.CallTime, VikingSpeech.CallCull);
		}

		/// <summary>
		/// Picks one of the crew sitting on board and loaded on this client to say something - at random, and not the one
		/// who spoke last while another is there to
		/// </summary>
		/// <returns>The viking, or null when none is</returns>
		private Character TalkerAboard()
		{
			List<Character> aboard = new List<Character>();
			for (int seat = 0; seat < Crew.Count; seat++)
			{
				Character member = CrewMember(seat);
				if (member != null && BoardOf(member.m_nview.GetZDO()) == Crossing.Aboard)
				{
					aboard.Add(member);
				}
			}
			if (aboard.Count > 1)
			{
				aboard.Remove(lastSpeaker);
			}
			return((aboard.Count > 0) ? aboard[Random.Range(0, aboard.Count)] : null);
		}

		/// <summary>
		/// Checks whether flying monsters are after the boat - one of the speaker's enemies, flying within FlyerReach, after
		/// someone on board or come within FlyerNear
		/// </summary>
		/// <param name="speaker">One of the crew, whose enemies they are</param>
		/// <returns>True when they are</returns>
		private bool FlyersAfterUs(Character speaker)
		{
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other != null && !other.IsDead() && other.IsFlying() && BaseAI.IsEnemy(speaker, other) && AfterUs(other, FlyerReach, FlyerNear))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a sea serpent is after the boat - within SerpentReach, after someone on board or come within
		/// SerpentNear
		/// </summary>
		/// <returns>True when one is</returns>
		private bool SerpentAfterUs()
		{
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other != null && !other.IsDead() && VikingNewsLines.Serpents.Contains(Utils.GetPrefabName(other.gameObject)) && AfterUs(other, SerpentReach, SerpentNear))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a monster is after the boat - within reach of it and after someone on board, or come near it
		/// whatever it's after
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="reach">How far off it can be, in meters</param>
		/// <param name="near">How near it counts however it's minded, in meters</param>
		/// <returns>True when it is</returns>
		private bool AfterUs(Character monster, float reach, float near)
		{
			float distance = Vector3.Distance(monster.transform.position, transform.position);
			if (distance > reach)
			{
				return(false);
			}
			if (distance <= near)
			{
				return(true);
			}
			Character target = ((monster.GetBaseAI() is MonsterAI theirs) ? theirs.GetTargetCreature() : null);
			if (target == null)
			{
				return(false);
			}
			if (target is Player player)
			{
				return(Ship.IsPlayerInBoat(player));
			}
			ZDO zdo = ((target.m_nview != null && target.m_nview.IsValid()) ? target.m_nview.GetZDO() : null);
			return(zdo != null && zdo.GetString(BoatKey, "") == Key && BoardOf(zdo) == Crossing.Aboard);
		}

		/// <summary>
		/// Finds one of the boat's crew sitting on board and loaded on this client to call out - the one at the helm first
		/// </summary>
		/// <returns>The viking, or null when none is</returns>
		private Character SpeakerAboard()
		{
			for (int seat = 0; seat < Crew.Count; seat++)
			{
				Character member = CrewMember(seat);
				if (member != null && BoardOf(member.m_nview.GetZDO()) == Crossing.Aboard)
				{
					return(member);
				}
			}
			return(null);
		}

		/// <summary>
		/// Breaks the boat up once one of its crew has asked, or once its crew has all got off and BreakWait seconds have
		/// passed - waiting on a player standing on it for up to BreakWait seconds from then. One left for the village its
		/// crew came to is left there once they're all off it (see LeaveBehind)
		/// </summary>
		private void UpdateLanding()
		{
			if (Kept())
			{
				if (CrewAboard() == 0)
				{
					LeaveBehind();
				}
				return;
			}
			long breakAt = nview.GetZDO().GetLong(BreakAtKey, 0L);
			if (breakAt == 0L)
			{
				if (CrewAboard() == 0 && PhaseSeconds > BreakWait)
				{
					nview.GetZDO().Set(BreakAtKey, NetTime.Now());
				}
				return;
			}
			float since = (NetTime.Now() - breakAt) / (float)NetTime.Ticks(1f);
			if (Ship.m_players.Count > 0 && since < BreakWait)
			{
				return;
			}
			Break();
		}

		/// <summary>
		/// Checks whether the boat's crew leaves it for the village they came to rather than breaking it up
		/// </summary>
		/// <returns>True when they do</returns>
		public bool Kept()
		{
			return(Valid() && nview.GetZDO().GetBool(KeptKey));
		}

		/// <summary>
		/// Notes whether the boat's crew leaves it for the village they come to, on a quest's boat coming home, which is
		/// decided as it comes back (see VillageQuests.SailHome)
		/// </summary>
		/// <param name="kept">True to leave it</param>
		public void SetKept(bool kept)
		{
			if (Valid())
			{
				nview.GetZDO().Set(KeptKey, kept);
			}
		}

		/// <summary>
		/// How far apart a quest's boats come back side by side, in meters
		/// </summary>
		public const float SailInSpacing = 12f;

		/// <summary>
		/// Decides, as the boat comes in to the far shore, whether its crew leaves it for the village they're going to -
		/// the first of their group's boats, when the village stands on this shore, within ShoreVillageReach of where
		/// they go ashore, and has no ship of this kind by it already, its own moored one, a player's or one left before
		/// (see HasSuchBoat)
		/// </summary>
		private void DecideKept()
		{
			ZDO zdo = nview.GetZDO();
			// A quest's boat coming home was decided on as it came back (see VillageQuests.SailHome)
			if (zdo.GetInt(IndexKey) != 0 || OnQuest())
			{
				return;
			}
			Character member = TalkerAboard();
			Vector3 destination = ((member != null) ? member.m_nview.GetZDO().GetVec3(VillageTravel.DestinationKey, Vector3.zero) : Vector3.zero);
			Village village = ((destination != Vector3.zero) ? Village.Find(destination) : null);
			if (village == null || village.DistanceOutside(Land) > ShoreVillageReach)
			{
				return;
			}
			if (HasSuchBoat(village, zdo.GetPrefab(), zdo))
			{
				Plugin.Log.LogInfo("Boat: " + Key + " is broken up at " + Coords.Of(transform.position) + ", since the village at " + Coords.Of(village.Farm) + " has a " + Utils.GetPrefabName(gameObject) + " already");
				return;
			}
			zdo.Set(KeptKey, true);
		}

		/// <summary>
		/// Checks whether a ship of a kind is by a village already - within ShoreVillageReach of its edge, but for boats
		/// still out on the road with their vikings
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The ship's prefab hash</param>
		/// <param name="except">A ship's ZDO not to count, or null</param>
		/// <returns>True when one is</returns>
		public static bool HasSuchBoat(Village village, int prefab, ZDO except)
		{
			List<ZDO> near = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + ShoreVillageReach, near);
			return(near.Exists((ZDO other) => other != except && other.GetPrefab() == prefab && other.GetString(GroupKey, "").Length == 0 && village.DistanceOutside(other.GetPosition()) <= ShoreVillageReach));
		}

		/// <summary>
		/// Leaves the boat for the village its crew came to, once they're all off it - a ship like the village's own moored
		/// one from then on (see VillageShoreBoat): its sail down where it came in, in its berth at the dock when it had one
		/// (see DockIn), no longer sailed by its crew, dropping
		/// what it's built from when it breaks, and a player's once they take its helm with no viking near (see
		/// VikingVehicles)
		/// </summary>
		private void LeaveBehind()
		{
			Plugin.Log.LogInfo("Boat: " + Key + " was left at " + Coords.Of(transform.position) + " for the village its crew came to");
			TestLog.Count("Boats", "left for a village");
			Unmark();
		}

		/// <summary>
		/// Gives the boat up to a player taking its helm with none of its vikings near (see VikingVehicles) - a ship like
		/// any other from then on, the player's
		/// </summary>
		/// <param name="player">Who takes it</param>
		public void Claim(Player player)
		{
			if (!Valid())
			{
				return;
			}
			nview.ClaimOwnership();
			Plugin.Log.LogInfo("Boat: " + player.GetPlayerName() + " took " + Key + " at " + Coords.Of(transform.position));
			if (Sailing != null)
			{
				Sailing.Kept();
			}
			Unmark();
		}

		/// <summary>
		/// Makes the boat a ship like any other, on its owner - its sail down, no longer the vikings' - and drops this
		/// from it, which every other client drops too once it sees the boat has no group (see Update)
		/// </summary>
		private void Unmark()
		{
			Hold();
			ZDO zdo = nview.GetZDO();
			zdo.Set(GroupKey, "");
			zdo.Set(CrewKey, "");
			zdo.Set(KeptKey, false);
			zdo.Set(BerthKey, Vector3.zero);
			zdo.Set(PushOffKey, Vector3.zero);
			zdo.Set(BreakAtKey, 0L);
			zdo.Set(AshlandsLegKey, 0);
			zdo.Set(QuestKey, "");
			zdo.Set(HomewardKey, false);
			zdo.Set(VillageOwnedKey, false);
			SetLane(Lane.None, false);
			Destroy(this);
		}

		/// <summary>
		/// Asks the boat's owner to break it up, once no player is on it (see UpdateLanding)
		/// </summary>
		public void RequestBreak()
		{
			if (Valid())
			{
				nview.InvokeRPC(BreakRpc);
			}
		}

		/// <summary>
		/// Notes on the boat's owner that one of its crew asked for it to be broken up
		/// </summary>
		/// <param name="sender">Who asked</param>
		private void RPC_Break(long sender)
		{
			if (Valid() && nview.IsOwner() && nview.GetZDO().GetLong(BreakAtKey, 0L) == 0L)
			{
				nview.GetZDO().Set(BreakAtKey, NetTime.Now());
			}
		}

		/// <summary>
		/// Breaks the boat up, dropping nothing
		/// </summary>
		private void Break()
		{
			Plugin.Log.LogInfo("Boat: " + Key + " was broken up at " + Coords.Of(transform.position));
			TestLog.Count("Boats", "broken up");
			WearNTear wear = GetComponent<WearNTear>();
			if (wear != null)
			{
				wear.Remove(true);
			}
			else
			{
				nview.Destroy();
			}
		}

		/// <summary>
		/// Counts the boat's crew sitting on board, on any client
		/// </summary>
		/// <returns>How many</returns>
		public int CrewAboard()
		{
			string key = Key;
			int count = 0;
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && zdo.GetString(BoatKey, "") == key && BoardOf(zdo) == Crossing.Aboard)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds one of the boat's crew loaded on this client
		/// </summary>
		/// <param name="seat">The index of its seat on the crew, the helm being 0</param>
		/// <returns>The viking, or null when it isn't loaded or is dead</returns>
		public Character CrewMember(int seat)
		{
			List<string> crew = Crew;
			if (seat < 0 || seat >= crew.Count)
			{
				return(null);
			}
			foreach (Character character in Character.GetAllCharacters())
			{
				ZDO zdo = ((character != null && character.m_nview != null && character.m_nview.IsValid()) ? character.m_nview.GetZDO() : null);
				if (zdo != null && !character.IsDead() && VikingIdentity.Get(zdo) == crew[seat])
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Takes the boats of a group of vikings out of the world, as the group is taken off the road, on the server - the
		/// ships near any of them noted as the group's
		/// </summary>
		/// <param name="group">The group</param>
		/// <param name="near">Where its vikings are</param>
		/// <returns>How many boats were taken out</returns>
		public static int RemoveAll(string group, List<Vector3> near)
		{
			if (group.Length == 0)
			{
				return(0);
			}
			HashSet<ZDO> found = new HashSet<ZDO>();
			List<ZDO> zdos = new List<ZDO>();
			foreach (Vector3 point in near)
			{
				zdos.Clear();
				VillageRespawn.ZdosNear(point, 60f, zdos);
				foreach (ZDO zdo in zdos)
				{
					if (zdo.GetString(GroupKey, "") == group)
					{
						found.Add(zdo);
					}
				}
			}
			foreach (ZDO zdo in found)
			{
				zdo.SetOwner(ZDOMan.GetSessionID());
				ZDOMan.instance.DestroyZDO(zdo);
			}
			return(found.Count);
		}
	}
}
