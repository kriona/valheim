using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a player sold a city's shop while its window is open, which they can buy back at what they were paid until
	/// they close it - kept by the window and, to check a buy back, by the Merchant's owner (see TraderWindow and
	/// VillageLife.RPC_ShopBuyBack)
	/// </summary>
	/// <remarks>
	/// Each item's sales are added together, and buying some back costs their share of what was paid, rounded up (see
	/// Cost), so buying them back a few at a time costs at least what selling them paid, and buying the last of them
	/// back costs exactly what's left
	/// </remarks>
	internal class ShopBuyBacks
	{
		/// <summary>
		/// One item's sales - how many are left to buy back, and what's left of what they paid
		/// </summary>
		private class Lot
		{
			public int Count;
			public int Paid;
		}

		/// <summary>
		/// The items' sales, by prefab
		/// </summary>
		private readonly Dictionary<string, Lot> lots = new Dictionary<string, Lot>();

		/// <summary>
		/// When the player was last heard from with the window open, in Time.time seconds - kept by the Merchant's owner,
		/// which forgets the sales of a player not heard from for a while
		/// </summary>
		public float Touched;

		/// <summary>
		/// Notes a sale
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many were sold</param>
		/// <param name="paid">What it paid</param>
		public void Add(string prefab, int count, int paid)
		{
			if (string.IsNullOrEmpty(prefab) || count <= 0)
			{
				return;
			}
			if (!lots.TryGetValue(prefab, out Lot lot))
			{
				lot = new Lot();
				lots[prefab] = lot;
			}
			lot.Count += count;
			lot.Paid += System.Math.Max(0, paid);
		}

		/// <summary>
		/// Counts how many of an item can be bought back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>How many</returns>
		public int Count(string prefab)
		{
			return((prefab != null && lots.TryGetValue(prefab, out Lot lot)) ? lot.Count : 0);
		}

		/// <summary>
		/// Works out what buying back a number of an item costs - their share of what's left of what the sales paid,
		/// rounded up
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>The coins, or -1 when fewer than that many can be bought back</returns>
		public int Cost(string prefab, int count)
		{
			if (count <= 0 || prefab == null || !lots.TryGetValue(prefab, out Lot lot) || count > lot.Count)
			{
				return(-1);
			}
			return((int)((lot.Paid * (long)count + lot.Count - 1) / lot.Count));
		}

		/// <summary>
		/// Works out the most of an item a number of coins buys back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="coins">The coins</param>
		/// <returns>How many</returns>
		public int MostAffordable(string prefab, int coins)
		{
			int most = Count(prefab);
			while (most > 0 && Cost(prefab, most) > coins)
			{
				most--;
			}
			return(most);
		}

		/// <summary>
		/// Takes a number of an item off what can be bought back, once it's bought back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>What it cost, or -1 when fewer than that many can be bought back</returns>
		public int Take(string prefab, int count)
		{
			int cost = Cost(prefab, count);
			if (cost < 0)
			{
				return(-1);
			}
			Lot lot = lots[prefab];
			lot.Count -= count;
			lot.Paid -= cost;
			if (lot.Count <= 0)
			{
				lots.Remove(prefab);
			}
			return(cost);
		}

		/// <summary>
		/// Forgets an item's sales
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		public void Remove(string prefab)
		{
			if (prefab != null)
			{
				lots.Remove(prefab);
			}
		}

		/// <summary>
		/// Forgets every sale
		/// </summary>
		public void Clear()
		{
			lots.Clear();
		}

		/// <summary>
		/// Lists the items that can be bought back
		/// </summary>
		/// <returns>Their prefabs</returns>
		public List<string> Prefabs()
		{
			return(new List<string>(lots.Keys));
		}
	}
}
