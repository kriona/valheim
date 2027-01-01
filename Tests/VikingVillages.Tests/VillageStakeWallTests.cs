using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a Mountains or Plains village's stake wall is laid out - a ring with no gaps, with a pair of gates
	/// where paths cross it and about every quarter of the way around, clear of the houses and pens, and straight along
	/// the backs of the pens against it
	/// </summary>
	public class VillageStakeWallTests
	{
		/// <summary>
		/// The wall's distance from the village's middle used in the tests, in meters
		/// </summary>
		private const float Radius = 30f;

		/// <summary>
		/// Lays out a wall with no paths, its first opening to the east
		/// </summary>
		/// <param name="pens">The pens against it</param>
		/// <returns>The stake walls</returns>
		private static List<VillageStakeWall.Piece> LayWall(List<VillageStakeWall.PenBack> pens)
		{
			return(LayWall(Radius, pens, new List<List<Vector2>>()));
		}

		/// <summary>
		/// Lays out a wall, its first opening to the east when no path crosses it
		/// </summary>
		/// <param name="radius">The wall's distance from the village's middle</param>
		/// <param name="pens">The pens against it</param>
		/// <param name="paths">The village's paths</param>
		/// <returns>The stake walls</returns>
		private static List<VillageStakeWall.Piece> LayWall(float radius, List<VillageStakeWall.PenBack> pens, List<List<Vector2>> paths)
		{
			return(VillageStakeWall.Lay(radius, pens, FindWays(radius, pens, paths, 0f, new List<VillageStakeWall.Footprint>())));
		}

		/// <summary>
		/// Works out where a wall's ways in go on open, dry ground
		/// </summary>
		/// <param name="radius">The wall's distance from the village's middle</param>
		/// <param name="pens">The pens against it</param>
		/// <param name="paths">The village's paths</param>
		/// <param name="opening">Where its first opening is meant to go when no path crosses it, in degrees</param>
		/// <param name="houses">The houses in the village</param>
		/// <returns>The ways in, as angles around the ring in radians</returns>
		private static List<float> FindWays(float radius, List<VillageStakeWall.PenBack> pens, List<List<Vector2>> paths, float opening, List<VillageStakeWall.Footprint> houses)
		{
			return(VillageStakeWall.Ways(radius, pens, paths, () => opening * Mathf.Deg2Rad, houses, (float way) => true));
		}

		/// <summary>
		/// Gets a house just inside the wall at an angle around it
		/// </summary>
		/// <param name="degrees">The angle, counterclockwise from the east</param>
		/// <returns>The house</returns>
		private static VillageStakeWall.Footprint HouseAt(float degrees)
		{
			float radians = degrees * Mathf.Deg2Rad;
			return(new VillageStakeWall.Footprint { Center = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (Radius - 6f), Yaw = -degrees, Half = new Vector2(4f, 4f) });
		}

		/// <summary>
		/// Checks that the gates get open ground between them and the pens and houses by the wall, with no more than four
		/// ways in, wherever the first is meant to go
		/// </summary>
		[Fact]
		public void GatesKeepTheirDistanceFromPensAndHouses()
		{
			List<VillageStakeWall.PenBack> pens = new List<VillageStakeWall.PenBack> { PenAt(0f, new Vector2(4f, 4f)), PenAt(180f, new Vector2(4f, 4f)) };
			List<VillageStakeWall.Footprint> houses = new List<VillageStakeWall.Footprint> { HouseAt(90f), HouseAt(270f) };
			List<VillageStakeWall.Footprint> around = new List<VillageStakeWall.Footprint>(houses);
			around.AddRange(pens.ConvertAll((VillageStakeWall.PenBack pen) => new VillageStakeWall.Footprint { Center = pen.Center, Yaw = pen.Yaw, Half = pen.Half }));
			for (float opening = 0f; opening < 360f; opening += 5f)
			{
				List<float> ways = FindWays(Radius, pens, new List<List<Vector2>>(), opening, houses);
				Assert.Equal(VillageStakeWall.LeastWays, ways.Count);
				Assert.All(ways, (float way) => Assert.True(VillageStakeWall.Room(Radius, way, around) >= VillageStakeWall.GateRoom - 1f, "from " + opening + ", the gates at " + way * Mathf.Rad2Deg + " have " + VillageStakeWall.Room(Radius, way, around) + " meters"));
			}
		}

		/// <summary>
		/// Checks that a way in goes where it has the most room when houses stand all around the wall
		/// </summary>
		[Fact]
		public void CrowdedWallsStillHaveFourWaysIn()
		{
			List<VillageStakeWall.Footprint> houses = new List<VillageStakeWall.Footprint>();
			for (int i = 0; i < 12; i++)
			{
				houses.Add(HouseAt(i * 30f));
			}
			List<float> ways = FindWays(Radius, new List<VillageStakeWall.PenBack>(), new List<List<Vector2>>(), 0f, houses);
			Assert.Equal(VillageStakeWall.LeastWays, ways.Count);
			Assert.All(ways, (float way) => Assert.Equal(15f, way * Mathf.Rad2Deg % 30f, 1f));
		}

		/// <summary>
		/// Checks that a way in isn't put where its gates can't go up while there's a spot near it where they can
		/// </summary>
		[Fact]
		public void GatesGoWhereTheyCanStand()
		{
			List<float> ways = VillageStakeWall.Ways(Radius, new List<VillageStakeWall.PenBack>(), new List<List<Vector2>>(), () => 0f, new List<VillageStakeWall.Footprint>(), (float way) => way > 0.2f && way < 6f);
			Assert.All(ways, (float way) => Assert.True(way > 0.2f && way < 6f, way + " radians"));
		}

		/// <summary>
		/// Checks that a path's way in stays where the path runs, however near a house
		/// </summary>
		[Fact]
		public void PathsKeepTheirGatesBesideHouses()
		{
			List<List<Vector2>> paths = new List<List<Vector2>> { new List<Vector2> { Vector2.zero, new Vector2(0f, Radius * 2f) } };
			List<float> ways = FindWays(Radius, new List<VillageStakeWall.PenBack>(), paths, 0f, new List<VillageStakeWall.Footprint> { HouseAt(75f) });
			Assert.Contains(ways, (float way) => Mathf.Abs(way - Mathf.PI / 2f) < 0.001f);
		}

		/// <summary>
		/// Checks that the room by a way in is measured from its gates to a turned house's nearest wall
		/// </summary>
		[Fact]
		public void RoomIsMeasuredToTheNearestWall()
		{
			Assert.Equal(2f, VillageStakeWall.Room(Radius, 0f, new List<VillageStakeWall.Footprint> { HouseAt(0f) }), 2);
			VillageStakeWall.Footprint turned = new VillageStakeWall.Footprint { Center = new Vector2(Radius - 8f, 0f), Yaw = 90f, Half = new Vector2(1f, 5f) };
			Assert.Equal(3f, VillageStakeWall.Room(Radius, 0f, new List<VillageStakeWall.Footprint> { turned }), 2);
		}

		/// <summary>
		/// The middle of the village whose wall is planned over ground in the tests
		/// </summary>
		private static readonly Vector3 Farm = new Vector3(40f, 0f, 40f);

		/// <summary>
		/// Plans a wall over a village with one path, running east and west just north of its middle
		/// </summary>
		/// <param name="height">The ground's height at a point</param>
		/// <param name="pens">The pens against the wall, whose ground is kept clear of paths the way FarmPens.Keep does</param>
		/// <returns>The plan</returns>
		private static VillageStakeWall.Plan PlanWall(System.Func<Vector3, float> height, List<VillageStakeWall.PenBack> pens)
		{
			VillagePaths.Grid grid = new VillagePaths.Grid(Vector3.zero, new Vector3(80f, 0f, 80f), 0f, height);
			grid.Mark(pens.ConvertAll((VillageStakeWall.PenBack pen) => new VillagePaths.Blocker { Center = Farm + new Vector3(pen.Center.x, 0f, pen.Center.y), Radius = pen.Half.magnitude + 1.5f, Kind = VillagePaths.Kind.Avoid }));
			grid.MarkBridgeable();
			List<Vector3> path = new List<Vector3>();
			for (float x = 30f; x <= 50f; x++)
			{
				path.Add(new Vector3(x, 1f, 45f));
			}
			grid.MarkPath(path);
			return(VillageStakeWall.Find(grid, Farm, Radius, pens, new List<List<Vector3>> { path }, Farm, () => 0f, new List<VillageStakeWall.Footprint>()));
		}

		/// <summary>
		/// Checks that a path crosses the wall once, through the middle of a way in, and ends well inside it
		/// </summary>
		/// <param name="plan">The wall's plan</param>
		/// <param name="leg">The path</param>
		private static void RunsThroughAGate(VillageStakeWall.Plan plan, List<Vector3> leg)
		{
			List<Vector2> path = leg.ConvertAll((Vector3 point) => new Vector2(point.x - Farm.x, point.z - Farm.z));
			List<float> crossings = VillageStakeWall.Crossings(Radius, new List<List<Vector2>> { path });
			Assert.Single(crossings);
			Assert.True(VillageStakeWall.Unserved(Radius, plan.Ways, crossings).Count == plan.Ways.Count - 1, "the path crosses the wall at " + crossings[0] + " radians, away from every way in");
			Assert.True(path[0].magnitude > Radius + 1f, "the path starts " + path[0].magnitude + " meters out");
			Assert.True(path[path.Count - 1].magnitude < Radius / 2f, "the path ends " + path[path.Count - 1].magnitude + " meters out");
		}

		/// <summary>
		/// Checks that every way in no path runs through gets a path from outside the wall to the village's paths
		/// </summary>
		[Fact]
		public void GatesWithoutPathsGetOne()
		{
			VillageStakeWall.Plan plan = PlanWall((Vector3 point) => 1f, new List<VillageStakeWall.PenBack>());
			Assert.True(plan.Ways.Count >= 4, plan.Ways.Count + " ways in");
			Assert.Equal(plan.Ways.Count, plan.Legs.Count);
			Assert.All(plan.Legs, (List<Vector3> leg) => RunsThroughAGate(plan, leg));
		}

		/// <summary>
		/// Checks that a way in moved just past a pen, onto the ground kept clear around it, still gets its path
		/// </summary>
		[Fact]
		public void GatesBesidePensGetAPath()
		{
			VillageStakeWall.Plan plan = PlanWall((Vector3 point) => 1f, new List<VillageStakeWall.PenBack> { PenAt(0f, new Vector2(4f, 4f)) });
			Assert.Equal(plan.Ways.Count, plan.Legs.Count);
			Assert.All(plan.Legs, (List<Vector3> leg) => RunsThroughAGate(plan, leg));
		}

		/// <summary>
		/// Checks that a way in standing in water too wide to move out of, where no gate goes up, gets no path
		/// </summary>
		[Fact]
		public void GatesInTheWaterGetNoPath()
		{
			VillageStakeWall.Plan plan = PlanWall((Vector3 point) => ((point.x > 50f) ? -5f : 1f), new List<VillageStakeWall.PenBack>());
			Assert.Equal(plan.Ways.Count - 1, plan.Legs.Count);
			Assert.All(plan.Legs, (List<Vector3> leg) => Assert.All(leg, (Vector3 point) => Assert.True(point.x <= 51f, point + " is in the water")));
		}

		/// <summary>
		/// Checks that a way in meant for a narrow stretch of water moves to dry ground beside it, and gets its path
		/// </summary>
		[Fact]
		public void GatesMoveOutOfNarrowWater()
		{
			VillageStakeWall.Plan plan = PlanWall((Vector3 point) => ((point.x > 65f) ? -5f : 1f), new List<VillageStakeWall.PenBack>());
			Assert.Equal(plan.Ways.Count, plan.Legs.Count);
			Assert.All(plan.Legs, (List<Vector3> leg) => RunsThroughAGate(plan, leg));
		}

		/// <summary>
		/// Checks that a way in counts as having a path only when one crosses the wall near its middle
		/// </summary>
		[Fact]
		public void PathsServeOnlyTheGatesTheyRunThrough()
		{
			List<float> ways = new List<float> { 0f, Mathf.PI };
			Assert.Equal(new List<float> { Mathf.PI }, VillageStakeWall.Unserved(Radius, ways, new List<float> { 2f * Mathf.PI - 0.01f }));
			Assert.Equal(ways, VillageStakeWall.Unserved(Radius, ways, new List<float> { 3f / Radius }));
		}

		/// <summary>
		/// Gets a pen against the wall at an angle around it
		/// </summary>
		/// <param name="degrees">The angle, counterclockwise from the east</param>
		/// <param name="half">Half the pen's size inside its fence</param>
		/// <returns>The pen</returns>
		private static VillageStakeWall.PenBack PenAt(float degrees, Vector2 half)
		{
			float radians = degrees * Mathf.Deg2Rad;
			Vector2 center = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * VillageStakeWall.PenDistance(Radius, half);
			Vector3 way = -new Vector3(center.x, 0f, center.y);
			float yaw = Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg;
			return(new VillageStakeWall.PenBack { Center = center, Yaw = yaw, Half = half });
		}

		/// <summary>
		/// Lists the gaps between neighboring stake walls around the ring, in meters between their middles
		/// </summary>
		/// <param name="pieces">The stake walls</param>
		/// <returns>The gaps, in order around the ring</returns>
		private static List<float> Gaps(List<VillageStakeWall.Piece> pieces)
		{
			List<Vector2> sorted = pieces.Select((VillageStakeWall.Piece piece) => piece.Center).OrderBy((Vector2 center) => VillageStakeWall.Angle(center)).ToList();
			List<float> gaps = new List<float>();
			for (int i = 0; i < sorted.Count; i++)
			{
				gaps.Add(Vector2.Distance(sorted[i], sorted[(i + 1) % sorted.Count]));
			}
			return(gaps);
		}

		/// <summary>
		/// Gets the middle of each way in, between its two gates
		/// </summary>
		/// <param name="pieces">The stake walls and gates</param>
		/// <returns>Each way in's middle, in order around the ring</returns>
		private static List<Vector2> Ways(List<VillageStakeWall.Piece> pieces)
		{
			List<Vector2> gates = pieces.Where((VillageStakeWall.Piece piece) => piece.Gate).Select((VillageStakeWall.Piece piece) => piece.Center).OrderBy((Vector2 center) => VillageStakeWall.Angle(center)).ToList();
			List<Vector2> ways = new List<Vector2>();
			foreach (Vector2 gate in gates)
			{
				Vector2 partner = gates.Where((Vector2 other) => other != gate).OrderBy((Vector2 other) => Vector2.Distance(gate, other)).First();
				Vector2 middle = (gate + partner) / 2f;
				if (!ways.Exists((Vector2 way) => Vector2.Distance(way, middle) < 0.01f))
				{
					ways.Add(middle);
				}
			}
			return(ways);
		}

		/// <summary>
		/// Checks that a wall with no paths through it still has at least four ways in, each a pair of gates, with the
		/// ring's stake walls and gates no more than a stake wall's length apart all around
		/// </summary>
		[Fact]
		public void WallsWithoutPathsHaveFourWaysIn()
		{
			List<VillageStakeWall.Piece> pieces = LayWall(new List<VillageStakeWall.PenBack>());
			Assert.Equal(0, pieces.Count((VillageStakeWall.Piece piece) => piece.Gate) % 2);
			Assert.True(Ways(pieces).Count >= 4, Ways(pieces).Count + " ways in");
			Assert.All(Gaps(pieces), (float gap) => Assert.True(gap > 1f && gap <= VillageStakeWall.PieceLength + 0.01f, gap + " meters"));
		}

		/// <summary>
		/// Checks that the ways in are never more than a quarter of the way around apart
		/// </summary>
		[Fact]
		public void NoStretchRunsPastAQuarter()
		{
			List<float> angles = Ways(LayWall(new List<VillageStakeWall.PenBack>())).Select((Vector2 way) => VillageStakeWall.Angle(way) * Mathf.Rad2Deg).OrderBy((float angle) => angle).ToList();
			for (int i = 0; i < angles.Count; i++)
			{
				float step = angles[(i + 1) % angles.Count] - angles[i];
				step = ((step <= 0f) ? step + 360f : step);
				Assert.True(step <= VillageStakeWall.MaxStretch + 0.01f, step + " degrees");
			}
		}

		/// <summary>
		/// Checks that a path out of the village runs through a way in, with no stake wall across it
		/// </summary>
		[Fact]
		public void PathsRunThroughGates()
		{
			List<List<Vector2>> paths = new List<List<Vector2>> { new List<Vector2> { Vector2.zero, new Vector2(0f, Radius * 2f) } };
			List<VillageStakeWall.Piece> pieces = LayWall(Radius, new List<VillageStakeWall.PenBack>(), paths);
			Assert.Contains(Ways(pieces), (Vector2 way) => Mathf.Abs(way.x) < 0.01f && way.y > 0f);
			Assert.All(pieces.Where((VillageStakeWall.Piece piece) => !piece.Gate), (VillageStakeWall.Piece piece) => Assert.True(VillageStakeWall.DistanceToSegment(piece.Center, paths[0][0], paths[0][1]) >= VillageStakeWall.GateWidth / 2f, piece.Center + " is on the path"));
		}

		/// <summary>
		/// Checks that a path is found crossing the ring once for each time it runs through it, at where it does
		/// </summary>
		[Fact]
		public void FindsWherePathsCrossTheRing()
		{
			List<Vector2> through = new List<Vector2> { new Vector2(-Radius * 2f, 0f), new Vector2(0f, 0f), new Vector2(Radius * 2f, 0f) };
			List<Vector2> inside = new List<Vector2> { new Vector2(-5f, 0f), new Vector2(5f, 3f) };
			List<float> crossings = VillageStakeWall.Crossings(Radius, new List<List<Vector2>> { through, inside });
			Assert.Equal(2, crossings.Count);
			Assert.Contains(crossings, (float angle) => Mathf.Abs(angle - Mathf.PI) < 0.001f);
			Assert.Contains(crossings, (float angle) => angle < 0.001f || angle > 2f * Mathf.PI - 0.001f);
		}

		/// <summary>
		/// Checks that every gate laid out stands on the wall's ring, so it's known for one of the wall's gates and its
		/// leaves are left out of the Vikings' navmesh
		/// </summary>
		/// <param name="radius">The wall's distance from the village's middle</param>
		[Theory]
		[InlineData(18f)]
		[InlineData(34f)]
		public void GatesStandOnTheRing(float radius)
		{
			List<VillageStakeWall.Piece> gates = LayWall(radius, new List<VillageStakeWall.PenBack>(), new List<List<Vector2>>()).Where((VillageStakeWall.Piece piece) => piece.Gate).ToList();
			Assert.NotEmpty(gates);
			Assert.All(gates, (VillageStakeWall.Piece gate) => Assert.True(VillageStakeWall.OnRing(gate.Center.magnitude, radius), gate.Center.magnitude + " meters out"));
			Assert.False(VillageStakeWall.OnRing(radius - 2f, radius));
		}

		/// <summary>
		/// Checks that each pair of gates has its posts on its outer sides, so their leaves meet in the middle
		/// </summary>
		[Fact]
		public void GatePostsStandOnTheOuterSides()
		{
			List<VillageStakeWall.Piece> gates = LayWall(new List<VillageStakeWall.PenBack>()).Where((VillageStakeWall.Piece piece) => piece.Gate).ToList();
			foreach (VillageStakeWall.Piece gate in gates)
			{
				VillageStakeWall.Piece partner = gates.Where((VillageStakeWall.Piece other) => other.Center != gate.Center).OrderBy((VillageStakeWall.Piece other) => Vector2.Distance(gate.Center, other.Center)).First();
				Assert.Equal(VillageStakeWall.GateWidth / 2f, Vector2.Distance(gate.Center, partner.Center), 2);
				Vector3 post = FarmPlots.Turn(new Vector3(1f, 0f, 0f), gate.Yaw);
				Vector2 outward = gate.Center - partner.Center;
				Assert.True(post.x * outward.x + post.z * outward.y > 0f, "the gate at " + gate.Center + " has its post toward its partner");
			}
		}

		/// <summary>
		/// Checks that a pen against the wall sits with its back corners on the wall's line
		/// </summary>
		/// <param name="across">Half the pen's size across</param>
		/// <param name="along">Half its size along</param>
		[Theory]
		[InlineData(4f, 4f)]
		[InlineData(6f, 6f)]
		public void PenCornersMeetTheWall(float across, float along)
		{
			Vector2 half = new Vector2(across, along);
			float distance = VillageStakeWall.PenDistance(Radius, half);
			Vector2 corner = new Vector2(distance + across + VillageStakeWall.HalfThickness, along);
			Assert.Equal(Radius, corner.magnitude, 3);
		}

		/// <summary>
		/// Checks that the wall runs along a pen's back in stake walls its length, turned along it, with no other stake
		/// wall standing behind the pen
		/// </summary>
		/// <param name="half">Half the pen's size across and along</param>
		/// <param name="count">How many stake walls run along its back</param>
		[Theory]
		[InlineData(4f, 4)]
		[InlineData(6f, 6)]
		public void WallRunsAlongPenBacks(float half, int count)
		{
			VillageStakeWall.PenBack pen = PenAt(135f, new Vector2(half, half));
			List<VillageStakeWall.Piece> pieces = LayWall(new List<VillageStakeWall.PenBack> { pen });
			List<VillageStakeWall.Piece> back = pieces.Where((VillageStakeWall.Piece piece) => piece.PenBack).ToList();
			Assert.Equal(count, back.Count);
			Assert.All(back, (VillageStakeWall.Piece piece) => Assert.Equal(pen.Yaw + 90f, piece.Yaw, 3));
			float corner = Mathf.Asin(half / Radius) * Mathf.Rad2Deg;
			Assert.DoesNotContain(pieces, (VillageStakeWall.Piece piece) => !piece.PenBack && Mathf.Abs(Mathf.DeltaAngle(VillageStakeWall.Angle(piece.Center) * Mathf.Rad2Deg, 135f)) < corner);
			Assert.All(Gaps(pieces).Where((float gap) => gap <= VillageStakeWall.PieceLength * 1.5f), (float gap) => Assert.True(gap <= VillageStakeWall.PieceLength + 0.01f, gap + " meters"));
		}

		/// <summary>
		/// Checks that an opening that would fall on a pen's back leaves the pen's stake walls standing
		/// </summary>
		[Fact]
		public void OpeningsLeavePenBacksStanding()
		{
			VillageStakeWall.PenBack pen = PenAt(0f, new Vector2(6f, 6f));
			List<VillageStakeWall.Piece> pieces = LayWall(new List<VillageStakeWall.PenBack> { pen });
			Assert.Equal(6, pieces.Count((VillageStakeWall.Piece piece) => piece.PenBack));
			float corner = Mathf.Asin(6f / Radius) * Mathf.Rad2Deg;
			Assert.DoesNotContain(pieces, (VillageStakeWall.Piece piece) => piece.Gate && Mathf.Abs(Mathf.DeltaAngle(VillageStakeWall.Angle(piece.Center) * Mathf.Rad2Deg, 0f)) < corner);
		}

		/// <summary>
		/// Checks that every cart near enough the middle of a way in to hold its gates open is in the way through it, and
		/// one well inside the wall isn't
		/// </summary>
		[Fact]
		public void ACartHoldingTheGatesOpenIsInTheWay()
		{
			List<Vector2> gates = LayWall(new List<VillageStakeWall.PenBack>()).Where((VillageStakeWall.Piece piece) => piece.Gate).Take(2).Select((VillageStakeWall.Piece piece) => piece.Center).ToList();
			Vector2 middle = (gates[0] + gates[1]) / 2f;
			for (int degrees = 0; degrees < 360; degrees += 10)
			{
				float angle = degrees * Mathf.Deg2Rad;
				Vector2 cart = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * VikingDoors.CartHold;
				Assert.True(gates.Exists((Vector2 gate) => VillageStakeWall.CartInWay(gate, cart, 0f)), degrees + " degrees around");
			}
			Vector2 inside = middle - middle.normalized * 5f;
			Assert.DoesNotContain(gates, (Vector2 gate) => VillageStakeWall.CartInWay(gate, inside, 0f));
			Assert.Contains(gates, (Vector2 gate) => VillageStakeWall.CartInWay(gate, inside, 1f));
		}

		/// <summary>
		/// Checks that each stake wall around the ring is turned along it, its braces facing the village
		/// </summary>
		[Fact]
		public void StakeWallsTurnAlongTheRing()
		{
			foreach (VillageStakeWall.Piece piece in LayWall(new List<VillageStakeWall.PenBack>()).Where((VillageStakeWall.Piece wall) => !wall.Gate))
			{
				Vector3 inward = FarmPlots.Turn(new Vector3(0f, 0f, 1f), piece.Yaw);
				Vector2 toMiddle = -piece.Center.normalized;
				Assert.True(inward.x * toMiddle.x + inward.z * toMiddle.y > 0.99f);
			}
		}
	}
}
