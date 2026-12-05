using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's Weaver and Tavernkeepers craft and where it's kept (see CityCrafts)
	/// </summary>
	public class CityCraftsTests
	{
		/// <summary>
		/// Checks that every chest an item crafted for the city is kept in exists and keeps it
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		[Theory]
		[InlineData(CityCrafts.Cap)]
		[InlineData(CityCrafts.WolfCape)]
		[InlineData(CityCrafts.Crown)]
		[InlineData(CityCrafts.Tankard)]
		[InlineData(CityCrafts.Horn)]
		public void KeepsInItsChests(string item)
		{
			string[] roles = CityCrafts.Chests(item);
			Assert.NotEmpty(roles);
			CityChests.Facts facts = new CityChests.Facts { Prefab = item, MaxStack = 10 };
			foreach (string role in roles)
			{
				CityChests.Kept[] keeps = CityChests.RoleFrom(role);
				Assert.NotNull(keeps);
				Assert.NotNull(CityChests.KeptBy(keeps, facts));
			}
		}

		/// <summary>
		/// Checks how many of each the city keeps - a cap and a Tankard for every Viking sleeping in the taverns and
		/// barracks, a wolf cape for each of the 7 Adventurers, 2 crowns and a horn
		/// </summary>
		[Fact]
		public void KeepsTargets()
		{
			Assert.Equal(CityStock.SharedSleepers, CityCrafts.Target(CityCrafts.Cap));
			Assert.Equal(CityStock.SharedSleepers, CityCrafts.Target(CityCrafts.Tankard));
			Assert.Equal(7, CityCrafts.Target(CityCrafts.WolfCape));
			Assert.Equal(2, CityCrafts.Target(CityCrafts.Crown));
			Assert.Equal(1, CityCrafts.Target(CityCrafts.Horn));
			Assert.Equal(0, CityCrafts.Target("Wood"));
		}

		/// <summary>
		/// Checks that only the Weaver and Tavernkeepers craft, the most needed first
		/// </summary>
		[Fact]
		public void ListsMakers()
		{
			Assert.Equal(new[] { CityCrafts.WolfCape, CityCrafts.Crown, CityCrafts.Cap }, CityCrafts.Makes(CityProfessions.Profession.Weaver));
			Assert.Equal(new[] { CityCrafts.Horn, CityCrafts.Tankard }, CityCrafts.Makes(CityProfessions.Profession.Tavernkeeper));
			Assert.Empty(CityCrafts.Makes(CityProfessions.Profession.Smith));
		}
	}
}
