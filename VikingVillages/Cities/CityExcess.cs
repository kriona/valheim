using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city sells as excess - the wood its wood chests have no room for, and the stone, feathers and resin past
	/// half their chest - to a Wandering Trader in town, or else on a Sell excess quest to the village through one of the
	/// hub's portals (see CITIES.md's Merchant). Its spare tar and linen thread it sells only in town
	/// </summary>
	internal static class CityExcess
	{
		/// <summary>
		/// What the city sells past what it keeps (see Kept)
		/// </summary>
		internal static readonly string[] Goods = { "Wood", "Stone", "Feathers", "Resin" };

		/// <summary>
		/// How many stacks half a chest holds
		/// </summary>
		internal const int HalfChestStacks = 12;

		/// <summary>
		/// The tar a Plains city gathers up to, on a quest when there's nothing else to go on (see
		/// VillageQuests.TarChoice), and how much of it it keeps when a player or a wandering merchant in town buys it -
		/// it never takes tar to sell on a Sell excess quest
		/// </summary>
		internal const string TarPrefab = "Tar";
		internal const int TarWanted = 400;
		internal const int TarKept = 200;

		/// <summary>
		/// The linen thread a city's Weaver spins until its chests are full (see VillageLife.MillWanted), and how much of it
		/// the city keeps for its gear when a player or a wandering merchant in town buys it - it's never taken on a Sell
		/// excess quest
		/// </summary>
		internal const string ThreadPrefab = "LinenThread";
		internal const int ThreadKept = 200;

		/// <summary>
		/// How much of their carry weight the Vikings on a Sell excess quest leave free for their food and the rest of
		/// what they pack
		/// </summary>
		internal const float PackRoom = 50f;

		/// <summary>
		/// Checks whether an item is one of Goods
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool IsGood(string prefab)
		{
			return(System.Array.IndexOf(Goods, prefab) >= 0);
		}

		/// <summary>
		/// Gets how many of an item the city keeps before selling the rest - as much wood as its chests keep, which its
		/// Woodcutters go on quests to fill (see CityNeeds.WantsWood), half a chest of each other of Goods, TarKept of tar,
		/// ThreadKept of linen thread, and all of anything else
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="maxStack">How many a stack holds</param>
		/// <param name="woodKept">The most wood the chests keeping it keep (see CityNeeds.KeptLimit), or 0 when none is
		/// loaded, to keep it all</param>
		/// <returns>How many</returns>
		internal static int Kept(string prefab, int maxStack, int woodKept)
		{
			if (prefab == TarPrefab)
			{
				return(TarKept);
			}
			if (prefab == ThreadPrefab)
			{
				return(ThreadKept);
			}
			if (prefab == CityNeeds.Wood)
			{
				return((woodKept > 0) ? woodKept : int.MaxValue);
			}
			return(IsGood(prefab) ? HalfChestStacks * Mathf.Max(1, maxStack) : int.MaxValue);
		}

		/// <summary>
		/// Works out how many of an item the city has to sell - what its chests hold past what it keeps (see Kept)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="held">How many its chests hold</param>
		/// <param name="maxStack">How many a stack holds</param>
		/// <param name="woodKept">The most wood the chests keeping it keep (see Kept)</param>
		/// <returns>How many</returns>
		internal static int Excess(string prefab, int held, int maxStack, int woodKept)
		{
			int kept = Kept(prefab, maxStack, woodKept);
			return((held > kept) ? held - kept : 0);
		}

		/// <summary>
		/// The meads the Merchant sells players and the Dvergr envoy, a Plains city's and a harbor's alike, since neither's
		/// Brewery keeps the other's healing mead. The poison resistance mead isn't one, since the city keeps it for its
		/// Vikings going on quests (see CityBrewing.PoisonMead)
		/// </summary>
		internal static readonly string[] MeadsSold = { CityBrewing.HealingMead, CityBrewing.HarborHealingMead, CityBrewing.StaminaMead };

		/// <summary>
		/// Checks whether an item is one of MeadsSold
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool SellsMead(string prefab)
		{
			return(System.Array.IndexOf(MeadsSold, prefab) >= 0);
		}

		/// <summary>
		/// Works out how many of a mead the Merchant has to sell - what the Brewery's mead chest holds past the
		/// share of what it keeps that the Merchant buys up to (see CityBuying.Wanted)
		/// </summary>
		/// <param name="prefab">The mead's prefab name</param>
		/// <param name="held">How many the Brewery's mead chest holds</param>
		/// <param name="capacity">How many it keeps at most, or 0 when it isn't loaded, to sell none</param>
		/// <returns>How many</returns>
		internal static int MeadExcess(string prefab, int held, int capacity)
		{
			if (!SellsMead(prefab) || capacity <= 0)
			{
				return(0);
			}
			return(Mathf.Max(0, held - (int)(capacity * CityBuying.FillShare)));
		}

		/// <summary>
		/// Shares what a Sell excess quest takes along among its Vikings - each in turn taking as much of each good, in
		/// order, as their carry weight leaves room for
		/// </summary>
		/// <param name="goods">What there is to sell, each item and how many, in order</param>
		/// <param name="weights">What one of each item weighs</param>
		/// <param name="rooms">How much more each Viking can carry</param>
		/// <returns>What each Viking takes, in the order of rooms</returns>
		internal static List<List<KeyValuePair<string, int>>> Share(List<KeyValuePair<string, int>> goods, Dictionary<string, float> weights, List<float> rooms)
		{
			List<List<KeyValuePair<string, int>>> shares = new List<List<KeyValuePair<string, int>>>();
			Dictionary<string, int> left = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> good in goods)
			{
				left[good.Key] = good.Value;
			}
			foreach (float startRoom in rooms)
			{
				List<KeyValuePair<string, int>> share = new List<KeyValuePair<string, int>>();
				float room = startRoom;
				foreach (KeyValuePair<string, int> good in goods)
				{
					float weight = (weights.TryGetValue(good.Key, out float each) ? Mathf.Max(0.01f, each) : 1f);
					int take = Mathf.Min(left[good.Key], Mathf.Max(0, Mathf.FloorToInt(room / weight)));
					if (take <= 0)
					{
						continue;
					}
					share.Add(new KeyValuePair<string, int>(good.Key, take));
					left[good.Key] -= take;
					room -= take * weight;
				}
				shares.Add(share);
			}
			return(shares);
		}

		/// <summary>
		/// Lists what a city has to sell, from its chests (see Excess)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Each good it has past what it keeps, and how many</returns>
		internal static List<KeyValuePair<string, int>> Of(Village village)
		{
			Dictionary<string, int> held = new Dictionary<string, int>();
			Dictionary<string, int> stacks = new Dictionary<string, int>();
			List<Container> chests = VillageLife.VillageChests(village);
			int woodKept = CityNeeds.KeptLimit(chests, CityNeeds.Wood);
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string name = ((item.m_dropPrefab != null && !VikingItems.IsCarried(item)) ? item.m_dropPrefab.name : null);
					if (name != null && IsGood(name))
					{
						QuestSim.Add(held, name, item.m_stack);
						stacks[name] = item.m_shared.m_maxStackSize;
					}
				}
			}
			List<KeyValuePair<string, int>> excess = new List<KeyValuePair<string, int>>();
			foreach (string good in Goods)
			{
				int sold = (held.TryGetValue(good, out int count) ? Excess(good, count, stacks[good], woodKept) : 0);
				if (sold > 0)
				{
					excess.Add(new KeyValuePair<string, int>(good, sold));
				}
			}
			return(excess);
		}
	}
}
