using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings eat and how much food it has (see PLAINS_CITIES.md's Food) - PC vikings and the Farmers keep up
	/// the foods of the city's diet (see Diet), the other NPC vikings onion soup, bread and cloudberries, each eaten
	/// again once it's 60% worn off (see VikingFood.CityTopUpShare). A PC viking eats cloudberries only with none of its
	/// own food to eat. A city is low on food when its chests hold less than 3 days of its meals for every viking - the
	/// cooked food, without the cloudberries - and very low below 2 days, staying very low until it has 3 days again, so
	/// it stocks up before the Adventurers go back to their quests. While it's low, those on the PC vikings' diet eat its
	/// backup food too (see BackupFood), the most health first after the Dvergr foods (see KeepUpOrder), its NPC vikings
	/// leave the onion soup to them, and with none of their food left the NPC vikings go without. A harbor goes by the same
	/// rules with its own foods (see MISTLANDS_CITIES.md's Food) - cooked seeker meat, hare meat and fish and Mistlands
	/// feasts, which its NPC vikings eat too - and so do an Ashlands city (see ASHLANDS_CITIES.md's The Diets), with
	/// cooked asksvin tails, cooked volture meat, onion soup and Ashlands feasts, and a Deep North city (see
	/// DEEP_NORTH_CITIES.md's The Diets), with cooked moose meat, Meat in Bread, cooked seal blubber and Deep North feasts
	/// </summary>
	internal static class CityFood
	{
		/// <summary>
		/// The cloudberries NPC vikings keep up beside their meals, which PC vikings eat only with none of their own food
		/// to eat (see Eats)
		/// </summary>
		internal const string Cloudberry = "Cloudberry";

		/// <summary>
		/// What a city has those on the PC vikings' diet eat, kept in its ledger so every game reads the same one (see
		/// CityLedger.Diet) - onion soup and cooked lox meat with cooked deer meat, or with the Plains feast, which leaves
		/// the cooked deer meat as the city's emergency stockpile (see DeerMeatKept). A harbor's are cooked seeker meat and
		/// cooked fish with cooked hare meat, or with the Mistlands feast, which leaves some of the hare meat as its
		/// stockpile, an Ashlands city's cooked asksvin tails and volture meat with onion soup, or with the Ashlands
		/// feast, which leaves some of the soup as its stockpile, and a Deep North city's cooked moose meat and Meat in Bread
		/// with cooked seal blubber, or with the Deep North feast, which leaves some of the blubber as its stockpile (see
		/// SharedStockKept)
		/// </summary>
		internal enum Diet
		{
			Deer,
			Feast,
			Mistlands,
			MistlandsFeast,
			Ashlands,
			AshlandsFeast,
			DeepNorth,
			DeepNorthFeast
		}

		/// <summary>
		/// The diet a new Plains city starts on, and one goes by until it's counted (see DietFor for the other kinds')
		/// </summary>
		internal const Diet StartingDiet = Diet.Feast;

		/// <summary>
		/// The deer meat the Chef cooks, cooked and raw, and the servings of the Plains, Mistlands, Ashlands and Deep North
		/// feasts
		/// </summary>
		internal const string CookedDeerMeat = "CookedDeerMeat";
		internal const string DeerMeat = "DeerMeat";
		internal const string PlainsFeast = "FeastPlains";
		internal const string MistlandsFeast = "FeastMistlands";
		internal const string AshlandsFeast = "FeastAshlands";
		internal const string DeepNorthFeast = "FeastDeepNorth";

		/// <summary>
		/// What a Mistlands feast is made from beside its spice - Misthare Supreme, baked and unbaked, cooked seeker meat
		/// and Yggdrasil porridge
		/// </summary>
		internal const string MisthareSupreme = "MisthareSupreme";
		internal const string UnbakedMisthare = "MisthareSupremeUncooked";
		internal const string CookedSeekerMeat = "CookedBugMeat";
		internal const string Porridge = "YggdrasilPorridge";

		/// <summary>
		/// The rest of what a harbor's Chef cooks, cooked and raw, and the raw seeker meat
		/// </summary>
		internal const string CookedHareMeat = "CookedHareMeat";
		internal const string HareMeat = "HareMeat";
		internal const string SeekerMeat = "BugMeat";
		internal const string CookedFish = "FishCooked";
		internal const string RawFish = "FishRaw";

		/// <summary>
		/// The eitr food a harbor's Chef makes for its mages beside the porridge (see CityMageFood)
		/// </summary>
		internal const string SeekerAspic = "SeekerAspic";

		/// <summary>
		/// What an Ashlands city's Chefs cook and make, cooked and raw - asksvin tails, volture meat, onion soup, the
		/// Scorching Medley its feasts take and the eitr foods for its mages (see CityMageFood)
		/// </summary>
		internal const string CookedAsksvin = "CookedAsksvinMeat";
		internal const string AsksvinTail = "AsksvinMeat";
		internal const string CookedVolture = "CookedVoltureMeat";
		internal const string VoltureMeat = "VoltureMeat";
		internal const string OnionSoup = "OnionSoup";
		internal const string ScorchingMedley = "ScorchingMedley";
		internal const string BerryBroth = "SizzlingBerryBroth";
		internal const string MarinatedGreens = "MarinatedGreens";

		/// <summary>
		/// The plants an Ashlands city's feasts and mages' food take - the berries its vines grow, and the fiddleheads and
		/// smoke puffs its Foragers pick
		/// </summary>
		internal const string Vineberry = "Vineberry";
		internal const string Fiddlehead = "Fiddleheadfern";
		internal const string SmokePuff = "MushroomSmokePuff";

		/// <summary>
		/// What a Deep North city's Chef and Baker cook and make, cooked and raw - moose meat, seal blubber, which bakes in
		/// the oven, Meat in Bread, and the eitr foods for its mages, Meatballs and Poteitr and the oven pancake, baked and
		/// unbaked (see CityMageFood)
		/// </summary>
		internal const string CookedMoose = "CookedMooseMeat";
		internal const string MooseMeat = "MooseMeat";
		internal const string CookedBlubber = "CookedSealBlubber";
		internal const string SealBlubber = "SealBlubber";
		internal const string MeatInBread = "MooseKebab";
		internal const string Meatballs = "MeatballsMashedPoteitr";
		internal const string OvenPancake = "OvenPancake";
		internal const string UnbakedPancake = "OvenPancakeUncooked";

		/// <summary>
		/// The plants a Deep North city's food takes - the berries its Foragers pick and the crops of its farm in the
		/// Meadows, with the seeds an oat harvest gives, which a windmill grinds into oats and those into flour
		/// </summary>
		internal const string Lingonberry = "Lingonberry";
		internal const string Poteitr = "Poteitr";
		internal const string Kale = "Kale";
		internal const string OatSeeds = "OatSeeds";
		internal const string Oat = "Oat";
		internal const string OatFlour = "OatFlour";

		/// <summary>
		/// The foods those on the PC vikings' diet keep up on each of a city's diets
		/// </summary>
		internal static readonly string[] DeerDiet = { "OnionSoup", "CookedLoxMeat", CookedDeerMeat };
		internal static readonly string[] FeastDiet = { "OnionSoup", "CookedLoxMeat", PlainsFeast };
		internal static readonly string[] MistlandsDiet = { CookedSeekerMeat, CookedHareMeat, CookedFish };
		internal static readonly string[] MistlandsFeastDiet = { CookedSeekerMeat, CookedFish, MistlandsFeast };
		internal static readonly string[] AshlandsDiet = { CookedAsksvin, CookedVolture, OnionSoup };
		internal static readonly string[] AshlandsFeastDiet = { CookedAsksvin, CookedVolture, AshlandsFeast };
		internal static readonly string[] DeepNorthDiet = { CookedMoose, MeatInBread, CookedBlubber };
		internal static readonly string[] DeepNorthFeastDiet = { CookedMoose, MeatInBread, DeepNorthFeast };

		/// <summary>
		/// The foods the other NPC vikings keep up - a Plains city's on either of its diets, and a harbor's, an Ashlands
		/// city's and a Deep North city's on each of their two
		/// </summary>
		private static readonly string[] PlainsNPCDiet = { "OnionSoup", "Bread", Cloudberry };
		private static readonly string[] MistlandsNPCDiet = { CookedHareMeat, CookedFish };
		private static readonly string[] MistlandsFeastNPCDiet = { CookedHareMeat, CookedFish, MistlandsFeast };
		private static readonly string[] AshlandsNPCDiet = { CookedAsksvin, OnionSoup };
		private static readonly string[] AshlandsFeastNPCDiet = { CookedAsksvin, OnionSoup, AshlandsFeast };
		private static readonly string[] DeepNorthNPCDiet = { CookedMoose, CookedBlubber };
		private static readonly string[] DeepNorthFeastNPCDiet = { CookedMoose, CookedBlubber, DeepNorthFeast };

		/// <summary>
		/// What a harbor's, an Ashlands city's and a Deep North city's chests and deliveries have in place of a Plains
		/// city's foods and healing mead, by the Plains city's, or null for none (see InPlaceOf)
		/// </summary>
		private static readonly Dictionary<string, string> MistlandsFoods = new Dictionary<string, string>
		{
			{ "OnionSoup", CookedFish },
			{ "CookedLoxMeat", CookedSeekerMeat },
			{ CookedDeerMeat, CookedHareMeat },
			{ LoxMeat, SeekerMeat },
			{ DeerMeat, HareMeat },
			{ CityBrewing.HealingMead, CityBrewing.HarborHealingMead },
			{ "Bread", null }
		};
		private static readonly Dictionary<string, string> AshlandsFoods = new Dictionary<string, string>
		{
			{ "CookedLoxMeat", CookedAsksvin },
			{ CookedDeerMeat, CookedVolture },
			{ LoxMeat, AsksvinTail },
			{ DeerMeat, VoltureMeat },
			{ CityBrewing.HealingMead, CityBrewing.HarborHealingMead },
			{ "Bread", null }
		};
		private static readonly Dictionary<string, string> DeepNorthFoods = new Dictionary<string, string>
		{
			{ OnionSoup, CookedBlubber },
			{ "CookedLoxMeat", CookedMoose },
			{ CookedDeerMeat, MeatInBread },
			{ LoxMeat, MooseMeat },
			{ DeerMeat, SealBlubber },
			{ CityBrewing.HealingMead, CityBrewing.HarborHealingMead },
			{ "Bread", null }
		};

		/// <summary>
		/// Gets what a kind of city's chests and deliveries have in place of an item a Plains city's have
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The city's food or mead in its place, the item itself when the city has it too, or null when it has
		/// nothing in its place</returns>
		internal static string InPlaceOf(string item, CityKind city)
		{
			Dictionary<string, string> foods = ((city == CityKind.Mistlands) ? MistlandsFoods : null);
			if (city == CityKind.Ashlands)
			{
				foods = AshlandsFoods;
			}
			else if (city == CityKind.DeepNorth)
			{
				foods = DeepNorthFoods;
			}
			return((item != null && foods != null && foods.TryGetValue(item, out string food)) ? food : item);
		}

		/// <summary>
		/// Gets the foods those on the PC vikings' diet keep up
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>The foods' prefab names, only read</returns>
		internal static string[] PCDiet(Diet diet)
		{
			switch (diet)
			{
				case Diet.Feast:
					return(FeastDiet);
				case Diet.Mistlands:
					return(MistlandsDiet);
				case Diet.MistlandsFeast:
					return(MistlandsFeastDiet);
				case Diet.Ashlands:
					return(AshlandsDiet);
				case Diet.AshlandsFeast:
					return(AshlandsFeastDiet);
				case Diet.DeepNorth:
					return(DeepNorthDiet);
				case Diet.DeepNorthFeast:
					return(DeepNorthFeastDiet);
				default:
					return(DeerDiet);
			}
		}

		/// <summary>
		/// Gets the foods those on the NPC vikings' diet keep up
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>The foods' prefab names, only read</returns>
		internal static string[] NPCDiet(Diet diet)
		{
			switch (diet)
			{
				case Diet.Mistlands:
					return(MistlandsNPCDiet);
				case Diet.MistlandsFeast:
					return(MistlandsFeastNPCDiet);
				case Diet.Ashlands:
					return(AshlandsNPCDiet);
				case Diet.AshlandsFeast:
					return(AshlandsFeastNPCDiet);
				case Diet.DeepNorth:
					return(DeepNorthNPCDiet);
				case Diet.DeepNorthFeast:
					return(DeepNorthFeastNPCDiet);
				default:
					return(PlainsNPCDiet);
			}
		}

		/// <summary>
		/// Checks whether a food is one an injured Dvergr living in a city eats, who eats only to heal - a harbor's cooked
		/// seeker and hare meat, an Ashlands city's cooked asksvin tails or a Deep North city's cooked seal blubber, leaving
		/// the rest to the vikings
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>True when it is</returns>
		internal static bool HealsDvergr(string prefab, CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(prefab == CookedAsksvin);
			}
			if (city == CityKind.DeepNorth)
			{
				return(prefab == CookedBlubber);
			}
			return(city == CityKind.Mistlands && (prefab == CookedSeekerMeat || prefab == CookedHareMeat));
		}

		/// <summary>
		/// Gets a kind of city's diet with its feasts or without them
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <param name="feasts">Whether it has feasts</param>
		/// <returns>The diet</returns>
		internal static Diet DietFor(CityKind city, bool feasts)
		{
			if (city == CityKind.Mistlands)
			{
				return(feasts ? Diet.MistlandsFeast : Diet.Mistlands);
			}
			if (city == CityKind.Ashlands)
			{
				return(feasts ? Diet.AshlandsFeast : Diet.Ashlands);
			}
			if (city == CityKind.DeepNorth)
			{
				return(feasts ? Diet.DeepNorthFeast : Diet.DeepNorth);
			}
			return(feasts ? Diet.Feast : Diet.Deer);
		}

		/// <summary>
		/// Checks whether a diet has a feast, whichever kind of city's it is
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it does</returns>
		internal static bool OnFeasts(Diet diet)
		{
			return(diet == Diet.Feast || diet == Diet.MistlandsFeast || diet == Diet.AshlandsFeast || diet == Diet.DeepNorthFeast);
		}

		/// <summary>
		/// Gets what the log calls a kind of city's diet without feasts, by the food it has in their place
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The name</returns>
		internal static string NameWithoutFeasts(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return("soup");
			}
			if (city == CityKind.DeepNorth)
			{
				return("blubber");
			}
			return((city == CityKind.Mistlands) ? "hare" : "deer");
		}

		/// <summary>
		/// Checks whether a diet is one of a Plains city's
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it is</returns>
		internal static bool OnPlainsDiet(Diet diet)
		{
			return(diet == Diet.Deer || diet == Diet.Feast);
		}

		/// <summary>
		/// Gets the kind of city a diet is for
		/// </summary>
		/// <param name="diet">The diet</param>
		/// <returns>The kind, one of CityKind.All</returns>
		internal static CityKind CityOf(Diet diet)
		{
			if (diet == Diet.Ashlands || diet == Diet.AshlandsFeast)
			{
				return(CityKind.Ashlands);
			}
			if (diet == Diet.DeepNorth || diet == Diet.DeepNorthFeast)
			{
				return(CityKind.DeepNorth);
			}
			return(OnPlainsDiet(diet) ? CityKind.Plains : CityKind.Mistlands);
		}

		/// <summary>
		/// Gets the diet a city is on, from its ledger
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its diet, or before it's counted, the one with feasts it starts on</returns>
		internal static Diet DietOf(Village village)
		{
			CityLedger ledger = CityLedger.LastCounted(village);
			return((ledger != null) ? ledger.Diet : DietFor(CityKind.BaseOf(village), true));
		}

		/// <summary>
		/// The days of feasts below which a city on the feast diet with no spice to make more goes over to the deer diet,
		/// and the days of feasts and spice with which one on the deer diet goes back
		/// </summary>
		internal const float FeastsOutDays = 1f;
		internal const float FeastsBackDays = 3f;

		/// <summary>
		/// Works out the diet a city goes on - from the feast diet to the deer diet once it has under FeastsOutDays days of
		/// feasts left and no spice to make more, and back once its feasts and the spice for more come to FeastsBackDays
		/// days, so it doesn't go back and forth between them
		/// </summary>
		/// <param name="diet">The diet it's on</param>
		/// <param name="servings">The servings of its feasts, set out or not (see CityFeasts.ServingsIn)</param>
		/// <param name="spice">The spice it has, one making a feast</param>
		/// <param name="perDay">The servings its vikings eat in a day on the feast diet</param>
		/// <returns>The diet</returns>
		internal static Diet NextDiet(Diet diet, int servings, int spice, int perDay)
		{
			bool feasts = (OnFeasts(diet) ? (spice > 0 || servings >= FeastsOutDays * perDay) : (CityFeasts.ServingsIn(servings, spice) >= FeastsBackDays * perDay));
			return(DietFor(CityOf(diet), feasts));
		}

		/// <summary>
		/// How long a city's counts have to call for the other diet before it changes, and the longest between two counts
		/// that still follow on from each other, in seconds - so a count made while its feasts and chests are still loading
		/// doesn't change it
		/// </summary>
		internal const float DietSettleTime = 30f;
		internal const float DietCountGap = 15f;

		/// <summary>
		/// A run of counts of a city that call for the other diet - when the first and the last were made, by Time.time
		/// </summary>
		internal struct DietCall
		{
			public float Since;
			public float Last;

			/// <summary>
			/// Whether the counts have called for it long enough for the city to change
			/// </summary>
			public bool Settled => Last - Since >= DietSettleTime;
		}

		/// <summary>
		/// Adds a count that calls for the other diet to the run of them, starting a new run when the last count was more
		/// than DietCountGap ago, as when the city was unloaded between
		/// </summary>
		/// <param name="before">The run so far, or null when the count before didn't call for it</param>
		/// <param name="now">When the count was made, by Time.time</param>
		/// <returns>The run with the count in it</returns>
		internal static DietCall CallFor(DietCall? before, float now)
		{
			bool goesOn = (before.HasValue && now - before.Value.Last <= DietCountGap);
			return(new DietCall { Since = (goesOn ? before.Value.Since : now), Last = now });
		}

		/// <summary>
		/// The cooked deer meat, or the harbor's hare meat, Ashlands city's onion soup or Deep North city's seal blubber, a
		/// city stockpiles for each viking on the PC vikings' diet - 2 days of it, at 2.5 a day
		/// </summary>
		internal const int StockpileEach = 5;

		/// <summary>
		/// Gets the food a kind of city stockpiles for an emergency, which those on the PC vikings' diet eat while its food
		/// is very low (see Eats)
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The food's prefab name</returns>
		internal static string Stockpiled(CityKind city)
		{
			return(SharedStock(city) ?? CookedDeerMeat);
		}

		/// <summary>
		/// Gets the food a kind of city stockpiles for its PC vikings that its NPC vikings eat every day, leaving it its
		/// stockpile (see SharedStockKept) - a harbor's cooked hare meat, an Ashlands city's onion soup or a Deep North
		/// city's cooked seal blubber
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The food's prefab name, or null in a Plains city, whose NPC vikings eat none of its deer meat</returns>
		internal static string SharedStock(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(OnionSoup);
			}
			if (city == CityKind.DeepNorth)
			{
				return(CookedBlubber);
			}
			return((city == CityKind.Mistlands) ? CookedHareMeat : null);
		}

		/// <summary>
		/// Works out how much of its shared stock a city keeps for an emergency (see SharedStock) - StockpileEach for each
		/// viking on the PC vikings' diet while it has feasts, whatever its food level, since its NPC vikings eat it every
		/// day and leave it this much (see PastStockpile), and none without feasts, when everyone eats it
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <param name="pcs">How many of its vikings are on the PC vikings' diet (see CountDiets)</param>
		/// <returns>How much, 0 in a Plains city</returns>
		internal static int SharedStockKept(Diet diet, int pcs)
		{
			return((OnFeasts(diet) && SharedStock(CityOf(diet)) != null) ? StockpileEach * pcs : 0);
		}

		/// <summary>
		/// Works out how many of a food in a chest are there for more than an emergency - in the chest a city's shared stock
		/// is delivered from, what's past its stockpile (see SharedStockKept), and all of anything else
		/// </summary>
		/// <param name="role">The chest's role's name, or null for a chest with none</param>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="held">How many of it the chest holds</param>
		/// <param name="kept">How many the city stockpiles</param>
		/// <returns>How many</returns>
		internal static int PastStockpile(string role, string prefab, int held, int kept)
		{
			bool stock = (role != null && System.Array.Exists(CityKind.All, (CityKind city) => SharedStock(city) == prefab) && CityDeliveries.MadeInto(prefab) == role);
			return(stock ? System.Math.Max(0, held - kept) : held);
		}

		/// <summary>
		/// Counts what a city has in its shared stock, which isn't counted as its food - what its stores hold, up to what
		/// it keeps (see SharedStockKept)
		/// </summary>
		/// <param name="ledger">The city's ledger, with its items and what it holds back counted</param>
		/// <returns>How much, 0 in a Plains city</returns>
		internal static int SharedStockHeld(CityLedger ledger)
		{
			string food = SharedStock(CityOf(ledger.Diet));
			return((food != null) ? System.Math.Min(CityLedger.Get(ledger.Stored, food), CityLedger.Get(ledger.HeldBack, food)) : 0);
		}

		/// <summary>
		/// Works out the cooked deer meat a city keeps for an emergency - StockpileEach for each viking on the PC vikings'
		/// diet while it's on the feast diet, and none while its food is very low, on the deer diet, which eats it, or in
		/// another kind of city, which keeps its shared stock instead (see SharedStockKept)
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <param name="level">Its food level</param>
		/// <param name="pcs">How many of its vikings are on the PC vikings' diet (see CountDiets)</param>
		/// <returns>How much</returns>
		internal static int DeerMeatKept(Diet diet, Level level, int pcs)
		{
			return((diet == Diet.Feast && level != Level.VeryLow) ? StockpileEach * pcs : 0);
		}

		/// <summary>
		/// Works out how much deer meat a city's Hunters keep it stocked with (see CityNeeds.HuntDeer) - on the deer diet
		/// the raw deer meat its pantry keeps, and on the feast diet its emergency stockpile, raw or cooked, whatever its
		/// food level, so one eaten from while food is very low is filled again. Only a Plains city's hunt deer
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <param name="pantry">The raw deer meat the pantry keeps, or 0 when it isn't loaded</param>
		/// <param name="pcs">How many of its vikings are on the PC vikings' diet (see CountDiets)</param>
		/// <returns>How much, or 0 with no pantry to keep it in</returns>
		internal static int DeerMeatWanted(Diet diet, int pantry, int pcs)
		{
			if (pantry <= 0 || !OnPlainsDiet(diet))
			{
				return(0);
			}
			return(OnFeasts(diet) ? StockpileEach * pcs : pantry);
		}

		/// <summary>
		/// Works out how much more cooked deer meat a city's Chef stocks the pantry with - on the deer diet all it has room
		/// for, and on the feast diet no more than its emergency stockpile lacks, whatever its food level, as its Hunters
		/// bring no more than that (see DeerMeatWanted). Only a Plains city's Chef cooks it
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <param name="room">How much more the pantry has room for</param>
		/// <param name="stored">How much the city's stores hold</param>
		/// <param name="pcs">How many of its vikings are on the PC vikings' diet (see CountDiets)</param>
		/// <returns>How much</returns>
		internal static int CookedDeerRoom(Diet diet, int room, int stored, int pcs)
		{
			if (!OnPlainsDiet(diet))
			{
				return(0);
			}
			return(OnFeasts(diet) ? System.Math.Min(room, System.Math.Max(0, StockpileEach * pcs - stored)) : room);
		}

		/// <summary>
		/// The meals a Plains city's NPC vikings eat (see NPCMeals)
		/// </summary>
		private static readonly string[] PlainsNPCMeals = { "OnionSoup", "Bread" };

		/// <summary>
		/// Gets the NPC vikings' meals, which the city's food is counted in - their diet but the cloudberries, whose 24-slot
		/// chest in the Bakery would hold far more days of them than the kitchens' chests hold of the meals
		/// </summary>
		/// <param name="diet">The city's diet</param>
		/// <returns>The meals' prefab names, only read</returns>
		internal static string[] NPCMeals(Diet diet)
		{
			return(OnPlainsDiet(diet) ? PlainsNPCMeals : NPCDiet(diet));
		}

		/// <summary>
		/// The Dvergr foods the Merchant buys from a Dvergr envoy (see CityEnvoyTrade), which PC vikings keep up too,
		/// eating them ahead of their own while there are any, since they're better (see KeepUpOrder)
		/// </summary>
		internal static readonly string[] DvergrFoods = { MisthareSupreme, "HoneyGlazedChicken", "MeatPlatter" };

		/// <summary>
		/// Checks whether PC vikings on a diet eat a Dvergr food ahead of their own - any but a harbor's Misthare Supreme,
		/// which its feasts take, whether it's baked there or bought
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when they do</returns>
		internal static bool EatsDvergrFood(string prefab, Diet diet)
		{
			return(System.Array.IndexOf(DvergrFoods, prefab) >= 0 && !(CityOf(diet) == CityKind.Mistlands && prefab == MisthareSupreme));
		}

		/// <summary>
		/// The days of meals below which a city is low on food, and very low
		/// </summary>
		internal const float LowDays = 3f;
		internal const float VeryLowDays = 2f;

		/// <summary>
		/// How much food a city has
		/// </summary>
		internal enum Level
		{
			Enough,
			Low,
			VeryLow
		}

		/// <summary>
		/// Each city's food level when it was last read from its ledger, by its anchor's ZDO, kept while none of its
		/// vikings are loaded
		/// </summary>
		private static readonly Dictionary<ZDOID, Level> levels = new Dictionary<ZDOID, Level>();

		/// <summary>
		/// Whether each city's chests held any of the PC vikings' food when they were last counted
		/// </summary>
		private static readonly Dictionary<ZDOID, bool> pcFoodLeft = new Dictionary<ZDOID, bool>();

		/// <summary>
		/// What a city's food came to when it was counted against its vikings - its meals, the days they last, those on
		/// the PC and NPC vikings' diets eating them (see OnNPCDiet) and the meals they eat in a day
		/// </summary>
		internal struct Count
		{
			public int Food;
			public float Days;
			public int PCs;
			public int NPCs;
			public float PerDay;
		}

		/// <summary>
		/// Each city's food when it was last counted against its vikings, by its anchor's ZDO, for the log
		/// </summary>
		private static readonly Dictionary<ZDOID, Count> counts = new Dictionary<ZDOID, Count>();

		/// <summary>
		/// Gets a city's food level and count from when its food was last counted against its vikings (see Of)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="level">Given its level</param>
		/// <param name="count">Given its count</param>
		/// <returns>True when it has been counted</returns>
		internal static bool LastCount(Village village, out Level level, out Count count)
		{
			ZDOID id = village.Zdo.m_uid;
			level = Level.Enough;
			return(counts.TryGetValue(id, out count) && levels.TryGetValue(id, out level));
		}

		/// <summary>
		/// Describes a city's food level and count for the log
		/// </summary>
		/// <param name="level">Its level</param>
		/// <param name="count">Its count</param>
		/// <returns>Like "very low - 220 meals, 0.6 days for its 48 Vikings on the PC diet and 14 on the NPC diet"</returns>
		internal static string DescribeCount(Level level, Count count)
		{
			return(Describe(level) + " - " + DescribeMeals(count));
		}

		/// <summary>
		/// Describes a city's meals and the days they last its vikings for the log
		/// </summary>
		/// <param name="count">Its count</param>
		/// <returns>Like "220 meals, 0.6 days for its 48 Vikings on the PC diet and 14 on the NPC diet"</returns>
		internal static string DescribeMeals(Count count)
		{
			return(count.Food + " meals, " + count.Days.ToString("F1") + " days for its " + count.PCs + " Vikings on the PC diet and " + count.NPCs + " on the NPC diet");
		}

		/// <summary>
		/// Checks whether a city's chests held any of the PC vikings' food when they were last counted (see Of)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when they did, or they haven't been counted</returns>
		internal static bool PCFoodLeft(Village village)
		{
			return(!pcFoodLeft.TryGetValue(village.Zdo.m_uid, out bool left) || left);
		}

		/// <summary>
		/// Checks whether a food is one of the city's meals, which is what the city's food is counted in - what either kind
		/// of city viking keeps up but the cloudberries (see NPCMeals)
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it is</returns>
		internal static bool CityMeal(string prefab, Diet diet)
		{
			return(System.Array.IndexOf(PCDiet(diet), prefab) >= 0 || System.Array.IndexOf(NPCMeals(diet), prefab) >= 0 || EatsDvergrFood(prefab, diet));
		}

		/// <summary>
		/// Checks whether a food is one either kind of city viking keeps up on any of a city's diets - its meals and the
		/// cloudberries
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <returns>True when it is</returns>
		internal static bool DietFood(string prefab)
		{
			return(prefab == Cloudberry || System.Array.Exists(CityKind.All, (CityKind city) => CityMeal(prefab, DietFor(city, false)) || CityMeal(prefab, DietFor(city, true))));
		}

		/// <summary>
		/// Checks whether a city viking eats the NPC vikings' diet - an NPC viking, but for the Farmers, who work out in
		/// the fields among the dangers there and eat the PC vikings' diet
		/// </summary>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its profession</param>
		/// <returns>True when it does</returns>
		internal static bool OnNPCDiet(bool npc, CityProfessions.Profession profession)
		{
			return(npc && profession != CityProfessions.Profession.Farmer);
		}

		/// <summary>
		/// Checks whether a city viking eats the NPC vikings' diet (see OnNPCDiet), from its ZDO
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it does</returns>
		internal static bool OnNPCDiet(ZDO zdo)
		{
			return(OnNPCDiet(VikingCore.IsNPCPrefab(zdo.GetPrefab()), CityProfessions.Of(zdo)));
		}

		/// <summary>
		/// Checks whether a viking is a city's on the PC vikings' diet, who eats the Dvergr foods ahead of its own (see
		/// KeepUpOrder)
		/// </summary>
		/// <param name="townsfolk">Whether it's one of a city's (see CityFolk.IsTownsfolk)</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="profession">Its profession</param>
		/// <returns>True when it is</returns>
		internal static bool OnPCDiet(bool townsfolk, bool npc, CityProfessions.Profession profession)
		{
			return(townsfolk && !OnNPCDiet(npc, profession));
		}

		/// <summary>
		/// Checks whether a viking is a city's on the PC vikings' diet (see OnPCDiet), from its ZDO
		/// </summary>
		/// <param name="zdo">The viking's ZDO, or null</param>
		/// <returns>True when it is</returns>
		internal static bool OnPCDiet(ZDO zdo)
		{
			return(CityFolk.IsTownsfolk(zdo) && !OnNPCDiet(zdo));
		}

		/// <summary>
		/// Checks whether a viking in a city keeps its foods up on the strongest first (see KeepUpOrder) - one of the
		/// city's own on the PC vikings' diet while the city is low or very low on food, eating its backup food too (see
		/// Eats), so what health it can get comes from the best of it. A traveler staying there eats food of its own,
		/// whatever the city's level
		/// </summary>
		/// <param name="npcDiet">Whether it eats the NPC vikings' diet (see OnNPCDiet)</param>
		/// <param name="traveler">Whether it's a traveler staying there</param>
		/// <param name="level">The city's food level</param>
		/// <returns>True when it does</returns>
		internal static bool StrongestFirst(bool npcDiet, bool traveler, Level level)
		{
			return(!npcDiet && !traveler && level != Level.Enough);
		}

		/// <summary>
		/// Orders two foods for a viking keeping its foods up - for a city's viking on the PC vikings' diet, the Dvergr
		/// foods ahead of any other, and otherwise the weakest first (see VikingFood.TopUpOrder) or the strongest first
		/// (see VikingFood.StrongestOrder)
		/// </summary>
		/// <param name="foodA">The first food's prefab</param>
		/// <param name="healthA">The first food's health</param>
		/// <param name="regenA">How much the first food heals every VikingFood.TickTime seconds</param>
		/// <param name="foodB">The second food's prefab</param>
		/// <param name="healthB">The second food's health</param>
		/// <param name="regenB">How much the second food heals every VikingFood.TickTime seconds</param>
		/// <param name="strongest">Whether the strongest come first</param>
		/// <param name="dvergrFirst">Whether the Dvergr foods come ahead of the rest (see OnPCDiet)</param>
		/// <returns>Less than 0 when the first comes first, more than 0 when the second does, and 0 when they're alike</returns>
		internal static int KeepUpOrder(string foodA, float healthA, float regenA, string foodB, float healthB, float regenB, bool strongest, bool dvergrFirst)
		{
			if (dvergrFirst)
			{
				bool dvergrA = (System.Array.IndexOf(DvergrFoods, foodA) >= 0);
				bool dvergrB = (System.Array.IndexOf(DvergrFoods, foodB) >= 0);
				if (dvergrA != dvergrB)
				{
					return(dvergrA ? -1 : 1);
				}
			}
			return(strongest ? VikingFood.StrongestOrder(healthA, regenA, healthB, regenB) : VikingFood.TopUpOrder(healthA, regenA, healthB, regenB));
		}

		/// <summary>
		/// Checks whether a food is a city's backup food - one no city chest keeps by name, like cooked boar meat or a
		/// trader's sausages, which the Cookhouse's pantry chest keeps (see CityChests.Group.Food) and those on the PC
		/// vikings' diet eat while the city is low on food
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <returns>True when it is</returns>
		internal static bool BackupFood(string prefab)
		{
			return(!CityChests.HasNamedHome(prefab));
		}

		/// <summary>
		/// Checks whether a food is a city's backup food - for a harbor, any but the raw carrots it buys (see
		/// MistlandsSupplies) and what its chests keep by name, like what its cooks and Brewer make things from and the food
		/// made for its feasts and mages (see CityChests.MistlandsRoles)
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it is</returns>
		internal static bool BackupFood(string prefab, CityKind city)
		{
			return(!(city == CityKind.Mistlands && prefab == MistlandsSupplies.Carrot) && !CityChests.HasNamedHome(prefab, city));
		}

		/// <summary>
		/// Checks whether a city viking keeping its foods up eats a food - its diet's (see InDiet), for one on the PC
		/// vikings' diet with none of its own food to eat the cloudberries, and in a Deep North city the lingonberries its
		/// cooks make things from, and for one on the PC vikings' diet, the city's
		/// backup food while it's low on food (see BackupFood) and its stockpiled food while it's very low (see
		/// Stockpiled)
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="npc">Whether the viking eats the NPC vikings' diet (see OnNPCDiet)</param>
		/// <param name="ownFoodGone">Whether a viking on the PC vikings' diet has none of its own food to eat</param>
		/// <param name="level">The city's food level</param>
		/// <param name="diet">The city's diet</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it does</returns>
		internal static bool Eats(string prefab, bool npc, bool ownFoodGone, Level level, Diet diet, CityKind city = null)
		{
			if (InDiet(prefab, npc, diet))
			{
				return(true);
			}
			bool berry = (prefab == Cloudberry || (city == CityKind.DeepNorth && prefab == Lingonberry));
			return(!npc && ((ownFoodGone && berry) || (level != Level.Enough && BackupFood(prefab, city)) || (level == Level.VeryLow && prefab == Stockpiled(city))));
		}

		/// <summary>
		/// Checks whether a food is one a city viking keeps up - its diet's, and for a PC viking the Dvergr foods
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it is</returns>
		internal static bool InDiet(string prefab, bool npc, Diet diet)
		{
			return(System.Array.IndexOf((npc ? NPCDiet(diet) : PCDiet(diet)), prefab) >= 0 || (!npc && EatsDvergrFood(prefab, diet)));
		}

		/// <summary>
		/// Works out how many of a diet's foods a viking eats in a day, each eaten again once it's 60% worn off
		/// </summary>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTimes">How long each food of the diet lasts, in seconds</param>
		/// <returns>How many</returns>
		internal static float MealsPerDay(float dayLength, float[] burnTimes)
		{
			float meals = 0f;
			foreach (float burn in burnTimes)
			{
				if (burn > 0f)
				{
					meals += dayLength / (burn * (1f - VikingFood.CityTopUpShare));
				}
			}
			return(meals);
		}

		/// <summary>
		/// Works out how many of a food some vikings eat in a number of days - those whose diet has it (see InDiet), each
		/// eating it again once it's 60% worn off (see MealsPerDay)
		/// </summary>
		/// <param name="food">The food's prefab</param>
		/// <param name="days">How many days</param>
		/// <param name="pcs">How many of them eat the PC vikings' diet (see OnNPCDiet)</param>
		/// <param name="npcs">How many of them eat the NPC vikings' diet</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>How many, rounded up</returns>
		internal static int Eaten(string food, float days, int pcs, int npcs, float dayLength, float burnTime, Diet diet)
		{
			int eaters = (InDiet(food, false, diet) ? pcs : 0) + (InDiet(food, true, diet) ? npcs : 0);
			return(Mathf.CeilToInt(days * eaters * MealsPerDay(dayLength, new[] { burnTime })));
		}

		/// <summary>
		/// Counts how many of a city's vikings eat the PC and the NPC vikings' diet (see OnNPCDiet) with every place in
		/// it filled, so those out on quests and the dead soon to be replaced count too. A city's Dvergr, who eat only to
		/// heal, count toward neither
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="npcJarl">Whether its Jarl is an NPC viking</param>
		/// <param name="pcs">Given how many eat the PC vikings' diet</param>
		/// <param name="npcs">Given how many eat the NPC vikings' diet</param>
		internal static void CountDiets(CityKind city, bool npcJarl, out int pcs, out int npcs)
		{
			npcs = (OnNPCDiet(npcJarl, CityProfessions.Profession.Jarl) ? 1 : 0);
			pcs = 1 - npcs;
			foreach (CityProfessions.Slot slot in city.Slots)
			{
				int eaters = (slot.Dvergr ? 0 : slot.Count);
				bool npcDiet = OnNPCDiet(slot.NPC, slot.Profession);
				npcs += (npcDiet ? eaters : 0);
				pcs += (npcDiet ? 0 : eaters);
			}
		}

		/// <summary>
		/// Counts how many of a city's vikings eat the PC and the NPC vikings' diet with every place in it filled
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="pcs">Given how many eat the PC vikings' diet</param>
		/// <param name="npcs">Given how many eat the NPC vikings' diet</param>
		public static void CountDiets(Village village, out int pcs, out int npcs)
		{
			CountDiets(CityKind.Of(village), CityFolk.StartsWithNPCJarl(village), out pcs, out npcs);
		}

		/// <summary>
		/// Works out a city's food level from the days of meals its chests hold - very low below VeryLowDays, and kept
		/// very low until it's back to LowDays, then low below LowDays
		/// </summary>
		/// <param name="days">How many days of meals the chests hold for every viking</param>
		/// <param name="was">Its level when it was last worked out</param>
		/// <returns>Its level</returns>
		internal static Level LevelFor(float days, Level was)
		{
			if (days < VeryLowDays || (was == Level.VeryLow && days < LowDays))
			{
				return(Level.VeryLow);
			}
			return((days < LowDays) ? Level.Low : Level.Enough);
		}

		/// <summary>
		/// Works out how many days of meals a city's food lasts its vikings
		/// </summary>
		/// <param name="food">How many of the city's meals its chests hold</param>
		/// <param name="mealsPerDay">How many its vikings eat in a day between them</param>
		/// <returns>The days</returns>
		internal static float Days(int food, float mealsPerDay)
		{
			return((mealsPerDay > 0f) ? food / mealsPerDay : float.MaxValue);
		}

		/// <summary>
		/// Reads how long a food lasts
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <returns>Its burn time, in seconds, or 0 when there's no such item</returns>
		internal static float BurnTime(string prefab)
		{
			GameObject item = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(prefab) : null);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			return((drop != null) ? drop.m_itemData.m_shared.m_foodBurnTime : 0f);
		}

		/// <summary>
		/// Works out the food level a city keeps between counts, and while none of its vikings are loaded to count
		/// against its food
		/// </summary>
		/// <param name="known">Whether its level has been worked out before</param>
		/// <param name="was">Its level when it was last worked out</param>
		/// <returns>That level, or enough when it has none</returns>
		internal static Level KeptLevel(bool known, Level was)
		{
			return((known ? was : Level.Enough));
		}

		/// <summary>
		/// Gets a city's food level from its ledger (see CityLedger), noting it and its count for the log - or while the
		/// ledger has no count, with none of the city's vikings loaded, the level it last had (see KeptLevel)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>Its level</returns>
		internal static Level Of(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			CityLedger ledger = CityLedger.Of(village);
			if (ledger != null)
			{
				pcFoodLeft[id] = ledger.PCFoodLeft;
			}
			if (ledger == null || !ledger.FoodCounted)
			{
				return(KeptLevel(levels.TryGetValue(id, out Level was), was));
			}
			levels[id] = ledger.Food;
			counts[id] = ledger.FoodCount;
			return(ledger.Food);
		}

		/// <summary>
		/// Counts a city's food for its ledger (see CityLedger), the city's meals in its chests and carried by its loaded
		/// vikings - the day's food each restocked (see CityRestock) - against what its vikings eat in a day, leaving out
		/// what the chest of feasts holds, which no one eats from and whose feasts are counted by their servings, and its
		/// shared stock, writing a change of its level to the log. With none of its vikings loaded, it counts nothing
		/// and writes nothing, so the first line written is for a city with vikings in it. Its PC and NPC Dvergr aren't
		/// counted
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">The city's chests</param>
		/// <param name="carried">What its loaded vikings carry, by prefab name</param>
		/// <param name="servings">The servings of its feasts, set out or not (see CityFeasts.ServingsIn)</param>
		/// <param name="stockpile">What it has in its shared stock (see SharedStockHeld)</param>
		/// <param name="diet">The city's diet</param>
		/// <param name="known">Whether its level was counted before</param>
		/// <param name="was">Its level when it was last counted</param>
		/// <param name="level">Given its level</param>
		/// <param name="count">Given its count</param>
		/// <param name="pcFoodLeftNow">Given whether its chests hold any of the PC vikings' food, counted either way</param>
		/// <returns>False when none of its vikings are loaded to count against</returns>
		internal static bool CountFood(Village village, List<Container> chests, Dictionary<string, int> carried, int servings, int stockpile, Diet diet, bool known, Level was, out Level level, out Count count, out bool pcFoodLeftNow)
		{
			level = KeptLevel(known, was);
			count = default;
			CityKind city = CityKind.BaseOf(village);
			int feasts = (OnFeasts(diet) ? servings : 0);
			int food = feasts - stockpile;
			int pcFood = feasts;
			foreach (Container chest in chests)
			{
				if (CityChests.RoleNameOf(chest) == CityFeasts.Chest)
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					string name = PrefabNames.Of(item.m_dropPrefab);
					bool emergency = (level == Level.VeryLow && name == Stockpiled(city));
					if (name != null && CityMeal(name, diet))
					{
						food += item.m_stack;
						pcFood += ((emergency || InDiet(name, false, diet)) ? item.m_stack : 0);
					}
					else if (name != null && VikingFood.IsFood(item) && (emergency || BackupFood(name, city)))
					{
						pcFood += item.m_stack;
					}
				}
			}
			pcFoodLeftNow = (pcFood > 0);
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			float pcMeals = MealsPerDay(dayLength, System.Array.ConvertAll(PCDiet(diet), BurnTime));
			float npcMeals = MealsPerDay(dayLength, System.Array.ConvertAll(NPCMeals(diet), BurnTime));
			int pcs = 0;
			int npcs = 0;
			foreach (Character viking in village.Vikings())
			{
				// The Dvergr eat only to heal
				if (VikingCore.IsVillageDvergr(viking))
				{
					continue;
				}
				ZNetView view = viking.m_nview;
				if ((view != null && view.IsValid()) ? OnNPCDiet(view.GetZDO()) : VikingCore.IsNPCViking(viking))
				{
					npcs++;
				}
				else
				{
					pcs++;
				}
			}
			// The day's food each carries is the city's too (see CityRestock)
			foreach (KeyValuePair<string, int> item in carried)
			{
				if (CityMeal(item.Key, diet))
				{
					food += item.Value;
				}
			}
			if (pcs + npcs == 0)
			{
				return(false);
			}
			float perDay = pcs * pcMeals + npcs * npcMeals;
			float days = Days(food, perDay);
			level = LevelFor(days, KeptLevel(known, was));
			count = new Count { Food = food, Days = days, PCs = pcs, NPCs = npcs, PerDay = perDay };
			if (!known || level != was)
			{
				Plugin.Log.LogInfo("City: the food of the city at " + Coords.Of(village.Farm) + " is " + DescribeCount(level, count));
			}
			return(true);
		}

		/// <summary>
		/// Names a food level for the log
		/// </summary>
		/// <param name="level">The level</param>
		/// <returns>Its name</returns>
		internal static string Describe(Level level)
		{
			switch (level)
			{
				case Level.Low:
					return("low");
				case Level.VeryLow:
					return("very low");
			}
			return("enough");
		}

		/// <summary>
		/// Checks whether an NPC viking of a city leaves a food to the PC vikings - while the city is low on food the onion
		/// soup, or in another kind of city every food of the PC vikings' but its shared stock (see SharedStock), and every
		/// food once none of the PC vikings' food is left
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <param name="level">The city's food level</param>
		/// <param name="pcFoodLeft">Whether the chests hold any of the PC vikings' food</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it leaves it</returns>
		internal static bool LeftForPC(string prefab, Level level, bool pcFoodLeft, Diet diet)
		{
			if (level == Level.Enough)
			{
				return(false);
			}
			return(!pcFoodLeft || (prefab != SharedStock(CityOf(diet)) && System.Array.IndexOf(PCDiet(diet), prefab) >= 0));
		}

		/// <summary>
		/// Checks whether a city viking eats servings of the city's feasts - with the feast in its diet, and on the NPC
		/// vikings' diet, only while it doesn't leave it to the PC vikings (see LeftForPC)
		/// </summary>
		/// <param name="served">The feast's prefab once it's set out</param>
		/// <param name="npc">Whether the viking eats the NPC vikings' diet (see OnNPCDiet)</param>
		/// <param name="level">The city's food level</param>
		/// <param name="pcFoodLeft">Whether the chests hold any of the PC vikings' food</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it does</returns>
		internal static bool EatsFeast(string served, bool npc, Level level, bool pcFoodLeft, Diet diet)
		{
			return(InDiet(served, npc, diet) && !(npc && LeftForPC(served, level, pcFoodLeft, diet)));
		}

		/// <summary>
		/// Finds which of some foods a city has the least of, for a cook choosing what to cook next, so none of them waits
		/// for another's chest to fill
		/// </summary>
		/// <param name="held">How many of each food the city has</param>
		/// <returns>The places in the list of those it has the least of, none for an empty list</returns>
		internal static List<int> Scarcest(List<int> held)
		{
			List<int> places = new List<int>();
			for (int i = 0; i < held.Count; i++)
			{
				if (places.Count > 0 && held[i] < held[places[0]])
				{
					places.Clear();
				}
				if (places.Count == 0 || held[i] == held[places[0]])
				{
					places.Add(i);
				}
			}
			return(places);
		}

		/// <summary>
		/// How many fewer days of a meal than of the food it cooks next a city has before its cook makes the meal ahead
		/// of cooking more (see MealFirst)
		/// </summary>
		internal const float MealFirstGap = 0.25f;

		/// <summary>
		/// Checks whether a city's cook with empty stations makes a meal ahead of cooking more - while the city has fewer
		/// days of it than of the food the cook would cook next, starting once it's MealFirstGap behind and going on until
		/// it has caught up, so the cook doesn't turn from one to the other with every batch. While the city is low on
		/// food the cooking goes on, since it makes more food in the same time
		/// </summary>
		/// <param name="level">The city's food level</param>
		/// <param name="mealDays">How many days of the meal the city has</param>
		/// <param name="cookedDays">How many days it has of the food the cook would cook next, or float.MaxValue when no
		/// one eats it</param>
		/// <param name="catchingUp">Whether the cook is making the meal ahead of cooking already</param>
		/// <returns>True when it does</returns>
		internal static bool MealFirst(Level level, float mealDays, float cookedDays, bool catchingUp)
		{
			// Food no one eats is a stockpile, whose days say nothing of what the city is short of
			if (level != Level.Enough || cookedDays == float.MaxValue)
			{
				return(false);
			}
			return(mealDays < cookedDays - (catchingUp ? 0f : MealFirstGap));
		}

		/// <summary>
		/// The foods the Chef and Baker make (see Makes), those of a harbor's, an Ashlands city's and a Deep North city's,
		/// those of any kind of city's (see MakesAnywhere), and none for the other professions
		/// </summary>
		private static readonly string[] ChefFoods = { "CookedLoxMeat", CookedDeerMeat, "OnionSoup" };
		private static readonly string[] MistlandsChefFoods = { CookedSeekerMeat, CookedHareMeat, CookedFish, Porridge, SeekerAspic };
		private static readonly string[] AshlandsChefFoods = { CookedAsksvin, CookedVolture, OnionSoup, ScorchingMedley, BerryBroth, MarinatedGreens };
		private static readonly string[] AllChefFoods = { "CookedLoxMeat", CookedDeerMeat, OnionSoup, CookedSeekerMeat, CookedHareMeat, CookedFish, Porridge, SeekerAspic, CookedAsksvin, CookedVolture, ScorchingMedley, BerryBroth, MarinatedGreens, CookedMoose, MeatInBread, Meatballs };
		private static readonly string[] DeepNorthChefFoods = { CookedMoose, MeatInBread, Meatballs };
		private static readonly string[] BakerFoods = { CityFeasts.Item, LoxPie, "Bread" };
		private static readonly string[] MistlandsBakerFoods = { CityFeasts.MistlandsItem, MisthareSupreme };
		private static readonly string[] AshlandsBakerFoods = { CityFeasts.AshlandsItem };
		private static readonly string[] DeepNorthBakerFoods = { CityFeasts.DeepNorthItem, CookedBlubber, OvenPancake };
		private static readonly string[] AllBakerFoods = { CityFeasts.Item, LoxPie, "Bread", CityFeasts.MistlandsItem, MisthareSupreme, CityFeasts.AshlandsItem, CityFeasts.DeepNorthItem, CookedBlubber, OvenPancake };
		private static readonly string[] NoFoods = new string[0];

		/// <summary>
		/// The lox meat pies the Baker makes feasts from, which no one eats on their own
		/// </summary>
		internal const string LoxPie = "LoxPie";

		/// <summary>
		/// What the Baker makes at the food preparation table for the ovens, by prefab name, and the food each bakes into
		/// </summary>
		internal static readonly Dictionary<string, string> Unbaked = new Dictionary<string, string>
		{
			{ "BreadDough", "Bread" },
			{ "LoxPieUncooked", LoxPie },
			{ UnbakedMisthare, MisthareSupreme },
			{ UnbakedPancake, OvenPancake }
		};

		/// <summary>
		/// Counts the Chef's and Baker's foods under way in the city for its ledger, each once (see CityLedger.Brewing and
		/// Coming) - what's waiting to be baked as the food it bakes into, and the food on the stations, carried to be put
		/// away or lying about. Raw meat and flour are stock rather than food under way, so they aren't counted
		/// </summary>
		/// <param name="ledger">The ledger, with its chests counted, filled</param>
		/// <param name="onStations">How many of each food are on the cooking stations and ovens, raw food as what it cooks
		/// into, by prefab name</param>
		/// <param name="outOfChests">How many of each item are on their way to a chest or station, or lying where they can be
		/// picked up, by prefab name</param>
		internal static void CountUnderWay(CityLedger ledger, Dictionary<string, int> onStations, Dictionary<string, int> outOfChests)
		{
			foreach (CityProfessions.Profession profession in Professions)
			{
				foreach (string food in MakesAnywhere(profession))
				{
					CityLedger.Add(ledger.Coming, food, CityLedger.Get(onStations, food) + CityLedger.Get(outOfChests, food));
				}
			}
			foreach (KeyValuePair<string, string> unbaked in Unbaked)
			{
				CityLedger.Add(ledger.Brewing, unbaked.Value, CityLedger.Get(ledger.Stored, unbaked.Key) + CityLedger.Get(outOfChests, unbaked.Key));
			}
		}

		/// <summary>
		/// Lists the foods a profession makes (see PLAINS_CITIES.md's Chef and Baker) - the Chef cooking lox and deer meat and
		/// making onion soup, the Baker baking bread and lox meat pies and making Plains feasts from them. In a harbor, the
		/// Chef cooks seeker meat, hare meat and fish and makes Yggdrasil porridge for its Mistlands feasts and mages and
		/// seeker aspic for its mages (see CityMageFood), and the Baker bakes Misthare Supreme and makes the feasts. In an
		/// Ashlands city, the Chefs cook asksvin tails and volture meat and make onion soup, the Scorching Medley of its
		/// Ashlands feasts and its mages' food, and the Baker makes the feasts. In a Deep North city, the Chef cooks moose
		/// meat and makes Meat in Bread and the mages' Meatballs and Poteitr, and the Baker makes the feasts and bakes seal
		/// blubber and the mages' oven pancakes. The list is shared, so it's only read
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The foods' prefab names, none for a profession that makes none</returns>
		internal static string[] Makes(CityProfessions.Profession profession, CityKind city = null)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Chef:
					if (city == CityKind.Ashlands)
					{
						return(AshlandsChefFoods);
					}
					if (city == CityKind.DeepNorth)
					{
						return(DeepNorthChefFoods);
					}
					return((city == CityKind.Mistlands) ? MistlandsChefFoods : ChefFoods);
				case CityProfessions.Profession.Baker:
					if (city == CityKind.Ashlands)
					{
						return(AshlandsBakerFoods);
					}
					if (city == CityKind.DeepNorth)
					{
						return(DeepNorthBakerFoods);
					}
					return((city == CityKind.Mistlands) ? MistlandsBakerFoods : BakerFoods);
				default:
					return(NoFoods);
			}
		}

		/// <summary>
		/// Lists the foods a profession makes in any kind of city (see Makes), for what goes by a ledger, which counts only
		/// its own city's. The list is shared, so it's only read
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The foods' prefab names, none for a profession that makes none</returns>
		internal static string[] MakesAnywhere(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Chef:
					return(AllChefFoods);
				case CityProfessions.Profession.Baker:
					return(AllBakerFoods);
				default:
					return(NoFoods);
			}
		}

		/// <summary>
		/// Checks whether a food is one a profession makes (see Makes) - for a cooking station's foods, so a city's Chef
		/// sees only to the cooking stations and its Baker only to the oven
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="food">The food's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when it is</returns>
		internal static bool Makes(CityProfessions.Profession profession, string food, CityKind city = null)
		{
			return(System.Array.IndexOf(Makes(profession, city), food) >= 0);
		}

		/// <summary>
		/// Every city profession, for finding whether any makes a food (see AnyMakes)
		/// </summary>
		private static readonly CityProfessions.Profession[] Professions = (CityProfessions.Profession[])System.Enum.GetValues(typeof(CityProfessions.Profession));

		/// <summary>
		/// Checks whether some city profession makes a food (see Makes)
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when one does</returns>
		internal static bool AnyMakes(string food, CityKind city = null)
		{
			foreach (CityProfessions.Profession profession in Professions)
			{
				if (Makes(profession, food, city))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a village's chests hold back raw food from its cooking stations for a meal (see
		/// VillageLife.UpdateMealReserve) - for any meal outside a city, and in a city only for one its cooks make (see
		/// AnyMakes), so a city doesn't keep bread dough for fish 'n' bread it never makes
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="meal">The meal's prefab name - for dough or an unbaked pie, what the oven bakes it into</param>
		/// <param name="kind">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>True when they do</returns>
		internal static bool HoldsBackFor(bool city, string meal, CityKind kind = null)
		{
			return(!city || AnyMakes(meal, kind));
		}

		/// <summary>
		/// The meat a city's Farmers and Farm Guards slaughter its lox for, and the Cookhouse's chest it's kept in (see
		/// CityChests), which a harbor keeps its raw seeker meat in, an Ashlands city its asksvin tails and a Deep North city
		/// its moose meat, its pantry, which a harbor keeps its raw hare meat in and an Ashlands city its volture meat, and the
		/// Bakery's chest a Deep North city keeps its raw seal blubber in
		/// </summary>
		internal const string LoxMeat = "LoxMeat";
		internal const string LoxMeatChest = "Cookhouse:3";
		internal const string PantryChest = "Cookhouse:2";
		internal const string BlubberChest = "Bakery:6";

		/// <summary>
		/// The meat a kind of city's Hunters bring home from a hunt for no meat by name, and the chest each is kept in - a
		/// Plains city's lox meat, a harbor's seeker and hare meat, which one hunt in the Mistlands brings both of, an
		/// Ashlands city's asksvin tails and volture meat, and a Deep North city's moose meat and seal blubber
		/// </summary>
		private static readonly KeyValuePair<string, string>[] PlainsHunted = { new KeyValuePair<string, string>(LoxMeat, LoxMeatChest) };
		private static readonly KeyValuePair<string, string>[] MistlandsHunted = { new KeyValuePair<string, string>(SeekerMeat, LoxMeatChest), new KeyValuePair<string, string>(HareMeat, PantryChest) };
		private static readonly KeyValuePair<string, string>[] AshlandsHunted = { new KeyValuePair<string, string>(AsksvinTail, LoxMeatChest), new KeyValuePair<string, string>(VoltureMeat, PantryChest) };
		private static readonly KeyValuePair<string, string>[] DeepNorthHunted = { new KeyValuePair<string, string>(MooseMeat, LoxMeatChest), new KeyValuePair<string, string>(SealBlubber, BlubberChest) };

		/// <summary>
		/// Gets the meat a city's Hunters bring home from a hunt for no meat by name, and the chest each is kept in
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>Each meat's prefab name with its chest's role's name, only read</returns>
		internal static KeyValuePair<string, string>[] Hunted(CityKind city)
		{
			if (city == CityKind.Ashlands)
			{
				return(AshlandsHunted);
			}
			if (city == CityKind.DeepNorth)
			{
				return(DeepNorthHunted);
			}
			return((city == CityKind.Mistlands) ? MistlandsHunted : PlainsHunted);
		}

		/// <summary>
		/// Works out how much of a meat a city wants - as much as its chest keeps
		/// </summary>
		/// <param name="meat">The meat with its chest's role's name (see Hunted)</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <param name="slots">How many slots the chest has</param>
		/// <param name="maxStack">How many of the meat make a stack</param>
		/// <returns>How much</returns>
		internal static int MeatWanted(KeyValuePair<string, string> meat, CityKind city, int slots, int maxStack)
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(meat.Value, city);
			CityChests.Kept kept = CityChests.KeptBy(keeps, new CityChests.Facts { Prefab = meat.Key, MaxStack = maxStack });
			return((kept != null) ? CityChests.Limit(keeps, kept, slots, maxStack) : 0);
		}

		/// <summary>
		/// Checks whether a city still needs lox meat, or the meat another kind of city hunts, by its ledger (see
		/// LoxMeatShort)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it needs more</returns>
		internal static bool LoxMeatNeeded(Village village)
		{
			CityLedger ledger = CityLedger.Of(village);
			return(ledger != null && ledger.LoxMeatShort > 0);
		}

		/// <summary>
		/// Works out how much less lox meat a city holds in all its chests, the Farmhouse's among them, than the
		/// Cookhouse's chest of it keeps - or in another kind of city, how much less of each meat it hunts than their chests
		/// keep, what each lacks added up (see Hunted)
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>How much less, or 0 when it has enough or no chest for it</returns>
		internal static int LoxMeatShort(List<Container> chests, CityKind city)
		{
			int lacking = 0;
			foreach (KeyValuePair<string, string> meat in Hunted(city))
			{
				lacking += MeatShort(chests, meat, city);
			}
			return(lacking);
		}

		/// <summary>
		/// Works out how much less of a meat a city holds in all its chests than its own chest keeps (see MeatWanted)
		/// </summary>
		/// <param name="chests">The city's chests</param>
		/// <param name="meat">The meat with its chest's role's name (see Hunted)</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>How much less, or 0 when it has enough or no chest for it</returns>
		private static int MeatShort(List<Container> chests, KeyValuePair<string, string> meat, CityKind city)
		{
			Container store = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == meat.Value);
			if (store == null)
			{
				return(0);
			}
			GameObject prefab = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(meat.Key) : null);
			ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return(0);
			}
			Inventory inventory = store.GetInventory();
			int wanted = MeatWanted(meat, city, inventory.m_width * inventory.m_height, Mathf.Max(1, drop.m_itemData.m_shared.m_maxStackSize));
			int held = 0;
			foreach (Container chest in chests)
			{
				held += CityChests.Held(chest, meat.Key);
			}
			return(Mathf.Max(0, wanted - held));
		}

		/// <summary>
		/// Forgets every city's food level as the world is left
		/// </summary>
		internal static void Forget()
		{
			levels.Clear();
			pcFoodLeft.Clear();
			counts.Clear();
			CityLedger.Forget();
		}
	}
}
