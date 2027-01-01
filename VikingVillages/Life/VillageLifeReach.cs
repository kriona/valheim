using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whether a viking reaches something to use it from where it stands, the way a player does - a ray from its eyes
	/// meeting the thing first, within the reach the game gives a player
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far from a viking's eyes it reaches something to use it, in meters - as far as a player, whose prefab sets
		/// Player.m_maxInteractDistance to 3.5
		/// </summary>
		internal const float InteractReach = 3.5f;

		/// <summary>
		/// How far from a viking's eyes it reaches a point to swing its hammer at, in meters - as far as a player, whose
		/// prefab sets Player.m_maxPlaceDistance to 8
		/// </summary>
		internal const float HammerReach = 8f;

		/// <summary>
		/// How far from the eyes a viking would have at a spot a point to swing its hammer at can be, in meters, for it to
		/// walk there without first looking for something in the way (see SpotReachesPoint)
		/// </summary>
		private const float HammerWalkReach = 5f;

		/// <summary>
		/// How far a chest can stand from a viking's feet for it to use the chest, in meters - what the inventory
		/// screen's prefab sets InventoryGui.m_autoCloseDistance to, past which it closes a chest a player has open
		/// </summary>
		internal const float ChestCloseReach = 5f;

		/// <summary>
		/// How far the ray's aim at the nearest point of something is moved in toward the middle of the collider it lies
		/// on, in meters, so the ray doesn't graze an edge it shares with something beside it, like a chest stacked on it
		/// </summary>
		internal const float AimInset = 0.05f;

		/// <summary>
		/// How far past what it aims at the ray to something reaches, in meters, so it meets the thing's surface
		/// </summary>
		private const float RayOvershoot = 0.1f;

		/// <summary>
		/// How far short of a point to build at the ray can meet something and the point still count as reached, in
		/// meters - the floor or ground a piece stands on, which the ray meets just short of the piece's own point
		/// </summary>
		internal const float PointReachSlack = 0.5f;

		/// <summary>
		/// How far the nearest point of something a viking reaches for lies from its position at most, in meters - a bed's
		/// foot from its middle, say - so something whose position is farther than InteractReach and this from the eyes
		/// is out of reach
		/// </summary>
		internal const float ReachThingSize = 4f;

		/// <summary>
		/// What a ray toward something a viking reaches for met - something to look past, like the viking itself or a
		/// trigger of something else, the thing itself, or something in the way
		/// </summary>
		internal enum ReachHit
		{
			Skip,
			Thing,
			Blocker
		}

		/// <summary>
		/// The layers the game's interact ray looks along (Player.m_interactMask), but for the characters' - so a wall,
		/// floor or door in between stops a viking's reach, and another viking or a player doesn't
		/// </summary>
		private static int reachMask;

		/// <summary>
		/// The hits of a reach ray, what each met and how far along it - reused by every check, so no check allocates
		/// </summary>
		private static readonly RaycastHit[] reachHits = new RaycastHit[32];
		private static readonly ReachHit[] reachKinds = new ReachHit[32];
		private static readonly float[] reachDistances = new float[32];

		/// <summary>
		/// The colliders of the thing a reach is checked to, reused by every check
		/// </summary>
		private static readonly List<Collider> reachColliders = new List<Collider>();

		/// <summary>
		/// The last thing the viking's reach was checked to, in which frame, whether it reached it, how far its eyes were
		/// from it and what stood in the way - so the checks a job, its walk and the log make in one frame cast the rays
		/// once
		/// </summary>
		private GameObject reachThing;
		private List<CookingStation> reachThingPast;
		private int reachFrame = -1;
		private bool reachResult;
		private float reachThingEye;
		private Collider reachThingBlocker;
		private LaterBlockers reachThingLaterBlockers;

		/// <summary>
		/// The cooking stations the reach check under way looks past, or null - a cook's other stations, which can stand
		/// between it and the station it cooks at on a hearth they share (see Reaches)
		/// </summary>
		private List<CookingStation> reachPast;

		/// <summary>
		/// The last point the viking's reach was checked to, the thing it lies on, in which frame, whether it reached it,
		/// how far its eyes were from it and what stood in the way
		/// </summary>
		private Vector3 reachPoint;
		private GameObject reachPointThing;
		private int reachPointFrame = -1;
		private bool reachPointResult;
		private float reachPointEye;
		private Collider reachPointBlocker;

		/// <summary>
		/// What the viking's last reach check found, for the log - how far it could reach, InteractReach or HammerReach,
		/// how far its eyes were from the thing or point, what the ray met first in the way, or null when nothing was, and
		/// what the later rays to a thing met (see LaterBlockers)
		/// </summary>
		private float reachLimit = InteractReach;
		private float reachEyeDistance;
		private Collider reachBlocker;
		private LaterBlockers reachLaterBlockers;

		/// <summary>
		/// What each of the later rays of a reach check to a thing met first in its way, for the log - the ray to the
		/// thing's middle, and those to the middle of each side of it facing the viking (see SideRaysReach), the side it
		/// faces most first. Each is null when its ray wasn't cast, or when the thing was reached
		/// </summary>
		private struct LaterBlockers
		{
			public Collider Middle;
			public Collider Side;
			public Collider OtherSide;
		}

		/// <summary>
		/// Checks whether the viking reaches something to use it from where it stands, the way Player.FindHoverObject
		/// lets a player - the nearest point of its colliders within InteractReach of the viking's eyes, and a ray from
		/// the eyes toward that point, or else toward the middle of the thing, or else toward the middle of each side of
		/// its nearest collider facing the viking (see SideRaysReach), meeting the thing before anything else on the
		/// game's interact layers but the characters'. Kept for the frame
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="past">Cooking stations the rays look past as if they weren't there, like a cook's other stations
		/// beside the one it reaches for, or null</param>
		/// <returns>True when it reaches it</returns>
		internal bool Reaches(GameObject thing, List<CookingStation> past = null)
		{
			if (thing == null || humanoid == null)
			{
				return(false);
			}
			reachLimit = InteractReach;
			if (reachFrame == Time.frameCount && reachThing == thing && reachThingPast == past)
			{
				reachEyeDistance = reachThingEye;
				reachBlocker = reachThingBlocker;
				reachLaterBlockers = reachThingLaterBlockers;
				return(reachResult);
			}
			reachFrame = Time.frameCount;
			reachThing = thing;
			reachThingPast = past;
			reachPast = past;
			reachResult = FindReach(thing, humanoid.GetEyePoint());
			reachPast = null;
			reachThingEye = reachEyeDistance;
			reachThingBlocker = reachBlocker;
			reachThingLaterBlockers = reachLaterBlockers;
			return(reachResult);
		}

		/// <summary>
		/// Checks whether the viking would reach something to use it with its eyes somewhere else, the way Reaches checks
		/// it from where they are - for a spot it hasn't walked to yet. What its last reach check found stays as it was
		/// for the log (see DescribeReach)
		/// </summary>
		/// <param name="eye">Where its eyes would be</param>
		/// <param name="thing">The thing</param>
		/// <param name="past">Cooking stations the rays look past as if they weren't there, or null</param>
		/// <param name="describe">Whether to describe a miss for the log</param>
		/// <param name="miss">Set to what stood in the way (see DescribeReach), or null when it reaches the thing or
		/// describe is false</param>
		/// <returns>True when it would</returns>
		private bool ReachesFrom(Vector3 eye, GameObject thing, List<CookingStation> past, bool describe, out string miss)
		{
			float limit = reachLimit;
			float distance = reachEyeDistance;
			Collider blocker = reachBlocker;
			LaterBlockers later = reachLaterBlockers;
			reachLimit = InteractReach;
			reachPast = past;
			bool reaches = FindReach(thing, eye);
			reachPast = null;
			miss = ((describe && !reaches) ? DescribeReach() : null);
			reachLimit = limit;
			reachEyeDistance = distance;
			reachBlocker = blocker;
			reachLaterBlockers = later;
			return(reaches);
		}

		/// <summary>
		/// Checks whether the viking reaches a point to swing its hammer at from where it stands, the way a player places
		/// or repairs a piece - within HammerReach of its eyes, with the ray there meeting the thing the point lies on,
		/// or nothing on the game's interact layers but the characters' more than PointReachSlack short of it. Crafting
		/// stations and their upgrades don't stand in the way of a point where something is to be built. Kept for the frame
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="thing">The thing the point lies on, like a piece to repair or a cart to take down, whose own
		/// colliders don't stand in the way - or null for a point where something is to be built</param>
		/// <returns>True when it reaches it</returns>
		internal bool ReachesPoint(Vector3 point, GameObject thing = null)
		{
			if (humanoid == null)
			{
				return(false);
			}
			reachLimit = HammerReach;
			if (reachPointFrame == Time.frameCount && reachPoint == point && reachPointThing == thing)
			{
				reachEyeDistance = reachPointEye;
				reachBlocker = reachPointBlocker;
				reachLaterBlockers = default(LaterBlockers);
				return(reachPointResult);
			}
			reachPointFrame = Time.frameCount;
			reachPoint = point;
			reachPointThing = thing;
			reachPointResult = FindPointReach(humanoid.GetEyePoint(), point, thing, false);
			reachPointEye = reachEyeDistance;
			reachPointBlocker = reachBlocker;
			return(reachPointResult);
		}

		/// <summary>
		/// Checks whether the ray from the viking's eyes to a point to swing its hammer at is clear, however far off the
		/// point is - the way ReachesPoint checks it within HammerReach - for a viking at the spot it walked to for the
		/// work, which reaches a piece high above it, like a roof, from there. A ray past HammerReach is only cast once
		/// the viking is at that spot
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="thing">The thing the point lies on, whose own colliders don't stand in the way, or null</param>
		/// <returns>True when the ray is clear</returns>
		internal bool ClearRayTo(Vector3 point, GameObject thing = null)
		{
			if (humanoid == null)
			{
				return(false);
			}
			if (ReachesPoint(point, thing))
			{
				return(true);
			}
			if (reachBlocker != null)
			{
				return(false);
			}
			return(FindPointReach(humanoid.GetEyePoint(), point, thing, true));
		}

		/// <summary>
		/// Checks whether the ray from where the viking's eyes would be to a point to swing its hammer at is clear,
		/// however far off the point is, the way ClearRayTo checks it from where they are - for a spot it hasn't walked to
		/// yet, noting how far those eyes are from the point and what stood in the way (see DescribeReach)
		/// </summary>
		/// <param name="eye">Where its eyes would be</param>
		/// <param name="point">The point</param>
		/// <param name="thing">The thing the point lies on, whose own colliders don't stand in the way, or null</param>
		/// <returns>True when the ray is clear</returns>
		internal bool ClearRayFrom(Vector3 eye, Vector3 point, GameObject thing = null)
		{
			if (humanoid == null)
			{
				return(false);
			}
			reachLimit = HammerReach;
			return(FindPointReach(eye, point, thing, true));
		}

		/// <summary>
		/// Works out whether a viking's eyes reach a point, for ReachesPoint, ClearRayTo and ClearRayFrom, noting how far
		/// the eyes are from it and what stood in the way
		/// </summary>
		/// <param name="eye">Where the eyes are</param>
		/// <param name="point">The point</param>
		/// <param name="thing">The thing the point lies on, or null</param>
		/// <param name="anyDistance">True to look along the ray however far off the point is, false to stop at
		/// HammerReach</param>
		/// <returns>True when it reaches it</returns>
		private bool FindPointReach(Vector3 eye, Vector3 point, GameObject thing, bool anyDistance)
		{
			Vector3 to = point - eye;
			float distance = to.magnitude;
			reachEyeDistance = distance;
			reachBlocker = null;
			reachLaterBlockers = default(LaterBlockers);
			if (!anyDistance && !WithinHammerReach(distance))
			{
				return(false);
			}
			if (distance < 0.01f)
			{
				return(true);
			}
			Transform owner = ((thing != null) ? ReachOwner(thing) : null);
			int count = Physics.RaycastNonAlloc(eye, to / distance, reachHits, distance, ReachMask(), QueryTriggerInteraction.Collide);
			for (int i = 0; i < count; i++)
			{
				reachKinds[i] = ClassifyHit(reachHits[i].collider, owner);
				reachDistances[i] = reachHits[i].distance;
			}
			int first = FirstHit(reachDistances, reachKinds, count);
			if (PointRayReaches(first, reachKinds, reachDistances, distance))
			{
				return(true);
			}
			reachBlocker = reachHits[first].collider;
			return(false);
		}

		/// <summary>
		/// Checks whether a ray to a point reaches it - meeting nothing that counts, the thing the point lies on first, or
		/// something else only within PointReachSlack of the point (see ClearToPoint)
		/// </summary>
		/// <param name="first">The index of the first hit that counts (see FirstHit), or -1 when there's none</param>
		/// <param name="kinds">What each hit met</param>
		/// <param name="distances">How far along the ray each hit lies, in meters</param>
		/// <param name="toPoint">How far the point is from the eyes, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool PointRayReaches(int first, ReachHit[] kinds, float[] distances, float toPoint)
		{
			return(first < 0 || kinds[first] == ReachHit.Thing || ClearToPoint(distances[first], toPoint));
		}

		/// <summary>
		/// What the viking is walking to use, when it last walked toward it, by Time.time, and whether it has gone around
		/// an open leaf between the two, which it does once for each thing it sets out to use (see WalkToReach)
		/// </summary>
		private GameObject reachingFor;
		private float reachingAt;
		private bool reachingAroundLeaf;

		/// <summary>
		/// How long after the viking last walked toward something to use it walking there again counts as setting out
		/// anew, in seconds
		/// </summary>
		private const float ReachingLapse = 1f;

		/// <summary>
		/// Walks the viking toward a spot until it reaches something to use there (see Reaches) - stopping to use it as
		/// soon as it reaches it on the way, going around an open door's leaf that stands between them where its walk ends
		/// (see GoAroundLeafInReach), once each time it sets out, and giving up, setting moveFailed, when its walk ends
		/// without reaching it, as one that stops by it with something else in the way does. A piece in one of the
		/// village's houses is walked to at the spot in the house to use it from, when there's one (see ThingStand), rather
		/// than at the floor or ground nearest it, which can be past the wall it stands against
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="thing">What it uses</param>
		/// <param name="spot">Where on it it uses it, like a smelter's opening, or where it walks to use it</param>
		/// <param name="near">How near the spot it walks, in meters</param>
		/// <returns>True once it reaches the thing, false while it walks there or once it gave up</returns>
		internal bool WalkToReach(float dt, GameObject thing, Vector3 spot, float near)
		{
			if (reachingFor != thing || Time.time - reachingAt > ReachingLapse)
			{
				reachingFor = thing;
				reachingAroundLeaf = false;
			}
			reachingAt = Time.time;
			if (Reaches(thing))
			{
				ai.StopMoving();
				EndLeafWalkInReach();
				return(true);
			}
			StandLook look = ThingStand(thing, spot);
			if (look != null)
			{
				spot = look.Spot;
				near = look.Within;
			}
			if (Go(dt, spot, near, false) && !moveFailed)
			{
				if (!reachingAroundLeaf && GoAroundLeafInReach(thing, spot))
				{
					reachingAroundLeaf = true;
					return(false);
				}
				if (look != null && StepOnTo(thing, spot))
				{
					return(false);
				}
				ai.StopMoving();
				moveFailed = true;
				NoteReachMiss(thing, spot);
			}
			if (look != null && moveFailed)
			{
				look.WalkFailed = true;
			}
			return(false);
		}

		/// <summary>
		/// How near a spot a viking stopped by it steps on to, in meters, for how long it steps on before it gives up,
		/// in seconds (see StepGoesOn), and how long after its last step toward a thing the next one starts that time
		/// over, in seconds (see StepOnTo)
		/// </summary>
		private const float StepOnReach = 0.2f;
		private const float StepOnTime = 2f;
		private const float StepOnLapse = 1f;

		/// <summary>
		/// What the viking last stepped on to reach, and when it started and last did, by Time.time (see StepOnTo)
		/// </summary>
		private GameObject steppingTo;
		private float steppingSince;
		private float steppedAt;

		/// <summary>
		/// Steps the viking on toward the spot it stands at to use something, once its walk has stopped by the spot with
		/// the thing out of reach, since the game stops a walk up to ArriveReach short of its end (see StepGoesOn)
		/// </summary>
		/// <param name="thing">What it uses</param>
		/// <param name="spot">The spot</param>
		/// <returns>True while it steps on, false once it's on the spot or has stepped on long enough</returns>
		private bool StepOnTo(GameObject thing, Vector3 spot)
		{
			if (!StepsOnFor(thing, spot, out Vector3 way))
			{
				return(false);
			}
			ai.MoveTowards(way, false);
			return(true);
		}

		/// <summary>
		/// Steps the viking on toward the spot it stands at to use something, like StepOnTo, but along its path there (see
		/// ClimbToward) - around a pole or wall in between, and never across the open edge of a loft or its stairs - and
		/// only directly over the last ClimbCornerReach, where its path ends by the spot
		/// </summary>
		/// <param name="thing">What it uses</param>
		/// <param name="spot">The spot</param>
		/// <returns>True while it steps on, false once it's on the spot, has stepped on long enough or has no path on</returns>
		private bool StepOnAlongPath(GameObject thing, Vector3 spot)
		{
			if (!StepsOnFor(thing, spot, out Vector3 way))
			{
				return(false);
			}
			if (ClimbToward(spot, false, out Vector3 _))
			{
				return(true);
			}
			if (!climbFound || climbPath.Count == 0 || Utils.DistanceXZ(climbPath[climbPath.Count - 1], spot) > ClimbCornerReach)
			{
				return(false);
			}
			ai.MoveTowards(way, false);
			return(true);
		}

		/// <summary>
		/// Checks whether the viking steps on toward the spot it stands at to use something (see StepGoesOn), noting when
		/// it started and last did
		/// </summary>
		/// <param name="thing">What it uses</param>
		/// <param name="spot">The spot</param>
		/// <param name="way">Set to the way from the viking to the spot, flat on the ground</param>
		/// <returns>True when it does</returns>
		private bool StepsOnFor(GameObject thing, Vector3 spot, out Vector3 way)
		{
			if (steppingTo != thing || Time.time - steppedAt > StepOnLapse)
			{
				steppingTo = thing;
				steppingSince = Time.time;
			}
			steppedAt = Time.time;
			way = spot - transform.position;
			way.y = 0f;
			return(StepGoesOn(way.magnitude, Time.time - steppingSince));
		}

		/// <summary>
		/// Checks whether a viking stopped by the spot it stands at to use something, out of its reach, steps on toward
		/// the spot - while it's more than StepOnReach from it and has stepped on for less than StepOnTime
		/// </summary>
		/// <param name="toSpot">How far it is from the spot, seen from above, in meters</param>
		/// <param name="stepping">How long it has stepped on, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool StepGoesOn(float toSpot, float stepping)
		{
			return(toSpot > StepOnReach && stepping < StepOnTime);
		}

		/// <summary>
		/// Counts a walk that ended where the viking can't reach what it walked to use, and notes in the log what its
		/// reach found there - called right after the Reaches check that failed
		/// </summary>
		/// <param name="thing">What it walked to use</param>
		/// <param name="spot">Where it walked to</param>
		internal void NoteReachMiss(GameObject thing, Vector3 spot)
		{
			NoteReachMiss("use the " + Utils.GetPrefabName(thing), thing.transform.position, spot);
		}

		/// <summary>
		/// Counts a walk that ended where the viking can't reach what it walked to, and notes in the log what its reach
		/// found there - called right after the Reaches or ReachesPoint check that failed
		/// </summary>
		/// <param name="what">What it walked there to do, like "use the piece_chest_wood"</param>
		/// <param name="at">Where what it walked to reach is</param>
		/// <param name="spot">Where it walked to</param>
		private void NoteReachMiss(string what, Vector3 at, Vector3 spot)
		{
			string jobName = ((job != null) ? LogJobName() : "no job");
			TestLog.Count("Walks ended out of reach of what they use, by job", jobName);
			TestLog.Count("Walks ended out of reach of what they use, by why", ReachMissWhy());
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Reach: " + TestLog.Name(humanoid, "F1") + " (" + jobName + ") walked to " + Coords.Of(spot, "F1") + " to " + what + " at " + Coords.Of(at, "F1") + " but can't reach it from there - " + DescribeReach());
			}
		}

		/// <summary>
		/// Finds the point the viking's reach is checked to when it swings its hammer at a point - the point itself, or the
		/// ground's surface over it when it's buried, like the base of a stake wall (see OutOfGround)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The point its reach is checked to</returns>
		private static Vector3 SwingPoint(Vector3 point)
		{
			return((ZoneSystem.instance != null) ? OutOfGround(point, ZoneSystem.instance.GetGroundHeight(point)) : point);
		}

		/// <summary>
		/// Works out where the viking's eyes would be standing at a spot - as high above it as they are above its feet now
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>Where its eyes would be</returns>
		private Vector3 EyesAt(Vector3 spot)
		{
			return(spot + Vector3.up * (humanoid.GetEyePoint().y - transform.position.y));
		}

		/// <summary>
		/// Checks, before the viking walks to a spot to swing its hammer at a point, whether it would reach the point from
		/// there - always when the point is within HammerWalkReach of the eyes it would have there (see EyesAt), whose reach
		/// it checks again on the way, and otherwise only with nothing between those eyes and the point (see ClearRayFrom),
		/// as with a piece high above the spot, like the top of a tower's spire over its floors
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="spot">Where it would walk to</param>
		/// <param name="thing">The thing the point lies on, whose own colliders don't stand in the way, or null</param>
		/// <returns>True when it would</returns>
		internal bool SpotReachesPoint(Vector3 point, Vector3 spot, GameObject thing = null)
		{
			if (humanoid == null)
			{
				return(true);
			}
			Vector3 eye = EyesAt(spot);
			if (Vector3.Distance(eye, point) <= HammerWalkReach)
			{
				return(true);
			}
			return(ClearRayFrom(eye, point, thing));
		}

		/// <summary>
		/// Counts a walk the viking didn't set out on, as it wouldn't reach what it was to swing its hammer at from the
		/// spot it walks to, and notes in the log what the ray from there met - called right after the SpotReachesPoint
		/// check that failed
		/// </summary>
		/// <param name="what">What it would walk there to do, like "swing its hammer at the woodiron_pole"</param>
		/// <param name="at">Where what it would reach is</param>
		/// <param name="spot">Where it would walk to</param>
		internal void NoteSpotMiss(string what, Vector3 at, Vector3 spot)
		{
			string jobName = ((job != null) ? LogJobName() : "no job");
			TestLog.Count("Walks not set out on, out of reach from the spot, by job", jobName);
			TestLog.Count("Walks not set out on, out of reach from the spot, by why", ReachMissWhy());
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Reach: " + TestLog.Name(humanoid, "F1") + " (" + jobName + ") doesn't walk to " + Coords.Of(spot, "F1") + " to " + what + " at " + Coords.Of(at, "F1") + ", as it couldn't reach it from there - " + DescribeReach());
			}
		}

		/// <summary>
		/// Works out whether the viking reaches something, for Reaches and ReachesFrom, noting how far its eyes are from it
		/// and what stood in the way
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="eye">Where its eyes are</param>
		/// <returns>True when it reaches it</returns>
		private bool FindReach(GameObject thing, Vector3 eye)
		{
			reachBlocker = null;
			reachLaterBlockers = default(LaterBlockers);
			float toPosition = Vector3.Distance(thing.transform.position, eye);
			if (!MayReach(toPosition))
			{
				reachEyeDistance = toPosition;
				return(false);
			}
			Transform owner = ReachOwner(thing);
			Vector3 nearest = thing.transform.position;
			Vector3 nearestMiddle = nearest;
			Collider nearestCollider = null;
			float nearestDistance = float.MaxValue;
			Bounds whole = new Bounds(nearest, Vector3.zero);
			bool any = false;
			owner.GetComponentsInChildren(false, reachColliders);
			foreach (Collider collider in reachColliders)
			{
				if (collider == null || !collider.enabled || collider.isTrigger)
				{
					continue;
				}
				Vector3 point = ClosestPointOn(collider, eye);
				float distance = Vector3.Distance(point, eye);
				if (!any)
				{
					whole = collider.bounds;
					any = true;
				}
				else
				{
					whole.Encapsulate(collider.bounds);
				}
				if (distance < nearestDistance)
				{
					nearest = point;
					nearestMiddle = collider.bounds.center;
					nearestCollider = collider;
					nearestDistance = distance;
				}
			}
			reachColliders.Clear();
			if (!any)
			{
				nearestDistance = Vector3.Distance(nearest, eye);
			}
			reachEyeDistance = nearestDistance;
			if (!WithinInteractReach(nearestDistance))
			{
				return(false);
			}
			if (RayReaches(eye, AimPoint(nearest, nearestMiddle, AimInset), owner, out reachBlocker))
			{
				return(true);
			}
			if (any && RayReaches(eye, whole.center, owner, out reachLaterBlockers.Middle))
			{
				reachBlocker = null;
				reachLaterBlockers = default(LaterBlockers);
				return(true);
			}
			// The middle of a side facing the viking is where a player looks at a chest whose top lies under a shelf or
			// another chest, which both rays above pass over from close by. The middle stays in sight of a viking off to
			// one end of the chest, where a wall closing in that end hides the corner nearest it
			if (nearestCollider != null && SideRaysReach(eye, nearestCollider, nearestMiddle, owner))
			{
				reachBlocker = null;
				reachLaterBlockers = default(LaterBlockers);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Finds the point of a collider nearest a point - the nearest point of its bounds for a mesh that isn't convex,
		/// whose own nearest point the physics can't find
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="from">The point</param>
		/// <returns>The nearest point</returns>
		private static Vector3 ClosestPointOn(Collider collider, Vector3 from)
		{
			MeshCollider mesh = collider as MeshCollider;
			return((mesh != null && !mesh.convex) ? collider.bounds.ClosestPoint(from) : collider.ClosestPoint(from));
		}

		/// <summary>
		/// Casts a ray from the viking's eyes to the middle of each side of a collider that faces it (see FacingSides), at
		/// the height of the collider's middle, and checks whether one meets the thing first, noting what each met in its
		/// way for the log (see LaterBlockers). Each side's middle is found by a ray in from outside it, which lands at
		/// that height even on a side that leans back, like a chest's front
		/// </summary>
		/// <param name="eye">Where the viking's eyes are</param>
		/// <param name="collider">The collider</param>
		/// <param name="middle">The collider's middle</param>
		/// <param name="owner">The transform the thing's colliders lie under</param>
		/// <returns>True when a ray reaches the thing</returns>
		private bool SideRaysReach(Vector3 eye, Collider collider, Vector3 middle, Transform owner)
		{
			Transform turn = collider.transform;
			int count = FacingSides(turn.right, turn.forward, eye - middle, out Vector3 first, out Vector3 second);
			float far = collider.bounds.extents.magnitude + 1f;
			for (int i = 0; i < count; i++)
			{
				Vector3 side = ((i == 0) ? first : second);
				if (!collider.Raycast(new Ray(middle + side * far, -side), out RaycastHit hit, far))
				{
					continue;
				}
				bool reached = RayReaches(eye, AimPoint(hit.point, middle, AimInset), owner, out Collider blocker);
				if (i == 0)
				{
					reachLaterBlockers.Side = blocker;
				}
				else
				{
					reachLaterBlockers.OtherSide = blocker;
				}
				if (reached)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the sides of a collider that face the viking - of its right, left, front and back, seen from above, those
		/// the way from its middle to the viking leans toward, the one it leans toward more first
		/// </summary>
		/// <param name="right">The collider's right</param>
		/// <param name="forward">The collider's forward</param>
		/// <param name="toward">The way from the collider's middle to the viking's eyes</param>
		/// <param name="first">Given the side the way leans toward more, level and of length 1</param>
		/// <param name="second">Given the other side it leans toward, when there is one</param>
		/// <returns>How many sides face the viking - 0, 1 or 2</returns>
		internal static int FacingSides(Vector3 right, Vector3 forward, Vector3 toward, out Vector3 first, out Vector3 second)
		{
			first = Vector3.zero;
			second = Vector3.zero;
			right.y = 0f;
			forward.y = 0f;
			toward.y = 0f;
			if (right.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
			{
				return(0);
			}
			right.Normalize();
			forward.Normalize();
			float across = Vector3.Dot(toward, right);
			float ahead = Vector3.Dot(toward, forward);
			Vector3 end = ((across >= 0f) ? right : -right);
			Vector3 front = ((ahead >= 0f) ? forward : -forward);
			across = Mathf.Abs(across);
			ahead = Mathf.Abs(ahead);
			if (across <= 0f && ahead <= 0f)
			{
				return(0);
			}
			first = ((ahead >= across) ? front : end);
			if (across <= 0f || ahead <= 0f)
			{
				return(1);
			}
			second = ((ahead >= across) ? end : front);
			return(2);
		}

		/// <summary>
		/// Finds what a reach ray's hits on a thing belong to - the thing itself, or the object holding its ZNetView when
		/// it has no collider of its own, like the box of a cart that only the cart's colliders surround
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <returns>The transform its colliders lie under</returns>
		private static Transform ReachOwner(GameObject thing)
		{
			if (thing.GetComponentInChildren<Collider>() != null)
			{
				return(thing.transform);
			}
			ZNetView view = thing.GetComponentInParent<ZNetView>();
			return((view != null) ? view.transform : thing.transform);
		}

		/// <summary>
		/// Casts a ray from the viking's eyes toward a point on a thing and checks whether the first thing it meets that
		/// counts (see ClassifyHit and FirstHit) is the thing, or nothing is
		/// </summary>
		/// <param name="eye">Where the viking's eyes are</param>
		/// <param name="aim">The point</param>
		/// <param name="owner">The transform the thing's colliders lie under</param>
		/// <param name="blocker">Given what the ray met first in its way, or null when it reaches the thing</param>
		/// <returns>True when the ray reaches the thing</returns>
		private bool RayReaches(Vector3 eye, Vector3 aim, Transform owner, out Collider blocker)
		{
			blocker = null;
			Vector3 to = aim - eye;
			float distance = to.magnitude;
			if (distance < 0.01f)
			{
				return(true);
			}
			int count = Physics.RaycastNonAlloc(eye, to / distance, reachHits, distance + RayOvershoot, ReachMask(), QueryTriggerInteraction.Collide);
			for (int i = 0; i < count; i++)
			{
				reachKinds[i] = ClassifyHit(reachHits[i].collider, owner);
				reachDistances[i] = reachHits[i].distance;
			}
			int first = FirstHit(reachDistances, reachKinds, count);
			if (first >= 0 && reachKinds[first] == ReachHit.Blocker)
			{
				blocker = reachHits[first].collider;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Works out what a reach ray met - the thing itself, something to look past (the viking itself, a trigger that
		/// isn't the thing's, another crop, plant or item lying about, which a viking reaches past into a field or a
		/// heap of loot, one of the cooking stations the check looks past, a hanging decoration, or a crafting station or
		/// its upgrade when the ray is to where something is to be built), or something in the way
		/// </summary>
		/// <param name="collider">The collider it met</param>
		/// <param name="owner">The transform the thing's colliders lie under, or null when the ray is to a point where
		/// something is to be built</param>
		/// <returns>What it met</returns>
		private ReachHit ClassifyHit(Collider collider, Transform owner)
		{
			if (collider == null)
			{
				return(ReachHit.Skip);
			}
			if (owner != null && collider.transform.IsChildOf(owner))
			{
				return(ReachHit.Thing);
			}
			if (collider.isTrigger || collider.transform.IsChildOf(humanoid.transform))
			{
				return(ReachHit.Skip);
			}
			if (collider.GetComponentInParent<Pickable>() != null || collider.GetComponentInParent<ItemDrop>() != null)
			{
				return(ReachHit.Skip);
			}
			if (reachPast != null)
			{
				CookingStation station = collider.GetComponentInParent<CookingStation>();
				if (station != null && reachPast.Contains(station))
				{
					return(ReachHit.Skip);
				}
			}
			Piece piece = collider.GetComponentInParent<Piece>();
			if (piece != null && HangsForShow(piece.m_comfortGroup))
			{
				return(ReachHit.Skip);
			}
			if (owner == null && piece != null && IsStationPiece(piece))
			{
				return(ReachHit.Skip);
			}
			return(ReachHit.Blocker);
		}

		/// <summary>
		/// Checks whether a piece is a crafting station, like a workbench, or an upgrade of one, which a viking looks past
		/// to where it builds, as a player's camera sees over them
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsStationPiece(Piece piece)
		{
			return(piece.GetComponentInChildren<CraftingStation>() != null || piece.GetComponentInChildren<StationExtension>() != null);
		}

		/// <summary>
		/// Checks whether a piece only hangs there for show, going by its comfort group - a garland, fairy lights,
		/// mistletoe, a crown, a banner or a cloth hanging, which a viking reaches past. Their layers can't tell them
		/// apart, since walls and the parts of stations a viking uses lie on the same ones
		/// </summary>
		/// <param name="group">The piece's comfort group</param>
		/// <returns>True when it does</returns>
		internal static bool HangsForShow(Piece.ComfortGroup group)
		{
			return(group == Piece.ComfortGroup.Garland || group == Piece.ComfortGroup.Banner);
		}

		/// <summary>
		/// Gets the layers a reach ray looks along (see reachMask), working them out the first time
		/// </summary>
		/// <returns>The layer mask</returns>
		private static int ReachMask()
		{
			if (reachMask == 0)
			{
				reachMask = LayerMask.GetMask("item", "piece", "piece_nonsolid", "Default", "static_solid", "Default_small", "terrain", "vehicle");
			}
			return(reachMask);
		}

		/// <summary>
		/// Checks whether something lies within the reach of a viking's eyes (see InteractReach)
		/// </summary>
		/// <param name="eyeDistance">How far its nearest point is from the eyes, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool WithinInteractReach(float eyeDistance)
		{
			return(eyeDistance <= InteractReach);
		}

		/// <summary>
		/// Checks whether a point to swing a hammer at lies within the reach of a viking's eyes (see HammerReach)
		/// </summary>
		/// <param name="eyeDistance">How far the point is from the eyes, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool WithinHammerReach(float eyeDistance)
		{
			return(eyeDistance <= HammerReach);
		}

		/// <summary>
		/// Checks whether something may lie within the reach of a viking's eyes, going by its position alone - so the
		/// reach to something far off is ruled out without looking at its colliders or casting a ray (see ReachThingSize)
		/// </summary>
		/// <param name="eyeToPosition">How far its position is from the eyes, in meters</param>
		/// <returns>True when it may</returns>
		internal static bool MayReach(float eyeToPosition)
		{
			return(eyeToPosition <= InteractReach + ReachThingSize);
		}

		/// <summary>
		/// Checks whether a chest stands near enough a viking's feet for it to use the chest (see ChestCloseReach)
		/// </summary>
		/// <param name="feetDistance">How far the chest stands from the viking's feet, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool WithinChestClose(float feetDistance)
		{
			return(feetDistance <= ChestCloseReach);
		}

		/// <summary>
		/// Finds the first hit of a ray that counts - the nearest that isn't something to look past
		/// </summary>
		/// <param name="distances">How far along the ray each hit lies, in meters, in no order</param>
		/// <param name="kinds">What each hit met</param>
		/// <param name="count">How many hits there are</param>
		/// <returns>The hit's index, or -1 when none counts</returns>
		internal static int FirstHit(float[] distances, ReachHit[] kinds, int count)
		{
			int first = -1;
			for (int i = 0; i < count; i++)
			{
				if (kinds[i] == ReachHit.Skip)
				{
					continue;
				}
				if (first < 0 || distances[i] < distances[first])
				{
					first = i;
				}
			}
			return(first);
		}

		/// <summary>
		/// Checks whether a ray to a point to build at is clear - meeting nothing that counts, or only something within
		/// PointReachSlack of the point, like the floor the piece stands on
		/// </summary>
		/// <param name="firstHit">How far along the ray the first hit that counts lies, in meters, or float.MaxValue
		/// when there's none</param>
		/// <param name="toPoint">How far the point is from the eyes, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool ClearToPoint(float firstHit, float toPoint)
		{
			return(firstHit >= toPoint - PointReachSlack);
		}

		/// <summary>
		/// Raises a buried point to the ground's surface. On a slope, a ray to a buried point can meet the ground more than
		/// PointReachSlack short of it, even from right beside it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="ground">The height of the ground there</param>
		/// <returns>The point on the surface, or the point itself when it isn't buried</returns>
		internal static Vector3 OutOfGround(Vector3 point, float ground)
		{
			point.y = Mathf.Max(point.y, ground);
			return(point);
		}

		/// <summary>
		/// Moves the point a reach ray aims at in from the nearest point of a collider toward the collider's middle
		/// </summary>
		/// <param name="nearest">The nearest point</param>
		/// <param name="middle">The collider's middle</param>
		/// <param name="inset">How far to move it, in meters - no farther than the middle</param>
		/// <returns>The point to aim at</returns>
		internal static Vector3 AimPoint(Vector3 nearest, Vector3 middle, float inset)
		{
			Vector3 toward = middle - nearest;
			float distance = toward.magnitude;
			if (distance <= inset)
			{
				return(middle);
			}
			return(nearest + toward * (inset / distance));
		}

		/// <summary>
		/// Describes for the log what the viking's last reach check found - how far its eyes were from the thing, and what
		/// each ray met first in its way (see LaterRaysNote) or that it was past how far the check reached
		/// </summary>
		/// <returns>The words, like "its eyes 2.1m from it, the ray hitting first the wood_beam_26 at (...), the ray to its
		/// middle the wood_floor at (...)"</returns>
		private string DescribeReach()
		{
			string eyes = "its eyes " + reachEyeDistance.ToString("F1") + "m from it";
			if (reachBlocker != null)
			{
				return(eyes + ", the ray hitting first " + BlockerNote(reachBlocker) + LaterRaysNote(BlockerNote(reachLaterBlockers.Middle), BlockerNote(reachLaterBlockers.Side), BlockerNote(reachLaterBlockers.OtherSide)));
			}
			if (reachEyeDistance > reachLimit)
			{
				return(eyes + ", past the " + reachLimit.ToString("F0") + "m it reaches");
			}
			return(eyes + ", nothing in the ray's way");
		}

		/// <summary>
		/// Names for the log what a reach ray met first in its way
		/// </summary>
		/// <param name="blocker">Its collider, or null when the ray met nothing or wasn't cast</param>
		/// <returns>The words, like "the wood_beam_26 at (...)", or null</returns>
		private static string BlockerNote(Collider blocker)
		{
			return((blocker != null) ? "the " + BlockerName(blocker) + " at " + Coords.Of(ReachBlockerAt(blocker), "F1") : null);
		}

		/// <summary>
		/// Words for the log naming what the later rays of a reach check to a thing met first in their way (see
		/// LaterBlockers), each left out when its ray wasn't cast
		/// </summary>
		/// <param name="middle">What the ray to the thing's middle met, or null</param>
		/// <param name="side">What the ray to the middle of the side facing the viking most met, or null</param>
		/// <param name="otherSide">What the ray to the middle of the other side facing it met, or null</param>
		/// <returns>The words, like ", the ray to its middle the wood_floor at (...), to its facing side's middle the
		/// wood_wall_half at (...)", or "" when none was cast</returns>
		internal static string LaterRaysNote(string middle, string side, string otherSide)
		{
			string note = "";
			if (middle != null)
			{
				note += ", the ray to its middle " + middle;
			}
			if (side != null)
			{
				note += ", to its facing side's middle " + side;
			}
			if (otherSide != null)
			{
				note += ", to its other facing side's middle " + otherSide;
			}
			return(note);
		}

		/// <summary>
		/// Says for the totals why the viking's last reach check failed
		/// </summary>
		/// <returns>The words, like "ray blocked by wood_beam_26" or "out of the 3.5m reach"</returns>
		private string ReachMissWhy()
		{
			if (reachBlocker != null)
			{
				return("ray blocked by " + BlockerName(reachBlocker));
			}
			return((reachEyeDistance > reachLimit) ? "out of the " + reachLimit.ToString("0.#") + "m reach" : "ray clear");
		}

		/// <summary>
		/// Finds where what stood in a reach ray's way stands, for the log - its piece, or the middle of its collider when
		/// it isn't a piece's
		/// </summary>
		/// <param name="blocker">Its collider</param>
		/// <returns>The position</returns>
		private static Vector3 ReachBlockerAt(Collider blocker)
		{
			Piece piece = blocker.GetComponentInParent<Piece>();
			return((piece != null) ? piece.transform.position : blocker.bounds.center);
		}
	}
}
