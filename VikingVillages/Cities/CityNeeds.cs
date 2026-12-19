using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's crafters want that its quests go for (see CITIES.md's Keeping Warm, Weaver and Brewer) - keeping
	/// warm first, with lox capes for the Adventurers, and after that the rest of what the Weaver, Tavernkeepers and
	/// Brewer keep. Each is worked back through ResourcePlanner, so a quest goes for the first thing it lacks, like lox
	/// pelts for the capes, which the Hunters hunt
	/// </summary>
	internal static class CityNeeds
	{
		/// <summary>
		/// Works out what a city wants to keep warm - a lox cape for every Adventurer, which the Weaver makes, so while
		/// nothing in its chests keeps the cold off its quests go for what the capes lack, like lox pelts from a hunt
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The item and how many it wants in all, or null when it wants nothing</returns>
		internal static KeyValuePair<string, int>? Warmth(Village village, VillageHoldings holdings)
		{
			int capes = CapesWanted(CityCrafts.Target(CityCrafts.LoxCape), CapesOut(VillageQuests.ReadAll(village)));
			return((holdings.Count(CityCrafts.LoxCape) < capes) ? new KeyValuePair<string, int>(CityCrafts.LoxCape, capes) : (KeyValuePair<string, int>?)null);
		}

		/// <summary>
		/// Lists the rest of what a city's crafters keep that it holds fewer of than it keeps, each with how many it wants
		/// in all - the Weaver's and Tavernkeepers' crafts past the lox capes (see CityCrafts), and the Brewer's mead
		/// bases
		/// </summary>
		/// <param name="holdings">What it has</param>
		/// <returns>Each item and how many it wants in all, in the order they're gone for</returns>
		internal static List<KeyValuePair<string, int>> Crafts(VillageHoldings holdings)
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			foreach (string item in new[] { CityCrafts.Crown, CityCrafts.Cap, CityCrafts.Horn, CityCrafts.Tankard })
			{
				Want(wanted, item, CityCrafts.Target(item), holdings.Count(item));
			}
			foreach (string meadBase in CityBrewing.Bases)
			{
				Want(wanted, meadBase, CityBrewing.BasesKept, holdings.Count(meadBase));
			}
			return(wanted);
		}

		/// <summary>
		/// The plants a city's Foragers go on quests for, in the order they're gone for - the Bakery's cloudberries from
		/// the Plains, then the Brewery's raspberries and dandelions from the Meadows
		/// </summary>
		internal static readonly string[] Foraged = { "Cloudberry", "Raspberry", "Dandelion" };

		/// <summary>
		/// Lists the plants a city's Foragers go on quests for that the chests keeping them have room for, past what the
		/// city already has of them lying about or carried, each with how many more they take - only when that's at least
		/// what one forager brings home from the fewest plants a forage picks (see ForageRoom). The cloudberries the Baker
		/// has delivered are left out of both, since the Foragers bring theirs to the Bakery (see KeptLimit). A city's
		/// vikings pick nothing past its ground, so these quests are all its Foragers' work
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="holdings">What the city has, in its chests, carried by its vikings and lying in it</param>
		/// <returns>Each plant and how many more its chests take, in the order they're gone for</returns>
		internal static List<KeyValuePair<string, int>> Forage(List<Container> chests, VillageHoldings holdings)
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			foreach (string item in Foraged)
			{
				int room = ForageRoom(KeptLimit(chests, item), holdings.Count(item) - DeliveredHeld(chests, item), QuestRules.ForagePicksLeast * QuestLoot.FruitPerPick(item)[0]);
				if (room > 0)
				{
					wanted.Add(new KeyValuePair<string, int>(item, room));
				}
			}
			return(wanted);
		}

		/// <summary>
		/// Works out how many more of a plant a city's Foragers go for - what the chests keep of it less what the city has
		/// of it, or none when that's less than one forager's least haul, which isn't worth the trip
		/// </summary>
		/// <param name="kept">The most the chests keep of it (see KeptLimit)</param>
		/// <param name="held">How many the city has of it, in its chests, carried and lying in it</param>
		/// <param name="leastHaul">How many one forager brings home at the least</param>
		/// <returns>How many, or 0</returns>
		internal static int ForageRoom(int kept, int held, int leastHaul)
		{
			int room = kept - held;
			return((room >= System.Math.Max(1, leastHaul)) ? room : 0);
		}

		/// <summary>
		/// Counts how many of an item the chests food is delivered to hold (see CityDeliveries.IsDestination)
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		private static int DeliveredHeld(List<Container> chests, string item)
		{
			int held = 0;
			foreach (Container chest in chests)
			{
				if (CityDeliveries.IsDestination(CityChests.RoleNameOf(chest)))
				{
					held += CityChests.Held(chest, item);
				}
			}
			return(held);
		}

		/// <summary>
		/// Works out the most of an item the chests that keep it by name keep in all (see CityChests.Limit) - leaving out
		/// a chest that keeps it only as overflow or on its way, and the chests food is delivered to, which keep only what
		/// they're delivered
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many, or 0 when the game has no such item or no chest keeps it</returns>
		private static int KeptLimit(List<Container> chests, string item)
		{
			UnityEngine.GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(item) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(0);
			}
			CityChests.Facts facts = CityChests.FactsOf(drop.m_itemData);
			facts.Prefab = item;
			int limit = 0;
			foreach (Container chest in chests)
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				CityChests.Kept kept = ((keeps != null) ? CityChests.KeptBy(keeps, facts) : null);
				if (kept == null || kept.Item != item || kept.Overflow || kept.Passing || CityDeliveries.IsDestination(CityChests.RoleNameOf(chest)))
				{
					continue;
				}
				Inventory store = chest.GetInventory();
				limit += CityChests.Limit(keeps, kept, store.m_width * store.m_height, facts.MaxStack);
			}
			return(limit);
		}

		/// <summary>
		/// Adds an item to a list of what's wanted when fewer are held than are kept
		/// </summary>
		/// <param name="wanted">The list, added to</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="kept">How many are kept</param>
		/// <param name="held">How many are held</param>
		internal static void Want(List<KeyValuePair<string, int>> wanted, string item, int kept, int held)
		{
			if (held < kept)
			{
				wanted.Add(new KeyValuePair<string, int>(item, kept));
			}
		}

		/// <summary>
		/// Counts the lox capes out on quests - one for each Viking away on a quest to a freezing biome, who swapped their
		/// linen cape for one before they left (see CityWarmth.FreezingQuest)
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <returns>How many</returns>
		internal static int CapesOut(List<QuestRecord> records)
		{
			int capes = 0;
			foreach (QuestRecord record in records)
			{
				if (record.Phase == QuestPhase.Away && CityWarmth.FreezingQuest(record.QuestBiome))
				{
					capes += record.Members.Count;
				}
			}
			return(capes);
		}

		/// <summary>
		/// Works out how many lox capes a city wants at home - what it keeps less those out on quests
		/// </summary>
		/// <param name="kept">How many it keeps</param>
		/// <param name="away">How many are out on quests</param>
		/// <returns>How many</returns>
		internal static int CapesWanted(int kept, int away)
		{
			return(System.Math.Max(0, kept - away));
		}
	}
}
