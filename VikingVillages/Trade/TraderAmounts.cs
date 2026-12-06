using System.Globalization;

namespace VikingVillages
{
	/// <summary>
	/// What a number of a wandering merchant's ware costs or pays, from the price of its set - buying rounding up and
	/// selling rounding down, so buying a set one at a time and selling it back one at a time never makes coins (see
	/// TraderWindow and TraderAmountPicker)
	/// </summary>
	internal static class TraderAmounts
	{
		/// <summary>
		/// Works out what buying a number of an item costs - its share of the set's price, rounded up
		/// </summary>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set costs</param>
		/// <param name="count">How many are bought</param>
		/// <returns>The coins</returns>
		internal static int BuyCost(int set, int price, int count)
		{
			long each = System.Math.Max(1, set);
			return((int)((System.Math.Max(0, count) * (long)System.Math.Max(0, price) + each - 1) / each));
		}

		/// <summary>
		/// Works out what selling a number of an item pays - its share of the set's price, rounded down
		/// </summary>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set pays</param>
		/// <param name="count">How many are sold</param>
		/// <returns>The coins</returns>
		internal static int SalePay(int set, int price, int count)
		{
			return((int)(System.Math.Max(0, count) * (long)System.Math.Max(0, price) / System.Math.Max(1, set)));
		}

		/// <summary>
		/// Works out the most of an item a number of coins buys
		/// </summary>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set costs</param>
		/// <param name="coins">The coins</param>
		/// <returns>How many</returns>
		internal static int MostAffordable(int set, int price, int coins)
		{
			if (price <= 0)
			{
				return(int.MaxValue);
			}
			return((int)System.Math.Min(int.MaxValue, System.Math.Max(0, coins) * (long)System.Math.Max(1, set) / price));
		}

		/// <summary>
		/// Works out the fewest of an item worth selling - enough to pay at least a coin
		/// </summary>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set pays</param>
		/// <returns>How many</returns>
		internal static int LeastSale(int set, int price)
		{
			int each = System.Math.Max(1, set);
			if (price <= 0)
			{
				return(each);
			}
			return(System.Math.Max(1, (each + price - 1) / price));
		}

		/// <summary>
		/// Writes what one of an item costs - a whole number, or up to two decimals for what costs less than a coin each
		/// or a part of one more
		/// </summary>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set costs</param>
		/// <returns>The price</returns>
		internal static string Each(int set, int price)
		{
			int each = System.Math.Max(1, set);
			if (price % each == 0)
			{
				return((price / each).ToString(CultureInfo.InvariantCulture));
			}
			return(((double)price / each).ToString("0.##", CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Works out how many of an item a city's shop buys - as many as the city wants, its coins pay for at a
		/// wandering merchant's price for a sale (see SalePay) and its Merchant has room to carry
		/// </summary>
		/// <param name="wanted">How many the city wants</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="set">How many a set is</param>
		/// <param name="price">What a set costs</param>
		/// <param name="room">How many of the item the Merchant has room to carry</param>
		/// <returns>How many</returns>
		internal static int ShopWanted(int wanted, int coins, int set, int price, int room)
		{
			int count = System.Math.Min(wanted, room);
			if (price > 0)
			{
				count = (int)System.Math.Min(count, System.Math.Max(0, coins) * (long)System.Math.Max(1, set) / price);
			}
			return(System.Math.Max(0, count));
		}
	}
}
