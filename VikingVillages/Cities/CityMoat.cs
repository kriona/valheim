using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// The invisible barrier over a city's moat (see PLAINS_CITIES.md's The Moat) - the Vikings, the Dvergr and the
	/// traveler's animals can't walk or be pushed into the moat, while players and monsters pass. A creature it keeps out that
	/// ends up over the moat is put back on the nearer bank, and one that ends up down at its floor anyway is put out
	/// past its far side (see CityMoatPatches), and a PC or NPC Viking's paths leave the moat out (see Mark)
	/// </summary>
	/// <remarks>
	/// The barrier covers the moat from bank to bank all around the walls, and reaches from FloorClear over the moat's
	/// floor to MoatAbove over the city's ground - under each gate's drawbridge only up to the city's ground, so the
	/// lowered deck stays open while no one steps off a bank beneath a raised one, into the box it crushes as it comes
	/// down (see CityGates.UnderBridge). Its banks are where the heightmap's ground starts to drop, so it takes in the
	/// slope of each side too. Below it, down to MoatBelow under the floor and under the drawbridges too, a creature is
	/// lifted out of the moat rather than pinned against its sides
	/// </remarks>
	internal static class CityMoat
	{
		/// <summary>
		/// The navmesh area the moat is built into, after DangerousGround's lava and sea areas
		/// </summary>
		public const int MoatArea = 8;

		/// <summary>
		/// How far below the moat's floor and above the city's ground the barrier reaches, in meters
		/// </summary>
		private const float MoatBelow = 1f;
		private const float MoatAbove = 2f;

		/// <summary>
		/// How far above the moat's floor a creature has to be for the barrier to put it back on a bank, in meters
		/// </summary>
		private const float FloorClear = 1f;

		/// <summary>
		/// How far below the city's ground something has to lie between the moat's banks to count as down in the moat,
		/// in meters - leaving out what lies on a lowered drawbridge's deck or on the lip of a bank
		/// </summary>
		internal const float DownBelow = 1f;

		/// <summary>
		/// How far onto the bank a creature is put back, in meters
		/// </summary>
		internal const float BankSlack = 0.05f;

		/// <summary>
		/// How far out past the moat's far side a creature down at its floor is put, in meters - past the roundpole fence
		/// along a farm's side of it (see CityPlan.MoatFenceOut), with room for its body, and short of the farm's things
		/// </summary>
		internal const float FloorLanding = CityPlan.MoatFenceOut + 1f;

		/// <summary>
		/// How far onto a bank, from where its ground starts to drop into the moat, a dying viking's things are dropped,
		/// in meters - far enough that they don't roll in, and past the roundpole fence along a farm's side of it
		/// </summary>
		internal const float LipClear = 2f;

		/// <summary>
		/// How far a gate stands off its side of the walls' line and still counts as on it, in meters
		/// </summary>
		private const float GateOnSide = 1f;

		/// <summary>
		/// Seconds between looks for the cities whose anchors this client has
		/// </summary>
		private const float RefreshInterval = 5f;

		/// <summary>
		/// The spacing of the heightmap's points, in meters - the moat is dug a point at a time, so each of its sheer
		/// sides is a slope across the one cell between the bank's last point and the moat's first
		/// </summary>
		internal const float GroundCell = 1f;

		/// <summary>
		/// A city's moat - where its plan's coordinates start in the world, at the height its ground is leveled to, its
		/// plan, and its near and far banks where the ground starts to drop into it (see GroundNear and GroundFar)
		/// </summary>
		internal struct Site
		{
			public Vector3 Origin;
			public CityPlan Plan;
			public CityLayout.Box Near;
			public CityLayout.Box Far;
		}

		/// <summary>
		/// The cities this client has the anchors of, and when they're next looked for
		/// </summary>
		private static readonly List<Site> sites = new List<Site>();
		private static float nextRefresh;

		/// <summary>
		/// Whether the moat area's cost has been set
		/// </summary>
		private static bool costSet;

		/// <summary>
		/// Lists the cities this client has the anchors of, looked for again every RefreshInterval seconds
		/// </summary>
		/// <returns>Their moats</returns>
		internal static List<Site> Sites()
		{
			if (Time.time < nextRefresh || ZDOMan.instance == null)
			{
				return(sites);
			}
			nextRefresh = Time.time + RefreshInterval;
			sites.Clear();
			foreach (ZDO anchor in Anchors())
			{
				CityPlan plan = CityBuilder.PlanOf(anchor);
				if (plan == null)
				{
					continue;
				}
				Vector3 at = anchor.GetPosition();
				Vector2 origin = new Vector2(at.x, at.z);
				CityLayout.Box near = GroundNear(plan.Walls.Line.Grow(plan.MoatFrom), origin);
				CityLayout.Box far = GroundFar(plan.Walls.Line.Grow(plan.MoatTo), origin);
				sites.Add(new Site { Origin = new Vector3(at.x, anchor.GetFloat(CityAnchor.LevelKey, at.y), at.z), Plan = plan, Near = near, Far = far });
			}
			return(sites);
		}

		/// <summary>
		/// Lists the anchors of the cities this client has. A client looks through all its objects for them. The server
		/// takes those its last look through the world found (see WardSimulation.CityAnchors) and those loaded around its
		/// player, since a city just started can have its moat dug before the next look is through. Until the first look
		/// is through it goes through every object too, so the moat of a city it loads beside is known by then
		/// </summary>
		/// <returns>Their ZDOs</returns>
		private static List<ZDO> Anchors()
		{
			if (ZNet.instance == null || !ZNet.instance.IsServer() || WardSimulation.ScanAge() < 0f)
			{
				return(CitySites.All());
			}
			List<ZDO> anchors = WardSimulation.CityAnchors();
			if (ZNetScene.instance == null)
			{
				return(anchors);
			}
			foreach (ZDO zdo in ZNetScene.instance.m_instances.Keys)
			{
				if (CityAnchor.IsAnchor(zdo.GetPrefab()) && !anchors.Contains(zdo))
				{
					anchors.Add(zdo);
				}
			}
			return(anchors);
		}

		/// <summary>
		/// Checks whether a creature is one the barrier keeps out of the moat - a Viking, one of the Dvergr or an animal
		/// a traveler brought
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		internal static bool KeepsOut(Character character)
		{
			if (character == null || character.IsPlayer())
			{
				return(false);
			}
			return(VikingCore.IsLivingViking(character) || character.GetFaction() == Character.Faction.Dverger || TravelerPets.IsPet(character.m_nview.GetZDO()));
		}

		/// <summary>
		/// Finds where a creature over a city's moat, or on the slope of one of its sides, is put back on a bank - on
		/// top of the bank's ground, or at its own height when that's higher
		/// </summary>
		/// <param name="position">Where the creature stands</param>
		/// <param name="bank">Where it's put back</param>
		/// <returns>False when it isn't over a moat, or is down at its floor</returns>
		internal static bool Barred(Vector3 position, out Vector3 bank)
		{
			bank = position;
			foreach (Site site in Sites())
			{
				CityPlan plan = site.Plan;
				Vector2 point = new Vector2(position.x - site.Origin.x, position.z - site.Origin.z);
				if (position.y < site.Origin.y - CityPlan.MoatDepth + FloorClear || position.y > site.Origin.y + MoatAbove)
				{
					continue;
				}
				if (!InMoat(plan.Walls.Line, plan.Walls.Gates, site.Near, site.Far, point, position.y - site.Origin.y))
				{
					continue;
				}
				Vector2 back = BankOf(site.Near, site.Far, point, BankSlack);
				bank = new Vector3(back.x + site.Origin.x, position.y, back.y + site.Origin.z);
				// One that has slid down the side would be put back inside the bank's ground, and fall through it
				if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(bank, out float ground) && ground > bank.y)
				{
					bank.y = ground;
				}
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Finds where a creature down at a city's moat's floor, under where the barrier reaches, is put - straight out
		/// across the moat's nearest far side, FloorLanding past it, on top of the ground there. Under a drawbridge counts
		/// too, since the floor there is as far down
		/// </summary>
		/// <param name="position">Where the creature stands</param>
		/// <param name="landing">Where it's put</param>
		/// <returns>False when it isn't down in a moat</returns>
		internal static bool Fallen(Vector3 position, out Vector3 landing)
		{
			landing = position;
			foreach (Site site in Sites())
			{
				CityPlan plan = site.Plan;
				float floor = site.Origin.y - CityPlan.MoatDepth;
				if (position.y >= floor + FloorClear || position.y < floor - MoatBelow)
				{
					continue;
				}
				Vector2 point = new Vector2(position.x - site.Origin.x, position.z - site.Origin.z);
				if (!OnFloor(plan.Walls.Line, plan.MoatFrom, plan.MoatTo, point))
				{
					continue;
				}
				Vector2 outside = OutAcross(plan.Walls.Line.Grow(plan.MoatTo + FloorLanding), point, 0f);
				landing = new Vector3(outside.x + site.Origin.x, site.Origin.y, outside.y + site.Origin.z);
				if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(landing, out float ground))
				{
					landing.y = ground;
				}
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point in a city's coordinates lies over its moat's floor - between the plan's banks, where the
		/// navmesh marks the moat (see Strips), drawbridges and all. The heightmap's far bank lies up to a cell farther
		/// out, where the ground climbs the moat's side, or, where the world lies low, runs on level with the floor, with
		/// the vikings' paths around the moat crossing it
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="moatTo">How far out from the line its far bank is, in meters</param>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		internal static bool OnFloor(CityLayout.Box line, float moatFrom, float moatTo, Vector2 point)
		{
			return(line.Grow(moatTo).Contains(point) && !line.Grow(moatFrom).Contains(point));
		}

		/// <summary>
		/// Checks whether a point is over a city's moat at any height, its drawbridges aside
		/// </summary>
		/// <param name="position">The point</param>
		/// <returns>True when it is</returns>
		internal static bool OverMoat(Vector3 position)
		{
			foreach (Site site in Sites())
			{
				CityPlan plan = site.Plan;
				if (InMoat(plan.Walls.Line, plan.Walls.Gates, plan.Walls.Line.Grow(plan.MoatFrom), plan.Walls.Line.Grow(plan.MoatTo), new Vector2(position.x - site.Origin.x, position.z - site.Origin.z)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point lies down in a city's moat, where no Viking goes - between its banks, under the
		/// drawbridges too, and more than DownBelow below the city's ground
		/// </summary>
		/// <param name="position">The point</param>
		/// <returns>True when it does</returns>
		internal static bool DownInMoat(Vector3 position)
		{
			foreach (Site site in Sites())
			{
				if (DownIn(site.Near, site.Plan.Walls.Line, site.Plan.MoatTo, new Vector2(position.x - site.Origin.x, position.z - site.Origin.z), position.y - site.Origin.y))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point in a city's coordinates lies down in its moat - inside the plan's far bank, outside the
		/// heightmap's near bank, drawbridges and all, and more than DownBelow below the city's ground. The heightmap's
		/// far bank takes in a cell past the plan's, which where the world lies low is open ground level with the moat's
		/// floor (see OnFloor), so it's left out
		/// </summary>
		/// <param name="near">The ground inside the moat's near bank, as the heightmap has it (see GroundNear)</param>
		/// <param name="line">The walls' line</param>
		/// <param name="moatTo">How far out from the line the moat's far bank is, in meters</param>
		/// <param name="point">The point</param>
		/// <param name="rise">How far above the city's ground the point lies, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool DownIn(CityLayout.Box near, CityLayout.Box line, float moatTo, Vector2 point, float rise)
		{
			return(rise < -DownBelow && line.Grow(moatTo).Contains(point) && !near.Contains(point));
		}

		/// <summary>
		/// Checks whether a point in a city's coordinates is over its moat at any height - inside its far bank, outside
		/// its near bank, and not on a gate's drawbridge
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="near">The ground inside the moat's near bank</param>
		/// <param name="far">The ground inside its far bank</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		internal static bool InMoat(CityLayout.Box line, Vector2[] gates, CityLayout.Box near, CityLayout.Box far, Vector2 point)
		{
			return(InMoat(line, gates, near, far, point, float.PositiveInfinity));
		}

		/// <summary>
		/// Checks whether a point in a city's coordinates is over its moat for the barrier - inside its far bank and
		/// outside its near bank, and under a gate's drawbridge only while it's below the city's ground, which the
		/// lowered deck stands above and the box the deck crushes as it comes down stands below
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="near">The ground inside the moat's near bank</param>
		/// <param name="far">The ground inside its far bank</param>
		/// <param name="point">The point</param>
		/// <param name="rise">How far above the city's ground the point stands, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InMoat(CityLayout.Box line, Vector2[] gates, CityLayout.Box near, CityLayout.Box far, Vector2 point, float rise)
		{
			if (!far.Contains(point) || near.Contains(point))
			{
				return(false);
			}
			foreach (Vector2 gate in gates)
			{
				int side = SideOf(line, gate);
				if (side < 0)
				{
					continue;
				}
				Vector2 offset = point - gate;
				if (Mathf.Abs(Vector2.Dot(offset, CityWalls.AxisOf(side))) <= CityPlan.DrawbridgeHalf && Vector2.Dot(offset, CityLayout.Sides[side]) >= 0f)
				{
					return(rise < 0f);
				}
			}
			return(true);
		}

		/// <summary>
		/// Works out the bank nearer a point over the moat, and where on it the point is put back - straight in to the
		/// near bank, or straight out across the far bank's nearest side
		/// </summary>
		/// <param name="near">The ground inside the moat's near bank</param>
		/// <param name="far">The ground inside its far bank</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="slack">How far onto the bank it's put, in meters</param>
		/// <returns>Where it's put back</returns>
		internal static Vector2 BankOf(CityLayout.Box near, CityLayout.Box far, Vector2 point, float slack)
		{
			float toNear = CityPlan.DistanceOutside(near, point);
			if (toNear <= ToNearestSide(far, point, out _))
			{
				Vector2 onBank = Vector2.Max(near.Min, Vector2.Min(near.Max, point));
				Vector2 inward = onBank - point;
				return((inward.sqrMagnitude > 0f) ? onBank + inward.normalized * slack : onBank);
			}
			return(OutAcross(far, point, slack));
		}

		/// <summary>
		/// Finds where a dying viking's things are dropped so they don't fall into a city's moat - from over the moat, or
		/// within LipClear of either bank's edge, onto the nearer bank, LipClear in from its edge, a meter above the
		/// ground there
		/// </summary>
		/// <param name="position">Where the viking died</param>
		/// <param name="spot">Where its things are dropped</param>
		/// <returns>False when it died away from every moat, so its things are dropped where it died</returns>
		internal static bool OffLip(Vector3 position, out Vector3 spot)
		{
			spot = position;
			foreach (Site site in Sites())
			{
				Vector2 point = new Vector2(position.x - site.Origin.x, position.z - site.Origin.z);
				Vector2 moved = OffLip(site.Near, site.Far, point, LipClear);
				if (moved == point)
				{
					continue;
				}
				spot = new Vector3(moved.x + site.Origin.x, position.y, moved.y + site.Origin.z);
				if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(spot, out float ground))
				{
					spot.y = ground + 1f;
				}
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Moves a point over a moat or within a distance of either bank's edge onto the nearer bank, that distance in from
		/// its edge - straight in onto the near bank, or straight out across the far bank's nearest side
		/// </summary>
		/// <param name="near">The ground inside the moat's near bank</param>
		/// <param name="far">The ground inside its far bank</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="clear">How far in from a bank's edge the point has to lie, in meters</param>
		/// <returns>Where the point is put, or the point itself when it's clear of the moat already</returns>
		internal static Vector2 OffLip(CityLayout.Box near, CityLayout.Box far, Vector2 point, float clear)
		{
			CityLayout.Box inside = near.Grow(-clear);
			CityLayout.Box outside = far.Grow(clear);
			if (inside.Contains(point) || !outside.Contains(point))
			{
				return(point);
			}
			if (CityPlan.DistanceOutside(inside, point) <= ToNearestSide(outside, point, out _))
			{
				return(Vector2.Max(inside.Min, Vector2.Min(inside.Max, point)));
			}
			return(OutAcross(outside, point, 0f));
		}

		/// <summary>
		/// Moves a point inside a box straight out across its nearest side
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="point">The point, inside it</param>
		/// <param name="slack">How far past the side it's put, in meters</param>
		/// <returns>Where it's put</returns>
		internal static Vector2 OutAcross(CityLayout.Box box, Vector2 point, float slack)
		{
			float distance = ToNearestSide(box, point, out int side);
			return(point + CityLayout.Sides[side] * (distance + slack));
		}

		/// <summary>
		/// Finds the side of a box nearest a point inside it
		/// </summary>
		/// <param name="box">The box</param>
		/// <param name="point">The point, inside it</param>
		/// <param name="side">Set to the side, as an index into CityLayout.Sides</param>
		/// <returns>How far the side is from the point, in meters</returns>
		private static float ToNearestSide(CityLayout.Box box, Vector2 point, out int side)
		{
			float[] distances = { box.Max.y - point.y, box.Max.x - point.x, point.y - box.Min.y, point.x - box.Min.x };
			side = 0;
			for (int other = 1; other < 4; other++)
			{
				if (distances[other] < distances[side])
				{
					side = other;
				}
			}
			return(distances[side]);
		}

		/// <summary>
		/// How near a heightmap point a bank's edge has to fall to be taken as maybe on either side of it, in meters -
		/// an edge that close is taken to leave the barrier the wider cell
		/// </summary>
		private const float GroundEdgeSlack = 0.01f;

		/// <summary>
		/// Works out the ground inside a moat's near bank as the heightmap has it - out to its outermost heightmap
		/// points on the plan's flat ground, past which it slopes down into the moat
		/// </summary>
		/// <param name="near">The ground inside the near bank by the plan, in the city's coordinates</param>
		/// <param name="origin">Where the city's coordinates start in the world, seen from above</param>
		/// <returns>The ground, in the city's coordinates</returns>
		internal static CityLayout.Box GroundNear(CityLayout.Box near, Vector2 origin)
		{
			Vector2 min = new Vector2(Mathf.Ceil((origin.x + near.Min.x + GroundEdgeSlack) / GroundCell), Mathf.Ceil((origin.y + near.Min.y + GroundEdgeSlack) / GroundCell)) * GroundCell;
			Vector2 max = new Vector2(Mathf.Floor((origin.x + near.Max.x - GroundEdgeSlack) / GroundCell), Mathf.Floor((origin.y + near.Max.y - GroundEdgeSlack) / GroundCell)) * GroundCell;
			return(CityLayout.Box.Of(min - origin, max - origin));
		}

		/// <summary>
		/// Works out the ground inside a moat's far bank as the heightmap has it - out to the far bank's last heightmap
		/// points before the moat's, from which it slopes down into the moat
		/// </summary>
		/// <param name="far">The ground inside the far bank by the plan, in the city's coordinates</param>
		/// <param name="origin">Where the city's coordinates start in the world, seen from above</param>
		/// <returns>The ground, in the city's coordinates</returns>
		internal static CityLayout.Box GroundFar(CityLayout.Box far, Vector2 origin)
		{
			Vector2 min = new Vector2(Mathf.Ceil((origin.x + far.Min.x - GroundEdgeSlack) / GroundCell) - 1f, Mathf.Ceil((origin.y + far.Min.y - GroundEdgeSlack) / GroundCell) - 1f) * GroundCell;
			Vector2 max = new Vector2(Mathf.Floor((origin.x + far.Max.x + GroundEdgeSlack) / GroundCell) + 1f, Mathf.Floor((origin.y + far.Max.y + GroundEdgeSlack) / GroundCell) + 1f) * GroundCell;
			return(CityLayout.Box.Of(min - origin, max - origin));
		}

		/// <summary>
		/// Finds which side of the walls a gate stands on
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gate">Where the gate stands</param>
		/// <returns>The side, as an index into CityLayout.Sides, or -1 when it stands on none</returns>
		internal static int SideOf(CityLayout.Box line, Vector2 gate)
		{
			for (int side = 0; side < 4; side++)
			{
				if (Mathf.Abs(Vector2.Dot(gate, CityLayout.Sides[side]) - CityLayout.Reach(line, side)) < GateOnSide)
				{
					return(side);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Works out the boxes the moat is built into the navmesh as - a strip along each side of the walls from bank to
		/// bank, corners and all, broken at each gate's drawbridge
		/// </summary>
		/// <param name="line">The walls' line</param>
		/// <param name="gates">Where each gate stands on the line</param>
		/// <param name="moatFrom">How far out from the line the moat's near bank is, in meters</param>
		/// <param name="moatTo">How far out from the line its far bank is, in meters</param>
		/// <returns>The boxes, in the city's coordinates</returns>
		internal static List<CityLayout.Box> Strips(CityLayout.Box line, Vector2[] gates, float moatFrom, float moatTo)
		{
			List<CityLayout.Box> strips = new List<CityLayout.Box>();
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				Vector2 axis = CityWalls.AxisOf(side);
				float reach = CityLayout.Reach(line, side);
				float a = Vector2.Dot(line.Min, axis);
				float b = Vector2.Dot(line.Max, axis);
				List<float> cuts = new List<float> { Mathf.Min(a, b) - moatTo };
				foreach (Vector2 gate in gates)
				{
					if (SideOf(line, gate) == side)
					{
						float at = Vector2.Dot(gate, axis);
						cuts.Add(at - CityPlan.DrawbridgeHalf);
						cuts.Add(at + CityPlan.DrawbridgeHalf);
					}
				}
				cuts.Add(Mathf.Max(a, b) + moatTo);
				cuts.Sort();
				for (int i = 0; i + 1 < cuts.Count; i += 2)
				{
					strips.Add(CityLayout.Box.Of(outward * (reach + moatFrom) + axis * cuts[i], outward * (reach + moatTo) + axis * cuts[i + 1]));
				}
			}
			return(strips);
		}

		/// <summary>
		/// Stops a creature a barrier puts back from moving any farther the way it was put back from, and from falling
		/// when it's put back higher up
		/// </summary>
		/// <param name="velocity">How it's moving</param>
		/// <param name="back">From where it was to where it's put</param>
		/// <returns>How it moves on</returns>
		internal static Vector3 StopAway(Vector3 velocity, Vector3 back)
		{
			Vector3 way = new Vector3(back.x, 0f, back.z).normalized;
			float toward = Vector3.Dot(velocity, way);
			if (toward < 0f)
			{
				velocity -= way * toward;
			}
			if (back.y > 0f && velocity.y < 0f)
			{
				velocity.y = 0f;
			}
			return(velocity);
		}

		/// <summary>
		/// Puts the moats in a navmesh tile into the moat area, setting the area's cost the first time - leaving out the
		/// tiles of a creature that can't walk, which have no walkable sources
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="bounds">The tile's bounds, in the world</param>
		public static void Mark(List<NavMeshBuildSource> sources, Bounds bounds)
		{
			if (Pathfinding.instance == null || !sources.Exists((NavMeshBuildSource source) => source.area == 0))
			{
				return;
			}
			if (!costSet)
			{
				NavMesh.SetAreaCost(MoatArea, Pathfinding.instance.m_defaultCost);
				costSet = true;
			}
			foreach (Site site in Sites())
			{
				CityPlan plan = site.Plan;
				float bottom = site.Origin.y - CityPlan.MoatDepth - MoatBelow;
				float top = site.Origin.y + MoatAbove;
				foreach (CityLayout.Box strip in Strips(plan.Walls.Line, plan.Walls.Gates, plan.MoatFrom, plan.MoatTo))
				{
					Vector2 middle = strip.Center;
					Vector3 center = new Vector3(site.Origin.x + middle.x, (bottom + top) / 2f, site.Origin.z + middle.y);
					Vector3 size = new Vector3(strip.Max.x - strip.Min.x, top - bottom, strip.Max.y - strip.Min.y);
					if (!bounds.Intersects(new Bounds(center, size)))
					{
						continue;
					}
					NavMeshBuildSource box = new NavMeshBuildSource();
					box.shape = NavMeshBuildSourceShape.ModifierBox;
					box.transform = Matrix4x4.TRS(center, Quaternion.identity, Vector3.one);
					box.size = size;
					box.area = MoatArea;
					sources.Add(box);
				}
			}
		}
	}
}
