using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a player trading with a city's Merchant in their shop (see VillageLifeCityShop) goes by - who can trade, when
	/// the Merchant can't, holding them facing the player, and moving what's traded between the player, the Merchant and
	/// the city's chests, done on the Merchant's owner, which runs the chests
	/// </summary>
	/// <remarks>
	/// Players trade only with a city's Merchant and with wandering traders (see TraderWindow), never with any other
	/// viking
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// The RPC a player holds the Merchant facing them by while the shop's window is open
		/// </summary>
		private const string TradeHoldRpc = "vv_PlayerTradeHold";

		/// <summary>
		/// How long the Merchant stands facing a player trading with them after each word that the window is still open,
		/// in seconds
		/// </summary>
		private const float TradeHold = 1.5f;

		/// <summary>
		/// Registers the RPCs of trading with players
		/// </summary>
		private void RegisterPlayerTradeRpcs()
		{
			nview.Register<ZDOID>(TradeHoldRpc, RPC_TradeHold);
		}

		/// <summary>
		/// Checks whether a player can trade with the viking, on any client - a city's Merchant they can talk to, and not
		/// one shown at a quest's trader (see QuestVisits). Whether the Merchant can trade now only their owner knows, and
		/// they say so when asked (see TradeBlocked)
		/// </summary>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they can</returns>
		public bool CanTradeWith(Player player)
		{
			return(IsCityMerchant() && CanTalkTo(player) && !QuestVisits.Is(humanoid));
		}

		/// <summary>
		/// Tells the Merchant's owner the local player still has their shop open, so they hold still facing them (see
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
		/// Holds the Merchant facing a player who still has their shop open, on their owner, while they can trade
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
		/// Sells a number of an item to a player, who paid for them - taking them out of the chests it's sold from (see
		/// SoldFrom) and carrying the coins paid as loot (see KeepCoins) - when the chests still hold them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="paid">What they paid</param>
		/// <returns>True when it went through</returns>
		private bool SellCountToPlayer(string prefab, int count, int paid)
		{
			if (!TakeFromChests(SoldFrom(UsableChests(), prefab), prefab, count))
			{
				return(false);
			}
			KeepCoins(paid, "sold to players");
			ItemDrop.ItemData item = ItemOf(prefab);
			if (item != null)
			{
				TestLog.Count("Sold to players", TestLog.ItemName(item), count);
				FoodLedger.Out(village, "sold to players", item, count);
			}
			GoldLedger.In(village, "sold to players", ((item != null) ? TestLog.ItemName(item) : prefab), paid);
			Plugin.Log.LogInfo(LogName() + " sold " + count + " " + prefab + " from " + VillageNames.Get(village) + "'s chests to a player for " + paid + " coins");
			return(true);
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
			GoldLedger.Out(village, "bought from players", TestLog.ItemName(template), paid);
			Plugin.Log.LogInfo(LogName() + " bought " + count + " " + prefab + " for " + VillageNames.Get(village) + " from a player for " + paid + " coins");
			return(true);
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
		/// Has the viking carry coins its city was paid as loot, so it puts them away in a chest - only as many as the coin
		/// chests can take (see StoresCoins) and it has slots for, the rest gone (see LoseCoins), so none lie on the ground
		/// </summary>
		/// <param name="count">How many</param>
		/// <param name="paidFor">What they were paid for, like "sold to players"</param>
		/// <returns>How many are gone</returns>
		private int KeepCoins(int count, string paidFor)
		{
			ItemDrop.ItemData coin = ItemOf(TraderTrade.CoinPrefab);
			if (coin == null)
			{
				return(0);
			}
			int lost = count - CarryLaden(coin, StoresCoins(village, count), CarryLoot);
			LoseCoins(village, lost, paidFor);
			return(lost);
		}

		/// <summary>
		/// Works out how many of some coins a city was paid its loaded coin chests can take, past those its vikings
		/// already carry there (see CityTreasury.Stores) - counting the room in one someone has open too, since it's free
		/// again soon. With no coin chest loaded here to tell by, or in a village that isn't a city, it's all of them
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="coins">The coins</param>
		/// <returns>How many</returns>
		internal static int StoresCoins(Village village, int coins)
		{
			ItemDrop.ItemData coin = ((coins > 0 && village != null && village.IsCity()) ? ItemOf(TraderTrade.CoinPrefab) : null);
			if (coin == null)
			{
				return(coins);
			}
			int room = CityRoom(village, coin, out CityChests.Kept kept);
			return((kept != null) ? CityTreasury.Stores(coins, room, LootOnTheWay(village, TraderTrade.CoinPrefab)) : coins);
		}

		/// <summary>
		/// Counts how many of an item a city's loaded chests that store it have room for (see CityChests.StoredBy) - one
		/// someone has open too, since it's free again soon
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="item">The item</param>
		/// <param name="kept">Set to what stores it in one of the chests, or null when none of them does</param>
		/// <returns>How many</returns>
		private static int CityRoom(Village village, ItemDrop.ItemData item, out CityChests.Kept kept)
		{
			kept = null;
			CityChests.Facts facts = CityChests.FactsOf(item);
			int room = 0;
			foreach (Container chest in VillageChests(village))
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				CityChests.Kept stored = ((keeps != null) ? CityChests.StoredBy(keeps, facts) : null);
				if (stored != null)
				{
					kept = stored;
					room += CityChests.RoomIn(keeps, chest, item);
				}
			}
			return(room);
		}

		/// <summary>
		/// Notes coins a city was paid that its coin chests or the viking taking them have no room for, which are gone -
		/// they were never put in a chest or a viking's hands, so there's nothing to take away
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="count">How many</param>
		/// <param name="paidFor">What they were paid for, like "sold to players"</param>
		internal static void LoseCoins(Village village, int count, string paidFor)
		{
			if (count <= 0)
			{
				return;
			}
			GoldLedger.Out(village, "lost with the chests full", paidFor, count);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + count + " coins paid to " + VillageNames.Get(village) + " are gone, with no room for them - " + paidFor);
			}
		}

		/// <summary>
		/// Has the Merchant carry what a player traded them as loot, so they put it away in a chest - all of it, however
		/// laden that leaves them, so none lies on the ground for a player to pick up, as their shop only trades what they
		/// have slots for (see ShopRoom) - dropping at their feet any that still doesn't fit
		/// </summary>
		/// <param name="template">The item</param>
		/// <param name="count">How many</param>
		private void KeepTraded(ItemDrop.ItemData template, int count)
		{
			if (count <= 0)
			{
				return;
			}
			int carried = CarryLaden(template, count, CarryLoot);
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
