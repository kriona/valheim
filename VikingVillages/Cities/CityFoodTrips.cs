using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's trips to trade for food at a Plains village while it's low on food (see CITIES.md's Quests) - which of
	/// its own meals the Merchant goes for, what they pay with, and whether that trip or the one for barley goes first
	/// </summary>
	/// <remarks>
	/// It's paid for with any of the city's coins, those kept back for food among them, and with the treasure it sells
	/// (see CityTreasury.ToSell), never with its wood, stone and other goods, which it sells for coins (see CityExcess).
	/// The village they go to gives nothing up, as on any trip to trade at a village (see FoodTrade)
	/// </remarks>
	internal static class CityFoodTrips
	{
		/// <summary>
		/// The meals a trip goes for - the city's own, which its Vikings keep up (see CityFood)
		/// </summary>
		internal static readonly string[] Meals = { "OnionSoup", "CookedLoxMeat", "LoxPie", "Bread" };

		/// <summary>
		/// The fewest meals a trip is worth, a stack of onion soup
		/// </summary>
		internal const int MealsLeast = 10;

		/// <summary>
		/// How much barley makes a meal, for weighing a trip for barley against one for meals - 10 of its flour make the
		/// dough for 2 loaves of bread, and a barley sown grows back with one more to grind
		/// </summary>
		internal const float BarleyPerMeal = 5f;

		/// <summary>
		/// One of the city's meals a trip could go for - its prefab name, how many the city's Vikings eat in a day, how
		/// many the city has, those on their way home included, and what one costs in coins
		/// </summary>
		internal struct Meal
		{
			public string Prefab;
			public float PerDay;
			public int Held;
			public int Price;
		}

		/// <summary>
		/// Works out what a trip goes for - a meal at a time of the one the city has the fewest days of, until it has the
		/// meals the city lacks or the purse pays for no more
		/// </summary>
		/// <param name="lacking">How many meals the city lacks (see CityWorkOrders.MealsToBuy)</param>
		/// <param name="purse">What the city can pay, in coins</param>
		/// <param name="meals">The meals, in the order that settles a tie</param>
		/// <returns>Each meal's prefab name and how many, in the order of the meals, none when it can pay for none</returns>
		internal static List<KeyValuePair<string, int>> Basket(int lacking, int purse, List<Meal> meals)
		{
			int[] counts = new int[meals.Count];
			int left = purse;
			for (int bought = 0; bought < lacking; bought++)
			{
				int shortest = -1;
				float fewest = float.MaxValue;
				for (int i = 0; i < meals.Count; i++)
				{
					if (meals[i].PerDay <= 0f || Mathf.Max(1, meals[i].Price) > left)
					{
						continue;
					}
					float days = (meals[i].Held + counts[i]) / meals[i].PerDay;
					if (days < fewest)
					{
						shortest = i;
						fewest = days;
					}
				}
				if (shortest < 0)
				{
					break;
				}
				counts[shortest]++;
				left -= Mathf.Max(1, meals[shortest].Price);
			}
			List<KeyValuePair<string, int>> basket = new List<KeyValuePair<string, int>>();
			for (int i = 0; i < counts.Length; i++)
			{
				if (counts[i] > 0)
				{
					basket.Add(new KeyValuePair<string, int>(meals[i].Prefab, counts[i]));
				}
			}
			return(basket);
		}

		/// <summary>
		/// Trims what a trip goes for to what its purse pays for and its carrier has room to carry home, taking from
		/// whichever meal there's the most of
		/// </summary>
		/// <param name="basket">What it goes for, each meal and how many</param>
		/// <param name="purse">What its purse is worth, in coins</param>
		/// <param name="space">The room its carrier has</param>
		/// <param name="priceOf">What each meal costs, by prefab name</param>
		/// <param name="weightOf">What each meal weighs</param>
		/// <param name="stackOf">How many of each meal make a stack</param>
		/// <returns>What it goes for, none when it can pay for or carry none</returns>
		internal static List<KeyValuePair<string, int>> Trim(List<KeyValuePair<string, int>> basket, int purse, CarrySpace space, System.Func<string, int> priceOf, System.Func<string, float> weightOf, System.Func<string, int> stackOf)
		{
			List<KeyValuePair<string, int>> trimmed = new List<KeyValuePair<string, int>>(basket);
			while (trimmed.Count > 0)
			{
				int cost = 0;
				float weight = 0f;
				int slots = 0;
				int most = 0;
				for (int i = 0; i < trimmed.Count; i++)
				{
					int count = trimmed[i].Value;
					int stack = Mathf.Max(1, stackOf(trimmed[i].Key));
					cost += count * Mathf.Max(1, priceOf(trimmed[i].Key));
					weight += count * weightOf(trimmed[i].Key);
					slots += (count + stack - 1) / stack;
					most = ((count > trimmed[most].Value) ? i : most);
				}
				if (cost <= purse && weight <= space.WeightRoom && slots <= space.FreeSlots)
				{
					break;
				}
				if (trimmed[most].Value <= 1)
				{
					trimmed.RemoveAt(most);
				}
				else
				{
					trimmed[most] = new KeyValuePair<string, int>(trimmed[most].Key, trimmed[most].Value - 1);
				}
			}
			return(trimmed);
		}

		/// <summary>
		/// Works out what a trip takes along to pay with - coins first, then as few pieces of treasure as make up what
		/// they don't pay for
		/// </summary>
		/// <param name="cost">What it's to pay, in coins</param>
		/// <param name="purse">The coins and treasure the city can spend, by prefab name</param>
		/// <param name="valueOf">What a piece of each treasure sells for</param>
		/// <returns>What it takes along, each item and how many</returns>
		internal static List<KeyValuePair<string, int>> Payment(int cost, Dictionary<string, int> purse, System.Func<string, int> valueOf)
		{
			List<KeyValuePair<string, int>> payment = new List<KeyValuePair<string, int>>();
			int coins = Mathf.Min(cost, CityLedger.Get(purse, ResourceBook.Coins));
			if (coins > 0)
			{
				payment.Add(new KeyValuePair<string, int>(ResourceBook.Coins, coins));
			}
			int left = cost - coins;
			foreach (string treasure in ResourceBook.Treasure)
			{
				int value = valueOf(treasure);
				if (left <= 0 || value <= 0)
				{
					continue;
				}
				int pieces = Mathf.Min(CityLedger.Get(purse, treasure), (left + value - 1) / value);
				if (pieces > 0)
				{
					payment.Add(new KeyValuePair<string, int>(treasure, pieces));
					left -= pieces * value;
				}
			}
			return(payment);
		}

		/// <summary>
		/// Checks whether a trip for barley goes ahead of one for meals, both going with the city's one Merchant - when it
		/// brings home as much food for the time it takes, or more, each BarleyPerMeal of barley counting as a meal
		/// </summary>
		/// <param name="barley">How much barley it would buy</param>
		/// <param name="barleySeconds">How long the trip for it takes, in seconds</param>
		/// <param name="meals">How many meals the other trip would buy</param>
		/// <param name="mealSeconds">How long that one takes, in seconds</param>
		/// <returns>True when the barley goes first</returns>
		internal static bool BarleyFirst(int barley, float barleySeconds, int meals, float mealSeconds)
		{
			return(barley / BarleyPerMeal * mealSeconds >= meals * barleySeconds);
		}

		/// <summary>
		/// Works out what a city's trip for food goes for (see Basket), by its ledger
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="lacking">How many meals it lacks</param>
		/// <param name="purse">What it can pay, in coins (see PurseOf)</param>
		/// <returns>Each meal's prefab name and how many, none when it needs none or can pay for none</returns>
		internal static List<KeyValuePair<string, int>> BasketFor(CityLedger ledger, int lacking, int purse)
		{
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			List<Meal> meals = new List<Meal>();
			foreach (string meal in Meals)
			{
				int eaters = (CityFood.InDiet(meal, false) ? ledger.FoodCount.PCs : 0) + (CityFood.InDiet(meal, true) ? ledger.FoodCount.NPCs : 0);
				float perDay = eaters * CityFood.MealsPerDay(dayLength, new[] { CityFood.BurnTime(meal) });
				meals.Add(new Meal { Prefab = meal, PerDay = perDay, Held = ledger.Total(meal) + CityLedger.Get(ledger.OnTheWay, meal), Price = FoodTrade.PriceOf(meal) });
			}
			return(Basket(lacking, purse, meals));
		}

		/// <summary>
		/// Works out what a city can pay on a trip for food - its coins, and the treasure it sells at what it sells for
		/// </summary>
		/// <param name="holdings">What the city has</param>
		/// <returns>The coins</returns>
		internal static int PurseOf(VillageHoldings holdings)
		{
			Dictionary<string, int> purse = new Dictionary<string, int> { { ResourceBook.Coins, holdings.Count(ResourceBook.Coins) } };
			foreach (string treasure in ResourceBook.Treasure)
			{
				purse[treasure] = CityTreasury.ToSell(treasure, holdings.Count(treasure));
			}
			return(FoodTrade.PurseValue(purse));
		}

		/// <summary>
		/// Has the Merchant on a city's trip for food take along what pays for it, the trip buying no more than that pays
		/// for and they can carry home
		/// </summary>
		/// <param name="record">The quest, its plans made</param>
		/// <param name="purse">The coins and treasure in the city's chests it can spend, by prefab name</param>
		/// <param name="spaces">The room each of its Vikings has to carry things home, in the order of its plans</param>
		internal static void PlanPayment(QuestRecord record, Dictionary<string, int> purse, List<CarrySpace> spaces)
		{
			int carrier = Mathf.Max(0, record.Professions.FindIndex(((CityProfessions.Profession Profession, bool NPC) member) => member.Profession == CityProfessions.Profession.Merchant));
			record.Buys = Trim(record.Buys, FoodTrade.PurseValue(purse), spaces[carrier], FoodTrade.PriceOf, QuestGame.WeightOf, QuestGame.StackOf);
			record.Amount = FoodTrade.Count(record.Buys);
			record.Plans[carrier].Spend = Payment(FoodTrade.Cost(record.Buys), purse, (string treasure) => FoodTrade.PurseValue(new Dictionary<string, int> { { treasure, 1 } }));
		}
	}
}
