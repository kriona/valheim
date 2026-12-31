using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Vikings take from their home's food chests on waking (see CityRestock)
	/// </summary>
	public class CityRestockTests
	{
		/// <summary>
		/// Checks that a viking keeps a day's worth of each of its own diet's foods and its meads, and nothing else
		/// </summary>
		[Fact]
		public void KeepsTheDaysFoodAndMead()
		{
			// A day of 1800 seconds and a food lasting 1200, eaten again once 60% worn off, is 2.5 meals, so 3
			Assert.Equal(3, CityRestock.Kept("CookedLoxMeat", false, 1800f, 1200f, CityFood.Diet.Deer));
			Assert.Equal(1, CityRestock.Kept(CityFood.CookedDeerMeat, false, 1800f, 3000f, CityFood.Diet.Deer));
			Assert.Equal(0, CityRestock.Kept(CityFood.CookedDeerMeat, false, 1800f, 3000f, CityFood.Diet.Feast));
			Assert.Equal(0, CityRestock.Kept("CookedLoxMeat", true, 1800f, 1200f, CityFood.Diet.Deer));
			Assert.Equal(3, CityRestock.Kept("Bread", true, 1800f, 1200f, CityFood.Diet.Deer));
			Assert.Equal(0, CityRestock.Kept("Bread", false, 1800f, 1200f, CityFood.Diet.Deer));
			Assert.Equal(CityRestock.MeadKept, CityRestock.Kept(CityBrewing.HealingMead, true, 1800f, 0f, CityFood.Diet.Deer));
			Assert.Equal(0, CityRestock.Kept(CityBrewing.HarborHealingMead, true, 1800f, 0f, CityFood.Diet.Deer));
			Assert.Equal(1, CityRestock.Kept(CityBrewing.StaminaMead, false, 1800f, 0f, CityFood.Diet.Deer));
			Assert.Equal(0, CityRestock.Kept("MeadStaminaMinor", false, 1800f, 0f, CityFood.Diet.Deer));
		}

		/// <summary>
		/// Checks that a viking takes only what it's short of, and no more than the chest holds
		/// </summary>
		[Fact]
		public void TakesWhatItsShortOf()
		{
			Assert.Equal(2, CityRestock.Wanted(CityBrewing.HealingMead, false, 1800f, 0f, 0, 10, CityFood.Diet.Deer));
			Assert.Equal(1, CityRestock.Wanted(CityBrewing.HealingMead, false, 1800f, 0f, 1, 10, CityFood.Diet.Deer));
			Assert.Equal(0, CityRestock.Wanted(CityBrewing.HealingMead, false, 1800f, 0f, 3, 10, CityFood.Diet.Deer));
			Assert.Equal(2, CityRestock.Wanted("OnionSoup", false, 1800f, 1200f, 1, 10, CityFood.Diet.Deer));
			Assert.Equal(1, CityRestock.Wanted("OnionSoup", false, 1800f, 1200f, 0, 1, CityFood.Diet.Deer));
		}

		/// <summary>
		/// Checks that a viking restocks from the chests food is delivered to and from, wherever it lives, and no other
		/// </summary>
		[Fact]
		public void RestocksFromItsHomesFoodChests()
		{
			Assert.True(CityRestock.RestocksFrom(CityDesigns.BarracksName + ":3"));
			Assert.True(CityRestock.RestocksFrom(CityDesigns.TavernName + ":0"));
			Assert.True(CityRestock.RestocksFrom("Jarl:0"));
			Assert.True(CityRestock.RestocksFrom("Cookhouse:1"));
			Assert.True(CityRestock.RestocksFrom("Brewery:3"));
			Assert.False(CityRestock.RestocksFrom("Cookhouse:0"));
			Assert.False(CityRestock.RestocksFrom(null));
		}

		/// <summary>
		/// Checks that the barracks' food chests restocked from keep the healing mead and every PC viking's food between
		/// them, each chest one the viking restocks from
		/// </summary>
		[Fact]
		public void BarracksChestsKeepWhatsRestocked()
		{
			foreach (string item in new[] { CityBrewing.HealingMead, "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat })
			{
				bool kept = false;
				for (int i = 3; i <= 7; i++)
				{
					string role = CityDesigns.BarracksName + ":" + i;
					Assert.True(CityRestock.RestocksFrom(role));
					kept |= (CityChests.KeptBy(CityChests.RoleFrom(role), new CityChests.Facts { Prefab = item, MaxStack = 10 }) != null);
				}
				Assert.True(kept, "the barracks keeps no " + item);
			}
		}
	}
}
