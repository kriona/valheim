using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which quests count as quests for food, which a village's time with its chests short of food counts again
	/// from, and when a village goes on one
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

		/// <summary>
		/// Checks that a village low on food goes for more only when it can't be left, has found none around it, has been
		/// short a long time or has no wild prey near, and that one whose food runs down with no prey near goes before
		/// it's low
		/// </summary>
		/// <param name="foodLow">Whether its chests are low on food</param>
		/// <param name="trapped">Whether it can't be left</param>
		/// <param name="gone">Whether it has found no food around it for a while</param>
		/// <param name="shortLong">Whether its chests have been short for a while in all</param>
		/// <param name="preyGone">Whether its food runs down with no wild prey near</param>
		/// <param name="expected">Whether it goes on a quest for food</param>
		[Theory]
		[InlineData(false, false, false, false, false, false)]
		[InlineData(true, false, false, false, false, false)]
		[InlineData(true, true, false, false, false, true)]
		[InlineData(true, false, true, false, false, true)]
		[InlineData(true, false, false, true, false, true)]
		[InlineData(true, false, false, false, true, true)]
		[InlineData(false, false, false, false, true, true)]
		[InlineData(false, true, true, true, false, false)]
		public void GoesForFoodWhenLowOrWithNoPreyNear(bool foodLow, bool trapped, bool gone, bool shortLong, bool preyGone, bool expected)
		{
			Assert.Equal(expected, VillageQuests.GoesForFood(foodLow, trapped, gone, shortLong, preyGone));
		}
	}
}
