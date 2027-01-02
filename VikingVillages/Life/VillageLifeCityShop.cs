using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A player trading with a city's Merchant in their shop (see TraderWindow) - what the Merchant sells, the city's
	/// excess, and what they buy, what the city needs, as far as its coins go - and the trades themselves, done on the
	/// Merchant's owner, which runs the city's chests
	/// </summary>
	/// <remarks>
	/// The shop trades any number of an item, not only whole sets, at a wandering merchant's prices (see TraderAmounts).
	/// What the player buys is taken from the city's chests at once, and the Merchant carries the coins they pay as loot,
	/// which they put away in a chest like any other - those the coin chests have no room for are gone, so a full treasury
	/// never stops a sale (see KeepCoins). What the player sells they carry and put away the same way, paying
	/// with the coins they carry first and then those in the chests. The player pays or hands over their side first, and
	/// gets it back when the Merchant turns the trade down (see TraderWindow.ShopTraded). While the shop's window is open,
	/// the player can buy back what they sold and sell back what they bought, for the coins it went for (see
	/// ShopReturns), which the Merchant's owner keeps track of until the window closes
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// The RPCs a player asks a city's Merchant's owner what their shop offers by, and is answered by, buys, sells,
		/// buys back and sells back by, is told whether a trade went through by, tells it the shop's window closed by, and
		/// pays it for a map by
		/// </summary>
		private const string ShopAskRpc = "vv_CityShopAsk";
		private const string ShopOfferRpc = "vv_CityShopOffer";
		private const string ShopBuyRpc = "vv_CityShopBuy";
		private const string ShopSellRpc = "vv_CityShopSell";
		private const string ShopBuyBackRpc = "vv_CityShopBuyBack";
		private const string ShopSellBackRpc = "vv_CityShopSellBack";
		private const string ShopDoneRpc = "vv_CityShopDone";
		private const string ShopClosedRpc = "vv_CityShopClosed";
		private const string ShopMapRpc = "vv_CityShopMap";

		/// <summary>
		/// What each player with the shop's window open sold it and bought from it, by their client, on the Merchant's
		/// owner - and how long after a player was last heard from with it open their trades are forgotten, in seconds,
		/// for a window that closed without saying so
		/// </summary>
		private readonly Dictionary<long, ShopReturns> shopSales = new Dictionary<long, ShopReturns>();
		private readonly Dictionary<long, ShopReturns> shopBuys = new Dictionary<long, ShopReturns>();
		private const float ShopSalesKeep = 30f;

		/// <summary>
		/// Registers the RPCs of a city's Merchant's shop
		/// </summary>
		private void RegisterShopRpcs()
		{
			nview.Register<ZDOID, bool>(ShopAskRpc, RPC_ShopAsk);
			nview.Register<bool, string>(ShopOfferRpc, RPC_ShopOffer);
			nview.Register<int, string, int, int>(ShopBuyRpc, RPC_ShopBuy);
			nview.Register<int, string, int, int>(ShopSellRpc, RPC_ShopSell);
			nview.Register<int, string, int, int>(ShopBuyBackRpc, RPC_ShopBuyBack);
			nview.Register<int, string, int, int>(ShopSellBackRpc, RPC_ShopSellBack);
			nview.Register<int, bool, string>(ShopDoneRpc, RPC_ShopDone);
			nview.Register(ShopClosedRpc, RPC_ShopClosed);
			nview.Register<string, string>(ShopMapRpc, RPC_ShopMap);
		}

		/// <summary>
		/// Checks whether the viking is a city's Merchant, whose shop a player trades with, on any client
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsCityMerchant()
		{
			ZDO zdo = ((nview != null && nview.IsValid()) ? nview.GetZDO() : null);
			return(CityFolk.IsTownsfolk(zdo) && CityProfessions.OwnOf(zdo) == CityProfessions.Profession.Merchant);
		}

		/// <summary>
		/// Asks the Merchant's owner what their shop offers the local player - opening it, which they answer with a word,
		/// or only for the open shop to be brought up to date
		/// </summary>
		/// <param name="refresh">Whether the shop is open already, so the Merchant says nothing</param>
		public void AskShop(bool refresh)
		{
			Player player = Player.m_localPlayer;
			if (player != null && nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopAskRpc, player.GetZDOID(), refresh);
			}
		}

		/// <summary>
		/// Asks the Merchant's owner to sell the local player a number of an item from the shop, which they've paid for,
		/// answered by TraderWindow.ShopTraded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid</param>
		public void AskShopBuy(int request, string prefab, int count, int paid)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopBuyRpc, request, prefab, count, paid);
			}
		}

		/// <summary>
		/// Pays the Merchant's owner for a map the local player bought from the shop, so its coins go into the city's
		/// chests - the map's own price, which the owner looks up from the maps the shop sells (see RPC_ShopMap)
		/// </summary>
		/// <param name="mapId">The map's ID (see TraderMaps.Offer)</param>
		/// <param name="title">What the map is called, for the log</param>
		public void PayShopMap(string mapId, string title)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopMapRpc, mapId, title);
			}
		}

		/// <summary>
		/// Asks the Merchant's owner to buy a number of an item from the local player, which they've handed over,
		/// answered by TraderWindow.ShopTraded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What it pays them</param>
		public void AskShopSell(int request, string prefab, int count, int paid)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopSellRpc, request, prefab, count, paid);
			}
		}

		/// <summary>
		/// Asks the Merchant's owner to sell the local player back a number of an item they sold the shop with its window
		/// open, which they've paid for, answered by TraderWindow.ShopTraded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid - their share of what the sales paid them (see ShopReturns.Cost)</param>
		public void AskShopBuyBack(int request, string prefab, int count, int paid)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopBuyBackRpc, request, prefab, count, paid);
			}
		}

		/// <summary>
		/// Asks the Merchant's owner to take back a number of an item the local player bought from the shop with its
		/// window open, which they've handed over, answered by TraderWindow.ShopTraded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="refund">What it pays them - their share of what the buys cost them (see ShopReturns.Refund)</param>
		public void AskShopSellBack(int request, string prefab, int count, int refund)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopSellBackRpc, request, prefab, count, refund);
			}
		}

		/// <summary>
		/// Tells the Merchant's owner the local player closed the shop's window, so what they traded can't be traded back
		/// </summary>
		public void TellShopClosed()
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(ShopClosedRpc);
			}
		}

		/// <summary>
		/// Answers a player asking what the shop offers, on the Merchant's owner - turning them down, saying why, when they
		/// can't trade now (see TradeBlocked), and otherwise greeting a stranger or saying a word as the shop opens, and
		/// facing them. The shop opens even with nothing to trade, for its maps
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="refresh">Whether the shop is open already</param>
		private void RPC_ShopAsk(long sender, ZDOID playerId, bool refresh)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			// What they say is picked for them, so an NPC viking only says what NPC vikings say (see VikingSpeech.Says)
			Character speaker = VikingSpeech.Speaker;
			VikingSpeech.Speaker = humanoid;
			try
			{
				Player player = TradingPlayer(playerId);
				if (!CanTradeWith(player) || TradeBlocked(!refresh))
				{
					nview.InvokeRPC(sender, ShopOfferRpc, refresh, "");
					return;
				}
				if (!refresh && !GreetIfStranger(player))
				{
					SayToTrader(player, VillageTradeSpeech.Open());
				}
				HoldFor(player);
				nview.InvokeRPC(sender, ShopOfferRpc, refresh, ShopOffer().Write());
			}
			finally
			{
				VikingSpeech.Speaker = speaker;
			}
		}

		/// <summary>
		/// Takes the owner's answer to what the shop offers, on the player's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="refresh">Whether it was only asked to bring the shop up to date</param>
		/// <param name="offer">What it offers, written by VillageTradeOffer.Write, or "" when the Merchant turned the
		/// player down</param>
		private void RPC_ShopOffer(long sender, bool refresh, string offer)
		{
			TraderWindow.ShopOffered(this, refresh, offer);
		}

		/// <summary>
		/// Sells a player a number of an item from the shop, which they've paid for, on the Merchant's owner, answering
		/// with whether it went through and what the shop offers now - noting the buy, so they can sell it back while the
		/// shop's window is open
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid</param>
		private void RPC_ShopBuy(long sender, int request, string prefab, int count, int paid)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			string why = ShopCanTrade(count);
			if (why == null)
			{
				VillageTradeOffer.Line line = VillageTradeOffer.Find(ShopOffer().Sells, prefab);
				if (line == null)
				{
					why = "the shop doesn't sell it now";
				}
				else if (count > line.Total)
				{
					why = "the shop has only " + line.Total;
				}
				else if (paid != TraderAmounts.BuyCost(line.Set, line.Price, count))
				{
					why = "they paid " + paid + " coins rather than " + TraderAmounts.BuyCost(line.Set, line.Price, count);
				}
				else if (!ShopRoom(TraderTrade.CoinPrefab, StoresCoins(village, paid)))
				{
					why = "the Merchant has no slot for the coins";
				}
				else if (!SellCountToPlayer(prefab, count, paid))
				{
					why = "the chests no longer hold them";
				}
			}
			bool done = (why == null);
			if (done)
			{
				ReturnsOf(shopBuys, sender).Add(prefab, count, paid);
			}
			else
			{
				LogShopRefusal("buy of " + count + " " + prefab + " for " + paid + " coins", why);
			}
			nview.InvokeRPC(sender, ShopDoneRpc, request, done, ShopAnswer());
		}

		/// <summary>
		/// Buys a number of an item for the city from a player, which they've handed over, on the Merchant's owner,
		/// answering with whether it went through and what the shop offers now - noting the sale, so they can buy it back
		/// while the shop's window is open
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What it pays them</param>
		private void RPC_ShopSell(long sender, int request, string prefab, int count, int paid)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			string why = ShopCanTrade(count);
			if (why == null)
			{
				VillageTradeOffer.Line line = VillageTradeOffer.Find(ShopOffer().Wants, prefab);
				if (line == null)
				{
					why = "the shop doesn't buy it now";
				}
				else if (count > line.Total)
				{
					why = "the shop buys only " + line.Total;
				}
				else if (paid != TraderAmounts.SalePay(line.Set, line.Price, count))
				{
					why = "they asked " + paid + " coins rather than " + TraderAmounts.SalePay(line.Set, line.Price, count);
				}
				else if (!BuyCountFromPlayer(prefab, count, paid))
				{
					why = "the city doesn't have the coins";
				}
			}
			bool done = (why == null);
			if (done)
			{
				ReturnsOf(shopSales, sender).Add(prefab, count, paid);
			}
			else
			{
				LogShopRefusal("sale of " + count + " " + prefab + " for " + paid + " coins", why);
			}
			nview.InvokeRPC(sender, ShopDoneRpc, request, done, ShopAnswer());
		}

		/// <summary>
		/// Sells a player back a number of an item they sold the shop with its window open, which they've paid for, on the
		/// Merchant's owner - taking them from what the Merchant carries, then the city's chests, and carrying the coins
		/// as loot - answering with whether it went through and what the shop offers now
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid</param>
		private void RPC_ShopBuyBack(long sender, int request, string prefab, int count, int paid)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			bool done = false;
			ShopReturns sales = ReturnsOf(shopSales, sender);
			string why = ShopCanTrade(count);
			if (why == null && sales.Cost(prefab, count) != paid)
			{
				why = "they paid " + paid + " coins rather than the " + sales.Cost(prefab, count) + " the shop paid them";
			}
			else if (why == null && !ShopRoom(TraderTrade.CoinPrefab, StoresCoins(village, paid)))
			{
				why = "the Merchant has no slot for the coins";
			}
			else if (why == null && !TakeBack(prefab, count))
			{
				why = "neither the Merchant nor the chests hold them now";
			}
			if (why != null)
			{
				LogShopRefusal("buy back of " + count + " " + prefab + " for " + paid + " coins", why);
			}
			else
			{
				sales.Take(prefab, count);
				KeepCoins(paid, "bought back by players");
				ItemDrop.ItemData item = ItemOf(prefab);
				if (item != null)
				{
					TestLog.Count("Bought back by players", TestLog.ItemName(item), count);
					FoodLedger.Out(village, "bought back by players", item, count);
				}
				GoldLedger.In(village, "bought back by players", ((item != null) ? TestLog.ItemName(item) : prefab), paid);
				Plugin.Log.LogInfo(LogName() + " sold " + count + " " + prefab + " back to the player who sold them to " + VillageNames.Get(village) + ", for " + paid + " coins");
				done = true;
			}
			nview.InvokeRPC(sender, ShopDoneRpc, request, done, ShopAnswer());
		}

		/// <summary>
		/// Takes back a number of an item a player bought from the shop with its window open, which they've handed over,
		/// on the Merchant's owner - paying them from the coins the Merchant carries, then the city's chests, and carrying
		/// what they handed over as loot (see KeepTraded), when the Merchant has slots for it - answering with whether it
		/// went through and what the shop offers now
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="refund">What it pays them</param>
		private void RPC_ShopSellBack(long sender, int request, string prefab, int count, int refund)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			bool done = false;
			ShopReturns buys = ReturnsOf(shopBuys, sender);
			ItemDrop.ItemData template = ItemOf(prefab);
			string why = ((template == null) ? "the game has no such item" : ShopCanTrade(count));
			if (why == null && buys.Refund(prefab, count) != refund)
			{
				why = "they asked " + refund + " coins rather than the " + buys.Refund(prefab, count) + " they paid";
			}
			else if (why == null && !ShopRoom(prefab, count))
			{
				why = "the Merchant has no slot for them";
			}
			else if (why == null && !TakeCoins(UsableChests(), refund))
			{
				why = "the city doesn't have the coins";
			}
			if (why != null)
			{
				LogShopRefusal("sell back of " + count + " " + prefab + " for " + refund + " coins", why);
			}
			else
			{
				buys.TakeRefund(prefab, count);
				KeepTraded(template, count);
				TestLog.Count("Sold back by players", TestLog.ItemName(template), count);
				FoodLedger.In(village, "sold back by players", template, count);
				GoldLedger.Out(village, "sold back by players", TestLog.ItemName(template), refund);
				Plugin.Log.LogInfo(LogName() + " took back " + count + " " + prefab + " from the player who bought them from " + VillageNames.Get(village) + ", for " + refund + " coins");
				done = true;
			}
			nview.InvokeRPC(sender, ShopDoneRpc, request, done, ShopAnswer());
		}

		/// <summary>
		/// Checks whether the Merchant can take up a player's trade of a number of something at all, before what's traded
		/// is looked at - a city's Merchant, who can trade now (see TradeBlocked), asked for some
		/// </summary>
		/// <param name="count">How many the player asked to trade</param>
		/// <returns>Why they can't, or null when they can</returns>
		private string ShopCanTrade(int count)
		{
			if (count <= 0)
			{
				return("they asked for none");
			}
			if (!IsCityMerchant())
			{
				return("the viking isn't the city's Merchant");
			}
			if (TradeBlocked(false))
			{
				return("the Merchant can't trade now - fighting, swimming, asleep, in danger or without a city");
			}
			return(null);
		}

		/// <summary>
		/// Writes to the log that the Merchant turned down a player's trade with the shop, and why
		/// </summary>
		/// <param name="trade">The trade, like "buy of 5 Wood for 10 coins"</param>
		/// <param name="why">Why it was turned down</param>
		private void LogShopRefusal(string trade, string why)
		{
			Plugin.Log.LogInfo("City: " + LogName() + " turned down a player's " + trade + " at " + VillageNames.Get(village) + "'s shop - " + why);
		}

		/// <summary>
		/// Takes the coins a player paid for a map from the shop, on the Merchant's owner - the price of the map the shop
		/// sells by that ID (see TraderMaps.ShopMaps), carried as loot for the Merchant to put away in the city's chests
		/// (see KeepCoins)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="mapId">The map's ID</param>
		/// <param name="title">What the map is called, for the log</param>
		private void RPC_ShopMap(long sender, string mapId, string title)
		{
			if (!nview.IsOwner() || !IsCityMerchant())
			{
				return;
			}
			TraderMaps.Offer map = TraderMaps.ShopMaps().Find((TraderMaps.Offer offer) => offer.Id == mapId);
			if (map == null || map.Price <= 0)
			{
				Plugin.Log.LogWarning("City: " + LogName() + " was paid for " + title + " from " + VillageNames.Get(village) + "'s shop, but the shop sells no map " + mapId + " with a price, so the coins went nowhere");
				return;
			}
			KeepCoins(map.Price, "maps sold to players");
			TestLog.Count("Sold to players", title);
			GoldLedger.In(village, "sold to players", title, map.Price);
			Plugin.Log.LogInfo(LogName() + " sold " + title + " from " + VillageNames.Get(village) + "'s shop to a player for " + map.Price + " coins");
		}

		/// <summary>
		/// Forgets what a player traded with the shop once its window closes, on the Merchant's owner - shaking their hand
		/// when they traded something with it and kept it (see ShakeHandsWith)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		private void RPC_ShopClosed(long sender)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			bool traded = (Kept(shopSales, sender) || Kept(shopBuys, sender));
			shopSales.Remove(sender);
			shopBuys.Remove(sender);
			Player player = (traded ? PlayerOf(sender) : null);
			if (player != null && IsCityMerchant())
			{
				ShakeHandsWith(player, "after trading with " + player.GetPlayerName());
			}
		}

		/// <summary>
		/// Checks whether a player sold the shop something, or bought something from it, that they haven't traded back
		/// </summary>
		/// <param name="trades">The players' sales, or their buys</param>
		/// <param name="sender">The player's client</param>
		/// <returns>True when they did</returns>
		private static bool Kept(Dictionary<long, ShopReturns> trades, long sender)
		{
			return(trades.TryGetValue(sender, out ShopReturns returns) && returns.Prefabs().Count > 0);
		}

		/// <summary>
		/// Finds the player a client plays, when it's loaded here
		/// </summary>
		/// <param name="client">The client</param>
		/// <returns>The player, or null</returns>
		private static Player PlayerOf(long client)
		{
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && player.m_nview != null && player.m_nview.IsValid() && player.m_nview.GetZDO().GetOwner() == client)
				{
					return(player);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets what a player sold the shop, or bought from it, with its window open, noting they were heard from - first
		/// forgetting the trades of players not heard from for ShopSalesKeep seconds, theirs too
		/// </summary>
		/// <param name="trades">The players' sales, or their buys</param>
		/// <param name="sender">The player's client</param>
		/// <returns>Their trades</returns>
		private static ShopReturns ReturnsOf(Dictionary<long, ShopReturns> trades, long sender)
		{
			List<long> stale = new List<long>();
			foreach (KeyValuePair<long, ShopReturns> pair in trades)
			{
				if (Time.time - pair.Value.Touched > ShopSalesKeep)
				{
					stale.Add(pair.Key);
				}
			}
			foreach (long peer in stale)
			{
				trades.Remove(peer);
			}
			if (!trades.TryGetValue(sender, out ShopReturns returns))
			{
				returns = new ShopReturns();
				trades[sender] = returns;
			}
			returns.Touched = Time.time;
			return(returns);
		}

		/// <summary>
		/// Notes that a player with the shop's window open was heard from, so what they traded with it isn't forgotten
		/// </summary>
		/// <param name="sender">The player's client</param>
		private void TouchShopSales(long sender)
		{
			foreach (Dictionary<long, ShopReturns> trades in new[] { shopSales, shopBuys })
			{
				if (trades.TryGetValue(sender, out ShopReturns returns))
				{
					returns.Touched = Time.time;
				}
			}
		}

		/// <summary>
		/// Takes back a number of an item a player sold - from the loot the Merchant carries first, then from the city's
		/// chests - when they have that many between them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>False when they don't have that many, and none were taken</returns>
		private bool TakeBack(string prefab, int count)
		{
			Inventory own = humanoid.GetInventory();
			List<ItemDrop.ItemData> carried = own.GetAllItems().FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && item.m_dropPrefab.name == prefab && item.m_quality <= 1);
			int held = 0;
			foreach (ItemDrop.ItemData item in carried)
			{
				held += item.m_stack;
			}
			int fromChests = Mathf.Max(0, count - held);
			if (fromChests > 0 && !TakeFromChests(UsableChests(), prefab, fromChests))
			{
				return(false);
			}
			int left = count - fromChests;
			foreach (ItemDrop.ItemData item in carried)
			{
				if (left <= 0)
				{
					break;
				}
				int take = Mathf.Min(left, item.m_stack);
				own.RemoveItem(item, take);
				left -= take;
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the Merchant has slots for a number of an item a player trades them, however laden they are
		/// (see KeepTraded)
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>True when they do</returns>
		private bool ShopRoom(string prefab, int count)
		{
			if (count <= 0)
			{
				return(true);
			}
			ItemDrop.ItemData template = ItemOf(prefab);
			return(template != null && SlotRoom(template, CarryLoot) >= count);
		}

		/// <summary>
		/// Gets what the shop offers now, for an answer to a trade - "" when the Merchant can't trade
		/// </summary>
		/// <returns>The offer, written by VillageTradeOffer.Write</returns>
		private string ShopAnswer()
		{
			return((IsCityMerchant() && village != null && !TradeBlocked(false)) ? ShopOffer().Write() : "");
		}

		/// <summary>
		/// Takes the owner's answer to a trade, on the player's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="done">Whether it went through</param>
		/// <param name="offer">What the shop offers now, or "" when the Merchant can't trade</param>
		private void RPC_ShopDone(long sender, int request, bool done, string offer)
		{
			TraderWindow.ShopTraded(this, request, done, offer);
		}

		/// <summary>
		/// Finds the chests an item is sold from, to players and the Dvergr envoy - for a mead only the Brewery's mead
		/// chest, so what's been delivered to the households and barracks stays theirs, and for anything else all of them
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The chests</returns>
		private static List<Container> SoldFrom(List<Container> chests, string prefab)
		{
			if (!CityExcess.SellsMead(prefab))
			{
				return(chests);
			}
			string role = CityDeliveries.MadeInto(prefab);
			return(chests.FindAll((Container chest) => CityChests.RoleNameOf(chest) == role));
		}

		/// <summary>
		/// Counts how many of a mead the city has to sell to players and the Dvergr envoy (see CityExcess.MeadExcess)
		/// </summary>
		/// <param name="chests">The city's chests the Merchant may use</param>
		/// <param name="prefab">The mead's prefab</param>
		/// <returns>How many</returns>
		private static int SpareMead(List<Container> chests, string prefab)
		{
			List<Container> brewery = SoldFrom(chests, prefab);
			int held = 0;
			foreach (Container chest in brewery)
			{
				held += CityChests.Held(chest, prefab);
			}
			KeptCapacity(brewery, new HashSet<string> { prefab }).TryGetValue(prefab, out int capacity);
			return(CityExcess.MeadExcess(prefab, held, capacity));
		}

		/// <summary>
		/// Works out what the shop offers, on the Merchant's owner - selling the city's treasure but what its treasury
		/// keeps (see CityTreasury.ToSell), its excess (see CityExcess) and its spare mead (see SpareMead), and buying what it
		/// needs (see CityTradeWants), as much as its coins - those the Merchant carries and those in the chests - pay for and the Merchant has slots
		/// for, however laden they are (see KeepTraded), leaving out what they can't pay for one of - paying for anything
		/// but food only with the coins past those kept back for it (see CityBuying.Spendable). Only what a wandering merchant trades in a city, at their prices,
		/// and never gear, a circlet or belt, or coins for sale (see KeepsAlways)
		/// </summary>
		/// <returns>The offer, which has nothing when the Merchant has no city</returns>
		internal VillageTradeOffer ShopOffer()
		{
			VillageTradeOffer offer = new VillageTradeOffer();
			if (village == null || !village.IsCity())
			{
				return(offer);
			}
			Dictionary<string, TraderTrade.Ware> wares = new Dictionary<string, TraderTrade.Ware>();
			foreach (TraderTrade.Ware ware in TraderTrade.Wares(VillageCooking.BiomeAt(village.Farm), CityKind.BaseOf(village)))
			{
				wares[ware.Prefab] = ware;
			}
			List<Container> chests = UsableChests();
			int woodKept = CityNeeds.KeptLimit(chests, CityNeeds.Wood);
			foreach (KeyValuePair<string, int> pair in HeldWares(chests, wares))
			{
				TraderTrade.Ware ware = wares[pair.Key];
				int count;
				if (TraderStock.Treasure.ContainsKey(pair.Key))
				{
					count = CityTreasury.ToSell(pair.Key, pair.Value);
				}
				else if (KeepsAlways(ware))
				{
					continue;
				}
				else if (CityExcess.SellsMead(pair.Key))
				{
					count = SpareMead(chests, pair.Key);
				}
				else
				{
					count = CityExcess.Excess(pair.Key, pair.Value, ware.Item.m_shared.m_maxStackSize, woodKept);
				}
				if (count > 0)
				{
					offer.Sells.Add(new VillageTradeOffer.Line { Prefab = pair.Key, Set = ware.Set, Price = ware.Price, Sets = count / Mathf.Max(1, ware.Set), Count = count });
				}
			}
			offer.Coins = PurseCoins(chests);
			foreach (TraderVillage.Want want in TradeWants(chests, wares, null))
			{
				// What it sells it doesn't buy back
				if (VillageTradeOffer.Find(offer.Sells, want.Prefab) != null || VillageTradeOffer.Find(offer.Wants, want.Prefab) != null)
				{
					continue;
				}
				ItemDrop.ItemData template = ItemOf(want.Prefab);
				int room = ((template != null) ? SlotRoom(template, CarryLoot) : 0);
				int count = TraderAmounts.ShopWanted(want.Sets * want.Set, CityBuying.Spendable(offer.Coins, want.Essential), want.Set, want.Price, room);
				if (count > 0)
				{
					offer.Wants.Add(new VillageTradeOffer.Line { Prefab = want.Prefab, Set = want.Set, Price = want.Price, Sets = count / Mathf.Max(1, want.Set), Count = count });
				}
			}
			return(offer);
		}
	}
}
