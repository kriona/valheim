using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a village that grows nothing keeps itself fed, like most in the Mountains - which villages those are and what
	/// they buy trading for food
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
