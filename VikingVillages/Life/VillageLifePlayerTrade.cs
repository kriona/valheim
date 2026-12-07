using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A player trading with an NPC viking for its village (see VillageTradeWindow) - what it sells, everything the
	/// village would sell a wandering merchant, and what it wants, what the village would buy from one, as far as its
	/// coins go, and the trades themselves, done on the viking's owner, which runs the village's chests
	/// </summary>
	/// <remarks>
	/// What the player buys is taken from the village's chests at once, and the viking carries the coins it's paid as
	/// loot, which it puts away in a chest like any other. What the player sells it carries as loot too, paying with the
	/// coins it carries first and then those in the chests. The player pays or hands over their side first, and gets it
	/// back when the viking turns the trade down (see VillageTradeWindow.Traded)
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// The RPCs a player asks the viking's owner to trade by, and is answered by - asking what it offers, buying a set
		/// of what it sells, selling it a set of what it wants, and holding it facing them while the window is open
		/// </summary>
		private const string TradeAskRpc = "kri_vv_PlayerTradeAsk";
		private const string TradeOfferRpc = "kri_vv_PlayerTradeOffer";
		private const string TradeBuyRpc = "kri_vv_PlayerTradeBuy";
		private const string TradeSellRpc = "kri_vv_PlayerTradeSell";
		private const string TradeDoneRpc = "kri_vv_PlayerTradeDone";
		private const string TradeHoldRpc = "kri_vv_PlayerTradeHold";

		/// <summary>
		/// How long the viking stands facing a player trading with it after each word that the window is still open, in
		/// seconds
		/// </summary>
		private const float TradeHold = 1.5f;

		/// <summary>
		/// Registers the RPCs of trading with players
		/// </summary>
		private void RegisterPlayerTradeRpcs()
		{
			nview.Register<ZDOID, bool>(TradeAskRpc, RPC_TradeAsk);
			nview.Register<bool, string>(TradeOfferRpc, RPC_TradeOffer);
			nview.Register<int, string, int, int>(TradeBuyRpc, RPC_TradeBuy);
			nview.Register<int, string, int, int>(TradeSellRpc, RPC_TradeSell);
			nview.Register<int, bool, string>(TradeDoneRpc, RPC_TradeDone);
			nview.Register<ZDOID>(TradeHoldRpc, RPC_TradeHold);
		}

		/// <summary>
		/// Checks whether a player can ask the viking to trade, on any client - an NPC viking they can talk to, not a
		/// traveler, one of a merchant's party or one shown at a quest's trader (see QuestVisits). Whether it has anything
		/// to trade, or a village to trade for, only its owner knows, and it says so when asked
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTradeWith(Player player)
		{
			return(CanTalkTo(player) && Peaceful() && !IsTraveler() && !InMerchantParty() && !QuestVisits.Is(humanoid));
		}

		/// <summary>
		/// Asks the viking's owner what it offers the local player - opening the trade, which it answers with a word, or
		/// only for the window's offer to be brought up to date
		/// </summary>
		/// <param name="refresh">Whether the window is open already, so the viking says nothing</param>
		public void AskPlayerTrade(bool refresh)
		{
			Player player = Player.m_localPlayer;
			if (player != null && nview != null && nview.IsValid())
			{
				nview.InvokeRPC(TradeAskRpc, player.GetZDOID(), refresh);
			}
		}

		/// <summary>
		/// Asks the viking's owner to sell the local player sets of what it sells, which they've paid for, answered by
		/// VillageTradeWindow.Traded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set cost them</param>
		public void AskPlayerBuy(int request, string prefab, int sets, int price)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(TradeBuyRpc, request, prefab, sets, price);
			}
		}

		/// <summary>
		/// Asks the viking's owner to buy sets of what it wants from the local player, which they've handed over,
		/// answered by VillageTradeWindow.Traded
		/// </summary>
		/// <param name="request">The trade's number, for its answer</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set pays them</param>
		public void AskPlayerSell(int request, string prefab, int sets, int price)
		{
			if (nview != null && nview.IsValid())
			{
				nview.InvokeRPC(TradeSellRpc, request, prefab, sets, price);
			}
		}

		/// <summary>
		/// Tells the viking's owner the local player still has its trade open, so it holds still facing them (see
		/// RPC_TradeHold)
		/// </summary>
		public void HoldForTrade()
		{
			Player player = Player.m_localPlayer;
			if (player != null && nview != null && nview.IsValid())
			{
				nview.InvokeRPC(TradeHoldRpc, player.GetZDOID());
			}
		}

		/// <summary>
		/// Finds a player by their ZDO
		/// </summary>
		/// <param name="playerId">The player's ZDO</param>
		/// <returns>The player, or null when they aren't loaded</returns>
		private static Player TradingPlayer(ZDOID playerId)
		{
			GameObject found = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(playerId) : null);
			return((found != null) ? found.GetComponent<Player>() : null);
		}

		/// <summary>
		/// Answers a player asking to trade, on the viking's owner (see AnswerTradeAsk)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="refresh">Whether the window is open already</param>
		private void RPC_TradeAsk(long sender, ZDOID playerId, bool refresh)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			// What it says is picked for it, so an NPC viking only says what NPC vikings say (see VikingSpeech.Says)
			Character speaker = VikingSpeech.Speaker;
			VikingSpeech.Speaker = humanoid;
			try
			{
				AnswerTradeAsk(sender, playerId, refresh);
			}
			finally
			{
				VikingSpeech.Speaker = speaker;
			}
		}

		/// <summary>
		/// Answers a player asking to trade with what the viking offers - turning them down, saying why, when it can't
		/// trade now (see TradeBlocked) or has nothing to trade, and otherwise greeting a stranger or saying a word as it
		/// opens the trade, and facing them. Asked only to bring the window up to date, it says nothing, and answers with
		/// what it offers even when that's nothing
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		/// <param name="refresh">Whether the window is open already</param>
		private void AnswerTradeAsk(long sender, ZDOID playerId, bool refresh)
		{
			Player player = TradingPlayer(playerId);
			if (!CanTradeWith(player) || TradeBlocked(!refresh))
			{
				nview.InvokeRPC(sender, TradeOfferRpc, refresh, "");
				return;
			}
			VillageTradeOffer offer = PlayerTradeOffer();
			if (!refresh)
			{
				if (offer.IsEmpty())
				{
					SayToTrader(player, VillageTradeSpeech.Nothing());
					nview.InvokeRPC(sender, TradeOfferRpc, false, "");
					return;
				}
				if (!GreetIfStranger(player))
				{
					SayToTrader(player, VillageTradeSpeech.Open());
				}
			}
			HoldFor(player);
			nview.InvokeRPC(sender, TradeOfferRpc, refresh, offer.Write());
		}

		/// <summary>
		/// Says a line to a player asking to trade, turning to them for TalkFaceTime seconds
		/// </summary>
		/// <param name="player">The player</param>
		/// <param name="line">The line</param>
		private void SayToTrader(Player player, string line)
		{
			VikingSpeech.Say(humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			greeting = player;
			greetUntil = Time.time + TalkFaceTime;
		}

		/// <summary>
		/// Checks whether the viking can't trade now, on its owner - in a fight, swimming, asleep, with danger about (see
		/// InDanger), with no village to trade for, or hushing the player at a story by the fire (see FiresideSpeech.Shush)
		/// - saying why when asked to
		/// </summary>
		/// <param name="speak">Whether it says why</param>
		/// <returns>True when it can't</returns>
		private bool TradeBlocked(bool speak)
		{
			if (ai == null || ai.m_targetCreature != null)
			{
				SayWhy(speak, VikingSpeech.Busy(), VikingSpeech.QuickTime, false);
				return(true);
			}
			if (humanoid.IsSwimming())
			{
				SayWhy(speak, VikingSpeech.Swimming(), VikingSpeech.QuickTime, false);
				return(true);
			}
			if (Asleep())
			{
				SayWhy(speak, VikingSpeech.Sleepy(), VikingSpeech.TalkTime, true);
				return(true);
			}
			if (InDanger())
			{
				SayWhy(speak, VillageTradeSpeech.Danger(), VikingSpeech.TalkTime, false);
				return(true);
			}
			if (village == null || !active)
			{
				SayWhy(speak, VillageTradeSpeech.Homeless(), VikingSpeech.TalkTime, false);
				return(true);
			}
			return(speak && FiresideSpeech.Shush(humanoid));
		}

		/// <summary>
		/// Says why the viking can't trade, when asked to
		/// </summary>
		/// <param name="speak">Whether it says it</param>
		/// <param name="line">The line</param>
		/// <param name="time">How long it shows, in seconds</param>
		/// <param name="evenAsleep">Whether it's said even asleep</param>
		private void SayWhy(bool speak, string line, float time, bool evenAsleep)
		{
			if (speak)
			{
				VikingSpeech.Say(humanoid, line, time, VikingSpeech.TalkCull, evenAsleep);
			}
		}

		/// <summary>
		/// Has the viking stand facing a player trading with it for TradeHold seconds
		/// </summary>
		/// <param name="player">The player</param>
		private void HoldFor(Player player)
		{
			greeting = player;
			greetUntil = Mathf.Max(greetUntil, Time.time + TradeHold);
			playerLastNear[player.GetZDOID()] = Time.time;
		}

		/// <summary>
		/// Holds the viking facing a player who still has its trade open, on its owner, while it can trade
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="playerId">The player's ZDO</param>
		private void RPC_TradeHold(long sender, ZDOID playerId)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			Player player = TradingPlayer(playerId);
			if (CanTradeWith(player) && !TradeBlocked(false))
			{
				HoldFor(player);
			}
			TouchShopSales(sender);
		}

		/// <summary>
		/// Takes the owner's answer to asking what the viking offers, on the player's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="refresh">Whether it was only asked to bring the window up to date</param>
		/// <param name="offer">What it offers, written by VillageTradeOffer.Write, or "" when it turned the player down</param>
		private void RPC_TradeOffer(long sender, bool refresh, string offer)
		{
			VillageTradeWindow.Offered(this, refresh, offer);
		}

		/// <summary>
		/// Takes the owner's answer to a trade, on the player's client
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="done">Whether it went through</param>
		/// <param name="offer">What the viking offers now, or "" when it can't trade</param>
		private void RPC_TradeDone(long sender, int request, bool done, string offer)
		{
			VillageTradeWindow.Traded(this, request, done, offer);
		}

		/// <summary>
		/// Sells a player sets of what the viking sells, which they've paid for, on its owner, answering with whether it
		/// went through and what it offers now
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set cost them</param>
		private void RPC_TradeBuy(long sender, int request, string prefab, int sets, int price)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			bool done = SellToPlayer(prefab, sets, price);
			nview.InvokeRPC(sender, TradeDoneRpc, request, done, ((village != null) ? PlayerTradeOffer().Write() : ""));
		}

		/// <summary>
		/// Buys sets of what the viking wants from a player, which they've handed over, on its owner, answering with
		/// whether it went through and what it offers now
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="request">The trade's number</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set pays them</param>
		private void RPC_TradeSell(long sender, int request, string prefab, int sets, int price)
		{
			if (!nview.IsOwner())
			{
				return;
			}
			bool done = BuyFromPlayer(prefab, sets, price);
			nview.InvokeRPC(sender, TradeDoneRpc, request, done, ((village != null) ? PlayerTradeOffer().Write() : ""));
		}

		/// <summary>
		/// Sells sets of what the viking offers - taking them out of the village's chests and carrying the coins paid as
		/// loot, dropping at its feet any it can't carry - while it can trade, offers that many at that price and the
		/// chests still hold them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set cost</param>
		/// <returns>True when it went through</returns>
		private bool SellToPlayer(string prefab, int sets, int price)
		{
			if (sets <= 0 || TradeBlocked(false))
			{
				return(false);
			}
			VillageTradeOffer.Line line = VillageTradeOffer.Find(PlayerTradeOffer().Sells, prefab);
			if (line == null || line.Sets < sets || line.Price != price)
			{
				return(false);
			}
			return(SellCountToPlayer(prefab, sets * line.Set, sets * price));
		}

		/// <summary>
		/// Sells a number of an item to a player, who paid for them - taking them out of the village's chests and carrying
		/// the coins paid as loot (see KeepTraded) - when the chests still hold them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid</param>
		/// <returns>True when it went through</returns>
		private bool SellCountToPlayer(string prefab, int count, int paid)
		{
			if (!TakeFromChests(UsableChests(), prefab, count))
			{
				return(false);
			}
			KeepCoins(paid);
			ItemDrop.ItemData item = ItemOf(prefab);
			if (item != null)
			{
				TestLog.Count("Sold to players", TestLog.ItemName(item), count);
				FoodLedger.Out(village, "sold to players", item, count);
			}
			Plugin.Log.LogInfo(LogName() + " sold " + count + " " + prefab + " from " + VillageNames.Get(village) + "'s chests to a player for " + paid + " coins");
			return(true);
		}

		/// <summary>
		/// Buys sets of what the viking wants - paying from the coins it carries and then the village's chests, and
		/// carrying what it bought as loot (see KeepTraded), and handing out circlets and belts (see HandOutBought) - while
		/// it can trade, wants that many at that price and has the coins for them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="sets">How many sets</param>
		/// <param name="price">What a set pays</param>
		/// <returns>True when it went through</returns>
		private bool BuyFromPlayer(string prefab, int sets, int price)
		{
			if (sets <= 0 || TradeBlocked(false))
			{
				return(false);
			}
			VillageTradeOffer.Line line = VillageTradeOffer.Find(PlayerTradeOffer().Wants, prefab);
			if (line == null || line.Sets < sets || line.Price != price)
			{
				return(false);
			}
			return(BuyCountFromPlayer(prefab, sets * line.Set, sets * price));
		}

		/// <summary>
		/// Buys a number of an item from a player, who handed them over - paying from the coins the viking carries and
		/// then the village's chests, and carrying what it bought as loot (see KeepTraded), and handing out circlets and
		/// belts (see HandOutBought) - when it has the coins for them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What it pays them</param>
		/// <returns>True when it went through</returns>
		private bool BuyCountFromPlayer(string prefab, int count, int paid)
		{
			ItemDrop.ItemData template = ItemOf(prefab);
			if (template == null || !TakeCoins(UsableChests(), paid))
			{
				return(false);
			}
			KeepTraded(template, count);
			if (prefab == VikingGear.CircletPrefab || prefab == VikingUpgrades.BeltPrefab)
			{
				HandOutBought();
			}
			ForgetGoalStep(village);
			TestLog.Count("Bought from players", TestLog.ItemName(template), count);
			FoodLedger.In(village, "bought from players", template, count);
			Plugin.Log.LogInfo(LogName() + " bought " + count + " " + prefab + " for " + VillageNames.Get(village) + " from a player for " + paid + " coins");
			return(true);
		}

		/// <summary>
		/// Works out what the viking offers a player for its village, on its owner - selling all the treasure in the
		/// village's chests and whatever they hold past what the village keeps (see TraderVillage.Kept, and for a city's
		/// tar CityExcess.TarKept), in whole sets,
		/// and wanting what the village would buy from a wandering merchant (see TradeWants), as many sets as its coins -
		/// those the viking carries and those in the chests - pay for and it can carry, leaving out what it can't afford a
		/// set of. Only what a merchant trades at a village of its biome, at the merchant's prices, and never gear, a
		/// circlet or belt, or coins for sale (see KeepsAlways)
		/// </summary>
		/// <returns>The offer, which has nothing when the viking has no village</returns>
		private VillageTradeOffer PlayerTradeOffer()
		{
			VillageTradeOffer offer = new VillageTradeOffer();
			if (village == null)
			{
				return(offer);
			}
			Dictionary<string, TraderTrade.Ware> wares = new Dictionary<string, TraderTrade.Ware>();
			foreach (TraderTrade.Ware ware in TraderTrade.Wares(VillageCooking.BiomeAt(village.Farm)))
			{
				wares[ware.Prefab] = ware;
			}
			List<Container> chests = UsableChests();
			foreach (KeyValuePair<string, int> pair in HeldWares(chests, wares))
			{
				TraderTrade.Ware ware = wares[pair.Key];
				int sets;
				if (TraderStock.Treasure.ContainsKey(pair.Key))
				{
					sets = pair.Value / Mathf.Max(1, ware.Set);
				}
				else if (KeepsAlways(ware))
				{
					continue;
				}
				else
				{
					bool trophy = (ware.Item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy);
					int kept = ((village.IsCity() && pair.Key == CityExcess.TarPrefab) ? CityExcess.TarKept : TraderVillage.Kept(pair.Key, trophy, ware.Item.m_shared.m_maxStackSize));
					sets = TraderVillage.SurplusSets(pair.Value, kept, ware.Set);
				}
				if (sets > 0)
				{
					offer.Sells.Add(new VillageTradeOffer.Line { Prefab = pair.Key, Set = ware.Set, Price = ware.Price, Sets = sets });
				}
			}
			offer.Coins = PurseCoins(chests);
			foreach (TraderVillage.Want want in TradeWants(chests, wares, null))
			{
				// What it sells it doesn't buy back
				if (VillageTradeOffer.Find(offer.Sells, want.Prefab) != null)
				{
					continue;
				}
				ItemDrop.ItemData template = ItemOf(want.Prefab);
				int room = ((template != null) ? CarryRoom(template, CarryLoot) : 0);
				int sets = VillageTradeOffer.WantedSets(want.Sets, offer.Coins, want.Price, room, want.Set);
				if (sets > 0)
				{
					offer.Wants.Add(new VillageTradeOffer.Line { Prefab = want.Prefab, Set = want.Set, Price = want.Price, Sets = sets });
				}
			}
			return(offer);
		}

		/// <summary>
		/// Counts the items the chests hold of each thing a merchant trades - only those that haven't been upgraded
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="wares">What the merchant trades, by prefab</param>
		/// <returns>How many of each, by prefab</returns>
		private static Dictionary<string, int> HeldWares(List<Container> chests, Dictionary<string, TraderTrade.Ware> wares)
		{
			Dictionary<string, int> held = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string prefab = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : "");
					if (wares.ContainsKey(prefab) && item.m_quality <= 1)
					{
						held[prefab] = (held.TryGetValue(prefab, out int count) ? count : 0) + item.m_stack;
					}
				}
			}
			return(held);
		}

		/// <summary>
		/// Counts the coins the viking has to pay with - those it carries and those in the chests
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many</returns>
		private int PurseCoins(List<Container> chests)
		{
			int coins = TraderTrade.Coins(humanoid.GetInventory());
			foreach (Container chest in chests)
			{
				coins += TraderTrade.Coins(chest.GetInventory());
			}
			return(coins);
		}

		/// <summary>
		/// Takes coins to pay with - from those the viking carries first, then from the chests - when it has that many
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="count">How many</param>
		/// <returns>False when it doesn't have that many, and none were taken</returns>
		private bool TakeCoins(List<Container> chests, int count)
		{
			if (count <= 0)
			{
				return(true);
			}
			List<Container> holding = chests.FindAll((Container chest) => TraderTrade.Coins(chest.GetInventory()) > 0 && OpenChest(chest));
			Inventory own = humanoid.GetInventory();
			int carried = TraderTrade.Coins(own);
			int stored = 0;
			foreach (Container chest in holding)
			{
				stored += TraderTrade.Coins(chest.GetInventory());
			}
			if (carried + stored < count)
			{
				return(false);
			}
			int left = count;
			int fromOwn = Mathf.Min(left, carried);
			if (fromOwn > 0 && TraderTrade.Pay(own, fromOwn))
			{
				left -= fromOwn;
			}
			foreach (Container chest in holding)
			{
				if (left <= 0)
				{
					break;
				}
				Inventory store = chest.GetInventory();
				int take = Mathf.Min(left, TraderTrade.Coins(store));
				if (take > 0 && TraderTrade.Pay(store, take))
				{
					left -= take;
				}
			}
			return(left <= 0);
		}

		/// <summary>
		/// Has the viking carry coins it was paid as loot, so it puts them away in a chest (see KeepTraded)
		/// </summary>
		/// <param name="count">How many</param>
		private void KeepCoins(int count)
		{
			ItemDrop.ItemData coin = ItemOf(TraderTrade.CoinPrefab);
			if (coin != null)
			{
				KeepTraded(coin, count);
			}
		}

		/// <summary>
		/// Has the viking carry what a player traded it as loot, so it puts it away in a chest - a city's Merchant all of
		/// it, however laden that leaves them, so none lies on the ground for a player to pick up, as their shop only
		/// trades what they have slots for (see ShopRoom), and any other viking as much as it can carry, dropping the rest
		/// at its feet
		/// </summary>
		/// <param name="template">The item</param>
		/// <param name="count">How many</param>
		private void KeepTraded(ItemDrop.ItemData template, int count)
		{
			if (count <= 0)
			{
				return;
			}
			int carried = (IsCityMerchant() ? CarryLaden(template, count, CarryLoot) : Carry(template, count, CarryLoot));
			if (carried < count)
			{
				ItemDrop.DropItem(template.Clone(), count - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
		}

		/// <summary>
		/// Takes a number of an item out of the village's chests, of those that haven't been upgraded, when they hold
		/// that many
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>False when they don't hold that many, and none were taken</returns>
		private bool TakeFromChests(List<Container> chests, string prefab, int count)
		{
			System.Predicate<ItemDrop.ItemData> matches = (ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == prefab && item.m_quality <= 1;
			List<Container> holding = chests.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists(matches) && OpenChest(chest));
			int found = 0;
			foreach (Container chest in holding)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems().FindAll(matches))
				{
					found += item.m_stack;
				}
			}
			if (found < count)
			{
				return(false);
			}
			int left = count;
			foreach (Container chest in holding)
			{
				Inventory store = chest.GetInventory();
				foreach (ItemDrop.ItemData item in store.GetAllItems().FindAll(matches))
				{
					if (left <= 0)
					{
						break;
					}
					int take = Mathf.Min(left, item.m_stack);
					store.RemoveItem(item, take);
					left -= take;
				}
				if (left <= 0)
				{
					break;
				}
			}
			return(true);
		}
	}
}
