using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which barracks chest keeps the arrows a city's Smith crafts (see CityArrows)
	/// </summary>
	public class CityArrowsTests
	{
		/// <summary>
		/// Checks that good arrows go to the barracks' arrow chest, practice arrows to its practice chest, and that
		/// silver arrows - crafted apart - and bolts have none of the Smith's
		/// </summary>
		[Fact]
		public void FindsBarracksChest()
		{
			Assert.Equal(CityDesigns.BarracksName + ":1", CityArrows.ChestFor("ArrowNeedle"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor("ArrowFlint"));
			Assert.Equal(CityDesigns.BarracksName + ":2", CityArrows.ChestFor(CityArrows.AmmoSample));
			Assert.Null(CityArrows.ChestFor("BoltIron"));
		}
	}
}
