using System.Collections.Generic;
using System.Linq;

namespace VikingVillages
{
	/// <summary>
	/// Works out what a quest for coins is worth to a village or city of a biome on average - the coins it finds, and
	/// what a wandering trader there pays for the rest of what it finds that's always sold (see Sells) - and which of
	/// ResourceBook.CoinQuests is worth the most, apart from the game, so it can be tested
	/// </summary>
	internal static class CoinWorth
	{
		/// <summary>
		/// Checks whether a village or city always sells an item its quests find, rather than only once it has too much of
		/// it - treasure, trophies and idols (see CityTraderDeal.IsIdol)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool Sells(string prefab)
		{
			bool bossTrophy = (System.Array.IndexOf(QuestLoot.BossTrophies, prefab) >= 0);
			return(TraderStock.Treasure.ContainsKey(prefab) || (TraderStock.IsTrophy(prefab) && !bossTrophy) || CityTraderDeal.IsIdol(prefab));
		}

		/// <summary>
		/// Lists what one of each item is worth to a village or city - what a wandering trader there pays for what it
		/// always sells, a coin for a coin, and for a fuling totem the coins the vikings come home with in its place (see
		/// BossItems.SellTotems)
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>What each is worth, by prefab name</returns>
		internal static Dictionary<string, float> Prices(int biome)
		{
			Dictionary<string, float> prices = new Dictionary<string, float>();
			foreach (TraderStock.Line line in TraderStock.LinesFor(biome, false))
			{
				if (Sells(line.Prefab))
				{
					prices[line.Prefab] = line.Price;
				}
			}
			prices[ResourceBook.Coins] = 1f;
			prices[BossItems.Totem] = BossItems.TotemCoins;
			return(prices);
		}

		/// <summary>
		/// Works out what a quest is worth on average
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <param name="prices">What one of each item is worth (see Prices)</param>
		/// <param name="tableOf">Gets what each thing it kills, opens or picks drops, by its prefab name</param>
		/// <returns>How many coins</returns>
		internal static float Of(QuestKind kind, int vikings, Dictionary<string, float> prices, System.Func<string, LootTable> tableOf)
		{
			float worth = 0f;
			foreach (QuestLoot.LootSource source in QuestLoot.Sources(kind))
			{
				LootTable table = tableOf(source.Prefab);
				foreach (string item in ItemsOf(table))
				{
					worth += (prices.TryGetValue(item, out float price) ? price * source.CountFor(vikings) * QuestYield.AverageOf(table, item) : 0f);
				}
			}
			return(worth);
		}

		/// <summary>
		/// Lists the items a loot table and the one rolled along with it drop, each once
		/// </summary>
		/// <param name="table">The table</param>
		/// <returns>Their prefab names</returns>
		private static HashSet<string> ItemsOf(LootTable table)
		{
			HashSet<string> items = new HashSet<string>();
			for (LootTable part = table; part != null; part = part.Also)
			{
				items.UnionWith(part.Drops.ConvertAll((LootDrop drop) => drop.Item));
			}
			return(items);
		}

		/// <summary>
		/// Works out what each of ResourceBook.CoinQuests is worth to a village or city, for as many vikings as the quest
		/// needs, the one worth the most first and those worth the same in their own order
		/// </summary>
		/// <param name="book">Every quest's rule</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="tableOf">Gets what each thing a quest kills, opens or picks drops, by its prefab name</param>
		/// <returns>Each quest and how many coins it's worth</returns>
		internal static List<KeyValuePair<QuestKind, float>> Rank(ResourceBook book, int biome, System.Func<string, LootTable> tableOf)
		{
			Dictionary<string, float> prices = Prices(biome);
			return(ResourceBook.CoinQuests
				.Select((QuestKind kind) => new KeyValuePair<QuestKind, float>(kind, Of(kind, book.RuleOf(kind).VikingsFor(biome), prices, tableOf)))
				.OrderByDescending((KeyValuePair<QuestKind, float> quest) => quest.Value)
				.ToList());
		}
	}
}
