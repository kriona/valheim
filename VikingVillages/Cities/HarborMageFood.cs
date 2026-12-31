using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The eitr food a harbor's Chef makes for its Viking mages (see MISTLANDS_CITIES.md's Mages' Eitr Food) - seeker
	/// aspic and Yggdrasil porridge, KeepDays days of each kept in the Cookhouse. Each mage takes a day's from there on
	/// waking (see CityRestock). Its Dvergr mages eat only to heal, so none is made for them
	/// </summary>
	internal static class HarborMageFood
	{
		/// <summary>
		/// The eitr foods, two so that a mage can have eaten MageDiet.EitrFoods different ones at once
		/// </summary>
		internal static readonly string[] Foods = { CityFood.SeekerAspic, CityFood.Porridge };

		/// <summary>
		/// The chest they're kept in, the Cookhouse's chest of wood, which fills only 4 of its 24 slots, and the slots each
		/// fills at most - room for 3 days of both for all 12 Vikings who can be mages
		/// </summary>
		internal const string Chest = "Cookhouse:5";
		internal const int Slots = 8;

		/// <summary>
		/// How many days of each food the harbor keeps for its mages
		/// </summary>
		internal const float KeepDays = 3f;

		/// <summary>
		/// How many of each food a new harbor starts with, KeepDays days for 3 mages, about as many as it usually has
		/// </summary>
		internal const int StartingAspic = 15;
		internal const int StartingPorridge = 18;

		/// <summary>
		/// How much more than it feeds the food the Chef makes first counts as feeding (see First), so it's picked ahead of
		/// the other
		/// </summary>
		internal const float FirstFeeds = 1000f;

		/// <summary>
		/// The least part of a food worth making another for, so a whole number of them isn't rounded up to one more
		/// </summary>
		private const float Part = 0.01f;

		/// <summary>
		/// Checks whether a food is one the Chef makes for the mages
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Is(string prefab)
		{
			return(System.Array.IndexOf(Foods, prefab) >= 0);
		}

		/// <summary>
		/// Checks whether a mage takes a food along for the day on waking - the eitr foods, and while the harbor has no
		/// feasts, cooked seeker meat for its health food. The feast is eaten where it's set out
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="diet">The harbor's diet</param>
		/// <returns>True when it does</returns>
		internal static bool Takes(string prefab, CityFood.Diet diet)
		{
			return(Is(prefab) || (prefab == CityFood.CookedSeekerMeat && !CityFood.OnFeasts(diet)));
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
		/// <returns>How many, a part of one included, and 0 for any food but Foods</returns>
		internal static float Eaten(string prefab, float days, int mages, float dayLength, float burnTime)
		{
			return(Is(prefab) ? days * Mathf.Max(0, mages) * CityFood.MealsPerDay(dayLength, new[] { burnTime }) : 0f);
		}

		/// <summary>
		/// Works out how many of a food the harbor keeps for its mages
		/// </summary>
		/// <param name="prefab">The food's prefab name</param>
		/// <param name="mages">How many Viking mages the harbor has</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <returns>How many, 0 with no mages</returns>
		internal static int Kept(string prefab, int mages, float dayLength, float burnTime)
		{
			return(Mathf.CeilToInt(Eaten(prefab, KeepDays, mages, dayLength, burnTime) - Part));
		}

		/// <summary>
		/// Works out how many more of a food the harbor has room for - what the mages' chest lacks of what's kept for them,
		/// and of the porridge, what the chest of feasts lacks too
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
		/// Picks which of the foods the Chef makes first - the porridge while the feasts are short of it, and otherwise the
		/// one the mages have the fewest days of
		/// </summary>
		/// <param name="feastShort">How much porridge the chest of feasts lacks</param>
		/// <param name="aspicDays">How many days of seeker aspic the mages have</param>
		/// <param name="porridgeDays">How many days of porridge the mages have</param>
		/// <returns>The food's prefab name</returns>
		internal static string First(int feastShort, float aspicDays, float porridgeDays)
		{
			return((feastShort > 0 || porridgeDays < aspicDays) ? CityFood.Porridge : CityFood.SeekerAspic);
		}

		/// <summary>
		/// Works out how much of an ingredient the Chef leaves for the feasts' porridge when making a food - the royal jelly
		/// it takes to make what the chest of feasts lacks, when making seeker aspic
		/// </summary>
		/// <param name="food">The prefab name of the food the Chef makes</param>
		/// <param name="ingredient">The ingredient's prefab name</param>
		/// <param name="feastShort">How much porridge the chest of feasts lacks</param>
		/// <param name="perPorridge">How much royal jelly a porridge takes</param>
		/// <returns>How much</returns>
		internal static int LeftForFeasts(string food, string ingredient, int feastShort, int perPorridge)
		{
			return((food == CityFood.SeekerAspic && ingredient == HarborMines.RoyalJelly) ? Mathf.Max(0, feastShort) * perPorridge : 0);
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
			int crafts = Mathf.CeilToInt(Mathf.Max(0, aspic) / (float)Mathf.Max(1, aspicMade));
			return(Mathf.Max(0, porridge) * perPorridge + crafts * perAspicCraft);
		}
	}
}
