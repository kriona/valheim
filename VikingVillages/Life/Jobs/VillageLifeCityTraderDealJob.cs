using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Merchant trading with a wandering trader in their shop (see CityTraderDealJob) - calling the trader over
	/// and settling the deal through the city's chests, the way they strike one with the Dvergr envoy, so the Merchant
	/// never leaves their shop for it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long the Merchant waits for a trader they called over before giving up, in seconds, and how near the
		/// shop's middle they walk back to when they're out of it, in meters
		/// </summary>
		private const float TraderCallTime = 45f;
		private const float ShopReturnReach = 2f;

		/// <summary>
		/// The weight the city's buys from a trader are worked out with, more than any deal comes to, since they go into
		/// the chests rather than being carried - kept well inside what TraderVillage.Shop can divide into whole sets
		/// </summary>
		private const float DealWeightRoom = 1000000f;

		/// <summary>
		/// Finds a deal for a city's Merchant to strike with the trader in their city - when the city has anything to sell
		/// it or anything it needs to buy from it (see CitySales and CityBuys), and it has a Merchant's shop to strike it in
		/// </summary>
		/// <param name="merchant">The trader</param>
		/// <param name="wares">What the trader trades, by prefab</param>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <returns>The job, or null when there's nothing to trade</returns>
		private Job FindCityTraderDeal(IWares merchant, Dictionary<string, TraderTrade.Ware> wares, List<Container> chests)
		{
			if (!IsCityMerchant() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Merchant || !CityShop(village, out VillagePaths.House shop))
			{
				return(null);
			}
			if (CitySales(chests, wares, merchant, out int earned).Count == 0 && CityBuys(chests, wares, merchant, earned).Count == 0)
			{
				return(null);
			}
			return(new CityTraderDealJob(this, merchant, shop));
		}

		/// <summary>
		/// Lists what the city sells the trader - its treasure but what its treasury keeps, its idols and surtling
		/// cores, its boss items (see BossItems.Sells), its excess, its fine wood and core wood past half their chests, the
		/// trophies it has no use for, its barley and onions past half their chests, and its meals past half
		/// theirs while it has food enough (see CityTraderDeal), a harbor's spare finds, sap, meat and fish (see
		/// HarborSales), an Ashlands city's spare asksvin hides (see AshlandsSupplies.HidesToSell) and a Deep North city's
		/// spare moose and seal hides and sinew (see DeepNorthSupplies.Sells) - never gear, a circlet or belt, or coins (see
		/// KeepsAlways), and no more of each than the trader still buys this visit (see VisitTake)
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="wares">What the trader trades, by prefab</param>
		/// <param name="merchant">The trader</param>
		/// <param name="earned">Set to the coins it all brings in</param>
		/// <returns>How many of each it sells, by prefab</returns>
		private List<KeyValuePair<string, int>> CitySales(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, IWares merchant, out int earned)
		{
			Dictionary<string, int> visitBought = TraderTrade.VisitBoughtOf(merchant.WaresView().GetZDO());
			List<KeyValuePair<string, int>> sales = new List<KeyValuePair<string, int>>();
			earned = 0;
			Dictionary<string, int> held = HeldWares(chests, wares);
			HashSet<string> foods = new HashSet<string>();
			// What's sold past half of what its chests keep
			HashSet<string> halved = new HashSet<string>();
			bool harbor = (CityKind.BaseOf(village.Zdo) == CityKind.Mistlands);
			bool ashlands = (CityKind.BaseOf(village.Zdo) == CityKind.Ashlands);
			bool deepNorth = (CityKind.BaseOf(village.Zdo) == CityKind.DeepNorth);
			bool rawFood = false;
			foreach (string prefab in held.Keys)
			{
				if (harbor && HarborSales.Stock(prefab))
				{
					rawFood |= HarborSales.IsRawFood(prefab);
				}
				else if (CityTraderDeal.FoodStock(prefab))
				{
					foods.Add(prefab);
					halved.Add(prefab);
				}
				else if (CityTraderDeal.WoodStock(prefab))
				{
					halved.Add(prefab);
				}
			}
			Dictionary<string, int> capacity = ((halved.Count > 0) ? KeptCapacity(chests, halved) : null);
			bool foodLow = ((foods.Count > 0 || rawFood) && CityFood.Of(village) != CityFood.Level.Enough);
			int woodKept = CityNeeds.KeptLimit(chests, CityNeeds.Wood);
			Dictionary<string, int> aside = ((harbor || ashlands || deepNorth) ? GoalSetAside(village) : new Dictionary<string, int>());
			// Worked out once the chests turn out to hold a trophy the trader buys
			Dictionary<string, int> trophyNeeds = null;
			foreach (KeyValuePair<string, int> pair in held)
			{
				TraderTrade.Ware ware = wares[pair.Key];
				int count;
				if (TraderStock.Treasure.ContainsKey(pair.Key))
				{
					count = CityTreasury.ToSell(pair.Key, pair.Value);
				}
				else if (CityTraderDeal.LootStock(pair.Key))
				{
					count = CityTraderDeal.LootSale(pair.Key, pair.Value, ware.Item.m_shared.m_maxStackSize);
				}
				else if (KeepsAlways(ware))
				{
					continue;
				}
				else if (BossItems.Sells(pair.Key))
				{
					count = BossItems.Sale(pair.Key, pair.Value, ResourceBookGame.Get());
				}
				else if (harbor && HarborSales.Stock(pair.Key))
				{
					count = HarborSales.Sale(pair.Key, pair.Value, CountOf(aside, pair.Key), ware.Item.m_shared.m_maxStackSize, foodLow);
				}
				else if ((ashlands && pair.Key == AshlandsSupplies.AsksvinHide) || (deepNorth && DeepNorthSupplies.Sells(pair.Key)))
				{
					count = AshlandsSupplies.HidesToSell(pair.Value, CountOf(aside, pair.Key));
				}
				else if (foods.Contains(pair.Key))
				{
					count = CityTraderDeal.FoodSale(pair.Key, pair.Value, (capacity.TryGetValue(pair.Key, out int keeps) ? keeps : 0), FieldHeld(village, pair.Key), foodLow);
				}
				else if (halved.Contains(pair.Key))
				{
					count = CityTraderDeal.WoodSale(pair.Key, pair.Value, (capacity.TryGetValue(pair.Key, out int keeps) ? keeps : 0), ware.Item.m_shared.m_maxStackSize);
				}
				else if (IsTrophy(ware.Item))
				{
					trophyNeeds = (trophyNeeds ?? TrophyNeeds(village));
					int needed = CountOf(trophyNeeds, pair.Key);
					count = CityTraderDeal.TrophySale(pair.Key, pair.Value, (harbor ? HarborSales.TrophiesKept(pair.Key, needed, CountOf(aside, pair.Key)) : needed));
				}
				else
				{
					count = CityExcess.Excess(pair.Key, pair.Value, ware.Item.m_shared.m_maxStackSize, woodKept);
				}
				count = VisitTake(ware, count, visitBought);
				if (count > 0)
				{
					sales.Add(new KeyValuePair<string, int>(pair.Key, count));
					earned += TraderAmounts.SalePay(ware.Set, ware.Price, count);
				}
			}
			return(sales);
		}

		/// <summary>
		/// Works out the most of each trophy any one thing the city makes takes - a piece of gear its Vikings craft or
		/// upgrade to any quality (see CraftedGearKind), leaving out what they never fight with, like staffs that need eitr
		/// and thrown bombs, or a building piece they build back
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many of each, by prefab, leaving out those nothing takes</returns>
		private static Dictionary<string, int> TrophyNeeds(Village village)
		{
			Dictionary<string, int> needs = new Dictionary<string, int>();
			if (ObjectDB.instance == null)
			{
				return(needs);
			}
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (!Crafts(recipe))
				{
					continue;
				}
				foreach (Piece.Requirement requirement in recipe.m_resources)
				{
					if (requirement == null || requirement.m_resItem == null || !IsTrophy(requirement.m_resItem.m_itemData))
					{
						continue;
					}
					ItemDrop.ItemData item = ItemOf(recipe.m_item);
					if (item == null || CraftedGearKind(item) == null || item.m_shared.m_maxStackSize > 1 || (item.m_shared.m_attack != null && item.m_shared.m_attack.m_attackEitr > 0f))
					{
						break;
					}
					for (int quality = 1; quality <= Mathf.Max(1, item.m_shared.m_maxQuality); quality++)
					{
						RaiseNeed(needs, requirement.m_resItem.gameObject.name, CraftAmount(requirement, quality));
					}
				}
			}
			HashSet<int> pieces = new HashSet<int>();
			foreach (PieceRecord record in VillageRecords.All(village))
			{
				if (!pieces.Add(record.Kind))
				{
					continue;
				}
				foreach (KeyValuePair<string, int> cost in PieceCosts.OthersOf(record.Prefab, record.Skin))
				{
					ItemDrop.ItemData item = ItemOf(cost.Key);
					if (item != null && IsTrophy(item))
					{
						RaiseNeed(needs, cost.Key, cost.Value);
					}
				}
			}
			return(needs);
		}

		/// <summary>
		/// Checks whether an item is a trophy
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsTrophy(ItemDrop.ItemData item)
		{
			return(item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy);
		}

		/// <summary>
		/// Raises how many of an item are needed at once to a number, when it's more than what's noted
		/// </summary>
		/// <param name="needs">How many of each item are needed, by prefab</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many one thing takes</param>
		private static void RaiseNeed(Dictionary<string, int> needs, string prefab, int count)
		{
			if (count > (needs.TryGetValue(prefab, out int most) ? most : 0))
			{
				needs[prefab] = count;
			}
		}

		/// <summary>
		/// Works out what the city buys from the trader (see CityTradeWants) - as many sets as its coins and those its
		/// sales bring in pay for and the trader has, whatever they weigh (see DealWeightRoom), leaving the coins it keeps
		/// back for food (see CityBuying.CoinReserve) and for spice (see CitySpice.CoinReserve)
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="wares">What the trader trades, by prefab</param>
		/// <param name="merchant">The trader</param>
		/// <param name="earned">The coins its sales bring in on top of those it has</param>
		/// <returns>How many sets of each it buys, by prefab</returns>
		private List<KeyValuePair<string, int>> CityBuys(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, IWares merchant, int earned)
		{
			Dictionary<string, int> stock = TraderTrade.StockOf(merchant.WaresView().GetZDO());
			return(TraderVillage.Shop(CityTradeWants(chests, wares, stock), CitySpice.PastReserve(PurseCoins(chests) + earned), DealWeightRoom, CityBuying.CoinReserve));
		}

		/// <summary>
		/// Settles the city's deal with the trader, on this client, which runs the trader too - taking what it sells out of
		/// the city's chests and putting the coins it brings in them, then paying for what it buys from the coins that
		/// didn't fit and those in the chests and putting it in the chests that keep it. What's bought and doesn't fit in
		/// the chests the Merchant carries off to put away (see KeepTraded), and so do the coins left over for a coin chest
		/// someone has open, while those with no room in any are gone (see KeepCoins)
		/// </summary>
		/// <param name="merchant">The trader</param>
		/// <returns>True when anything was traded</returns>
		private bool SettleCityDeal(IWares merchant)
		{
			ZDO traderZdo = merchant.WaresView().GetZDO();
			Dictionary<string, TraderTrade.Ware> wares = new Dictionary<string, TraderTrade.Ware>();
			foreach (TraderTrade.Ware ware in TraderTrade.WaresOf(traderZdo))
			{
				wares[ware.Prefab] = ware;
			}
			List<Container> chests = UsableChests();
			int earned = 0;
			int sold = 0;
			List<string> soldParts = new List<string>();
			List<string> boughtParts = new List<string>();
			List<string> missed = new List<string>();
			int carriedOff = 0;
			foreach (KeyValuePair<string, int> sale in CitySales(chests, wares, merchant, out int _))
			{
				TraderTrade.Ware ware = wares[sale.Key];
				if (!TakeFromChests(chests, sale.Key, sale.Value))
				{
					missed.Add("selling " + sale.Value + " " + sale.Key + ", which the chests no longer held");
					continue;
				}
				TraderTrade.ChangeStock(traderZdo, sale.Key, sale.Value);
				TraderTrade.AddVisitBought(traderZdo, sale.Key, sale.Value);
				int price = TraderAmounts.SalePay(ware.Set, ware.Price, sale.Value);
				earned += price;
				sold += sale.Value;
				TestLog.Count("Sold to traders", TestLog.ItemName(ware.Item), sale.Value);
				FoodLedger.Out(village, "sold to traders", ware.Item, sale.Value);
				GoldLedger.In(village, "sold to traders", TestLog.ItemName(ware.Item), price);
				soldParts.Add(sale.Value + " " + sale.Key + " for " + price);
			}
			// The coins that don't fit in the chests pay for what the city buys before any others
			int loose = earned - PutInCity(chests, TraderTrade.CoinPrefab, StoresCoins(village, earned));
			int paid = 0;
			int bought = 0;
			foreach (KeyValuePair<string, int> buy in CityBuys(chests, wares, merchant, loose))
			{
				TraderTrade.Ware ware = wares[buy.Key];
				ItemDrop.ItemData template = ItemOf(buy.Key);
				int count = buy.Value * ware.Set;
				int price = buy.Value * ware.Price;
				if (template == null)
				{
					missed.Add("buying " + count + " " + buy.Key + ", which the game has no item for");
					continue;
				}
				if (!TraderTrade.ChangeStock(traderZdo, buy.Key, -count))
				{
					missed.Add("buying " + count + " " + buy.Key + ", as the trader had too few");
					continue;
				}
				int fromLoose = Mathf.Min(loose, price);
				if (!TakeCoins(chests, price - fromLoose))
				{
					TraderTrade.ChangeStock(traderZdo, buy.Key, count);
					missed.Add("buying " + count + " " + buy.Key + " for " + price + ", as the city was short of coins");
					continue;
				}
				loose -= fromLoose;
				int left = count - PutInCity(chests, buy.Key, count);
				KeepTraded(template, left);
				carriedOff += left;
				paid += price;
				bought += count;
				boughtParts.Add(count + " " + buy.Key + " for " + price);
				TestLog.Count("Bought from traders", TestLog.ItemName(template), count);
				FoodLedger.In(village, "bought from traders", template, count);
				GoldLedger.Out(village, "bought from traders", TestLog.ItemName(template), price);
			}
			if (bought > 0)
			{
				ForgetGoalStep(village);
			}
			int coinsLost = KeepCoins(loose, "sold to traders");
			int coinsCarried = loose - coinsLost;
			ShowTradeEffects(merchant, sold > 0, bought > 0);
			string extra = ((coinsCarried > 0) ? "; " + coinsCarried + " coins didn't go in the chests, carried off to put away" : "") + ((coinsLost > 0) ? "; " + coinsLost + " coins the chests have no room for are gone" : "") + ((carriedOff > 0) ? "; " + carriedOff + " of what was bought didn't fit in the chests, carried off to put away" : "") + ((missed.Count > 0) ? "; missed " + string.Join(", ", missed) : "");
			Plugin.Log.LogInfo("City: " + LogName() + " struck a deal with the trader in their shop at " + VillageNames.Get(village) + " - sold " + sold + " for " + earned + " coins" + ((soldParts.Count > 0) ? " (" + string.Join(", ", soldParts) + ")" : "") + ", bought " + bought + " for " + paid + " coins" + ((boughtParts.Count > 0) ? " (" + string.Join(", ", boughtParts) + ")" : "") + extra + ", leaving the city " + PurseCoins(chests) + " coins, keeping " + CityBuying.CoinReserve + " back for food and " + CitySpice.CoinReserve + " for spice");
			TestLog.Count("City", (sold > 0 || bought > 0) ? "Merchant struck a deal with the trader" : "Merchant's deal with the trader came to nothing");
			return(sold > 0 || bought > 0);
		}

		/// <summary>
		/// Describes the deal the Merchant would strike with the trader now, for the log as they call the trader over -
		/// what the city would sell and buy, and the coins it has and keeps back for food and spice
		/// </summary>
		/// <param name="merchant">The trader</param>
		/// <returns>Like "selling 5 Ruby for 100 coins, buying 2 sets of Bread, with 900 coins, keeping 500 back for food
		/// and 480 for spice"</returns>
		private string DescribeDealPlan(IWares merchant)
		{
			Dictionary<string, TraderTrade.Ware> wares = new Dictionary<string, TraderTrade.Ware>();
			foreach (TraderTrade.Ware ware in TraderTrade.WaresOf(merchant.WaresView().GetZDO()))
			{
				wares[ware.Prefab] = ware;
			}
			List<Container> chests = UsableChests();
			List<KeyValuePair<string, int>> sales = CitySales(chests, wares, merchant, out int earned);
			List<KeyValuePair<string, int>> buys = CityBuys(chests, wares, merchant, earned);
			string selling = ((sales.Count > 0) ? "selling " + string.Join(", ", sales.ConvertAll((KeyValuePair<string, int> sale) => sale.Value + " " + sale.Key)) + " for " + earned + " coins" : "selling nothing");
			string buying = ((buys.Count > 0) ? "buying " + string.Join(", ", buys.ConvertAll((KeyValuePair<string, int> buy) => buy.Value + " sets of " + buy.Key)) : "buying nothing");
			return(selling + ", " + buying + ", with " + PurseCoins(chests) + " coins, keeping " + CityBuying.CoinReserve + " back for food and " + CitySpice.CoinReserve + " for spice");
		}

		/// <summary>
		/// Writes to the log that the Merchant's deal with the trader ended without one being struck, and why, and counts
		/// it by why
		/// </summary>
		/// <param name="why">Why it ended, like "the trader stopped trading", the same each time for the totals</param>
		/// <param name="detail">More on it for the log, like where they were, or ""</param>
		private void LogDealDropped(string why, string detail)
		{
			Plugin.Log.LogInfo("City: " + LogName() + " gave up on a deal with the trader at " + VillageNames.Get(village) + " - " + why + detail);
			TestLog.Count("City", "Merchant gave up on a deal with the trader: " + why);
		}

		/// <summary>
		/// A city's Merchant striking a deal with a wandering trader in their shop - walking back into the shop when
		/// they're out of it, calling the trader over (see CityTraderCall), waiting for them to come, settling the deal
		/// through the city's chests (see SettleCityDeal) and shaking the trader's hand on it (see ShakeHandsWith)
		/// </summary>
		private class CityTraderDealJob : Job
		{
			private readonly IWares merchant;
			private readonly VillagePaths.House shop;
			private bool called;
			private float giveUpAt;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The Merchant's life</param>
			/// <param name="trader">The trader</param>
			/// <param name="house">The Merchant's shop</param>
			public CityTraderDealJob(VillageLife owner, IWares trader, VillagePaths.House house) : base(owner)
			{
				merchant = trader;
				shop = house;
			}

			/// <summary>
			/// Walks into the shop, calls the trader over and waits for them, then settles the deal - ending without one
			/// once the trader stops trading, or doesn't come in TraderCallTime
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the deal is settled, or can't be</returns>
			public override bool Tick(float dt)
			{
				if (!Wares.Here(merchant))
				{
					life.LogDealDropped("the trader is gone", "");
					return(true);
				}
				if (!merchant.TradesNow())
				{
					life.LogDealDropped("the trader stopped trading", "");
					return(true);
				}
				if (!merchant.WaresView().IsOwner())
				{
					life.LogDealDropped("another client runs the trader now", "");
					return(true);
				}
				if (!called)
				{
					if (!Village.InHouse(shop, life.transform.position, -1f))
					{
						life.Go(dt, shop.Center, ShopReturnReach, false);
						if (life.moveFailed)
						{
							life.moveFailed = false;
							life.LogDealDropped("they couldn't find a way back into their shop", " from " + Coords.Of(life.transform.position));
							return(true);
						}
						return(false);
					}
					life.ai.StopMoving();
					CityTraderCall.Call(merchant.WaresView().GetZDO(), life.nview.GetZDO().m_uid, TraderCallTime);
					merchant.Called();
					called = true;
					giveUpAt = Time.time + TraderCallTime;
					Plugin.Log.LogInfo("City: " + life.LogName() + " calls the trader over to their shop at " + VillageNames.Get(life.village) + ", " + Vector3.Distance(life.transform.position, merchant.WaresBody().transform.position).ToString("F0") + "m away - " + life.DescribeDealPlan(merchant));
					return(false);
				}
				Vector3 at = merchant.WaresBody().transform.position;
				life.ai.StopMoving();
				life.Face(at);
				if (actAt < 0f)
				{
					if (Vector3.Distance(life.transform.position, at) > CityTraderCall.Reach)
					{
						if (Time.time >= giveUpAt)
						{
							life.LogDealDropped("the trader didn't come when called", " within " + TraderCallTime.ToString("F0") + " seconds, still " + Vector3.Distance(life.transform.position, at).ToString("F1") + "m away at " + Coords.Of(at));
							return(true);
						}
						return(false);
					}
					Plugin.Log.LogInfo("City: the trader came over to " + life.LogName() + " in " + (TraderCallTime - (giveUpAt - Time.time)).ToString("F0") + " seconds");
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				if (life.SettleCityDeal(merchant))
				{
					Character trader = merchant.WaresBody();
					life.Later(0f, () => life.ShakeHandsWith(trader, "after trading with the wandering trader"));
				}
				return(true);
			}

			/// <summary>
			/// Ends the trader's call, so it goes back to its spot in the shop
			/// </summary>
			public override void End()
			{
				ZNetView view = merchant.WaresView();
				if (called && view != null && view.IsValid() && view.IsOwner())
				{
					CityTraderCall.End(view.GetZDO());
					merchant.Called();
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				if (!called)
				{
					return("Trade with the trader, going back into the shop");
				}
				return("Trade with the trader, " + ((actAt < 0f) ? "waiting for them to come over" : "striking the deal"));
			}
		}
	}
}
