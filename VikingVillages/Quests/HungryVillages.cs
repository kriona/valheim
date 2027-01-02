using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a village that grows nothing keeps itself fed, like most in the Mountains - which villages those are and what
	/// they buy trading for food, how many quests they have out for it and where they hunt for it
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
		/// A prey a hunt for food takes - the food it drops on average, what the goods it drops trade for, in coins, and
		/// how many prey's time it takes a hunter (see QuestLoot.EffortOf)
		/// </summary>
		internal struct Prey
		{
			public float Food;
			public float Goods;
			public float Effort;
		}

		/// <summary>
		/// A biome a hunt for food could go to - what a prey's time there brings home (see WorthOf), and how long the trip
		/// there takes each way, in seconds
		/// </summary>
		internal struct HuntGround
		{
			public int Biome;
			public float Worth;
			public float Away;
		}

		/// <summary>
		/// What a filling meal costs, in coins, which the goods a hunt brings home are counted as food by
		/// </summary>
		private const float CoinsPerFood = 12f;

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
		/// Works out what a hunter brings home from a biome for each prey's time, counted in food - its prey taken as
		/// often as the food they drop, as a hunt does (see QuestLoot.FoodOf), and their goods as the food they trade for
		/// </summary>
		/// <param name="prey">The biome's prey with food</param>
		/// <returns>How much, 0 with no prey</returns>
		internal static float WorthOf(List<Prey> prey)
		{
			float brought = prey.Sum((Prey kind) => kind.Food * (kind.Food + kind.Goods / CoinsPerFood));
			float time = prey.Sum((Prey kind) => kind.Food * kind.Effort);
			return((time > 0f) ? brought / time : 0f);
		}

		/// <summary>
		/// Picks the biome a hunt for food brings the most home from - by how many prey each hunter can take there and be
		/// home before night (see QuestRules.HuntKillsBeforeNight)
		/// </summary>
		/// <param name="grounds">The biomes it could go to</param>
		/// <param name="daylight">How much daylight a hunt leaving in the morning has, in seconds</param>
		/// <returns>The biome, by VikingGear's order, the first of those as good, or -1 when none leaves time for a
		/// hunt</returns>
		internal static int BestHunt(List<HuntGround> grounds, float daylight)
		{
			int best = -1;
			float most = 0f;
			foreach (HuntGround ground in grounds)
			{
				int kills = QuestRules.HuntKillsBeforeNight(daylight, ground.Away, ground.Away);
				float brought = ((kills >= QuestRules.HuntKillsLeast) ? kills * ground.Worth : 0f);
				if (brought > most)
				{
					most = brought;
					best = ground.Biome;
				}
			}
			return(best);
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
