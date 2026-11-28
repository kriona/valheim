namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how many status effect icons fit across a row under an inventory, and how far apart they stand
	/// </summary>
	public class VikingInventoryStatusTests
	{
		/// <summary>
		/// Checks that a row with room for more than MinPerRow at the HUD's spacing keeps that spacing
		/// </summary>
		[Fact]
		public void WideRowKeepsTheHudsSpacing()
		{
			Assert.Equal(7, VikingInventoryStatus.PerRow(750f, 100f, out float step));
			Assert.Equal(100f, step);
		}

		/// <summary>
		/// Checks that a row with room for only five at the HUD's spacing fits MinPerRow closer together, the last
		/// starting within it
		/// </summary>
		[Fact]
		public void NarrowRowFitsSixCloser()
		{
			Assert.Equal(VikingInventoryStatus.MinPerRow, VikingInventoryStatus.PerRow(590f, 100f, out float step));
			Assert.True(step < 100f);
			Assert.True((VikingInventoryStatus.MinPerRow - 1) * step < 590f);
		}

		/// <summary>
		/// Checks that a row not laid out yet, with no width, holds one at the HUD's spacing rather than none
		/// </summary>
		[Fact]
		public void RowWithNoWidthHoldsOne()
		{
			Assert.Equal(1, VikingInventoryStatus.PerRow(0f, 100f, out float step));
			Assert.Equal(100f, step);
		}
	}
}
