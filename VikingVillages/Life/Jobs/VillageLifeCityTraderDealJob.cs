using System.Collections.Generic;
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
			if (!IsCityMerchant() || !CityShop(village, out VillagePaths.House shop))
			{
				return(null);
			}
			if (CitySales(chests, wares, out int earned).Count == 0 && CityBuys(chests, wares, merchant, earned).Count == 0)
			{
				return(null);
			}
			return(new CityTraderDealJob(this, merchant, shop));
		}

		/// <summary>
		/// Lists what the city sells the trader - its treasure but what its treasury keeps, and its excess, in whole sets
		/// (see CityTraderDeal) - never gear, a circlet or belt, or coins (see KeepsAlways)
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="wares">What the trader trades, by prefab</param>
		/// <param name="earned">Set to the coins it all brings in</param>
		/// <returns>How many of each it sells, by prefab</returns>
		private static List<KeyValuePair<string, int>> CitySales(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, out int earned)
		{
			List<KeyValuePair<string, int>> sales = new List<KeyValuePair<string, int>>();
			earned = 0;
			foreach (KeyValuePair<string, int> pair in HeldWares(chests, wares))
			{
				TraderTrade.Ware ware = wares[pair.Key];
				int count;
				if (TraderStock.Treasure.ContainsKey(pair.Key))
				{
					count = CityTraderDeal.TreasureSale(pair.Key, pair.Value, ware.Set);
				}
				else if (KeepsAlways(ware))
				{
					continue;
				}
				else
				{
					count = CityTraderDeal.ExcessSale(pair.Key, pair.Value, ware.Item.m_shared.m_maxStackSize, ware.Set);
				}
				if (count > 0)
				{
					sales.Add(new KeyValuePair<string, int>(pair.Key, count));
					earned += count / Mathf.Max(1, ware.Set) * ware.Price;
				}
			}
			return(sales);
		}

		/// <summary>
		/// Works out what the city buys from the trader (see CityTradeWants) - as many sets as its coins and those its
		/// sales bring in pay for and the trader has, whatever they weigh (see DealWeightRoom)
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="wares">What the trader trades, by prefab</param>
		/// <param name="merchant">The trader</param>
		/// <param name="earned">The coins its sales bring in on top of those it has</param>
		/// <returns>How many sets of each it buys, by prefab</returns>
		private List<KeyValuePair<string, int>> CityBuys(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares, IWares merchant, int earned)
		{
			Dictionary<string, int> stock = TraderTrade.StockOf(merchant.WaresView().GetZDO());
			return(TraderVillage.Shop(CityTradeWants(chests, wares, stock), PurseCoins(chests) + earned, DealWeightRoom));
		}

		/// <summary>
		/// Settles the city's deal with the trader, on this client, which runs the trader too - taking what it sells out of
		/// the city's chests and putting the coins it brings in them, then paying for what it buys from the coins the
		/// Merchant carries and those in the chests and putting it in the chests that keep it. What doesn't fit in the
		/// chests the Merchant carries off to put away (see KeepTraded)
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
			foreach (KeyValuePair<string, int> sale in CitySales(chests, wares, out int _))
			{
				TraderTrade.Ware ware = wares[sale.Key];
				if (!TakeFromChests(chests, sale.Key, sale.Value))
				{
					continue;
				}
				TraderTrade.ChangeStock(traderZdo, sale.Key, sale.Value);
				int price = sale.Value / Mathf.Max(1, ware.Set) * ware.Price;
				earned += price;
				sold += sale.Value;
				TestLog.Count("Sold to traders", TestLog.ItemName(ware.Item), sale.Value);
				FoodLedger.Out(village, "sold to traders", ware.Item, sale.Value);
				GoldLedger.In(village, "sold to traders", TestLog.ItemName(ware.Item), price);
			}
			if (earned > 0)
			{
				KeepCoins(earned - PutInCity(chests, TraderTrade.CoinPrefab, earned));
			}
			int paid = 0;
			int bought = 0;
			foreach (KeyValuePair<string, int> buy in CityBuys(chests, wares, merchant, 0))
			{
				TraderTrade.Ware ware = wares[buy.Key];
				ItemDrop.ItemData template = ItemOf(buy.Key);
				int count = buy.Value * ware.Set;
				int price = buy.Value * ware.Price;
				if (template == null || !TraderTrade.ChangeStock(traderZdo, buy.Key, -count))
				{
					continue;
				}
				if (!TakeCoins(chests, price))
				{
					TraderTrade.ChangeStock(traderZdo, buy.Key, count);
					continue;
				}
				KeepTraded(template, count - PutInCity(chests, buy.Key, count));
				paid += price;
				bought += count;
				TestLog.Count("Bought from traders", TestLog.ItemName(template), count);
				FoodLedger.In(village, "bought from traders", template, count);
				GoldLedger.Out(village, "bought from traders", TestLog.ItemName(template), price);
			}
			if (bought > 0)
			{
				ForgetGoalStep(village);
			}
			ShowTradeEffects(merchant, sold > 0, bought > 0);
			Plugin.Log.LogInfo("City: " + LogName() + " struck a deal with the trader in their shop at " + VillageNames.Get(village) + " - sold " + sold + " for " + earned + " coins, bought " + bought + " for " + paid + " coins");
			return(sold > 0 || bought > 0);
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
				if (!Wares.Here(merchant) || !merchant.TradesNow() || !merchant.WaresView().IsOwner())
				{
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
							return(true);
						}
						return(false);
					}
					life.ai.StopMoving();
					CityTraderCall.Call(merchant.WaresView().GetZDO(), life.nview.GetZDO().m_uid, TraderCallTime);
					merchant.Called();
					called = true;
					giveUpAt = Time.time + TraderCallTime;
					return(false);
				}
				Vector3 at = merchant.WaresBody().transform.position;
				life.ai.StopMoving();
				life.Face(at);
				if (actAt < 0f)
				{
					if (Vector3.Distance(life.transform.position, at) > TradeReach + 0.5f)
					{
						return(Time.time >= giveUpAt);
					}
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
