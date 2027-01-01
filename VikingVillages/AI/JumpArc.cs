using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a viking can jump to the way a player does - up onto a ledge, down off one or across a gap - landing
	/// on the navmesh within reach of its jump, on ground it can stand on, with room for its body all along the jump
	/// </summary>
	internal static class JumpArc
	{
		/// <summary>
		/// The highest above a viking's feet it jumps up onto, and the farthest below them it jumps down to, in meters -
		/// a ledge it clears with a fence jump's height to spare (see VillageLife.HopHeight), and a drop short of the one
		/// the vikings never step off (see Ledges.SafeDrop)
		/// </summary>
		internal const float UpMost = 1.2f;
		internal const float DropMost = 1.8f;

		/// <summary>
		/// How far a rise has to be for the navmesh not to step up or down it on its own, in meters - the humanoids'
		/// climb (see Pathfinding.SetupAgents)
		/// </summary>
		internal const float LeastRise = 0.3f;

		/// <summary>
		/// The nearest and farthest a jump lands from where it's taken, seen from above, and how far apart the spots
		/// between are looked at, in meters
		/// </summary>
		internal const float NearestReach = 0.6f;
		internal const float FarthestReach = 2.25f;
		private const float ReachStep = 0.25f;

		/// <summary>
		/// How far above the highest the ground is looked for from, and how far from the ground found the navmesh can
		/// be, in meters
		/// </summary>
		private const float LookAbove = 0.5f;
		internal const float SnapReach = 0.5f;

		/// <summary>
		/// The body whose room is checked along the jump, in meters - narrower than a viking's own, since the navmesh
		/// keeps its paths 0.4m back from walls and drops - how high its feet have to clear the higher of the
		/// two ends on the way across, and how far above the ground at either end its body starts, past the slope of the
		/// ground under it
		/// </summary>
		internal const float BodyRadius = 0.25f;
		internal const float BodyHeight = 1.8f;
		internal const float ArcClearance = 0.3f;
		internal const float StepClearance = 0.35f;

		/// <summary>
		/// The steepest the ground a jump lands on can be, in degrees, so a viking doesn't land on the side of a rock and
		/// slide off it
		/// </summary>
		private const float SteepestGround = 50f;

		/// <summary>
		/// What a jump costs a viking's paths, as meters of walking - so it walks around when that's no longer than this
		/// </summary>
		internal const float JumpCost = 8f;

		/// <summary>
		/// The heights above a viking's feet the face of a ledge it jumps up onto is looked for at, in meters, the
		/// lowest last
		/// </summary>
		private static readonly float[] FaceHeights = { 0.4f, 0.2f };

		/// <summary>
		/// How far apart the ground is looked at for the edge a jump down or across is taken from, in meters
		/// </summary>
		private const float EdgeStep = 0.1f;

		/// <summary>
		/// How far above a viking's feet the ground for the edge a jump down or across is taken from is looked down for
		/// from, in meters - above a step up it walks, but below a roof over it
		/// </summary>
		private const float EdgeLookAbove = 0.5f;

		/// <summary>
		/// The surfaces found under a spot the ground is looked for at (see GroundUnder), reused from one look to the next
		/// </summary>
		private static readonly RaycastHit[] groundHits = new RaycastHit[16];

		/// <summary>
		/// The surfaces found under a spot the jump could land on, and the layers of what's solid, looked up on first use
		/// </summary>
		private static readonly RaycastHit[] hits = new RaycastHit[16];
		private static int solidMask;

		/// <summary>
		/// Gets the layers of what's solid to a viking's body and can be stood on
		/// </summary>
		/// <returns>The layers, as a mask</returns>
		internal static int SolidMask()
		{
			if (solidMask == 0)
			{
				solidMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return(solidMask);
		}

		/// <summary>
		/// Finds the nearest spot on the navmesh a viking can jump to from where it stands, the way it faces - one it
		/// can't walk to straight across the navmesh, on ground it can land on (see Landable) that isn't too steep,
		/// within UpMost above and DropMost below its feet, from NearestReach to FarthestReach out, with room for its
		/// body all along the jump (see Clear). The navmesh spot found near the ground is checked too (see
		/// LandableUnder), since the navmesh on top of a bed lies within SnapReach of the floor beside it
		/// </summary>
		/// <param name="feet">Where it takes off</param>
		/// <param name="from">The navmesh under it, to tell whether it could walk there instead</param>
		/// <param name="onMesh">Whether it has navmesh under it - without, every spot counts as one it can't walk to</param>
		/// <param name="direction">The way it jumps</param>
		/// <param name="filter">The navmesh it walks on and the areas it crosses</param>
		/// <param name="up">How fast its jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="landing">Set to the spot on the navmesh it lands on</param>
		/// <returns>True when it found one</returns>
		internal static bool FindLanding(Vector3 feet, Vector3 from, bool onMesh, Vector3 direction, NavMeshQueryFilter filter, float up, float gravity, out Vector3 landing)
		{
			landing = feet;
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			direction.Normalize();
			int mask = SolidMask();
			float lookDown = UpMost + LookAbove + DropMost + SnapReach;
			for (float along = NearestReach; along <= FarthestReach + 0.01f; along += ReachStep)
			{
				Vector3 column = feet + direction * along;
				Vector3 top = new Vector3(column.x, feet.y + UpMost + LookAbove, column.z);
				int count = Physics.RaycastNonAlloc(top, Vector3.down, hits, lookDown, mask, QueryTriggerInteraction.Ignore);
				SortByDistance(hits, count);
				for (int i = 0; i < count; i++)
				{
					RaycastHit hit = hits[i];
					if (!InReach(hit.point.y - feet.y) || !FlatEnough(hit.normal.y) || !Landable(hit.collider))
					{
						continue;
					}
					if (!NavMesh.SamplePosition(hit.point, out NavMeshHit spot, SnapReach, filter) || Mathf.Abs(spot.position.y - hit.point.y) > SnapReach)
					{
						continue;
					}
					Vector3 point = spot.position;
					if (!InReach(point.y - feet.y) || !Ahead(feet, direction, point) || !LandableUnder(point))
					{
						continue;
					}
					bool walks = (onMesh && !NavMesh.Raycast(from, point, out NavMeshHit _, filter));
					if (!NeedsJump(point.y - feet.y, walks) || !Clear(feet, point, up, gravity))
					{
						continue;
					}
					landing = point;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Sorts the first of a list of hits by how far along the look they were found, nearest first
		/// </summary>
		/// <param name="found">The hits</param>
		/// <param name="count">How many of them were found</param>
		private static void SortByDistance(RaycastHit[] found, int count)
		{
			for (int i = 1; i < count; i++)
			{
				RaycastHit hit = found[i];
				int j = i - 1;
				while (j >= 0 && found[j].distance > hit.distance)
				{
					found[j + 1] = found[j];
					j--;
				}
				found[j + 1] = hit;
			}
		}

		/// <summary>
		/// Checks whether a viking's body has room all along a jump from one spot to another - rising straight up from
		/// where it takes off until its feet clear the higher of the two by ArcClearance (see Apex), across at that height,
		/// and straight down onto where it lands, and above that height all along the way the jump carries it (see
		/// ClearAbove)
		/// </summary>
		/// <param name="from">Where it takes off</param>
		/// <param name="to">Where it lands</param>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <returns>True when there's room</returns>
		internal static bool Clear(Vector3 from, Vector3 to, float up, float gravity)
		{
			int mask = SolidMask();
			float apex = Apex(from.y, to.y);
			if (Physics.CheckCapsule(new Vector3(from.x, from.y + StepClearance + BodyRadius, from.z), new Vector3(from.x, apex + BodyHeight - BodyRadius, from.z), BodyRadius, mask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			Vector3 across = to - from;
			across.y = 0f;
			float length = across.magnitude;
			if (length > 0.01f && Physics.CapsuleCast(new Vector3(from.x, apex + BodyRadius, from.z), new Vector3(from.x, apex + BodyHeight - BodyRadius, from.z), BodyRadius, across / length, length, mask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			if (Physics.CheckCapsule(new Vector3(to.x, to.y + StepClearance + BodyRadius, to.z), new Vector3(to.x, apex + BodyHeight - BodyRadius, to.z), BodyRadius, mask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			return(ClearAbove(from, to, up, gravity, apex));
		}

		/// <summary>
		/// Checks whether a viking's body has room along the part of a jump that carries its feet above a height, looked at
		/// every BodyStep seconds (see ArcFeet). Every jump goes up with all its force, however near or low it lands, so
		/// the head can meet the wall over a doorway the body would fit through
		/// </summary>
		/// <param name="from">Where it takes off</param>
		/// <param name="to">Where it lands</param>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="above">The height its feet have to be above for its room to be checked</param>
		/// <returns>True when there's room, false as well when the jump never gets as high as where it lands</returns>
		private static bool ClearAbove(Vector3 from, Vector3 to, float up, float gravity, float above)
		{
			float time = FlightTime(up, gravity, to.y - from.y);
			if (time <= 0f)
			{
				return(false);
			}
			int mask = SolidMask();
			int steps = Mathf.CeilToInt(time / BodyStep);
			for (int i = 1; i < steps; i++)
			{
				Vector3 feet = ArcFeet(from, to, up, gravity, time, time * i / steps);
				if (feet.y > above && Physics.CheckCapsule(feet + Vector3.up * BodyRadius, feet + Vector3.up * (BodyHeight - BodyRadius), BodyRadius, mask, QueryTriggerInteraction.Ignore))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out where a jumping viking's feet are at a moment of its jump - carried across evenly, and up and down by
		/// the jump's push and gravity
		/// </summary>
		/// <param name="from">Where it takes off</param>
		/// <param name="to">Where it lands</param>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="time">How long the jump is in the air, in seconds, more than 0 (see FlightTime)</param>
		/// <param name="at">How long after it takes off, in seconds</param>
		/// <returns>Where its feet are</returns>
		internal static Vector3 ArcFeet(Vector3 from, Vector3 to, float up, float gravity, float time, float at)
		{
			Vector3 feet = Vector3.Lerp(from, to, at / time);
			feet.y = from.y + up * at - gravity * at * at / 2f;
			return(feet);
		}

		/// <summary>
		/// Checks whether a viking can stand on what's under it after a jump - the terrain, a rock or a building piece it
		/// would jump over (see VillageLife.Hoppable), never a roof, a beam, a chest, a bed, a crafting station or other
		/// furniture, or a feast set out on a table, which would leave it stuck on top
		/// </summary>
		/// <param name="collider">What it would stand on</param>
		/// <returns>True when it can</returns>
		internal static bool Standable(Collider collider)
		{
			if (collider == null)
			{
				return(false);
			}
			if (collider.GetComponentInParent<WearNTear>() == null)
			{
				return(true);
			}
			return(VillageLife.Hoppable(collider));
		}

		/// <summary>
		/// Checks whether a viking can stand on what's under a spot (see Standable)
		/// </summary>
		/// <param name="spot">The spot, on the ground</param>
		/// <returns>True when it can</returns>
		internal static bool StandableUnder(Vector3 spot)
		{
			return(SolidUnder(spot, out Collider found) && Standable(found));
		}

		/// <summary>
		/// Finds what's solid under a spot on the ground, within SnapReach of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="found">Set to the collider under it, or null with none</param>
		/// <returns>True when there's something</returns>
		private static bool SolidUnder(Vector3 spot, out Collider found)
		{
			bool solid = Physics.Raycast(spot + Vector3.up * SnapReach, Vector3.down, out RaycastHit hit, SnapReach * 2f, SolidMask(), QueryTriggerInteraction.Ignore);
			found = (solid ? hit.collider : null);
			return(solid);
		}

		/// <summary>
		/// Checks whether a viking's jump can land on something - anything it can stand on (see Standable) but the top of a
		/// stone fence, a strip of navmesh with no way on from it
		/// </summary>
		/// <param name="collider">What it would land on</param>
		/// <returns>True when it can</returns>
		private static bool Landable(Collider collider)
		{
			return(Standable(collider) && StoneFence(collider) == null);
		}

		/// <summary>
		/// Checks whether a viking's jump can land on what's under a spot (see Landable)
		/// </summary>
		/// <param name="spot">The spot, on the navmesh</param>
		/// <returns>True when it can</returns>
		private static bool LandableUnder(Vector3 spot)
		{
			return(SolidUnder(spot, out Collider found) && Landable(found));
		}

		/// <summary>
		/// Finds the stone fence a collider is part of (see StoneFenceName)
		/// </summary>
		/// <param name="collider">The collider, or null</param>
		/// <returns>The fence, or null when it's part of none</returns>
		internal static WearNTear StoneFence(Collider collider)
		{
			WearNTear piece = ((collider != null) ? collider.GetComponentInParent<WearNTear>() : null);
			return((piece != null && StoneFenceName(Utils.GetPrefabName(piece.gameObject))) ? piece : null);
		}

		/// <summary>
		/// Checks whether a building piece's name is the stone fence's, which stands around fields and some pens - thick
		/// enough for navmesh along its top, which a viking up there can't step down off
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool StoneFenceName(string name)
		{
			return(name == FarmFields.FencePrefab);
		}

		/// <summary>
		/// Finds how high the ground is under a spot near a viking - the highest it can stand on (see Standable), looked
		/// down for from a height near its feet rather than from the sky, so a roof over the spot isn't taken for ground,
		/// and a roof under it, which it would slide off, is passed over
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <param name="from">How high it's looked down from</param>
		/// <param name="depth">How far down it's looked</param>
		/// <param name="found">Set to the ground's collider, or null with none in reach</param>
		/// <returns>The ground's height, or the bottom of the look with none in reach</returns>
		internal static float GroundUnder(Vector3 spot, float from, float depth, out Collider found)
		{
			found = null;
			Vector3 top = new Vector3(spot.x, from, spot.z);
			int count = Physics.RaycastNonAlloc(top, Vector3.down, groundHits, depth, SolidMask(), QueryTriggerInteraction.Ignore);
			SortByDistance(groundHits, count);
			for (int i = 0; i < count; i++)
			{
				if (Standable(groundHits[i].collider))
				{
					found = groundHits[i].collider;
					return(groundHits[i].point.y);
				}
			}
			return(from - depth);
		}

		/// <summary>
		/// Finds where a viking jumping from one spot to another meets what it jumps - the face of the ledge it jumps up
		/// onto, at its knees or lower, or the edge of the ground it jumps down or across from, where the ground first
		/// lies LeastRise below its feet, looked for under any roof over it (see GroundUnder) - and how high that stands
		/// above its feet, for its jump (see VillageLife.StartAimedJump)
		/// </summary>
		/// <param name="feet">Where it takes off</param>
		/// <param name="landing">Where it lands</param>
		/// <param name="face">Set to where it meets what it jumps, at its feet's height</param>
		/// <param name="top">Set to how high what it jumps stands above its feet, in meters</param>
		internal static void FindFace(Vector3 feet, Vector3 landing, out Vector3 face, out float top)
		{
			Vector3 direction = landing - feet;
			direction.y = 0f;
			float length = direction.magnitude;
			direction = ((length > 0.01f) ? direction / length : Vector3.forward);
			float rise = landing.y - feet.y;
			top = Mathf.Max(0f, rise);
			if (rise >= LeastRise)
			{
				foreach (float height in FaceHeights)
				{
					if (Physics.Raycast(feet + Vector3.up * height, direction, out RaycastHit hit, length, SolidMask(), QueryTriggerInteraction.Ignore))
					{
						face = new Vector3(hit.point.x, feet.y, hit.point.z);
						return;
					}
				}
			}
			for (float along = EdgeStep; along < length; along += EdgeStep)
			{
				Vector3 point = feet + direction * along;
				if (GroundUnder(point, feet.y + EdgeLookAbove, EdgeLookAbove + LeastRise + EdgeStep, out Collider _) < feet.y - LeastRise)
				{
					face = new Vector3(point.x, feet.y, point.z);
					return;
				}
			}
			face = feet + direction * (length / 2f);
			face.y = feet.y;
		}

		/// <summary>
		/// Checks whether a spot lies within a jump's reach above or below a viking's feet
		/// </summary>
		/// <param name="rise">How far above its feet the spot lies, in meters, less than 0 below</param>
		/// <returns>True when it does</returns>
		internal static bool InReach(float rise)
		{
			return(rise <= UpMost && rise >= -DropMost);
		}

		/// <summary>
		/// Checks whether ground is flat enough to land on - no steeper than SteepestGround
		/// </summary>
		/// <param name="normalUp">How much the ground's normal points up, from 0 for a wall to 1 for flat ground</param>
		/// <returns>True when it is</returns>
		internal static bool FlatEnough(float normalUp)
		{
			return(normalUp >= Mathf.Cos(SteepestGround * Mathf.Deg2Rad));
		}

		/// <summary>
		/// Checks whether a spot lies out in front of where a viking takes off, the way it jumps - from most of
		/// NearestReach out, to no farther than FarthestReach and the navmesh's slack past it, seen from above
		/// </summary>
		/// <param name="feet">Where it takes off</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		internal static bool Ahead(Vector3 feet, Vector3 direction, Vector3 point)
		{
			Vector3 offset = point - feet;
			offset.y = 0f;
			return(Vector3.Dot(offset, direction) >= NearestReach * 0.75f && offset.magnitude <= FarthestReach + SnapReach);
		}

		/// <summary>
		/// Checks whether a spot takes a jump to get to - it lies too far above or below to step, or it can't be walked
		/// to straight across the navmesh, as across a gap
		/// </summary>
		/// <param name="rise">How far above the feet the spot lies, in meters, less than 0 below</param>
		/// <param name="walks">Whether it can be walked to straight across the navmesh</param>
		/// <returns>True when it does</returns>
		internal static bool NeedsJump(float rise, bool walks)
		{
			return(Mathf.Abs(rise) >= LeastRise || !walks);
		}

		/// <summary>
		/// Works out how high a viking's feet have to clear the way across in a jump from one height to another -
		/// ArcClearance above the higher, which every jump rises past (see ClearAbove)
		/// </summary>
		/// <param name="from">The height it takes off from</param>
		/// <param name="to">The height it lands at</param>
		/// <returns>The height</returns>
		internal static float Apex(float from, float to)
		{
			return(Mathf.Max(from, to) + ArcClearance);
		}

		/// <summary>
		/// Works out how long a jump is in the air before it comes down to a height - going up at a speed against gravity
		/// and coming down to that height on its way down - or 0 when it never gets that high
		/// </summary>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="rise">How far above where it's taken it comes down, in meters, less than 0 below</param>
		/// <returns>The time, in seconds</returns>
		internal static float FlightTime(float up, float gravity, float rise)
		{
			float spare = up * up - 2f * gravity * rise;
			if (gravity <= 0f || spare < 0f)
			{
				return(0f);
			}
			return((up + Mathf.Sqrt(spare)) / gravity);
		}

		/// <summary>
		/// The fastest anyone on the ground moves up a slope, in meters a second, as the game holds a player to (see
		/// Character.UpdateWalking), and how many times an aimed jump is worked out over, each from how fast the last goes up
		/// </summary>
		private const float ClimbMost = 3f;
		private const int AimRounds = 8;

		/// <summary>
		/// Works out how a viking has to be moving along the ground as it jumps to come down on a spot. The game's jump
		/// (see Character.Jump) pushes halfway between straight up and straight out from the ground, making the speed that
		/// way the jump's force, and forward on top. So on a slope it throws the viking downhill, and the viking moves up the
		/// slope as it jumps to make up for it, the way a player does. It moves back when the push forward alone would carry
		/// it past the spot. A jump that never gets as high as the spot takes the push forward alone
		/// </summary>
		/// <param name="direction">The way to the spot, level and of length 1</param>
		/// <param name="distance">How far away the spot is, seen from above, in meters</param>
		/// <param name="rise">How far above where it takes off the spot is, in meters, less than 0 below</param>
		/// <param name="ground">The way the ground under it faces, of length 1</param>
		/// <param name="force">How hard the jump pushes, in meters a second</param>
		/// <param name="forward">How fast the jump pushes it forward, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="most">The fastest it can move, in meters a second</param>
		/// <param name="needs">Set to how fast it has to move toward the spot in the air, in meters a second</param>
		/// <returns>How it has to move, along the ground</returns>
		internal static Vector3 AimVelocity(Vector3 direction, float distance, float rise, Vector3 ground, float force, float forward, float gravity, float most, out float needs)
		{
			Vector3 downhill = new Vector3(ground.x, 0f, ground.z);
			float steep = Mathf.Max(ground.y, 0.1f);
			// The jump pushes along the ground's normal and straight up added together, which is this long
			float length = Mathf.Sqrt(2f * (1f + steep));
			float up = force;
			Vector3 velocity = Vector3.zero;
			needs = forward;
			for (int i = 0; i < AimRounds; i++)
			{
				float time = FlightTime(up, gravity, rise);
				needs = ((time > 0f) ? distance / time : forward);
				Vector3 across = direction * (needs - forward) - downhill * (force / length);
				// Moving up the slope takes speed off the jump's push downhill as well
				float along = Vector3.Dot(across, downhill) / (1f + (1f - steep) / (2f * steep));
				across -= downhill * (along / (length * length * steep));
				velocity = new Vector3(across.x, -along / steep, across.z);
				float pushed = -along / (length * steep);
				up = velocity.y + (1f + steep) / length * (force - pushed);
			}
			if (velocity.y > ClimbMost)
			{
				velocity *= ClimbMost / velocity.y;
			}
			return(Vector3.ClampMagnitude(velocity, most));
		}

		/// <summary>
		/// How far a jumping viking's body can brush into someone else's without them counting as in its way, in meters,
		/// and how far apart in time its body is looked at along the jump, in seconds
		/// </summary>
		private const float BrushPast = 0.1f;
		private const float BodyStep = 0.04f;

		/// <summary>
		/// Checks whether someone stands in the way of a viking's jump - its body meeting theirs, at their height, on the
		/// way or where it lands. Someone it stands against as it takes off only counts when the jump takes it nearer
		/// them, and someone it passes over or under doesn't
		/// </summary>
		/// <param name="feet">Where it takes off</param>
		/// <param name="landing">Where it lands</param>
		/// <param name="up">How fast the jump goes up, in meters a second</param>
		/// <param name="gravity">How fast gravity pulls down, in meters a second each second</param>
		/// <param name="height">How tall its body is, in meters</param>
		/// <param name="reach">How far apart the middles of the two bodies are as they touch, seen from above, in meters</param>
		/// <param name="other">Where the other's feet are</param>
		/// <param name="otherHeight">How tall the other's body is, in meters</param>
		/// <returns>True when they're in its way</returns>
		internal static bool Meets(Vector3 feet, Vector3 landing, float up, float gravity, float height, float reach, Vector3 other, float otherHeight)
		{
			float time = FlightTime(up, gravity, landing.y - feet.y);
			float near = Mathf.Min(reach, Utils.DistanceXZ(feet, other)) - BrushPast;
			int steps = Mathf.CeilToInt(time / BodyStep);
			for (int i = 1; i <= steps; i++)
			{
				float at = time * i / steps;
				Vector3 body = ArcFeet(feet, landing, up, gravity, time, at);
				if (Utils.DistanceXZ(body, other) < near && body.y < other.y + otherHeight && body.y + height > other.y)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out the cost of a jump between two spots for the navmesh, which counts a link's length times its cost -
		/// so the jump costs JumpCost meters of walking, however long it is
		/// </summary>
		/// <param name="length">How far apart the two spots are, in meters</param>
		/// <returns>The cost of each meter of the jump</returns>
		internal static float LinkCost(float length)
		{
			return(Mathf.Max(1f, JumpCost / Mathf.Max(length, 0.1f)));
		}
	}
}
