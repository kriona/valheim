using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a cart takes up - the whole of it, which is cut out of the navmesh, and its bed, without the shafts its
	/// puller stands between
	/// </summary>
	public class CartObstacleTests
	{
		/// <summary>
		/// How far ahead of the game's cart's origin its handle is, in meters
		/// </summary>
		private const float Handle = 2.08f;

		/// <summary>
		/// Makes the parts of the game's cart, in its own space - its floor, a side, the wheels and the two shafts
		/// </summary>
		/// <returns>The box around each</returns>
		private static List<Bounds> Cart()
		{
			return(new List<Bounds>
			{
				Box(-0.75f, 0.75f, 0.46f, 0.52f, -1.05f, 1.01f),
				Box(0.7f, 0.75f, 0.46f, 0.94f, -1.01f, 0.99f),
				Box(0.74f, 0.86f, 0.01f, 1.03f, -0.64f, 0.38f),
				Box(-0.86f, -0.74f, 0.01f, 1.03f, -0.64f, 0.38f),
				Box(-0.65f, -0.55f, 0.54f, 0.64f, 0.97f, 2.2f),
				Box(0.55f, 0.65f, 0.54f, 0.64f, 0.97f, 2.2f)
			});
		}

		/// <summary>
		/// Checks that what's cut out of the navmesh holds every part of the cart, its shafts included
		/// </summary>
		[Fact]
		public void TheWholeCartHoldsEveryPart()
		{
			Assert.True(CartObstacle.Surround(Cart(), float.PositiveInfinity, out Bounds whole));
			AssertBox(Box(-0.86f, 0.86f, 0.01f, 1.03f, -1.05f, 2.2f), whole);
		}

		/// <summary>
		/// Checks that the bed leaves out the shafts, so a viking pulling the cart, or walking up to its handle on ground
		/// higher than the cart's, doesn't stand in it, while one behind the front board does
		/// </summary>
		[Fact]
		public void APullerBetweenTheShaftsIsNotInTheBed()
		{
			Assert.True(CartObstacle.Surround(Cart(), Handle, out Bounds bed));
			AssertBox(Box(-0.86f, 0.86f, 0.01f, 1.03f, -1.05f, 1.01f), bed);
			Assert.False(VillageLife.InCartBed(new Vector3(0f, 0.4f, Handle), bed));
			Assert.False(VillageLife.InCartBed(new Vector3(0f, 0.6f, 1.3f), bed));
			Assert.True(VillageLife.InCartBed(new Vector3(0f, 0.52f, 0.8f), bed));
		}

		/// <summary>
		/// Checks that a cart with no parts, or only shafts, has no bed
		/// </summary>
		[Fact]
		public void OnlyShaftsMakeNoBed()
		{
			Assert.False(CartObstacle.Surround(new List<Bounds>(), Handle, out Bounds _));
			Assert.False(CartObstacle.Surround(new List<Bounds> { Box(0.55f, 0.65f, 0.54f, 0.64f, 0.97f, 2.2f) }, Handle, out Bounds _));
		}

		/// <summary>
		/// Checks that a part's box is the same however the cart is turned, as it's moved from the part to the cart
		/// </summary>
		/// <param name="degrees">Which way the cart faces</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(45f)]
		[InlineData(130f)]
		public void APartTakesUpTheSameHoweverTheCartIsTurned(float degrees)
		{
			Bounds part = Box(-0.75f, 0.75f, 0f, 1f, -1f, 1f);
			AssertBox(part, CartObstacle.Moved(part, Turned(-degrees) * Turned(degrees)));
		}

		/// <summary>
		/// Checks that a box turned against the space it's moved into grows to hold all of it
		/// </summary>
		[Fact]
		public void ATurnedPartIsHeldWhole()
		{
			float half = 2f * Mathf.Sqrt(0.5f);
			AssertBox(Box(-half, half, 0f, 1f, -half, half), CartObstacle.Moved(Box(-1f, 1f, 0f, 1f, -1f, 1f), Turned(45f)));
		}

		/// <summary>
		/// Makes a turn about the up axis
		/// </summary>
		/// <param name="degrees">How far</param>
		/// <returns>The matrix that turns a point</returns>
		private static Matrix4x4 Turned(float degrees)
		{
			float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
			float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
			Matrix4x4 turn = new Matrix4x4();
			turn.m00 = cos;
			turn.m02 = sin;
			turn.m11 = 1f;
			turn.m20 = -sin;
			turn.m22 = cos;
			turn.m33 = 1f;
			return(turn);
		}

		/// <summary>
		/// Makes a box from its sides
		/// </summary>
		/// <param name="left">Its least x</param>
		/// <param name="right">Its greatest x</param>
		/// <param name="bottom">Its least y</param>
		/// <param name="top">Its greatest y</param>
		/// <param name="back">Its least z</param>
		/// <param name="front">Its greatest z</param>
		/// <returns>The box</returns>
		private static Bounds Box(float left, float right, float bottom, float top, float back, float front)
		{
			return(new Bounds(new Vector3((left + right) / 2f, (bottom + top) / 2f, (back + front) / 2f), new Vector3(right - left, top - bottom, front - back)));
		}

		/// <summary>
		/// Checks two boxes are the same, give or take rounding
		/// </summary>
		/// <param name="expected">The box expected</param>
		/// <param name="actual">The box found</param>
		private static void AssertBox(Bounds expected, Bounds actual)
		{
			Assert.True((expected.min - actual.min).magnitude < 0.001f && (expected.max - actual.max).magnitude < 0.001f, "Expected " + expected.min + " to " + expected.max + " but got " + actual.min + " to " + actual.max);
		}
	}
}
