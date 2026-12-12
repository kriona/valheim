using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the box that builds the ground around the low edge of a roof that comes down to the ground into the roof
	/// area - when a piece gets one, and how far it reaches - and the box around a fire's flames
	/// </summary>
	public class NavmeshRoofsTests
	{
		/// <summary>
		/// How much a worked out value can be off from float rounding
		/// </summary>
		private const float Tolerance = 0.001f;

		/// <summary>
		/// The margin the tests give the box, the mod's own
		/// </summary>
		private const float Margin = 1f;

		/// <summary>
		/// The way the pieces in the tests face
		/// </summary>
		private static readonly Vector3 North = new Vector3(0f, 0f, 1f);

		/// <summary>
		/// Gets the corners of a box in the world from its middle, its axes and its half sizes along them
		/// </summary>
		/// <param name="middle">The box's middle</param>
		/// <param name="x">Its first axis</param>
		/// <param name="y">Its second axis</param>
		/// <param name="z">Its third axis</param>
		/// <param name="half">Its half sizes along the three axes</param>
		/// <returns>The eight corners</returns>
		private static Vector3[] Box(Vector3 middle, Vector3 x, Vector3 y, Vector3 z, Vector3 half)
		{
			Vector3[] corners = new Vector3[8];
			for (int i = 0; i < 8; i++)
			{
				float sx = (((i & 1) == 0) ? -1f : 1f);
				float sy = (((i & 2) == 0) ? -1f : 1f);
				float sz = (((i & 4) == 0) ? -1f : 1f);
				corners[i] = middle + x * (sx * half.x) + y * (sy * half.y) + z * (sz * half.z);
			}
			return(corners);
		}

		/// <summary>
		/// Gets the corners of a 2m wide, 0.1m thick roof piece sloping 45 degrees, its low edge at the ground's height
		/// of 0 and 2m below its upper edge
		/// </summary>
		/// <param name="downhill">The way its low edge lies from its upper edge, seen from above</param>
		/// <param name="lift">How far it's raised</param>
		/// <returns>The eight corners</returns>
		private static Vector3[] Slope(Vector3 downhill, float lift)
		{
			Vector3 uphill = -downhill;
			Vector3 across = Vector3.Cross(Vector3.up, uphill);
			Vector3 along = (uphill + Vector3.up).normalized;
			Vector3 normal = (Vector3.up - uphill).normalized;
			Vector3 middle = uphill * 1f + Vector3.up * (1f + lift);
			return(Box(middle, across, normal, along, new Vector3(1f, 0.05f, Mathf.Sqrt(2f))));
		}

		/// <summary>
		/// Checks that a piece whose low edge is buried in the ground gets a box reaching the margin past its low edge
		/// and both its ends, but no further up than its upper edge
		/// </summary>
		[Fact]
		public void ReachesPastTheLowEdgeAndEnds()
		{
			Vector3[] corners = Slope(-North, 0f);
			Assert.True(NavmeshRoofs.EdgeBox(corners, North, 0.5f, Margin, out Vector3 center, out Vector3 size));
			// The low edge is at 0, less half the piece's thickness, and the upper edge at 2, plus it
			float edge = 0.05f * Mathf.Sqrt(0.5f);
			Assert.Equal(-edge - Margin, center.z - size.z / 2f, Tolerance);
			Assert.Equal(2f + edge, center.z + size.z / 2f, Tolerance);
			Assert.Equal(-1f - Margin, center.x - size.x / 2f, Tolerance);
			Assert.Equal(1f + Margin, center.x + size.x / 2f, Tolerance);
		}

		/// <summary>
		/// Checks that the box reaches from below both the low edge and the ground to above them, and no higher
		/// </summary>
		[Fact]
		public void ReachesJustAboveTheGround()
		{
			Vector3[] corners = Slope(-North, 0f);
			Assert.True(NavmeshRoofs.EdgeBox(corners, North, 0.5f, Margin, out Vector3 center, out Vector3 size));
			float edge = 0.05f * Mathf.Sqrt(0.5f);
			Assert.Equal(-edge - 0.5f, center.y - size.y / 2f, Tolerance);
			Assert.Equal(1f, center.y + size.y / 2f, Tolerance);
		}

		/// <summary>
		/// Checks that a piece sloping down to its side gets its box widened on that side and at both ends, not on its
		/// upper side
		/// </summary>
		[Fact]
		public void FollowsASlopeAcrossThePiece()
		{
			Vector3 east = new Vector3(1f, 0f, 0f);
			Vector3[] corners = Slope(east, 0f);
			Assert.True(NavmeshRoofs.EdgeBox(corners, North, 0f, Margin, out Vector3 center, out Vector3 size));
			float edge = 0.05f * Mathf.Sqrt(0.5f);
			Assert.Equal(edge + Margin, center.x + size.x / 2f, Tolerance);
			Assert.Equal(-2f - edge, center.x - size.x / 2f, Tolerance);
			Assert.Equal(2f + 2f * Margin, size.z, Tolerance);
		}

		/// <summary>
		/// Checks that a piece whose low edge is a meter above the ground, like one on a wall, gets no box
		/// </summary>
		[Fact]
		public void LeavesARoofAboveTheGround()
		{
			Vector3[] corners = Slope(-North, 1f);
			Assert.False(NavmeshRoofs.EdgeBox(corners, North, 0f, Margin, out _, out _));
		}

		/// <summary>
		/// Checks that a low edge up to half a meter above the ground still counts as coming down to it
		/// </summary>
		[Fact]
		public void TakesAnEdgeJustAboveTheGround()
		{
			Vector3[] corners = Slope(-North, 0.4f);
			Assert.True(NavmeshRoofs.EdgeBox(corners, North, 0f, Margin, out _, out _));
		}

		/// <summary>
		/// Checks that a flat piece on the ground gets no box, as it has no low side
		/// </summary>
		[Fact]
		public void LeavesAFlatPiece()
		{
			Vector3[] corners = Box(new Vector3(0f, 0.05f, 0f), Vector3.right, Vector3.up, North, new Vector3(1f, 0.05f, 1f));
			Assert.False(NavmeshRoofs.EdgeBox(corners, North, 0f, Margin, out _, out _));
		}

		/// <summary>
		/// Checks that the box comes out the same whichever way the piece faces, as long as it's turned with it
		/// </summary>
		[Fact]
		public void TurnsWithThePiece()
		{
			Vector3[] corners = Slope(-North, 0f);
			Assert.True(NavmeshRoofs.EdgeBox(corners, North, 0.5f, Margin, out Vector3 center, out Vector3 size));
			Assert.True(NavmeshRoofs.EdgeBox(corners, new Vector3(1f, 0f, 0f), 0.5f, Margin, out Vector3 turnedCenter, out Vector3 turnedSize));
			Assert.Equal(center.x, turnedCenter.x, Tolerance);
			Assert.Equal(center.y, turnedCenter.y, Tolerance);
			Assert.Equal(center.z, turnedCenter.z, Tolerance);
			Assert.Equal(size.x, turnedSize.z, Tolerance);
			Assert.Equal(size.y, turnedSize.y, Tolerance);
			Assert.Equal(size.z, turnedSize.x, Tolerance);
		}

		/// <summary>
		/// Checks that a fire with no flames that burn, like a wall torch, gets no fire area, and one with flames gets
		/// an area reaching the margin past them
		/// </summary>
		[Fact]
		public void BoxesOnlyFlamesThatBurn()
		{
			Assert.False(NavmeshRoofs.FlameBox(0f, out float none));
			Assert.Equal(0f, none, Tolerance);
			Assert.True(NavmeshRoofs.FlameBox(0.6f, out float half));
			Assert.Equal(0.6f + NavmeshRoofs.FireMargin, half, Tolerance);
		}

		/// <summary>
		/// Gets the bounds of a 32m navmesh tile like the game's, from its middle
		/// </summary>
		/// <param name="x">The middle's x</param>
		/// <param name="z">The middle's z</param>
		/// <returns>The tile's bounds</returns>
		private static Bounds Tile(float x, float z)
		{
			return(new Bounds(new Vector3(x, 2500f, z), new Vector3(32f, 6000f, 32f)));
		}

		/// <summary>
		/// Checks that something standing just past a tile's edge, like a stake 1.5m north of it, reaches into the tile
		/// when its reach crosses the edge, and not when it doesn't
		/// </summary>
		[Fact]
		public void ReachesAcrossATileEdge()
		{
			Bounds below = Tile(-3104f, 3168f);
			Vector3 stake = new Vector3(-3105.2f, 37.2f, 3185.5f);
			Assert.True(NavmeshRoofs.Reaches(below, stake, 4f));
			Assert.False(NavmeshRoofs.Reaches(below, stake, 1f));
		}

		/// <summary>
		/// Checks that something standing in a tile reaches it, and something far outside doesn't, whatever its height
		/// </summary>
		[Fact]
		public void ReachesItsOwnTileOnly()
		{
			Bounds tile = Tile(-3104f, 3168f);
			Assert.True(NavmeshRoofs.Reaches(tile, new Vector3(-3100f, 37f, 3170f), 4f));
			Assert.False(NavmeshRoofs.Reaches(tile, new Vector3(-3100f, 37f, 3194f), 4f));
			Assert.False(NavmeshRoofs.Reaches(tile, new Vector3(-3130f, 37f, 3170f), 4f));
			Assert.True(NavmeshRoofs.Reaches(tile, new Vector3(-3100f, 9000f, 3170f), 4f));
		}

		/// <summary>
		/// Checks that a fire standing just past a tile's edge, like a bonfire 1.8m north of it, has its area reach into
		/// the tile when its flames come within FireMargin of the edge, and not when they're smaller
		/// </summary>
		[Fact]
		public void FlamesReachAcrossATileEdge()
		{
			Bounds below = Tile(-3104f, 3232f);
			Vector3 bonfire = new Vector3(-3100.1f, 37.1f, 3249.8f);
			Assert.True(NavmeshRoofs.FlameBox(1.5f, out float big));
			Assert.True(NavmeshRoofs.Reaches(below, bonfire, big));
			Assert.True(NavmeshRoofs.FlameBox(0.6f, out float small));
			Assert.False(NavmeshRoofs.Reaches(below, bonfire, small));
		}
	}
}
