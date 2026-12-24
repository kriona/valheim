using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The spots archers shoot from up on a city's walls through a raid (see CityRaid), and those on watch up there at
	/// night move to for a clear shot - in a row along the walkway's outer edge, each taken by one at a time, with its
	/// inner side left free for those moving along it - and which one an archer with no shot from where it stands moves to
	/// </summary>
	internal static class CityWallSpots
	{
		/// <summary>
		/// How far apart the spots along a side are, and how near one another's spot has to be for it to be taken, in
		/// meters
		/// </summary>
		internal const float Spacing = 2f;
		internal const float Room = 1.5f;

		/// <summary>
		/// How far out from the walls' line the spots are, and how far in from it those moving along the walkway walk, in
		/// meters - the walkway being 4 meters wide between its parapets, with the line down its middle
		/// </summary>
		internal const float OuterLane = 1.2f;
		internal const float InnerLane = 0.8f;

		/// <summary>
		/// How far either side of a gate's middle no spot is, in meters - the way over a gate's opening is only a meter
		/// wide, so one standing there would block it
		/// </summary>
		internal const float GateClear = 3.5f;

		/// <summary>
		/// How far from the line of the inner lane still counts as in it, how far along the walkway one stepping into it
		/// heads, and how near its spot, along the walkway, it steps out to it, in meters
		/// </summary>
		internal const float LaneSlack = 0.4f;
		internal const float StepIn = 1f;
		internal const float StepOut = 1.5f;

		/// <summary>
		/// How far from the walls' line, either way, still counts as on the walkway, in meters
		/// </summary>
		internal const float WalkwayHalf = 2.2f;

		/// <summary>
		/// How far along the side from across the raid an archer keeps the spot it has when it picks its place again, in
		/// meters - a little more than it spreads (see CityRaid.WallSpread), so a raid shifting a little moves nobody
		/// </summary>
		internal const float KeepReach = CityRaid.WallSpread / 2f + 10f;

		/// <summary>
		/// How long an archer has to go without a shot before it looks for another spot, how often it looks, and how long
		/// it stays at a spot it came to before it moves again, in seconds
		/// </summary>
		internal const float BlockedTime = 1.5f;
		internal const float LookInterval = 2f;
		internal const float MoveRest = 8f;

		/// <summary>
		/// How many spots an archer tries for a shot in one look
		/// </summary>
		internal const int TriesPerLook = 6;

		/// <summary>
		/// How long after one on watch at night looks for a spot the next one does, in seconds
		/// </summary>
		internal const float NightLookGap = 0.5f;

		/// <summary>
		/// The ZDO key of the spot a Viking or Dvergr has taken up on the walls, so no other heads for it, whichever client
		/// runs them
		/// </summary>
		public static readonly int SpotKey = "kriona.VikingVillages.cityWallSpot".GetStableHashCode();

		/// <summary>
		/// Works out a point on the walkway of a side
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="side">The side, an index into CityLayout.Sides</param>
		/// <param name="along">How far along the side it is, by CityWalls.AxisOf</param>
		/// <param name="outward">How far out from the line it is, below 0 for in from it, in meters</param>
		/// <returns>The point, in the city's coordinates</returns>
		internal static Vector2 At(CityLayout.Box line, int side, float along, float outward)
		{
			return(CityLayout.Sides[side] * (CityLayout.Reach(line, side) + outward) + CityWalls.AxisOf(side) * along);
		}

		/// <summary>
		/// Works out how far out from a side's line a point is
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="side">The side</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>The distance, below 0 for in from the line, in meters</returns>
		internal static float Outward(CityLayout.Box line, int side, Vector2 point)
		{
			return(Vector2.Dot(point, CityLayout.Sides[side]) - CityLayout.Reach(line, side));
		}

		/// <summary>
		/// Checks whether a point seen from above is on a side's walkway, between its ends
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="side">The side</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it is</returns>
		internal static bool OnWalkway(CityLayout.Box line, int side, Vector2 point)
		{
			return(Mathf.Abs(Outward(line, side, point)) <= WalkwayHalf && line.Grow(WalkwayHalf).Contains(point));
		}

		/// <summary>
		/// Lists every spot along a side, Spacing apart, keeping CityRaid.CornerClear from its towers and GateClear from
		/// its gates
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="side">The side</param>
		/// <returns>The spots, in the city's coordinates</returns>
		internal static List<Vector2> All(CityLayout.Box line, Vector2[] gates, int side)
		{
			List<Vector2> spots = new List<Vector2>();
			Vector2 axis = CityWalls.AxisOf(side);
			float a = Vector2.Dot(line.Min, axis);
			float b = Vector2.Dot(line.Max, axis);
			float high = Mathf.Max(a, b) - CityRaid.CornerClear;
			for (float along = Mathf.Min(a, b) + CityRaid.CornerClear; along <= high; along += Spacing)
			{
				bool overGate = false;
				foreach (Vector2 gate in gates)
				{
					overGate |= (Mathf.Abs(Outward(line, side, gate)) < 1f && Mathf.Abs(Vector2.Dot(gate, axis) - along) < GateClear);
				}
				if (!overGate)
				{
					spots.Add(At(line, side, along, OuterLane));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a spot is free - no other has taken one within Room of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="taken">The spots the others have taken</param>
		/// <returns>True when it is</returns>
		internal static bool Free(Vector2 spot, List<Vector2> taken)
		{
			foreach (Vector2 other in taken)
			{
				if (Vector2.Distance(other, spot) < Room)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds the free spot along a side nearest a point
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="side">The side</param>
		/// <param name="near">The point, in the city's coordinates</param>
		/// <param name="taken">The spots the others have taken</param>
		/// <param name="spot">The spot</param>
		/// <returns>False when every one is taken</returns>
		internal static bool Nearest(CityLayout.Box line, Vector2[] gates, int side, Vector2 near, List<Vector2> taken, out Vector2 spot)
		{
			spot = near;
			float best = float.MaxValue;
			foreach (Vector2 each in All(line, gates, side))
			{
				float distance = Vector2.Distance(each, near);
				if (distance < best && Free(each, taken))
				{
					best = distance;
					spot = each;
				}
			}
			return(best < float.MaxValue);
		}

		/// <summary>
		/// Checks whether an archer picking its place again keeps the spot it has - one on the side facing the raid,
		/// within KeepReach of across from it, that no other has taken too
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="held">The spot it has</param>
		/// <param name="raid">The raid's middle, in the city's coordinates</param>
		/// <param name="taken">The spots the others have taken</param>
		/// <returns>True when it does</returns>
		internal static bool Keeps(CityLayout.Box line, Vector2 held, Vector2 raid, List<Vector2> taken)
		{
			int side = CityRaid.SideFacing(line, raid);
			if (!OnWalkway(line, side, held) || !Free(held, taken))
			{
				return(false);
			}
			Vector2 axis = CityWalls.AxisOf(side);
			float across = Vector2.Dot(CityRaid.WallPoint(line, raid, 0f), axis);
			return(Mathf.Abs(Vector2.Dot(held, axis) - across) <= KeepReach);
		}

		/// <summary>
		/// Lists the spots an archer with no shot tries for one - the free ones along its side in bowshot of its target,
		/// nearest the archer first, leaving out the one it stands at and those too far from its post
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="side">The side it's on</param>
		/// <param name="here">Where the archer stands, in the city's coordinates</param>
		/// <param name="target">Where its target stands, in the city's coordinates</param>
		/// <param name="reach">How far from the target, across the ground, it can shoot it from, in meters</param>
		/// <param name="taken">The spots the others have taken</param>
		/// <param name="post">Its post, in the city's coordinates</param>
		/// <param name="roam">How far from its post a spot can be, in meters</param>
		/// <returns>The spots, at most TriesPerLook of them</returns>
		internal static List<Vector2> ToTry(CityLayout.Box line, Vector2[] gates, int side, Vector2 here, Vector2 target, float reach, List<Vector2> taken, Vector2 post = default(Vector2), float roam = float.PositiveInfinity)
		{
			List<Vector2> spots = All(line, gates, side).FindAll((Vector2 spot) => Vector2.Distance(spot, target) <= reach && Vector2.Distance(spot, here) >= Room && Vector2.Distance(spot, post) <= roam && Free(spot, taken));
			spots.Sort((Vector2 a, Vector2 b) => Vector2.Distance(a, here).CompareTo(Vector2.Distance(b, here)));
			if (spots.Count > TriesPerLook)
			{
				spots.RemoveRange(TriesPerLook, spots.Count - TriesPerLook);
			}
			return(spots);
		}

		/// <summary>
		/// Works out how far across the ground a shot reaches from a height above its target
		/// </summary>
		/// <param name="range">How far the shot reaches, in meters</param>
		/// <param name="rise">How far above or below the target it's loosed from, in meters</param>
		/// <returns>The distance, or 0 when the height alone is out of range</returns>
		internal static float ReachAcross(float range, float rise)
		{
			return(Mathf.Sqrt(Mathf.Max(0f, range * range - rise * rise)));
		}

		/// <summary>
		/// Checks whether an archer looks for another spot - it has had no shot for BlockedTime, it has been at its spot
		/// for MoveRest, and its last look was LookInterval ago
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="blockedSince">Since when it has had no shot, in seconds</param>
		/// <param name="cameAt">When it came to its spot, in seconds</param>
		/// <param name="lookedAt">When it last looked, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool LooksAgain(float now, float blockedSince, float cameAt, float lookedAt)
		{
			return(now - blockedSince >= BlockedTime && now - cameAt >= MoveRest && now - lookedAt >= LookInterval);
		}

		/// <summary>
		/// Checks whether one on watch at night whose turn it is to look for another spot (see LooksAgain) does - with its
		/// enemy in bowshot, no walk to a spot just failed, and no other on watch having just looked
		/// </summary>
		/// <param name="inRange">Whether its enemy is in bowshot from where it stands</param>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="stayUntil">Until when it stays where it is after a failed walk, in seconds</param>
		/// <param name="nextLook">The soonest anyone on watch looks, in seconds</param>
		/// <returns>True when it does</returns>
		internal static bool LooksAtNight(bool inRange, float now, float stayUntil, float nextLook)
		{
			return(inRange && now >= stayUntil && now >= nextLook);
		}

		/// <summary>
		/// Picks the side whose spots an archer on watch at night looks along - the one its target is off while the archer
		/// stands on that side's walkway, like up at a corner, where two sides meet, and otherwise the side it stands on
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="here">Where the archer stands, in the city's coordinates</param>
		/// <param name="target">Where its target stands, in the city's coordinates</param>
		/// <returns>The side, an index into CityLayout.Sides</returns>
		internal static int SideToward(CityLayout.Box line, Vector2 here, Vector2 target)
		{
			int facing = CityRaid.SideFacing(line, target);
			return(OnWalkway(line, facing, here) ? facing : CityRaid.SideFacing(line, here));
		}

		/// <summary>
		/// Works out where an archer on the walkway heads next on its way to a spot along the same side - in to the inner
		/// lane first, then along it, and out to the spot once it's within StepOut of it along the walkway, so it passes
		/// behind those standing at the outer edge
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="side">The side</param>
		/// <param name="here">Where it stands, in the city's coordinates</param>
		/// <param name="spot">The spot it's going to</param>
		/// <returns>The point, in the city's coordinates</returns>
		internal static Vector2 Step(CityLayout.Box line, int side, Vector2 here, Vector2 spot)
		{
			Vector2 axis = CityWalls.AxisOf(side);
			float from = Vector2.Dot(here, axis);
			float to = Vector2.Dot(spot, axis);
			if (Mathf.Abs(to - from) <= StepOut)
			{
				return(spot);
			}
			if (Outward(line, side, here) > LaneSlack - InnerLane)
			{
				return(At(line, side, from + Mathf.Sign(to - from) * StepIn, -InnerLane));
			}
			return(At(line, side, to, -InnerLane));
		}

		/// <summary>
		/// Takes a spot for a Viking or Dvergr, letting go of the one it had
		/// </summary>
		/// <param name="view">Its ZNetView, on its owner</param>
		/// <param name="spot">The spot, in the world</param>
		internal static void Take(ZNetView view, Vector3 spot)
		{
			view.GetZDO().Set(SpotKey, spot);
		}

		/// <summary>
		/// Lets go of the spot a Viking or Dvergr has taken, if any
		/// </summary>
		/// <param name="view">Its ZNetView</param>
		internal static void LetGo(ZNetView view)
		{
			if (view != null && view.IsValid() && view.IsOwner() && Held(view, out _))
			{
				view.GetZDO().Set(SpotKey, Vector3.zero);
			}
		}

		/// <summary>
		/// Gets the spot a Viking or Dvergr has taken
		/// </summary>
		/// <param name="view">Its ZNetView</param>
		/// <param name="spot">The spot, in the world</param>
		/// <returns>False when it has none</returns>
		internal static bool Held(ZNetView view, out Vector3 spot)
		{
			spot = view.GetZDO().GetVec3(SpotKey, Vector3.zero);
			return(spot != Vector3.zero);
		}

		/// <summary>
		/// Lists the spots every other Viking and Dvergr this client has loaded has taken
		/// </summary>
		/// <param name="mine">The ZNetView of the one looking, left out</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>The spots, in the city's coordinates</returns>
		internal static List<Vector2> Taken(ZNetView mine, Vector3 anchor)
		{
			List<Vector2> taken = new List<Vector2>();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || other.m_nview == null || other.m_nview == mine || !other.m_nview.IsValid())
				{
					continue;
				}
				if (Held(other.m_nview, out Vector3 spot))
				{
					taken.Add(new Vector2(spot.x - anchor.x, spot.z - anchor.z));
				}
			}
			return(taken);
		}

		/// <summary>
		/// Picks and takes the place of an archer up on the walls through a raid - the spot it has while it's still across
		/// from the raid (see Keeps), or else the free one nearest its own place in the spread around the raid (see
		/// CityRaid.WallPoint)
		/// </summary>
		/// <param name="view">Its ZNetView, on its owner</param>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="raid">The raid's middle, in the city's coordinates</param>
		/// <param name="spot">The spot, in the world at the city's ground level</param>
		/// <returns>False when every spot on the raid's side is taken</returns>
		internal static bool TakePost(ZNetView view, CityPlan plan, Vector3 anchor, float level, Vector2 raid, out Vector3 spot)
		{
			CityLayout.Box line = plan.Walls.Line;
			List<Vector2> taken = Taken(view, anchor);
			if (Held(view, out spot) && Keeps(line, new Vector2(spot.x - anchor.x, spot.z - anchor.z), raid, taken))
			{
				return(true);
			}
			Vector2 place = CityRaid.WallPoint(line, raid, CityRaid.Shift(view.GetZDO().m_uid.GetHashCode(), CityRaid.WallSpread));
			if (!Nearest(line, plan.Walls.Gates, CityRaid.SideFacing(line, raid), place, taken, out Vector2 free))
			{
				LetGo(view);
				return(false);
			}
			spot = new Vector3(anchor.x + free.x, level, anchor.z + free.y);
			Take(view, spot);
			return(true);
		}
	}
}
