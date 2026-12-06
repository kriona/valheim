using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the hover text of the Vikings' item stands (see VillageItemStands)
	/// </summary>
	public class VillageItemStandsTests
	{
		/// <summary>
		/// Checks that the line offering to take the item goes, leaving the name and the line for turning it
		/// </summary>
		[Fact]
		public void LeavesOutTheTakeLine()
		{
			Assert.Equal("Item stand ( Sword )\n[Shift + E] Change orientation", VillageItemStands.WithoutOffer("Item stand ( Sword )\n[Hold E] Take\n[Shift + E] Change orientation"));
			Assert.Equal("Item stand ( Sword )", VillageItemStands.WithoutOffer("Item stand ( Sword )\n[Hold E] Take"));
			Assert.Equal("Item stand", VillageItemStands.WithoutOffer("Item stand\n[1-8] Attach"));
		}

		/// <summary>
		/// Checks that text with no second line, or none at all, is left as it is
		/// </summary>
		[Fact]
		public void LeavesAOneLineTextAlone()
		{
			Assert.Equal("Item stand", VillageItemStands.WithoutOffer("Item stand"));
			Assert.Equal("", VillageItemStands.WithoutOffer(""));
			Assert.Null(VillageItemStands.WithoutOffer(null));
		}
	}
}
