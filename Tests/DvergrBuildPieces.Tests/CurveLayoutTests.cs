using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests where a curved wall's parts go, for the curve of 2m walls and of 1m walls - its two halves meeting in the
	/// middle of the curve, its ends where the game's walls end, its slats meeting on their far faces, its snow bent along
	/// it, and the boxes of the game's wall read the right way round
	/// </summary>
	public class CurveLayoutTests
	{
		/// <summary>
		/// How close two points have to be to count as the same
		/// </summary>
		private const float Close = 0.0001f;

		/// <summary>
		/// Checks that the second wall's pole is the first wall's pole, for both ways the curve faces
		/// </summary>
		[Theory]
		[InlineData(2, 1)]
		[InlineData(2, -1)]
		[InlineData(1, 1)]
		[InlineData(1, -1)]
		public void HalvesShareThePole(int wall, int side)
		{
			CurveLayout arc = Layout(wall);
			CurveLayout.Pose pivot = CurveLayout.Compose(arc.Partner(side), new CurveLayout.Pose { Position = arc.Pivot(side, -1) });
			AssertSame(arc.Pivot(side, 1), pivot.Position);
		}

		/// <summary>
		/// Checks that each half finds the other where it is - the second half's search, from where the first half puts
		/// it, lands back on the first half, facing the way it faces
		/// </summary>
		[Theory]
		[InlineData(2, 1)]
		[InlineData(2, -1)]
		[InlineData(1, 1)]
		[InlineData(1, -1)]
		public void EachHalfFindsTheOther(int wall, int side)
		{
			CurveLayout arc = Layout(wall);
			CurveLayout.Pose second = arc.OtherHalf(side, 1);
			CurveLayout.Pose back = CurveLayout.Compose(second, arc.OtherHalf(side, -1));
			AssertSame(Vector3.zero, back.Position);
			Assert.Equal(0f, Mathf.DeltaAngle(0f, back.Yaw), 3);
		}

		/// <summary>
		/// Checks that the curve starts at the first wall's end, ends at the second wall's, and that both halves end at
		/// the same middle point
		/// </summary>
		[Theory]
		[InlineData(2, 1)]
		[InlineData(2, -1)]
		[InlineData(1, 1)]
		[InlineData(1, -1)]
		public void HalvesMeetAndEndWhereTheWallsDo(int wall, int side)
		{
			CurveLayout arc = Layout(wall);
			CurveLayout.Pose partner = arc.Partner(side);
			arc.Ends(side, 1, out Vector3 firstEnd, out Vector3 firstMiddle);
			arc.Ends(side, -1, out Vector3 secondEnd, out Vector3 secondMiddle);
			AssertSame(new Vector3(-arc.HalfWall, 0f, 0f), firstEnd);
			AssertSame(new Vector3(arc.HalfWall, 0f, 0f), secondEnd);
			AssertSame(firstMiddle, CurveLayout.Compose(partner, new CurveLayout.Pose { Position = secondMiddle }).Position);
			AssertSame(arc.FarEnd(side), CurveLayout.Compose(partner, new CurveLayout.Pose { Position = secondEnd }).Position);
			Assert.Equal(CurveLayout.Radius, Flat(arc.FarEnd(side) - arc.Pivot(side, 1)).magnitude, 4);
		}

		/// <summary>
		/// Checks that the 2m walls' curve is a quarter circle in an L, its second wall's middle a wall's length along and
		/// half a wall's length across, and the 1m walls' an eighth of one
		/// </summary>
		[Fact]
		public void CurvesCoverTheirAngles()
		{
			Assert.Equal(90f, CurveLayout.Arc90.Angle, 4);
			Assert.Equal(45f, CurveLayout.Arc45.Angle, 4);
			CurveLayout.Pose partner = CurveLayout.Arc90.Partner(1);
			AssertSame(new Vector3(1f, 0f, 1f), partner.Position);
			Assert.Equal(-90f, partner.Yaw, 4);
			Assert.Equal(-45f, CurveLayout.Arc45.Partner(1).Yaw, 4);
		}

		/// <summary>
		/// Checks that each slat of the second half lands, in the first wall's space, where the first half's slats would
		/// go on around the curve - so the two halves are one curve
		/// </summary>
		[Theory]
		[InlineData(2, 1)]
		[InlineData(2, -1)]
		[InlineData(1, 1)]
		[InlineData(1, -1)]
		public void SecondHalfContinuesTheFirst(int wall, int side)
		{
			CurveLayout arc = Layout(wall);
			int last = (2 * arc.SegmentsPerHalf) - 1;
			for (int segment = 0; segment < arc.SegmentsPerHalf; segment++)
			{
				CurveLayout.Pose second = CurveLayout.Compose(arc.Partner(side), arc.Place(segment, 0.4f, -0.2f, side, -1));
				CurveLayout.Pose first = arc.Place(last - segment, 0.4f, -0.2f, side, 1);
				AssertSame(first.Position, second.Position);
				Assert.Equal(0f, Mathf.DeltaAngle(first.Yaw, second.Yaw), 3);
			}
		}

		/// <summary>
		/// Checks that two slats side by side meet on their faces away from the pole, for a slat in the wall's middle and
		/// for a cross board behind it, whichever way the curve faces and on either half
		/// </summary>
		[Theory]
		[InlineData(2, 1, 1, 0f, 0.15f)]
		[InlineData(2, -1, 1, 0f, 0.15f)]
		[InlineData(2, 1, -1, -0.212f, 0.065f)]
		[InlineData(2, -1, -1, -0.212f, 0.065f)]
		[InlineData(1, 1, 1, 0f, 0.15f)]
		[InlineData(1, -1, -1, -0.212f, 0.065f)]
		public void NeighborsMeetOnTheirFarFaces(int wall, int side, int mirror, float depth, float halfThickness)
		{
			CurveLayout arc = Layout(wall);
			float width = arc.Width(depth, halfThickness, side);
			for (int segment = 0; segment < arc.SegmentsPerHalf - 1; segment++)
			{
				Vector3 end = FarCorner(arc.Place(segment, 0f, depth, side, mirror), width, halfThickness, side, mirror);
				Vector3 start = FarCorner(arc.Place(segment + 1, 0f, depth, side, mirror), -width, halfThickness, side, mirror);
				AssertSame(end, start);
			}
		}

		/// <summary>
		/// Checks that a slat in the 2m walls' curve is a little wider than the game wall's, which leaves a 2m wall's four
		/// slats for six around the curve, and one in the 1m walls' curve a little narrower, a 1m wall's two slats for four
		/// </summary>
		[Fact]
		public void SlatsFillTheCurve()
		{
			Assert.InRange(CurveLayout.Arc90.Width(0f, 0.15f, 1), 0.55f, 0.58f);
			Assert.InRange(CurveLayout.Arc45.Width(0f, 0.15f, 1), 0.4f, 0.45f);
			Assert.True(CurveLayout.Arc90.Width(-0.212f, 0.065f, 1) > CurveLayout.Arc90.Width(-0.212f, 0.065f, -1));
		}

		/// <summary>
		/// Checks that bending keeps the wall's end of the curve where it was, takes the wall's other end to the middle of
		/// the curve, and keeps a point's height and its depth in front of or behind the wall
		/// </summary>
		[Theory]
		[InlineData(2, 1, 1)]
		[InlineData(2, 1, -1)]
		[InlineData(2, -1, 1)]
		[InlineData(2, -1, -1)]
		[InlineData(1, 1, 1)]
		[InlineData(1, -1, -1)]
		public void BendFollowsTheCurve(int wall, int side, int mirror)
		{
			CurveLayout arc = Layout(wall);
			arc.Ends(side, mirror, out Vector3 end, out Vector3 middle);
			AssertSame(end, arc.Bend(new Vector3(-mirror * arc.HalfWall, 0f, 0f), side, mirror));
			AssertSame(middle, arc.Bend(new Vector3(mirror * arc.HalfWall, 0f, 0f), side, mirror));
			Vector3 bent = arc.Bend(new Vector3(0.3f * arc.HalfWall, 0.5f, 0.1f), side, mirror);
			Assert.Equal(0.5f, bent.y, 4);
			Assert.Equal(CurveLayout.Radius - (side * 0.1f), Flat(bent - arc.Pivot(side, mirror)).magnitude, 4);
		}

		/// <summary>
		/// Checks the boxes of the game's wood wall - a slat 0.5m wide, 2m tall and 0.3m thick, and a cross board 2m long -
		/// and which of each box's own axes runs along the wall and which up
		/// </summary>
		[Fact]
		public void ReadsTheWallsBoxes()
		{
			Quaternion slat = new Quaternion(0.5f, 0.5f, -0.5f, 0.5f);
			Vector3 slatScale = new Vector3(0.3f, 0.5f, 2f);
			AssertSame(new Vector3(0.25f, 1f, 0.15f), CurveLayout.HalfExtents(slat, slatScale));
			Assert.Equal(1, CurveLayout.AlongAxis(slat));
			Assert.Equal(2, CurveLayout.UpAxis(slat));
			Quaternion board = new Quaternion(0.7071068f, 0f, -0.7071068f, 0f);
			Vector3 boardExtents = CurveLayout.HalfExtents(board, new Vector3(0.13f, 0.181f, 2f));
			Assert.Equal(1f, boardExtents.x, 4);
			Assert.Equal(2, CurveLayout.AlongAxis(board));
			Assert.Equal(1, CurveLayout.UpAxis(board));
		}

		/// <summary>
		/// Checks that turning a point matches Quaternion.Euler's turn about the up axis - a quarter turn takes x to -z
		/// </summary>
		[Fact]
		public void TurnsLikeEuler()
		{
			AssertSame(new Vector3(0f, 0f, -1f), CurveLayout.Turn(Vector3.right, 90f));
			AssertSame(new Vector3(1f, 0f, 0f), CurveLayout.Turn(Vector3.forward, 90f));
		}

		/// <summary>
		/// The curve built from walls of a length
		/// </summary>
		/// <param name="wall">The walls' length in meters, 2 or 1</param>
		/// <returns>The curve's layout</returns>
		private static CurveLayout Layout(int wall)
		{
			return((wall == 1) ? CurveLayout.Arc45 : CurveLayout.Arc90);
		}

		/// <summary>
		/// The corner of a box placed on the curve on its face away from the pole, at one end of it along the curve
		/// </summary>
		/// <param name="pose">Where the box is</param>
		/// <param name="width">The box's width, negative for the corner at its start</param>
		/// <param name="halfThickness">Half the box's thickness</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first wall, -1 for the second</param>
		/// <returns>The corner</returns>
		private static Vector3 FarCorner(CurveLayout.Pose pose, float width, float halfThickness, int side, int mirror)
		{
			// The box's z runs toward the pole for side +1 and away from it for -1, and its x along the curve for the first
			// wall and back along it for the second
			Vector3 corner = new Vector3(mirror * width * 0.5f, 0f, -side * halfThickness);
			return(pose.Position + CurveLayout.Turn(corner, pose.Yaw));
		}

		/// <summary>
		/// A point with its height dropped
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The point on the ground plane</returns>
		private static Vector3 Flat(Vector3 point)
		{
			return(new Vector3(point.x, 0f, point.z));
		}

		/// <summary>
		/// Checks that two points are the same, to within Close on each axis
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertSame(Vector3 expected, Vector3 actual)
		{
			Assert.True(Mathf.Abs(expected.x - actual.x) < Close && Mathf.Abs(expected.y - actual.y) < Close && Mathf.Abs(expected.z - actual.z) < Close, "expected " + expected.ToString("F4") + " but found " + actual.ToString("F4"));
		}
	}
}
