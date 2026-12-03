using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages keep beehives
	/// </summary>
	public class VillageHivesTests
	{
		/// <summary>
		/// Checks that only Meadows, Black Forest and Plains villages keep beehives
		/// </summary>
		[Fact]
		public void OnlyBiomesBeesLiveInKeepHives()
		{
			Assert.True(VillageHives.AllowedIn(ResourceBook.Meadows));
			Assert.True(VillageHives.AllowedIn(ResourceBook.BlackForest));
			Assert.True(VillageHives.AllowedIn(ResourceBook.Plains));
			Assert.False(VillageHives.AllowedIn(ResourceBook.Swamp));
			Assert.False(VillageHives.AllowedIn(ResourceBook.Mountain));
			Assert.False(VillageHives.AllowedIn(ResourceBook.Mistlands));
			Assert.False(VillageHives.AllowedIn(ResourceBook.AshLands));
			Assert.False(VillageHives.AllowedIn(ResourceBook.DeepNorth));
		}
	}
}
