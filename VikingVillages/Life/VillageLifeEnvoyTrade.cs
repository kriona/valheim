using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Merchant striking a deal with the Dvergr envoy's mages keeping with them in their shop, once a visit (see
	/// CityEnvoyTrade) - what's sold is taken from the city's chests and what's bought put in them, with the coins
	/// going in and out of its coin chests
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The envoy's visit (see EnvoyLife.VisitId) the Merchant last struck a deal with, on its ZDO
		/// </summary>
		private static readonly int EnvoyDealKey = "kriona.VikingVillages.cityEnvoyDeal".GetStableHashCode();

		/// <summary>
		/// How near the Merchant a mage has to be to strike the deal, in meters, and how far apart in seconds the lines of
		/// their talk come
		/// </summary>
		private const float EnvoyDealReach = 6f;
		private const float EnvoyDealTurn = 3f;

		/// <summary>
		/// The coins' prefab
		/// </summary>
		private const string CoinsPrefab = "Coins";

		/// <summary>
		/// Has the Merchant strike their deal with a mage keeping with them, when it's near and they haven't struck one
		/// this visit - the Dvergr buying the city's excess, then giving it their foods while it's low on food, or else
		/// the city buying what they brought (see CityEnvoyTrade) - shaking the mage's hand on it once they've talked it
		/// over (see ShakeHandsWith)
		/// </summary>
		/// <param name="mage">The mage</param>
		private void StrikeEnvoyDeal(EnvoyLife mage)
		{
			ZDO zdo = nview.GetZDO();
			long visit = mage.VisitId();
			if (visit == 0L || zdo.GetLong(EnvoyDealKey, 0L) == visit || Vector3.Distance(mage.transform.position, transform.position) > EnvoyDealReach)
			{
				return;
			}
			zdo.Set(EnvoyDealKey, visit);
			List<Container> chests = VillageChests(village).FindAll((Container chest) => !HeldByPlayer(chest));
			Dictionary<string, int> held = new Dictionary<string, int>();
			Dictionary<string, int> capacity = new Dictionary<string, int>();
			CountForEnvoyDeal(chests, held, capacity);
			Dictionary<string, int> excess = new Dictionary<string, int>();
			bool foodLow = (CityFood.Of(village) != CityFood.Level.Enough);
			foreach (CityEnvoyTrade.Ware ware in CityEnvoyTrade.Bought)
			{
				int count = (held.TryGetValue(ware.Prefab, out int had) ? had : 0);
				int keeps = (capacity.TryGetValue(ware.Prefab, out int most) ? most : 0);
				int spare = (CityExcess.SellsMead(ware.Prefab) ? SpareMead(chests, ware.Prefab) : CityEnvoyTrade.Excess(ware.Prefab, count, keeps, StackOf(ware.Prefab), foodLow, FieldHeld(village, ware.Prefab)));
				if (spare > 0)
				{
					excess[ware.Prefab] = spare;
				}
			}
			int budget = CityEnvoyTrade.Budget(Random.value);
			List<KeyValuePair<string, int>> sold = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, int> sale in CityEnvoyTrade.Sales(excess, budget))
			{
				int taken = TakeFromCity(SoldFrom(chests, sale.Key), sale.Key, sale.Value);
				if (taken > 0)
				{
					sold.Add(new KeyValuePair<string, int>(sale.Key, taken));
					FoodLedger.Out(village, "sold to the Dvergr envoy", sale.Key, taken);
				}
			}
			int earned = CityEnvoyTrade.Worth(sold, CityEnvoyTrade.Bought);
			int stored = PutInCity(chests, CoinsPrefab, earned);
			foreach (KeyValuePair<string, int> sale in sold)
			{
				GoldLedger.In(village, "sold to the Dvergr envoy", sale.Key, CityEnvoyTrade.Worth(new List<KeyValuePair<string, int>> { sale }, CityEnvoyTrade.Bought));
			}
			GoldLedger.Out(village, "lost with the chests full", "the Dvergr envoy's coins", earned - stored);
			int coins = (held.TryGetValue(CoinsPrefab, out int had2) ? had2 : 0) + stored;
			Dictionary<string, int> stacks = new Dictionary<string, int>();
			foreach (CityEnvoyTrade.Ware ware in CityEnvoyTrade.Sold)
			{
				stacks[ware.Prefab] = StackOf(ware.Prefab);
			}
			List<KeyValuePair<string, int>> given = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, int> donation in CityEnvoyTrade.Donations(foodLow))
			{
				int put = PutInCity(chests, donation.Key, donation.Value);
				if (put > 0)
				{
					given.Add(new KeyValuePair<string, int>(donation.Key, put));
					FoodLedger.In(village, "given by the Dvergr envoy", donation.Key, put);
				}
			}
			List<KeyValuePair<string, int>> bought = new List<KeyValuePair<string, int>>();
			foreach (KeyValuePair<string, int> purchase in CityEnvoyTrade.Purchases(held, stacks, CitySpice.PastReserve(coins), CityBuying.CoinReserve, foodLow))
			{
				int put = PutInCity(chests, purchase.Key, purchase.Value);
				if (put > 0)
				{
					bought.Add(new KeyValuePair<string, int>(purchase.Key, put));
					FoodLedger.In(village, "bought from the Dvergr envoy", purchase.Key, put);
				}
			}
			int paid = CityEnvoyTrade.Worth(bought, CityEnvoyTrade.Sold);
			TakeFromCity(chests, CoinsPrefab, paid);
			foreach (KeyValuePair<string, int> purchase in bought)
			{
				GoldLedger.Out(village, "bought from the Dvergr envoy", purchase.Key, CityEnvoyTrade.Worth(new List<KeyValuePair<string, int>> { purchase }, CityEnvoyTrade.Sold));
			}
			Plugin.Log.LogInfo("City: " + LogName() + " strikes a deal with the Dvergr envoy, who brought " + budget + " coins - selling " + DescribeDeal(sold) + " for " + earned + " coins" + ((stored < earned) ? " (" + stored + " fit in the chests)" : "") + ", and buying " + DescribeDeal(bought) + " for " + paid + " coins, with " + coins + " coins, keeping " + CityBuying.CoinReserve + " back for food and " + CitySpice.CoinReserve + " for spice" + (foodLow ? ", the city low on food, given " + DescribeDeal(given) : ""));
			TestLog.Count("City", "Merchant struck a deal with the Dvergr envoy");
			if (given.Count > 0)
			{
				TestLog.Count("City", "Dvergr envoy gave food to a city low on food");
			}
			Character body = mage.Body();
			float talking = SayDeal(body, mage.Own(DealTalks(sold.Count > 0, bought.Count > 0, given.Count > 0)));
			Later(talking, () => ShakeHandsWith(body, "on the deal with the Dvergr envoy"));
		}

		/// <summary>
		/// Picks the talks the mage and the Merchant have over their deal - the Dvergr's sympathy as they give their food
		/// to a city low on food, with or without buying its excess, and otherwise by what was bought and sold
		/// </summary>
		/// <param name="sold">Whether the city sold the Dvergr anything</param>
		/// <param name="bought">Whether the city bought anything from them</param>
		/// <param name="given">Whether the Dvergr gave it food</param>
		/// <returns>The talks</returns>
		private static string[][] DealTalks(bool sold, bool bought, bool given)
		{
			if (given)
			{
				return(sold ? EnvoySpeech.DealGiftBought : EnvoySpeech.DealGift);
			}
			if (sold)
			{
				return(bought ? EnvoySpeech.DealBoth : EnvoySpeech.DealBought);
			}
			return(bought ? EnvoySpeech.DealSold : EnvoySpeech.DealNone);
		}

		/// <summary>
		/// Counts what the city's chests hold of each item, leaving out what's carried for something, and of what the
		/// Dvergr buy, how many the chests that keep it by name keep at most - leaving out overflow and chests it only
		/// passes through
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="held">Filled with how many of each item they hold, by prefab</param>
		/// <param name="capacity">Filled with how many of each item they keep at most, by prefab</param>
		private static void CountForEnvoyDeal(List<Container> chests, Dictionary<string, int> held, Dictionary<string, int> capacity)
		{
			HashSet<string> wares = new HashSet<string>();
			foreach (CityEnvoyTrade.Ware ware in CityEnvoyTrade.Bought)
			{
				wares.Add(ware.Prefab);
			}
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && !VikingItems.IsCarried(item))
					{
						QuestSim.Add(held, item.m_dropPrefab.name, item.m_stack);
					}
				}
			}
			foreach (KeyValuePair<string, int> keeps in KeptCapacity(chests, wares))
			{
				capacity[keeps.Key] = keeps.Value;
			}
		}

		/// <summary>
		/// Counts how many of each of some items the chests that keep it by name keep at most - leaving out overflow and
		/// chests it only passes through
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="items">The items' prefab names</param>
		/// <returns>How many of each the chests keep at most, by prefab, leaving out those no chest keeps</returns>
		private static Dictionary<string, int> KeptCapacity(List<Container> chests, HashSet<string> items)
		{
			Dictionary<string, int> capacity = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps == null)
				{
					continue;
				}
				Inventory store = chest.GetInventory();
				foreach (CityChests.Kept kept in keeps)
				{
					if (kept.Item == null || kept.Overflow || kept.Passing || !items.Contains(kept.Item))
					{
						continue;
					}
					QuestSim.Add(capacity, kept.Item, CityChests.Limit(keeps, kept, store.m_width * store.m_height, StackOf(kept.Item)));
				}
			}
			return(capacity);
		}

		/// <summary>
		/// Gets how many of an item make a stack
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>How many, or 1 for an item the game doesn't have</returns>
		private static int StackOf(string prefab)
		{
			GameObject found = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((found != null) ? found.GetComponent<ItemDrop>() : null);
			return((drop != null) ? Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize) : 1);
		}

		/// <summary>
		/// Takes some of an item out of the city's chests, taking each over to change what it holds, and leaving what's
		/// carried for something
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="wanted">How many to take</param>
		/// <returns>How many it took</returns>
		private static int TakeFromCity(List<Container> chests, string prefab, int wanted)
		{
			int taken = 0;
			foreach (Container chest in chests)
			{
				if (taken >= wanted)
				{
					break;
				}
				Inventory store = chest.GetInventory();
				List<ItemDrop.ItemData> found = store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == prefab && !VikingItems.IsCarried(stored));
				if (found.Count == 0)
				{
					continue;
				}
				chest.m_nview.ClaimOwnership();
				foreach (ItemDrop.ItemData item in found)
				{
					if (taken >= wanted)
					{
						break;
					}
					int took = Mathf.Min(wanted - taken, item.m_stack);
					store.RemoveItem(item, took);
					taken += took;
				}
			}
			return(taken);
		}

		/// <summary>
		/// Puts some of an item in the city's chests that keep it - those that keep it first, then overflow and those it
		/// only passes through - taking each over to change what it holds
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>How many it had room for</returns>
		private static int PutInCity(List<Container> chests, string prefab, int count)
		{
			GameObject found = ((ObjectDB.instance != null && count > 0) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((found != null) ? found.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(0);
			}
			ItemDrop.ItemData template = drop.m_itemData.Clone();
			template.m_dropPrefab = found;
			int stack = Mathf.Max(1, template.m_shared.m_maxStackSize);
			int put = 0;
			foreach (bool last in new[] { false, true })
			{
				foreach (Container chest in chests)
				{
					CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
					if (put >= count || keeps == null || CityChests.RanksLast(keeps, template) != last)
					{
						continue;
					}
					int room = Mathf.Min(count - put, CityChests.RoomIn(keeps, chest, template));
					if (room <= 0)
					{
						continue;
					}
					chest.m_nview.ClaimOwnership();
					Inventory store = chest.GetInventory();
					while (room > 0)
					{
						int amount = Mathf.Min(room, stack);
						if (!store.AddItem(found, amount))
						{
							room = 0;
							break;
						}
						room -= amount;
						put += amount;
					}
				}
			}
			return(put);
		}

		/// <summary>
		/// Describes items and how many of each for the log
		/// </summary>
		/// <param name="items">The items</param>
		/// <returns>Like "Wood x200, Resin x50", or "nothing"</returns>
		private static string DescribeDeal(List<KeyValuePair<string, int>> items)
		{
			if (items.Count == 0)
			{
				return("nothing");
			}
			return(string.Join(", ", items.ConvertAll((KeyValuePair<string, int> item) => item.Key + " x" + item.Value)));
		}

		/// <summary>
		/// Has the mage and the Merchant talk over their deal, a line each in turn, the mage first
		/// </summary>
		/// <param name="mage">The mage</param>
		/// <param name="talks">The talks to pick from</param>
		/// <returns>How long the talk takes, in seconds, 0 without the mage</returns>
		private float SayDeal(Character mage, string[][] talks)
		{
			if (mage == null)
			{
				return(0f);
			}
			string[] talk = LineMemory.ChooseFor(mage, talks, VikingSpeech.FirstLine);
			if (talk == null)
			{
				return(0f);
			}
			for (int i = 0; i < talk.Length; i++)
			{
				Character speaker = ((i % 2 == 0) ? mage : humanoid);
				string line = talk[i];
				Later(EnvoyDealTurn * i, () =>
				{
					if (speaker != null && !speaker.IsDead())
					{
						VikingSpeech.Say(speaker, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					}
				});
			}
			return(EnvoyDealTurn * talk.Length);
		}
	}
}
