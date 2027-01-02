using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Trading for food at another village of the same biome or an easier one, and a city buying barley at a Plains
	/// village - which villages there are to go to, what the food and the goods paid for it cost, what a village goes for
	/// and what it brings home for its purse
	/// </summary>
	/// <remarks>
	/// The village they go to gives nothing up - none of its chests are touched, and its name is what the vikings talk
	/// about. What they bring home is meals of their biome first, those the village can't make itself ahead of the rest,
	/// and the ingredients its own cauldron makes them from. It's paid for with coins and treasure, and with the goods
	/// the village has to spare when those don't pay for it all. A city goes for its own meals instead (see
	/// CityFoodTrips)
	/// </remarks>
	internal static class FoodTrade
	{
		/// <summary>
		/// How many of the villages near it, and near the far end of each of a city's portals, a trading trip looks among,
		/// and how far from a village another has to be to be one to go to, in meters
		/// </summary>
		internal const int VillageChoices = 6;
		private const float OwnFarmReach = 100f;

		/// <summary>
		/// How much food a coin buys - a food's health and stamina together for each coin it costs
		/// </summary>
		private const float FoodPerCoin = 5f;

		/// <summary>
		/// The share of the food a trip goes for that's meals, the rest the ingredients the village's cauldron makes them
		/// from, and how many meals of its biome it goes for at the most
		/// </summary>
		private const float MealShare = 0.67f;
		private const int MealKinds = 3;

		/// <summary>
		/// The fewest foods a village's trip to trade for food is worth, more than the two going pack for it
		/// </summary>
		internal const int TripLeast = 10;

		/// <summary>
		/// The barley a city buys when it can't replant its fields (see BarleyToBuy), the least a trip for it is worth -
		/// a stack
		/// </summary>
		internal const string Barley = "Barley";
		internal const int BarleyLeast = 50;

		/// <summary>
		/// The onions a village that grows nothing buys for its own onion soup, and what each costs, in coins - a crop's
		/// price, like barley's, so a soup made at home costs less than one bought
		/// </summary>
		internal const string Onion = "Onion";
		private const string OnionSoup = "OnionSoup";
		private const int OnionPrice = 2;

		/// <summary>
		/// What the goods a village pays with are worth, in coins each - by what they cost to get
		/// </summary>
		internal static readonly Dictionary<string, int> GoodsPrices = new Dictionary<string, int>
		{
			{ "Wood", 1 },
			{ "Stone", 1 },
			{ "Flint", 1 },
			{ "Resin", 1 },
			{ "Feathers", 1 },
			{ "Coal", 1 },
			{ "FineWood", 2 },
			{ "RoundLog", 2 },
			{ "LeatherScraps", 2 },
			{ "GreydwarfEye", 2 },
			{ "DeerHide", 3 },
			{ "BoneFragments", 1 },
			{ "Copper", 4 },
			{ "Tin", 4 },
			{ "Bronze", 8 },
			{ "Iron", 10 },
			{ "Silver", 15 },
			{ "BlackMetal", 20 },
			{ "WolfPelt", 6 },
			{ "WolfFang", 4 },
			{ "TrophyWolf", 15 },
			{ "LoxPelt", 10 },
			{ "TrollHide", 8 },
			{ "Flax", 2 },
			{ "LinenThread", 4 },
			{ "Barley", 2 },
			{ "BarleyFlour", 3 }
		};

		/// <summary>
		/// How many of a good a village keeps for its gear when that's less than a full stack - a wolf cape takes a wolf's
		/// trophy, and wolf legs, the fang spear and a trinket 4 or 5 fangs each
		/// </summary>
		private static readonly Dictionary<string, int> GoodsKept = new Dictionary<string, int>
		{
			{ "WolfFang", 20 },
			{ "TrophyWolf", 5 }
		};

		/// <summary>
		/// Gets how many of a good a village keeps, trading only what it holds past that (see GoodsKept)
		/// </summary>
		/// <param name="item">The good's prefab name</param>
		/// <param name="stack">How many make a full stack</param>
		/// <returns>How many</returns>
		internal static int KeptOf(string item, int stack)
		{
			return(GoodsKept.TryGetValue(item, out int kept) ? kept : stack);
		}

		/// <summary>
		/// Gets what a good is worth in a trade for food
		/// </summary>
		/// <param name="item">The good's prefab name</param>
		/// <returns>The coins, or 0 for something the village doesn't trade</returns>
		internal static int GoodsPrice(string item)
		{
			return((item != null && GoodsPrices.TryGetValue(item, out int price)) ? price : 0);
		}

		/// <summary>
		/// Works out what a food costs - a coin for every FoodPerCoin of its health and stamina, and always a coin
		/// </summary>
		/// <param name="health">The food's health</param>
		/// <param name="stamina">Its stamina</param>
		/// <returns>The coins</returns>
		internal static int FoodPrice(float health, float stamina)
		{
			return(Mathf.Max(1, Mathf.RoundToInt((health + stamina) / FoodPerCoin)));
		}

		/// <summary>
		/// Gets what something a trip brings home costs - a food by what it feeds, but an onion as a crop (see
		/// OnionPrice), and anything else by its price as goods, or a coin
		/// </summary>
		/// <param name="item">Its prefab name</param>
		/// <returns>The coins</returns>
		internal static int PriceOf(string item)
		{
			if (item == Onion)
			{
				return(OnionPrice);
			}
			ItemDrop.ItemData.SharedData shared = SharedOf(item);
			if (shared != null && shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && shared.m_food > 0f)
			{
				return(FoodPrice(shared.m_food, shared.m_foodStamina));
			}
			return(Mathf.Max(1, GoodsPrice(item)));
		}

		/// <summary>
		/// Gets an item's shared data
		/// </summary>
		/// <param name="item">Its prefab name</param>
		/// <returns>The data, or null when the game has no such item</returns>
		private static ItemDrop.ItemData.SharedData SharedOf(string item)
		{
			GameObject prefab = ((ObjectDB.instance != null && item != null) ? ObjectDB.instance.GetItemPrefab(item) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData.m_shared : null);
		}

		/// <summary>
		/// Counts how many things a trip goes for
		/// </summary>
		/// <param name="basket">What it goes for, each item and how many</param>
		/// <returns>How many</returns>
		internal static int Count(List<KeyValuePair<string, int>> basket)
		{
			return(basket.Sum((KeyValuePair<string, int> entry) => entry.Value));
		}

		/// <summary>
		/// Works out what what a trip goes for costs
		/// </summary>
		/// <param name="basket">What it goes for, each item and how many</param>
		/// <returns>The coins</returns>
		internal static int Cost(List<KeyValuePair<string, int>> basket)
		{
			return(basket.Sum((KeyValuePair<string, int> entry) => entry.Value * PriceOf(entry.Key)));
		}

		/// <summary>
		/// Works out what a purse is worth - its coins, its treasure as it sells and its goods by their price
		/// </summary>
		/// <param name="purse">The purse, each item and how many</param>
		/// <returns>The coins</returns>
		internal static int PurseValue(Dictionary<string, int> purse)
		{
			int value = 0;
			foreach (KeyValuePair<string, int> entry in purse)
			{
				if (entry.Key == ResourceBook.Coins)
				{
					value += entry.Value;
				}
				else if (System.Array.IndexOf(ResourceBook.Treasure, entry.Key) >= 0)
				{
					ItemDrop.ItemData.SharedData shared = SharedOf(entry.Key);
					value += ((shared != null) ? entry.Value * shared.m_value : 0);
				}
				else
				{
					value += entry.Value * GoodsPrice(entry.Key);
				}
			}
			return(value);
		}

		/// <summary>
		/// Works out what a trip brings home for its purse - what it went for, in order, as much of each as is left to
		/// pay for, and the coins left over
		/// </summary>
		/// <param name="basket">What it went for, each item and how many</param>
		/// <param name="purse">What its purse is worth, in coins</param>
		/// <param name="spends">Set to whether it bought anything, spending its purse</param>
		/// <returns>What it brings home, each item and how many</returns>
		public static List<KeyValuePair<string, int>> Buy(List<KeyValuePair<string, int>> basket, int purse, out bool spends)
		{
			return(Buy(basket, purse, PriceOf, out spends));
		}

		/// <summary>
		/// Works out what a trip brings home for its purse (see Buy), with what each thing costs given
		/// </summary>
		/// <param name="basket">What it went for, each item and how many</param>
		/// <param name="purse">What its purse is worth, in coins</param>
		/// <param name="price">What each thing costs, by its prefab name</param>
		/// <param name="spends">Set to whether it bought anything, spending its purse</param>
		/// <returns>What it brings home, each item and how many</returns>
		internal static List<KeyValuePair<string, int>> Buy(List<KeyValuePair<string, int>> basket, int purse, System.Func<string, int> price, out bool spends)
		{
			List<KeyValuePair<string, int>> bought = new List<KeyValuePair<string, int>>();
			int left = purse;
			foreach (KeyValuePair<string, int> entry in basket)
			{
				int each = Mathf.Max(1, price(entry.Key));
				int count = Mathf.Min(entry.Value, left / each);
				if (count <= 0)
				{
					continue;
				}
				bought.Add(new KeyValuePair<string, int>(entry.Key, count));
				left -= count * each;
			}
			spends = (bought.Count > 0);
			if (spends && left > 0)
			{
				bought.Add(new KeyValuePair<string, int>(ResourceBook.Coins, left));
			}
			return(bought);
		}

		/// <summary>
		/// Works out how much food a village trading for it goes for - enough to leave its chests well stocked, with
		/// VillageLife.PlentyMeals foods for each viking
		/// </summary>
		/// <param name="food">How much food the chests within reach hold</param>
		/// <param name="vikings">How many vikings the village has</param>
		/// <returns>How much, or 0 when they're well stocked</returns>
		internal static int FoodWanted(int food, int vikings)
		{
			return(Mathf.Max(0, VillageLife.PlentyMeals * Mathf.Max(1, vikings) - food));
		}

		/// <summary>
		/// Checks whether a village's trip to trade for food brings home enough to be worth it - TripLeast foods
		/// </summary>
		/// <param name="basket">What it goes for, each item and how many</param>
		/// <returns>True when it does</returns>
		internal static bool WorthTrip(List<KeyValuePair<string, int>> basket)
		{
			return(Count(basket) >= TripLeast);
		}

		/// <summary>
		/// Works out what a village trading for food goes for - enough to leave its chests well stocked (see FoodWanted),
		/// meals of its biome first, those it can't make itself ahead of the rest, then the ingredients its own
		/// cauldron makes them from - as much as its coins, treasure and goods to spare pay for, those spent evenly among
		/// the meals and what's left evenly among the ingredients (see PaidEvenly). One that grows nothing goes for the
		/// cheapest filling meals instead (see HungryBasket)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What it goes for, each item and how many, none when it needs nothing or can't pay for any</returns>
		public static List<KeyValuePair<string, int>> BasketFor(Village village)
		{
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			if (ObjectDB.instance == null)
			{
				return(basket);
			}
			int wanted = FoodWanted(VillageLife.ChestFoodWithinReach(village, out int _), village.Eaters());
			if (wanted <= 0)
			{
				return(basket);
			}
			int biome = VillageCooking.VillageBiome(village);
			if (HungryVillages.GrowsNothing(village))
			{
				return(HungryBasket(village, wanted, biome));
			}
			HashSet<string> makes = Makes(village);
			List<Recipe> meals = MealsOf(biome).OrderByDescending((Recipe recipe) => CantMake(recipe, makes) ? 1 : 0).ThenByDescending((Recipe recipe) => recipe.m_item.m_itemData.m_shared.m_food).Take(MealKinds).ToList();
			if (meals.Count == 0)
			{
				return(basket);
			}
			int mealCount = Mathf.Max(1, Mathf.RoundToInt(wanted * MealShare));
			Share(basket, meals.Select((Recipe recipe) => recipe.m_item.gameObject.name).ToList(), mealCount);
			List<string> ingredients = meals.SelectMany((Recipe recipe) => recipe.m_resources).Where((Piece.Requirement requirement) => requirement.m_resItem != null && IsIngredient(requirement.m_resItem.gameObject.name, makes)).Select((Piece.Requirement requirement) => requirement.m_resItem.gameObject.name).Distinct().ToList();
			int purse = Purse(village);
			List<KeyValuePair<string, int>> bought = PaidEvenly(basket, purse, PriceOf);
			List<KeyValuePair<string, int>> rest = new List<KeyValuePair<string, int>>();
			Share(rest, ingredients, Mathf.Max(0, wanted - mealCount));
			bought.AddRange(PaidEvenly(rest, purse - Cost(bought), PriceOf));
			return(bought);
		}

		/// <summary>
		/// Works out how much barley a city buys at a Plains village - what it's short of what its fields hold back to
		/// replant every barley spot with, which the windmills grind nothing below, up to what its coins pay for at
		/// barley's price as goods. A trip for less than BarleyLeast isn't worth it
		/// </summary>
		/// <param name="held">The barley the city has to use - in its chests, carried and lying about</param>
		/// <param name="reserve">The barley its fields hold back (see VillageLife.FieldHeld)</param>
		/// <param name="coming">The barley its quests out are bringing home</param>
		/// <param name="coins">The coins in its chests, those the Merchant keeps back for food among them</param>
		/// <returns>How much, or 0 when it buys none</returns>
		internal static int BarleyToBuy(int held, int reserve, int coming, int coins)
		{
			int shortfall = reserve - held - coming;
			if (shortfall < BarleyLeast)
			{
				return(0);
			}
			int paid = Mathf.Min(shortfall, Mathf.Max(0, coins) / GoodsPrice(Barley));
			return((paid >= BarleyLeast) ? paid : 0);
		}

		/// <summary>
		/// Shares the barley a city buys among the vikings going by what each can carry home - evenly, then what one
		/// hasn't the room for to those who have, by weight and by free slots - so a trip buys no more than they can carry
		/// between them
		/// </summary>
		/// <param name="count">How much barley the city wants</param>
		/// <param name="spaces">The room each viking has to carry things home, in the order they go</param>
		/// <param name="weight">What one barley weighs</param>
		/// <param name="stack">How many barley make a stack</param>
		/// <returns>How much each buys and carries, in the order they go</returns>
		internal static List<int> BarleyShares(int count, List<CarrySpace> spaces, float weight, int stack)
		{
			List<int> rooms = spaces.ConvertAll((CarrySpace space) => Mathf.Max(0, Mathf.Min(Mathf.FloorToInt(space.WeightRoom / Mathf.Max(0.01f, weight)), space.FreeSlots * Mathf.Max(1, stack))));
			List<int> shares = new List<int>();
			int left = Mathf.Max(0, count);
			for (int i = 0; i < rooms.Count; i++)
			{
				int each = Mathf.Min(rooms[i], left / (rooms.Count - i) + ((left % (rooms.Count - i) > 0) ? 1 : 0));
				shares.Add(each);
				left -= each;
			}
			for (int i = 0; i < rooms.Count && left > 0; i++)
			{
				int more = Mathf.Min(rooms[i] - shares[i], left);
				shares[i] += more;
				left -= more;
			}
			return(shares);
		}

		/// <summary>
		/// Gets the biome a trip to buy at another village goes to - the Plains for a city's barley and a harbor's
		/// supplies, where barley grows, and for trading for food, the village's own, the hardest it goes to (see SellsIn)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="villageBiome">The village's biome, by VikingGear's order</param>
		/// <returns>The biome, by VikingGear's order</returns>
		internal static int TradeBiome(QuestKind kind, int villageBiome)
		{
			return((kind == QuestKind.BuyBarley || kind == QuestKind.BuySupplies) ? ResourceBook.Plains : villageBiome);
		}

		/// <summary>
		/// Shares a number of things out evenly among some kinds, and adds them to a basket
		/// </summary>
		/// <param name="basket">The basket, added to</param>
		/// <param name="kinds">The kinds, the first getting what doesn't share out evenly</param>
		/// <param name="count">How many in all</param>
		internal static void Share(List<KeyValuePair<string, int>> basket, List<string> kinds, int count)
		{
			if (kinds.Count == 0 || count <= 0)
			{
				return;
			}
			for (int i = 0; i < kinds.Count; i++)
			{
				int each = count / kinds.Count + ((i < count % kinds.Count) ? 1 : 0);
				if (each > 0)
				{
					basket.Add(new KeyValuePair<string, int>(kinds[i], each));
				}
			}
		}

		/// <summary>
		/// Trims what a trip goes for to what a purse pays for, evenly - one at a time, of whichever it has the smallest
		/// share of what it wants of, so a small purse still brings home every kind
		/// </summary>
		/// <param name="basket">What it would go for, each item and how many</param>
		/// <param name="purse">What its purse is worth, in coins</param>
		/// <param name="price">What each thing costs, by its prefab name</param>
		/// <returns>What it goes for, in the same order, without what it can pay for none of</returns>
		internal static List<KeyValuePair<string, int>> PaidEvenly(List<KeyValuePair<string, int>> basket, int purse, System.Func<string, int> price)
		{
			List<int> prices = basket.ConvertAll((KeyValuePair<string, int> entry) => Mathf.Max(1, price(entry.Key)));
			int[] counts = new int[basket.Count];
			int left = purse;
			while (true)
			{
				int next = -1;
				float least = float.MaxValue;
				for (int i = 0; i < basket.Count; i++)
				{
					float share = counts[i] / (float)Mathf.Max(1, basket[i].Value);
					if (counts[i] < basket[i].Value && prices[i] <= left && share < least)
					{
						next = i;
						least = share;
					}
				}
				if (next < 0)
				{
					break;
				}
				counts[next]++;
				left -= prices[next];
			}
			List<KeyValuePair<string, int>> bought = new List<KeyValuePair<string, int>>();
			for (int i = 0; i < counts.Length; i++)
			{
				if (counts[i] > 0)
				{
					bought.Add(new KeyValuePair<string, int>(basket[i].Key, counts[i]));
				}
			}
			return(bought);
		}

		/// <summary>
		/// Works out what a village's purse is worth - its coins and treasure, and its goods to spare (see GoodsToSpend)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The coins</returns>
		private static int Purse(Village village)
		{
			Dictionary<string, int> purse = new Dictionary<string, int>();
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string name = ((item.m_dropPrefab != null && !VikingItems.IsCarried(item)) ? item.m_dropPrefab.name : null);
					if (name == ResourceBook.Coins || (name != null && System.Array.IndexOf(ResourceBook.Treasure, name) >= 0))
					{
						QuestSim.Add(purse, name, item.m_stack);
					}
				}
			}
			foreach (KeyValuePair<string, int> goods in GoodsToSpend(village, int.MaxValue))
			{
				QuestSim.Add(purse, goods.Key, goods.Value);
			}
			return(PurseValue(purse));
		}

		/// <summary>
		/// Lists the goods a village has to spare for a trade, up to a value - of each it trades, what its chests hold past
		/// what it keeps, a full stack or less of what it sells more of (see KeptOf), or what its fields hold back to plant
		/// with (see VillageLife.FieldHeld), whichever is more
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="value">How much they're to be worth, in coins</param>
		/// <returns>The goods, each item and how many</returns>
		public static List<KeyValuePair<string, int>> GoodsToSpend(Village village, int value)
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>>();
			if (value <= 0)
			{
				return(goods);
			}
			Dictionary<string, int> held = new Dictionary<string, int>();
			Dictionary<string, int> kept = new Dictionary<string, int>();
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string name = ((item.m_dropPrefab != null && !VikingItems.IsCarried(item)) ? item.m_dropPrefab.name : null);
					if (GoodsPrice(name) > 0)
					{
						QuestSim.Add(held, name, item.m_stack);
						kept[name] = KeptOf(name, item.m_shared.m_maxStackSize);
					}
				}
			}
			foreach (string name in new List<string>(kept.Keys))
			{
				kept[name] = Mathf.Max(kept[name], VillageLife.FieldHeld(village, name));
			}
			return(Spare(held, kept, value));
		}

		/// <summary>
		/// Picks goods to spare from what a village holds, the dearest first, up to a value - what it holds of each past
		/// what it keeps
		/// </summary>
		/// <param name="held">How many of each good it holds</param>
		/// <param name="kept">How many of each it keeps</param>
		/// <param name="value">How much they're to be worth, in coins</param>
		/// <returns>The goods, each item and how many</returns>
		internal static List<KeyValuePair<string, int>> Spare(Dictionary<string, int> held, Dictionary<string, int> kept, int value)
		{
			List<KeyValuePair<string, int>> goods = new List<KeyValuePair<string, int>>();
			int left = value;
			foreach (KeyValuePair<string, int> entry in held.OrderByDescending((KeyValuePair<string, int> pair) => GoodsPrice(pair.Key)))
			{
				if (left <= 0)
				{
					break;
				}
				int each = GoodsPrice(entry.Key);
				int spare = entry.Value - (kept.TryGetValue(entry.Key, out int keeps) ? keeps : 0);
				int count = Mathf.Min(spare, Mathf.CeilToInt(left / (float)each));
				if (count <= 0)
				{
					continue;
				}
				goods.Add(new KeyValuePair<string, int>(entry.Key, count));
				left -= count * each;
			}
			return(goods);
		}

		/// <summary>
		/// Lists the meals of a village's biome - the cauldron's, at the level its biome gives the cauldron, that are among
		/// the best foods the village can make (see CropUse.IsBestFood)
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The meals' recipes</returns>
		private static List<Recipe> MealsOf(int biome)
		{
			return(CauldronMeals(biome).FindAll((Recipe recipe) => CropUse.IsBestFood(recipe.m_item.m_itemData.m_shared.m_food, biome)));
		}

		/// <summary>
		/// Lists every meal a cauldron makes at the level a village's biome gives it
		/// </summary>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>The meals' recipes</returns>
		private static List<Recipe> CauldronMeals(int biome)
		{
			int level = VillageCooking.CauldronLevel(biome);
			return(ObjectDB.instance.m_recipes.Where((Recipe recipe) => recipe != null && recipe.m_item != null && recipe.m_craftingStation != null && recipe.m_craftingStation.gameObject.name == VillageCooking.CauldronPrefab && recipe.m_minStationLevel <= Mathf.Max(1, level) && recipe.m_item.m_itemData.m_shared.m_food > 0f).ToList());
		}

		/// <summary>
		/// Works out what a village that grows nothing goes for (see HungryVillages) - its cauldron's cheapest filling
		/// meals, and from the Mountains on the onions for its own cauldron's onion soup - as much as its purse pays for,
		/// spent evenly among them (see PaidEvenly)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="wanted">How much food it goes for</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <returns>What it goes for, each item and how many, none when it can't pay for any</returns>
		private static List<KeyValuePair<string, int>> HungryBasket(Village village, int wanted, int biome)
		{
			List<Recipe> recipes = CauldronMeals(biome);
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			Recipe soup = recipes.Find((Recipe recipe) => recipe.m_item.gameObject.name == OnionSoup);
			int onions = ((soup != null) ? soup.m_resources.Where((Piece.Requirement requirement) => requirement.m_resItem != null && requirement.m_resItem.gameObject.name == Onion).Sum((Piece.Requirement requirement) => requirement.m_amount) : 0);
			int soups = 0;
			if (biome >= ResourceBook.Mountain && onions > 0)
			{
				soups = HungryVillages.SoupsToMake(village.Eaters(), StaminaFoodHeld(village, onions), wanted);
			}
			List<string> meals = HungryVillages.CheapestFilling(recipes.ConvertAll((Recipe recipe) => new HungryVillages.Meal { Prefab = recipe.m_item.gameObject.name, Health = recipe.m_item.m_itemData.m_shared.m_food, Price = PriceOf(recipe.m_item.gameObject.name) }), MealKinds);
			Share(basket, meals, wanted - soups);
			if (soups > 0)
			{
				basket.Add(new KeyValuePair<string, int>(Onion, soups * onions));
			}
			return(PaidEvenly(basket, Purse(village), PriceOf));
		}

		/// <summary>
		/// Counts the stamina foods a village's chests hold, its onions counted as the soups they make
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="onionsEach">How many onions a soup takes</param>
		/// <returns>How many</returns>
		private static int StaminaFoodHeld(Village village, int onionsEach)
		{
			int held = 0;
			int onions = 0;
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == Onion)
					{
						onions += item.m_stack;
					}
					else if (VikingFood.IsStaminaFood(item))
					{
						held += item.m_stack;
					}
				}
			}
			return(held + onions / onionsEach);
		}

		/// <summary>
		/// Lists what a village grows and keeps - its crops, a city's from its own fields and vines (see CityFields and
		/// CityVines), and what its livestock drops
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The prefab names</returns>
		private static HashSet<string> Makes(Village village)
		{
			HashSet<string> makes = new HashSet<string>();
			List<string> crops = new List<string>();
			foreach (FarmPlots.Plot plot in FarmPlots.Of(village.Zdo))
			{
				crops.AddRange(plot.Beds);
			}
			foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
			{
				crops.Add(field.Crop);
			}
			if (CityVines.Of(village).Count > 0)
			{
				crops.Add(CityVines.Crop);
			}
			foreach (string crop in crops)
			{
				Crops.Growth growth = Crops.GrowthOf(Crops.Find(crop));
				if (growth != null && growth.Yield != null)
				{
					makes.Add(growth.Yield);
				}
			}
			foreach (FarmPens.Pen pen in FarmPens.Of(village.Zdo))
			{
				GameObject animal = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(pen.Animal) : null);
				CharacterDrop drops = ((animal != null) ? animal.GetComponent<CharacterDrop>() : null);
				if (drops != null)
				{
					foreach (CharacterDrop.Drop drop in drops.m_drops)
					{
						if (drop != null && drop.m_prefab != null)
						{
							makes.Add(drop.m_prefab.name);
						}
					}
				}
			}
			return(makes);
		}

		/// <summary>
		/// Checks whether a meal takes something the village neither grows nor keeps
		/// </summary>
		/// <param name="recipe">The meal's recipe</param>
		/// <param name="makes">What the village grows and keeps</param>
		/// <returns>True when it does</returns>
		private static bool CantMake(Recipe recipe, HashSet<string> makes)
		{
			return(recipe.m_resources.Any((Piece.Requirement requirement) => requirement.m_resItem != null && IsIngredient(requirement.m_resItem.gameObject.name, makes)));
		}

		/// <summary>
		/// Checks whether an item is an ingredient a trip brings home - one the village neither grows nor keeps, that a
		/// cauldron's meal takes
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="makes">What the village grows and keeps</param>
		/// <returns>True when it is</returns>
		private static bool IsIngredient(string item, HashSet<string> makes)
		{
			return(!makes.Contains(item) && VillageCooking.IsCauldronIngredient(item));
		}

		/// <summary>
		/// Checks whether a trip to buy at another village can go to one of a biome - only to one of the trip's own biome
		/// for barley and a harbor's supplies, and to one of an easier biome too trading for food
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="biome">The other village's biome, by VikingGear's order</param>
		/// <param name="villageBiome">The trading village's biome, by VikingGear's order</param>
		/// <returns>True when it can</returns>
		internal static bool SellsIn(QuestKind kind, int biome, int villageBiome)
		{
			int hardest = TradeBiome(kind, villageBiome);
			return((kind == QuestKind.TradeFood) ? (biome >= 0 && biome <= hardest) : (biome == hardest));
		}

		/// <summary>
		/// Checks whether a village has food to sell - one with fields, or trading for food, a Meadows village with pens
		/// too, since no crop is the Meadows' own
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="biome">The village's biome, by VikingGear's order</param>
		/// <param name="fields">Whether it has fields</param>
		/// <param name="pens">Whether it has pens</param>
		/// <returns>True when it has</returns>
		internal static bool HasFoodToSell(QuestKind kind, int biome, bool fields, bool pens)
		{
			return(fields || (kind == QuestKind.TradeFood && biome == ResourceBook.Meadows && pens));
		}

		/// <summary>
		/// Lists the villages a village trades for food with, or buys barley from - those there are of the biomes the trip
		/// can go to (see SellsIn) with food to sell (see HasFoodToSell) - from the server's ZDOs, so only on the server
		/// </summary>
		/// <param name="from">Where the trading village stands</param>
		/// <param name="kind">The quest</param>
		/// <param name="villageBiome">The trading village's biome, by VikingGear's order</param>
		/// <returns>Where their farms stand, none when there are none, and the trip is to a village made up</returns>
		public static List<Vector3> Villages(Vector3 from, QuestKind kind, int villageBiome)
		{
			List<Vector3> found = new List<Vector3>();
			if (ZDOMan.instance == null)
			{
				return(found);
			}
			foreach (ZDO generator in TravelPlanner.AllWithPrefab(VillagePaths.GeneratorPrefab))
			{
				Vector3 farm = generator.GetPosition();
				if (Utils.DistanceXZ(farm, from) < OwnFarmReach || generator.GetBool(VillagePaths.AbandonedKey))
				{
					continue;
				}
				int biome = VillageCooking.BiomeAt(farm);
				if (SellsIn(kind, biome, villageBiome) && HasFoodToSell(kind, biome, generator.GetByteArray(FarmPlots.PlotsKey) != null, generator.GetByteArray(FarmPens.PensKey) != null))
				{
					found.Add(farm);
				}
			}
			return(found);
		}

		/// <summary>
		/// Checks whether the village at a spot grows nothing (see HungryVillages.GrowsNothing), from the server's ZDOs, so
		/// only on the server. It can't tell a city, which has no generator
		/// </summary>
		/// <param name="from">Where the village stands, never a city</param>
		/// <param name="biome">Its biome, by VikingGear's order</param>
		/// <returns>True when it does, false when there's no village there</returns>
		internal static bool GrowsNothingAt(Vector3 from, int biome)
		{
			if (ZDOMan.instance == null)
			{
				return(false);
			}
			foreach (ZDO generator in TravelPlanner.AllWithPrefab(VillagePaths.GeneratorPrefab))
			{
				if (Utils.DistanceXZ(generator.GetPosition(), from) < OwnFarmReach)
				{
					return(HungryVillages.GrowsNothing(false, biome, FarmPlots.Of(generator).Count));
				}
			}
			return(false);
		}

		/// <summary>
		/// Names the village a village trades for food with, or buys barley from, for what its vikings say - the nearest
		/// farm of the biome the trip goes to whose name was settled in advance (see VillagePlannedNames), or else a name
		/// of the mod's own picked by where the village stands, as the village made up for a trip with nowhere real to go
		/// </summary>
		/// <param name="village">The trading village</param>
		/// <param name="kind">The quest (see TradeBiome)</param>
		/// <param name="roadBiome">The biome the trip's road goes to, by VikingGear's order, or -1 when it isn't known</param>
		/// <returns>The name</returns>
		public static string PartnerName(Village village, QuestKind kind, int roadBiome)
		{
			int villageBiome = VillageCooking.VillageBiome(village);
			int biome = (SellsIn(kind, roadBiome, villageBiome) ? roadBiome : TradeBiome(kind, villageBiome));
			string nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (KeyValuePair<Vector3, string> planned in VillagePlannedNames.Planned())
			{
				float distance = Utils.DistanceXZ(planned.Key, village.Farm);
				if (distance >= OwnFarmReach && distance < nearestDistance && VillageCooking.BiomeAt(planned.Key) == biome)
				{
					nearest = planned.Value;
					nearestDistance = distance;
				}
			}
			if (nearest != null)
			{
				return(nearest);
			}
			List<string> names = VillageNames.ForBiome(VillageNames.AutoNames, biome);
			int pick = Mathf.Abs((Mathf.RoundToInt(village.Farm.x) * 31 + Mathf.RoundToInt(village.Farm.z)) % names.Count);
			return(names[pick]);
		}
	}
}
