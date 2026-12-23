using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's trips to Haldor for its Vikings' Dverger circlets, strength belts and pockets (see
	/// CITIES.md's Quests) - what of its coins and treasure they spend, what they wait for, whether pockets or circlets
	/// and belts are bought next, and when it goes for coins to pay for them
	/// </summary>
	internal static class CityGearTrips
	{
		/// <summary>
		/// Checks whether a quest buys gear for the city's vikings - circlets, strength belts, or wider or deeper pockets
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>True when it does</returns>
		internal static bool BuysGear(QuestKind kind)
		{
			return(kind == QuestKind.BuyCirclet || kind == QuestKind.BuyBelt || ResourceBook.BuysPockets(kind));
		}

		/// <summary>
		/// Gets the coins a city keeps back from its trips for gear - those it keeps back for food (see
		/// CityBuying.CoinReserve), or what a Harvest Festival's fireworks cost at the most when that's more, since the
		/// city only holds one once its chests have the coins for them (see CityCelebration.CanPrepareHarvest)
		/// </summary>
		/// <returns>The coins</returns>
		internal static int Reserve()
		{
			return(System.Math.Max(CityBuying.CoinReserve, CityCelebration.MostCost(CityCelebration.ShowSize(false))));
		}

		/// <summary>
		/// Works out what a city can spend on gear - its coins and spare treasure (see CityTreasury.ToSell) past Reserve
		/// </summary>
		/// <param name="coins">The coins in its chests</param>
		/// <param name="treasure">What the spare treasure in its chests sells for</param>
		/// <returns>The coins it can spend</returns>
		internal static int Budget(int coins, int treasure)
		{
			return(System.Math.Max(0, coins + treasure - Reserve()));
		}

		/// <summary>
		/// Works out the coins a trip for gear may take from a city's chests, leaving Reserve there in coins, with
		/// treasure making up the rest of what it pays (see CityFoodTrips.Payment)
		/// </summary>
		/// <param name="coins">The coins in its chests</param>
		/// <returns>The coins it may take</returns>
		internal static int CoinsToTake(int coins)
		{
			return(System.Math.Max(0, coins - Reserve()));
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
		/// it, less the spare ones it holds
		/// </summary>
		/// <param name="lacking">How many of its vikings lack it</param>
		/// <param name="held">How many it holds in all, those its vikings have for themselves included</param>
		/// <param name="owners">How many of its vikings have one for themselves</param>
		/// <returns>How many</returns>
		internal static int Missing(int lacking, int held, int owners)
		{
			return(System.Math.Max(0, lacking - System.Math.Max(0, held - owners)));
		}

		/// <summary>
		/// Checks whether pockets are what a city buys next rather than circlets and belts - when some of its vikings lack
		/// them and it bought circlets or belts last, so they take turns and the coins go to both
		/// </summary>
		/// <param name="gearAt">When it last bought circlets or belts, or 0 for never</param>
		/// <param name="pocketsAt">When it last bought pockets, or 0 for never</param>
		/// <param name="wanted">Whether any of its vikings at home lack pockets</param>
		/// <returns>True when they are</returns>
		internal static bool PocketsNext(long gearAt, long pocketsAt, bool wanted)
		{
			return(wanted && gearAt > pocketsAt);
		}

		/// <summary>
		/// Works out why a city doesn't go to Haldor for gear now, though it has the coins
		/// </summary>
		/// <param name="foodLow">Whether it's low on food</param>
		/// <param name="firstWaits">Whether a quest it puts ahead of its goal waits for its Adventurers (see
		/// VillageQuests.AdventurersNeeded)</param>
		/// <param name="spending">Whether another trip that takes coins or treasure along hasn't left with them yet</param>
		/// <returns>Why, for the log, or "" when it can go</returns>
		internal static string WhyWait(bool foodLow, bool firstWaits, bool spending)
		{
			if (foodLow)
			{
				return("the city is low on food, so it keeps its coins for food");
			}
			if (firstWaits)
			{
				return("a quest the city puts first, like buying barley or fireworks, waits for its Adventurers");
			}
			return(spending ? "another trip hasn't left with its coins or treasure yet" : "");
		}

		/// <summary>
		/// Checks whether a city goes on a quest for coins now, short of them for gear - one at a time, resting after the
		/// last so the quests below it get their turn, never while a quest it puts ahead of its goal waits for its
		/// Adventurers, and while it's low on food only when it has fewer coins than it keeps back for food
		/// </summary>
		/// <param name="foodLow">Whether it's low on food</param>
		/// <param name="firstWaits">Whether a quest it puts ahead of its goal waits for its Adventurers</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="coinsOut">Whether a quest for coins is already out</param>
		/// <param name="rested">Whether it has rested since the last quest for coins came back</param>
		/// <returns>True when it does</returns>
		internal static bool GoesForCoins(bool foodLow, bool firstWaits, int coins, bool coinsOut, bool rested)
		{
			if (firstWaits || coinsOut || !rested)
			{
				return(false);
			}
			return(!foodLow || coins < CityBuying.CoinReserve);
		}
	}
}
