using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a Mountains or Plains village's stake wall is laid out - a ring with no gaps, with a pair of gates
	/// where paths cross it and at least every quarter of the way around, and straight along the backs of the pens
	/// against it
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
			return(VillageStakeWall.Lay(Radius, pens, new List<List<Vector2>>(), () => 0f));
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
			List<VillageStakeWall.Piece> pieces = VillageStakeWall.Lay(Radius, new List<VillageStakeWall.PenBack>(), paths, () => 0f);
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
			List<VillageStakeWall.Piece> gates = VillageStakeWall.Lay(radius, new List<VillageStakeWall.PenBack>(), new List<List<Vector2>>(), () => 0f).Where((VillageStakeWall.Piece piece) => piece.Gate).ToList();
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
