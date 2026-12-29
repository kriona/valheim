using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a quest for coins is worth to a village or city, and the order they go on them in
	/// </summary>
	public class CoinWorthTests
	{
		/// <summary>
		/// Makes a table that always drops one of each item
		/// </summary>
		/// <param name="items">The items' prefab names</param>
		/// <returns>The table</returns>
		private static LootTable Always(params string[] items)
		{
			return(new LootTable { Drops = items.Select((string item) => new LootDrop { Item = item }).ToList() });
		}

		/// <summary>
		/// Makes the book with every quest's rule
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook Quests()
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			return(book);
		}

		/// <summary>
		/// Checks what one of each item is worth - a coin a coin, a totem the coins brought home for it, and treasure,
		/// trophies and idols what the trader there pays, but nothing for what only sells once there's too much of it
		/// </summary>
		[Fact]
		public void ItemsAreWorthWhatTheyBringIn()
		{
			Dictionary<string, float> prices = CoinWorth.Prices(ResourceBook.Plains);
			Assert.Equal(1f, prices[ResourceBook.Coins]);
			Assert.Equal(BossItems.TotemCoins, prices[BossItems.Totem]);
			Assert.Equal(20f, prices["Ruby"]);
			Assert.Equal(15f, prices["TrophyGoblin"]);
			Assert.Equal(40f, prices["TrophyFrostTroll"]);
			Assert.True(prices["Upgrader2Armor"] > 0f);
			Assert.True(prices["Upgrader0Weapon"] > 0f);
			foreach (string item in new[] { "TrollHide", "Wood", "BlackMetal", "SurtlingCore", "YagluthDrop", "TrophySeeker" })
			{
				Assert.False(prices.ContainsKey(item), item + " is worth something");
			}
		}

		/// <summary>
		/// Checks that a quest is worth everything it kills and opens, for each of it, with what's rolled along with a
		/// table counted once
		/// </summary>
		[Fact]
		public void AQuestIsWorthAllItFinds()
		{
			Dictionary<string, float> prices = CoinWorth.Prices(ResourceBook.Plains);
			LootTable goblin = Always("TrophyGoblin", ResourceBook.Coins, "BlackMetalScrap");
			goblin.Also = Always(ResourceBook.Coins);
			int goblins = QuestLoot.Sources(QuestKind.HuntGoblins).Find((QuestLoot.LootSource source) => source.Prefab == "Goblin").CountFor(3);
			Assert.True(goblins > 0);
			Assert.Equal(goblins * 17f, CoinWorth.Of(QuestKind.HuntGoblins, 3, prices, (string prefab) => ((prefab == "Goblin") ? goblin : new LootTable())), 3);
		}

		/// <summary>
		/// Checks that the quest worth the most comes first, that every quest for coins is in the order once, and that those
		/// worth the same, like all of them when no drops can be read, keep the order they're listed in
		/// </summary>
		[Fact]
		public void TheOneWorthTheMostComesFirst()
		{
			ResourceBook book = Quests();
			List<KeyValuePair<QuestKind, float>> ranked = CoinWorth.Rank(book, ResourceBook.Plains, (string prefab) => ((prefab == "Troll") ? Always("TrophyFrostTroll") : new LootTable()));
			Assert.Equal(QuestKind.HuntTrolls, ranked[0].Key);
			Assert.True(ranked[0].Value >= 40f);
			Assert.Equal(ResourceBook.CoinQuests.Where((QuestKind kind) => kind != QuestKind.HuntTrolls), ranked.Skip(1).Select((KeyValuePair<QuestKind, float> quest) => quest.Key));
			ranked = CoinWorth.Rank(book, ResourceBook.Plains, (string prefab) => new LootTable());
			Assert.Equal(ResourceBook.CoinQuests, ranked.Select((KeyValuePair<QuestKind, float> quest) => quest.Key));
		}
	}
}
