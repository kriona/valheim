using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Fills a village's resource book (see ResourceBook) from the game once its items and prefabs are loaded - every
	/// recipe the vikings can craft from, every smelter's conversions, the pickaxes and axes with their tiers, the tool
	/// tier each rock and tree a quest goes for needs, and what Haldor asks for each thing the vikings buy from him
	/// </summary>
	internal static class ResourceBookGame
	{
		/// <summary>
		/// The book made for the world loaded, or null until it's made
		/// </summary>
		private static ResourceBook book;

		/// <summary>
		/// The quests for coins in the order a village or city goes on them, by its biome, worked out the first time one is
		/// short of coins (see CoinQuestsFor)
		/// </summary>
		private static readonly Dictionary<int, List<QuestKind>> coinQuests = new Dictionary<int, List<QuestKind>>();

		/// <summary>
		/// Gets the book, making it the first time once the game has loaded its items and prefabs
		/// </summary>
		/// <returns>The book, or null while the game hasn't loaded them</returns>
		public static ResourceBook Get()
		{
			if (book != null)
			{
				return(book);
			}
			if (ObjectDB.instance == null || ObjectDB.instance.m_recipes.Count == 0 || ZNetScene.instance == null)
			{
				return(null);
			}
			book = Make();
			return(book);
		}

		/// <summary>
		/// Forgets the book, as the world is left, so the next is made from what that world loads
		/// </summary>
		public static void Forget()
		{
			book = null;
			coinQuests.Clear();
		}

		/// <summary>
		/// Gets the quests for coins in the order a village or city goes on them, the one worth the most to it first (see
		/// CoinWorth.Rank), by the game's own drops
		/// </summary>
		/// <param name="made">The book</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The quests</returns>
		public static List<QuestKind> CoinQuestsFor(ResourceBook made, int biome)
		{
			if (!coinQuests.TryGetValue(biome, out List<QuestKind> order))
			{
				List<KeyValuePair<QuestKind, float>> ranked = CoinWorth.Rank(made, biome, QuestLoot.TableOf);
				order = ranked.ConvertAll((KeyValuePair<QuestKind, float> quest) => quest.Key);
				coinQuests[biome] = order;
				Plugin.Log.LogInfo("Quests for coins in biome " + biome + ": " + string.Join(", ", ranked.ConvertAll((KeyValuePair<QuestKind, float> quest) => quest.Key + " " + Mathf.RoundToInt(quest.Value))));
			}
			return(order);
		}

		/// <summary>
		/// Makes the book - what the vikings gather, then the game's recipes and smelters, then the quests - so an item
		/// that can be gathered, crafted or smelted is gone on a quest for only once those can't get it
		/// </summary>
		/// <returns>The book</returns>
		private static ResourceBook Make()
		{
			ResourceBook made = new ResourceBook();
			made.AddGathered();
			AddRecipes(made);
			AddSmelters(made);
			made.AddQuests();
			AddTools(made);
			ReadToolTiers(made);
			ReadPrices(made);
			Plugin.Log.LogInfo("Resource book: " + made.Sources.Count + " items, " + made.Tools.Count + " tools");
			return(made);
		}

		/// <summary>
		/// Adds every recipe that crafts its item - what it takes at its first quality, leaving out what only an upgrader
		/// station takes, the way the vikings craft (see VillageLife.CraftAmount)
		/// </summary>
		/// <param name="made">The book</param>
		private static void AddRecipes(ResourceBook made)
		{
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (recipe == null || !recipe.m_enabled || recipe.m_item == null || recipe.m_noCraftOnlyUpgrade)
				{
					continue;
				}
				ResourceSource source = new ResourceSource { Kind = SourceKind.Craft, Amount = Mathf.Max(1, recipe.m_amount) };
				if (recipe.m_craftingStation != null)
				{
					source.Station = recipe.m_craftingStation.gameObject.name;
					source.StationLevel = recipe.m_minStationLevel;
				}
				foreach (Piece.Requirement requirement in recipe.m_resources)
				{
					if (requirement == null || requirement.m_resItem == null || requirement.m_upgraderResource)
					{
						continue;
					}
					int amount = requirement.GetAmount(1);
					if (amount > 0)
					{
						source.Ingredients.Add(new System.Collections.Generic.KeyValuePair<string, int>(requirement.m_resItem.gameObject.name, amount));
					}
				}
				made.Add(recipe.m_item.gameObject.name, source);
			}
		}

		/// <summary>
		/// Adds each conversion of every smelter the game has - the smelter, the blast furnace, the charcoal kiln, the
		/// spinning wheel and the like - with the fuel it burns, if any
		/// </summary>
		/// <param name="made">The book</param>
		private static void AddSmelters(ResourceBook made)
		{
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
			{
				Smelter smelter = ((prefab != null) ? prefab.GetComponent<Smelter>() : null);
				if (smelter == null)
				{
					continue;
				}
				bool fueled = (smelter.m_fuelItem != null && smelter.m_maxFuel > 0);
				foreach (Smelter.ItemConversion conversion in smelter.m_conversion)
				{
					if (conversion == null || conversion.m_from == null || conversion.m_to == null)
					{
						continue;
					}
					ResourceSource source = new ResourceSource { Kind = SourceKind.Smelt, Station = prefab.name, StationLevel = 1, From = conversion.m_from.gameObject.name };
					if (fueled)
					{
						source.Fuel = smelter.m_fuelItem.gameObject.name;
						source.FuelPer = Mathf.Max(1, smelter.m_fuelPerProduct);
					}
					made.Add(conversion.m_to.gameObject.name, source);
				}
			}
		}

		/// <summary>
		/// Adds every pickaxe and axe the game has, with its tool tier
		/// </summary>
		/// <param name="made">The book</param>
		private static void AddTools(ResourceBook made)
		{
			foreach (GameObject prefab in ObjectDB.instance.m_items)
			{
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					continue;
				}
				ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
				if (shared.m_skillType == Skills.SkillType.Pickaxes && shared.m_damages.m_pickaxe > 0f)
				{
					made.AddTool(prefab.name, ToolKind.Pickaxe, shared.m_toolTier);
				}
				else if (shared.m_skillType == Skills.SkillType.Axes && shared.m_damages.m_chop > 0f)
				{
					made.AddTool(prefab.name, ToolKind.Axe, shared.m_toolTier);
				}
			}
		}

		/// <summary>
		/// Reads the tool tier each quest's rock or tree needs from its prefab, leaving 0 for one the game doesn't have
		/// </summary>
		/// <param name="made">The book</param>
		private static void ReadToolTiers(ResourceBook made)
		{
			foreach (System.Collections.Generic.List<ResourceSource> sources in made.Sources.Values)
			{
				foreach (ResourceSource source in sources)
				{
					if (source.ToolTarget == null)
					{
						continue;
					}
					GameObject prefab = ZNetScene.instance.GetPrefab(source.ToolTarget);
					if (prefab == null)
					{
						Plugin.Log.LogWarning("Resource book: no prefab " + source.ToolTarget + " to read a tool tier from");
						continue;
					}
					source.ToolTier = MinToolTier(prefab);
				}
			}
		}

		/// <summary>
		/// Gets the lowest tool tier that can break a rock or cut a tree, from whichever of the game's components it has
		/// </summary>
		/// <param name="prefab">The rock's or tree's prefab</param>
		/// <returns>The tier, or 0 when it has none of them</returns>
		internal static int MinToolTier(GameObject prefab)
		{
			MineRock5 rock5 = prefab.GetComponent<MineRock5>();
			if (rock5 != null)
			{
				return(rock5.m_minToolTier);
			}
			MineRock rock = prefab.GetComponent<MineRock>();
			if (rock != null)
			{
				return(rock.m_minToolTier);
			}
			TreeBase tree = prefab.GetComponent<TreeBase>();
			if (tree != null)
			{
				return(tree.m_minToolTier);
			}
			TreeLog log = prefab.GetComponent<TreeLog>();
			if (log != null)
			{
				return(log.m_minToolTier);
			}
			Destructible destructible = prefab.GetComponent<Destructible>();
			return((destructible != null) ? destructible.m_minToolTier : 0);
		}

		/// <summary>
		/// Reads what the trader who sells each thing a quest buys - Haldor - asks for it and how many each purchase brings
		/// into that quest's rule, finding an item by its prefab and the pockets by the key he sells them under (see
		/// ResourceBook.Bought)
		/// </summary>
		/// <param name="made">The book</param>
		private static void ReadPrices(ResourceBook made)
		{
			foreach (QuestKind kind in ResourceBook.Purchases)
			{
				QuestRule rule = made.RuleOf(kind);
				string bought = ResourceBook.Bought(kind);
				Trader.TradeItem item = ((rule != null) ? FindTradeItem(bought) : null);
				if (item != null)
				{
					rule.Coins = item.m_price;
					rule.Stack = Mathf.Max(1, item.m_stack);
				}
				else if (rule != null)
				{
					Plugin.Log.LogWarning("Resource book: no trader sells " + bought);
				}
			}
		}

		/// <summary>
		/// Finds the trade of any trader that sells an item, by its prefab name, or a key (Trader.TradeItem.m_buyKey)
		/// </summary>
		/// <param name="bought">The item's prefab name or the key</param>
		/// <returns>The trade, or null when no trader has it</returns>
		private static Trader.TradeItem FindTradeItem(string bought)
		{
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
			{
				Trader trader = ((prefab != null) ? prefab.GetComponent<Trader>() : null);
				Trader.TradeItem item = ((trader != null) ? trader.m_items.Find((Trader.TradeItem candidate) => (candidate.m_prefab != null && candidate.m_prefab.gameObject.name == bought) || candidate.m_buyKey == bought) : null);
				if (item != null)
				{
					return(item);
				}
			}
			return(null);
		}
	}
}
