using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who goes on each of a city's quests (see CityQuests)
	/// </summary>
	public class CityQuestsTests
	{
		/// <summary>
		/// Checks that the Hunters hunt, the Woodcutters chop trees and the Foragers forage and find bees, each alone
		/// </summary>
		[Fact]
		public void ProfessionsGoOnTheirOwnQuests()
		{
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Woodcutter));
			Assert.False(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Hunter));
			Assert.True(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Forager));
			Assert.True(CityQuests.Goes(QuestKind.FindBees, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Farmer));
		}

		/// <summary>
		/// Checks that the Merchant trades with an Adventurer along, and that the Jarl goes only for wider pockets
		/// </summary>
		[Fact]
		public void MerchantTradesAndJarlBuysPockets()
		{
			Assert.True(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Merchant));
			Assert.True(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Merchant));
			Assert.False(CityQuests.Goes(QuestKind.SellTreasure, CityProfessions.Profession.Jarl));
			Assert.True(CityQuests.Goes(QuestKind.BuyWiderPockets, CityProfessions.Profession.Jarl));
			Assert.True(CityQuests.Goes(QuestKind.BuyWiderPockets, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.Goes(QuestKind.BuyDeeperPockets, CityProfessions.Profession.Jarl));
			Assert.False(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Jarl));
		}

		/// <summary>
		/// Checks that the Adventurers go on the rest, and that the professions kept at home never go
		/// </summary>
		[Fact]
		public void AdventurersGoOnTheRest()
		{
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Adventurer));
			Assert.True(CityQuests.Goes(QuestKind.HuntGoblins, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Watch));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Watch));
			Assert.False(CityQuests.Goes(QuestKind.TradeFood, CityProfessions.Profession.Smith));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.None));
		}

		/// <summary>
		/// Checks which quests only the Adventurers go on
		/// </summary>
		[Fact]
		public void KnowsTheAdventurersOwnQuests()
		{
			Assert.True(CityQuests.ForAdventurers(QuestKind.MineSilver));
			Assert.True(CityQuests.ForAdventurers(QuestKind.RaidFrostCaves));
			Assert.False(CityQuests.ForAdventurers(QuestKind.SellTreasure));
			Assert.False(CityQuests.ForAdventurers(QuestKind.Hunt));
			Assert.False(CityQuests.ForAdventurers(QuestKind.BuyDeeperPockets));
		}

		/// <summary>
		/// Checks that a Viking who took up a profession for the day goes on its quests as well as their own, and one who
		/// took none up only on their own
		/// </summary>
		[Fact]
		public void GoesOnTheDayProfessionsQuestsToo()
		{
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.True(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Forager));
			Assert.True(CityQuests.Goes(QuestKind.MineSilver, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.ChopTrees, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.None));
		}
	}
}
