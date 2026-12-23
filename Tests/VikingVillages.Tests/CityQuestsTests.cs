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
		/// Checks that the Merchant and an Adventurer buy barley, taking no Hunter or Forager from the lox meat hunts and
		/// forages, and that it goes while food is low
		/// </summary>
		[Fact]
		public void MerchantBuysBarley()
		{
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Merchant));
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Hunter));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Forager));
			Assert.False(CityQuests.WaitsForFood(QuestKind.BuyBarley));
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
		/// Checks how many of a city's Vikings have a profession that goes on each quest
		/// </summary>
		[Fact]
		public void CountsWhoGoesOnEachQuest()
		{
			Assert.Equal(1, CityQuests.Staffed(QuestKind.ChopTrees));
			Assert.Equal(17, CityQuests.Staffed(QuestKind.Hunt));
			Assert.Equal(3, CityQuests.Staffed(QuestKind.Forage));
			Assert.Equal(7, CityQuests.Staffed(QuestKind.MineSilver));
		}

		/// <summary>
		/// Checks that only the quests that spend a city's coins on something other than food or fireworks wait while
		/// its food is low
		/// </summary>
		[Fact]
		public void HoldsCoinSpendingQuestsWhileFoodIsLow()
		{
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyWiderPockets));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyDeeperPockets));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyCirclet));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyBelt));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyBarrelHoops));
			Assert.True(CityQuests.WaitsForFood(QuestKind.BuyYmirFlesh));
			Assert.False(CityQuests.WaitsForFood(QuestKind.BuyFireworks));
			Assert.False(CityQuests.WaitsForFood(QuestKind.RaidBurialChambers));
			Assert.False(CityQuests.WaitsForFood(QuestKind.Forage));
			Assert.False(CityQuests.WaitsForFood(QuestKind.GatherTar));
		}

		/// <summary>
		/// Checks that while a city's food is very low, a Viking who took up Hunter or Farmer for the day goes only on
		/// that profession's quests, and otherwise on their own profession's too
		/// </summary>
		[Fact]
		public void KeepsFoodWorkersOnFoodWhileFoodIsVeryLow()
		{
			Assert.False(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.True(CityQuests.Goes(QuestKind.Hunt, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.False(CityQuests.Goes(QuestKind.Forage, CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, true));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, false));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.MaintenanceWorker, true));
			Assert.True(CityQuests.Goes(QuestKind.RaidCrypts, CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true));
		}

		/// <summary>
		/// Checks that an Adventurer who took up Hunter while a city's food is very low still goes along for barley, and
		/// one who took up Farmer doesn't
		/// </summary>
		[Fact]
		public void BuysBarleyAsAHunterWhileFoodIsVeryLow()
		{
			Assert.True(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Hunter, true));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true));
			Assert.False(CityQuests.Goes(QuestKind.BuyBarley, CityProfessions.Profession.Woodcutter, CityProfessions.Profession.Hunter, true));
		}

		/// <summary>
		/// Checks that only an Adventurer with nothing taken up that day joins a hunt for lox meat, and only while the
		/// city's food is very low and it isn't shorter of what the fields grow
		/// </summary>
		[Fact]
		public void JoinsHuntsForFoodWhileFoodIsVeryLow()
		{
			Assert.True(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, false, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.None, true, true));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Adventurer, CityProfessions.Profession.Farmer, true, false));
			Assert.False(CityQuests.JoinsFoodHunt(CityProfessions.Profession.Watch, CityProfessions.Profession.None, true, false));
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
