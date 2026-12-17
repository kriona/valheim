using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a viking jumping out of a cart's bed it stands in - whether it stands in the bed, and which side it jumps
	/// </summary>
	public class CartJumpTests
	{
		/// <summary>
		/// Checks that a viking jumps over whichever of the cart's sides or its back faces nearest the way it's going,
		/// never over the front, where the shafts stick out
		/// </summary>
		[Fact]
		public void JumpsOverTheSideNearestItsWayButNeverTheFront()
		{
			Vector3 forward = new Vector3(0f, 0f, 1f);
			Vector3 right = new Vector3(1f, 0f, 0f);
			AssertWay(right, VillageLife.CartJumpWay(forward, right, new Vector3(5f, 0f, 1f)));
			AssertWay(-right, VillageLife.CartJumpWay(forward, right, new Vector3(-5f, 0f, 2f)));
			AssertWay(-forward, VillageLife.CartJumpWay(forward, right, new Vector3(0.5f, 0f, -5f)));
			Vector3 ahead = VillageLife.CartJumpWay(forward, right, new Vector3(0f, 3f, 5f));
			Assert.True(Vector3.Dot(ahead, forward) <= 0f);
			Assert.Equal(0f, ahead.y, 3);
		}

		/// <summary>
		/// Checks that a viking stands in a cart's bed only inside its shape, seen from above, with its feet up off the
		/// cart's bottom - not beside it, nor on the ground under its edge
		/// </summary>
		[Fact]
		public void StandsInTheBedOnlyInsideAndAboveItsBottom()
		{
			Bounds bounds = new Bounds(new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.2f, 3f));
			Assert.True(VillageLife.InCartBed(new Vector3(0.2f, 0.6f, 0.5f), bounds));
			Assert.True(VillageLife.InCartBed(new Vector3(0f, 0.25f + VillageLife.CartBedLift, 0f), bounds));
			Assert.False(VillageLife.InCartBed(new Vector3(0f, 0.2f, 0f), bounds));
			Assert.False(VillageLife.InCartBed(new Vector3(1f, 0.6f, 0f), bounds));
			Assert.False(VillageLife.InCartBed(new Vector3(0f, 0.6f, -1.6f), bounds));
		}

		/// <summary>
		/// Checks that a way found is the one expected
		/// </summary>
		/// <param name="expected">The way expected</param>
		/// <param name="found">The way found</param>
		private static void AssertWay(Vector3 expected, Vector3 found)
		{
			Assert.Equal(expected.x, found.x, 3);
			Assert.Equal(expected.y, found.y, 3);
			Assert.Equal(expected.z, found.z, 3);
		}
	}
}
