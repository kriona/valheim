using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which spots a viking can stand at to use a chest stacked on others or on a shelf, and where it looks at
	/// the chest from there
	/// </summary>
	public class ChestStandTests
	{
		/// <summary>
		/// Checks that a spot on the chest's floor, or on the floor under a chest stacked on others or high on a shelf,
		/// fits for standing at, and one on a floor over the chest, or far below it, doesn't - as for the Smith's top
		/// chest at 43.2, with the floor in front at 41.2 and the upper floor over it at 45.3
		/// </summary>
		/// <param name="stand">The spot's height</param>
		/// <param name="chest">The chest's height</param>
		/// <param name="expected">Whether it fits</param>
		[Theory]
		[InlineData(41.2f, 41.1f, true)]
		[InlineData(41.2f, 42.2f, true)]
		[InlineData(41.2f, 43.2f, true)]
		[InlineData(41.2f, 43.5f, true)]
		[InlineData(45.3f, 43.2f, false)]
		[InlineData(42f, 41.1f, false)]
		[InlineData(37f, 41.1f, false)]
		public void StandsOnTheChestsFloorOrUnderIt(float stand, float chest, bool expected)
		{
			Assert.Equal(expected, VillageLife.StandFitsChest(stand, chest));
		}

		/// <summary>
		/// Checks that a chest is looked at from a spot at the spot's height, where it stands seen from above kept, so the
		/// view runs across the room rather than up into the shelf over it
		/// </summary>
		[Fact]
		public void ChestIsLookedAtFromTheSpotsHeight()
		{
			Vector3 at = VillageLife.ChestAtStand(new Vector3(3402.5f, 42.2f, -433.3f), new Vector3(3402.5f, 41.2f, -434.3f));
			Assert.Equal(3402.5f, at.x, 4);
			Assert.Equal(41.2f, at.y, 4);
			Assert.Equal(-433.3f, at.z, 4);
		}
	}
}
