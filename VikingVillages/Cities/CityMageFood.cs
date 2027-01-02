using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The eitr food the cooks of the cities past the Plains make for their Viking mages - a harbor's seeker aspic and
	/// Yggdrasil porridge (see MISTLANDS_CITIES.md's Mages' Eitr Food), an Ashlands city's sizzling berry broth and
	/// marinated greens (see ASHLANDS_CITIES.md's The Diets), and a Deep North city's Meatballs and Poteitr and oven
	/// pancakes (see DEEP_NORTH_CITIES.md's The Diets), KeepDays days of each kept in the Cookhouse. The Chef makes them
	/// all but the pancakes, which the Baker bakes. Each mage takes a day's from there on waking (see CityRestock). Dvergr
	/// mages eat only to heal, so none is made for them
	/// </summary>
	internal static class CityMageFood
	{
		/// <summary>
		/// Each kind of city's eitr foods, two so that a mage can have eaten MageDiet.EitrFoods different ones at once, and
		/// none in a Plains city
		/// </summary>
		private static readonly string[] Mistlands = { CityFood.SeekerAspic, CityFood.Porridge };
		private static readonly string[] Ashlands = { CityFood.BerryBroth, CityFood.MarinatedGreens };
		private static readonly string[] DeepNorth = { CityFood.Meatballs, CityFood.OvenPancake };
		private static readonly string[] None = new string[0];

		/// <summary>
		/// The chest they're kept in, the Cookhouse's chest of wood, which fills only 4 of its 24 slots, and the slots each
		/// fills at most - room for 3 days of both for all the Vikings who can be mages
		/// </summary>
		internal const string Chest = "Cookhouse:5";
		internal const int Slots = 8;

		/// <summary>
		/// How many days of each food a city keeps for its mages
		/// </summary>
		internal const float KeepDays = 3f;

		/// <summary>
		/// How many of each food a new city starts with, KeepDays days for 3 mages, about as many as it usually has
		/// </summary>
		internal const int StartingAspic = 15;
		internal const int StartingPorridge = 18;
		internal const int StartingBroth = 18;
		internal const int StartingGreens = 15;
		internal const int StartingMeatballs = 18;
		internal const int StartingPancakes = 15;

		/// <summary>
		/// How much more than it feeds the food the Chef makes first counts as feeding (see ExtraFeeds), so it's picked
		/// ahead of any other
		/// </summary>
		internal const float FirstFeeds = 1000f;

		/// <summary>
		/// The least part of a food worth making another for, so a whole number of them isn't rounded up to one more
		/// </summary>
		private const float Part = 0.01f;

		/// <summary>
		/// Lists the eitr foods a kind of city's cooks make for its mages
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The foods' prefab names, only read, none in a Plains city</returns>
		internal static string[] FoodsOf(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(Ashlands);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorth);
			}
			return((city == CityKind.Mistlands) ? Mistlands : None);
		}

		/// <summary>
		/// Checks whether a food is one the Chef of some kind of city makes for the mages
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Is(string prefab)
		{
			return(System.Array.Exists(CityKind.All, (CityKind city) => Is(prefab, city)));
		}

		/// <summary>
		/// Checks whether a food is one a kind of city's Chef makes for its mages
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it is</returns>
		internal static bool Is(string prefab, CityKind city)
		{
			return(System.Array.IndexOf(FoodsOf(city), prefab) >= 0);
		}

		/// <summary>
		/// Gets what a kind of city's Chef makes at the cauldron for its feasts - a harbor's Yggdrasil porridge, which its
		/// mages eat too, or an Ashlands city's Scorching Medley
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The food's prefab name, or null in a Plains or Deep North city, whose feasts take nothing made there</returns>
		internal static string ForFeasts(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(CityFood.ScorchingMedley);
			}
			return((city == CityKind.Mistlands) ? CityFood.Porridge : null);
		}

		/// <summary>
		/// Checks whether a mage takes a food along for the day on waking - its city's eitr foods, and while the city has no
		/// feasts, cooked seeker meat, asksvin tail or moose meat for its health food. The feast is eaten where it's set out
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it does</returns>
		internal static bool Takes(string prefab, CityFood.Diet diet)
		{
			CityKind city = CityFood.CityOf(diet);
			string health = ((city == CityKind.Ashlands) ? CityFood.CookedAsksvin : CityFood.CookedSeekerMeat);
			if (city == CityKind.DeepNorth)
			{
				health = CityFood.CookedMoose;
			}
			return(Is(prefab, city) || (prefab == health && !CityFood.OnFeasts(diet)));
		}

		/// <summary>
		/// Works out how many of a food some mages eat in a number of days, each eating it again once it's 60% worn off
		/// (see CityFood.MealsPerDay)
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="days">How many days</param>
		/// <param name="mages">How many mages</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>How many, a part of one included, and 0 for any but the mages' eitr foods</returns>
		internal static float Eaten(string prefab, float days, int mages, float dayLength, float burnTime)
		{
			return(Is(prefab) ? days * Mathf.Max(0, mages) * CityFood.MealsPerDay(dayLength, new[] { burnTime }) : 0f);
		}

		/// <summary>
		/// Works out how many of a food a city keeps for its mages
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="mages">How many Viking mages the city has</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>How many, 0 with no mages</returns>
		internal static int Kept(string prefab, int mages, float dayLength, float burnTime)
		{
			return(Mathf.CeilToInt(Eaten(prefab, KeepDays, mages, dayLength, burnTime) - Part));
		}

		/// <summary>
		/// Works out how many more of a food a city has room for - what the mages' chest lacks of what's kept for them, and
		/// of a harbor's porridge, what the chest of feasts lacks too
		/// </summary>
		/// <param name="room">How many more of it the mages' chest has room for</param>
		/// <param name="kept">How many are kept for the mages (see Kept)</param>
		/// <param name="held">How many the mages' chest holds</param>
		/// <param name="feastShort">How many the chest of feasts lacks</param>
		/// <returns>How many</returns>
		internal static int Room(int room, int kept, int held, int feastShort)
		{
			return(Mathf.Max(0, Mathf.Min(room, kept - held)) + Mathf.Max(0, feastShort));
		}

		/// <summary>
		/// Picks which food the Chef makes first - what the feasts take while they're short of it (see ForFeasts), and
		/// otherwise the eitr food the mages have the fewest days of
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <param name="feastShort">How much of the feasts' food the chest of feasts lacks</param>
		/// <param name="days">Gives how many days of an eitr food the mages have</param>
		/// <returns>The food's prefab name, or null in a Plains city</returns>
		internal static string First(CityKind city, int feastShort, System.Func<string, float> days)
		{
			if (feastShort > 0)
			{
				return(ForFeasts(city));
			}
			string first = null;
			foreach (string food in FoodsOf(city))
			{
				if (first == null || days(food) < days(first))
				{
					first = food;
				}
			}
			return(first);
		}

		/// <summary>
		/// Works out how much more than it feeds a food counts as feeding while the Chef picks what to make - the most for
		/// the one made first, and less for the city's other eitr foods, which come ahead of its other meals
		/// </summary>
		/// <param name="made">The prefab name of the food</param>
		/// <param name="first">The food made first (see First), or null for none</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>How much</returns>
		internal static float ExtraFeeds(string made, string first, CityKind city)
		{
			if (first == null)
			{
				return(0f);
			}
			if (made == first)
			{
				return(FirstFeeds);
			}
			return(Is(made, city) ? FirstFeeds / 2f : 0f);
		}

		/// <summary>
		/// Checks whether the Chef leaves the feasts their ingredients when making a food - any of the mages' but what the
		/// feasts take themselves
		/// </summary>
		/// <param name="food">The prefab name of the food the Chef makes</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesForFeasts(string food, CityKind city)
		{
			return(Is(food, city) && food != ForFeasts(city));
		}

		/// <summary>
		/// Works out how much of an ingredient the Chef leaves for the feasts when making a mage's food (see
		/// LeavesForFeasts) - what it takes to make all the Chef's food the feasts lack, like the royal jelly of the
		/// porridge, and the feasts themselves, like the vineberries of an Ashlands feast
		/// </summary>
		/// <param name="foodShort">How much of the Chef's food the chest of feasts lacks</param>
		/// <param name="perCraft">How much of the ingredient a craft of that food takes</param>
		/// <param name="craftMakes">How many a craft of it makes</param>
		/// <param name="feastsShort">How many feasts the chest of feasts lacks</param>
		/// <param name="perFeast">How much of the ingredient a feast takes</param>
		/// <returns>How much</returns>
		internal static int LeftForFeasts(int foodShort, int perCraft, int craftMakes, int feastsShort, int perFeast)
		{
			return(Crafts(foodShort, craftMakes) * perCraft + Mathf.Max(0, feastsShort) * perFeast);
		}

		/// <summary>
		/// Works out how much royal jelly the Brewer leaves the Chef when making major healing mead - what it takes to make
		/// all the porridge and seeker aspic the feasts and mages are short of
		/// </summary>
		/// <param name="porridge">How much porridge the Chef has yet to make</param>
		/// <param name="perPorridge">How much royal jelly a porridge takes</param>
		/// <param name="aspic">How much seeker aspic the Chef has yet to make</param>
		/// <param name="perAspicCraft">How much royal jelly a craft of seeker aspic takes</param>
		/// <param name="aspicMade">How many seeker aspics a craft makes</param>
		/// <returns>How much</returns>
		internal static int LeftByBrewer(int porridge, int perPorridge, int aspic, int perAspicCraft, int aspicMade)
		{
			return(Mathf.Max(0, porridge) * perPorridge + Crafts(aspic, aspicMade) * perAspicCraft);
		}

		/// <summary>
		/// Works out how many crafts make a number of a food
		/// </summary>
		/// <param name="count">How many of the food</param>
		/// <param name="made">How many a craft makes</param>
		/// <returns>How many crafts</returns>
		private static int Crafts(int count, int made)
		{
			return(Mathf.CeilToInt(Mathf.Max(0, count) / (float)Mathf.Max(1, made)));
		}
	}
}
