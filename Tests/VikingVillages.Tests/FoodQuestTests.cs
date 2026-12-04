using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which quests count as quests for food, which a village's time with its chests short of food counts again
	/// from
	/// </summary>
	public class FoodQuestTests
	{
		/// <summary>
		/// Checks that hunting or foraging for nothing in particular and trading for food are quests for food
		/// </summary>
		[Fact]
		public void HuntsForagesAndTradesForFoodAreForFood()
		{
			Assert.True(VillageQuests.IsFoodQuest(QuestKind.Hunt, ""));
			Assert.True(VillageQuests.IsFoodQuest(QuestKind.Forage, ""));
			Assert.True(VillageQuests.IsFoodQuest(QuestKind.Hunt, null));
			Assert.True(VillageQuests.IsFoodQuest(QuestKind.TradeFood, ""));
		}

		/// <summary>
		/// Checks that a hunt or forage for an item, like leather scraps for the village's goal, and the other quests
		/// aren't quests for food
		/// </summary>
		[Fact]
		public void QuestsForItemsAreNotForFood()
		{
			Assert.False(VillageQuests.IsFoodQuest(QuestKind.Hunt, "LeatherScraps"));
			Assert.False(VillageQuests.IsFoodQuest(QuestKind.Forage, "Thistle"));
			Assert.False(VillageQuests.IsFoodQuest(QuestKind.ChopTrees, "Wood"));
			Assert.False(VillageQuests.IsFoodQuest(QuestKind.SellTreasure, ""));
		}
	}
}
