using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The stake wall around a Mountains or Plains village, in place of the game's scattered fence sections - a ring of
	/// stake walls where its fence stands, running straight along the back of each pen put up against it (see
	/// FarmPens.PlaceAgainstWall), which has no fence of its own there. A pair of wooden gates closes each way in -
	/// wherever a path runs through it, and about every quarter of the way around, where there's open ground by it -
	/// which the Vikings open and shut as they go through, like any door (see WallGatePaths). It's built along with the
	/// village's paths, and the Vikings repair and rebuild it as one of the village's own pieces
	/// </summary>
	internal static class VillageStakeWall
	{
		/// <summary>
		/// The stake wall's prefab, how long one is, and half how thick, in meters
		/// </summary>
		internal const string Prefab = "stake_wall";
		internal const float PieceLength = 2f;
		internal const float HalfThickness = 0.2f;

		/// <summary>
		/// The wooden gate the wall's ways in are closed with, two side by side, each with its post on its outer side, how
		/// wide the pair is, and how far above the ground its middle stands, in meters
		/// </summary>
		internal const string GatePrefab = FarmFields.WallGatePrefab;
		internal const float GateWidth = 4f;
		private const float GateLift = 1f;

		/// <summary>
		/// How far apart around the ring the ways in are spread, in degrees between their middles, the farthest one is
		/// moved from its even place for room around it (see SpotWithRoom), and the longest stretch left between two - as
		/// long as half the ring splits into with both ways in moved as far as they go, so moving one makes no more of them
		/// </summary>
		internal const float MaxStretch = 90f;
		internal const float MaxShift = 20f;
		internal const float LongestStretch = MaxStretch + 2f * MaxShift;

		/// <summary>
		/// The fewest ways in a wall has
		/// </summary>
		internal const int LeastWays = 4;

		/// <summary>
		/// How much open ground a way in's gates get between them and the nearest house, pen, field or windmill where
		/// there's room, and how far apart around the ring the spots tried for it are, in meters
		/// </summary>
		internal const float GateRoom = 5f;
		private const float SpotStep = 0.5f;

		/// <summary>
		/// The least room between two ways in, in meters - two closer than that are made one, halfway between them
		/// </summary>
		private const float GateSpacing = GateWidth + PieceLength;

		/// <summary>
		/// The most times a way in is moved past a pen's back, or the stretches are looked over for one too long
		/// </summary>
		private const int MaxTries = 16;

		/// <summary>
		/// How far below the lowest ground under a stake wall it's set, in meters, so it stands in the ground all along
		/// it
		/// </summary>
		private const float Sink = 0.2f;

		/// <summary>
		/// Half the size of the box that has to be clear of buildings for a stake wall to go up, and how far
		/// above its foot it starts, in meters - a little short of the stake wall itself, so what only touches it
		/// doesn't count
		/// </summary>
		private static readonly Vector3 ClearHalf = new Vector3(0.9f, 1.4f, 0.15f);
		private const float ClearLift = 0.4f;

		/// <summary>
		/// A stake wall or gate to put up - where its middle stands, in meters east and north of the village's middle,
		/// which way it's turned, in degrees about the vertical, whether it's along the back of a pen, which is never left
		/// out, and whether it's one of the two gates of a way in
		/// </summary>
		internal struct Piece
		{
			public Vector2 Center;
			public float Yaw;
			public bool PenBack;
			public bool Gate;
		}

		/// <summary>
		/// The stretch of the wall that runs along the back of a pen - where the pen's middle stands, in meters east and
		/// north of the village's middle, which way it's turned and half its size inside its fence
		/// </summary>
		internal struct PenBack
		{
			public Vector2 Center;
			public float Yaw;
			public Vector2 Half;
		}

		/// <summary>
		/// The ground a house, pen, field or windmill stands on, which the ways in keep their distance from - where its
		/// middle stands, in meters east and north of the village's middle, which way it's turned, in degrees about the
		/// vertical, and how far it reaches from its middle across it and along it, in meters
		/// </summary>
		internal struct Footprint
		{
			public Vector2 Center;
			public float Yaw;
			public Vector2 Half;
		}

		/// <summary>
		/// How a village's wall goes up - how far it stands from the village's middle, in meters, the pens against it, the
		/// middle of each way in, as its angle around the ring in radians, and the paths laid to the ways in no other path
		/// runs through
		/// </summary>
		internal class Plan
		{
			public float Radius;
			public List<PenBack> Pens = new List<PenBack>();
			public List<float> Ways = new List<float>();
			public List<List<Vector3>> Legs = new List<List<Vector3>>();
		}

		/// <summary>
		/// How far a path to a way in runs past the wall on either side of it before it can turn, in meters
		/// </summary>
		private const int LegReach = 2;

		/// <summary>
		/// The farthest from the middle of a way in, in meters, a path can cross the wall and still be the way in's path
		/// </summary>
		private const float ServedReach = 1f;

		/// <summary>
		/// How much ground either side of the wall's middle line is kept clear of paths and what's put up along them, and
		/// how far apart around the ring it's marked, in meters - near enough that no path slips between two marks
		/// </summary>
		private const float KeepHalf = 0.8f;
		private const float KeepStep = 0.5f;

		/// <summary>
		/// A stretch of the way around the wall, from one angle to another, in radians counterclockwise from the east
		/// </summary>
		private struct Span
		{
			public float From;
			public float To;
		}

		/// <summary>
		/// How far a wooden gate can stand from a walled village's ring to be one of its wall's gates, in meters
		/// </summary>
		private const float RingSlack = 0.5f;

		/// <summary>
		/// Checks whether a door is one of the gates in a loaded village's stake wall - a wooden gate on its ring
		/// </summary>
		/// <param name="door">The door</param>
		/// <returns>True when it is</returns>
		internal static bool IsWallGate(Door door)
		{
			if (!door || Utils.GetPrefabName(door.gameObject) != GatePrefab)
			{
				return(false);
			}
			Vector3 at = door.transform.position;
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || village.IsCity())
				{
					continue;
				}
				float radius = village.Zdo.GetFloat(VillageFarmhouses.FenceKey, 0f);
				if (radius > 0f && OnRing(Utils.DistanceXZ(at, village.Farm), radius) && GetsWall(VillageCooking.BiomeAt(village.Farm)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a collider is a leaf of one of the gates in a loaded village's stake wall, the part that swings
		/// open on its rigidbody, rather than its post (see IsWallGate)
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="door">Set to its gate, or null when it's no door's</param>
		/// <returns>True when it is</returns>
		internal static bool IsWallGateLeaf(Collider collider, out Door door)
		{
			door = ((collider != null && collider.attachedRigidbody != null) ? collider.GetComponentInParent<Door>() : null);
			if (door == null)
			{
				return(false);
			}
			return(IsWallGate(door));
		}

		/// <summary>
		/// Checks whether a point is near the ring of a loaded village's stake wall
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="reach">How far from the ring counts as near, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool NearWall(Vector3 point, float reach)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || village.IsCity())
				{
					continue;
				}
				float radius = village.Zdo.GetFloat(VillageFarmhouses.FenceKey, 0f);
				if (radius > 0f && Mathf.Abs(Utils.DistanceXZ(point, village.Farm) - radius) <= reach + RingSlack && GetsWall(VillageCooking.BiomeAt(village.Farm)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether something standing a distance from a village's middle stands on its wall's ring
		/// </summary>
		/// <param name="distance">How far it stands from the middle, across the ground, in meters</param>
		/// <param name="radius">How far the wall stands from the middle, in meters</param>
		/// <returns>True when it's within RingSlack of the ring</returns>
		internal static bool OnRing(float distance, float radius)
		{
			return(Mathf.Abs(distance - radius) <= RingSlack);
		}

		/// <summary>
		/// How near one of a way in's two gates a cart is in the way through it, in meters - far enough to take in every
		/// cart that holds the pair open, which is measured from the middle between them (see VikingDoors.CartHold)
		/// </summary>
		private const float CartReach = VikingDoors.CartHold + GateWidth / 4f;

		/// <summary>
		/// Checks whether a cart is in the way through a way in, from where one of its gates stands
		/// </summary>
		/// <param name="gate">Where the gate's middle stands, seen from above</param>
		/// <param name="cart">Where the cart stands, seen from above</param>
		/// <param name="margin">How much farther from the gate still counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool CartInWay(Vector2 gate, Vector2 cart, float margin)
		{
			return((cart - gate).magnitude <= CartReach + margin);
		}

		/// <summary>
		/// Checks whether a cart at a point is in the way through one of the gates in a village's stake wall. The gates
		/// are only looked through for a point near the wall's ring
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="point">Where the cart stands</param>
		/// <param name="margin">How much farther from a gate still counts, in meters</param>
		/// <returns>True when it is, false for a village with no stake wall</returns>
		internal static bool BlocksGate(Village village, Vector3 point, float margin)
		{
			if (village.Zdo == null || village.IsCity())
			{
				return(false);
			}
			float radius = village.Zdo.GetFloat(VillageFarmhouses.FenceKey, 0f);
			if (radius <= 0f || Mathf.Abs(Utils.DistanceXZ(point, village.Farm) - radius) > CartReach + margin + RingSlack)
			{
				return(false);
			}
			Vector2 cart = new Vector2(point.x, point.z);
			foreach (Door door in VikingDoors.Loaded())
			{
				if (!door)
				{
					continue;
				}
				Vector3 at = door.transform.position;
				if (CartInWay(new Vector2(at.x, at.z), cart, margin) && OnRing(Utils.DistanceXZ(at, village.Farm), radius) && IsWallGate(door))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a village of a biome has a stake wall around it
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>True for the Mountains and the Plains</returns>
		internal static bool GetsWall(int biome)
		{
			return(biome == ResourceBook.Mountain || biome == ResourceBook.Plains);
		}

		/// <summary>
		/// Works out how far from a village's middle a pen stands with its back against the wall - its back corners on
		/// the wall's middle line, so the stake walls along its back run on from the rest of the wall
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="half">Half the pen's size inside its fence, across and along it, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float PenDistance(float radius, Vector2 half)
		{
			return(Mathf.Sqrt(Mathf.Max(0f, radius * radius - half.y * half.y)) - half.x - HalfThickness);
		}

		/// <summary>
		/// Plans a village's wall once its other paths are found - where its ways in go (see Ways), and a path to each one
		/// no path runs through yet, from just outside the wall through its gates to the nearest of the village's paths
		/// inside it, or to the fire when there are none. A way in standing in the water or in a building, where no gate
		/// goes up, gets no path. The ground along the wall and the paths to its ways in is kept clear of what's found after
		/// </summary>
		/// <param name="grid">The village's ground, with its paths marked</param>
		/// <param name="farm">The village's middle</param>
		/// <param name="radius">How far its wall stands from its middle, in meters</param>
		/// <param name="pens">The pens against the wall</param>
		/// <param name="legs">The paths the village is laid with</param>
		/// <param name="fire">Where the village's fire stands or goes</param>
		/// <param name="openingAt">Picks where the first way in goes when no path crosses the wall (see Ways)</param>
		/// <param name="footprints">What the ways in keep their distance from besides the pens against the wall</param>
		/// <returns>The plan</returns>
		internal static Plan Find(VillagePaths.Grid grid, Vector3 farm, float radius, List<PenBack> pens, List<List<Vector3>> legs, Vector3 fire, System.Func<float> openingAt, List<Footprint> footprints)
		{
			Plan plan = new Plan { Radius = radius, Pens = pens };
			if (radius <= 0f)
			{
				return(plan);
			}
			List<List<Vector2>> paths = legs.ConvertAll((List<Vector3> leg) => leg.ConvertAll((Vector3 point) => new Vector2(point.x - farm.x, point.z - farm.z)));
			plan.Ways = Ways(radius, pens, paths, openingAt, footprints, (float way) => OpenAt(grid, farm, radius, way));
			List<float> unserved = Unserved(radius, plan.Ways, Crossings(radius, paths));
			// Checked before the wall's own ground is marked
			unserved.RemoveAll((float way) => !grid.IsClear(OnWay(farm, radius, way)));
			Keep(grid, farm, radius);
			List<Vector3> inside = new List<Vector3>();
			foreach (List<Vector3> leg in legs)
			{
				inside.AddRange(leg.FindAll((Vector3 point) => Utils.DistanceXZ(point, farm) <= radius - LegReach));
			}
			foreach (float way in unserved)
			{
				List<Vector3> leg = new List<Vector3>();
				// No point lies right on the ring, where rounding could count the crossing twice
				for (int past = LegReach; past > -LegReach; past--)
				{
					Vector3 point = OnWay(farm, radius + past, way);
					if (past != 0 && (past < 0 || grid.IsClear(point)))
					{
						leg.Add(grid.OnGround(point));
					}
				}
				Vector3 start = OnWay(farm, radius - LegReach, way);
				Vector3 toward = (VillagePortals.NearestPoint(inside, start, out Vector3 nearest) ? nearest : fire);
				List<Vector3> rest = grid.FindPathFrom(start, toward);
				if (rest == null)
				{
					Plugin.Log.LogWarning("Couldn't find a path from the gates at " + Coords.Of(OnWay(farm, radius, way)) + " to the rest of the village at " + Coords.Of(farm));
					continue;
				}
				leg.AddRange(rest);
				grid.MarkPath(leg);
				plan.Legs.Add(leg);
			}
			return(plan);
		}

		/// <summary>
		/// Gets the spot some way out from a village's middle toward a way in
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="distance">How far out, in meters</param>
		/// <param name="way">The way in's angle around the ring, in radians counterclockwise from the east</param>
		/// <returns>The spot, at the middle's height</returns>
		private static Vector3 OnWay(Vector3 farm, float distance, float way)
		{
			return(farm + new Vector3(Mathf.Cos(way), 0f, Mathf.Sin(way)) * distance);
		}

		/// <summary>
		/// Checks whether a way in would stand on dry, open ground - at its middle, at the far side of each of its gates
		/// and just outside it
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="farm">The village's middle</param>
		/// <param name="radius">How far its wall stands from its middle, in meters</param>
		/// <param name="way">The way in's angle around the ring, in radians</param>
		/// <returns>True when it would</returns>
		private static bool OpenAt(VillagePaths.Grid grid, Vector3 farm, float radius, float way)
		{
			float gateHalf = GateHalf(radius);
			return(grid.IsClear(OnWay(farm, radius, way)) && grid.IsClear(OnWay(farm, radius, way - gateHalf)) && grid.IsClear(OnWay(farm, radius, way + gateHalf)) && grid.IsClear(OnWay(farm, radius + LegReach, way)));
		}

		/// <summary>
		/// Keeps the ground along a village's wall clear of the paths, and what's put up along them, found after
		/// </summary>
		/// <param name="grid">The village's ground</param>
		/// <param name="farm">The village's middle</param>
		/// <param name="radius">How far its wall stands from its middle, in meters</param>
		private static void Keep(VillagePaths.Grid grid, Vector3 farm, float radius)
		{
			List<VillagePaths.Blocker> blockers = new List<VillagePaths.Blocker>();
			int count = Mathf.CeilToInt(2f * Mathf.PI * radius / KeepStep);
			for (int i = 0; i < count; i++)
			{
				blockers.Add(new VillagePaths.Blocker { Center = OnWay(farm, radius, 2f * Mathf.PI * i / count), Radius = KeepHalf, Kind = VillagePaths.Kind.Avoid });
			}
			grid.Mark(blockers);
		}

		/// <summary>
		/// Lists the ways in that no path runs through, within ServedReach of their middle
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="ways">The ways in, each its middle's angle around the ring, in radians</param>
		/// <param name="crossings">Where the paths cross the ring, in radians (see Crossings)</param>
		/// <returns>Those with no path</returns>
		internal static List<float> Unserved(float radius, List<float> ways, List<float> crossings)
		{
			return(ways.FindAll((float way) => !crossings.Exists((float crossing) => Mathf.Abs(Mathf.DeltaAngle(way * Mathf.Rad2Deg, crossing * Mathf.Rad2Deg)) * Mathf.Deg2Rad * radius <= ServedReach)));
		}

		/// <summary>
		/// Lists the pens that stand against a village's wall, by their places around its middle
		/// </summary>
		/// <param name="pens">The village's pens</param>
		/// <param name="farm">The village's middle</param>
		/// <returns>Those against the wall</returns>
		internal static List<PenBack> Backs(List<FarmPens.Pen> pens, Vector3 farm)
		{
			return(pens.FindAll((FarmPens.Pen pen) => pen.AgainstWall).ConvertAll((FarmPens.Pen pen) => new PenBack { Center = new Vector2(pen.Center.x - farm.x, pen.Center.z - farm.z), Yaw = pen.Yaw, Half = FarmPens.Half(pen.Animal) }));
		}

		/// <summary>
		/// Lists the ground a village's houses, fields, windmill and the pens away from its wall stand on
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="houses">Its houses</param>
		/// <param name="plots">Its fields</param>
		/// <param name="pens">Its pens</param>
		/// <param name="generator">The farm's generator's ZDO, which notes where its windmill was planned</param>
		/// <returns>Their footprints</returns>
		internal static List<Footprint> Footprints(Vector3 farm, List<VillagePaths.House> houses, List<FarmPlots.Plot> plots, List<FarmPens.Pen> pens, ZDO generator)
		{
			List<Footprint> footprints = new List<Footprint>();
			foreach (VillagePaths.House house in houses)
			{
				footprints.Add(FootprintOf(farm, house.Center, house.Yaw, Village.HouseHalf(house)));
			}
			foreach (FarmPlots.Plot plot in plots)
			{
				footprints.Add(FootprintOf(farm, plot.Center, plot.Yaw, FarmPlots.FenceHalf(plot.Beds.Count)));
			}
			foreach (FarmPens.Pen pen in pens)
			{
				if (!pen.AgainstWall)
				{
					footprints.Add(FootprintOf(farm, pen.Center, pen.Yaw, FarmPens.Half(pen.Animal)));
				}
			}
			if (FarmMill.Planned(generator, out Vector3 mill, out float millYaw))
			{
				footprints.Add(FootprintOf(farm, mill, millYaw, FarmMill.GroundHalf(VillageCooking.BiomeAt(farm))));
			}
			return(footprints);
		}

		/// <summary>
		/// Gets the ground something in a village stands on, by its place around the village's middle
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="center">Where its own middle stands</param>
		/// <param name="yaw">Which way it's turned, in degrees</param>
		/// <param name="half">How far it reaches from its middle across it and along it, in meters</param>
		/// <returns>Its footprint</returns>
		private static Footprint FootprintOf(Vector3 farm, Vector3 center, float yaw, Vector2 half)
		{
			return(new Footprint { Center = new Vector2(center.x - farm.x, center.z - farm.z), Yaw = yaw, Half = half });
		}

		/// <summary>
		/// Works out how much open ground a way in's gates have between them and the nearest of some footprints
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="way">The way in's middle, as its angle around the ring in radians</param>
		/// <param name="footprints">The footprints</param>
		/// <returns>The distance, in meters, 0 when one reaches the gates, and the most a float holds with none</returns>
		internal static float Room(float radius, float way, List<Footprint> footprints)
		{
			Vector2 middle = new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * radius;
			Vector2 along = new Vector2(-Mathf.Sin(way), Mathf.Cos(way)) * (GateWidth / 2f);
			float room = float.MaxValue;
			foreach (Footprint footprint in footprints)
			{
				for (int i = -2; i <= 2; i++)
				{
					Vector2 local = Turn(middle + along * (i / 2f) - footprint.Center, -footprint.Yaw);
					Vector2 outside = new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - footprint.Half.x), Mathf.Max(0f, Mathf.Abs(local.y) - footprint.Half.y));
					room = Mathf.Min(room, outside.magnitude);
				}
			}
			return(room);
		}

		/// <summary>
		/// Finds where a way in goes that no path fixes in place - the nearest spot around the ring, no farther than a
		/// shift, on open ground with GateRoom between its gates and everything around. With no such spot it's the one with
		/// the most room, on open ground if there's any, and with pens' backs all along, the spot it was meant for, moved
		/// off them
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="at">The spot it was meant for, as its angle around the ring in radians</param>
		/// <param name="shift">The farthest it's moved either way, in radians</param>
		/// <param name="penBacks">The stretch of the ring along each pen's back, whole (see ClearOfPens)</param>
		/// <param name="footprints">What it keeps its distance from, the pens against the wall among them</param>
		/// <param name="stands">Checks whether an angle around the ring is open ground for gates (see OpenAt)</param>
		/// <returns>Its angle, in radians</returns>
		private static float SpotWithRoom(float radius, float at, float shift, List<Span> penBacks, List<Footprint> footprints, System.Func<float, bool> stands)
		{
			float gateHalf = GateHalf(radius);
			float step = SpotStep / radius;
			float best = ClearOfPens(at, gateHalf, penBacks);
			float most = -1f;
			bool bestStands = false;
			for (int i = 0; i * step <= shift; i++)
			{
				for (int side = 1; side >= ((i == 0) ? 1 : -1); side -= 2)
				{
					float spot = Wrap(at + side * i * step);
					// A spot on a pen's back is moved off it
					if (ClearOfPens(spot, gateHalf, penBacks) != spot)
					{
						continue;
					}
					bool open = stands(spot);
					float room = Mathf.Min(GateRoom, Room(radius, spot, footprints));
					if (open && room >= GateRoom)
					{
						return(spot);
					}
					if ((open && !bestStands) || (open == bestStands && room > most))
					{
						bestStands = open;
						most = room;
						best = spot;
					}
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out the stretch of the ring along a pen's back, whole, ending before it starts when it runs past the east
		/// </summary>
		/// <param name="pen">The pen</param>
		/// <returns>The stretch</returns>
		private static Span BackSpan(PenBack pen)
		{
			float a = Angle(pen.Center + Turn(new Vector2(-pen.Half.x - HalfThickness, -pen.Half.y), pen.Yaw));
			float b = Angle(pen.Center + Turn(new Vector2(-pen.Half.x - HalfThickness, pen.Half.y), pen.Yaw));
			// The shorter way between its two corners, which a pen is always far narrower than half the ring
			return((Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) < 0f) ? new Span { From = b, To = a } : new Span { From = a, To = b });
		}

		/// <summary>
		/// Works out where a wall's ways in go - wherever a path crosses the ring, just past a pen whose back it would fall
		/// on, and spread over the long stretches between those, each with room around it (see SpotWithRoom)
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="pens">The pens against the wall</param>
		/// <param name="paths">The village's paths, each a line of points in meters east and north of its middle</param>
		/// <param name="openingAt">Picks where around the wall the first way in goes, when no path crosses it, in radians
		/// counterclockwise from the east</param>
		/// <param name="footprints">What the ways in keep their distance from besides those pens</param>
		/// <param name="stands">Checks whether an angle around the ring is open ground for gates (see OpenAt)</param>
		/// <returns>The ways in, each its middle's angle around the ring, in radians</returns>
		internal static List<float> Ways(float radius, List<PenBack> pens, List<List<Vector2>> paths, System.Func<float> openingAt, List<Footprint> footprints, System.Func<float, bool> stands)
		{
			List<Span> penBacks = pens.ConvertAll(BackSpan);
			List<Footprint> around = new List<Footprint>(footprints);
			around.AddRange(pens.ConvertAll((PenBack pen) => new Footprint { Center = pen.Center, Yaw = pen.Yaw, Half = pen.Half }));
			float gateHalf = GateHalf(radius);
			float spacing = GateSpacing / radius;
			List<float> ways = new List<float>();
			foreach (float crossing in Crossings(radius, paths))
			{
				AddWay(ways, ClearOfPens(crossing, gateHalf, penBacks), spacing);
			}
			if (ways.Count == 0)
			{
				ways.Add(SpotWithRoom(radius, Wrap(openingAt()), Mathf.PI, penBacks, around, stands));
			}
			SplitLongStretches(ways, spacing, (float at) => SpotWithRoom(radius, at, MaxShift * Mathf.Deg2Rad, penBacks, around, stands));
			return(ways);
		}

		/// <summary>
		/// Works out how far a way in reaches either side of its middle around the ring
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <returns>How far, in radians</returns>
		private static float GateHalf(float radius)
		{
			return(Mathf.Asin(Mathf.Min(1f, GateWidth / 2f / radius)));
		}

		/// <summary>
		/// Lays out the stake walls and gates of a village's wall - stake walls along the back of each pen against it, two
		/// gates at each way in, and stake walls around the rest of the ring no more than PieceLength apart
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="pens">The pens against the wall</param>
		/// <param name="ways">The ways in (see Ways)</param>
		/// <returns>The stake walls and gates</returns>
		internal static List<Piece> Lay(float radius, List<PenBack> pens, List<float> ways)
		{
			List<Piece> pieces = new List<Piece>();
			List<Span> taken = new List<Span>();
			foreach (PenBack pen in pens)
			{
				int count = Mathf.Max(1, Mathf.RoundToInt(2f * pen.Half.y / PieceLength));
				float step = 2f * pen.Half.y / count;
				for (int i = 0; i < count; i++)
				{
					Vector2 local = new Vector2(-pen.Half.x - HalfThickness, -pen.Half.y + (i + 0.5f) * step);
					pieces.Add(new Piece { Center = pen.Center + Turn(local, pen.Yaw), Yaw = pen.Yaw + 90f, PenBack = true });
				}
				Span back = BackSpan(pen);
				AddSpan(taken, back.From, back.To);
			}
			float gateHalf = GateHalf(radius);
			foreach (float way in ways)
			{
				AddSpan(taken, Wrap(way - gateHalf), Wrap(way + gateHalf));
				pieces.AddRange(Gates(radius, way, gateHalf));
			}
			foreach (Span free in Complement(taken))
			{
				float length = radius * (free.To - free.From);
				int count = Mathf.CeilToInt(length / PieceLength - 0.001f);
				if (count <= 0)
				{
					continue;
				}
				float step = (free.To - free.From) / count;
				for (int i = 0; i < count; i++)
				{
					float angle = free.From + (i + 0.5f) * step;
					Vector2 center = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * Mathf.Cos(step / 2f));
					pieces.Add(new Piece { Center = center, Yaw = -angle * Mathf.Rad2Deg - 90f });
				}
			}
			return(pieces);
		}

		/// <summary>
		/// Finds where a village's paths cross its wall's ring
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="paths">The paths, each a line of points in meters east and north of the middle</param>
		/// <returns>Each crossing's angle around the ring, in radians counterclockwise from the east</returns>
		internal static List<float> Crossings(float radius, List<List<Vector2>> paths)
		{
			List<float> crossings = new List<float>();
			foreach (List<Vector2> path in paths)
			{
				for (int i = 0; i + 1 < path.Count; i++)
				{
					Vector2 a = path[i];
					Vector2 d = path[i + 1] - a;
					float qa = Vector2.Dot(d, d);
					float qb = 2f * Vector2.Dot(a, d);
					float qc = Vector2.Dot(a, a) - radius * radius;
					float discriminant = qb * qb - 4f * qa * qc;
					if (qa <= 0f || discriminant < 0f)
					{
						continue;
					}
					float root = Mathf.Sqrt(discriminant);
					foreach (float t in new float[] { (-qb - root) / (2f * qa), (-qb + root) / (2f * qa) })
					{
						// A crossing right at a point between two stretches is the next stretch's, so it's found once
						if (t >= 0f && t < 1f)
						{
							crossings.Add(Angle(a + d * t));
						}
					}
				}
			}
			return(crossings);
		}

		/// <summary>
		/// Adds a way in to the wall, or makes it one with a way in already within spacing of it, halfway between them
		/// </summary>
		/// <param name="ways">The ways in, each its middle's angle around the ring, in radians</param>
		/// <param name="at">The new way in's angle, in radians</param>
		/// <param name="spacing">The least room between two ways in, in radians</param>
		private static void AddWay(List<float> ways, float at, float spacing)
		{
			for (int i = 0; i < ways.Count; i++)
			{
				float delta = Mathf.DeltaAngle(ways[i] * Mathf.Rad2Deg, at * Mathf.Rad2Deg) * Mathf.Deg2Rad;
				if (Mathf.Abs(delta) < spacing)
				{
					ways[i] = Wrap(ways[i] + delta / 2f);
					return;
				}
			}
			ways.Add(at);
		}

		/// <summary>
		/// Moves a way in that would fall on a pen's back just past the pen, on whichever side it's nearer
		/// </summary>
		/// <param name="at">The way in's angle around the ring, in radians</param>
		/// <param name="gateHalf">How far the way in reaches either side of its middle, in radians</param>
		/// <param name="penBacks">The stretch of the ring along each pen's back, whole, ending before it starts when it
		/// runs past the east</param>
		/// <returns>Its angle clear of the pens, in radians</returns>
		private static float ClearOfPens(float at, float gateHalf, List<Span> penBacks)
		{
			for (int tries = 0; tries < MaxTries; tries++)
			{
				bool moved = false;
				foreach (Span span in penBacks)
				{
					float length = Wrap(span.To - span.From);
					float middle = Wrap(span.From + length / 2f);
					float reach = length / 2f + gateHalf;
					float delta = Mathf.DeltaAngle(middle * Mathf.Rad2Deg, at * Mathf.Rad2Deg) * Mathf.Deg2Rad;
					if (Mathf.Abs(delta) < reach)
					{
						at = Wrap(middle + ((delta >= 0f) ? reach + 0.001f : -reach - 0.001f));
						moved = true;
					}
				}
				if (!moved)
				{
					break;
				}
			}
			return(at);
		}

		/// <summary>
		/// Adds ways in between those a wall has until there are LeastWays of them and no stretch between two is longer than
		/// LongestStretch, splitting the longest each time into parts of about MaxStretch
		/// </summary>
		/// <param name="ways">The ways in, at least one, each its middle's angle around the ring, in radians</param>
		/// <param name="spacing">The least room between two ways in, in radians</param>
		/// <param name="spotNear">Finds where a way in meant for an angle around the ring goes (see SpotWithRoom)</param>
		private static void SplitLongStretches(List<float> ways, float spacing, System.Func<float, float> spotNear)
		{
			for (int tries = 0; tries < MaxTries; tries++)
			{
				ways.Sort();
				float longest = 0f;
				float from = 0f;
				for (int i = 0; i < ways.Count; i++)
				{
					float next = ((i + 1 < ways.Count) ? ways[i + 1] : ways[0] + 2f * Mathf.PI);
					if (next - ways[i] > longest)
					{
						longest = next - ways[i];
						from = ways[i];
					}
				}
				float degrees = longest * Mathf.Rad2Deg;
				if (ways.Count >= LeastWays && degrees <= LongestStretch + 0.01f)
				{
					return;
				}
				// Split by the parts it ends up in, each as long as MaxStretch and a way in moved at both ends
				int parts = Mathf.Max(2, Mathf.CeilToInt((degrees - 2f * MaxShift) / MaxStretch - 0.001f));
				AddWay(ways, spotNear(Wrap(from + longest * (parts / 2) / parts)), spacing);
			}
		}

		/// <summary>
		/// Lays out the two gates of a way in, side by side across it, each with its post on its outer side so their
		/// leaves meet in the middle
		/// </summary>
		/// <param name="radius">How far the wall stands from the village's middle, in meters</param>
		/// <param name="at">The way in's middle, in radians counterclockwise from the east</param>
		/// <param name="gateHalf">How far it reaches either side of its middle, in radians</param>
		/// <returns>The gates</returns>
		private static List<Piece> Gates(float radius, float at, float gateHalf)
		{
			Vector2 from = new Vector2(Mathf.Cos(at - gateHalf), Mathf.Sin(at - gateHalf)) * radius;
			Vector2 to = new Vector2(Mathf.Cos(at + gateHalf), Mathf.Sin(at + gateHalf)) * radius;
			float yaw = -at * Mathf.Rad2Deg - 90f;
			// A gate's post is on its own right, which the gate nearer from is turned around to put on its outer side
			return(new List<Piece>
			{
				new Piece { Center = Vector2.Lerp(from, to, 0.25f), Yaw = yaw + 180f, Gate = true },
				new Piece { Center = Vector2.Lerp(from, to, 0.75f), Yaw = yaw, Gate = true }
			});
		}

		/// <summary>
		/// Brings an angle around the ring into 0 to two pi radians
		/// </summary>
		/// <param name="angle">The angle, in radians</param>
		/// <returns>The same angle, from 0 to two pi</returns>
		private static float Wrap(float angle)
		{
			float full = 2f * Mathf.PI;
			return(((angle % full) + full) % full);
		}

		/// <summary>
		/// Works out how far a point is from a line segment
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="a">One end of the segment</param>
		/// <param name="b">The other end</param>
		/// <returns>The distance</returns>
		internal static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
		{
			Vector2 ab = b - a;
			float lengthSquared = ab.sqrMagnitude;
			float t = ((lengthSquared > 0f) ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared) : 0f);
			return((point - (a + ab * t)).magnitude);
		}

		/// <summary>
		/// Gets a point's angle around the village's middle
		/// </summary>
		/// <param name="point">The point, in meters east and north of the middle</param>
		/// <returns>The angle, from 0 to two pi radians counterclockwise from the east</returns>
		internal static float Angle(Vector2 point)
		{
			float angle = Mathf.Atan2(point.y, point.x);
			return((angle < 0f) ? angle + 2f * Mathf.PI : angle);
		}

		/// <summary>
		/// Turns a point in a pen's frame by its yaw, the way FarmPlots.Turn does, east and north
		/// </summary>
		/// <param name="local">The point, across and along the pen</param>
		/// <param name="yaw">The pen's yaw, in degrees</param>
		/// <returns>The turned point</returns>
		private static Vector2 Turn(Vector2 local, float yaw)
		{
			Vector3 turned = FarmPlots.Turn(new Vector3(local.x, 0f, local.y), yaw);
			return(new Vector2(turned.x, turned.z));
		}

		/// <summary>
		/// Adds a stretch of the way around to a list, split in two where it runs past the east
		/// </summary>
		/// <param name="spans">The list</param>
		/// <param name="from">Where it starts, from 0 to two pi radians</param>
		/// <param name="to">Where it ends, from 0 to two pi radians, before from when it runs past the east</param>
		private static void AddSpan(List<Span> spans, float from, float to)
		{
			if (to >= from)
			{
				spans.Add(new Span { From = from, To = to });
				return;
			}
			spans.Add(new Span { From = from, To = 2f * Mathf.PI });
			spans.Add(new Span { From = 0f, To = to });
		}

		/// <summary>
		/// Works out the stretches of the way around that none of a list's stretches covers
		/// </summary>
		/// <param name="taken">The stretches covered, none running past the east</param>
		/// <returns>The stretches left, in order from the east</returns>
		private static List<Span> Complement(List<Span> taken)
		{
			List<Span> sorted = new List<Span>(taken);
			sorted.Sort((Span x, Span y) => x.From.CompareTo(y.From));
			List<Span> free = new List<Span>();
			float at = 0f;
			foreach (Span span in sorted)
			{
				if (span.From > at)
				{
					free.Add(new Span { From = at, To = span.From });
				}
				at = Mathf.Max(at, span.To);
			}
			if (at < 2f * Mathf.PI)
			{
				free.Add(new Span { From = at, To = 2f * Mathf.PI });
			}
			return(free);
		}

		/// <summary>
		/// Puts up a village's stake wall once its ground is reshaped and its pens built (see Lay) - each stake wall set
		/// into the ground under it, and each gate standing on it, shut. Those but a pen's are left out where they'd stand
		/// in the water or in a building, and the log says what each building in the way was
		/// </summary>
		/// <param name="farm">The village's middle</param>
		/// <param name="plan">Where its wall and ways in go</param>
		/// <param name="pens">Its pens, whose fences don't keep the wall from going up</param>
		public static void Build(Vector3 farm, Plan plan, List<FarmPens.Pen> pens)
		{
			float radius = plan.Radius;
			GameObject prefab = ZNetScene.instance.GetPrefab(Prefab);
			GameObject gatePrefab = ZNetScene.instance.GetPrefab(GatePrefab);
			if (prefab == null || gatePrefab == null)
			{
				Plugin.Log.LogWarning("Couldn't find the " + Prefab + " or " + GatePrefab + " prefab to wall the village at " + Coords.Of(farm));
				return;
			}
			if (radius <= 0f)
			{
				Plugin.Log.LogWarning("The village at " + Coords.Of(farm) + " has no fence distance noted to put its stake wall at");
				return;
			}
			List<Piece> pieces = Lay(radius, plan.Pens, plan.Ways);
			float water = ZoneSystem.instance.m_waterLevel;
			int built = 0;
			int gates = 0;
			int wet = 0;
			Dictionary<string, int> blockedBy = new Dictionary<string, int>();
			foreach (Piece piece in pieces)
			{
				Vector3 center = farm + new Vector3(piece.Center.x, 0f, piece.Center.y);
				Quaternion rotation = Quaternion.Euler(0f, piece.Yaw, 0f);
				Vector3 along = rotation * Vector3.right * (PieceLength / 2f);
				float ground = Mathf.Min(ZoneSystem.instance.GetGroundHeight(center), Mathf.Min(ZoneSystem.instance.GetGroundHeight(center - along), ZoneSystem.instance.GetGroundHeight(center + along)));
				center.y = ground - Sink;
				if (!piece.PenBack)
				{
					if (ground < water)
					{
						wet++;
						continue;
					}
					string blocker = InTheWay(center, rotation, pens);
					if (blocker != null)
					{
						blockedBy[blocker] = (blockedBy.TryGetValue(blocker, out int count) ? count : 0) + 1;
						continue;
					}
				}
				if (piece.Gate)
				{
					VillageRecords.MarkBuilt(Object.Instantiate(gatePrefab, new Vector3(center.x, ground + GateLift, center.z), rotation));
					gates++;
					continue;
				}
				VillageRecords.MarkBuilt(Object.Instantiate(prefab, center, rotation));
				built++;
			}
			int blocked = 0;
			List<string> blockers = new List<string>();
			foreach (KeyValuePair<string, int> entry in blockedBy)
			{
				blocked += entry.Value;
				blockers.Add(entry.Value + " by " + entry.Key);
			}
			Plugin.Log.LogInfo("Put up " + built + " stake walls and " + gates + " gates " + radius.ToString("F0") + "m around the village at " + Coords.Of(farm) + ", " + plan.Pens.Count + " pens backing onto them and " + plan.Legs.Count + " paths laid to gates no other path runs through, leaving out " + wet + " in the water and " + blocked + " in the way of a building" + ((blockers.Count > 0) ? " (" + string.Join(", ", blockers) + ")" : ""));
		}

		/// <summary>
		/// The layer of what keeps a stake wall from going up - building pieces. The wall runs on through rocks
		/// </summary>
		private static int blockMask;

		/// <summary>
		/// Finds the building piece standing where a stake wall or gate would go - but not another of the wall's stake
		/// walls or gates, or a piece of a pen's fence, wall or gate, which the wall meets at a pen's back corners
		/// </summary>
		/// <param name="foot">Where the stake wall's foot would stand</param>
		/// <param name="rotation">Which way it would be turned</param>
		/// <param name="pens">The village's pens</param>
		/// <returns>The prefab name of what's in the way, or null when nothing is</returns>
		private static string InTheWay(Vector3 foot, Quaternion rotation, List<FarmPens.Pen> pens)
		{
			if (blockMask == 0)
			{
				blockMask = LayerMask.GetMask("piece");
			}
			foreach (Collider collider in Physics.OverlapBox(foot + Vector3.up * (ClearLift + ClearHalf.y), ClearHalf, rotation, blockMask, QueryTriggerInteraction.Ignore))
			{
				ZNetView view = collider.GetComponentInParent<ZNetView>();
				GameObject root = ((view != null) ? view.gameObject : collider.gameObject);
				string name = Utils.GetPrefabName(root);
				if (name == Prefab || name == GatePrefab || pens.Exists((FarmPens.Pen pen) => FarmPens.OnFence(pen, root.transform.position)))
				{
					continue;
				}
				return(name);
			}
			return(null);
		}
	}
}
