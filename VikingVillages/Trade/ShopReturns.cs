using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a player sold a city's shop, or bought from it, while its window is open, which they can trade back for the
	/// coins it went for until they close it - kept by the window and, to check a trade back, by the Merchant's owner
	/// (see TraderWindow and VillageLife.RPC_ShopBuyBack and RPC_ShopSellBack)
	/// </summary>
	/// <remarks>
	/// Each item's trades are added together, and trading some back goes for their share of the coins - rounded up when
	/// the player pays (see Cost) and down when they're paid (see Refund) - so trading them back a few at a time never
	/// makes the player coins, and trading back the last of them goes for exactly what's left
	/// </remarks>
	internal class ShopReturns
	{
		/// <summary>
		/// One item's trades - how many are left to trade back, and what's left of the coins they went for
		/// </summary>
		private class Lot
		{
			public int Count;
			public int Coins;
		}

		/// <summary>
		/// The items' trades, by prefab
		/// </summary>
		private readonly Dictionary<string, Lot> lots = new Dictionary<string, Lot>();

		/// <summary>
		/// When the player was last heard from with the window open, in Time.time seconds - kept by the Merchant's owner,
		/// which forgets the trades of a player not heard from for a while
		/// </summary>
		public float Touched;

		/// <summary>
		/// Notes a trade
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many were traded</param>
		/// <param name="coins">The coins they went for</param>
		public void Add(string prefab, int count, int coins)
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
			lot.Coins += System.Math.Max(0, coins);
		}

		/// <summary>
		/// Counts how many of an item can be traded back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>How many</returns>
		public int Count(string prefab)
		{
			return((prefab != null && lots.TryGetValue(prefab, out Lot lot)) ? lot.Count : 0);
		}

		/// <summary>
		/// Works out what buying back a number of an item the player sold costs - their share of what's left of the
		/// coins, rounded up
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>The coins, or -1 when fewer than that many can be traded back</returns>
		public int Cost(string prefab, int count)
		{
			return(Share(prefab, count, true));
		}

		/// <summary>
		/// Works out what selling back a number of an item the player bought pays - their share of what's left of the
		/// coins, rounded down
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>The coins, or -1 when fewer than that many can be traded back</returns>
		public int Refund(string prefab, int count)
		{
			return(Share(prefab, count, false));
		}

		/// <summary>
		/// Works out a number of an item's share of what's left of the coins - all that's left for the last of them
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="up">Whether it's rounded up, or else down</param>
		/// <returns>The coins, or -1 when fewer than that many can be traded back</returns>
		private int Share(string prefab, int count, bool up)
		{
			if (count <= 0 || prefab == null || !lots.TryGetValue(prefab, out Lot lot) || count > lot.Count)
			{
				return(-1);
			}
			return((int)((lot.Coins * (long)count + (up ? lot.Count - 1 : 0)) / lot.Count));
		}

		/// <summary>
		/// Works out the most of an item the player sold a number of coins buys back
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
		/// Takes a number of an item the player sold off what can be traded back, once they've bought it back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>What it cost, or -1 when fewer than that many can be traded back</returns>
		public int Take(string prefab, int count)
		{
			return(TakeShare(prefab, count, Cost(prefab, count)));
		}

		/// <summary>
		/// Takes a number of an item the player bought off what can be traded back, once they've sold it back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <returns>What it paid, or -1 when fewer than that many can be traded back</returns>
		public int TakeRefund(string prefab, int count)
		{
			return(TakeShare(prefab, count, Refund(prefab, count)));
		}

		/// <summary>
		/// Takes a number of an item, and the coins they went back for, off what can be traded back
		/// </summary>
		/// <param name="prefab">The item's prefab</param>
		/// <param name="count">How many</param>
		/// <param name="coins">The coins, or -1 when they can't be traded back</param>
		/// <returns>The coins</returns>
		private int TakeShare(string prefab, int count, int coins)
		{
			if (coins < 0)
			{
				return(-1);
			}
			Lot lot = lots[prefab];
			lot.Count -= count;
			lot.Coins -= coins;
			if (lot.Count <= 0)
			{
				lots.Remove(prefab);
			}
			return(coins);
		}

		/// <summary>
		/// Forgets an item's trades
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
		/// Forgets every trade
		/// </summary>
		public void Clear()
		{
			lots.Clear();
		}

		/// <summary>
		/// Lists the items that can be traded back
		/// </summary>
		/// <returns>Their prefabs</returns>
		public List<string> Prefabs()
		{
			return(new List<string>(lots.Keys));
		}
	}
}
