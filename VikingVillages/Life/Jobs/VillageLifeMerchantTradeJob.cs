using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Trading with a wandering merchant while it's in the village (see MerchantTradeJob) - selling the village's
	/// treasure, what it has too much of, and what lies on its dump pile, and buying what it needs
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking carries to the merchant to sell or pay with, apart from loot, so it isn't put away on the way
		/// </summary>
		private const string CarryTrade = "trade";

		/// <summary>
		/// How often a viking looks for trading to do, in seconds, and how far past the village's edge it looks for its
		/// dump pile, in meters
		/// </summary>
		private const float TradeLookInterval = 20f;
		private const float TradePileReach = 60f;

		/// <summary>
		/// How near the merchant a viking stands to trade, in meters
		/// </summary>
		internal const float TradeReach = 2.5f;

		/// <summary>
		/// When the viking next looks for trading to do, in Time.time seconds
		/// </summary>
		private float nextTradeLook;

		/// <summary>
		/// One thing a viking fetches for a trade - a number of an item from a chest, or an item lying on the dump pile
		/// </summary>
		private class Fetch
		{
			public Container Chest;
			public ItemDrop Drop;
			public string Prefab;
			public int Count;
		}

		/// <summary>
		/// Finds the merchant trading in the viking's village, run by this client - a viking or one of the game's Dvergr
		/// </summary>
		/// <returns>The merchant, or null when there's none</returns>
		private IWares TradingMerchant()
		{
			foreach (IWares other in Wares.TradingIn(village))
			{
				if (other.WaresView().IsOwner())
				{
					return(other);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds trading to do with a merchant in the village - one viking at a time, once it has put away the loot it
		/// carries - in this order, one kind a trip: selling the village's treasure, selling what the chests hold past what
		/// the village keeps (see TraderVillage.Kept), both but for what it holds back for its goal and trinkets (see
		/// TradeHolds), selling what lies on the village's dump pile, and buying what it needs (see TradeWants) with the
		/// coins in its chests. Only what the merchant trades, and never gear, a circlet or belt, or coins. A city's
		/// Merchant strikes a deal in their shop instead (see FindCityTraderDeal)
		/// </summary>
		/// <returns>The job, or null when there's nothing to trade</returns>
		private Job FindMerchantTradeWork()
		{
			if (IsTraveler() || village == null || Time.time < nextTradeLook || CarriedLoot() != null)
			{
				return(null);
			}
			nextTradeLook = Time.time + TradeLookInterval;
			IWares merchant = TradingMerchant();
			if (merchant == null || OtherTrading())
			{
				return(null);
			}
			Dictionary<string, TraderTrade.Ware> wares = new Dictionary<string, TraderTrade.Ware>();
			foreach (TraderTrade.Ware ware in TraderTrade.WaresOf(merchant.WaresView().GetZDO()))
			{
				wares[ware.Prefab] = ware;
			}
			List<Container> chests = UsableChests();
			// A city's Merchant stays in their shop and calls the trader over, the deal settled through the city's chests
			if (village.IsCity())
			{
				return(FindCityTraderDeal(merchant, wares, chests));
			}
			Dictionary<string, int> visitBought = TraderTrade.VisitBoughtOf(merchant.WaresView().GetZDO());
			Dictionary<string, int> holds = TradeHolds(village);
			List<Fetch> fetches = TreasureFetches(chests, wares, visitBought, holds);
			if (fetches.Count == 0)
			{
				fetches = SurplusFetches(chests, wares, visitBought, holds);
			}
			if (fetches.Count == 0)
			{
				fetches = PileFetches(wares, visitBought);
			}
			if (fetches.Count > 0)
			{
				return(new MerchantTradeJob(this, merchant, fetches, null));
			}
			List<KeyValuePair<string, int>> buys = TradeBuys(chests, wares, merchant, out int price);
			if (buys.Count == 0)
			{
				return(null);
			}
			return(new MerchantTradeJob(this, merchant, CoinFetches(chests, price), buys));
		}

		/// <summary>
		/// Checks whether a merchant trading in a village has an item in stock, for the village to buy from them rather
		/// than send for it
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>True when one has</returns>
		internal static bool MerchantStocks(Village village, string prefab)
		{
			foreach (IWares other in Wares.TradingIn(village))
			{
				if (TraderTrade.StockOf(other.WaresView().GetZDO()).TryGetValue(prefab, out int count) && count > 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether another of the village's vikings on this client is trading with the merchant
		/// </summary>
		/// <returns>True when one is</returns>
		private bool OtherTrading()
		{
			foreach (VillageLife other in All)
			{
				if (other != this && other.village == village && other.job is MerchantTradeJob)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out how many of an item the village or city still sells a merchant this visit (see
		/// CityTraderDeal.VisitSale), and adds them to what it has bought, so what's fetched from the next chest counts them
		/// </summary>
		/// <param name="ware">The item</param>
		/// <param name="count">How many the village would sell</param>
		/// <param name="visitBought">How many of each item the merchant has bought from the village this visit, by prefab,
		/// added to</param>
		/// <returns>How many</returns>
		private static int VisitTake(TraderTrade.Ware ware, int count, Dictionary<string, int> visitBought)
		{
			int already = (visitBought.TryGetValue(ware.Prefab, out int bought) ? bought : 0);
			int take = CityTraderDeal.VisitSale(count, already, ware.Item.m_shared.m_maxStackSize, ware.Set, ware.Price);
			visitBought[ware.Prefab] = already + take;
			return(take);
		}

		/// <summary>
		/// Works out what a village holds back from selling a merchant - of each item, whichever is more of what its goal
		/// sets aside (see GoalSetAside) and what the trinkets its vikings want take (see TrinketNeeds), so it doesn't sell
		/// what it would buy back for them (see TradeWants). The larger rather than both, since the goal can be one of those
		/// trinkets
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each item, by prefab</returns>
		private static Dictionary<string, int> TradeHolds(Village village)
		{
			Dictionary<string, int> holds = GoalSetAside(village);
			foreach (KeyValuePair<string, int> need in TrinketNeeds(village, HoldingsOf(village)))
			{
				holds[need.Key] = Mathf.Max(CountOf(holds, need.Key), need.Value);
			}
			return(holds);
		}

		/// <summary>
		/// Lists the treasure in the chests for the viking to fetch and sell, as much as the merchant still buys this visit,
		/// past what the village holds back
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="visitBought">What the merchant has bought from the village this visit (see VisitTake)</param>
		/// <param name="holds">What the village holds back (see TradeHolds)</param>
		/// <returns>What it fetches</returns>
		private static List<Fetch> TreasureFetches(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> visitBought, Dictionary<string, int> holds)
		{
			List<Fetch> fetches = new List<Fetch>();
			// How many of each item are left to sell, over all the chests
			Dictionary<string, int> spare = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> pair in HeldWares(chests, wares))
			{
				spare[pair.Key] = TraderVillage.Surplus(pair.Value, CountOf(holds, pair.Key));
			}
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string prefab = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : "");
					if (!TraderStock.Treasure.ContainsKey(prefab) || !wares.TryGetValue(prefab, out TraderTrade.Ware ware))
					{
						continue;
					}
					int left = CountOf(spare, prefab);
					int take = VisitTake(ware, Mathf.Min(item.m_stack, left), visitBought);
					if (take > 0)
					{
						spare[prefab] = left - take;
						fetches.Add(new Fetch { Chest = chest, Prefab = prefab, Count = take });
					}
				}
			}
			return(fetches);
		}

		/// <summary>
		/// Checks whether the village never sells an item to a merchant - gear and tools its vikings use, circlets and belts
		/// among them, but not ammo, which stacks, or a wishbone (see BossItems.Unneeded), treasure, sold on its own trip,
		/// and coins
		/// </summary>
		/// <param name="ware">The item</param>
		/// <returns>True when it never sells it</returns>
		private static bool KeepsAlways(TraderTrade.Ware ware)
		{
			bool used = (ware.Item.m_shared.m_maxStackSize <= 1 && ware.Item.IsEquipable() && !BossItems.Sells(ware.Prefab));
			return(used || TraderStock.Treasure.ContainsKey(ware.Prefab) || ware.Prefab == TraderTrade.CoinPrefab);
		}

		/// <summary>
		/// Lists what the chests hold past what the village keeps of it and holds back, for the viking to fetch and sell -
		/// as much as it can carry and the merchant still buys this visit, boss items without keeping stacks of them (see
		/// BossItems.Sells), and food, raw meat included, only while the chests stay well stocked with food (see SpareFood,
		/// which doesn't count raw meat)
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="visitBought">What the merchant has bought from the village this visit (see VisitTake)</param>
		/// <param name="holds">What the village holds back (see TradeHolds)</param>
		/// <returns>What it fetches</returns>
		private List<Fetch> SurplusFetches(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> visitBought, Dictionary<string, int> holds)
		{
			List<Fetch> fetches = new List<Fetch>();
			float room = body.GetMaxCarryWeight() - humanoid.GetInventory().GetTotalWeight();
			int spareFood = SpareFood(village);
			foreach (KeyValuePair<string, int> pair in HeldWares(chests, wares))
			{
				TraderTrade.Ware ware = wares[pair.Key];
				if (KeepsAlways(ware))
				{
					continue;
				}
				bool trophy = (ware.Item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy);
				int kept = TraderVillage.Kept(pair.Key, trophy, ware.Item.m_shared.m_maxStackSize);
				int wanted = (BossItems.Sells(pair.Key) ? BossItems.Sale(pair.Key, pair.Value, ResourceBookGame.Get()) : TraderVillage.Surplus(pair.Value, kept));
				wanted = TraderVillage.PastHold(wanted, pair.Value, CountOf(holds, pair.Key));
				bool food = VikingFood.IsFood(ware.Item);
				if (food)
				{
					wanted = TraderVillage.FoodSurplus(wanted, spareFood);
				}
				else if (spareFood <= 0 && VillageCooking.IsRaw(ware.Item))
				{
					wanted = 0;
				}
				float weight = ware.Item.m_shared.m_weight;
				wanted = VisitTake(ware, Carriable(wanted, weight, room), visitBought);
				if (wanted <= 0)
				{
					continue;
				}
				room -= wanted * weight;
				spareFood -= (food ? wanted : 0);
				foreach (Container chest in chests)
				{
					int here = 0;
					foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
					{
						if (item.m_dropPrefab != null && item.m_dropPrefab.name == pair.Key && item.m_quality <= 1)
						{
							here += item.m_stack;
						}
					}
					int take = Mathf.Min(here, wanted);
					if (take > 0)
					{
						fetches.Add(new Fetch { Chest = chest, Prefab = pair.Key, Count = take });
						wanted -= take;
					}
					if (wanted <= 0)
					{
						break;
					}
				}
			}
			return(fetches);
		}

		/// <summary>
		/// Works out how many of an item fit in the weight the viking can still carry
		/// </summary>
		/// <param name="count">How many there are</param>
		/// <param name="weight">What one weighs</param>
		/// <param name="room">The weight the viking can still carry</param>
		/// <returns>How many, up to all of them</returns>
		private static int Carriable(int count, float weight, float room)
		{
			return((weight > 0f) ? Mathf.Clamp(Mathf.FloorToInt(room / weight), 0, count) : count);
		}

		/// <summary>
		/// Counts the food in a village's chests past what keeps them well stocked (see WellStocked), which it can sell
		/// without being short of food soon after
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How much, below 0 when they aren't well stocked, and none while the village is still loading, when its
		/// vikings and chests may not all be there yet</returns>
		private static int SpareFood(Village village)
		{
			if (!VillageRespawn.Settled(village))
			{
				return(0);
			}
			return(ChestFoodWithinReach(village, out int _) - Mathf.Max(1, village.Eaters()) * PlentyMeals);
		}

		/// <summary>
		/// Checks whether a village buys food from a merchant - while its chests are short of it (see FoodShort), counting
		/// the food its vikings are carrying to them too, so one trip's food isn't bought again before it's put away
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		private static bool BuysFood(Village village)
		{
			int food = ChestFoodWithinReach(village, out int _);
			foreach (VillageLife other in All)
			{
				if (other.village != village || other.humanoid == null)
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in other.humanoid.GetInventory().GetAllItems())
				{
					food += ((IsCarriedFor(item, CarryLoot) && VikingFood.IsFood(item)) ? item.m_stack : 0);
				}
			}
			return(FoodShort(food, village.Eaters(), VillageRespawn.Settled(village)));
		}

		/// <summary>
		/// Lists what lies on the village's dump pile that the merchant buys, for the viking to pick up and sell - as much
		/// as it can carry and the merchant still buys this visit, leaving the rest of a stack there
		/// </summary>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="visitBought">What the merchant has bought from the village this visit (see VisitTake)</param>
		/// <returns>What it fetches</returns>
		private List<Fetch> PileFetches(Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> visitBought)
		{
			List<Fetch> fetches = new List<Fetch>();
			float room = body.GetMaxCarryWeight() - humanoid.GetInventory().GetTotalWeight();
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view == null || !view.IsValid() || !view.GetZDO().GetBool(DiscardKey) || village.DistanceOutside(drop.transform.position) > TradePileReach)
				{
					continue;
				}
				string prefab = Utils.GetPrefabName(drop.gameObject);
				if (!wares.TryGetValue(prefab, out TraderTrade.Ware ware) || KeepsAlways(ware))
				{
					continue;
				}
				float weight = drop.m_itemData.m_shared.m_weight;
				int take = VisitTake(ware, Carriable(drop.m_itemData.m_stack, weight, room), visitBought);
				if (take <= 0)
				{
					continue;
				}
				room -= take * weight;
				fetches.Add(new Fetch { Drop = drop, Prefab = prefab, Count = take });
			}
			return(fetches);
		}

		/// <summary>
		/// Works out what the village buys from the merchant with the coins in its chests (see TradeWants), as much as the
		/// viking can carry
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="merchant">The merchant</param>
		/// <param name="price">Set to what it all costs</param>
		/// <returns>How many sets of each it buys, by prefab</returns>
		private List<KeyValuePair<string, int>> TradeBuys(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, IWares merchant, out int price)
		{
			price = 0;
			int coins = 0;
			ItemDrop.ItemData coin = ItemOf(TraderTrade.CoinPrefab);
			foreach (Container chest in chests)
			{
				coins += ((coin != null) ? chest.GetInventory().CountItems(coin.m_shared.m_name) : 0);
			}
			if (coins <= 0)
			{
				return(new List<KeyValuePair<string, int>>());
			}
			Dictionary<string, int> stock = TraderTrade.StockOf(merchant.WaresView().GetZDO());
			float room = body.GetMaxCarryWeight() - humanoid.GetInventory().GetTotalWeight();
			// The coins it fetches weigh something too
			float coinWeight = coin.m_shared.m_weight;
			List<TraderVillage.Want> wants = TradeWants(chests, wares, stock, coins, room, coinWeight);
			List<KeyValuePair<string, int>> buys = TraderVillage.Shop(wants, coins, room, 0, coinWeight);
			foreach (KeyValuePair<string, int> buy in buys)
			{
				price += buy.Value * wares[buy.Key].Price;
			}
			return(buys);
		}

		/// <summary>
		/// Lists what the village wants from the merchant, in what it has in stock, most wanted first - what its goal's
		/// next step is after (see CurrentGoalStep), what the trinkets its PC vikings without one prefer take (see
		/// TrinketWants), a set of arrows while it's low on them (see TraderVillage.LowOnArrows) - the best the coins left
		/// after those pay for (see TraderVillage.BestArrows) of those one of its archers would use (see
		/// TraderVillage.UsefulArrows) - a set of each of the TraderVillage.FoodSets cheapest foods the chests have room
		/// for while it's short of food (see BuysFood), then a Dverger circlet and a strength belt for each of its vikings
		/// still to get one (see VillageQuests.StillToBuy), which it hands out once it's back - or a city's own wants (see
		/// CityTradeWants)
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="stock">What the merchant has, by prefab, or null to want as much as the village needs, for a player
		/// to sell it in a city's Merchant's shop (see ShopOffer)</param>
		/// <param name="coins">The coins the village has, which a city's wants don't go by</param>
		/// <param name="room">How much more weight the viking can carry, which a city's wants don't go by</param>
		/// <param name="coinWeight">What each coin it brings along weighs, which a city's wants don't go by</param>
		/// <returns>The wants</returns>
		private List<TraderVillage.Want> TradeWants(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> stock, int coins = 0, float room = 0f, float coinWeight = 0f)
		{
			if (village.IsCity())
			{
				return(CityTradeWants(chests, wares, stock));
			}
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>();
			PlanStep step = CurrentGoalStep(village);
			if (step != null && (step.Kind == StepKind.Gather || step.Kind == StepKind.Smelt || step.Kind == StepKind.Quest) && !string.IsNullOrEmpty(step.Item))
			{
				AddWant(wants, wares, stock, step.Item, Mathf.Max(1, step.Amount));
			}
			foreach (KeyValuePair<string, int> want in TrinketWants(village))
			{
				AddWant(wants, wares, stock, want.Key, want.Value);
			}
			if (TraderVillage.LowOnArrows(ChestArrows(chests), LookAtHauls(village).Total))
			{
				List<TraderVillage.ArrowSet> sets = new List<TraderVillage.ArrowSet>();
				foreach (TraderTrade.Ware ware in wares.Values)
				{
					// Archers keep silver arrows apart from their quiver, for the dead
					if (ware.Prefab.StartsWith("Arrow") && !VikingSilver.IsSilverArrows(ware.Item) && CountOf(stock, ware.Prefab) >= ware.Set)
					{
						sets.Add(new TraderVillage.ArrowSet { Prefab = ware.Prefab, Price = ware.Price, Damage = AmmoDamage(ware.Item), Training = (ware.Prefab == ArrowPrefab) });
					}
				}
				ArrowRecipe(out int batch, out int _);
				sets = TraderVillage.UsefulArrows(sets, ArcherQuivers(village), QuiverFull - batch);
				string arrows = TraderVillage.BestArrows(sets, TraderVillage.CoinsAfter(wants, coins, room, coinWeight));
				if (arrows != null)
				{
					AddWant(wants, wares, stock, arrows, wares[arrows].Set);
				}
			}
			if (BuysFood(village))
			{
				List<TraderTrade.Ware> foods = new List<TraderTrade.Ware>(wares.Values).FindAll((TraderTrade.Ware ware) => VikingFood.IsFood(ware.Item));
				foods.Sort((TraderTrade.Ware a, TraderTrade.Ware b) => a.Price.CompareTo(b.Price));
				int added = 0;
				foreach (TraderTrade.Ware food in foods)
				{
					if (added >= TraderVillage.FoodSets)
					{
						break;
					}
					// Food no chest has room for would be put down where the viking stands
					if (LootRoom(ItemOf(food.Prefab), chests, food.Set) >= food.Set && AddWant(wants, wares, stock, food.Prefab, food.Set))
					{
						added++;
					}
				}
			}
			foreach (QuestKind kind in new[] { QuestKind.BuyCirclet, QuestKind.BuyBelt })
			{
				AddWant(wants, wares, stock, ResourceBook.Bought(kind), VillageQuests.StillToBuy(village, kind));
			}
			return(wants);
		}

		/// <summary>
		/// Lists what a city's Merchant buys from the merchant, or from players in their shop, round by round (see
		/// CityBuying) - from players, its foods while the city is low on food, the cheapest a meal first, as many as it
		/// lacks (see CityBuying.FoodBuys and CityWorkOrders.MealsToBuy), which may be bought with the coins it keeps back
		/// (see CityBuying.CoinReserve), then from either what its chests keep by name that's running very low, then what's
		/// running low but wood, each up to half of what its chests keep - while the city is low on food, only what it buys then
		/// (see CityBuying.BuysWhileLow). It buys only the arrows its archers would use (see CityArrows.Buys), and queen
		/// bees only to build back destroyed beehives (see QueensWanted). A harbor buys sap only when it's nearly out (see
		/// MistlandsSupplies.SapToBuy). An Ashlands city tops up its supplies from the Mistlands even while it's low on food,
		/// with the coins it keeps back if it has to (see AshlandsSupplies.ToBuy), a Deep North city the crops it's short
		/// of the same way (see DeepNorthSupplies.ToBuy), and both the healing mead their Brewers have nothing to make of,
		/// up to half of what the Brewery keeps. Past the first round, never what it
		/// leaves to its Chef, Baker, Brewer and Weaver (see CityBuying.LeftToItsMakers), nor treasure, the loot kept with
		/// it to sell (see CityTraderDeal.LootStock) or coins
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="stock">What the merchant has, by prefab, or null for the players' shop, to want as much as the city
		/// needs</param>
		/// <returns>The wants</returns>
		private List<TraderVillage.Want> CityTradeWants(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> stock)
		{
			List<TraderVillage.Want> wants = new List<TraderVillage.Want>();
			bool foodLow = FoodLow(village);
			CityKind city = CityKind.BaseOf(village);
			bool harbor = (city == CityKind.Mistlands);
			CityLedger ledger = ((foodLow && stock == null) ? CityLedger.Of(village) : null);
			if (ledger != null)
			{
				List<CityBuying.Offer> offers = new List<CityBuying.Offer>();
				foreach (string food in CityBuying.FoodsOf(city))
				{
					if (!wares.TryGetValue(food, out TraderTrade.Ware ware))
					{
						continue;
					}
					offers.Add(new CityBuying.Offer { Prefab = food, Set = ware.Set, Price = ware.Price, Has = TraderVillage.FoodSets * ware.Set });
				}
				foreach (KeyValuePair<string, int> food in CityBuying.FoodBuys(CityWorkOrders.MealsToBuy(ledger), offers))
				{
					AddWant(wants, wares, stock, food.Key, food.Value, CityBuying.FoodRound, true);
				}
			}
			bool ashlands = (city == CityKind.Ashlands);
			bool deepNorth = (city == CityKind.DeepNorth);
			CityLedger supplied = ((ashlands || deepNorth) ? CityLedger.Of(village) : null);
			if (supplied != null && deepNorth)
			{
				foreach (string crop in DeepNorthSupplies.Low.Keys)
				{
					AddWant(wants, wares, stock, crop, DeepNorthSupplies.ToBuy(crop, DeepNorthSupplies.Held(supplied, crop)), CityBuying.ShortRound, true);
				}
			}
			else if (supplied != null)
			{
				foreach (string supply in AshlandsSupplies.Bought.Keys)
				{
					AddWant(wants, wares, stock, supply, AshlandsSupplies.ToBuy(supply, MistlandsSupplies.Held(supplied, supply)), CityBuying.ShortRound, true);
				}
			}
			Dictionary<string, int> heldBy = new Dictionary<string, int>();
			Dictionary<string, int> capacities = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps == null)
				{
					continue;
				}
				int slots = chest.GetInventory().GetWidth() * chest.GetInventory().GetHeight();
				bool destination = CityDeliveries.IsDestination(CityChests.RoleNameOf(chest));
				foreach (CityChests.Kept kept in keeps)
				{
					if (kept.Item == null || kept.Item.EndsWith("*") || kept.Overflow || kept.Passing || !wares.TryGetValue(kept.Item, out TraderTrade.Ware ware) || (foodLow && !CityBuying.BuysWhileLow(kept.Item, stock != null, city)))
					{
						continue;
					}
					// The cloudberries delivered to the households are theirs, so only the Bakery's chest of them runs low
					if (destination && CityDeliveries.Sources.ContainsKey(kept.Item))
					{
						continue;
					}
					if ((harbor && ware.Prefab == SapExtractors.Sap) || (ashlands && (AshlandsSupplies.Bought.ContainsKey(ware.Prefab) || ware.Prefab == AshlandsSupplies.AsksvinHide)) || (deepNorth && (DeepNorthSupplies.Low.ContainsKey(ware.Prefab) || DeepNorthSupplies.Sells(ware.Prefab))))
					{
						continue;
					}
					if (ware.Prefab == TraderTrade.CoinPrefab || ware.Prefab == VillageHives.QueenBeePrefab || TraderStock.Treasure.ContainsKey(ware.Prefab) || CityTraderDeal.LootStock(ware.Prefab) || CityBuying.LeftToItsMakers(ware.Prefab))
					{
						continue;
					}
					capacities[kept.Item] = (capacities.TryGetValue(kept.Item, out int had) ? had : 0) + CityChests.Limit(keeps, kept, slots, ware.Item.m_shared.m_maxStackSize);
					heldBy[kept.Item] = (heldBy.TryGetValue(kept.Item, out int holding) ? holding : 0) + CityChests.Held(chest, kept.Item);
				}
			}
			if (!foodLow && wares.ContainsKey(VillageHives.QueenBeePrefab))
			{
				AddWant(wants, wares, stock, VillageHives.QueenBeePrefab, QueensWanted(chests), CityBuying.ShortRound);
			}
			CityLedger counted = ((harbor && !foodLow && wares.ContainsKey(SapExtractors.Sap)) ? CityLedger.Of(village) : null);
			if (counted != null)
			{
				AddWant(wants, wares, stock, SapExtractors.Sap, MistlandsSupplies.SapToBuy(MistlandsSupplies.Held(counted, SapExtractors.Sap)), CityBuying.ShortRound);
			}
			if (supplied != null && !foodLow)
			{
				int meadsKept = CityNeeds.KeptLimit(chests, CityBrewing.HarborHealingMead);
				AddWant(wants, wares, stock, CityBrewing.HarborHealingMead, CityBuying.Wanted(supplied.Usable(CityBrewing.HarborHealingMead), meadsKept), CityBuying.ShortRound);
			}
			List<CityArrows.Stored> arrows = StoredArrows(chests);
			foreach (int round in new[] { CityBuying.ShortRound, CityBuying.LowRound })
			{
				foreach (KeyValuePair<string, int> capacity in capacities)
				{
					int held = heldBy[capacity.Key];
					ItemDrop.ItemData item = wares[capacity.Key].Item;
					if (CityBuying.RoundOf(capacity.Key, held, capacity.Value, item.m_shared.m_maxStackSize) != round)
					{
						continue;
					}
					if (CityArrows.ChestFor(capacity.Key) != null && !CityArrows.Buys(capacity.Key, AmmoDamage(item), VikingSilver.IsSilverArrows(item), arrows))
					{
						continue;
					}
					AddWant(wants, wares, stock, capacity.Key, CityBuying.Wanted(held, capacity.Value), round);
				}
			}
			return(wants);
		}

		/// <summary>
		/// Works out how many queen bees a city's Merchant buys - one for each destroyed beehive, past those in the chests
		/// and those its vikings carry
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>How many</returns>
		private int QueensWanted(List<Container> chests)
		{
			int wanted = VillageHives.Destroyed(village);
			if (wanted <= 0)
			{
				return(0);
			}
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == VillageHives.QueenBeePrefab)
					{
						wanted -= item.m_stack;
					}
				}
			}
			foreach (VillageLife other in All)
			{
				if (other.village == village)
				{
					wanted -= other.CarriedLootOf(VillageHives.QueenBeePrefab);
				}
			}
			return(Mathf.Max(0, wanted));
		}

		/// <summary>
		/// Lists the arrows in a city's chests that its barracks keep (see CityArrows.ChestFor)
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The arrows</returns>
		private static List<CityArrows.Stored> StoredArrows(List<Container> chests)
		{
			List<CityArrows.Stored> arrows = new List<CityArrows.Stored>();
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo && item.m_dropPrefab != null && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && CityArrows.ChestFor(PrefabNames.Of(item.m_dropPrefab)) != null)
					{
						arrows.Add(new CityArrows.Stored { Damage = AmmoDamage(item), Silver = VikingSilver.IsSilverArrows(item), Count = item.m_stack });
					}
				}
			}
			return(arrows);
		}

		/// <summary>
		/// Works out what the village has to buy for the trinkets its PC vikings without one prefer - what they take (see
		/// TrinketNeeds), past what the village has
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>How many of each item, by prefab, the trinkets take that the village doesn't have</returns>
		private static Dictionary<string, int> TrinketWants(Village village)
		{
			VillageHoldings holdings = HoldingsOf(village);
			Dictionary<string, int> lacking = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> need in TrinketNeeds(village, holdings))
			{
				int missing = need.Value - holdings.Count(need.Key);
				if (missing > 0)
				{
					lacking[need.Key] = missing;
				}
			}
			return(lacking);
		}

		/// <summary>
		/// Works out what the trinkets a village's PC vikings without one prefer take, whatever of it the village has -
		/// each recipe's items, and for one it smelts or crafts, like refined eitr, what that takes in turn, so the
		/// merchant can sell whichever of them it has, with ancient seeds for only one trinket (see BossItems.Needed). A
		/// trinket short of what the village never gets more of is left out (see BossItems.NeverGathered)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="holdings">What the village has (see HoldingsOf)</param>
		/// <returns>How many of each item, by prefab, the trinkets take</returns>
		private static Dictionary<string, int> TrinketNeeds(Village village, VillageHoldings holdings)
		{
			Dictionary<string, int> needs = new Dictionary<string, int>();
			ResourceBook book = ResourceBookGame.Get();
			if (book == null)
			{
				return(needs);
			}
			foreach (Character character in village.Vikings())
			{
				VikingCore core = ((character != null) ? character.GetComponent<VikingCore>() : null);
				if (core == null || !(character is Humanoid fellow) || fellow.m_trinketItem != null || !VikingCore.IsPCViking(fellow))
				{
					continue;
				}
				string preferred = core.PreferredTrinket();
				GoalCandidate trinket = ((preferred != null) ? GoalNeeds(preferred, 1) : null);
				if (trinket == null || trinket.Needs.Exists((KeyValuePair<string, int> need) => BossItems.NeverGathered(need.Key) && holdings.Count(need.Key) < need.Value))
				{
					continue;
				}
				foreach (KeyValuePair<string, int> need in trinket.Needs)
				{
					AddNeed(needs, need.Key, need.Value);
					foreach (ResourceSource source in book.SourcesOf(need.Key))
					{
						if (source.Kind == SourceKind.Smelt && source.From != null)
						{
							AddNeed(needs, source.From, need.Value);
							if (source.Fuel != null)
							{
								AddNeed(needs, source.Fuel, need.Value * source.FuelPer);
							}
						}
						else if (source.Kind == SourceKind.Craft)
						{
							int crafts = Mathf.CeilToInt(need.Value / (float)Mathf.Max(1, source.Amount));
							foreach (KeyValuePair<string, int> ingredient in source.Ingredients)
							{
								AddNeed(needs, ingredient.Key, ingredient.Value * crafts);
							}
						}
					}
				}
			}
			foreach (string prefab in new List<string>(needs.Keys))
			{
				needs[prefab] = BossItems.Needed(prefab, needs[prefab], book);
			}
			return(needs);
		}

		/// <summary>
		/// Adds a number of an item to what's needed
		/// </summary>
		/// <param name="needs">How many of each item is needed, by prefab</param>
		/// <param name="prefab">The item's prefab, or a station need (see StationNeed), which is left out</param>
		/// <param name="count">How many</param>
		private static void AddNeed(Dictionary<string, int> needs, string prefab, int count)
		{
			if (count <= 0 || prefab.StartsWith("station:"))
			{
				return;
			}
			needs[prefab] = (needs.TryGetValue(prefab, out int had) ? had : 0) + count;
		}

		/// <summary>
		/// Adds something the village wants to buy, when the merchant sells it and has a set of it - as many sets as it
		/// takes for a number of it, and the merchant has
		/// </summary>
		/// <param name="wants">The wants</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <param name="stock">What the merchant has, by prefab, or null for as many sets as it takes</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many of it the village wants</param>
		/// <param name="round">The round it's bought in (see TraderVillage.Want.Round)</param>
		/// <param name="essential">Whether it may be bought with the coins kept back (see TraderVillage.Want.Essential)</param>
		/// <returns>True when it was added</returns>
		private static bool AddWant(List<TraderVillage.Want> wants, Dictionary<string, TraderTrade.Ware> wares, Dictionary<string, int> stock, string prefab, int count, int round = 0, bool essential = false)
		{
			if (!wares.TryGetValue(prefab, out TraderTrade.Ware ware) || wants.Exists((TraderVillage.Want want) => want.Prefab == prefab))
			{
				return(false);
			}
			int sets = Mathf.CeilToInt(count / (float)ware.Set);
			if (stock != null)
			{
				int has = (stock.TryGetValue(prefab, out int held) ? held : 0);
				sets = Mathf.Min(sets, has / ware.Set);
			}
			if (sets <= 0)
			{
				return(false);
			}
			wants.Add(new TraderVillage.Want { Prefab = prefab, Set = ware.Set, Price = ware.Price, Weight = ware.Set * ware.Item.m_shared.m_weight, Sets = sets, Round = round, Essential = essential });
			return(true);
		}

		/// <summary>
		/// Counts the arrows in the chests
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many</returns>
		private static int ChestArrows(List<Container> chests)
		{
			int arrows = 0;
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo && item.m_dropPrefab != null && item.m_dropPrefab.name.StartsWith("Arrow"))
					{
						arrows += item.m_stack;
					}
				}
			}
			return(arrows);
		}

		/// <summary>
		/// Lists the coins in the chests for the viking to fetch and pay with, up to a price
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="price">How many it needs</param>
		/// <returns>What it fetches</returns>
		private static List<Fetch> CoinFetches(List<Container> chests, int price)
		{
			List<Fetch> fetches = new List<Fetch>();
			ItemDrop.ItemData coin = ItemOf(TraderTrade.CoinPrefab);
			int wanted = price;
			foreach (Container chest in chests)
			{
				int here = ((coin != null) ? chest.GetInventory().CountItems(coin.m_shared.m_name) : 0);
				int take = Mathf.Min(here, wanted);
				if (take > 0)
				{
					fetches.Add(new Fetch { Chest = chest, Prefab = TraderTrade.CoinPrefab, Count = take });
					wanted -= take;
				}
				if (wanted <= 0)
				{
					break;
				}
			}
			return(fetches);
		}

		/// <summary>
		/// Takes a number of an item out of a chest the viking has reached, as carried for a trade
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		private void TakeForTrade(Container chest, string prefab, int count)
		{
			if (!OpenChest(chest))
			{
				return;
			}
			Inventory store = chest.GetInventory();
			foreach (ItemDrop.ItemData item in store.GetAllItems().FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == prefab && stored.m_quality <= 1))
			{
				if (count <= 0)
				{
					break;
				}
				int taken = Carry(item, Mathf.Min(count, item.m_stack), CarryTrade);
				if (taken <= 0)
				{
					break;
				}
				store.RemoveItem(item, taken);
				count -= taken;
			}
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
		}

		/// <summary>
		/// Trades with the merchant what the viking carries for it, on this client, which runs the merchant too - selling
		/// everything it carries that the merchant buys, then buying what it came for, as much as its coins pay for,
		/// the merchant has and it can carry, as loot it puts away, and handing out any circlets and belts it bought (see
		/// HandOutBought). The coins left, and whatever it couldn't sell, it puts away too
		/// </summary>
		/// <param name="merchant">The merchant</param>
		/// <param name="buys">How many sets of each thing it buys, by prefab, or null for a trip that only sells</param>
		private void TradeWith(IWares merchant, List<KeyValuePair<string, int>> buys)
		{
			ZDO merchantZdo = merchant.WaresView().GetZDO();
			Inventory inventory = humanoid.GetInventory();
			int earned = 0;
			int sold = 0;
			List<string> soldParts = new List<string>();
			List<string> boughtParts = new List<string>();
			List<string> missed = new List<string>();
			foreach (ItemDrop.ItemData item in inventory.GetAllItems().FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryTrade) && carried.m_dropPrefab != null && carried.m_dropPrefab.name != TraderTrade.CoinPrefab))
			{
				string prefab = item.m_dropPrefab.name;
				TraderTrade.Ware ware = TraderTrade.WareOf(merchantZdo, prefab);
				int count = item.m_stack;
				int price = ((ware != null) ? TraderAmounts.SalePay(ware.Set, ware.Price, count) : 0);
				if (price <= 0)
				{
					missed.Add("selling " + count + " " + prefab + ((ware == null) ? ", which the trader doesn't buy" : ", worth less than a coin"));
					continue;
				}
				TraderTrade.ChangeStock(merchantZdo, prefab, count);
				TraderTrade.AddVisitBought(merchantZdo, prefab, count);
				earned += price;
				sold += count;
				inventory.RemoveItem(item, count);
				TestLog.Count("Sold to traders", TestLog.ItemName(item), count);
				FoodLedger.Out(village, "sold to traders", item, count);
				GoldLedger.In(village, "sold to traders", TestLog.ItemName(item), price);
				soldParts.Add(count + " " + prefab + " for " + price);
			}
			ItemDrop.ItemData coin = ItemOf(TraderTrade.CoinPrefab);
			int purse = earned;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems().FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryTrade) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == TraderTrade.CoinPrefab))
			{
				purse += item.m_stack;
				inventory.RemoveItem(item);
			}
			int coinsBrought = purse - earned;
			bool trinkets = false;
			int bought = 0;
			if (buys != null)
			{
				foreach (KeyValuePair<string, int> buy in buys)
				{
					TraderTrade.Ware ware = TraderTrade.WareOf(merchantZdo, buy.Key);
					if (ware == null)
					{
						missed.Add("buying " + buy.Value + " sets of " + buy.Key + ", which the trader no longer sells");
						continue;
					}
					// The game's own copy of an item has no prefab set, which carrying it needs (see ItemOf)
					ItemDrop.ItemData template = ItemOf(buy.Key);
					if (template == null)
					{
						missed.Add("buying " + buy.Value + " sets of " + buy.Key + ", which the game has no item for");
						continue;
					}
					int afford = purse / Mathf.Max(1, ware.Price);
					int room = CarryRoom(template, CarryLoot) / ware.Set;
					int sets = Mathf.Min(buy.Value, Mathf.Min(afford, room));
					if (sets <= 0)
					{
						missed.Add("buying " + buy.Value + " sets of " + buy.Key + ((afford <= 0) ? ", with " + purse + " coins left for a set at " + ware.Price : ", with no room to carry a set"));
						continue;
					}
					if (!TraderTrade.ChangeStock(merchantZdo, buy.Key, -sets * ware.Set))
					{
						missed.Add("buying " + sets + " sets of " + buy.Key + ", as the trader had too few");
						continue;
					}
					if (sets < buy.Value)
					{
						missed.Add((buy.Value - sets) + " of the " + buy.Value + " sets of " + buy.Key + ((afford < buy.Value) ? ", short of coins" : ", short of room to carry them"));
					}
					purse -= sets * ware.Price;
					int carried = Carry(template, sets * ware.Set, CarryLoot);
					boughtParts.Add(carried + " " + buy.Key + " for " + (sets * ware.Price));
					bought += carried;
					trinkets = (trinkets || buy.Key == VikingGear.CircletPrefab || buy.Key == VikingUpgrades.BeltPrefab);
					TestLog.Count("Bought from traders", TestLog.ItemName(template), carried);
					FoodLedger.In(village, "bought from traders", template, carried);
					GoldLedger.Out(village, "bought from traders", TestLog.ItemName(template), sets * ware.Price);
				}
			}
			int dropped = 0;
			if (purse > 0 && coin != null)
			{
				int kept = Carry(coin, purse, CarryLoot);
				if (kept < purse)
				{
					dropped = purse - kept;
					ItemDrop.DropItem(coin.Clone(), dropped, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
				}
			}
			FinishTrade();
			if (trinkets)
			{
				HandOutBought();
			}
			if (bought > 0)
			{
				ForgetGoalStep(village);
			}
			ShowTradeEffects(merchant, sold > 0, bought > 0);
			string extra = ((missed.Count > 0) ? "; missed " + string.Join(", ", missed) : "") + ((dropped > 0) ? "; " + dropped + " coins dropped at the trader with no room to carry them" : "");
			Plugin.Log.LogInfo(LogName() + " traded with the trader at " + VillageNames.Get(village) + " - sold " + sold + " for " + earned + " coins" + ((soldParts.Count > 0) ? " (" + string.Join(", ", soldParts) + ")" : "") + ", bought " + bought + ((boughtParts.Count > 0) ? " (" + string.Join(", ", boughtParts) + ")" : "") + " with " + coinsBrought + " coins brought along, taking " + (purse - dropped) + " coins home" + extra);
			TestLog.Count("Trades with traders", (sold > 0 || bought > 0) ? "traded" : "came to nothing");
		}

		/// <summary>
		/// Plays the game's buy or sell sound at the merchant for a trade, when a player is near, and has one of the game's
		/// Dvergr gesture for it
		/// </summary>
		/// <param name="merchant">The merchant</param>
		/// <param name="sold">Whether the village sold anything</param>
		/// <param name="bought">Whether the village bought anything</param>
		private void ShowTradeEffects(IWares merchant, bool sold, bool bought)
		{
			if (!sold && !bought)
			{
				return;
			}
			if (StoreGui.instance != null && Player.GetClosestPlayer(transform.position, VikingSpeech.TalkCull) != null)
			{
				(bought ? StoreGui.instance.m_buyEffects : StoreGui.instance.m_sellEffects).Create(merchant.WaresBody().transform.position, Quaternion.identity);
			}
		}

		/// <summary>
		/// Puts back as loot whatever the viking still carries for a trade, so it's put away
		/// </summary>
		private void FinishTrade()
		{
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryTrade))
				{
					item.m_customData[VikingItems.CarryKey] = CarryLoot;
				}
			}
		}

		/// <summary>
		/// Writes to the log that the viking gave up on a trip to trade with the trader, and why, and counts it by why
		/// </summary>
		/// <param name="why">Why it ended, like "the trader stopped trading", the same each time for the totals</param>
		/// <param name="detail">More on it for the log, like where they were, or ""</param>
		private void LogTripDropped(string why, string detail)
		{
			Plugin.Log.LogInfo(LogName() + " gave up on a trip to trade with the trader at " + VillageNames.Get(village) + " - " + why + detail);
			TestLog.Count("Trades with traders given up", why);
		}

		/// <summary>
		/// Writes to the log that the viking couldn't fetch something to take to the trader, and why, going on to the next
		/// </summary>
		/// <param name="fetch">What it was to fetch</param>
		/// <param name="why">Why it couldn't</param>
		private void LogFetchMissed(Fetch fetch, string why)
		{
			Plugin.Log.LogInfo(LogName() + " couldn't fetch " + fetch.Count + " " + fetch.Prefab + " to take to the trader at " + VillageNames.Get(village) + " - " + why);
		}

		/// <summary>
		/// A trip to the merchant - fetching what to sell or pay with from the village's chests or its dump pile, walking up
		/// to the merchant and trading (see TradeWith)
		/// </summary>
		private class MerchantTradeJob : Job
		{
			private readonly IWares merchant;
			private readonly List<Fetch> fetches;
			private readonly List<KeyValuePair<string, int>> buys;
			private int next;
			private float actAt = -1f;
			private bool atMerchant;
			private bool started;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="trader">The merchant</param>
			/// <param name="fetched">What it fetches</param>
			/// <param name="bought">What it buys, or null for a trip that only sells</param>
			public MerchantTradeJob(VillageLife owner, IWares trader, List<Fetch> fetched, List<KeyValuePair<string, int>> bought) : base(owner)
			{
				merchant = trader;
				fetches = fetched;
				buys = bought;
			}

			/// <summary>
			/// Fetches each thing in turn, then walks to the merchant and trades - ending without trading once the merchant
			/// stops trading
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has traded, or can't</returns>
			public override bool Tick(float dt)
			{
				if (!Wares.Here(merchant))
				{
					life.LogTripDropped("the trader is gone", "");
					return(true);
				}
				if (!merchant.TradesNow())
				{
					life.LogTripDropped("the trader stopped trading", "");
					return(true);
				}
				if (!merchant.WaresView().IsOwner())
				{
					life.LogTripDropped("another client runs the trader now", "");
					return(true);
				}
				Vector3 at = merchant.WaresBody().transform.position;
				if (!started)
				{
					started = true;
					string fetching = string.Join(", ", fetches.ConvertAll((Fetch fetch) => fetch.Count + " " + fetch.Prefab + ((fetch.Drop != null || fetch.Chest == null) ? " off the dump pile" : "")));
					string buying = ((buys != null) ? string.Join(", ", buys.ConvertAll((KeyValuePair<string, int> buy) => buy.Value + " sets of " + buy.Key)) : "");
					Plugin.Log.LogInfo(life.LogName() + " sets off to trade with the trader at " + VillageNames.Get(life.village) + ", " + Vector3.Distance(life.transform.position, at).ToString("F0") + "m away - fetching " + ((fetching.Length > 0) ? fetching : "nothing") + ((buying.Length > 0) ? ", to buy " + buying : ", to sell"));
				}
				if (next < fetches.Count)
				{
					FetchNext(dt);
					return(false);
				}
				if (!atMerchant)
				{
					if (Vector3.Distance(life.transform.position, at) > TradeReach + 0.5f)
					{
						life.Go(dt, at, TradeReach, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.LogTripDropped("they couldn't find a way to the trader", " at " + Coords.Of(at) + " from " + Coords.Of(life.transform.position));
							return(true);
						}
						return(false);
					}
					atMerchant = true;
					life.ai.StopMoving();
					life.Face(at);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				life.TradeWith(merchant, buys);
				return(true);
			}

			/// <summary>
			/// Walks to the next thing to fetch and takes it - from a chest, reaching in as a player opens it, or off the
			/// ground - moving on to the one after when it's gone or can't be got to
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void FetchNext(float dt)
			{
				Fetch fetch = fetches[next];
				if (fetch.Drop != null || fetch.Chest == null)
				{
					ItemDrop drop = fetch.Drop;
					if (drop == null || drop.m_nview == null || !drop.m_nview.IsValid())
					{
						life.LogFetchMissed(fetch, "it was gone from the dump pile");
						next++;
						return;
					}
					if (Utils.DistanceXZ(life.transform.position, drop.transform.position) > 1.5f)
					{
						life.Go(dt, drop.transform.position, 1f, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.LogFetchMissed(fetch, "they couldn't find a way to it at " + Coords.Of(drop.transform.position));
							next++;
						}
						return;
					}
					int taken = life.Carry(drop.m_itemData, Mathf.Min(fetch.Count, drop.m_itemData.m_stack), CarryTrade);
					if (taken >= drop.m_itemData.m_stack)
					{
						if (!drop.m_nview.IsOwner())
						{
							drop.m_nview.ClaimOwnership();
						}
						drop.m_nview.Destroy();
					}
					else if (taken > 0)
					{
						drop.m_itemData.m_stack -= taken;
						drop.Save();
					}
					next++;
					return;
				}
				if (!life.Usable(fetch.Chest))
				{
					life.LogFetchMissed(fetch, "the chest at " + Coords.Of(fetch.Chest.transform.position) + " couldn't be used");
					next++;
					actAt = -1f;
					return;
				}
				if (actAt < 0f)
				{
					if (!life.AtChest(fetch.Chest))
					{
						life.GoToChest(dt, fetch.Chest);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.LogFetchMissed(fetch, "they couldn't find a way to the chest at " + Coords.Of(fetch.Chest.transform.position));
							next++;
						}
						return;
					}
					life.Face(fetch.Chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					fetch.Chest.m_openEffects.Create(fetch.Chest.transform.position, fetch.Chest.transform.rotation);
					actAt = Time.time + ReachTime;
					return;
				}
				if (Time.time < actAt)
				{
					return;
				}
				life.TakeForTrade(fetch.Chest, fetch.Prefab, fetch.Count);
				actAt = -1f;
				next++;
			}

			/// <summary>
			/// Puts back as loot whatever the viking still carries for the trade
			/// </summary>
			public override void End()
			{
				life.FinishTrade();
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Trade with the trader" + ((buys != null) ? ", buying" : ", selling") + ((next < fetches.Count) ? ", fetching " + (next + 1) + " of " + fetches.Count : ", taking it over"));
			}
		}
	}
}
