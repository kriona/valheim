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
		[InlineData(CityCrafts.LoxCape)]
		[InlineData(CityCrafts.LinenCape)]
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
		/// Checks that the chests an item crafted for the city is kept in hold at least as many as the city keeps, with the
		/// items not stacking, so the crafter never makes one no chest takes - caps and Tankards in black metal chests of 32
		/// slots, one of Tankards in each tavern, and the rest in reinforced chests of 24
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		[Theory]
		[InlineData(CityCrafts.Cap)]
		[InlineData(CityCrafts.LoxCape)]
		[InlineData(CityCrafts.LinenCape)]
		[InlineData(CityCrafts.Crown)]
		[InlineData(CityCrafts.Tankard)]
		[InlineData(CityCrafts.Horn)]
		public void ChestsHoldTarget(string item)
		{
			CityChests.Facts facts = new CityChests.Facts { Prefab = item, MaxStack = 1 };
			int slots = ((item == CityCrafts.Cap || item == CityCrafts.Tankard) ? 32 : 24);
			int copies = ((item == CityCrafts.Tankard) ? CityDesigns.Taverns : 1);
			int held = 0;
			foreach (string role in CityCrafts.Chests(item))
			{
				CityChests.Kept[] keeps = CityChests.RoleFrom(role);
				held += copies * CityChests.Limit(keeps, CityChests.KeptBy(keeps, facts), slots, facts.MaxStack);
			}
			Assert.True(held >= CityCrafts.Target(CityKind.Plains, item), item + "'s chests hold " + held + " of the " + CityCrafts.Target(CityKind.Plains, item) + " kept");
		}

		/// <summary>
		/// Checks how many of each the city keeps - a cap and a Tankard for every Viking sleeping in the taverns and
		/// barracks, a lox cape for each of the 7 Adventurers, 2 linen capes, 2 crowns and a horn
		/// </summary>
		[Fact]
		public void KeepsTargets()
		{
			Assert.Equal(CityStock.SharedSleepers, CityCrafts.Target(CityKind.Plains, CityCrafts.Cap));
			Assert.Equal(CityStock.SharedSleepers, CityCrafts.Target(CityKind.Plains, CityCrafts.Tankard));
			Assert.Equal(7, CityCrafts.Target(CityKind.Plains, CityCrafts.LoxCape));
			Assert.Equal(2, CityCrafts.Target(CityKind.Plains, CityCrafts.LinenCape));
			Assert.Equal(2, CityCrafts.Target(CityKind.Plains, CityCrafts.Crown));
			Assert.Equal(1, CityCrafts.Target(CityKind.Plains, CityCrafts.Horn));
			Assert.Equal(0, CityCrafts.Target(CityKind.Plains, "Wood"));
		}

		/// <summary>
		/// Checks that a harbor keeps no spare capes, so it goes for no lox pelts, and raids frost caves whatever its
		/// chests hold, while a Plains city waits until it can keep warm
		/// </summary>
		[Fact]
		public void HarborsNeedNoCapes()
		{
			Assert.Equal(0, CityCrafts.Target(CityKind.Mistlands, CityCrafts.LoxCape));
			Assert.Equal(0, CityCrafts.Target(CityKind.Mistlands, CityCrafts.LinenCape));
			Assert.True(CityNeeds.RaidsFrostCaves(CityKind.Mistlands, false));
			Assert.False(CityNeeds.RaidsFrostCaves(CityKind.Plains, false));
			Assert.True(CityNeeds.RaidsFrostCaves(CityKind.Plains, true));
		}

		/// <summary>
		/// Checks that a Jarl with no crown has the city want one more, which the wardrobe has room for beside those kept
		/// for a wedding, and which is the only one the Jarl may take
		/// </summary>
		[Fact]
		public void WantsCrownForJarl()
		{
			int kept = CityCrafts.Target(CityKind.Plains, CityCrafts.Crown);
			Assert.Equal(kept, CityCrafts.CrownsWanted(false));
			Assert.Equal(kept + 1, CityCrafts.CrownsWanted(true));
			Assert.False(CityCrafts.CrownToSpare(0));
			Assert.False(CityCrafts.CrownToSpare(kept));
			Assert.True(CityCrafts.CrownToSpare(CityCrafts.CrownsWanted(true)));
			CityChests.Kept[] keeps = CityChests.RoleFrom(CityCrafts.Chests(CityCrafts.Crown)[0]);
			CityChests.Facts facts = new CityChests.Facts { Prefab = CityCrafts.Crown, MaxStack = 1 };
			Assert.Equal(CityCrafts.CrownsWanted(true), CityChests.Limit(keeps, CityChests.KeptBy(keeps, facts), 24, facts.MaxStack));
		}

		/// <summary>
		/// Checks that only the Weaver and Tavernkeepers craft, the most needed first
		/// </summary>
		[Fact]
		public void ListsMakers()
		{
			Assert.Equal(new[] { CityCrafts.LoxCape, CityCrafts.Crown, CityCrafts.Cap, CityCrafts.LinenCape }, CityCrafts.Makes(CityProfessions.Profession.Weaver));
			Assert.Equal(new[] { CityCrafts.Horn, CityCrafts.Tankard }, CityCrafts.Makes(CityProfessions.Profession.Tavernkeeper));
			Assert.Empty(CityCrafts.Makes(CityProfessions.Profession.Smith));
		}
	}
}
