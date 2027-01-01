using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC viking on the road crossing the sea in the world - its group gathering at the shore, the one with the
	/// best boat among them building the boats, the rest getting on board, riding to the far shore and swimming in
	/// (see VikingBoat)
	/// </summary>
	/// <remarks>
	/// Reaching the sea on its road, a viking waits at the shore for the rest of its group, for up to GatherMax seconds.
	/// The one with the best boat among them then takes out a hammer, swings it once and builds as many boats of
	/// the best kind their biome has as they need - each with one of them at the helm - from nothing. Each tries once to
	/// jump on board from the shore, and swims to the boat's ladder when it misses; once VikingBoat.BoardTime seconds
	/// have passed, those still off it are put on board. On board it sits where it's put until the boat reaches the far
	/// shore, then jumps off and swims in, the one at the helm breaking the boat up once it's ashore. A viking in the water
	/// - wrecked, or swimming in - swims as long as its stamina lasts, by its food and Swim skill, and drowns after that
	/// the way a player does, as any viking in the water does (see LivingVikingBody.OnSwimming). One wrecked plans its
	/// road again once it's ashore, building another boat when it still has sea to cross. Where there's no water deep
	/// enough for a boat by the shore, its group sets sail out of the world (see SetSail)
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// How a viking in the water climbs onto a ship that isn't its own and rides along on it (see BoardAsPassenger) -
		/// how far off the ship's ladder can be for it to swim there, how near land the ship has to stop for it to get off,
		/// in meters, how slow it has to be going to count as stopped, in meters a second, how long it has to stay stopped,
		/// and how often the viking looks for land, in seconds
		/// </summary>
		private const float PassengerSwimReach = 60f;
		private const float PassengerLandReach = 30f;
		private const float PassengerStopSpeed = 1f;
		private const float PassengerStopTime = 3f;
		private const float PassengerShoreLook = 2f;

		/// <summary>
		/// For a viking riding along on a ship that isn't its own, the ship, the spot on its deck it sits at, since when the
		/// ship has been stopped near land, in Time.time seconds, or -1, when it next looks for land, and the land it last
		/// found
		/// </summary>
		private Ship rideShip;
		private Transform rideSpot;
		private float rideStoppedSince = -1f;
		private float nextRideShoreLook;
		private Vector3 rideShore;

		/// <summary>
		/// For a viking that climbed onto a ship tiring in a swim, whether it rests there before it gets off, and whether
		/// the ship has got under way since (see RidePassenger)
		/// </summary>
		private bool rideRests;
		private bool rideSailed;

		/// <summary>
		/// How often a viking overboard treading water calls out to its boat, in seconds
		/// </summary>
		private const float TreadCallInterval = 20f;

		/// <summary>
		/// When a viking overboard treading water next calls out to its boat
		/// </summary>
		private float nextTreadCall;

		/// <summary>
		/// How a viking on board shoots at a flying enemy or a sea serpent attacking the boat (see DefendBoat) - how far off
		/// the enemy can be, how near a flying one and a serpent count as attacking whoever they're after, how far from its
		/// seat the viking can be knocked before it's sat back down, in meters, and how long it stays standing once the last
		/// enemy is gone, in seconds
		/// </summary>
		private const float BoatShootRange = 40f;
		private const float BoatThreatNear = 15f;
		private const float BoatSerpentNear = 30f;
		private const float BoatStandDrift = 2f;
		private const float BoatShootSettle = 3f;

		/// <summary>
		/// Whether the viking is standing at its seat to shoot from the boat, when it last saw an enemy to shoot at, and
		/// when it can loose its next arrow, in Time.time seconds
		/// </summary>
		private bool standingToShoot;
		private float lastThreatAt;
		private float nextBoatShot;

		/// <summary>
		/// How long a viking at the shore waits for the rest of its group, how long it waits for a boat before it builds
		/// its own, and how long one loaded mid-voyage waits for its boat to load before it counts as wrecked, in seconds
		/// </summary>
		private const float GatherMax = 30f;
		private const float BoatWait = 60f;
		private const float RestoreWait = 20f;

		/// <summary>
		/// How the boats are built and broken up - how many times the viking swings its hammer, once, as a player builds or
		/// takes a piece down, and how long the swing takes to land, in seconds
		/// </summary>
		private const int BuildSwings = 1;
		private const float BuildSwingGap = 1.1f;

		/// <summary>
		/// How near the water's edge the builder has to get before it swings, in meters, and the longest it walks there
		/// before it builds from where it got to, in seconds
		/// </summary>
		private const float BuildReach = 1f;
		private const float BuildWalkMost = 15f;

		/// <summary>
		/// Where boats are put in the water - how far out from the shore the water is looked for and in what steps, how
		/// deep it has to be, how far past that the boat goes, and how far apart a group's boats are, in meters
		/// </summary>
		private const float LaunchSearch = 60f;
		private const float LaunchStep = 2f;
		private const float LaunchDepth = 1.8f;
		private const float LaunchOut = 4f;
		private const float BoatSpacing = 12f;

		/// <summary>
		/// How a viking gets on board - how near the water's edge it jumps from, and its spot on a dock the boat lies at
		/// (see VillageDocks.JumpSpot), how fast it jumps out and up, in meters a second, how long it gives a jump to land,
		/// in seconds, and how near the ladder or its seat it has to be to climb aboard, in meters
		/// </summary>
		private const float JumpReach = 2.5f;
		private const float DockJumpReach = 1f;
		private const float JumpOut = 6f;
		private const float JumpUp = 6f;
		private const float JumpLand = 1.5f;
		private const float ClimbReach = 2.5f;

		/// <summary>
		/// How far out the nearest shore is looked for, in steps of how far, and how many ways, in meters, and how long a
		/// viking has to be out of the water, or wading in the shallows, to count as ashore, in seconds
		/// </summary>
		private const float ShoreSearch = 400f;
		private const float ShoreStep = 10f;
		private const int ShoreWays = 16;
		private const float AshoreTime = 1.5f;

		/// <summary>
		/// How far along crossing the sea the viking is, and since when, in Time.time seconds
		/// </summary>
		private Crossing crossing = Crossing.None;
		private float crossingSince;

		/// <summary>
		/// Since when a viking loaded mid-voyage has waited for its boat to load, in Time.time seconds, or -1
		/// </summary>
		private float resumeSince = -1f;

		/// <summary>
		/// The boat it crosses in and its seat on it, the helm being 0
		/// </summary>
		private VikingBoat myBoat;
		private int mySeat;

		/// <summary>
		/// For the builder, its group's IDs, where it puts the boats in the water, how many times it has swung its hammer
		/// and when it next swings
		/// </summary>
		private readonly List<string> buildCrew = new List<string>();
		private Vector3 launchSpot;

		/// <summary>
		/// For the builder, the water's edge on the way out to where the boats go in, which it walks to before it swings
		/// </summary>
		private Vector3 buildSpot;
		private int swings;
		private float nextSwing;

		/// <summary>
		/// Its jump on board - whether it has jumped, when, the water's edge it jumps from, or the spot on the dock its
		/// boat lies at, and how near that it jumps
		/// </summary>
		private bool jumped;
		private float jumpedAt;
		private Vector3 waterEdge;
		private bool hasEdge;
		private float edgeReach = JumpReach;

		/// <summary>
		/// Its swim ashore - where it swims to, whether it climbs onto a ship nearer than that on the way, as one swimming
		/// for the nearest land does, and how long it has been out of the water or wading - drowning on the way as any
		/// viking in the water does once its stamina runs out (see LivingVikingBody.OnSwimming)
		/// </summary>
		private Vector3 swimTo;
		private bool swimForShips;
		private float ashoreFor;

		/// <summary>
		/// How a viking held up on its swim ashore gets there (see SwimOn) - the nearest it has come to where it swims, in
		/// meters, and when, in Time.time seconds, whether it goes by the path there, and the shores it couldn't get to,
		/// how near them other shore is left out too, in meters, and how many it remembers
		/// </summary>
		private float swimNearest = float.MaxValue;
		private float swimNearestAt;
		private bool swimByPath;
		private readonly List<Vector3> shoresFailed = new List<Vector3>();
		private const float ShoreFailedReach = 8f;
		private const int ShoresFailedMost = 3;

		/// <summary>
		/// Its jump onto the dock its boat came home to - the fastest it jumps out, in meters a second, how many jumps it
		/// tries before it's put there, the spot on the deck it jumps to, or zero, and how many times it has jumped
		/// </summary>
		private const float LeapMost = 9f;
		private const int LeapTries = 3;
		private Vector3 leapTo;
		private int leaps;

		/// <summary>
		/// How a viking on its way ashore gets off a ship's deck (see OffDeck) - how long it has to stand there first, in
		/// seconds, and how far off the ship's side it's put when its jumps come down on board, in meters - then how long
		/// it has stood there and how many times it has jumped
		/// </summary>
		private const float DeckSettle = 0.5f;
		private const float DeckClear = 1.5f;
		private float onDeckFor;
		private int deckJumps;

		/// <summary>
		/// How a player walking on the boat pushes a viking sitting on its boards - how near they have to come, how far from
		/// its seat it can be pushed, in meters, and how fast it's pushed and slides back, in meters a second
		/// </summary>
		private const float PushReach = 1f;
		private const float PushMost = 1.2f;
		private const float PushSpeed = 3f;
		private const float SlideBackSpeed = 0.6f;

		/// <summary>
		/// For a viking sitting on the boards, the spot of its own it's held at, which a player can push about, or null
		/// </summary>
		private Transform pushedSpot;

		/// <summary>
		/// Notes how far along crossing the sea the viking is, on it and its ZDO
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="next">How far along it is now</param>
		private void SetCrossing(ZDO zdo, Crossing next)
		{
			crossing = next;
			crossingSince = Time.time;
			if (zdo.GetInt(VikingBoat.BoardKey) != (int)next)
			{
				zdo.Set(VikingBoat.BoardKey, (int)next);
			}
		}

		/// <summary>
		/// Gets the group the viking crosses the sea with - its boat's, once it's noted on one (see VikingBoat.KeyOf), like
		/// a quest's, and otherwise its group on the road, or itself alone
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The group's name</returns>
		private string CrossingGroup(ZDO zdo)
		{
			string boat = zdo.GetString(VikingBoat.BoatKey, "");
			int mark = boat.LastIndexOf('#');
			if (mark > 0)
			{
				return(boat.Substring(0, mark));
			}
			string group = zdo.GetString(VillageTravel.GroupKey, "");
			return((group.Length > 0) ? group : "alone" + VikingIdentity.Get(zdo));
		}

		/// <summary>
		/// Has a viking that reached the sea on its road cross it in the world - waiting for its group, building the boats
		/// or getting on board - from the shore, until it's on board (see UpdateBoat)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool UpdateCrossing(float dt, ZDO zdo)
		{
			if (VikingIdentity.Ensure(nview).Length == 0)
			{
				return(SetSail(zdo));
			}
			// One whose road takes to the sea where it already is out in the water, like one whose road was planned while
			// it swam, gets out first - onto the nearest boat or ashore - rather than build a boat in the water
			if (crossing == Crossing.None && OutInWater())
			{
				Plugin.Log.LogInfo(LogName() + " reached the sea out in the water at " + Coords.Of(transform.position) + ", and makes for the nearest boat or land before it crosses");
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (crossing == Crossing.None)
			{
				SetCrossing(zdo, Crossing.Gathering);
				Plugin.Log.LogInfo(LogName() + " reached the sea at " + Coords.Of(transform.position) + ", and waits for its group to cross it");
			}
			if (crossing == Crossing.Gathering || crossing == Crossing.Building)
			{
				VikingBoat boat = VikingBoat.FindFor(CrossingGroup(zdo), VikingIdentity.Get(zdo), out int seat);
				if (boat != null)
				{
					myBoat = boat;
					mySeat = seat;
					jumped = false;
					hasEdge = false;
					HoldHammer(false);
					zdo.Set(VikingBoat.BoatKey, boat.Key);
					SetCrossing(zdo, Crossing.Boarding);
				}
			}
			switch (crossing)
			{
				case Crossing.Gathering:
					return(Gather(zdo));
				case Crossing.Building:
					return(BuildBoats(dt, zdo));
				case Crossing.Boarding:
					return(Board(dt, zdo));
			}
			return(true);
		}

		/// <summary>
		/// Lists the vikings of the viking's group loaded here near it on the same road, itself included
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The vikings</returns>
		private List<VillageLife> CrossingMembers(ZDO zdo)
		{
			List<VillageLife> members = new List<VillageLife> { this };
			string group = zdo.GetString(VillageTravel.GroupKey, "");
			if (group.Length == 0)
			{
				return(members);
			}
			Vector3 destination = zdo.GetVec3(VillageTravel.DestinationKey, Vector3.zero);
			foreach (VillageLife other in All)
			{
				if (other == this || other.nview == null || !other.nview.IsValid() || other.humanoid == null || other.humanoid.IsDead())
				{
					continue;
				}
				ZDO theirs = other.nview.GetZDO();
				if (theirs.GetString(VillageTravel.GroupKey, "") == group && theirs.GetVec3(VillageTravel.DestinationKey, Vector3.zero) == destination && Utils.DistanceXZ(other.transform.position, transform.position) <= GroupWaitReach)
				{
					members.Add(other);
				}
			}
			return(members);
		}

		/// <summary>
		/// Waits at the shore for the rest of the group, facing the water - until they're all there or GatherMax seconds
		/// have passed, when the one with the best boat among those still gathering there starts building the boats for
		/// them. Those on a boat's crew already are left out, and while another of the group is building, it waits for
		/// them to finish, for up to BoatWait seconds after it reached the shore (see BoatRules.CrewToBuildFor)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool Gather(ZDO zdo)
		{
			mover = "waiting at the shore for the rest of its group";
			Face(travelRoad.Points[Mathf.Min(roadLeg, travelRoad.Count - 1)]);
			List<VillageLife> members = CrossingMembers(zdo);
			// Read from their ZDOs, so vikings run by different clients go by the same
			if (members.Exists((VillageLife member) => VikingBoat.BoardOf(member.nview.GetZDO()) == Crossing.None) && Time.time - crossingSince < GatherMax)
			{
				return(true);
			}
			string group = CrossingGroup(zdo);
			List<VillageLife> gathering = members.FindAll((VillageLife member) => VikingBoat.BoardOf(member.nview.GetZDO()) == Crossing.Gathering && VikingBoat.FindFor(group, VikingIdentity.Get(member.nview.GetZDO()), out int _) == null);
			List<string> gatheringIds = gathering.ConvertAll((VillageLife member) => VikingIdentity.Get(member.nview.GetZDO()));
			List<int> biomes = gathering.ConvertAll((VillageLife member) => member.OwnBiome());
			bool building = members.Exists((VillageLife member) => VikingBoat.BoardOf(member.nview.GetZDO()) == Crossing.Building);
			// One left waiting on a builder that never came builds its own
			List<string> ids = BoatRules.CrewToBuildFor(VikingIdentity.Get(zdo), gatheringIds, biomes, building, Time.time - crossingSince >= BoatWait);
			if (ids.Count == 0)
			{
				return(true);
			}
			if (!FindLaunch(out launchSpot))
			{
				Plugin.Log.LogInfo(LogName() + " found no water deep enough for a boat by the shore at " + Coords.Of(transform.position) + ", so its group sets sail out of the world");
				return(SetSail(zdo));
			}
			buildCrew.Clear();
			buildCrew.AddRange(ids);
			buildSpot = WaterEdge(transform.position, launchSpot);
			swings = 0;
			nextSwing = Time.time + 0.5f;
			SetCrossing(zdo, Crossing.Building);
			VikingSpeech.Say(humanoid, VikingRoadSpeech.Build(TravelTime.BoatName(CrossingBoat(zdo, buildCrew.Count))), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			return(true);
		}

		/// <summary>
		/// How far apart the points along the sea ahead are looked at for water that boils, in meters - half a square of
		/// the road's map (see TravelRoute.CellSize)
		/// </summary>
		private const float BurnStep = 16f;

		/// <summary>
		/// Gets the biome the boats for the viking's crossing are picked by (see TravelTime.CrossingBoatBiome) - the best
		/// boat of its group's biomes, or a karve for one crossing alone, unless the sea ahead of it boils
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="crew">How many cross</param>
		/// <returns>The biome, by VikingGear's order</returns>
		private int CrossingBoat(ZDO zdo, int crew)
		{
			return(TravelTime.CrossingBoatBiome(VillageTravel.BoatBiome(zdo), crew, BurningAhead()));
		}

		/// <summary>
		/// Checks whether the sea legs of the viking's road from its next waypoint on cross water that boils and burns a
		/// boat not made for it, the way the road's planning reads it (see TravelPlanner.Sample)
		/// </summary>
		/// <returns>True when they do</returns>
		private bool BurningAhead()
		{
			if (WorldGenerator.instance == null)
			{
				return(false);
			}
			BoatRules.Ashore(travelRoad, roadLeg, out int lastSea);
			Vector3 from = transform.position;
			for (int i = roadLeg; i <= lastSea && i < travelRoad.Count; i++)
			{
				Vector3 to = travelRoad.Points[i];
				int samples = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(from, to) / BurnStep));
				for (int s = 1; s <= samples; s++)
				{
					Vector3 point = Vector3.Lerp(from, to, (float)s / samples);
					if (WorldGenerator.GetAshlandsOceanGradient(point.x, point.z) > 0f)
					{
						return(true);
					}
				}
				from = to;
			}
			return(false);
		}

		/// <summary>
		/// Finds where a boat goes in the water - the first spot out from the shore toward the sea legs of the road where
		/// the water is deep enough, a little past it, on the water
		/// </summary>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when there's no water deep enough within LaunchSearch</returns>
		private bool FindLaunch(out Vector3 spot)
		{
			spot = Vector3.zero;
			if (roadLeg >= travelRoad.Count)
			{
				return(false);
			}
			return(FindLaunchToward(transform.position, travelRoad.Points[roadLeg], out spot));
		}

		/// <summary>
		/// Finds where a boat goes in the water out from a spot - the first spot toward a point where the water is deep
		/// enough, a little past it, on the water
		/// </summary>
		/// <param name="from">Where it's looked for from, at the shore</param>
		/// <param name="toward">The point it's looked for toward, out at sea</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>False when there's no water deep enough within LaunchSearch</returns>
		private static bool FindLaunchToward(Vector3 from, Vector3 toward, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (ZoneSystem.instance == null)
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			Vector3 way = toward - from;
			way.y = 0f;
			if (way.sqrMagnitude < 0.01f)
			{
				return(false);
			}
			way.Normalize();
			for (float out1 = LaunchStep; out1 <= LaunchSearch; out1 += LaunchStep)
			{
				Vector3 point = from + way * out1;
				if (ZoneSystem.instance.GetGroundHeight(point) < water - LaunchDepth)
				{
					spot = point + way * LaunchOut;
					spot.y = water;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Where a quest's vikings set sail from short of the water's edge its road goes to the sea at (see FindNearerLaunch)
		/// - where they stand, where each new boat goes, and the index of the sea's point each sails to first
		/// </summary>
		private class NearerLaunch
		{
			public Vector3 Stand;
			public List<Vector3> Spots;
			public List<int> Joins;
		}

		/// <summary>
		/// How far from a spot the viking could set sail from the navmesh it stands on there can be, in meters
		/// </summary>
		private const float LaunchStandReach = 2f;

		/// <summary>
		/// Finds where the viking can set sail from on a quest when it can't get to the water's edge its road goes to the
		/// sea at - the last ground toward it that the viking can walk to without a swim, by water where the quest's new
		/// boats have room, a clear way to the sea, and no swim out to them too far for the viking. Looks toward the sea
		/// and toward that edge from StandTries spots at most, and searches for a path only to those with such water
		/// </summary>
		/// <param name="edge">The water's edge it can't get to</param>
		/// <param name="sea">The quest's sea (see BoatRules.QuestSea)</param>
		/// <param name="prefabs">The prefabs of the quest's new boats</param>
		/// <returns>The launch, or null when there's none</returns>
		private NearerLaunch FindNearerLaunch(Vector3 edge, TravelRoad sea, List<string> prefabs)
		{
			if (ZoneSystem.instance == null || Pathfinding.instance == null || prefabs.Count == 0)
			{
				return(null);
			}
			long start = PerfLog.Start();
			float water = ZoneSystem.instance.m_waterLevel;
			float halfBeam = 0f;
			float room = 0f;
			float draft = 0f;
			foreach (string prefab in prefabs)
			{
				VillageDocks.HalfSize(prefab, out float beam, out float _);
				halfBeam = Mathf.Max(halfBeam, beam);
				room = Mathf.Max(room, VillageShoreBoat.Room(prefab));
				draft = Mathf.Max(draft, VillageShoreBoat.Draft(prefab));
			}
			float floor = water - draft;
			System.Func<float, float, float> height = VillageDocks.GroundAndDock(village);
			System.Func<Vector3, int> joins = (Vector3 spot) => BoatRules.JoinSea(spot, sea, (Vector3 from, Vector3 to) => VillageDocks.ClearWater(from, to, halfBeam, floor, height));
			NearerLaunch found = null;
			foreach (Vector3 stand in BoatRules.LaunchStands(transform.position, edge, (Vector3 at) => HasToSwim(new Vector3(at.x, water, at.z))))
			{
				Vector3 shore = new Vector3(stand.x, water, stand.z);
				System.Func<Vector3, bool> fits = (Vector3 spot) => VillageDocks.HasRoom(spot, room, floor, height) && !SwimsTooFarOut(shore, spot);
				if (!BoatRules.LaunchBoats(shore, sea.Points[1], prefabs.Count, LaunchStep, LaunchSearch, BoatSpacing, fits, joins, out List<Vector3> spots, out List<int> joined) && !BoatRules.LaunchBoats(shore, sea.Points[0], prefabs.Count, LaunchStep, LaunchSearch, BoatSpacing, fits, joins, out spots, out joined))
				{
					continue;
				}
				if (WalksDry(stand, out Vector3 walkTo))
				{
					found = new NearerLaunch { Stand = walkTo, Spots = spots, Joins = joined };
					break;
				}
			}
			PerfLog.End(PerfLog.LifeGroup, "looking for a nearer launch for a quest's boats", start);
			return(found);
		}

		/// <summary>
		/// Checks whether the swim out to a boat is too far for the viking, one way since it rests on board
		/// </summary>
		/// <param name="shore">Where it sets out from, at the water's level</param>
		/// <param name="boat">Where the boat is, on the water</param>
		/// <returns>True when it is</returns>
		private bool SwimsTooFarOut(Vector3 shore, Vector3 boat)
		{
			if (body == null || !body.TiresSwimming())
			{
				return(false);
			}
			float meters = StaminaRules.SwimAhead(new List<Vector3> { shore, boat }, SwimLookStep, float.MaxValue, HasToSwim, out bool _);
			return(StaminaRules.SwimTooFar(StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed), body.MaxStamina()));
		}

		/// <summary>
		/// Checks whether the viking can walk to ground by the water without a swim, or through a door, which can't be told
		/// until it's walked
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="stand">Set to where it stands there</param>
		/// <returns>True when it can, or is there already</returns>
		private bool WalksDry(Vector3 spot, out Vector3 stand)
		{
			stand = transform.position;
			if (Utils.DistanceXZ(spot, stand) <= BuildReach)
			{
				return(!humanoid.IsSwimming());
			}
			if (ZoneSystem.instance.GetGroundHeight(spot, out float ground))
			{
				spot.y = ground;
			}
			if (!NavmeshPoints.FindValidPoint(out stand, spot, LaunchStandReach, Pathfinding.AgentType.Humanoid, true) || Utils.DistanceXZ(stand, spot) > LaunchStandReach || HasToSwim(stand))
			{
				return(false);
			}
			return(VikingDoors.WayThroughDoor(humanoid, stand) || (SwimOnWay(transform.position, stand, out float meters) && meters <= 0f));
		}

		/// <summary>
		/// How far out a quest's boat has to be, in meters, for its vikings to be gone with the quest once no player is
		/// within QuestSightReach of it, rather than only at BoatRules.QuestSailAway, and how often they look, in seconds
		/// </summary>
		private const float QuestSightOut = 40f;
		private const float QuestSightReach = 80f;
		private const float SailCheckInterval = 1f;

		/// <summary>
		/// When a viking on a quest's boat next looks whether it has sailed far enough to be gone (see SailedAway)
		/// </summary>
		private float nextSailCheck;

		/// <summary>
		/// On a village's viking sailing out on its quest, what it needs to leave on the quest once its village is no
		/// longer loaded (see QuestRide), from when it gets on board until it's gone, and that it has come ashore past the
		/// sea and walks off on the quest (see UpdateQuestWalkOff)
		/// </summary>
		public static readonly int QuestRideKey = "kriona.VikingVillages.vikingQuestRide".GetStableHashCode();
		public static readonly int QuestAshoreKey = "kriona.VikingVillages.vikingQuestAshore".GetStableHashCode();

		/// <summary>
		/// On a village's viking whose quest's boat let it off by the village (see VikingBoat.TurnedBack) or can't take it,
		/// the quest's ID, so it walks out on that quest from the village rather than sailing (see QuestLeaveJob.SailOff),
		/// or ""
		/// </summary>
		public static readonly int QuestWalkOutKey = "kriona.VikingVillages.vikingQuestWalkOut".GetStableHashCode();

		/// <summary>
		/// How a viking ashore past the sea walks off on its quest - how far from the water it heads, how near there it has
		/// to get, in meters, and the longest it walks before it's gone with the quest wherever it got to, in seconds
		/// </summary>
		private const float WalkOffDistance = 60f;
		private const float WalkOffReach = 2f;
		private const float WalkOffMost = 40f;

		/// <summary>
		/// How near the one at the helm a player has to be for it to say goodbye as it comes ashore past the sea, in meters
		/// </summary>
		private const float FarewellReach = 40f;

		/// <summary>
		/// Where the viking swam ashore from, where it walks off to on its quest past the sea, and since when, in Time.time
		/// seconds, or less than 0 before it has started
		/// </summary>
		private Vector3 swimFrom;
		private Vector3 walkOffTo;
		private float walkOffSince = -1f;

		/// <summary>
		/// Starts a village's viking getting on board the boat its quest sails in (see Board) - noting what it needs to
		/// leave on the quest from wherever the boat takes it (see QuestRideKey)
		/// </summary>
		/// <param name="boat">The boat</param>
		/// <param name="seat">Its seat on it, the helm being 0</param>
		/// <param name="record">The quest</param>
		private void StartQuestBoarding(VikingBoat boat, int seat, QuestRecord record)
		{
			ZDO zdo = nview.GetZDO();
			myBoat = boat;
			mySeat = seat;
			jumped = false;
			hasEdge = false;
			HoldHammer(false);
			zdo.Set(VikingBoat.BoatKey, boat.Key);
			zdo.Set(QuestRideKey, QuestRideOf(record).Encode());
			zdo.Set(QuestAshoreKey, false);
			SetCrossing(zdo, Crossing.Boarding);
			Plugin.Log.LogInfo(LogName() + " gets on board " + boat.Key + " to leave on its village's quest");
		}

		/// <summary>
		/// Checks whether a village's viking on a quest's boat setting out has sailed far enough to be gone with the quest -
		/// BoatRules.QuestSailAway from the shore it set sail from, or QuestSightOut once no player is near enough to see
		/// it, looking every SailCheckInterval seconds. With a player on board, its crew rides the boat all the way to the
		/// far shore and leaves from there (see UpdateQuestWalkOff) - or, when the sea its road crosses has no shore past
		/// it, is gone once the boat is past the last of its waypoints, but for a drakkar, which takes the player back (see
		/// VikingBoat.BringRidersBack)
		/// </summary>
		/// <returns>True when it has</returns>
		private bool SailedAway()
		{
			if (myBoat == null || !myBoat.OnQuest() || myBoat.Homeward() || myBoat.CurrentPhase != VikingBoat.Phase.Sailing || Time.time < nextSailCheck)
			{
				return(false);
			}
			nextSailCheck = Time.time + SailCheckInterval;
			if (myBoat.Ship.m_players.Count > 0)
			{
				return(!myBoat.Ship.m_ashlandsReady && myBoat.EndsAtSea() && myBoat.OnLastLeg());
			}
			float distance = Utils.DistanceXZ(myBoat.transform.position, myBoat.Launch);
			if (distance >= BoatRules.QuestSailAway)
			{
				return(true);
			}
			return(distance >= QuestSightOut && !Player.IsPlayerInRange(myBoat.transform.position, QuestSightReach));
		}

		/// <summary>
		/// Has a village's viking sail off on its quest from the boat it set out in - off its seat and gone from the world
		/// with the quest (see LeaveOnQuest), its boat following once its crew is all gone (see VikingBoat). One whose
		/// quest is no longer setting out swims for the shore instead
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void SailOffOnQuest(ZDO zdo)
		{
			QuestRide ride = CurrentQuestRide(zdo);
			StopDefending(false);
			GetOffBoard();
			if (ride == null)
			{
				ForgetQuestRide(zdo);
				questCalledOff = true;
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return;
			}
			zdo.Set(VikingBoat.BoatKey, "");
			SetCrossing(zdo, Crossing.None);
			myBoat = null;
			LeaveOnQuest(ride, Vector3.zero);
		}

		/// <summary>
		/// Gets the quest the viking sails out on, as it is now - read from its village while that's loaded, so it doesn't
		/// go on one the village called off, and otherwise as it was when it got on board (see QuestRideKey)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>The ride, or null when it's on no quest setting out</returns>
		private QuestRide CurrentQuestRide(ZDO zdo)
		{
			QuestRide ride = QuestRide.Decode(zdo.GetByteArray(QuestRideKey));
			Village own = Village.Of(zdo);
			if (own == null)
			{
				return(ride);
			}
			QuestRecord record = VillageQuests.ReadFor(own, VikingIdentity.Get(zdo));
			if (record == null || record.Phase == QuestPhase.Waiting)
			{
				return(null);
			}
			if (ride == null)
			{
				ride = new QuestRide { Village = VillageNames.Get(own), Farm = own.Farm, Biome = VillageCooking.VillageBiome(own) };
			}
			ride.Record = record;
			return(ride);
		}

		/// <summary>
		/// Forgets that the viking sails out on a quest, or walks off on one past the sea
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void ForgetQuestRide(ZDO zdo)
		{
			zdo.Set(QuestRideKey, new byte[0]);
			zdo.Set(QuestAshoreKey, false);
			walkOffSince = -1f;
		}

		/// <summary>
		/// Checks whether the viking's quest crossing runs while its village isn't loaded - on its owner, alive, and
		/// sailing out on its village's quest or walking off on it past the sea (see QuestRideKey), as a player riding
		/// along takes it far from home, or swimming ashore from a quest that was called off (see questCalledOff)
		/// </summary>
		/// <returns>True when it runs</returns>
		private bool QuestRideRuns()
		{
			if (!ServerCheck.Active || nview == null || !nview.IsValid() || !nview.IsOwner() || ai == null || humanoid.IsDead())
			{
				return(false);
			}
			return(RidingOutOnQuest(nview.GetZDO()) || questCalledOff);
		}

		/// <summary>
		/// Whether the viking is on its way ashore from its quest's boat with the quest called off, until it's there (see
		/// Ashore)
		/// </summary>
		private bool questCalledOff;

		/// <summary>
		/// Notes what the viking does ashore as its quest's boat lets it off by the shore it was to set sail from (see
		/// VikingBoat.TurnedBack) - walking out on the quest from the village (see QuestWalkOutKey), or going back to its
		/// life when the quest was called off
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void NoteTurnedBack(ZDO zdo)
		{
			QuestRide ride = CurrentQuestRide(zdo);
			if (ride == null)
			{
				ForgetQuestRide(zdo);
				questCalledOff = true;
				return;
			}
			zdo.Set(QuestWalkOutKey, ride.Record.Id);
		}

		/// <summary>
		/// Stops a village's viking getting on board its quest's boat, as the boat is gone or lets its crew off - one in the
		/// water or on a deck already gets back ashore first (see SwimAshore), and any other goes back to its village's work,
		/// getting ready for the quest again while the village still has it
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void StopQuestBoarding(ZDO zdo)
		{
			jumped = false;
			hasEdge = false;
			myBoat = null;
			if (humanoid.InWater() || humanoid.GetStandingOnShip() != null)
			{
				StartSwim(zdo, Crossing.Wrecked, NearestShore(transform.position));
				return;
			}
			ForgetQuestRide(zdo);
			questCalledOff = false;
			zdo.Set(VikingBoat.BoatKey, "");
			SetCrossing(zdo, Crossing.None);
		}

		/// <summary>
		/// Checks whether a viking is sailing out on its village's quest, or walking off on it past the sea (see
		/// QuestRideKey)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		internal static bool RidingOutOnQuest(ZDO zdo)
		{
			byte[] ride = zdo.GetByteArray(QuestRideKey);
			return(ride != null && ride.Length > 0);
		}

		/// <summary>
		/// Brings a viking sailing out on its village's quest ashore past the sea, having ridden its boat there with a
		/// player on board, or washed up on its way out - to walk off on the quest (see UpdateQuestWalkOff), the one at
		/// the helm saying goodbye to a player near and breaking the boat up first, as vikings on the road do
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="wrecked">Whether it washed up rather than coming in on its boat</param>
		private void ComeAshoreOnQuest(ZDO zdo, bool wrecked)
		{
			zdo.Set(QuestAshoreKey, true);
			walkOffSince = -1f;
			Plugin.Log.LogInfo(LogName() + " came ashore at " + Coords.Of(transform.position) + " on its way out on its village's quest" + (wrecked ? ", washed up" : ""));
			TestLog.Count("Quests", "vikings ashore past the sea" + (wrecked ? ", washed up" : ""));
			if (!wrecked && myBoat != null && mySeat == 0)
			{
				Player near = Player.GetClosestPlayer(transform.position, FarewellReach);
				if (near != null)
				{
					VikingSpeech.Say(humanoid, QuestSpeech.RideFarewell(near.GetPlayerName()), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
				swings = 0;
				nextSwing = Time.time + 0.5f;
				SetCrossing(zdo, Crossing.Breaking);
				return;
			}
			myBoat = null;
		}

		/// <summary>
		/// Walks the viking off on its quest once it's ashore past the sea (see ComeAshoreOnQuest) - away from the water
		/// it swam out of for WalkOffDistance, gone with the quest from where it got to once no player is within
		/// QuestSightReach of it, it's there, or it has walked for WalkOffMost seconds. Its road there starts where it's
		/// gone (see TravelEntry.QuestStart), so the sea it crossed isn't counted again. One whose village called its
		/// quest off meanwhile goes back to its life
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it walks off, and once it's gone</returns>
		private bool UpdateQuestWalkOff(float dt, ZDO zdo)
		{
			if (!zdo.GetBool(QuestAshoreKey))
			{
				return(false);
			}
			if (walkOffSince < 0f)
			{
				Vector3 away = transform.position - swimFrom;
				away.y = 0f;
				if (swimFrom == Vector3.zero || away.sqrMagnitude < 0.01f)
				{
					away = transform.forward;
				}
				walkOffTo = transform.position + away.normalized * WalkOffDistance;
				walkOffSince = Time.time;
			}
			bool seen = Player.IsPlayerInRange(transform.position, QuestSightReach);
			if (seen && Time.time - walkOffSince < WalkOffMost)
			{
				mover = "walking off on its quest";
				if (!Go(dt, walkOffTo, WalkOffReach, false))
				{
					return(true);
				}
				moveFailed = false;
			}
			QuestRide ride = CurrentQuestRide(zdo);
			ForgetQuestRide(zdo);
			if (ride == null)
			{
				Plugin.Log.LogInfo(LogName() + " was ashore past the sea to go on with its quest, but its village called it off");
				return(false);
			}
			LeaveOnQuest(ride, transform.position);
			return(true);
		}

		/// <summary>
		/// Walks to the water's edge, as close to where the boats go in as it can stand, then swings the hammer at the
		/// water once and builds the group's boats - as many as they need, each with its share of the group on board and
		/// the first of them at the helm. One that can't get to the edge, or hasn't in BuildWalkMost seconds, builds from
		/// where it got to
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool BuildBoats(float dt, ZDO zdo)
		{
			if (swings == 0 && Utils.DistanceXZ(transform.position, buildSpot) > BuildReach && Time.time - crossingSince < BuildWalkMost)
			{
				mover = "walking to the water's edge to build a boat";
				nextSwing = Mathf.Max(nextSwing, Time.time + 0.3f);
				if (Go(dt, buildSpot, BuildReach / 2f, true))
				{
					// There, or as near as it can get, it builds from where it stands
					moveFailed = false;
					buildSpot = transform.position;
				}
				return(true);
			}
			mover = "building a boat";
			Face(launchSpot);
			HoldHammer(true);
			if (Time.time < nextSwing)
			{
				return(true);
			}
			if (swings < BuildSwings)
			{
				VikingPoses.Swing(humanoid);
				swings++;
				nextSwing = Time.time + BuildSwingGap;
				return(true);
			}
			HoldHammer(false);
			if (!LaunchBoats(zdo))
			{
				return(SetSail(zdo));
			}
			// Found on the next update, as every viking of the group finds its own (see UpdateCrossing)
			return(true);
		}

		/// <summary>
		/// Puts the group's boats in the water side by side, each sailing the sea legs of the road from here - the best
		/// boat of the group's biomes, or a karve for one crossing alone (see CrossingBoat) - numbered after those
		/// the group has in the water, clear of them, and leaving out anyone on the crew of one of those
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>False when the boat's prefab is missing</returns>
		private bool LaunchBoats(ZDO zdo)
		{
			string group = CrossingGroup(zdo);
			// One that waited too long on this builder may have built its own meanwhile (see Gather)
			buildCrew.RemoveAll((string id) => VikingBoat.FindFor(group, id, out int _) != null);
			int biome = CrossingBoat(zdo, buildCrew.Count);
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(TravelTime.BoatPrefab(biome)) : null);
			if (prefab == null)
			{
				return(false);
			}
			int ashore = BoatRules.Ashore(travelRoad, roadLeg, out int lastSea);
			TravelRoad route = new TravelRoad();
			route.Add(launchSpot, TravelLeg.Foot);
			for (int i = roadLeg; i <= lastSea && i < travelRoad.Count; i++)
			{
				route.Add(travelRoad.Points[i], TravelLeg.Sea);
			}
			Vector3 land = ((ashore < travelRoad.Count) ? travelRoad.Points[ashore] : zdo.GetVec3(VillageTravel.DestinationKey, travelRoad.Points[travelRoad.Count - 1]));
			Vector3 facing = ((route.Count > 1) ? route.Points[1] : land) - launchSpot;
			facing.y = 0f;
			Vector3 side = Vector3.Cross(Vector3.up, (facing.sqrMagnitude > 0.01f) ? facing.normalized : transform.forward);
			List<List<string>> crews = BoatRules.Crews(buildCrew, TravelTime.BoatCrew(biome));
			List<Vector3> lying = VikingBoat.OfGroup(group, out List<int> numbers);
			List<Vector3> spots = BoatRules.LaunchSpots(launchSpot, facing, side, lying, crews.Count, BoatSpacing);
			for (int i = 0; i < crews.Count; i++)
			{
				int number = BoatRules.FreeNumber(numbers);
				numbers.Add(number);
				VikingBoat.Build(prefab, spots[i], facing, group, number, crews[i], route, land, roadLeg, ashore);
			}
			Plugin.Log.LogInfo(LogName() + " built " + crews.Count + " " + TravelTime.BoatName(biome) + ((crews.Count == 1) ? "" : "s") + " for " + buildCrew.Count + " vikings at " + Coords.Of(launchSpot) + ", to sail " + route.Count + " waypoints to " + Coords.Of(land));
			TestLog.Count("Boats", "built", crews.Count);
			return(true);
		}

		/// <summary>
		/// Gets the viking on board its boat - walking to the water's edge nearest it, or out along the dock it lies at,
		/// and jumping once, swimming to its ladder when it misses, or put on board once VikingBoat.BoardTime seconds have
		/// passed
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool Board(float dt, ZDO zdo)
		{
			if (myBoat == null)
			{
				myBoat = VikingBoat.FindFor(CrossingGroup(zdo), VikingIdentity.Get(zdo), out mySeat);
				if (myBoat == null)
				{
					// Its boat broke or unloaded before it got on
					if (RidingOutOnQuest(zdo))
					{
						StopQuestBoarding(zdo);
						return(true);
					}
					SetCrossing(zdo, Crossing.Gathering);
					return(true);
				}
			}
			if (RidingOutOnQuest(zdo) && myBoat.TurnedBack())
			{
				NoteTurnedBack(zdo);
				StopQuestBoarding(zdo);
				return(true);
			}
			// Timed from when it came to board as well as from the boat's launch, so one coming late to a quest's boat that
			// has waited long for its crew still gets its try
			if (myBoat.CurrentPhase != VikingBoat.Phase.Boarding || Mathf.Min(myBoat.PhaseSeconds, Time.time - crossingSince) > VikingBoat.BoardTime)
			{
				GetAboard(zdo, "was put");
				return(true);
			}
			Vector3 boat = myBoat.transform.position;
			if (!jumped)
			{
				if (!hasEdge)
				{
					// A boat lying at a village's dock is boarded from the dock beside it, rather than from the shore
					bool docked = VillageDocks.JumpSpot(boat, out waterEdge);
					if (!docked)
					{
						waterEdge = WaterEdge(transform.position, boat);
					}
					edgeReach = (docked ? DockJumpReach : JumpReach);
					hasEdge = true;
				}
				if (humanoid.InWater() || Utils.DistanceXZ(transform.position, waterEdge) <= edgeReach)
				{
					Vector3 toward = boat - transform.position;
					toward.y = 0f;
					Face(boat);
					humanoid.m_body.linearVelocity = toward.normalized * JumpOut + Vector3.up * JumpUp;
					jumped = true;
					jumpedAt = Time.time;
					mover = "jumping on board";
					return(true);
				}
				mover = "walking to its boat";
				Go(dt, waterEdge, edgeReach / 2f, true);
				moveFailed = false;
				return(true);
			}
			if (Time.time - jumpedAt < JumpLand)
			{
				return(true);
			}
			if (humanoid.GetStandingOnShip() == myBoat.Ship || Vector3.Distance(transform.position, myBoat.Seat(mySeat).position) < ClimbReach)
			{
				GetAboard(zdo, "jumped");
				return(true);
			}
			Vector3 ladder = myBoat.Ladder(transform.position);
			if (Vector3.Distance(transform.position, ladder) < ClimbReach)
			{
				GetAboard(zdo, "climbed");
				return(true);
			}
			mover = "swimming to its boat's ladder";
			Vector3 way = ladder - transform.position;
			way.y = 0f;
			ai.MoveTowards(way.normalized, true);
			return(true);
		}

		/// <summary>
		/// Finds the water's edge between a viking and its boat - the last dry spot on the way out to it
		/// </summary>
		/// <param name="from">Where the viking is</param>
		/// <param name="boat">Where the boat is</param>
		/// <returns>The spot, or where the viking is when it's in the water already</returns>
		private static Vector3 WaterEdge(Vector3 from, Vector3 boat)
		{
			if (ZoneSystem.instance == null)
			{
				return(from);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			Vector3 toward = boat - from;
			toward.y = 0f;
			float length = toward.magnitude;
			if (length < 0.01f)
			{
				return(from);
			}
			toward /= length;
			Vector3 edge = from;
			for (float out1 = 1f; out1 < length; out1 += 1f)
			{
				Vector3 point = from + toward * out1;
				if (ZoneSystem.instance.GetGroundHeight(point) < water - 0.3f)
				{
					break;
				}
				edge = point;
			}
			return(edge);
		}

		/// <summary>
		/// Sits a viking just spawned on board a boat at once, in its seat's pose, for the vv_spawnboat command - its
		/// ZDO already noting the boat (see VikingBoat.BoatKey)
		/// </summary>
		/// <param name="boat">The boat</param>
		/// <param name="seat">The index of its seat, the helm being 0</param>
		public void SeatAt(VikingBoat boat, int seat)
		{
			myBoat = boat;
			mySeat = seat;
			SitOnBoard();
			crossing = Crossing.Aboard;
			crossingSince = Time.time;
		}

		/// <summary>
		/// Sits the viking at its seat on its boat, in the seat's pose
		/// </summary>
		private void SitOnBoard()
		{
			Transform seat = myBoat.Seat(mySeat);
			string pose = myBoat.SeatPose(mySeat);
			Vector3 at = seat.position;
			Quaternion facing = seat.rotation;
			ClearPushedSpot();
			// A player already on its seat - holding the mast, say - leaves it to sit on the boards instead, so the two
			// don't overlap
			if (pose != VikingPoses.FloorPose && Player.IsPlayerInRange(seat.position, SeatTakenReach) && VikingBoat.DeckSpot(myBoat.Ship, seat.position, humanoid, out Vector3 deck))
			{
				pose = VikingPoses.FloorPose;
				at = deck;
				facing = Quaternion.LookRotation(myBoat.transform.forward);
			}
			if (pose == VikingPoses.FloorPose)
			{
				// Sitting on the boards, it sits at a spot of its own a player can push about (see UpdatePush)
				GameObject spot = new GameObject("vikingPushed");
				spot.transform.SetParent(myBoat.transform, false);
				spot.transform.position = at;
				spot.transform.rotation = facing;
				pushedSpot = spot.transform;
				seat = pushedSpot;
			}
			seatPose = pose;
			Attach(seat, myBoat.gameObject);
			VikingPoses.SetShipPose(humanoid, pose, true);
		}

		/// <summary>
		/// How near a seat a player has to be to count as on it, in meters, the way the game tells a chair is in use
		/// (see Chair.IsInUse), with room for the boat moving under them
		/// </summary>
		private const float SeatTakenReach = 0.3f;

		/// <summary>
		/// The pose the viking sits in on its boat - its seat's, or the boards' when a player had its seat (see
		/// SitOnBoard)
		/// </summary>
		private string seatPose = VikingPoses.FloorPose;

		/// <summary>
		/// Checks whether a PC or dvergr viking sits at a spot, like a chair's or a boat's mast's - one within
		/// SeatTakenReach of it, on any client, since a viking sitting is held right at its seat (see VikingChairPatch)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when one does</returns>
		public static bool VikingOn(Vector3 point)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && !character.IsDead() && VikingCore.IsLivingViking(character) && Vector3.Distance(character.transform.position, point) <= SeatTakenReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the viking up from its seat on its boat, or wherever it was held when its boat is gone
		/// </summary>
		private void GetOffBoard()
		{
			Detach();
			ClearPushedSpot();
			VikingPoses.SetShipPose(humanoid, "", false);
		}

		/// <summary>
		/// Takes away the spot a viking sitting on the boards was pushed about at
		/// </summary>
		private void ClearPushedSpot()
		{
			if (pushedSpot != null)
			{
				Object.Destroy(pushedSpot.gameObject);
			}
			pushedSpot = null;
		}

		/// <summary>
		/// Lets a player walking on the boat push a viking sitting on its boards out of the way - sliding it along the deck,
		/// still sitting, away from them, up to PushMost from its seat and never onto anything of the boat's or off the
		/// deck it sits on (see VikingBoat.Roomy) - and slides it slowly back to its seat once no player is that near
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		private void UpdatePush(float dt)
		{
			if (pushedSpot == null || myBoat == null)
			{
				return;
			}
			Transform boat = myBoat.transform;
			Vector3 home = boat.InverseTransformPoint(myBoat.Seat(mySeat).position);
			Vector3 now = pushedSpot.localPosition;
			Player pusher = null;
			Vector3 pusherAt = Vector3.zero;
			float nearest = PushReach;
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player == null || player.IsDead() || !myBoat.Ship.IsPlayerInBoat(player))
				{
					continue;
				}
				Vector3 at = boat.InverseTransformPoint(player.transform.position);
				float distance = Flat2(at, now);
				if (distance < nearest)
				{
					nearest = distance;
					pusher = player;
					pusherAt = at;
				}
			}
			Vector3 target = home;
			float speed = SlideBackSpeed;
			if (pusher != null)
			{
				Vector3 away = now - pusherAt;
				away.y = 0f;
				if (away.sqrMagnitude < 0.0001f)
				{
					away = now - home;
					away.y = 0f;
				}
				away = ((away.sqrMagnitude > 0.0001f) ? away.normalized : Vector3.right);
				target = pusherAt + away * PushReach;
				Vector3 fromHome = target - home;
				fromHome.y = 0f;
				target = home + Vector3.ClampMagnitude(fromHome, PushMost);
				speed = PushSpeed;
			}
			Vector3 flatNow = new Vector3(now.x, 0f, now.z);
			Vector3 next = Vector3.MoveTowards(flatNow, new Vector3(target.x, 0f, target.z), speed * dt);
			if ((next - flatNow).sqrMagnitude < 0.000001f)
			{
				return;
			}
			if (myBoat.Roomy(next, home.y, out float height))
			{
				next.y = height;
			}
			else if (pusher != null)
			{
				// Something's in the way, or the deck's edge, so it stays where it was pushed to
				return;
			}
			else
			{
				next.y = home.y;
			}
			pushedSpot.localPosition = next;
		}

		/// <summary>
		/// Measures the distance between two points across a boat's deck, leaving out height
		/// </summary>
		/// <param name="a">One point, in the boat's space</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Flat2(Vector3 a, Vector3 b)
		{
			float dx = a.x - b.x;
			float dz = a.z - b.z;
			return(Mathf.Sqrt(dx * dx + dz * dz));
		}

		/// <summary>
		/// Seats the viking on board its boat, at the helm for the first of its crew
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="how">How it got on, for the log</param>
		private void GetAboard(ZDO zdo, string how)
		{
			StopDefending(false);
			SitOnBoard();
			zdo.Set(VikingBoat.BoatKey, myBoat.Key);
			SetCrossing(zdo, Crossing.Aboard);
			int built = TravelTime.BiomeOfBoat(Utils.GetPrefabName(myBoat.gameObject));
			string boat = TravelTime.BoatName((built >= 0) ? built : VillageTravel.BoatBiome(zdo));
			TripStory.Note(zdo, (TripStory story) => story.Boat = boat);
			Plugin.Log.LogInfo(LogName() + " " + how + " on board " + myBoat.Key + ((mySeat == 0) ? ", at the helm" : ""));
			TestLog.Count("Boats", "vikings " + how + " on board");
		}

		/// <summary>
		/// Runs the viking's crossing once it's on board or back in the water - riding along, getting off at the far shore,
		/// swimming in and breaking the boat up - and picks up a crossing it was in the middle of as it loads again. A
		/// village's viking runs its quest's crossing here too - getting on board as it sets out, sailing off on the quest
		/// once it's far enough out (see SailedAway), and riding home from it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True when it took the update over</returns>
		private bool UpdateBoat(float dt)
		{
			ZDO zdo = nview.GetZDO();
			// Ashore from a wrecked Sailing ship, the one who builds it again does so (see UpdateRebuild)
			if (UpdateRebuild(dt, zdo))
			{
				return(true);
			}
			// Ashore past the sea from its quest's boat, it walks off on the quest (see UpdateQuestWalkOff)
			if (crossing == Crossing.None && UpdateQuestWalkOff(dt, zdo))
			{
				return(true);
			}
			if (crossing == Crossing.None && !Resume(zdo))
			{
				return(false);
			}
			switch (crossing)
			{
				case Crossing.Boarding:
					// A village's viking boards a quest's boat here, as one on the road boards in UpdateCrossing
					return(Board(dt, zdo));
				case Crossing.Aboard:
					if (SailedAway())
					{
						SailOffOnQuest(zdo);
						return(true);
					}
					// A quest's boat that never set off would hold its crew on board for good, so the one at the helm gives
					// up on it and they all walk out on the quest from the village
					if (mySeat == 0 && myBoat != null && myBoat.StalledAtLaunch())
					{
						myBoat.GiveUpLaunch(humanoid);
					}
					return(RideAlong(dt, zdo));
				case Crossing.Landing:
				case Crossing.Wrecked:
					return(SwimAshore(dt, zdo));
				case Crossing.Overboard:
					return(SwimBack(zdo));
				case Crossing.Passenger:
					return(RidePassenger(dt, zdo));
				case Crossing.Breaking:
					return(BreakBoat(zdo));
			}
			return(false);
		}

		/// <summary>
		/// Picks up the crossing a viking was in the middle of when it last unloaded - back on its seat once its boat
		/// loads, held where it is meanwhile, or swimming ashore when its boat doesn't load within RestoreWait seconds
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it was in the middle of one it's still on board or in the water for</returns>
		private bool Resume(ZDO zdo)
		{
			Crossing saved = (Crossing)zdo.GetInt(VikingBoat.BoardKey);
			if (saved == Crossing.None)
			{
				return(false);
			}
			if (saved == Crossing.Passenger)
			{
				// The ship it rode isn't known once it loads again, so it swims for it, or the nearest land
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (saved == Crossing.Overboard)
			{
				myBoat = VikingBoat.FindFor(CrossingGroup(zdo), VikingIdentity.Get(zdo), out mySeat);
				// One treading water for its wrecked Sailing ship to be built again goes on treading (see TreadForRebuild)
				if (myBoat != null || SailingWreck.Treads(zdo))
				{
					crossing = Crossing.Overboard;
					crossingSince = Time.time;
					resumeSince = -1f;
					return(true);
				}
				resumeSince = ((resumeSince < 0f) ? Time.time : resumeSince);
				if (Time.time - resumeSince < RestoreWait)
				{
					// Treading water until its boat loads
					mover = "waiting for its boat to load";
					ai.StopMoving();
					return(true);
				}
				resumeSince = -1f;
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (saved != Crossing.Aboard && saved != Crossing.Landing && saved != Crossing.Wrecked)
			{
				// It was still ashore, so it gathers with its group again, gets ready for its village's quest again, or walks
				// off on the quest from the far shore
				zdo.Set(VikingBoat.BoardKey, (int)Crossing.None);
				zdo.Set(VikingBoat.BoatKey, "");
				if (!zdo.GetBool(QuestAshoreKey))
				{
					ForgetQuestRide(zdo);
				}
				return(false);
			}
			if (saved == Crossing.Aboard)
			{
				myBoat = VikingBoat.FindFor(CrossingGroup(zdo), VikingIdentity.Get(zdo), out mySeat);
				if (myBoat != null)
				{
					SitOnBoard();
					crossing = Crossing.Aboard;
					crossingSince = Time.time;
					resumeSince = -1f;
					Plugin.Log.LogInfo(LogName() + " is back on board " + myBoat.Key + " as it loads");
					return(true);
				}
				if (resumeSince < 0f)
				{
					resumeSince = Time.time;
				}
				if (Time.time - resumeSince < RestoreWait)
				{
					// Held where it was on the deck until its boat loads under it
					mover = "waiting for its boat to load";
					ai.StopMoving();
					humanoid.m_body.useGravity = false;
					humanoid.m_body.linearVelocity = Vector3.zero;
					return(true);
				}
				humanoid.m_body.useGravity = true;
				resumeSince = -1f;
			}
			StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
			return(true);
		}

		/// <summary>
		/// Rides along on the boat, keeping its place on the road with the boat's - and gets off at the far shore, or onto
		/// the dock its boat came home to, or swims for the shore when the boat is gone from under it. Knocked
		/// out of its seat, like by a fight, it sits back down while it's still on board, and in the water while the boat
		/// sails on, it's overboard and swims back to it (see SwimBack). With a flying enemy or a sea serpent attacking the
		/// boat, it stands at its seat and shoots at it (see DefendBoat)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool RideAlong(float dt, ZDO zdo)
		{
			if (myBoat != null && attachPoint == null && !standingToShoot && myBoat.CurrentPhase != VikingBoat.Phase.Landing)
			{
				if (humanoid.GetStandingOnShip() == myBoat.Ship || Vector3.Distance(transform.position, myBoat.Seat(mySeat).position) < ClimbReach)
				{
					SitOnBoard();
					return(true);
				}
				GetOffBoard();
				Plugin.Log.LogInfo(LogName() + " went overboard from " + myBoat.Key + " at " + Coords.Of(transform.position));
				TestLog.Count("Boats", "vikings overboard");
				VikingSpeech.SayFirst(humanoid, VikingRoadSpeech.HitWater(), VikingSpeech.CallTime, VikingSpeech.CallCull);
				// The helm calls out next, as the boat comes about, and only after that does it call out treading water
				nextTreadCall = Time.time + VikingSpeech.CallTime + 4f;
				SetCrossing(zdo, Crossing.Overboard);
				return(true);
			}
			// The crew of a wrecked Sailing ship treads water for it to be built again, but for the one who builds it
			if (myBoat == null && TreadAfterWreck(zdo))
			{
				return(true);
			}
			if (myBoat == null)
			{
				StopDefending(false);
				GetOffBoard();
				Plugin.Log.LogInfo(LogName() + " lost its boat at sea at " + Coords.Of(transform.position) + ", and swims for the shore");
				TestLog.Count("Boats", "vikings wrecked");
				TripStory.Note(zdo, (TripStory story) => story.Wrecked = true);
				VikingSpeech.Say(humanoid, VikingRoadSpeech.Wrecked(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (myBoat.CurrentPhase == VikingBoat.Phase.Landing || !DefendBoat())
			{
				mover = ((mySeat == 0) ? "at the helm" : "on board");
				// Anything that moved it, like its AI before it was seated or its gear going on, stands it back up
				ai.StopMoving();
				// On a Sailing ship nearing the edge of the world or passing a player on a leviathan, all but the one at the
				// helm stand at their seats to cheer or wave (see SailingShip.Gesture)
				if (myBoat.Sailing != null && mySeat != 0 && myBoat.Sailing.Standing && myBoat.CurrentPhase != VikingBoat.Phase.Landing)
				{
					if (VikingPoses.InShipPose(humanoid, seatPose))
					{
						VikingPoses.SetShipPose(humanoid, seatPose, false);
					}
					myBoat.Sailing.Gesture(humanoid);
				}
				else if (!VikingPoses.InShipPose(humanoid, seatPose))
				{
					VikingPoses.SetShipPose(humanoid, seatPose, true);
				}
				UpdatePush(dt);
				UpdateWindPower();
			}
			int leg = Mathf.Clamp(myBoat.SeaStart + myBoat.Leg - 1, 0, travelRoad.Count);
			if (leg != roadLeg)
			{
				roadLeg = leg;
				zdo.Set(VillageTravel.LegKey, roadLeg);
			}
			if (myBoat.CurrentPhase == VikingBoat.Phase.Landing)
			{
				StopDefending(false);
				GetOffBoard();
				if (myBoat.TurnedBack())
				{
					NoteTurnedBack(zdo);
				}
				Vector3 shore = LandingShore();
				shore = ((shore != Vector3.zero) ? shore : NearestShore(transform.position));
				if (GetOffInHarbor(zdo))
				{
					return(true);
				}
				if (myBoat.Berth(out Vector3 _) && VillageDocks.JumpSpot(myBoat.transform.position, out Vector3 deck))
				{
					StartSwim(zdo, Crossing.Landing, shore);
					leapTo = deck;
					leaps = 0;
					LeapToDock();
					return(true);
				}
				Vector3 toward = shore - transform.position;
				toward.y = 0f;
				humanoid.m_body.linearVelocity = toward.normalized * JumpOut + Vector3.up * JumpUp;
				StartSwim(zdo, Crossing.Landing, shore);
			}
			return(true);
		}

		/// <summary>
		/// Jumps the viking from its boat onto the dock beside it - level with where it stands, when that's beside the dock
		/// (see VillageDocks.JumpSpot)
		/// </summary>
		private void LeapToDock()
		{
			if (VillageDocks.JumpSpot(transform.position, out Vector3 level))
			{
				leapTo = level;
			}
			leaps++;
			jumpedAt = Time.time;
			Face(leapTo);
			humanoid.ForceJump(BoatRules.Leap(transform.position, leapTo, JumpUp, -Physics.gravity.y, LeapMost));
		}

		/// <summary>
		/// Follows the viking's jump onto the dock until it's off the boat - jumping again when it comes down on board, and
		/// putting it on the dock after LeapTries jumps
		/// </summary>
		/// <returns>True while it's jumping, and false once it's on the dock, or in the water to swim ashore</returns>
		private bool Leaping()
		{
			if (leapTo == Vector3.zero)
			{
				return(false);
			}
			mover = "jumping onto the dock";
			if (!humanoid.InWater() && !humanoid.IsOnGround() && Time.time - jumpedAt < JumpLand)
			{
				ai.StopMoving();
				return(true);
			}
			if (humanoid.GetStandingOnShip() == null)
			{
				leapTo = Vector3.zero;
				return(false);
			}
			if (leaps < LeapTries)
			{
				LeapToDock();
				return(true);
			}
			Plugin.Log.LogInfo(LogName() + " was put on the dock at " + Coords.Of(leapTo) + " after " + leaps + " jumps from its boat");
			humanoid.m_body.position = leapTo;
			humanoid.m_body.linearVelocity = Vector3.zero;
			transform.position = leapTo;
			humanoid.m_maxAirAltitude = leapTo.y;
			leapTo = Vector3.zero;
			return(false);
		}

		/// <summary>
		/// How often a viking sitting on its boat looks at whether to use Moder's power for the wind, in seconds
		/// </summary>
		private const float WindPowerInterval = 2f;

		/// <summary>
		/// When the viking next looks at whether to use Moder's power for its boat's wind, in Time.time seconds
		/// </summary>
		private float nextWindPower;

		/// <summary>
		/// Uses Moder's power for the boat, every WindPowerInterval seconds, while it sails into a wind the power would turn
		/// (see VikingBoat.WindAgainst) with nobody on board under it - as it sets off, and again once the last use wears
		/// off, by whichever of the crew who know the power is first ready (see VikingPowers.UseForWind). A Sailing
		/// ship's crew uses it when its ship says instead (see SailingShip)
		/// </summary>
		private void UpdateWindPower()
		{
			if (myBoat.Sailing != null || Time.time < nextWindPower)
			{
				return;
			}
			nextWindPower = Time.time + WindPowerInterval;
			if (body != null && body.Powers != null && myBoat.Sails() && !myBoat.ModerWind() && myBoat.WindAgainst() && body.Powers.UseForWind())
			{
				Plugin.Log.LogInfo(LogName() + " used Moder's power to turn the wind for " + myBoat.Key);
				TestLog.Count("Boats", "winds turned");
			}
		}

		/// <summary>
		/// Shoots at a flying enemy or a sea serpent attacking the boat (see BoatThreat) - for any of its crew with a bow
		/// but the one at the helm, which
		/// steers on: standing up at its seat, its bow drawn, aiming ahead of the enemy and over it for the arrow's drop,
		/// loosing an arrow every BirdShotInterval seconds, and sitting back down BoatShootSettle seconds after the last
		/// enemy is gone. It never leaves the boat for it - knocked more than BoatStandDrift from its seat or off the deck,
		/// it's sat back down there at once
		/// </summary>
		/// <returns>True while it's standing to shoot, so it isn't held in its seat</returns>
		private bool DefendBoat()
		{
			Character threat = ((mySeat != 0 && HasBow(humanoid)) ? BoatThreat() : null);
			if (threat != null)
			{
				lastThreatAt = Time.time;
			}
			else if (!standingToShoot || Time.time - lastThreatAt > BoatShootSettle)
			{
				StopDefending(true);
				return(false);
			}
			if (!standingToShoot)
			{
				GetOffBoard();
				standingToShoot = true;
				Plugin.Log.LogInfo(LogName() + " stands up on " + myBoat.Key + " to shoot at " + TestLog.Name(threat));
				TestLog.Count("Boats", "vikings shooting from a boat");
			}
			if (Vector3.Distance(transform.position, myBoat.Seat(mySeat).position) > BoatStandDrift || (humanoid.InWater() && humanoid.GetStandingOnShip() != myBoat.Ship))
			{
				// Kept on board, put back at its seat
				StopDefending(true);
				return(false);
			}
			aimingBow = true;
			ai.StopMoving();
			if (threat == null)
			{
				mover = "standing on deck, bow ready";
				return(true);
			}
			mover = "standing on deck shooting at " + threat.GetHoverName();
			if (viking != null && !VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				viking.EquipWeapon();
			}
			Vector3 aim = BirdAim(threat.GetCenterPoint(), threat.GetVelocity() * LeadShare());
			ai.LookAt(aim);
			if (Time.time >= nextBoatShot && ReadyToShoot(aim) && humanoid.StartAttack(null, false))
			{
				nextBoatShot = Time.time + BirdShotInterval;
				TestLog.Count("Boats", "arrows shot from a boat");
			}
			return(true);
		}

		/// <summary>
		/// Puts the bow down after shooting from the boat, sitting back down at its seat unless it's getting off the boat
		/// </summary>
		/// <param name="sit">True to sit back down</param>
		private void StopDefending(bool sit)
		{
			if (!standingToShoot)
			{
				return;
			}
			standingToShoot = false;
			aimingBow = false;
			if (sit && myBoat != null)
			{
				SitOnBoard();
			}
		}

		/// <summary>
		/// Finds the nearest enemy attacking the viking's boat that it can shoot at from the deck - a flying monster or a
		/// sea serpent, within BoatShootRange, after one of its crew or a player on it, or come within BoatThreatNear of
		/// the viking, or BoatSerpentNear for a serpent, which circles a boat before it strikes
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		private Character BoatThreat()
		{
			Character nearest = null;
			float best = BoatShootRange;
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || !BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				bool serpent = VikingNewsLines.Serpents.Contains(Utils.GetPrefabName(other.gameObject));
				if (!serpent && !other.IsFlying())
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance > best)
				{
					continue;
				}
				Character after = ((other.GetBaseAI() is MonsterAI theirs) ? theirs.GetTargetCreature() : null);
				if (distance <= (serpent ? BoatSerpentNear : BoatThreatNear) || (after != null && OnMyBoat(after)))
				{
					nearest = other;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether someone is with the viking's boat - a player standing on it, or one of its crew sitting on board
		/// or overboard getting back on (see SwimBack)
		/// </summary>
		/// <param name="who">Who it is</param>
		/// <returns>True when they are</returns>
		private bool OnMyBoat(Character who)
		{
			if (myBoat == null)
			{
				return(false);
			}
			if (who is Player player)
			{
				return(myBoat.Ship.IsPlayerInBoat(player));
			}
			ZDO theirs = ((who.m_nview != null && who.m_nview.IsValid()) ? who.m_nview.GetZDO() : null);
			Crossing board = VikingBoat.BoardOf(theirs);
			return(theirs != null && theirs.GetString(VikingBoat.BoatKey, "") == myBoat.Key && (board == Crossing.Aboard || board == Crossing.Overboard));
		}

		/// <summary>
		/// Gets where the crew of the viking's boat swims to as it lands - the far shore, or the nearest dry ground when
		/// the boat lets it off by the village it sails from (see VikingBoat.TurnedBack) or the water at the far shore's spot
		/// is too deep to land in, since a road's points on land can lie under shallow water
		/// </summary>
		/// <returns>The spot, or zero for the nearest dry ground</returns>
		private Vector3 LandingShore()
		{
			return((myBoat.TurnedBack() || TooDeepToLand(myBoat.Land)) ? Vector3.zero : myBoat.Land);
		}

		/// <summary>
		/// Checks whether the water at a spot is too deep for a viking to come ashore there (see BoatRules.TooDeepToLand) -
		/// by the world's plan where the ground isn't loaded
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it is</returns>
		private static bool TooDeepToLand(Vector3 spot)
		{
			if (ZoneSystem.instance == null)
			{
				return(false);
			}
			if (!ZoneSystem.instance.GetGroundHeight(spot, out float ground))
			{
				if (WorldGenerator.instance == null)
				{
					return(false);
				}
				ground = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			}
			return(BoatRules.TooDeepToLand(ZoneSystem.instance.m_waterLevel - ground));
		}

		/// <summary>
		/// Starts the viking swimming for the shore - to a spot given, or the nearest dry ground, climbing onto a ship
		/// nearer than that on the way (see SwimAshore). A swim for ground or a rest ashore it was on is over, so it doesn't
		/// pick either up again once it's ashore (see UpdateTiredSwim)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="why">Landing at the far shore, or wrecked</param>
		/// <param name="to">Where it swims to, or zero for the nearest dry ground</param>
		private void StartSwim(ZDO zdo, Crossing why, Vector3 to)
		{
			swimForShips = (to == Vector3.zero && why == Crossing.Wrecked);
			swimFrom = transform.position;
			swimTo = ((to != Vector3.zero) ? to : NearestShore(transform.position));
			ashoreFor = 0f;
			onDeckFor = 0f;
			deckJumps = 0;
			leapTo = Vector3.zero;
			swimNearest = float.MaxValue;
			swimByPath = false;
			shoresFailed.Clear();
			EndTiredSwim();
			ashoreRestUntil = -1f;
			SetCrossing(zdo, why);
		}

		/// <summary>
		/// Gets a viking overboard back on its boat, which comes about for it (see VikingBoat.UpdateSailing) - swimming
		/// for the nearest ladder when its stamina will get it there (see BoatRules.SwimsForBoat), and otherwise treading
		/// water, which takes no stamina, calling out now and then until the boat comes near enough. Back at the ladder it
		/// climbs aboard to its seat. It swims ashore once the boat reaches the far shore, and for the nearest shore when
		/// the boat is gone
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool SwimBack(ZDO zdo)
		{
			if (myBoat == null && TreadForRebuild(zdo))
			{
				return(true);
			}
			if (myBoat == null)
			{
				Plugin.Log.LogInfo(LogName() + " lost its boat while overboard at " + Coords.Of(transform.position) + ", and swims for the shore");
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (myBoat.CurrentPhase == VikingBoat.Phase.Landing)
			{
				if (myBoat.TurnedBack())
				{
					NoteTurnedBack(zdo);
				}
				StartSwim(zdo, Crossing.Landing, LandingShore());
				return(true);
			}
			Vector3 ladder = myBoat.Ladder(transform.position);
			float distance = Vector3.Distance(transform.position, ladder);
			// Another ship nearer than its own, a player's too, it climbs onto instead and rides along on
			Ship other = NearestShip(myBoat.Ship, out Vector3 otherLadder, out float otherDistance);
			bool toOther = (other != null && otherDistance < distance);
			if (toOther && (otherDistance < ClimbReach || humanoid.GetStandingOnShip() == other))
			{
				BoardAsPassenger(zdo, other);
				return(true);
			}
			if (!toOther && (distance < ClimbReach || humanoid.GetStandingOnShip() == myBoat.Ship))
			{
				GetAboard(zdo, "climbed back");
				VikingSpeech.Say(humanoid, VikingRoadSpeech.BackAboard(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				return(true);
			}
			if (toOther)
			{
				ladder = otherLadder;
				distance = otherDistance;
			}
			float left = ((body != null && body.TiresSwimming()) ? BoatRules.SwimMetersLeft(body.Stamina(), humanoid.GetSkillFactor(Skills.SkillType.Swim), LivingVikingBody.SwimStaminaRate(), humanoid.m_swimSpeed) : float.MaxValue);
			if (!humanoid.InWater() || BoatRules.SwimsForBoat(left, distance))
			{
				mover = (toOther ? "swimming for the nearest boat" : "swimming back to its boat");
				Vector3 way = ladder - transform.position;
				way.y = 0f;
				ai.MoveTowards(way.normalized, true);
				return(true);
			}
			mover = "treading water for its boat to come";
			ai.StopMoving();
			Face(ladder);
			if (Time.time >= nextTreadCall)
			{
				nextTreadCall = Time.time + TreadCallInterval;
				VikingSpeech.Say(humanoid, VikingRoadSpeech.TreadWater(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the viking is out in the water - swimming, or standing where the water is
		/// BoatRules.OutInWaterDepth deep - rather than at the shore
		/// </summary>
		/// <returns>True when it is</returns>
		private bool OutInWater()
		{
			if (humanoid.IsSwimming())
			{
				return(true);
			}
			return(ZoneSystem.instance != null && BoatRules.TooDeepToLand(ZoneSystem.instance.m_waterLevel - ZoneSystem.instance.GetGroundHeight(transform.position)));
		}

		/// <summary>
		/// Finds the loaded ship whose ladder is nearest the viking, within PassengerSwimReach - a player's or vikings',
		/// any but one left out
		/// </summary>
		/// <param name="except">A ship not to count, like the viking's own boat, or null</param>
		/// <param name="ladder">Set to where it climbs onto the ship</param>
		/// <param name="distance">Set to how far that is, in meters</param>
		/// <returns>The ship, or null when none is near enough</returns>
		private Ship NearestShip(Ship except, out Vector3 ladder, out float distance)
		{
			Ship nearest = null;
			ladder = Vector3.zero;
			distance = PassengerSwimReach;
			foreach (Ship ship in VikingBoat.Ships())
			{
				ZNetView view = ship.GetComponent<ZNetView>();
				if (ship == except || view == null || !view.IsValid())
				{
					continue;
				}
				Vector3 point = VikingBoat.LadderOf(ship, transform.position);
				float away = Vector3.Distance(point, transform.position);
				if (away < distance)
				{
					nearest = ship;
					ladder = point;
					distance = away;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Climbs onto a ship that isn't the viking's own, a player's or another group's, to ride along on it - sitting on
		/// its deck out of the way (see VikingBoat.DeckSpot), no longer one of its own boat's crew, so that boat sails on
		/// without it (see RidePassenger)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="ship">The ship</param>
		/// <param name="rests">Whether it climbs on to rest from a swim it tired in, before it swims on</param>
		private void BoardAsPassenger(ZDO zdo, Ship ship, bool rests = false)
		{
			StopDefending(false);
			GetOffBoard();
			if (!VikingBoat.DeckSpot(ship, transform.position, humanoid, out Vector3 deck))
			{
				deck = ship.transform.position;
			}
			GameObject spot = new GameObject("vikingPassenger");
			spot.transform.SetParent(ship.transform, false);
			spot.transform.position = deck;
			spot.transform.rotation = Quaternion.LookRotation(ship.transform.forward);
			rideSpot = spot.transform;
			rideShip = ship;
			rideRests = rests;
			rideSailed = false;
			rideStoppedSince = -1f;
			nextRideShoreLook = 0f;
			Attach(rideSpot, ship.gameObject);
			VikingPoses.SetShipPose(humanoid, VikingPoses.FloorPose, true);
			myBoat = null;
			zdo.Set(VikingBoat.BoatKey, "");
			SetCrossing(zdo, Crossing.Passenger);
			Plugin.Log.LogInfo(LogName() + " climbed onto the " + Utils.GetPrefabName(ship.gameObject) + " at " + Coords.Of(ship.transform.position) + (rests ? " to rest from its swim" : " to ride along on it"));
			TestLog.Count("Boats", (rests ? "vikings resting from a swim on a boat" : "vikings riding along on another boat"));
			if (rests)
			{
				return;
			}
			VikingSpeech.Say(humanoid, VikingRoadSpeech.BackAboard(), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Rides along on a ship that isn't the viking's own, sitting on its deck, wherever it goes - and once it has
		/// stopped within PassengerLandReach of land for PassengerStopTime seconds, jumps off and swims ashore, planning
		/// its road again from there, or for a village's viking, going on with its life (see Ashore). Knocked off its spot,
		/// it sits back down while it's still on the ship, and in the water, or with the ship gone, it swims for the
		/// nearest ship or land again
		///
		/// One that climbed on tiring in a swim rests until it has all its stamina back, for BankRestMost seconds at the
		/// most, and then swims for land from as far out as its stamina gets it there - toward home on a swim it doesn't
		/// turn back on (see swimsAnyway). Once the ship has got under way, it waits to be near land like any passenger
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool RidePassenger(float dt, ZDO zdo)
		{
			if (rideShip == null || (attachPoint == null && humanoid.GetStandingOnShip() != rideShip))
			{
				LeaveRide();
				StartSwim(zdo, Crossing.Wrecked, Vector3.zero);
				return(true);
			}
			if (attachPoint == null)
			{
				Attach(rideSpot, rideShip.gameObject);
			}
			bool resting = (rideRests && body != null && body.Stamina() < body.MaxStamina() && Time.time - crossingSince < BankRestMost);
			mover = (resting ? "resting on a boat" : "riding along on a boat");
			ai.StopMoving();
			if (!VikingPoses.InShipPose(humanoid, VikingPoses.FloorPose))
			{
				VikingPoses.SetShipPose(humanoid, VikingPoses.FloorPose, true);
			}
			if (UnderWay(rideShip))
			{
				rideSailed = true;
				rideStoppedSince = -1f;
				return(true);
			}
			if (resting)
			{
				rideStoppedSince = -1f;
				return(true);
			}
			bool swimsOn = (rideRests && !rideSailed);
			if (Time.time >= nextRideShoreLook)
			{
				nextRideShoreLook = Time.time + PassengerShoreLook;
				rideShore = (swimsOn ? ShoreToSwimTo() : NearestShore(transform.position));
			}
			if ((!swimsOn && Utils.DistanceXZ(rideShore, transform.position) > PassengerLandReach) || rideShore == transform.position)
			{
				rideStoppedSince = -1f;
				return(true);
			}
			rideStoppedSince = ((rideStoppedSince < 0f) ? Time.time : rideStoppedSince);
			if (Time.time - rideStoppedSince < PassengerStopTime)
			{
				return(true);
			}
			Vector3 shore = rideShore;
			LeaveRide();
			Vector3 toward = shore - transform.position;
			toward.y = 0f;
			humanoid.m_body.linearVelocity = toward.normalized * JumpOut + Vector3.up * JumpUp;
			Plugin.Log.LogInfo(LogName() + " gets off the boat it rode along on at " + Coords.Of(transform.position) + " and swims for land at " + Coords.Of(shore));
			StartSwim(zdo, Crossing.Wrecked, shore);
			return(true);
		}

		/// <summary>
		/// Checks whether a ship is under way, rather than stopped or only drifting
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>True when it is</returns>
		private static bool UnderWay(Ship ship)
		{
			return(ship.m_body != null && ship.m_body.linearVelocity.magnitude >= PassengerStopSpeed);
		}

		/// <summary>
		/// Finds the land a viking that rested on a ship swims to - the nearest its stamina gets it to (see
		/// BoatRules.SwimsForBoat), and on a swim it doesn't turn back on (see swimsAnyway), the nearest that's nearer
		/// where it's going, when it gets there
		/// </summary>
		/// <returns>The land, or where the viking is when it gets to none</returns>
		private Vector3 ShoreToSwimTo()
		{
			Vector3 from = transform.position;
			float left = HarborSwimLeft();
			if (swimsAnyway)
			{
				float toGo = Utils.DistanceXZ(from, swimsAnywayTo);
				Vector3 onward = NearestShore(from, (Vector3 point) => Utils.DistanceXZ(point, swimsAnywayTo) < toGo);
				if (onward != from && BoatRules.SwimsForBoat(left, Utils.DistanceXZ(onward, from)))
				{
					return(onward);
				}
			}
			Vector3 nearest = NearestShore(from);
			return(BoatRules.SwimsForBoat(left, Utils.DistanceXZ(nearest, from)) ? nearest : from);
		}

		/// <summary>
		/// Gets the viking off the ship it rode along on, taking away its spot on the deck
		/// </summary>
		private void LeaveRide()
		{
			GetOffBoard();
			if (rideSpot != null)
			{
				Object.Destroy(rideSpot.gameObject);
			}
			rideSpot = null;
			rideShip = null;
		}

		/// <summary>
		/// Finds the nearest dry ground to a point, from the world's plan, in rings out from it, leaving out any dug too deep
		/// to land on (see TooDeepToLand)
		/// </summary>
		/// <param name="from">The point</param>
		/// <param name="takes">Checks whether a spot will do, or null when any does</param>
		/// <returns>The nearest dry ground, or the point when there's none within ShoreSearch</returns>
		private static Vector3 NearestShore(Vector3 from, System.Func<Vector3, bool> takes = null)
		{
			if (WorldGenerator.instance == null || ZoneSystem.instance == null)
			{
				return(from);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			for (float radius = ShoreStep; radius <= ShoreSearch; radius += ShoreStep)
			{
				for (int i = 0; i < ShoreWays; i++)
				{
					float angle = 2f * Mathf.PI * i / ShoreWays;
					Vector3 point = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
					if ((takes == null || takes(point)) && WorldGenerator.instance.GetHeight(point.x, point.z) > water + 0.5f && !TooDeepToLand(point))
					{
						return(point);
					}
				}
			}
			return(from);
		}

		/// <summary>
		/// Swims the viking for the shore, once any jump onto a dock is done (see Leaping) - drowning on the way once its
		/// stamina runs out, as any viking in the water does (see LivingVikingBody.OnSwimming) - and once it has been out of
		/// the water or wading in the shallows a moment (see OutInWater), goes on along its road from the far shore, or plans
		/// its road again from where it washed up. Held up on the way, it finds another (see SwimOn). One swimming for the
		/// nearest land climbs onto any ship whose ladder is nearer than that instead, a player's too, and rides along on it
		/// (see BoardAsPassenger). Standing on a ship's deck isn't being ashore (see OffDeck)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True, as it takes the update over</returns>
		private bool SwimAshore(float dt, ZDO zdo)
		{
			if (Leaping() || OffDeck(dt, zdo))
			{
				swimNearest = float.MaxValue;
				return(true);
			}
			// The ground under a dock can lie in deep water, so a viking on its deck is told by its feet being dry
			bool inWater = (humanoid.InWater() && OutInWater());
			if (inWater && swimForShips)
			{
				Ship ship = NearestShip(null, out Vector3 ladder, out float distance);
				if (ship != null && distance < Utils.DistanceXZ(swimTo, transform.position))
				{
					if (distance < ClimbReach || humanoid.GetStandingOnShip() == ship)
					{
						BoardAsPassenger(zdo, ship);
						return(true);
					}
					mover = "swimming for the nearest boat";
					swimNearest = float.MaxValue;
					Vector3 toShip = ladder - transform.position;
					toShip.y = 0f;
					ai.MoveTowards(toShip.normalized, true);
					return(true);
				}
			}
			if (inWater)
			{
				ashoreFor = 0f;
				mover = ((body != null && body.Drowning()) ? "drowning on its way to the shore" : "swimming for the shore");
				SwimOn(dt);
				return(true);
			}
			swimNearest = float.MaxValue;
			ashoreFor += dt;
			if (ashoreFor < AshoreTime)
			{
				mover = "climbing ashore";
				Go(dt, swimTo, 2f, true);
				moveFailed = false;
				return(true);
			}
			Ashore(zdo);
			return(true);
		}

		/// <summary>
		/// Moves the viking on toward the shore it swims for, in a direct line - and once it gets no nearer, held up by
		/// something or there already in water too deep to stand in (see BoatRules.SwimStalled), by the path there. When
		/// that doesn't get it ashore either, it makes for the nearest other shore (see SwimForOtherShore)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		private void SwimOn(float dt)
		{
			if (!swimByPath)
			{
				if (!BoatRules.SwimStalled(Utils.DistanceXZ(swimTo, transform.position), Time.time, ref swimNearest, ref swimNearestAt))
				{
					Vector3 way = swimTo - transform.position;
					way.y = 0f;
					ai.MoveTowards(way.normalized, true);
					return;
				}
				swimByPath = true;
				ResetStuck();
				TestLog.Count("Troubles", "held up swimming ashore");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Swim: " + LogName() + " at " + Coords.Of(transform.position) + " gets no nearer the shore at " + Coords.Of(swimTo) + ", " + Utils.DistanceXZ(swimTo, transform.position).ToString("F0") + "m off, so it looks for a path there");
				}
			}
			if (Go(dt, swimTo, 2f, true))
			{
				moveFailed = false;
				SwimForOtherShore();
			}
		}

		/// <summary>
		/// Has the viking swim for the nearest shore ShoreFailedReach or more from the last ShoresFailedMost it couldn't get
		/// ashore at, or for the same one again when there's no other
		/// </summary>
		private void SwimForOtherShore()
		{
			shoresFailed.Add(swimTo);
			if (shoresFailed.Count > ShoresFailedMost)
			{
				shoresFailed.RemoveAt(0);
			}
			Vector3 failed = swimTo;
			Vector3 other = NearestShore(transform.position, (Vector3 point) => !shoresFailed.Exists((Vector3 shore) => Utils.DistanceXZ(shore, point) < ShoreFailedReach));
			bool found = (other != transform.position);
			swimTo = (found ? other : swimTo);
			swimByPath = false;
			swimNearest = float.MaxValue;
			TestLog.Count("Troubles", "couldn't get ashore where it swam");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Swim: " + LogName() + " at " + Coords.Of(transform.position) + " can't get ashore at " + Coords.Of(failed) + ", so it " + (found ? "swims for the shore at " + Coords.Of(swimTo) : "tries again, with no other shore within " + ShoreSearch.ToString("F0") + "m"));
			}
		}

		/// <summary>
		/// Gets a viking on its way ashore off the deck of a ship it stands on, any ship, once it has stood there for
		/// DeckSettle seconds - one swimming for the nearest land rides along on the ship (see BoardAsPassenger), and one
		/// that got off a boat to go ashore jumps for the shore, and is put in the water beside the ship after LeapTries
		/// jumps that came down on board
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it stands on a deck, and false when it isn't on one</returns>
		private bool OffDeck(float dt, ZDO zdo)
		{
			Ship ship = humanoid.GetStandingOnShip();
			if (ship == null)
			{
				onDeckFor = 0f;
				return(false);
			}
			mover = "getting off a boat's deck";
			ashoreFor = 0f;
			onDeckFor += dt;
			ai.StopMoving();
			if (onDeckFor < DeckSettle)
			{
				return(true);
			}
			onDeckFor = 0f;
			if (swimForShips)
			{
				BoardAsPassenger(zdo, ship);
				return(true);
			}
			Vector3 toward = swimTo - transform.position;
			toward.y = 0f;
			if (deckJumps < LeapTries)
			{
				deckJumps++;
				Face(swimTo);
				humanoid.ForceJump(toward.normalized * JumpOut + Vector3.up * JumpUp);
				return(true);
			}
			Vector3 side = ship.transform.right;
			side.y = 0f;
			side = side.normalized * ((Vector3.Dot(side, toward) < 0f) ? -1f : 1f);
			Vector3 beside = ship.transform.position + side * (((ship.m_floatCollider != null) ? ship.m_floatCollider.size.x / 2f : 4f) + DeckClear);
			beside.y = Mathf.Max(ZoneSystem.instance.m_waterLevel, ZoneSystem.instance.GetGroundHeight(beside));
			Plugin.Log.LogInfo(LogName() + " was put in the water at " + Coords.Of(beside) + " after " + deckJumps + " jumps from the deck of the " + Utils.GetPrefabName(ship.gameObject));
			humanoid.m_body.position = beside;
			humanoid.m_body.linearVelocity = Vector3.zero;
			transform.position = beside;
			humanoid.m_maxAirAltitude = beside.y;
			return(true);
		}

		/// <summary>
		/// Brings the viking ashore - on along its road from the far shore, the one at the helm breaking the boat up first,
		/// or for one wrecked, planning its road again from where it washed up. A village's viking, home from a quest by
		/// boat, goes back to its life in the village, the one at the helm breaking up a boat that isn't left for it, and
		/// one sailing out on a quest walks off on it (see ComeAshoreOnQuest), unless it washed up by its village or its
		/// boat let it off there (see VikingBoat.TurnedBack), when it goes back to its life and walks out on the quest from
		/// the village (see QuestWalkOutKey) - or with the quest called off, only goes back to its life
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		private void Ashore(ZDO zdo)
		{
			bool wrecked = (crossing == Crossing.Wrecked);
			QuestRide ride = (RidingOutOnQuest(zdo) ? CurrentQuestRide(zdo) : null);
			bool offQuest = (questCalledOff || (ride == null && RidingOutOnQuest(zdo)));
			questCalledOff = false;
			// The quest's other boats are off already when it washes up after they left together
			bool walksOut = (ride != null && active && (zdo.GetString(QuestWalkOutKey, "") == ride.Record.Id || (wrecked && ride.Record.GoAt != 0L)));
			zdo.Set(VikingBoat.BoatKey, "");
			SetCrossing(zdo, Crossing.None);
			// One that washed up by its village before they left gets ready for its quest again there, and one let off by
			// the village walks out on it the way it would without a boat
			if (ride != null && !(wrecked && active) && !walksOut)
			{
				ComeAshoreOnQuest(zdo, wrecked);
				return;
			}
			if (walksOut)
			{
				zdo.Set(QuestWalkOutKey, ride.Record.Id);
			}
			ForgetQuestRide(zdo);
			if (active || offQuest)
			{
				Plugin.Log.LogInfo(LogName() + " came ashore at " + Coords.Of(transform.position) + " by its village" + (walksOut ? ", to walk out on its quest" : (offQuest ? ", its quest called off" : "")));
				if (!wrecked && myBoat != null && mySeat == 0 && !myBoat.Kept())
				{
					swings = 0;
					nextSwing = Time.time + 0.5f;
					SetCrossing(zdo, Crossing.Breaking);
					return;
				}
				myBoat = null;
				return;
			}
			// The one who builds a wrecked Sailing ship again does so next (see UpdateRebuild)
			if (wrecked && SailingWreck.Builds(zdo))
			{
				Plugin.Log.LogInfo(LogName() + " washed up at " + Coords.Of(transform.position) + ", and builds its wrecked ship again");
				myBoat = null;
				return;
			}
			if (wrecked || myBoat == null)
			{
				Plugin.Log.LogInfo(LogName() + " washed up at " + Coords.Of(transform.position) + ", and plans its road again");
				myBoat = null;
				PlanRoadAgain(zdo);
				return;
			}
			roadLeg = Mathf.Clamp(myBoat.Ashore, 0, travelRoad.Count);
			zdo.Set(VillageTravel.LegKey, roadLeg);
			Plugin.Log.LogInfo(LogName() + " came ashore at " + Coords.Of(transform.position) + " from " + myBoat.Key);
			TestLog.Count("Boats", "vikings ashore");
			// A boat left for the village they came to isn't broken up (see VikingBoat.DecideKept)
			if (mySeat == 0 && !myBoat.Kept())
			{
				swings = 0;
				nextSwing = Time.time + 0.5f;
				SetCrossing(zdo, Crossing.Breaking);
				return;
			}
			myBoat = null;
		}

		/// <summary>
		/// Has the viking that was at the helm swing its hammer at the boat once and ask for it to be broken up, once the
		/// rest of the crew is off it (see VikingBoat.UpdateLanding)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True while it works on the boat</returns>
		private bool BreakBoat(ZDO zdo)
		{
			if (myBoat == null || myBoat.Kept())
			{
				HoldHammer(false);
				SetCrossing(zdo, Crossing.None);
				return(false);
			}
			mover = "breaking up its boat";
			Face(myBoat.transform.position);
			HoldHammer(true);
			if (Time.time < nextSwing)
			{
				return(true);
			}
			if (swings < BuildSwings)
			{
				VikingPoses.Swing(humanoid);
				swings++;
				nextSwing = Time.time + BuildSwingGap;
				return(true);
			}
			HoldHammer(false);
			myBoat.RequestBreak();
			myBoat = null;
			SetCrossing(zdo, Crossing.None);
			return(true);
		}

		/// <summary>
		/// Describes the viking's crossing for the debug hover text and the test run's snapshot
		/// </summary>
		/// <returns>The description, what it does about a harbor's water (see DescribeHarbor) when it isn't crossing the sea,
		/// or ""</returns>
		private string DescribeCrossing()
		{
			if (crossing == Crossing.None)
			{
				return(DescribeHarbor());
			}
			string line = "Crossing: " + crossing.ToString().ToLowerInvariant() + " for " + (Time.time - crossingSince).ToString("F0") + "s";
			if (myBoat != null)
			{
				line += ", " + myBoat.Key + " seat " + mySeat + " (" + myBoat.CurrentPhase.ToString().ToLowerInvariant() + ", " + myBoat.CrewAboard() + " of " + myBoat.Crew.Count + " on board)";
			}
			string stamina = ((body != null) ? " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina" : "");
			if (crossing == Crossing.Landing || crossing == Crossing.Wrecked)
			{
				line += ", swimming to " + Coords.Of(swimTo) + stamina;
			}
			else if (crossing == Crossing.Overboard && myBoat != null)
			{
				line += ", " + Vector3.Distance(transform.position, myBoat.Ladder(transform.position)).ToString("F0") + "m from its ladder" + stamina;
			}
			else if (crossing == Crossing.Passenger && rideShip != null)
			{
				line += ", riding along on the " + Utils.GetPrefabName(rideShip.gameObject) + ((rideStoppedSince >= 0f) ? ", stopped near land for " + (Time.time - rideStoppedSince).ToString("F0") + "s" : "");
			}
			return(line);
		}
	}
}
