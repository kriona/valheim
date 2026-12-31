using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which low roof edges the paths are kept out from under, and the box that keeps them out
	/// </summary>
	public class LowEavesTests
	{
		/// <summary>
		/// The height of a roof piece's pivot over the ground in a blueprint building whose ground is level with its
		/// floors' tops, in meters
		/// </summary>
		private const float Pivot = 2.002f - 0.099f;

		/// <summary>
		/// Makes the corners of the box of an outer corner's plank, as the game's wood_roof_ocorner has it, sloping down
		/// toward +x, turned around the piece's middle
		/// </summary>
		/// <param name="ground">The height of the ground under the piece</param>
		/// <param name="turn">How far the piece is turned, in degrees</param>
		/// <returns>The eight corners, in the world</returns>
		private static Vector3[] Plank(float ground, float turn)
		{
			Vector3[] corners = new Vector3[]
			{
				new Vector3(-0.618f, 0.86f, -0.493f),
				new Vector3(1.081f, 0.02f, -0.493f),
				new Vector3(-0.618f, 0.86f, -0.993f),
				new Vector3(1.081f, 0.02f, -0.993f),
				new Vector3(-0.662f, 0.77f, -0.493f),
				new Vector3(1.036f, -0.07f, -0.493f),
				new Vector3(-0.662f, 0.77f, -0.993f),
				new Vector3(1.036f, -0.07f, -0.993f)
			};
			for (int i = 0; i < corners.Length; i++)
			{
				corners[i] = Turned(corners[i], turn) + Vector3.up * (ground + Pivot);
			}
			return(corners);
		}

		/// <summary>
		/// Turns a point around the vertical, the way Unity turns a piece
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="degrees">How far, in degrees</param>
		/// <returns>The point turned</returns>
		private static Vector3 Turned(Vector3 point, float degrees)
		{
			float angle = degrees * Mathf.Deg2Rad;
			float cos = Mathf.Cos(angle);
			float sin = Mathf.Sin(angle);
			return(new Vector3(point.x * cos + point.z * sin, point.y, point.z * cos - point.x * sin));
		}

		/// <summary>
		/// Checks that an outer corner's edge over ground level with the floors is too low, whichever way it's turned
		/// </summary>
		/// <param name="turn">How far the piece is turned, in degrees</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(90f)]
		[InlineData(315f)]
		[InlineData(337.5f)]
		public void OuterCornerOverLeveledGroundIsTooLow(float turn)
		{
			Assert.True(LowEaves.LowEdge(Plank(31.3f, turn), out Vector3 start, out Vector3 end));
			Assert.Equal(0.5f, Vector3.Distance(start, end), 3);
			Assert.Equal(31.3f + 1.833f, start.y, 3);
			Assert.True(LowEaves.TooLow(start.y - 31.3f));
		}

		/// <summary>
		/// Checks that an edge is blocked only while a body doesn't fit under it and the navmesh may still run there
		/// </summary>
		/// <param name="room">The room under the edge</param>
		/// <param name="low">Whether it's blocked</param>
		[Theory]
		[InlineData(0.3f, false)]
		[InlineData(1.55f, false)]
		[InlineData(1.65f, true)]
		[InlineData(1.833f, true)]
		[InlineData(1.855f, false)]
		[InlineData(1.96f, false)]
		public void BlocksOnlyEdgesABodyDoesNotFitUnder(float room, bool low)
		{
			Assert.Equal(low, LowEaves.TooLow(room));
		}

		/// <summary>
		/// Checks that the box runs the length of the edge, from in the ground up to it, and is centered on it
		/// </summary>
		/// <param name="turn">How far the piece is turned, in degrees</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(337.5f)]
		public void BoxStandsUnderTheWholeEdge(float turn)
		{
			LowEaves.LowEdge(Plank(31.3f, turn), out Vector3 start, out Vector3 end);
			LowEaves.EdgeBox(start, end, 31.3f, out Vector3 center, out Vector3 size, out Vector3 along);
			Vector3 middle = Turned(new Vector3(1.036f, 0f, -0.743f), turn);
			Assert.Equal(middle.x, center.x, 3);
			Assert.Equal(middle.z, center.z, 3);
			Assert.Equal(LowEaves.BoxDepth, size.x, 3);
			Assert.Equal(0.5f, size.z, 3);
			Assert.Equal(31.3f - LowEaves.BoxSunk, center.y - size.y / 2f, 3);
			Assert.Equal(31.3f + 1.833f, center.y + size.y / 2f, 3);
			Assert.Equal(1f, Mathf.Abs(Vector3.Dot(along, Turned(Vector3.forward, turn))), 3);
		}

		/// <summary>
		/// Checks that a box standing on one corner has no low edge
		/// </summary>
		[Fact]
		public void BoxOnItsCornerHasNoLowEdge()
		{
			Vector3[] corners = new Vector3[]
			{
				new Vector3(0f, 0f, 0f),
				new Vector3(1f, 0.5f, 0f),
				new Vector3(0f, 0.5f, 1f),
				new Vector3(0f, 1f, 0f)
			};
			Assert.False(LowEaves.LowEdge(corners, out Vector3 _, out Vector3 _));
		}
	}
}
