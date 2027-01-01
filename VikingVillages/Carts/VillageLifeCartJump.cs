using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Jumping out of a cart's bed a viking ended up standing in
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many times a viking standing in a cart jumps for the side before it climbs out instead, landing back in
		/// the bed each time
		/// </summary>
		internal const int CartJumpsMax = 2;

		/// <summary>
		/// How far past the cart's side a viking climbing out of it is put down, in meters, and how far around that its
		/// spot on the navmesh can be
		/// </summary>
		private const float CartClimbOut = 0.8f;
		private const float CartClimbRange = 1f;

		/// <summary>
		/// How many times the viking has jumped for a cart's side since it last stood anywhere but in a cart
		/// </summary>
		private int cartJumps;

		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a cart it's held up standing in
		/// (see JumpOutOfCart), so it looks once each time it's held up
		/// </summary>
		private bool cartTried;

		/// <summary>
		/// Jumps a held-up viking out of a cart's bed it stands in - over the side nearest the way it's going (see
		/// CartJumpWay), the way it jumps a fence (see UpdateHop) - or once it has jumped CartJumpsMax times and landed
		/// back in the bed, climbs out over that side onto the navmesh past it. The cart's sides hold it in, while the
		/// navmesh under the cart, which it finds its paths on, has a way out, so it would walk into the side until its
		/// walk was given up
		/// </summary>
		/// <param name="toward">Where it's going</param>
		/// <returns>True when it jumped or climbed out</returns>
		private bool JumpOutOfCart(Vector3 toward)
		{
			if (attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround() || hopPhase != HopPhase.None)
			{
				return(false);
			}
			Vector3 feet = transform.position;
			Vagon cart = CartStoodIn(feet, out Bounds bounds);
			if (cart == null)
			{
				cartJumps = 0;
				return(false);
			}
			Transform frame = cart.transform;
			Vector3 direction = CartJumpWay(frame.forward, frame.right, toward - feet);
			// How far the side stands out from the cart's middle the way it jumps, and how high its top stands
			Vector3 middle = frame.TransformPoint(bounds.center);
			float reach = Mathf.Abs(Vector3.Dot(direction, frame.right)) * bounds.extents.x + Mathf.Abs(Vector3.Dot(direction, frame.forward)) * bounds.extents.z;
			Vector3 side = middle + direction * reach;
			side.y = feet.y;
			float top = Mathf.Clamp(frame.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z)).y - feet.y, 0.2f, HopHeight);
			if (cartJumps >= CartJumpsMax)
			{
				return(ClimbOutOfCart(feet, side, direction));
			}
			cartJumps++;
			hopDirection = direction;
			hopPoint = side;
			hopTop = top;
			hopLeftGround = false;
			hopGroundSince = -1f;
			hopPiece = "Cart";
			hopCount = FenceJumps;
			hopAimed = false;
			hopFenceTop = feet.y + top;
			hopPostsTop = hopFenceTop;
			hopFrom = feet.y;
			// A creature's jump carries it the way it faces and keeps the way it was moving, so it's turned to the side
			// first, and what it was moving any other way is dropped
			transform.rotation = Quaternion.LookRotation(direction);
			humanoid.m_body.rotation = transform.rotation;
			humanoid.m_body.linearVelocity = JumpVelocity(humanoid.m_body.linearVelocity, direction);
			hopTakeoff = feet;
			hopTakeoffAhead = Ahead();
			hopPeak = feet.y;
			humanoid.Jump(true);
			WatchForThrow();
			hopPhase = HopPhase.Air;
			hopPhaseUntil = Time.time + HopAirTime;
			TestLog.Count("Troubles", "jumped out of a cart it stood in");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") stands in the cart at " + Coords.Of(frame.position, "F1") + " and jumps out over its side at " + Coords.Of(side, "F1") + ", " + top.ToString("F2") + "m high, toward " + Coords.Of(toward, "F1") + " - jump " + cartJumps + " of " + CartJumpsMax);
			}
			return(true);
		}

		/// <summary>
		/// Climbs the viking out of a cart it jumped for the side of CartJumpsMax times without getting out, putting it
		/// down on the navmesh just past that side
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="side">Where the cart's side is, the way it goes out</param>
		/// <param name="direction">The way it goes out, level and of length 1</param>
		/// <returns>True when it climbed out, false when there's no navmesh past the side</returns>
		private bool ClimbOutOfCart(Vector3 feet, Vector3 side, Vector3 direction)
		{
			Vector3 spot = side + direction * CartClimbOut;
			spot.y = ZoneSystem.instance.GetSolidHeight(spot);
			if (!NavmeshPoints.FindValidPoint(out Vector3 outside, spot, CartClimbRange, Pathfinding.AgentType.Humanoid))
			{
				TestLog.Count("Troubles", "stuck in a cart with no navmesh beside it to climb out to");
				return(false);
			}
			cartJumps = 0;
			Vector3 down = PutAt(outside);
			transform.rotation = Quaternion.LookRotation(direction);
			humanoid.m_body.rotation = transform.rotation;
			TestLog.Count("Troubles", "climbed out of a cart it couldn't jump out of");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Climb: " + TestLog.Name(humanoid, "F1") + " jumped " + CartJumpsMax + " times without getting out of the cart it stood in at " + Coords.Of(feet, "F1") + ", so it climbs out to " + Coords.Of(down, "F1") + " - job: " + ((job != null) ? job.Describe() : "none"));
			}
			return(true);
		}

		/// <summary>
		/// Finds the cart whose bed a viking stands in - the cart it stands on, unless it's on the shafts ahead of the bed,
		/// or one whose bed it stands inside, seen from above, its feet above the cart's bottom. One between a cart's
		/// shafts, as its puller is, stands in none
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="bounds">Set to what the cart's bed takes up, in the cart's own space</param>
		/// <returns>The cart, or null when it stands in none</returns>
		private Vagon CartStoodIn(Vector3 feet, out Bounds bounds)
		{
			bounds = new Bounds();
			Collider under = humanoid.m_lastGroundCollider;
			Vagon standsOn = ((under != null) ? under.GetComponentInParent<Vagon>() : null);
			if (standsOn != null && CartObstacle.BedBounds(standsOn, out bounds) && standsOn.transform.InverseTransformPoint(feet).z <= bounds.max.z)
			{
				return(standsOn);
			}
			foreach (Vagon cart in Vagon.m_instances)
			{
				if (cart == null || Utils.DistanceXZ(cart.transform.position, feet) > CartReach || !CartObstacle.BedBounds(cart, out bounds))
				{
					continue;
				}
				if (InCartBed(cart.transform.InverseTransformPoint(feet), bounds))
				{
					return(cart);
				}
			}
			return(null);
		}

		/// <summary>
		/// How far from a cart's middle a viking can stand and still be in its bed, in meters - more than any cart's
		/// reach from its middle to a corner
		/// </summary>
		private const float CartReach = 3f;

		/// <summary>
		/// How far above a cart's bottom a viking's feet have to be to stand in its bed rather than beside it, in meters
		/// </summary>
		internal const float CartBedLift = 0.3f;

		/// <summary>
		/// Checks whether a point in a cart's own space stands in its bed - inside what the bed takes up, seen from
		/// above, and CartBedLift or more above its bottom, the wheels' included
		/// </summary>
		/// <param name="local">The point, in the cart's own space</param>
		/// <param name="bounds">What the cart's bed takes up, in its own space (see CartObstacle.BedBounds)</param>
		/// <returns>True when it does</returns>
		internal static bool InCartBed(Vector3 local, Bounds bounds)
		{
			return(local.x >= bounds.min.x && local.x <= bounds.max.x && local.z >= bounds.min.z && local.z <= bounds.max.z && local.y >= bounds.min.y + CartBedLift);
		}

		/// <summary>
		/// Picks the way a viking jumps out of a cart - over its left or right side or its back, whichever faces nearest
		/// the way it's going, never over its front, where its shafts stick out
		/// </summary>
		/// <param name="forward">Which way the cart faces</param>
		/// <param name="right">The cart's right</param>
		/// <param name="toward">The way the viking is going</param>
		/// <returns>The way it jumps, level and of length 1</returns>
		internal static Vector3 CartJumpWay(Vector3 forward, Vector3 right, Vector3 toward)
		{
			forward.y = 0f;
			right.y = 0f;
			toward.y = 0f;
			forward.Normalize();
			right.Normalize();
			Vector3[] ways = { right, -right, -forward };
			Vector3 best = ways[0];
			float bestDot = float.MinValue;
			foreach (Vector3 way in ways)
			{
				float dot = Vector3.Dot(way, toward);
				if (dot > bestDot)
				{
					best = way;
					bestDot = dot;
				}
			}
			return(best);
		}
	}
}
