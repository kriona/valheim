using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when the debug panel stands between the player's inventory and a viking's, and where
	/// </summary>
	public class VikingInventoryDebugTests
	{
		/// <summary>
		/// Checks that wide room between two inventories, either way around, holds the panel a gap in from each
		/// </summary>
		[Fact]
		public void FitsBetweenInventoriesWithRoom()
		{
			Rect player = Rect.MinMaxRect(0f, 0f, 400f, 300f);
			Rect viking = Rect.MinMaxRect(800f, 0f, 1200f, 300f);
			Assert.True(VikingInventoryDebug.Between(player, viking, out float left, out float right));
			Assert.True(left > 400f && right < 800f);
			Assert.True(VikingInventoryDebug.Between(viking, player, out float leftAgain, out float rightAgain));
			Assert.Equal(left, leftAgain);
			Assert.Equal(right, rightAgain);
		}

		/// <summary>
		/// Checks that room narrower than MinSideWidth, or inventories that overlap across, leave the panel under the
		/// viking's inventory
		/// </summary>
		[Fact]
		public void StaysUnderWithoutRoom()
		{
			Rect player = Rect.MinMaxRect(0f, 0f, 400f, 300f);
			Rect close = Rect.MinMaxRect(400f + VikingInventoryDebug.MinSideWidth, 0f, 1000f, 300f);
			Assert.False(VikingInventoryDebug.Between(player, close, out float _, out float _));
			Rect overlapping = Rect.MinMaxRect(300f, -400f, 700f, -100f);
			Assert.False(VikingInventoryDebug.Between(player, overlapping, out float _, out float _));
		}
	}
}
