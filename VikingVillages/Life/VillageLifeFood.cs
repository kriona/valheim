using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Food - the cooking stations a viking cooks and tends at, the raw and cooked food it takes, the skill it raises,
	/// and the food in the village's chests it eats from
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a cooking station for the viking to cook at and claims it, unless a fight comes first (see FightFirst)
		/// </summary>
		/// <returns>The job, or null when there's nothing to cook, nowhere to cook it or a fight to see to</returns>
		private Job FindCookWork()
		{
			CookingStation station = FindCookStation(false);
			if (station != null && !FightFirst() && ClaimObject(station.GetComponent<ZNetView>()))
			{
				return(new CookJob(this, station));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a fight keeps the viking from starting at a cooking station - it's after an enemy, was hurt in
		/// the last AttackedTime seconds, or senses a threat it would go after (see NearestThreat and LetsGoOfTarget),
		/// which its AI only looks for every few seconds, like the next enemy once it has killed one. An NPC viking
		/// doesn't fight, so nothing does
		/// </summary>
		/// <remarks>
		/// Looking for a threat goes through every creature loaded, so it's asked once there's a station to see to
		/// </remarks>
		/// <returns>True when one does</returns>
		private bool FightFirst()
		{
			if (Peaceful())
			{
				return(false);
			}
			if (ai.m_targetCreature != null || ai.m_timeSinceHurt < AttackedTime)
			{
				return(true);
			}
			Character threat = NearestThreat();
			return(threat != null && !LetsGoOfTarget(threat));
		}

		/// <summary>
		/// Finds the nearest cooking station the viking could cook at, with no other viking cooking there and not one it
		/// couldn't get to lately (see Avoided) - unless only what it carries counts, one with food on it to tend first,
		/// done food before food still cooking, so it's taken off before it burns, whoever put it on; then one lit, with
		/// an empty slot, and raw food it cooks carried by the viking or, unless only what it carries counts, in one of
		/// the village's chests within reach (see FetchesRawFrom)
		/// </summary>
		/// <param name="carriedOnly">True to only count the raw food the viking carries</param>
		/// <returns>The station, or null when there's none</returns>
		private CookingStation FindCookStation(bool carriedOnly)
		{
			List<CookingStation> stations = VillageCooking.Stations(village, transform.position);
			if (!carriedOnly)
			{
				CookingStation tend = FindTendStation(stations);
				if (tend != null)
				{
					return(tend);
				}
			}
			List<Container> chests = null;
			// The stations the chests hold nothing for, as they hold nothing for the others like them either
			List<CookingStation> without = new List<CookingStation>();
			foreach (CookingStation station in stations)
			{
				ZNetView view = station.GetComponent<ZNetView>();
				if (!VillageCooking.IsLit(station) || VillageCooking.FreeSlots(station) == 0 || !IsFree(view) || Avoided(view.GetZDO().m_uid))
				{
					continue;
				}
				if (CarriedRaw(station) == null)
				{
					if (carriedOnly)
					{
						continue;
					}
					if (without.Exists((CookingStation other) => VillageCooking.CookAlike(other, station)))
					{
						continue;
					}
					if (chests == null)
					{
						chests = UsableChests();
					}
					if (!chests.Exists((Container chest) => FetchesRawFrom(chest, station, chests)))
					{
						without.Add(station);
						continue;
					}
				}
				return(station);
			}
			return(null);
		}

		/// <summary>
		/// Finds the nearest cooking station with food on it to tend, no other viking at it, not one the viking couldn't
		/// get to lately (see Avoided) and in a city one of its own (see CooksAt) - done food first, then food still
		/// cooking over a lit fire
		/// </summary>
		/// <param name="stations">The village's stations, nearest first</param>
		/// <param name="doneOnly">True to only count done food, which burns next</param>
		/// <returns>The station, or null when none needs tending</returns>
		private CookingStation FindTendStation(List<CookingStation> stations, bool doneOnly = false)
		{
			CookingStation cooking = null;
			foreach (CookingStation station in stations)
			{
				ZNetView view = station.GetComponent<ZNetView>();
				if (!IsFree(view) || Avoided(view.GetZDO().m_uid) || !CooksAt(station))
				{
					continue;
				}
				if (station.HaveDoneItem())
				{
					return(station);
				}
				if (!doneOnly && cooking == null && VillageCooking.IsLit(station) && station.HaveUncookedItem())
				{
					cooking = station;
				}
			}
			return(cooking);
		}

		/// <summary>
		/// Checks whether the viking sees to a cooking station - any outside a city, and in a city only one that makes
		/// one of its profession's foods (see CityFood.Makes), however full their chests are, so a city's Chef and
		/// Baker each keep to their own stations and never hold the other's
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True when it does</returns>
		private bool CooksAt(CookingStation station)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			CityKind city = CityKind.BaseOf(village);
			foreach (CookingStation.ItemConversion conversion in station.m_conversion)
			{
				if (conversion.m_to != null && CityFood.Makes(profession, PrefabNames.Of(conversion.m_to.gameObject), city))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking sees to the village's cooking stations - taking done food off them, or cooking raw
		/// food it carries - which any viking does outside a city, and in a city only one whose profession cooks, the Chef
		/// and the Baker, in its work time (see CityLets), since they do all of the city's cooking
		/// </summary>
		/// <returns>True when it does</returns>
		private bool TendsStations()
		{
			return(CityLets(CityChores.Chore.Cook));
		}

		/// <summary>
		/// Finds work tending food already on a cooking station, so it's taken off before it burns, unless a fight comes
		/// first (see FightFirst)
		/// </summary>
		/// <param name="doneOnly">True to only tend done food, which burns next</param>
		/// <param name="takeOffOnly">True to only take off the done food, rather than cook on after (see
		/// CookJob)</param>
		/// <returns>The job, or null when no station needs tending or there's a fight to see to</returns>
		private Job FindTendWork(bool doneOnly = false, bool takeOffOnly = false)
		{
			if (!TendsStations())
			{
				return(null);
			}
			CookingStation station = FindTendStation(VillageCooking.Stations(village, transform.position), doneOnly);
			if (station != null && !FightFirst() && ClaimObject(station.GetComponent<ZNetView>()))
			{
				return(new CookJob(this, station, takeOffOnly));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether the viking leaves its job a moment to take done food off a cooking station before it burns -
		/// resting or gathering by the fire, talking, repairing, building back, stocking the chests with wood, or keeping
		/// guard through a raid, all of which it picks up again after - but not while it's held back by what a piece it
		/// builds back takes (see HaulsForRebuild)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool TakesOffDoneFood()
		{
			if (HaulsForRebuild())
			{
				return(false);
			}
			return(job is GatherJob || job is TalkJob || job is RepairJob || job is RebuildJob || job is StockJob || job is GuardJob);
		}

		/// <summary>
		/// Finds raw food the viking carries that a cooking station cooks - not what the village's chests are short of
		/// for meals at the cauldron (see MealShort), which goes into a chest instead, and in a city only what cooks into
		/// one of its profession's foods while there's room for it (see CityCooks). Of several, it's the one that cooks
		/// into what feeds best (see RawBestFirst)
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The food, or null when it carries none</returns>
		private ItemDrop.ItemData CarriedRaw(CookingStation station)
		{
			List<Container> chests = (village.IsCity() ? UsableChests() : null);
			return(RawBestFirst(humanoid.GetInventory(), station).Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && !MealShort(PrefabNames.Of(item.m_dropPrefab)) && CityCooks(station, item, chests)));
		}

		/// <summary>
		/// Lists the raw food in an inventory that a cooking station cooks, what cooks into the food that feeds best
		/// first, by its health and stamina - so an oven bakes the unbaked lox pies before the bread dough
		/// </summary>
		/// <param name="inventory">The inventory</param>
		/// <param name="station">The station</param>
		/// <returns>The stacks, those that feed alike in the inventory's order</returns>
		private static List<ItemDrop.ItemData> RawBestFirst(Inventory inventory, CookingStation station)
		{
			return(BestFirst(inventory.GetAllItems().FindAll((ItemDrop.ItemData item) => VillageCooking.Cooks(station, item)), (ItemDrop.ItemData item) => CookedFeeds(station, item)));
		}

		/// <summary>
		/// Works out how well what a cooking station cooks a raw food into feeds (see VikingFood.Feeds)
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="raw">The raw food</param>
		/// <returns>How well, or 0 when the station doesn't cook it</returns>
		private static float CookedFeeds(CookingStation station, ItemDrop.ItemData raw)
		{
			CookingStation.ItemConversion conversion = station.GetItemConversion(PrefabNames.Of(raw.m_dropPrefab));
			if (conversion == null || conversion.m_to == null)
			{
				return(0f);
			}
			return(VikingFood.Feeds(conversion.m_to.m_itemData.m_shared));
		}

		/// <summary>
		/// Puts things in order of how well they feed, the best first, those that feed alike keeping their order
		/// </summary>
		/// <typeparam name="T">The things</typeparam>
		/// <param name="things">The things</param>
		/// <param name="feeds">Works out how well one feeds</param>
		/// <returns>The things in order</returns>
		internal static List<T> BestFirst<T>(List<T> things, System.Func<T, float> feeds)
		{
			if (things.Count < 2)
			{
				return(things);
			}
			List<T> sorted = new List<T>(things.Count);
			List<float> values = new List<float>(things.Count);
			foreach (T thing in things)
			{
				float value = -feeds(thing);
				int at = VillageCooking.SortedPlace(values, value);
				values.Insert(at, value);
				sorted.Insert(at, thing);
			}
			return(sorted);
		}

		/// <summary>
		/// Checks whether the viking cooks a raw food at a station - any outside a city, and in a city only one that cooks
		/// into a food its profession makes, while its chest has room for more of it (see CityMakes), and that's done
		/// before its work ends (see CooksBeforeWorkEnds)
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="raw">The raw food</param>
		/// <param name="chests">The village's chests the viking may use, or null outside a city</param>
		/// <returns>True when it cooks it</returns>
		private bool CityCooks(CookingStation station, ItemDrop.ItemData raw, List<Container> chests)
		{
			if (chests == null || raw.m_dropPrefab == null)
			{
				return(true);
			}
			CookingStation.ItemConversion conversion = station.GetItemConversion(PrefabNames.Of(raw.m_dropPrefab));
			return(conversion != null && conversion.m_to != null && CityMakes(conversion.m_to.gameObject.name, chests) && CooksBeforeWorkEnds(station, conversion));
		}

		/// <summary>
		/// How long before its work ends a city's cook has to have food done by, in seconds, to take it off and put it
		/// away before it leaves
		/// </summary>
		private const float CookWorkEndMargin = 10f;

		/// <summary>
		/// Checks whether food put on a station now is done with time to take it off before a cook's work ends - since
		/// no other viking of a city looks at the stations, food left on them burns
		/// </summary>
		/// <param name="secondsLeft">How long until its work ends, in seconds</param>
		/// <param name="cookTime">How long the food takes to cook, in seconds</param>
		/// <returns>True when it is</returns>
		internal static bool CookFitsWork(float secondsLeft, float cookTime)
		{
			return(secondsLeft >= cookTime + CookWorkEndMargin);
		}

		/// <summary>
		/// The game day the viking last wrote that it put no more of a food on before its work ends, so it's written once
		/// a day (see CooksBeforeWorkEnds)
		/// </summary>
		private int workEndCookDay = -1;

		/// <summary>
		/// Checks whether a city's cook puts a raw food on a station with its work ending - only when it's done before
		/// then (see CookFitsWork), and writing once a day when it isn't. A viking whose profession doesn't cook isn't
		/// held to it
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="conversion">What the station cooks the food into, and how long it takes</param>
		/// <returns>True when it does</returns>
		private bool CooksBeforeWorkEnds(CookingStation station, CookingStation.ItemConversion conversion)
		{
			if (EnvMan.instance == null || !TendsStations())
			{
				return(true);
			}
			float left = DayClock.SecondsUntil(DayClock.Now() * 24f, CitySchedule.UntilPartEndNow(nview.GetZDO()), EnvMan.instance.m_dayLengthSec);
			if (CookFitsWork(left, conversion.m_cookTime))
			{
				return(true);
			}
			int day = EnvMan.instance.GetDay();
			if (day != workEndCookDay)
			{
				workEndCookDay = day;
				string food = ((conversion.m_from != null) ? conversion.m_from.gameObject.name : "food");
				TestLog.Count("Raw food left off the stations as work ends, by food", food);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Cook: " + TestLog.Name(humanoid) + " puts no more " + food + " on " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - its work ends in " + left.ToString("F0") + "s, and it takes " + conversion.m_cookTime.ToString("F0") + "s to cook");
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the raw food in a chest that a cook may take for a cooking station (see MayTakeRaw), what cooks into the
		/// food that feeds best first (see RawBestFirst)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="station">The station</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>The food, or null when there's none</returns>
		private ItemDrop.ItemData RawIn(Container chest, CookingStation station, List<Container> chests)
		{
			return(RawBestFirst(chest.GetInventory(), station).Find((ItemDrop.ItemData item) => MayTakeRaw(chest, item, station, chests)));
		}

		/// <summary>
		/// Checks whether a cook may take raw food a cooking station cooks from a chest - food the village's chests hold
		/// more of than they hold back for meals at the cauldron (see MealHeld) - in a city, only what the viking cooks
		/// there (see CityCooks), and none a chest keeps a set count of for its building, like the Bakery's lox meat for
		/// the Baker's pies (see CityChests.KeepsCount)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The raw food</param>
		/// <param name="station">The station</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>True when it may</returns>
		private bool MayTakeRaw(Container chest, ItemDrop.ItemData item, CookingStation station, List<Container> chests)
		{
			string name = PrefabNames.Of(item.m_dropPrefab);
			List<Container> city = (village.IsCity() ? chests : null);
			CityChests.Kept[] keeps = ((city != null) ? CityChests.KeepsOf(chest) : null);
			return((keeps == null || !CityChests.KeepsCount(keeps, name)) && SpareRaw(name, chests) > 0 && CityCooks(station, item, city));
		}

		/// <summary>
		/// Checks whether a cook may fetch raw food for a cooking station from a chest - one holding some it may take (see
		/// RawIn) that no viking of the village couldn't get to lately (see ChestOutOfReach), so a cook doesn't head off
		/// for a chest out of reach and leave its stations for nothing
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="station">The station</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>True when it may</returns>
		private bool FetchesRawFrom(Container chest, CookingStation station, List<Container> chests)
		{
			return(!ChestOutOfReach(chest) && RawIn(chest, station, chests) != null);
		}

		/// <summary>
		/// Finds the chests a cook may fetch raw food for a cooking station from (see FetchesRawFrom) - in a city, only
		/// those whose raw food cooks into the food the city has the least of (see CityFood.Scarcest), so the Chef cooks
		/// lox and deer meat evenly
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>The chests</returns>
		private List<Container> RawChests(CookingStation station, List<Container> chests)
		{
			List<Container> found = chests.FindAll((Container candidate) => FetchesRawFrom(candidate, station, chests));
			CityLedger ledger = CityLedger.Of(village);
			if (ledger == null || found.Count < 2)
			{
				return(found);
			}
			List<int> held = found.ConvertAll((Container chest) => ledger.Total(station.GetItemConversion(PrefabNames.Of(RawIn(chest, station, chests).m_dropPrefab)).m_to.gameObject.name));
			return(CityFood.Scarcest(held).ConvertAll((int place) => found[place]));
		}

		/// <summary>
		/// Works out how many days all a city has of a food lasts those who live there and eat it (see CityFood.Eaten), or
		/// for a food in neither diet, its feasts (see FeastsADay) and its mages (see CityMageFood), who between them take a
		/// harbor's Yggdrasil porridge
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="food">The food's prefab name</param>
		/// <param name="pcs">How many of its vikings eat the PC vikings' diet (see CityFood.CountDiets)</param>
		/// <param name="npcs">How many of its vikings eat the NPC vikings' diet</param>
		/// <returns>The days, or float.MaxValue for a food no one eats and no feast takes</returns>
		private float DaysHeld(CityLedger ledger, string food, int pcs, int npcs)
		{
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			float eaten = CityFood.Eaten(food, 1f, pcs, npcs, dayLength, CityFood.BurnTime(food), ledger.Diet);
			if (eaten <= 0f)
			{
				eaten = FeastsADay(pcs, npcs, ledger.Diet) * AmountIn(CraftRecipe(CityFeasts.Of(village).Item), food);
			}
			if (CityMageFood.Is(food, CityKind.BaseOf(village)))
			{
				eaten += CityMageFood.Eaten(food, 1f, village.Mages(), dayLength, CityFood.BurnTime(food));
			}
			return(CityFood.Days(ledger.Total(food), eaten));
		}

		/// <summary>
		/// Checks whether a city's cook makes a meal ahead of cooking more raw food (see CityFood.MealFirst) - of the
		/// foods its profession makes that its station doesn't cook and the city has room for (see MakeRoom), like the
		/// Chef's onion soup, the one the city has the fewest days of, against the food the raw food it would fetch next
		/// cooks into. The days count all the city has of each, by its ledger, against what everyone who lives there eats
		/// of it in a day
		/// </summary>
		/// <param name="station">The station it cooks at</param>
		/// <param name="chest">The chest it would fetch raw food from</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="catchingUp">Whether it's making a meal ahead of cooking already</param>
		/// <param name="days">Given the days compared, for the log, or null when there was nothing to compare</param>
		/// <returns>True when it does</returns>
		private bool MealAheadOfCooking(CookingStation station, Container chest, List<Container> chests, bool catchingUp, out string days)
		{
			days = null;
			CityLedger ledger = ((village != null && village.IsCity()) ? CityLedger.Of(village) : null);
			ItemDrop.ItemData raw = ((ledger != null && ledger.FoodCounted) ? RawIn(chest, station, chests) : null);
			if (raw == null)
			{
				return(false);
			}
			string cooked = station.GetItemConversion(PrefabNames.Of(raw.m_dropPrefab)).m_to.gameObject.name;
			CityFood.CountDiets(village, out int pcs, out int npcs);
			string meal = null;
			float mealDays = float.MaxValue;
			foreach (string made in CityFood.Makes(CityProfessions.Of(nview.GetZDO()), CityKind.BaseOf(village)))
			{
				if (station.m_conversion.Exists((CookingStation.ItemConversion conversion) => conversion.m_to != null && conversion.m_to.gameObject.name == made))
				{
					continue;
				}
				if (MakeRoom(made, chests) <= 0)
				{
					continue;
				}
				float has = DaysHeld(ledger, made, pcs, npcs);
				if (has < mealDays)
				{
					meal = made;
					mealDays = has;
				}
			}
			if (meal == null)
			{
				days = "the city needs no more of its meals";
				return(false);
			}
			float cookedDays = DaysHeld(ledger, cooked, pcs, npcs);
			string cookedText = ((cookedDays == float.MaxValue) ? "no one eating the" : cookedDays.ToString("F2") + " days of");
			days = "the city has " + mealDays.ToString("F2") + " days of " + meal + " (" + ledger.Total(meal) + ") and " + cookedText + " " + cooked + " (" + ledger.Total(cooked) + "), its food " + CityFood.Describe(ledger.Food);
			return(CityFood.MealFirst(ledger.Food, mealDays, cookedDays, catchingUp));
		}

		/// <summary>
		/// Counts how much of a raw food the village's chests hold beyond what they hold back for meals at the cauldron
		/// (see MealHeld)
		/// </summary>
		/// <param name="name">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How much, which may be 0 or less</returns>
		private int SpareRaw(string name, List<Container> chests)
		{
			int held = MealHeld(name);
			return((held > 0) ? Stored(name, chests) - held : int.MaxValue);
		}

		/// <summary>
		/// Starts the viking taking raw food a cooking station cooks from another viking of the village who carries it
		/// (see HandOver) - only food the village has more of than it holds back for meals at the cauldron, counting the
		/// chests and what the other vikings carry, and in a city only what the viking cooks there (see CityCooks)
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="room">How many pieces its stations have room for</param>
		/// <returns>The hand-over, or null when no viking would hand over food the station cooks</returns>
		private HandOver RawHandOver(CookingStation station, List<Container> chests, int room)
		{
			if (village == null || room <= 0)
			{
				return(null);
			}
			List<Container> city = (village.IsCity() ? chests : null);
			foreach (CookingStation.ItemConversion conversion in station.m_conversion)
			{
				if (conversion.m_from == null)
				{
					continue;
				}
				ItemDrop.ItemData raw = ItemOf(conversion.m_from);
				string name = conversion.m_from.gameObject.name;
				int held = MealHeld(name);
				int spare = ((held > 0) ? Stored(name, chests) + CarriedByOthers(name) - held : int.MaxValue);
				if (spare <= 0 || !VillageCooking.Cooks(station, raw) || !CityCooks(station, raw, city))
				{
					continue;
				}
				HandOver started = HandOver.Start(this, name, Mathf.Min(room, spare), CarryLoot);
				if (started != null)
				{
					return(started);
				}
			}
			return(null);
		}

		/// <summary>
		/// Takes some of the carried loot out of the viking's inventory
		/// </summary>
		/// <param name="item">The carried stack</param>
		/// <param name="amount">How many</param>
		private void UseCarried(ItemDrop.ItemData item, int amount)
		{
			humanoid.GetInventory().RemoveItem(item, amount);
		}

		/// <summary>
		/// Takes raw food for a cooking station out of a chest the viking has reached, up to a number of pieces - only
		/// what it may take (see MayTakeRaw), what cooks into the food that feeds best first (see RawBestFirst), and
		/// leaving the village's chests what they hold back for meals at the cauldron (see MealHeld)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="station">The station</param>
		/// <param name="wanted">How many pieces at most</param>
		/// <returns>How many it took</returns>
		private int TakeRaw(Container chest, CookingStation station, int wanted)
		{
			if (!OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			List<Container> chests = UsableChests();
			int taken = 0;
			foreach (ItemDrop.ItemData item in RawBestFirst(store, station))
			{
				if (taken >= wanted)
				{
					break;
				}
				if (!MayTakeRaw(chest, item, station, chests))
				{
					continue;
				}
				int spare = SpareRaw(PrefabNames.Of(item.m_dropPrefab), chests);
				int took = ((spare > 0) ? Carry(item, Mathf.Min(wanted - taken, Mathf.Min(item.m_stack, spare)), CarryLoot) : 0);
				if (took <= 0)
				{
					continue;
				}
				store.RemoveItem(item, took);
				taken += took;
				if (TestLog.On && village.IsCity())
				{
					string name = PrefabNames.Of(item.m_dropPrefab);
					TestLog.Count("City raw food taken for cooking stations, by food and what the chests held back for meals", name + ((MealHeld(name) > 0) ? ", leaving " + MealHeld(name) + " for meals" + MealsHeldFor(name) :", none held back for meals"), took);
				}
			}
			// What the chests hold changed, so the next look at what they're short of counts it afresh
			nextMealReserve = 0f;
			return(taken);
		}

		/// <summary>
		/// Takes what's done off a cooking station the viking has reached and carries it, to put away - putting down at
		/// its feet whatever it has no room for - raising its Cooking skill for each piece and getting a bonus piece of
		/// cooked food as often as a player of its skill does, the way a player's comes
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>How many burnt pieces came off</returns>
		private int TakeCooked(CookingStation station)
		{
			Skills.SkillType skill = StationSkill(station.m_skill);
			string burnt = ((station.m_overCookedItem != null) ? station.m_overCookedItem.gameObject.name : "");
			int burntTaken = 0;
			foreach (string name in VillageCooking.TakeDone(station))
			{
				if (name == burnt)
				{
					burntTaken++;
				}
				ItemDrop.ItemData item = ItemOf(name);
				if (item == null)
				{
					continue;
				}
				RaiseSkill(skill, CookTakeSkill);
				// Food cooked well comes off with a bonus as often as a player's skill gives one, never burnt food
				int count = 1;
				if (station.m_canGiveBonusYield && name != burnt && InventoryGui.instance != null && Random.value < humanoid.GetSkillFactor(skill) * InventoryGui.instance.m_craftBonusChance)
				{
					count += InventoryGui.instance.m_craftBonusAmount;
					VillageSignals.SendCraftBonus(station.m_nview.GetZDO().m_uid, nview.GetZDO().m_uid, InventoryGui.instance.m_craftBonusAmount);
				}
				int carried = Carry(item, count, CarryLoot);
				if (carried < count)
				{
					ItemDrop.DropItem(item, count - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
				}
				TestLog.Count("Cooked", TestLog.ItemName(item) + ((name == burnt) ? " (burnt)" : ""), count);
				FoodLedger.In(village, "cooked", item, count);
				CityOrderLog.Done(village, CityWorkOrders.Kind.Make, name, count);
			}
			return(burntTaken);
		}

		/// <summary>
		/// Raises the viking's skill for a batch it crafted at a station - the station's crafting skill, or Crafting when
		/// it names none - and works out the bonus the batch comes with, as often as a player of its skill gets one
		/// </summary>
		/// <param name="bench">The station</param>
		/// <returns>How many more it got, shown on every client when it's any</returns>
		private int CraftBonus(CraftingStation bench)
		{
			Skills.SkillType skill = ((bench.m_craftingSkill != Skills.SkillType.None) ? bench.m_craftingSkill : Skills.SkillType.Crafting);
			RaiseSkill(skill, 1f);
			if (InventoryGui.instance == null || Random.value >= humanoid.GetSkillFactor(skill) * InventoryGui.instance.m_craftBonusChance)
			{
				return(0);
			}
			int bonus = InventoryGui.instance.m_craftBonusAmount;
			VillageSignals.SendCraftBonus(bench.GetComponent<ZNetView>().GetZDO().m_uid, nview.GetZDO().m_uid, bonus);
			return(bonus);
		}

		/// <summary>
		/// Gets the skill a cooking station raises, or Cooking when it names none
		/// </summary>
		/// <param name="skill">The station's skill</param>
		/// <returns>The skill</returns>
		private static Skills.SkillType StationSkill(Skills.SkillType skill)
		{
			return((skill != Skills.SkillType.None) ? skill : Skills.SkillType.Cooking);
		}

		/// <summary>
		/// Raises one of the viking's skills by an amount, the way a player's rises (see VikingCore.RaiseSkill)
		/// </summary>
		/// <param name="skill">The skill</param>
		/// <param name="factor">How much the action raises it</param>
		private void RaiseSkill(Skills.SkillType skill, float factor)
		{
			if (viking != null)
			{
				viking.RaiseSkill(skill, factor);
			}
		}

		/// <summary>
		/// Finds the food in a chest the viking eats now - wounded, the one that heals it fastest, and keeping its foods
		/// up, the weakest (see VikingFood.TopUpOrder), so the strongest food is left for the wounded, or in a city low on
		/// food the strongest (see StrongestFirst), with the Dvergr foods ahead of both for a city's viking on the PC
		/// vikings' diet (see CityFood.KeepUpOrder) - leaving the food the village's fields are planted with, like the
		/// carrots its seed plants grow from, while its fields need all the chests hold (see FieldsNeed). A mage eats what
		/// its diet is short of ahead of all that (see MageDiet), and anyone else keeping its foods up leaves the eitr food
		/// to the mages (see LeavesForMages), and on the NPC vikings' diet a harbor's stockpile to those on the PC vikings'
		/// (see LeavesStockpile). Some food no one eats, wounded or not (see LeavesInChest)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <returns>The food, or null when there's none</returns>
		private ItemDrop.ItemData FoodIn(Container chest, bool topUp)
		{
			// An NPC viking, who doesn't fight, keeps its foods up on stamina food first, leaving the health food for those
			// who do - and a wounded viking with a place free eats one too, for the healing every food gives, alongside
			// its health food
			ItemDrop.ItemData stamina = StaminaFoodIn(chest, topUp);
			if (stamina != null)
			{
				return(stamina);
			}
			ItemDrop.ItemData best = null;
			float lastFor = TopUpFor();
			bool strongest = (topUp && StrongestFirst());
			bool dvergrFirst = (topUp && DvergrFoodsFirst());
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (!(topUp ? body.Food.CanTopUp(item, lastFor) : body.Food.CanEat(item)) || LeavesInChest(chest, item))
				{
					continue;
				}
				// The diet is checked before the fields, since FieldsNeed counts what every chest holds
				if (topUp && (CityLeavesFood(item) || LeavesForMages(item) || LeavesStockpile(chest, item)))
				{
					continue;
				}
				if (item.m_dropPrefab != null && FieldsNeed(PrefabNames.Of(item.m_dropPrefab)))
				{
					continue;
				}
				if (best == null || (topUp ? EatsBefore(item, best, strongest, dvergrFirst) : HealsBefore(item, best)))
				{
					best = item;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the viking is a mage, who keeps to a mage's diet (see MageDiet)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool EatsAsMage()
		{
			return(viking != null && viking.IsMage());
		}

		/// <summary>
		/// Checks whether the viking leaves a food in the chests to the village's mages - eitr food, while it isn't a mage
		/// and the village has any
		/// </summary>
		/// <param name="item">The food</param>
		/// <returns>True when it does</returns>
		private bool LeavesForMages(ItemDrop.ItemData item)
		{
			return(VikingFood.IsEitrFood(item) && !EatsAsMage() && village != null && village.Mages() > 0);
		}

		/// <summary>
		/// Checks whether the viking leaves a food in a city's chest even while it's wounded - what the Baker makes feasts
		/// from in the chest of feasts, for anyone but a mage the eitr food in the city's chest of it (see CityMageFood),
		/// and for one of a city's Dvergr, anything but the food kept for its wounds (see CityFood.HealsDvergr)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The food</param>
		/// <returns>True when it does, and false outside a city</returns>
		private bool LeavesInChest(Container chest, ItemDrop.ItemData item)
		{
			if (village == null || !village.IsCity() || item.m_dropPrefab == null)
			{
				return(false);
			}
			CityKind city = CityKind.BaseOf(village);
			if (IsDvergr() && city.HasDvergr && !CityFood.HealsDvergr(PrefabNames.Of(item.m_dropPrefab), city))
			{
				return(true);
			}
			string role = CityChests.RoleNameOf(chest);
			return(role == CityFeasts.Chest || (role == CityMageFood.Chest && CityMageFood.Is(PrefabNames.Of(item.m_dropPrefab)) && !EatsAsMage()));
		}

		/// <summary>
		/// Checks whether the viking leaves a food in a chest as its city's shared stock, kept for those on the PC vikings'
		/// diet - while it's a Dvergr or eats the NPC vikings' diet, and the chest holds none past the stockpile (see
		/// PastStockpile)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The food</param>
		/// <returns>True when it does, and false outside a city</returns>
		private bool LeavesStockpile(Container chest, ItemDrop.ItemData item)
		{
			if (village == null || !village.IsCity() || PrefabNames.Of(item.m_dropPrefab) != CityFood.SharedStock(CityKind.BaseOf(village)) || !(NPCDiet() || IsDvergr()))
			{
				return(false);
			}
			return(PastStockpile(chest, item) <= 0);
		}

		/// <summary>
		/// Counts how many of an item a chest of the viking's city holds past what a harbor stockpiles there (see
		/// CityFood.PastStockpile)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item</param>
		/// <returns>How many</returns>
		private int PastStockpile(Container chest, ItemDrop.ItemData item)
		{
			string prefab = PrefabNames.Of(item.m_dropPrefab);
			CityLedger ledger = CityLedger.Of(village);
			return(CityFood.PastStockpile(CityChests.RoleNameOf(chest), prefab, chest.GetInventory().CountItems(item.m_shared.m_name), CityDeliveries.KeptBack(ledger, prefab)));
		}

		/// <summary>
		/// Finds the stamina food in a chest the viking eats now ahead of any other - keeping its foods up on the NPC
		/// vikings' diet (see NPCDiet), the one giving the most stamina that fits beside its foods, or wounded with a
		/// place free and no stamina food eaten yet, the one that heals fastest - leaving what the fields hold back (see
		/// FieldsNeed). A mage never does, its places being for eitr and health food (see MageDiet)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <returns>The food, or null when it eats no stamina food first or the chest has none</returns>
		private ItemDrop.ItemData StaminaFoodIn(Container chest, bool topUp)
		{
			if (topUp ? !NPCDiet() : (!body.Food.HasFreePlace() || body.Food.EatingStamina() || EatsAsMage()))
			{
				return(null);
			}
			ItemDrop.ItemData best = null;
			float lastFor = TopUpFor();
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (!VikingFood.IsStaminaFood(item) || !(topUp ? body.Food.CanTopUpStamina(item, lastFor) : body.Food.CanEat(item)) || LeavesInChest(chest, item) || (topUp && CityLeavesFood(item)) || FieldsNeed(PrefabNames.Of(item.m_dropPrefab)))
				{
					continue;
				}
				if (best == null || (topUp ? item.m_shared.m_foodStamina > best.m_shared.m_foodStamina : item.m_shared.m_foodRegen > best.m_shared.m_foodRegen))
				{
					best = item;
				}
			}
			return(best);
		}

		/// <summary>
		/// Whether the PC viking found none of its own food to eat when it last looked for a chest to keep its foods up
		/// from, so it eats the NPC vikings' cloudberries (see FindFoodChest and CityFood.Eats)
		/// </summary>
		private bool ownFoodGone;

		/// <summary>
		/// Checks whether a city viking keeping its foods up leaves a food - one it doesn't eat (see CityFood.Eats), or
		/// for one on the NPC vikings' diet, one it leaves to the PC vikings' diet while the city is low on food (see
		/// CityFood). A mage leaves no eitr food (see MageDiet)
		/// </summary>
		/// <param name="item">The food</param>
		/// <returns>True when it leaves it, and false outside a city</returns>
		private bool CityLeavesFood(ItemDrop.ItemData item)
		{
			if (village == null || !village.IsCity() || item.m_dropPrefab == null || (VikingFood.IsEitrFood(item) && EatsAsMage()))
			{
				return(false);
			}
			bool npc = NPCDiet();
			CityFood.Level level = CityFood.Of(village);
			CityFood.Diet diet = CityFood.DietOf(village);
			if (!CityFood.Eats(PrefabNames.Of(item.m_dropPrefab), npc, ownFoodGone, level, diet, CityKind.BaseOf(village)))
			{
				return(true);
			}
			return(npc && CityFood.LeftForPC(PrefabNames.Of(item.m_dropPrefab), level, CityFood.PCFoodLeft(village), diet));
		}

		/// <summary>
		/// Works out how long a viking keeping its foods up needs them to last - until dawn at dusk and at night, so the
		/// foods it goes to bed on or fights the night on don't run out before morning, and otherwise not at all, so by
		/// day it eats a food again only once it has nearly run out (see VikingFood.AgainShare)
		/// </summary>
		/// <returns>How long, in seconds</returns>
		private static float TopUpFor()
		{
			if (EnvMan.instance == null || !(IsDusk() || IsNight()))
			{
				return(0f);
			}
			return(VikingFood.SecondsToDawn(EnvMan.instance.GetDayFraction(), EnvMan.instance.m_dayLengthSec));
		}

		/// <summary>
		/// Checks whether a viking keeping its foods up eats one food before another - the weakest first (see
		/// VikingFood.TopUpOrder), or the strongest first (see VikingFood.StrongestOrder) when it makes the most of a
		/// city's food while it's low (see StrongestFirst), and the Dvergr foods ahead of any other for a city's viking on
		/// the PC vikings' diet (see CityFood.KeepUpOrder). A mage eats what its diet is short of first (see MageDiet), the
		/// strongest of it, since it has only one health food, and anyone else eats eitr food last, so it keeps for a mage
		/// who's away
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="other">The other food</param>
		/// <param name="strongest">Whether it eats the strongest first</param>
		/// <param name="dvergrFirst">Whether it eats the Dvergr foods ahead of the rest (see DvergrFoodsFirst)</param>
		/// <returns>True when it eats the first first</returns>
		private bool EatsBefore(ItemDrop.ItemData item, ItemDrop.ItemData other, bool strongest, bool dvergrFirst)
		{
			if (EatsAsMage())
			{
				int rank = body.Food.MageRank(item, false);
				int otherRank = body.Food.MageRank(other, false);
				if (rank != otherRank)
				{
					return(rank < otherRank);
				}
				strongest |= (rank < MageDiet.Filler);
			}
			else if (VikingFood.IsEitrFood(item) != VikingFood.IsEitrFood(other))
			{
				return(VikingFood.IsEitrFood(other));
			}
			return(CityFood.KeepUpOrder(PrefabNames.Of(item.m_dropPrefab), item.m_shared.m_food, item.m_shared.m_foodRegen, PrefabNames.Of(other.m_dropPrefab), other.m_shared.m_food, other.m_shared.m_foodRegen, strongest, dvergrFirst) < 0);
		}

		/// <summary>
		/// Checks whether a wounded viking eats one food before another - the one that heals it fastest first, and of those
		/// alike the one that adds the most health. A mage eats what its diet is short of first (see MageDiet)
		/// </summary>
		/// <param name="item">The food</param>
		/// <param name="other">The other food</param>
		/// <returns>True when it eats the first first</returns>
		private bool HealsBefore(ItemDrop.ItemData item, ItemDrop.ItemData other)
		{
			if (EatsAsMage())
			{
				int rank = body.Food.MageRank(item, true);
				int otherRank = body.Food.MageRank(other, true);
				if (rank != otherRank)
				{
					return(rank < otherRank);
				}
			}
			ItemDrop.ItemData.SharedData food = item.m_shared;
			ItemDrop.ItemData.SharedData otherFood = other.m_shared;
			return(food.m_foodRegen > otherFood.m_foodRegen || (food.m_foodRegen == otherFood.m_foodRegen && food.m_food > otherFood.m_food));
		}

		/// <summary>
		/// Checks whether the viking keeps its foods up on the Dvergr foods ahead of any other - a city's viking on the PC
		/// vikings' diet, at home and on the road, whatever the city's food level (see CityFood.OnPCDiet)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool DvergrFoodsFirst()
		{
			return(nview != null && nview.IsValid() && CityFood.OnPCDiet(nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether the viking keeps its foods up on the strongest first, from the chests, from what it carries and
		/// on a quest - in a city low on food (see CityFood.StrongestFirst)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool StrongestFirst()
		{
			return(village != null && village.IsCity() && CityFood.StrongestFirst(NPCDiet(), IsTraveler(), CityFood.Of(village)));
		}

		/// <summary>
		/// Checks whether the viking eats the NPC vikings' diet - in a city, an NPC viking but the Farmers (see
		/// CityFood.OnNPCDiet), and anywhere else, an NPC viking
		/// </summary>
		/// <returns>True when it does</returns>
		private bool NPCDiet()
		{
			if (village != null && village.IsCity() && nview != null && nview.IsValid())
			{
				return(CityFood.OnNPCDiet(nview.GetZDO()));
			}
			return(Peaceful());
		}

		/// <summary>
		/// Checks whether the village's chests hold food enough to go around it (see FoodEnough) - counted the way the
		/// village counts its food, leaving out the chests a viking couldn't get to lately (see ChestOutOfReach) but
		/// counting a chest another viking has open, and leaving out what the fields hold back for planting (see
		/// FieldHeld), which no viking eats
		/// </summary>
		/// <returns>True when they do</returns>
		private bool FoodToSpare()
		{
			// A city keeps its folk fed, its NPC vikings leaving their food to the PC vikings while it's low (see
			// CityLeavesFood)
			if (village.IsCity())
			{
				return(true);
			}
			Dictionary<string, int> stored = new Dictionary<string, int>();
			foreach (Container chest in VillageChests(village))
			{
				if (ChestOutOfReach(chest))
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (VikingFood.IsFood(item))
					{
						string name = PrefabNames.Of(item.m_dropPrefab);
						stored[name] = (stored.TryGetValue(name, out int count) ? count : 0) + item.m_stack;
					}
				}
			}
			Dictionary<string, int> held = new Dictionary<string, int>();
			foreach (string name in stored.Keys)
			{
				held[name] = FieldHeld(village, name);
			}
			return(FoodEnough(FoodBeyondHeld(stored, held), village.Eaters()));
		}

		/// <summary>
		/// How long a viking keeping its foods up waits to look through the chests again after it found nothing to eat,
		/// in seconds
		/// </summary>
		internal const float TopUpRetryTime = 15f;

		/// <summary>
		/// When the viking next looks through the chests to keep its foods up, in Time.time seconds
		/// </summary>
		private float topUpLookAt;

		/// <summary>
		/// Finds the chest a viking keeping its foods up eats from, while there's food enough to go around (see
		/// FoodToSpare) - looking only when it has room for a food (see VikingFood.MightEat), and after a look that found
		/// nothing, only once TopUpRetryTime has passed (see NextTopUpLook)
		/// </summary>
		/// <returns>The chest, or null when it doesn't eat from one now</returns>
		private Container FindTopUpChest()
		{
			// FoodToSpare counts every chest of a village, so a viking with no room for a food skips it
			if (Time.time < topUpLookAt || !body.Food.MightEat(true, TopUpFor()))
			{
				return(null);
			}
			Container chest = (FoodToSpare() ? FindFoodChest(true) : null);
			topUpLookAt = NextTopUpLook(chest != null, Time.time);
			return(chest);
		}

		/// <summary>
		/// Works out when a viking keeping its foods up next looks through the chests - at once after a look that found a
		/// chest to eat from, and TopUpRetryTime later after one that found nothing
		/// </summary>
		/// <param name="found">True when the look found a chest</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <returns>When it next looks, in Time.time seconds</returns>
		internal static float NextTopUpLook(bool found, float now)
		{
			return((found ? now : now + TopUpRetryTime));
		}

		/// <summary>
		/// For the test log, how many of the viking's free places for a food it has already been counted as going without
		/// (see NoteMealsWithout)
		/// </summary>
		private int mealsWithout;

		/// <summary>
		/// For the test log, notes the meals the viking goes without for want of food as it looks to keep its foods up -
		/// each place for a food that has come free and that it found no food to fill, counted once (see
		/// MealsGoneWithout)
		/// </summary>
		/// <param name="found">True when it found food to eat</param>
		private void NoteMealsWithout(bool found)
		{
			if (!TestLog.On || IsDvergr())
			{
				return;
			}
			int missed = MealsGoneWithout(body.Food.FreePlaces(), found, ref mealsWithout);
			if (missed > 0)
			{
				FoodLedger.GoneWithout(village, missed);
			}
		}

		/// <summary>
		/// Works out how many more meals a viking goes without as it looks to keep its foods up - none when it found food,
		/// and otherwise each free place for a food it hasn't been counted as going without yet. A place filled since it
		/// was counted is forgotten, so one that comes free again counts again
		/// </summary>
		/// <param name="free">How many places it has free for a food</param>
		/// <param name="found">True when it found food to eat</param>
		/// <param name="noted">How many of its free places it has been counted as going without, kept up to date</param>
		/// <returns>How many more</returns>
		internal static int MealsGoneWithout(int free, bool found, ref int noted)
		{
			noted = Mathf.Min(noted, Mathf.Max(0, free));
			if (found || free <= noted)
			{
				return(0);
			}
			int missed = free - noted;
			noted = free;
			return(missed);
		}

		/// <summary>
		/// Counts the food in the chests the vikings may eat - each kind's count less what the fields hold back of it,
		/// never below none
		/// </summary>
		/// <param name="stored">How much of each food the chests hold, by prefab name</param>
		/// <param name="held">How much of each food the fields hold back for planting, by prefab name</param>
		/// <returns>The food they may eat</returns>
		internal static int FoodBeyondHeld(Dictionary<string, int> stored, Dictionary<string, int> held)
		{
			int food = 0;
			foreach (KeyValuePair<string, int> kind in stored)
			{
				int kept = (held.TryGetValue(kind.Key, out int count) ? count : 0);
				food += Mathf.Max(0, kind.Value - kept);
			}
			return(food);
		}

		/// <summary>
		/// Checks whether there's food enough to go around a village - SpareMeals of it for each of its vikings, enough
		/// for every one to eat a full set of foods
		/// </summary>
		/// <param name="food">How much food the chests hold</param>
		/// <param name="vikings">How many vikings the village has loaded</param>
		/// <returns>True when there is</returns>
		internal static bool FoodEnough(int food, int vikings)
		{
			return(food >= Mathf.Max(1, vikings) * SpareMeals);
		}

		/// <summary>
		/// Finds the chest the viking eats from - wounded, the nearest of the village's chests it may use with food in it
		/// it can eat now, and keeping its foods up, the one holding the food it eats first of all of them (see FoodIn),
		/// the nearest of those alike, or for one on the NPC vikings' diet the nearest with stamina food it eats (see
		/// StaminaFoodIn) - a city viking looking in its home's chests first, and only at chests where its profession lets
		/// it walk (see CityReaches), since eating takes it nowhere past that. A city's viking on the PC vikings' diet
		/// keeping its foods up with a place free and none of its own food to eat looks again for the cloudberries (see
		/// ownFoodGone)
		/// </summary>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindFoodChest(bool topUp)
		{
			// A city has a hundred chests or more to look through, and a fed viking has no room for any food in them
			if (!body.Food.MightEat(topUp, TopUpFor()))
			{
				if (topUp)
				{
					ownFoodGone = false;
				}
				return(null);
			}
			if (!topUp)
			{
				return(FoodChestFor(false));
			}
			ownFoodGone = false;
			Container chest = FoodChestFor(true);
			// Only a free place is filled with them, so a PC viking never keeps them up in place of its own food once
			// that's back
			if (chest != null || village == null || !village.IsCity() || NPCDiet() || !body.Food.HasFreePlace())
			{
				return(chest);
			}
			ownFoodGone = true;
			return(FoodChestFor(true));
		}

		/// <summary>
		/// Finds the chest the viking eats from (see FindFoodChest), with what it eats as it stands
		/// </summary>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container FoodChestFor(bool topUp)
		{
			List<Container> usable = UsableChests().FindAll((Container chest) => CityReaches(chest.transform.position));
			Dictionary<Container, ItemDrop.ItemData> foods = new Dictionary<Container, ItemDrop.ItemData>();
			List<Container> pantries = null;
			// A city viking eats from its home's chests, where its food is delivered, while they hold food it eats now - so
			// only when they hold none are the rest of a city's many chests looked through
			if (village.IsCity() && Home(out VillagePaths.House home))
			{
				pantries = Pantries(usable.FindAll((Container chest) => Village.InHouse(home, chest.transform.position, DeliveryHousePadding)), topUp, foods);
				// A mage's eitr food isn't delivered to its home, so it looks further before it fills a place with other food
				if (topUp && EatsAsMage())
				{
					pantries.RemoveAll((Container chest) => body.Food.MageRank(foods[chest], false) >= MageDiet.Filler);
				}
			}
			if (pantries == null || pantries.Count == 0)
			{
				pantries = Pantries(usable, topUp, foods);
			}
			if (!topUp || pantries.Count == 0)
			{
				return(Nearest(pantries));
			}
			// An NPC viking goes for the nearest stamina food, which it eats first (see StaminaFoodIn)
			List<Container> stamina = pantries.FindAll((Container chest) => StaminaFoodIn(chest, true) != null);
			if (stamina.Count > 0)
			{
				return(Nearest(stamina));
			}
			ItemDrop.ItemData first = null;
			bool strongest = StrongestFirst();
			bool dvergrFirst = DvergrFoodsFirst();
			foreach (Container chest in pantries)
			{
				ItemDrop.ItemData food = foods[chest];
				if (first == null || EatsBefore(food, first, strongest, dvergrFirst))
				{
					first = food;
				}
			}
			return(Nearest(pantries.FindAll((Container chest) => !EatsBefore(first, foods[chest], strongest, dvergrFirst))));
		}

		/// <summary>
		/// Lists the chests holding food the viking eats now (see FoodIn), noting the food found in each so it's only
		/// looked for once
		/// </summary>
		/// <param name="chests">The chests to look in</param>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <param name="foods">Given the food found in each chest looked in, null for one with none</param>
		/// <returns>The chests with food</returns>
		private List<Container> Pantries(List<Container> chests, bool topUp, Dictionary<Container, ItemDrop.ItemData> foods)
		{
			List<Container> pantries = new List<Container>();
			foreach (Container chest in chests)
			{
				if (!foods.TryGetValue(chest, out ItemDrop.ItemData food))
				{
					food = FoodIn(chest, topUp);
					foods[chest] = food;
				}
				if (food != null)
				{
					pantries.Add(chest);
				}
			}
			return(pantries);
		}

		/// <summary>
		/// Eats the food in a chest the viking has reached that it eats now (see FoodIn), the way a player eats
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="topUp">True when it's keeping its foods up rather than eating for its wounds</param>
		/// <returns>False when there was no food in it it could eat, or it couldn't be used</returns>
		private bool EatFrom(Container chest, bool topUp)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			ItemDrop.ItemData food = FoodIn(chest, topUp);
			if (food == null || !body.Food.Eat(food))
			{
				return(false);
			}
			TestLog.Count("Eaten", TestLog.ItemName(food));
			FoodLedger.Out(village, "eaten", food, 1);
			chest.GetInventory().RemoveItem(food, 1);
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			humanoid.m_consumeItemEffects.Create(transform.position, Quaternion.identity);
			humanoid.m_zanim.SetTrigger("eat");
			return(true);
		}
	}
}
