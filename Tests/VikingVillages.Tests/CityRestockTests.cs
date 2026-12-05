using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Vikings living in the barracks take from its chest on waking (see CityRestock)
	/// </summary>
	public class CityRestockTests
	{
		/// <summary>
		/// Checks that a viking keeps its own diet's foods and the healing mead, and nothing else
		/// </summary>
		[Fact]
		public void KeepsOwnDietAndMead()
		{
			Assert.Equal(CityRestock.FoodKept, CityRestock.Kept("CookedLoxMeat", false));
			Assert.Equal(0, CityRestock.Kept("CookedLoxMeat", true));
			Assert.Equal(CityRestock.FoodKept, CityRestock.Kept("Bread", true));
			Assert.Equal(0, CityRestock.Kept("Bread", false));
			Assert.Equal(CityRestock.MeadKept, CityRestock.Kept(CityRestock.Mead, true));
			Assert.Equal(0, CityRestock.Kept("MeadStaminaMedium", false));
		}

		/// <summary>
		/// Checks that a viking takes only what it's short of, and no more than the chest holds
		/// </summary>
		[Fact]
		public void TakesWhatItsShortOf()
		{
			Assert.Equal(2, CityRestock.Wanted(CityRestock.Mead, false, 0, 10));
			Assert.Equal(1, CityRestock.Wanted(CityRestock.Mead, false, 1, 10));
			Assert.Equal(0, CityRestock.Wanted(CityRestock.Mead, false, 3, 10));
			Assert.Equal(1, CityRestock.Wanted("OnionSoup", false, 0, 1));
		}

		/// <summary>
		/// Checks that the chest restocked from keeps the healing mead and every food of both diets
		/// </summary>
		[Fact]
		public void ChestKeepsWhatsRestocked()
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(CityRestock.ChestRole);
			Assert.NotNull(CityChests.KeptBy(keeps, new CityChests.Facts { Prefab = CityRestock.Mead, MaxStack = 10 }));
			foreach (string food in new[] { "Bread", "OnionSoup", "CookedLoxMeat", "LoxPie" })
			{
				Assert.NotNull(CityChests.KeptBy(keeps, new CityChests.Facts { Prefab = food, MaxStack = 10 }));
			}
		}
	}
}
