using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The items a player gathers to face a boss, which villages and cities never make or bring home from quests, so no
	/// player gets them there instead of finding them. The vikings pick up any they find lying on the ground like other
	/// loot, and sell them to traders (see Sale). They face every boss without them, but for the deer trophies
	/// Eikthyr's altar takes (see QuestRule.Offering). What the bosses drop goes in a village's hidden store instead (see
	/// BossStore), and so do the ancient seeds the vikings gather for a trinket, where no player can take them
	/// </summary>
	internal static class BossItems
	{
		/// <summary>
		/// The fuling totem's prefab name, and the coins vikings come home with in place of each - what a wandering trader
		/// from the Plains pays for one (see TraderStock)
		/// </summary>
		internal const string Totem = "GoblinTotem";
		internal const int TotemCoins = 100;

		/// <summary>
		/// What each boss but Eikthyr is summoned or reached with, and the fragments the last two are made of
		/// </summary>
		internal static readonly string[] Items = { "AncientSeed", "WitheredBone", "DragonEgg", Totem, "DvergrKeyFragment", "DvergrKey", "BellFragment", "Bell" };

		/// <summary>
		/// Checks whether an item is one of Items, which vikings leave for players to find
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool Has(string prefab)
		{
			return(prefab != null && System.Array.IndexOf(Items, prefab) >= 0);
		}

		/// <summary>
		/// Checks whether an item is one of Items the vikings never go for at all, even for the village's hidden store -
		/// each but the ancient seed (see BossStore.SeedRoom)
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it is</returns>
		internal static bool NeverGathered(string prefab)
		{
			return(Has(prefab) && !BossStore.IsBossDrop(prefab));
		}

		/// <summary>
		/// The Elder's swamp key and Bonemass's wishbone, which vikings raid crypts and mine silver without. What their own
		/// quests bring home of them goes in the village's hidden store (see BossStore), so any in the chests came from a
		/// player or off the ground
		/// </summary>
		internal static readonly string[] Unneeded = { "CryptKey", "Wishbone" };

		/// <summary>
		/// Checks whether a village or city sells an item without keeping stacks of it - one of Items or Unneeded (see
		/// Sale)
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null</param>
		/// <returns>True when it does</returns>
		internal static bool Sells(string prefab)
		{
			return(Has(prefab) || (prefab != null && System.Array.IndexOf(Unneeded, prefab) >= 0));
		}

		/// <summary>
		/// Works out how many of an item it Sells a village or city sells a trader - all of them but the ancient seeds one
		/// Heart of the Forest takes (see BossStore.SeedsFor)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many its chests hold</param>
		/// <param name="book">Every way to get each item, or null before the game has loaded it</param>
		/// <returns>How many</returns>
		internal static int Sale(string prefab, int held, ResourceBook book)
		{
			return(TraderVillage.Surplus(held, ((prefab == BossStore.Seed) ? BossStore.SeedsFor(book) : 0)));
		}

		/// <summary>
		/// Works out how many of an item a village wants for its vikings' trinkets - all they take, but of ancient seeds
		/// only what one Heart of the Forest takes, as many as it keeps from sale (see Sale)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="count">How many the trinkets take between them</param>
		/// <param name="book">Every way to get each item</param>
		/// <returns>How many</returns>
		internal static int Needed(string prefab, int count, ResourceBook book)
		{
			return((prefab == BossStore.Seed) ? System.Math.Min(count, BossStore.SeedsFor(book)) : count);
		}

		/// <summary>
		/// Swaps the fuling totems a quest finds for their worth in coins (see TotemCoins), so the village is paid for them
		/// as the quest comes home
		/// </summary>
		/// <param name="found">What the quest finds, by prefab name, changed to coins</param>
		internal static void SellTotems(Dictionary<string, int> found)
		{
			if (!found.TryGetValue(Totem, out int totems))
			{
				return;
			}
			found.Remove(Totem);
			QuestSim.Add(found, ResourceBook.Coins, totems * TotemCoins);
		}
	}
}
