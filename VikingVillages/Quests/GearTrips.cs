using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's or village's trips to Haldor for its vikings' Dverger circlets, strength belts and pockets
	/// (see QUESTS.md's Trips to Haldor for Gear) - what of its coins and treasure they spend, what they wait for,
	/// whether pockets or circlets and belts are bought next, and when it goes for coins to pay for them
	/// </summary>
	internal static class GearTrips
	{
		/// <summary>
		/// How long after its last quest for coins came back a village goes for more to pay for gear, as a share of a day -
		/// a trip for coins takes most of a day and a village sends out one quest at a time, so its vikings are home about
		/// every other day
		/// </summary>
		internal const float VillageCoinRest = 1f;

		/// <summary>
		/// Checks whether a quest buys gear for the vikings - circlets, strength belts, or wider or deeper pockets
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool BuysGear(QuestKind kind)
		{
			return(kind == QuestKind.BuyCirclet || kind == QuestKind.BuyBelt || ResourceBook.BuysPockets(kind));
		}

		/// <summary>
		/// Gets the coins kept back from the trips for gear. A city keeps back those it keeps for spice (see
		/// CitySpice.CoinReserve) and those it keeps for food (see CityBuying.CoinReserve), or in place of the food's what a
		/// Harvest Festival's fireworks cost at the most when that's more, since it only holds one once its chests have the
		/// coins for them past the spice's (see CityCelebration.CanPrepareHarvest). A village keeps back
		/// none - what else it buys, its goal's Ymir flesh and its barrels' hoops, costs less than any gear and is picked
		/// ahead of it, and it pays for food with its goods to spare too (see FoodTrade.GoodsToSpend)
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <returns>The coins</returns>
		internal static int Reserve(bool city)
		{
			return(city ? CitySpice.CoinReserve + System.Math.Max(CityBuying.CoinReserve, CityCelebration.MostCost(CityCelebration.ShowSize(false))) : 0);
		}

		/// <summary>
		/// Works out what a city or village can spend on gear - its coins and spare treasure past Reserve
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="coins">The coins in its chests</param>
		/// <param name="treasure">What the treasure in its chests sells for, less what a city keeps of it (see
		/// CityTreasury.ToSell)</param>
		/// <returns>The coins it can spend</returns>
		internal static int Budget(bool city, int coins, int treasure)
		{
			return(System.Math.Max(0, coins + treasure - Reserve(city)));
		}

		/// <summary>
		/// Works out what a city or village can spend on gear (see Budget) by what its chests hold
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="holdings">What its chests hold</param>
		/// <returns>The coins it can spend</returns>
		internal static int BudgetOf(bool city, VillageHoldings holdings)
		{
			int coins = holdings.Count(ResourceBook.Coins);
			if (city)
			{
				return(Budget(true, coins, CityFoodTrips.PurseOf(holdings) - coins));
			}
			Dictionary<string, int> treasures = new Dictionary<string, int>();
			foreach (string treasure in ResourceBook.Treasure)
			{
				treasures[treasure] = holdings.Count(treasure);
			}
			return(Budget(false, coins, FoodTrade.PurseValue(treasures)));
		}

		/// <summary>
		/// Works out the coins a trip for gear may take from the chests, leaving Reserve there in coins, with treasure
		/// making up the rest of what it pays (see HaldorTrade.Payment)
		/// </summary>
		/// <param name="city">Whether it's from a city</param>
		/// <param name="coins">The coins in its chests</param>
		/// <returns>The coins it may take</returns>
		internal static int CoinsToTake(bool city, int coins)
		{
			return(System.Math.Max(0, coins - Reserve(city)));
		}

		/// <summary>
		/// Works out what purchases cost in all
		/// </summary>
		/// <param name="buys">What's bought, each item and how many</param>
		/// <param name="priceOf">Gets what one costs, by item</param>
		/// <returns>The coins, int.MaxValue when it's more than that or a price isn't known</returns>
		internal static int Cost(List<KeyValuePair<string, int>> buys, System.Func<string, int> priceOf)
		{
			long cost = 0L;
			foreach (KeyValuePair<string, int> buy in buys)
			{
				cost += (long)buy.Value * priceOf(buy.Key);
			}
			return((int)System.Math.Min(int.MaxValue, cost));
		}

		/// <summary>
		/// Works out how many of something from Haldor a city or village still has to buy - one for each viking who lacks
		/// it, less the spare ones those vikings would take up themselves, so a spare no one takes up never stands in for
		/// one
		/// </summary>
		/// <param name="lacking">How many of its vikings lack it</param>
		/// <param name="takers">How many of those would take up a spare one</param>
		/// <param name="spares">How many spare ones they can get</param>
		/// <returns>How many</returns>
		internal static int Missing(int lacking, int takers, int spares)
		{
			return(System.Math.Max(0, lacking - System.Math.Min(takers, spares)));
		}

		/// <summary>
		/// Checks whether pockets are what's bought next rather than circlets and belts - when some of the vikings lack
		/// them and circlets or belts were bought last, so they take turns and the coins go to both
		/// </summary>
		/// <param name="gearAt">When circlets or belts were last bought, or 0 for never</param>
		/// <param name="pocketsAt">When pockets were last bought, or 0 for never</param>
		/// <param name="wanted">Whether any of the vikings at home lack pockets</param>
		/// <returns>True when they are</returns>
		internal static bool PocketsNext(long gearAt, long pocketsAt, bool wanted)
		{
			return(wanted && gearAt > pocketsAt);
		}

		/// <summary>
		/// Works out why a city or village doesn't go to Haldor for gear now, though it has the coins
		/// </summary>
		/// <param name="foodLow">Whether it's low on food</param>
		/// <param name="firstWaits">Whether a quest a city puts ahead of its goal waits for its Adventurers (see
		/// VillageQuests.AdventurersNeeded), never in a village</param>
		/// <param name="spending">Whether another trip that takes coins or treasure along hasn't left with them yet</param>
		/// <returns>Why, for the log, or "" when it can go</returns>
		internal static string WhyWait(bool foodLow, bool firstWaits, bool spending)
		{
			if (foodLow)
			{
				return("the village is low on food, so it keeps its coins and vikings for food");
			}
			if (firstWaits)
			{
				return("a quest the city puts first, like buying spice, barley or fireworks, waits for its Adventurers");
			}
			return(spending ? "another trip hasn't left with its coins or treasure yet" : "");
		}

		/// <summary>
		/// Gets how long a city or village rests after its last quest for coins before it goes for more to pay for gear, as
		/// a share of a day
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <returns>The share of a day</returns>
		internal static float CoinRest(bool city)
		{
			return(city ? QuestRules.RestBetween : VillageCoinRest);
		}

		/// <summary>
		/// Checks whether a city or village goes on a quest for coins now, short of them for gear - one at a time, resting
		/// after the last (see CoinRest), never while a quest a city puts ahead of its goal waits for its Adventurers, and
		/// never while it's low on food, but for a city with fewer coins than it keeps back for food and spice
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="foodLow">Whether it's low on food</param>
		/// <param name="firstWaits">Whether a quest a city puts ahead of its goal waits for its Adventurers</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="coinsOut">Whether a quest for coins is already out</param>
		/// <param name="rested">Whether it has rested since the last quest for coins came back</param>
		/// <returns>True when it does</returns>
		internal static bool GoesForCoins(bool city, bool foodLow, bool firstWaits, int coins, bool coinsOut, bool rested)
		{
			if (firstWaits || coinsOut || !rested)
			{
				return(false);
			}
			return(!foodLow || (city && CitySpice.PastReserve(coins) < CityBuying.CoinReserve));
		}

		/// <summary>
		/// Checks whether a city or village is short of coins for something from Haldor - a city for pockets until it can
		/// pay for all of those its vikings lack, and for anything else, or in a village, until it can pay for one
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="pockets">Whether it's wider or deeper pockets</param>
		/// <param name="coins">The coins it can spend (see Budget)</param>
		/// <param name="price">What one costs, in coins</param>
		/// <param name="lacking">How many it still has to buy</param>
		/// <returns>True when it is, false when it has none to buy</returns>
		internal static bool ShortOfCoins(bool city, bool pockets, int coins, int price, int lacking)
		{
			long paidFor = ((city && pockets) ? lacking : 1);
			return(lacking > 0 && coins < price * paidFor);
		}

		/// <summary>
		/// Checks whether a city whose vikings lack pockets looks for a second quest for coins, to run beside the one
		/// that's out - never while it's low on food or a quest it puts ahead of its goal waits for its Adventurers, and
		/// once it has rested since the last quest for coins came back
		/// </summary>
		/// <param name="foodLow">Whether it's low on food</param>
		/// <param name="firstWaits">Whether a quest it puts ahead of its goal waits for its Adventurers</param>
		/// <param name="coinsOut">How many quests for coins are out or waiting to set out</param>
		/// <param name="rested">Whether it has rested since the last quest for coins came back</param>
		/// <returns>True when it does</returns>
		internal static bool GoesForMoreCoins(bool foodLow, bool firstWaits, int coinsOut, bool rested)
		{
			return(coinsOut == 1 && !foodLow && !firstWaits && rested);
		}

		/// <summary>
		/// Checks whether a second quest for coins leaves enough Adventurers free for the city's other quests - as many as
		/// the largest of those waiting for them takes, and always one for the Merchant's next trip
		/// </summary>
		/// <param name="staying">How many free Adventurers it leaves home</param>
		/// <param name="waiting">How many Adventurers each of the quests waiting takes</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesEnough(int staying, IEnumerable<int> waiting)
		{
			int kept = 1;
			foreach (int party in waiting)
			{
				kept = System.Math.Max(kept, party);
			}
			return(staying >= kept);
		}
	}
}
