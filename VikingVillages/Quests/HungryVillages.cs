using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a village that grows nothing keeps itself fed, like most in the Mountains - which villages those are and what
	/// they buy trading for food, and how many quests they have out for it
	/// </summary>
	internal static class HungryVillages
	{
		/// <summary>
		/// A meal a village could buy
		/// </summary>
		internal struct Meal
		{
			public string Prefab;
			public float Health;
			public int Price;
		}

		/// <summary>
		/// The share of the strongest meal's health a meal has to give to be filling (see CheapestFilling)
		/// </summary>
		private const float FillingShare = 0.5f;

		/// <summary>
		/// Checks whether a village grows nothing - one past the Meadows, which have no crop of their own, with no fields.
		/// Never a city
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>True when it does</returns>
		internal static bool GrowsNothing(Village village)
		{
			return(GrowsNothing(village.IsCity(), VillageCooking.VillageBiome(village), FarmPlots.Of(village.Zdo).Count));
		}

		/// <summary>
		/// Checks whether a village grows nothing (see GrowsNothing)
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="biome">Its biome, by VikingGear's order</param>
		/// <param name="fields">How many fields it has</param>
		/// <returns>True when it does</returns>
		internal static bool GrowsNothing(bool city, int biome, int fields)
		{
			return(!city && biome > ResourceBook.Meadows && fields == 0);
		}

		/// <summary>
		/// Works out how many quests for food a village that grows nothing has out at once - two while its chests are low
		/// on food, one until they're well stocked, and none after
		/// </summary>
		/// <param name="low">Whether its chests are low on food (see VillageLife.FoodLow)</param>
		/// <param name="runsDown">Whether they're short of well stocked, raw food included (see
		/// VillageLife.FoodRunsDown)</param>
		/// <returns>How many</returns>
		internal static int FoodQuestsWanted(bool low, bool runsDown)
		{
			if (!runsDown)
			{
				return(0);
			}
			return(low ? 2 : 1);
		}

		/// <summary>
		/// Works out how many PC vikings a village can send on a second quest, with at least half of them all home
		/// </summary>
		/// <param name="pcs">How many PC vikings it has, those on quests included</param>
		/// <param name="away">How many of them are on quests</param>
		/// <returns>How many</returns>
		internal static int PCsToSpare(int pcs, int away)
		{
			return(Mathf.Max(0, pcs / 2 - away));
		}

		/// <summary>
		/// Picks the cheapest of the filling meals - those giving at least FillingShare of the strongest's health - so its
		/// coins buy as many as they can without leaving its vikings weak
		/// </summary>
		/// <param name="meals">The meals it could buy</param>
		/// <param name="kinds">How many kinds to pick</param>
		/// <returns>Their prefab names, the cheapest first, and of those costing the same, the strongest</returns>
		internal static List<string> CheapestFilling(List<Meal> meals, int kinds)
		{
			if (meals.Count == 0)
			{
				return(new List<string>());
			}
			float least = meals.Max((Meal meal) => meal.Health) * FillingShare;
			return(meals.Where((Meal meal) => meal.Health >= least).OrderBy((Meal meal) => meal.Price).ThenByDescending((Meal meal) => meal.Health).Take(kinds).Select((Meal meal) => meal.Prefab).ToList());
		}

		/// <summary>
		/// Works out how many onion soups a village buys the onions for - as many as leave it a stamina food for each of
		/// its vikings, as its cauldron keeps (see VillageLife.StaminaKeep), no more than the food it goes for in all
		/// </summary>
		/// <param name="vikings">How many vikings its food goes around</param>
		/// <param name="held">How many stamina foods it holds, and how many its onions make</param>
		/// <param name="wanted">How much food it goes for in all</param>
		/// <returns>How many</returns>
		internal static int SoupsToMake(int vikings, int held, int wanted)
		{
			return(Mathf.Clamp(VillageLife.StaminaKeep(vikings) - held, 0, Mathf.Max(0, wanted)));
		}
	}
}
