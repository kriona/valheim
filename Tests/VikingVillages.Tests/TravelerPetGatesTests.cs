using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a traveler's mount works out its way through a village's stake wall - whether the wall stands in its
	/// way, and where it lines up before a gate and comes out past it
	/// </summary>
	public class TravelerPetGatesTests
	{
		/// <summary>
		/// Checks that the wall stands between two spots only when one is inside its ring and the other outside
		/// </summary>
		/// <param name="from">How far the first spot is from the village's middle</param>
		/// <param name="to">How far the second is</param>
		/// <param name="crosses">Whether the wall stands between them</param>
		[Theory]
		[InlineData(50f, 5f, true)]
		[InlineData(5f, 50f, true)]
		[InlineData(10f, 20f, false)]
		[InlineData(40f, 60f, false)]
		public void WallStandsBetweenInsideAndOutside(float from, float to, bool crosses)
		{
			Assert.Equal(crosses, TravelerPetGates.Crosses(from, to, 30f));
		}

		/// <summary>
		/// Checks that the point outside a gate lies Approach farther from the village's middle than the gateway, and the
		/// point inside Approach nearer, both straight out from the middle through the gateway
		/// </summary>
		[Fact]
		public void GateSidesLieStraightOutAndIn()
		{
			Vector3 farm = new Vector3(100f, 20f, -50f);
			Vector3 middle = farm + new Vector3(18f, 1f, 24f);
			Vector3 outside = TravelerPetGates.SidePoint(middle, farm, 1);
			Vector3 inside = TravelerPetGates.SidePoint(middle, farm, -1);
			Assert.Equal(30f + TravelerPetGates.Approach, Utils.DistanceXZ(outside, farm), 3);
			Assert.Equal(30f - TravelerPetGates.Approach, Utils.DistanceXZ(inside, farm), 3);
			Assert.Equal(middle.y, outside.y, 3);
		}
	}
}
