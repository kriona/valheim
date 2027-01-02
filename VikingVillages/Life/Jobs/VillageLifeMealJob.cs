using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Making a meal at the village's cauldron or food preparation table (see MealJob), and the meals the village keeps
	/// in reserve
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many of a meal the village keeps in its chests before its vikings stop making more of it at the cauldron
		/// </summary>
		private const int MealKeep = 10;

		/// <summary>
		/// Works out how many of a meal the village keeps in its chests before its vikings stop making more of it - one
		/// for each of its vikings of a stamina food (see VikingFood.IsStamina), so it doesn't make too much of what's
		/// mostly for its NPC vikings and the wounded, what its mages need of an eitr food (see MageDiet.Keep), and
		/// MealKeep of any other
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="food">The meal</param>
		/// <returns>How many</returns>
		private static int MealKeepFor(Village village, ItemDrop.ItemData.SharedData food)
		{
			switch (VikingFood.KindOf(food))
			{
				case FoodKind.Eitr:
					return(MageDiet.Keep(village.Mages()));
				case FoodKind.Stamina:
					return(StaminaKeep(village.Eaters()));
				default:
					return(MealKeep);
			}
		}

		/// <summary>
		/// Works out how many of a stamina meal a village keeps - one for each of its vikings, and always one
		/// </summary>
		/// <param name="vikings">How many vikings the village has</param>
		/// <returns>How many</returns>
		internal static int StaminaKeep(int vikings)
		{
			return(Mathf.Max(1, vikings));
		}

		/// <summary>
		/// How often a viking looks for a meal to make, in seconds, since it goes through every recipe and chest
		/// </summary>
		private const float MealCheckInterval = 15f;

		/// <summary>
		/// When the viking next looks for a meal to make, by Time.time - cleared once it has made one, so it looks again
		/// at once while there's more to make
		/// </summary>
		private float nextMealCheck;

		/// <summary>
		/// The most crafts a city's Chef or Baker makes of a meal in one go (see CityMealCrafts) - a stack of onion soup
		/// </summary>
		internal const int CityMealCraftsMost = 10;

		/// <summary>
		/// How long a viking fetching what a meal takes waits by chests another viking or a player has open, in all, in
		/// seconds, before it gives up on the meal (see MealWaitsForBusyChest)
		/// </summary>
		internal const float MealBusyWait = 20f;

		/// <summary>
		/// Checks whether a viking fetching what a meal takes, with no chest it may use holding an ingredient, waits by a
		/// chest holding it that another viking or a player has open, rather than give up on the meal - while it has
		/// waited less than MealBusyWait in all in the job
		/// </summary>
		/// <param name="busyFound">Whether a chest holding the ingredient is open by another (see BusyChestWithCraft)</param>
		/// <param name="waited">How long it has waited by busy chests in the job, in seconds</param>
		/// <returns>True when it waits</returns>
		internal static bool MealWaitsForBusyChest(bool busyFound, float waited)
		{
			return(busyFound && waited < MealBusyWait);
		}

		/// <summary>
		/// For the test log, why a city's Chef or Baker last looked for a meal to make and found none, or null when it
		/// found one (see FindMealWork), and whether its last pick of work passed over the meal for another job (see
		/// FindOwnWork)
		/// </summary>
		private string lastMealMiss;
		private bool mealPassedOver;

		/// <summary>
		/// The prefab hashes of the stations a meal is made at - the cauldron and the food preparation table
		/// </summary>
		private static readonly int[] MealStationHashes = { VillageCooking.CauldronHash, VillageCooking.PrepTableHash };

		/// <summary>
		/// Finds a meal for the viking to make by day, or while it's working late (see KitchenDayOver), at one of the
		/// village's meal stations - its cookhouse's cauldron, or from the Plains on its food preparation table - the one
		/// that feeds best, by its health, stamina and eitr (see VikingFood.Feeds), among the foods whose recipe the
		/// station's level allows - counting the dough or uncooked pie an oven of the village's bakes by the food it bakes
		/// into, like bread dough by the bread - the chests hold what it takes without what the fields hold back (see
		/// TakesFromFields), and the chests hold fewer than the village keeps of (see MealKeepFor) - claiming the station,
		/// so one viking cooks at each at a time. A city's Chef or Baker makes as many of it in one go as CityMealCrafts
		/// allows, and a harbor's Chef makes the feasts' porridge first and then whichever eitr food its mages have less of
		/// (see FirstEitrFood)
		/// </summary>
		/// <param name="near">The only chests it takes what the meal takes from, like those by a cook's stations while
		/// its food cooks (see CookJob), or null for all the village's chests the viking may use</param>
		/// <returns>The job, or null when the viking stands off its navmesh (see OffItsNavmesh), there's no free meal
		/// station, nothing it can make, or someone else is at it</returns>
		private MealJob FindMealWork(List<Container> near = null)
		{
			bool city = (village != null && village.IsCity());
			// For the test log, why a city's Chef or Baker makes no meal (see NoteMealMiss)
			bool noteMiss = (city && TestLog.On);
			if (Time.time < nextMealCheck)
			{
				NoteMealMiss(noteMiss, "looked within 15s");
				return(null);
			}
			if (KitchenDayOver() || ObjectDB.instance == null)
			{
				NoteMealMiss(noteMiss, "dusk or night, not working late");
				return(null);
			}
			// Stranded off its navmesh, like partway up a ladder, its walk to the chests can only fail and leave them alone
			// for a while, so it looks again once it's back on it rather than waiting out the time between looks
			if (OffItsNavmesh())
			{
				NoteMealMiss(noteMiss, "off its navmesh");
				return(null);
			}
			nextMealCheck = Time.time + MealCheckInterval;
			List<CraftingStation> stations = new List<CraftingStation>();
			List<string> stationMisses = (noteMiss ? new List<string>() : null);
			foreach (int hash in MealStationHashes)
			{
				CraftingStation station = FindStation(hash);
				ZNetView stationView = ((station != null) ? station.GetComponent<ZNetView>() : null);
				// A cook making a meal while its food cooks keeps to the station by its own
				bool far = (near != null && station != null && Vector3.Distance(station.transform.position, transform.position) > CookChestReach);
				if (stationView != null && IsFree(stationView) && !far)
				{
					stations.Add(station);
				}
				else if (stationMisses != null)
				{
					stationMisses.Add(((hash == VillageCooking.CauldronHash) ? "cauldron " : "food preparation table ") + ((stationView == null) ? "none usable" : (far ? "too far from its cooking stations" : "taken")));
				}
			}
			if (stations.Count == 0)
			{
				NoteMealMiss(noteMiss, (noteMiss ? "no free meal station (" + string.Join(", ", stationMisses) + ")" : null));
				return(null);
			}
			List<Container> chests = UsableChests();
			CookingStation oven = VillageOven();
			ArrowPlan best = null;
			string bestMade = null;
			float bestFood = 0f;
			string lacking = null;
			float lackingFood = 0f;
			List<string> foodMisses = (noteMiss ? new List<string>() : null);
			string first = (city ? FirstFood(chests) : null);
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				ItemDrop baked = ((oven != null && !IsMeal(recipe)) ? BakedFrom(recipe, oven) : null);
				ItemDrop.ItemData.SharedData feast = (city ? FeastFood(recipe) : null);
				if (!IsMeal(recipe) && baked == null && feast == null)
				{
					continue;
				}
				// Dough counts by the food the oven bakes it into, along with the dough already made, and a feast by what a
				// serving of it feeds once it's set out
				ItemDrop.ItemData.SharedData food = feast ?? ((baked != null) ? baked.m_itemData.m_shared : recipe.m_item.m_itemData.m_shared);
				string prefab = recipe.m_item.gameObject.name;
				string made = ((baked != null) ? baked.gameObject.name : prefab);
				float feeds = VikingFood.Feeds(food) + CityMageFood.ExtraFeeds(made, first, CityKind.BaseOf(village));
				// A city's Chef and Baker make only their own foods, while the city's Make order for each is open
				if (city)
				{
					if (feeds <= bestFood || !CityOwnFood(made))
					{
						continue;
					}
					if (MakeRoom(made, chests) <= 0)
					{
						if (foodMisses != null)
						{
							foodMisses.Add(made + ((SourceRoom(made, chests) <= 0) ? ": its chest full" : ": what's on the way fills its chest"));
						}
						continue;
					}
					string heldBack = FieldsHoldBack(recipe, chests);
					if (heldBack != null)
					{
						if (foodMisses != null)
						{
							foodMisses.Add(made + ": the fields hold back its " + heldBack);
						}
						continue;
					}
					string feasts = FeastsTake(recipe, made, chests);
					if (feasts != null)
					{
						if (foodMisses != null)
						{
							foodMisses.Add(made + ": the feasts take its " + feasts);
						}
						continue;
					}
				}
				else
				{
					int stored = Stored(prefab, chests) + ((baked != null) ? Stored(baked.gameObject.name, chests) : 0);
					if (feeds <= bestFood || stored >= MealKeepFor(village, food) || TakesFromFields(recipe, chests))
					{
						continue;
					}
				}
				ArrowPlan plan = PlanCraft(prefab, out string missing, false, near, near == null);
				if (city && plan != null)
				{
					plan.Leaves = HouseholdsKeep(plan);
					missing = ShortOfSpare(plan, near ?? chests);
					plan = ((missing == null) ? plan : null);
				}
				if (plan != null && plan.Station != null && stations.Contains(plan.Station) && plan.Wood <= 0)
				{
					best = plan;
					bestMade = made;
					bestFood = feeds;
					continue;
				}
				if (city && plan == null && missing == CityFlour && (TestLog.On || Player.m_debugMode))
				{
					NoteFlourMiss(made, near != null, chests);
				}
				if (city && plan == null && missing != null && (TestLog.On || Player.m_debugMode))
				{
					NoteFetchMealMiss(made, missing, near != null);
				}
				if (plan == null && missing != null && feeds > lackingFood)
				{
					lacking = prefab + " (no " + missing + ")";
					lackingFood = feeds;
				}
				if (city && plan != null && (TestLog.On || Player.m_debugMode))
				{
					bool free = (plan.Station != null && stations.Contains(plan.Station));
					bool far = (near != null && plan.Station != null && Vector3.Distance(plan.Station.transform.position, transform.position) > CookChestReach);
					string stationMiss = MealStationMiss(free, far);
					if (foodMisses != null)
					{
						foodMisses.Add(made + ": " + stationMiss);
					}
					if (!free && plan.Station != null)
					{
						NoteMealStationMiss(made, plan.Station, stationMiss);
					}
				}
				else if (foodMisses != null)
				{
					foodMisses.Add(made + ": " + ((missing != null) ? "short of " + missing : "no station at its level"));
				}
			}
			// For the test log, the meal that would have fed better than what was made, had the chests held what it takes -
			// the chests by a cook's stations lacking it don't count, since the village's others may hold it
			if (lacking != null && lackingFood > bestFood && near == null)
			{
				TestLog.Count("Better meals not made, by what they lacked", lacking);
			}
			if (best == null)
			{
				NoteMealMiss(noteMiss, ((foodMisses != null && foodMisses.Count > 0) ? string.Join("; ", foodMisses) : "nothing of its own to make"));
				return(null);
			}
			if (!ClaimObject(best.Station.GetComponent<ZNetView>()))
			{
				NoteMealMiss(noteMiss, bestMade + ": its station claimed");
				return(null);
			}
			NoteMealMiss(noteMiss, null);
			return(new MealJob(this, best, (city ? CityMealBatch(best, bestMade, chests, near) : 1), near, bestMade));
		}

		/// <summary>
		/// Picks which food a city's Chef makes first, for its feasts or mages (see CityMageFood.First)
		/// </summary>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>The food's prefab name, or null in a Plains city</returns>
		private string FirstFood(List<Container> chests)
		{
			CityKind city = CityKind.BaseOf(village);
			string forFeasts = CityMageFood.ForFeasts(city);
			int feastShort = ((forFeasts != null) ? FeastShort(forFeasts, chests) : 0);
			return(CityMageFood.First(city, feastShort, (string food) => MageFoodDays(food, chests)));
		}

		/// <summary>
		/// Works out how many days what a city keeps of an eitr food for its mages lasts them, with none to put away
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>The days, or float.MaxValue when it has no mages</returns>
		private float MageFoodDays(string food, List<Container> chests)
		{
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			return(CityFood.Days(HeldForMages(food, chests), CityMageFood.Eaten(food, 1f, village.Mages(), dayLength, CityFood.BurnTime(food))));
		}

		/// <summary>
		/// Counts how much of a food a city's chest of feasts lacks past what the viking carries to put away
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How much</returns>
		private int FeastShort(string food, List<Container> chests)
		{
			return(Mathf.Max(0, FeastChestShort(food, chests) - CarriedLootOf(food)));
		}

		/// <summary>
		/// Finds an ingredient a city's Chef would take from its feasts by making a mage's food, leaving less of it than
		/// the feasts still to be made take (see CityMageFood.LeftForFeasts)
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <param name="made">The prefab name of the food it makes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>The ingredient's prefab name, or null when the feasts go short of none</returns>
		private string FeastsTake(Recipe recipe, string made, List<Container> chests)
		{
			if (!CityMageFood.LeavesForFeasts(made, CityKind.BaseOf(village)))
			{
				return(null);
			}
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				if (requirement.m_resItem == null)
				{
					continue;
				}
				string ingredient = requirement.m_resItem.gameObject.name;
				int left = LeftForFeasts(made, ingredient, chests);
				if (left > 0 && Stored(ingredient, chests) - AmountIn(recipe, ingredient) < left)
				{
					return(ingredient);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out how much of an ingredient a city's Chef leaves for its feasts when making a food (see
		/// CityMageFood.LeftForFeasts)
		/// </summary>
		/// <param name="made">The prefab name of the food it makes</param>
		/// <param name="ingredient">The ingredient's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How much, 0 for any but a mage's food</returns>
		private int LeftForFeasts(string made, string ingredient, List<Container> chests)
		{
			CityKind city = CityKind.BaseOf(village);
			if (!CityMageFood.LeavesForFeasts(made, city))
			{
				return(0);
			}
			string forFeasts = CityMageFood.ForFeasts(city);
			string feast = CityFeasts.Of(village).Item;
			Recipe food = ((forFeasts != null) ? CraftRecipe(forFeasts) : null);
			int foodShort = ((forFeasts != null) ? FeastShort(forFeasts, chests) : 0);
			return(CityMageFood.LeftForFeasts(foodShort, AmountIn(food, ingredient), ((food != null) ? food.m_amount : 1), FeastShort(feast, chests), AmountIn(CraftRecipe(feast), ingredient)));
		}

		/// <summary>
		/// Gets the food a serving of the viking's city's feast is, for the recipe that makes the feast (see CityFeasts.Of)
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <returns>The food, or null for any other recipe or while the game has it turned off</returns>
		private ItemDrop.ItemData.SharedData FeastFood(Recipe recipe)
		{
			CityFeasts.Kind feast = CityFeasts.Of(village);
			if (!Crafts(recipe) || recipe.m_item.gameObject.name != feast.Item)
			{
				return(null);
			}
			ItemDrop.ItemData serving = RoomSample(feast.Served);
			return((serving != null) ? serving.m_shared : null);
		}

		/// <summary>
		/// Notes which ingredients of a city's meal are delivered to the households, like the bread and cloudberries of a
		/// feast, so its cook takes them only from the chest they're delivered from (see SpareIn), all of it if need be
		/// </summary>
		/// <param name="plan">The meal</param>
		/// <returns>None left of each, by the ingredient's prefab name</returns>
		private static Dictionary<string, int> HouseholdsKeep(ArrowPlan plan)
		{
			Dictionary<string, int> leaves = new Dictionary<string, int>();
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				if (CityDeliveries.Sources.ContainsKey(other.Key))
				{
					leaves[other.Key] = 0;
				}
			}
			return(leaves);
		}

		/// <summary>
		/// For the log, says why a city's Chef or Baker passed over a meal the chests hold what it takes for
		/// </summary>
		/// <param name="free">Whether the meal's station is one it can work at now, which leaves only the wood the meal
		/// takes in the way</param>
		/// <param name="far">Whether the station is too far from the food it has cooking (see CookChestReach)</param>
		/// <returns>Why, in few words, as the totals count each look by it</returns>
		internal static string MealStationMiss(bool free, bool far)
		{
			if (free)
			{
				return("takes wood");
			}
			return(far ? "its station too far from its cooking stations" : "its station held by another viking");
		}

		/// <summary>
		/// For the log, the game hour a city's Chef or Baker last wrote up a meal whose station it couldn't work at, counted
		/// from the first day's (see NoteMealStationMiss), or -1 before it has
		/// </summary>
		private int stationMissHour = -1;

		/// <summary>
		/// Writes to the log, once a game hour, that a city's Chef or Baker passed over a meal for its station - which
		/// station it is, where and how far off, and who holds it
		/// </summary>
		/// <param name="food">The prefab name of the food it passed over</param>
		/// <param name="station">The meal's station</param>
		/// <param name="why">Why it couldn't work at it (see MealStationMiss)</param>
		private void NoteMealStationMiss(string food, CraftingStation station, string why)
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			if (hour == stationMissHour)
			{
				return;
			}
			stationMissHour = hour;
			ZDOID holder = station.GetComponent<ZNetView>().GetZDO().GetZDOID(ClaimKey);
			ZDO zdo = ((holder != ZDOID.None && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(holder) : null);
			Plugin.Log.LogInfo("Meal station: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") makes no " + food + " - " + why + ", the nearest it can use being the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + ", " + Vector3.Distance(station.transform.position, transform.position).ToString("F1") + "m off, " + ((zdo != null) ? "last claimed by " + TestLog.Name(zdo) : "claimed by no one"));
		}

		/// <summary>
		/// Notes for the test log why a city's Chef or Baker looked for a meal to make and found none, or that it found
		/// one, counting each look by its profession and why
		/// </summary>
		/// <param name="note">Whether it's noted - only for a city's viking in a test run</param>
		/// <param name="why">Why it found none, or null when it found one</param>
		private void NoteMealMiss(bool note, string why)
		{
			if (!note)
			{
				return;
			}
			lastMealMiss = why;
			TestLog.Count("City meals passed over, by profession and why", CityProfessions.Name(CityProfessions.Of(nview.GetZDO())) + ": " + (why ?? "a meal to make"));
		}

		/// <summary>
		/// For the test log, counts a city's Chef or Baker taking another job after it found no meal to make (see
		/// FindOwnWork), by the job and why it found none (see NoteMealMiss)
		/// </summary>
		/// <param name="taken">The job it took</param>
		private void NoteMealPassedOver(Job taken)
		{
			if (!mealPassedOver || taken == null || !TestLog.On)
			{
				return;
			}
			TestLog.Count("Chef and Baker jobs taken with no meal to make, by job and why", JobName(taken) + " - " + (lastMealMiss ?? "unknown"));
		}

		/// <summary>
		/// Works out how many crafts of a meal a city's Chef or Baker makes in one go (see CityMealCrafts) - what the
		/// city's Make order for the food asks for (see MakeRoom), what the chests and the other vikings hold of each
		/// ingredient beyond what the fields hold back (see FieldHeld and CarriedByOthers) and what's left for a harbor's
		/// feasts (see LeftForFeasts), or of one delivered to the households, what the chest it's delivered from holds (see
		/// HouseholdsKeep), and, for a meal made from the chests by a cook's stations, what those and its hands hold, and
		/// what it can carry of them
		/// </summary>
		/// <param name="plan">One craft of the meal</param>
		/// <param name="made">The food it makes, the baked food for dough or an uncooked pie</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="near">The only chests it takes what the meal takes from, or null for all of them</param>
		/// <returns>How many crafts, at least one</returns>
		private int CityMealBatch(ArrowPlan plan, string made, List<Container> chests, List<Container> near)
		{
			int spare = int.MaxValue;
			float craftWeight = 0f;
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				if (plan.Leaves != null && plan.Leaves.ContainsKey(other.Key))
				{
					int left = CarriedCraft(other.Key);
					foreach (Container chest in near ?? chests)
					{
						left += SpareIn(chest, other.Key, plan);
					}
					spare = Mathf.Min(spare, SpareCrafts(left, 0, other.Value));
				}
				else
				{
					spare = Mathf.Min(spare, SpareCrafts(Stored(other.Key, chests) + ((near == null) ? CarriedByOthers(other.Key) : 0), FieldHeld(village, other.Key) + LeftForFeasts(made, other.Key, chests), other.Value));
				}
				if (near != null)
				{
					spare = Mathf.Min(spare, SpareCrafts(CraftStock(other.Key, near), 0, other.Value));
				}
				GameObject item = ObjectDB.instance.GetItemPrefab(other.Key);
				ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
				craftWeight += ((drop != null) ? drop.m_itemData.m_shared.m_weight * other.Value : 0f);
			}
			float weightRoom = body.GetMaxCarryWeight() - humanoid.GetInventory().GetTotalWeight();
			return(CityMealCrafts(MakeRoom(made, chests), plan.Batch, spare, weightRoom, craftWeight, CityMealCraftsMost));
		}

		/// <summary>
		/// Works out how many crafts of a meal the chests hold enough of an ingredient for, leaving what the fields hold
		/// back to plant with
		/// </summary>
		/// <param name="stored">How many of the ingredient the chests hold</param>
		/// <param name="held">How many of it the fields hold back</param>
		/// <param name="perCraft">How many of it a craft takes</param>
		/// <returns>How many crafts, or int.MaxValue for an ingredient a craft takes none of</returns>
		internal static int SpareCrafts(int stored, int held, int perCraft)
		{
			if (perCraft <= 0)
			{
				return(int.MaxValue);
			}
			return(Mathf.Max(0, (stored - held) / perCraft));
		}

		/// <summary>
		/// Works out how many crafts of a meal a city's Chef or Baker makes in one go - no more than the city's Make order
		/// for the food asks for, the chests hold the ingredients for beyond what the fields hold back, and it can carry
		/// the ingredients of, up to most - and always one, since it's only looked for once one can be made
		/// </summary>
		/// <param name="sourceRoom">How many more of the food it makes (see MakeRoom), or int.MaxValue when its chest isn't
		/// loaded</param>
		/// <param name="batch">How many of the meal a craft makes</param>
		/// <param name="spareCrafts">How many crafts the chests hold the ingredients for (see SpareCrafts)</param>
		/// <param name="weightRoom">How much more weight the viking can carry</param>
		/// <param name="craftWeight">How much the ingredients of a craft weigh</param>
		/// <param name="most">The most crafts in one go</param>
		/// <returns>How many crafts</returns>
		internal static int CityMealCrafts(int sourceRoom, int batch, int spareCrafts, float weightRoom, float craftWeight, int most)
		{
			int crafts = Mathf.Min(most, spareCrafts);
			if (sourceRoom != int.MaxValue)
			{
				crafts = Mathf.Min(crafts, sourceRoom / Mathf.Max(1, batch));
			}
			if (craftWeight > 0f)
			{
				crafts = Mathf.Min(crafts, Mathf.FloorToInt(weightRoom / craftWeight));
			}
			return(Mathf.Max(1, crafts));
		}

		/// <summary>
		/// Finds the village's oven, from the Plains on, which bakes the dough and uncooked pies its food preparation table
		/// makes
		/// </summary>
		/// <returns>The oven, or null when it has none loaded</returns>
		private CookingStation VillageOven()
		{
			foreach (CookingStation oven in LoadedObjects.CookingStations.Loaded())
			{
				if (oven.m_nview.GetZDO().GetPrefab() == VillageCooking.OvenHash && village.OwnsPiece(oven.transform.position))
				{
					return(oven);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the food an oven bakes what a meal station's recipe makes into, like bread from bread dough
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <param name="oven">The oven</param>
		/// <returns>The food, or null when the recipe isn't a meal station's or the oven bakes nothing to eat from
		/// it</returns>
		private static ItemDrop BakedFrom(Recipe recipe, CookingStation oven)
		{
			if (!Crafts(recipe) || recipe.m_craftingStation == null || !VillageCooking.IsMealStation(recipe.m_craftingStation.gameObject.name))
			{
				return(null);
			}
			string made = recipe.m_item.gameObject.name;
			foreach (CookingStation.ItemConversion conversion in oven.m_conversion)
			{
				if (conversion.m_from != null && conversion.m_to != null && conversion.m_from.gameObject.name == made && conversion.m_to.m_itemData.m_shared.m_food > 0f)
				{
					return(conversion.m_to);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether making a meal would take what the village holds back to plant its fields with - its chests
		/// holding no more of an ingredient than it takes and its fields hold back (see FieldHeld)
		/// </summary>
		/// <param name="recipe">The meal's recipe</param>
		/// <param name="chests">The village's chests</param>
		/// <returns>True when it would</returns>
		private bool TakesFromFields(Recipe recipe, List<Container> chests)
		{
			return(FieldsHoldBack(recipe, chests) != null);
		}

		/// <summary>
		/// Finds the first ingredient of a meal that making it would take from what the village holds back to plant its
		/// fields with (see TakesFromFields) - what the other vikings carry toward it counting with the chests (see
		/// CarriedByOthers)
		/// </summary>
		/// <param name="recipe">The meal's recipe</param>
		/// <param name="chests">The village's chests</param>
		/// <returns>The ingredient's prefab name, or null when making it takes nothing the fields hold back</returns>
		private string FieldsHoldBack(Recipe recipe, List<Container> chests)
		{
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				if (requirement.m_resItem == null)
				{
					continue;
				}
				string name = requirement.m_resItem.gameObject.name;
				int held = FieldHeld(village, name);
				if (held <= 0)
				{
					continue;
				}
				// What the farmers carry to plant with counts toward what the fields hold back, so the chests needn't hold a
				// second set of it
				int stored = Stored(name, chests) + CarriedByOthers(name);
				int perCraft = CraftAmount(requirement, 1);
				if (stored - perCraft < held)
				{
					if (TestLog.On || Player.m_debugMode)
					{
						NoteHeldBack(recipe.m_item.gameObject.name, name, held, stored, perCraft);
					}
					return(name);
				}
			}
			return(null);
		}

		/// <summary>
		/// The game day each food was last written up as held back by a village's fields, by the village's label and the
		/// food (see NoteHeldBack)
		/// </summary>
		private static readonly Dictionary<string, int> heldBackDays = new Dictionary<string, int>();

		/// <summary>
		/// Writes to the log, once a game day for each food and village, that the fields hold a meal back - how much of
		/// the ingredient they hold back, for how many spots that need planting with it, what the chests and the other
		/// vikings hold and what a craft takes
		/// </summary>
		/// <param name="food">The prefab name of what the recipe makes</param>
		/// <param name="ingredient">The prefab name of the ingredient held back</param>
		/// <param name="held">How many of it the fields hold back</param>
		/// <param name="stored">How many of it the chests hold and the other vikings carry (see CarriedByOthers)</param>
		/// <param name="perCraft">How many of it a craft takes</param>
		private void NoteHeldBack(string food, string ingredient, int held, int stored, int perCraft)
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			int today = EnvMan.instance.GetDay();
			string label = TestLog.VillageLabel(village);
			string key = label + "|" + food;
			if (heldBackDays.TryGetValue(key, out int day) && day == today)
			{
				return;
			}
			heldBackDays[key] = today;
			Plugin.Log.LogInfo("Held back: " + TestLog.Name(humanoid) + " makes no " + food + " at " + label + " - the fields hold back " + held + " " + ingredient + " for " + UnplantedFor(village, ingredient) + " spots that need planting, the chests and the other vikings hold " + stored + " and a craft takes " + perCraft);
			TestLog.Count("Days the fields held a meal back, by food", food);
		}

		/// <summary>
		/// Checks whether a recipe makes a meal at a meal station that the vikings eat - not what's cooked further
		/// elsewhere, like bread dough
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <returns>True when it does</returns>
		private static bool IsMeal(Recipe recipe)
		{
			if (!Crafts(recipe) || recipe.m_craftingStation == null || !VillageCooking.IsMealStation(recipe.m_craftingStation.gameObject.name))
			{
				return(false);
			}
			ItemDrop.ItemData.SharedData food = recipe.m_item.m_itemData.m_shared;
			return(food.m_itemType == ItemDrop.ItemData.ItemType.Consumable && food.m_food > 0f);
		}

		/// <summary>
		/// How often a viking works out again how much raw food the village's chests hold back for meals, in seconds
		/// </summary>
		private const float MealReserveInterval = 10f;

		/// <summary>
		/// The raw food the village's chests hold back for meals at its cauldron and food preparation table, and how much of each they held, by
		/// prefab name, as last worked out (see UpdateMealReserve), and when to work it out again
		/// </summary>
		private readonly Dictionary<string, int> mealReserve = new Dictionary<string, int>();
		private readonly Dictionary<string, int> mealReserveStored = new Dictionary<string, int>();
		private float nextMealReserve;

		/// <summary>
		/// The meals each raw food in mealReserve is held back for, named as players see them, like "Fish 'n' Bread,
		/// Bread", by the raw food's prefab name - only kept in a test run or debug mode, for the log (see MealsHeldFor)
		/// </summary>
		private readonly Dictionary<string, string> mealReserveFor = new Dictionary<string, string>();

		/// <summary>
		/// Works out how much raw food the village's chests hold back from its cooking stations for meals at its
		/// cauldron and food preparation table, every MealReserveInterval seconds - for each meal the station's level
		/// allows, the dough and uncooked pies its oven bakes among them, and the chests hold fewer than the village keeps
		/// of (see MealKeepFor), as much of each raw food its recipe takes, like the raw meat sausages take or the raw lox
		/// meat a lox pie does, so cooking leaves enough in the chests for one of each. A city holds back only for the
		/// meals its cooks make (see CityFood.HoldsBackFor)
		/// </summary>
		private void UpdateMealReserve()
		{
			if (Time.time < nextMealReserve)
			{
				return;
			}
			nextMealReserve = Time.time + MealReserveInterval;
			mealReserve.Clear();
			mealReserveStored.Clear();
			mealReserveFor.Clear();
			if (ObjectDB.instance == null)
			{
				return;
			}
			Dictionary<string, int> levels = new Dictionary<string, int>();
			foreach (string prefab in new[] { VillageCooking.CauldronPrefab, VillageCooking.PrepTablePrefab })
			{
				CraftingStation station = FindStation(prefab.GetStableHashCode());
				if (station != null)
				{
					levels[prefab] = station.GetLevel();
				}
			}
			if (levels.Count == 0)
			{
				return;
			}
			CookingStation oven = VillageOven();
			List<Container> chests = UsableChests();
			bool city = (village != null && village.IsCity());
			CityKind kind = CityKind.BaseOf(village);
			bool logged = (TestLog.On || Player.m_debugMode);
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				ItemDrop baked = ((oven != null && !IsMeal(recipe)) ? BakedFrom(recipe, oven) : null);
				if (!IsMeal(recipe) && baked == null)
				{
					continue;
				}
				ItemDrop meal = ((baked != null) ? baked : recipe.m_item);
				ItemDrop.ItemData.SharedData food = meal.m_itemData.m_shared;
				if (!CityFood.HoldsBackFor(city, meal.gameObject.name, kind) || !levels.TryGetValue(recipe.m_craftingStation.gameObject.name, out int level) || recipe.m_minStationLevel > level || Stored(recipe.m_item.gameObject.name, chests) >= MealKeepFor(village, food))
				{
					continue;
				}
				foreach (Piece.Requirement requirement in recipe.m_resources)
				{
					int amount = CraftAmount(requirement, 1);
					if (amount <= 0 || !VillageCooking.IsRaw(requirement.m_resItem.gameObject.name))
					{
						continue;
					}
					string name = requirement.m_resItem.gameObject.name;
					mealReserve.TryGetValue(name, out int held);
					mealReserve[name] = Mathf.Max(held, amount);
					if (logged)
					{
						string mealName = TestLog.ItemName(meal.m_itemData);
						mealReserveFor[name] = (mealReserveFor.TryGetValue(name, out string meals) ? meals + ", " + mealName : mealName);
					}
				}
			}
			foreach (string name in mealReserve.Keys)
			{
				mealReserveStored[name] = Stored(name, chests);
			}
		}

		/// <summary>
		/// Gets how much of a raw food the village's chests hold back for meals (see UpdateMealReserve)
		/// </summary>
		/// <param name="name">The food's prefab name</param>
		/// <returns>How much, or 0</returns>
		private int MealHeld(string name)
		{
			UpdateMealReserve();
			return(mealReserve.TryGetValue(name, out int held) ? held : 0);
		}

		/// <summary>
		/// Names the meals the village's chests hold back a raw food for, for the log (see UpdateMealReserve) - kept only
		/// in a test run or debug mode
		/// </summary>
		/// <param name="name">The food's prefab name</param>
		/// <returns>Like " (Fish 'n' Bread, Bread)", or empty when it's held back for none or they weren't kept</returns>
		private string MealsHeldFor(string name)
		{
			UpdateMealReserve();
			return(mealReserveFor.TryGetValue(name, out string meals) ? " (" + meals + ")" : "");
		}

		/// <summary>
		/// Checks whether the village's chests are short of a raw food they hold back for meals, as last worked out (see
		/// UpdateMealReserve), so what the viking carries of it goes into a chest rather than onto a cooking station
		/// </summary>
		/// <param name="name">The food's prefab name</param>
		/// <returns>True when they are</returns>
		private bool MealShort(string name)
		{
			int held = MealHeld(name);
			return(held > 0 && (!mealReserveStored.TryGetValue(name, out int stored) || stored < held));
		}

		/// <summary>
		/// Counts how many of an item the village's chests hold
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="chests">The chests</param>
		/// <returns>How many</returns>
		private static int Stored(string prefab, List<Container> chests)
		{
			int count = 0;
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (PrefabNames.Of(item.m_dropPrefab) == prefab)
					{
						count += item.m_stack;
					}
				}
			}
			return(count);
		}

		/// <summary>
		/// Making a meal at one of the village's meal stations, its cauldron or food preparation table (see FindMealWork)
		/// - getting what it takes from the village's chests, walking to the station and working at it with the player's
		/// crafting animation and the station's sounds, then trading what it carries for the meal, carried as loot to put
		/// away in a chest - raising the viking's Cooking skill. The game's crafting isn't run. A city's Chef or Baker
		/// gets what several crafts take (see CityMealCrafts) and makes them one after another at the station, starting
		/// on them with what it got when the chests or its back give out partway. What it carries for cooking goes back
		/// to a chest when it's done
		/// </summary>
		private class MealJob : Job
		{
			private readonly ArrowPlan plan;
			private readonly ArrowPlan fetchPlan;
			private readonly int crafts;
			private readonly CraftingStation cauldron;
			private Container chest;

			/// <summary>
			/// What the meal ends up as, which the city's Make order is for - the baked food for dough or an uncooked pie, and
			/// the mead for a mead base
			/// </summary>
			private readonly string orderItem;

			/// <summary>
			/// The only chests it fetches what the meal takes from, for a meal a cook makes by its stations while its food
			/// cooks (see CookJob), or null for all the village's chests it may use
			/// </summary>
			private readonly List<Container> from;

			/// <summary>
			/// The chest holding an ingredient that another viking or a player has open, which it waits by rather than give
			/// up on the meal (see WaitForBusyChest), or null while it isn't waiting, and how long it has waited by busy
			/// chests in all in the job, in seconds
			/// </summary>
			private Container busyChest;
			private float busyWaited;
			private float actAt = -1f;
			private float craftUntil = -1f;
			private float nextRenew;

			/// <summary>
			/// Taking an ingredient no chest holds from another viking of the village who carries it, or null while it
			/// isn't (see HandOver)
			/// </summary>
			private HandOver giving;

			/// <summary>
			/// How many crafts it has made, and whether it has got all it fetches for them, or as much as it could
			/// </summary>
			private int made;
			private bool fetched;

			/// <summary>
			/// Whether it has made any of its crafts, and whether it's waiting by a chest another viking or a player has
			/// open (see WaitForBusyChest)
			/// </summary>
			public bool MadeAny => (made > 0);
			public bool WaitsForChest => (busyChest != null);

			/// <summary>
			/// Whether a city's cook makes it ahead of cooking more raw food (see CookJob), for the test log
			/// </summary>
			public bool AheadOfCooking { get; set; }

			/// <summary>
			/// For the test log, how the job ended, or null while it hasn't (see End)
			/// </summary>
			private string ending;

			/// <summary>
			/// For the log, how many of each ingredient the viking counted in the chests and its hands as it set out, by
			/// prefab name, or null outside a test run and debug mode (see LogIngredientGone)
			/// </summary>
			private readonly Dictionary<string, int> stockAtStart;

			/// <summary>
			/// Makes the job, with the cauldron already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="meal">One craft of the meal it makes</param>
			/// <param name="count">How many crafts of it to make</param>
			/// <param name="fetchFrom">The only chests it fetches what the meal takes from, or null for all of them</param>
			/// <param name="endsAs">The prefab name of what the meal ends up as once it's baked or fermented, or null for
			/// the meal itself</param>
			public MealJob(VillageLife owner, ArrowPlan meal, int count = 1, List<Container> fetchFrom = null, string endsAs = null) : base(owner)
			{
				plan = meal;
				orderItem = (endsAs ?? meal.Prefab);
				from = fetchFrom;
				crafts = Mathf.Max(1, count);
				fetchPlan = Scaled(meal, crafts);
				cauldron = meal.Station;
				nextRenew = Time.time + ClaimRenew;
				if (TestLog.On || Player.m_debugMode)
				{
					stockAtStart = new Dictionary<string, int>();
					List<Container> chests = owner.UsableChests();
					foreach (KeyValuePair<string, int> other in meal.Others)
					{
						stockAtStart[other.Key] = owner.CraftStock(other.Key, chests);
					}
				}
			}

			/// <summary>
			/// Writes the viking giving up on a meal with no chest it may use holding an ingredient it still needs, and
			/// counts it by where the ingredient went - gone from the chests since it set out, in chests it has left alone,
			/// in chests another viking or a player has open, naming who (see ChestHolder), or in chests it doesn't fetch
			/// from for this meal - with how many it counted as it set out, how many the chests hold now, how long it waited
			/// by chests another had open and how many the village holds back from its cooking stations for meals (see
			/// MealHeld)
			/// </summary>
			/// <param name="ingredient">The ingredient's prefab name</param>
			/// <param name="needed">How many more of it it needs</param>
			private void LogIngredientGone(string ingredient, int needed)
			{
				if (!TestLog.On && !Player.m_debugMode)
				{
					return;
				}
				int all = 0;
				int leftAlone = 0;
				int open = 0;
				int notFrom = 0;
				List<string> holders = new List<string>();
				foreach (Container held in VillageChests(life.village))
				{
					int count = CityChests.Held(held, ingredient);
					if (count <= 0)
					{
						continue;
					}
					all += count;
					if (from != null && !from.Contains(held))
					{
						notFrom += count;
					}
					else if (life.Avoided(held.m_nview.GetZDO().m_uid))
					{
						leftAlone += count;
					}
					else if (life.OpenByOther(held))
					{
						open += count;
						holders.Add(Utils.GetPrefabName(held.gameObject) + " at " + Coords.Of(held.transform.position, "F1") + " with " + count + ", " + life.ChestHolder(held, out string _));
					}
				}
				string where = ((open > 0) ? " in a chest another has open" : ((leftAlone > 0) ? " in chests it has left alone" : ((notFrom > 0) ? " in chests it doesn't fetch from for this meal" : ((all > 0 && plan.Leaves != null && plan.Leaves.ContainsKey(ingredient)) ? " left for the Baker and the households" : " gone from the chests"))));
				TestLog.Count("Meal ingredients gone before they were fetched, by meal, ingredient and where", plan.Prefab + ": " + ingredient + where);
				int atStart = ((stockAtStart != null && stockAtStart.TryGetValue(ingredient, out int counted)) ? counted : -1);
				string openText = ((holders.Count > 0) ? " (" + string.Join("; ", holders) + ")" : "");
				string notFromText = ((from != null) ? ", " + notFrom + " in chests it doesn't fetch from for this meal" : "");
				string waitedText = ((busyWaited > 0f) ? ", after waiting " + busyWaited.ToString("F0") + "s by chests another had open" : "");
				Plugin.Log.LogInfo("Meal: " + life.LogName() + " (" + Describe() + ") gives up - no chest it may use holds the " + ingredient + " it still needs, " + needed + " more, carrying " + life.CarriedCraft(ingredient) + "; it counted " + atStart + " as it set out " + (Time.time - StartedAt).ToString("F0") + "s ago, the village's chests hold " + all + " now - " + leftAlone + " in chests it has left alone, " + open + " in chests another has open" + openText + notFromText + waitedText + " - and " + life.MealHeld(ingredient) + " are held back from the cooking stations for meals" + life.MealsHeldFor(ingredient));
			}

			/// <summary>
			/// Waits by the nearest chest holding an ingredient the meal still needs that another viking or a player has
			/// open (see BusyChestWithCraft), walking up to it first, while MealWaitsForBusyChest allows - writing to the
			/// log as it starts waiting by a chest, and leaving the chest alone for a while, like any chest, when it can't
			/// get to it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="ingredient">The ingredient's prefab name</param>
			/// <returns>True while it waits, false once there's no such chest or it has waited long enough</returns>
			private bool WaitForBusyChest(float dt, string ingredient)
			{
				Container busy = life.BusyChestWithCraft(ingredient, from, plan);
				if (!MealWaitsForBusyChest(busy != null, busyWaited))
				{
					EndBusyWait((busy == null) ? "no chest another had open held it any more" : "gave up after " + MealBusyWait.ToString("F0") + "s");
					return(false);
				}
				if (busy != busyChest)
				{
					EndBusyWait("another chest was busy");
					busyChest = busy;
					if (TestLog.On || Player.m_debugMode)
					{
						string holder = life.ChestHolder(busy, out string holderKind);
						TestLog.Count("Busy chests written to the log, by who had them open", holderKind);
						Plugin.Log.LogInfo("Busy chest: " + TestLog.Name(life.humanoid, "F1") + " (" + Describe() + ") waits by " + Utils.GetPrefabName(busy.gameObject) + " at " + Coords.Of(busy.transform.position, "F1") + ", " + Utils.DistanceXZ(busy.transform.position, life.transform.position).ToString("F1") + "m off, " + holder + ", for the " + ingredient + " it still needs - no chest it may use holds any, having waited " + busyWaited.ToString("F0") + "s by busy chests in this job");
					}
				}
				busyWaited += dt;
				if (!life.AtChest(busy))
				{
					life.GoToChest(dt, busy);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(busy.m_nview);
						EndBusyWait("couldn't get to it");
					}
					return(true);
				}
				life.ai.StopMoving();
				life.Face(busy.transform.position);
				return(true);
			}

			/// <summary>
			/// Stops waiting by a chest another viking or a player has open (see WaitForBusyChest), counting how the wait
			/// ended
			/// </summary>
			/// <param name="how">How it ended, for the totals</param>
			private void EndBusyWait(string how)
			{
				if (busyChest == null)
				{
					return;
				}
				TestLog.Count("Meal waits by a chest another had open, by how they ended", how);
				busyChest = null;
			}

			/// <summary>
			/// Makes a plan for what several crafts of a meal take, for fetching it all at once
			/// </summary>
			/// <param name="meal">One craft of the meal</param>
			/// <param name="count">How many crafts</param>
			/// <returns>The plan, or the meal's own for one craft</returns>
			private static ArrowPlan Scaled(ArrowPlan meal, int count)
			{
				if (count <= 1)
				{
					return(meal);
				}
				ArrowPlan scaled = new ArrowPlan { Prefab = meal.Prefab, Batch = meal.Batch * count, Wood = meal.Wood * count, Station = meal.Station, Leaves = meal.Leaves };
				foreach (KeyValuePair<string, int> other in meal.Others)
				{
					scaled.Others.Add(new KeyValuePair<string, int>(other.Key, other.Value * count));
				}
				return(scaled);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and the meal it makes, with how many of its crafts are made when it makes several</returns>
			public override string Describe()
			{
				return("Cook a meal (" + plan.Prefab + ((crafts > 1) ? ", " + made + " of " + crafts + " made" : "") + ")");
			}

			/// <summary>
			/// Lists the city's Make order for what the meal ends up as
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = orderItem });
			}

			/// <summary>
			/// Gets what the meal takes, walks to the cauldron, works at it and makes the meal, as many times as it makes
			/// it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the meals are made, what it takes is gone, or it can't get to the cauldron</returns>
			public override bool Tick(float dt)
			{
				if (cauldron == null)
				{
					ending = "its station gone";
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(cauldron.GetComponent<ZNetView>());
				}
				if (craftUntil >= 0f)
				{
					life.Face(cauldron.transform.position);
					if (Time.time < craftUntil)
					{
						return(false);
					}
					craftUntil = -1f;
					bool used = life.UseCraft(plan);
					if (used)
					{
						foreach (KeyValuePair<string, int> other in plan.Others)
						{
							FoodLedger.Out(life.village, "used in meals", other.Key, other.Value);
						}
						life.CarryMeal(plan.Prefab, plan.Batch);
						life.RaiseSkill(Skills.SkillType.Cooking, CookAddSkill);
						VillageSignals.SendEffect(VillageSignals.CraftDoneEffect, cauldron.GetComponent<ZNetView>().GetZDO().m_uid);
						made++;
						// With more to make, it looks again at once rather than waiting out MealCheckInterval
						life.nextMealCheck = 0f;
					}
					// The next craft follows at once, while it still carries what one takes
					if (used && made < crafts && !life.MissingCraft(plan, out string _, out int _))
					{
						VillageSignals.SendEffect(VillageSignals.CraftEffect, cauldron.GetComponent<ZNetView>().GetZDO().m_uid);
						craftUntil = Time.time + CraftTime;
						return(false);
					}
					life.SetCrafting(0);
					ending = ((made > 0) ? "made" : "it didn't carry what it takes");
					return(true);
				}
				if (!fetched)
				{
					if (life.MissingCraft(fetchPlan, out string ingredient, out int needed))
					{
						return(Fetch(dt, ingredient, needed));
					}
					fetched = true;
				}
				// A cauldron over a fire is worked from outside the fire's flames, the way a cooking station is, which can be
				// past its use distance
				ZNetView cauldronView = cauldron.GetComponent<ZNetView>();
				life.CookStand(cauldronView, CraftReach, null, out Vector3 spot, out float within);
				bool atSpot = (Utils.DistanceXZ(spot, life.transform.position) <= Mathf.Max(within, ArriveReach));
				if (!(atSpot || cauldron.InUseDistance(life.humanoid)) || !life.Reaches(cauldron.gameObject))
				{
					if (life.Go(dt, spot, within, false) && !life.moveFailed && atSpot)
					{
						if (life.StepOnTo(cauldron.gameObject, spot))
						{
							return(false);
						}
						life.ai.StopMoving();
						life.moveFailed = true;
						TestLog.Count("Walks ended out of reach of what they use, by job", life.LogJobName());
					}
					if (life.moveFailed)
					{
						NoteStandFailed(cauldronView, StandKind.Cook);
						ending = "couldn't get to its station";
					}
					return(life.moveFailed);
				}
				life.Face(cauldron.transform.position);
				life.SetCrafting(Mathf.Max(1, cauldron.m_useAnimation));
				VillageSignals.SendEffect(VillageSignals.CraftEffect, cauldron.GetComponent<ZNetView>().GetZDO().m_uid);
				craftUntil = Time.time + CraftTime;
				return(false);
			}

			/// <summary>
			/// Walks to the nearest chest holding something the meal takes and takes it - with no chest holding it, taking it
			/// from another viking of the village who carries it (see HandOver), unless it makes the meal by its cooking
			/// stations, then waiting by a chest holding it that another viking or a player has open, when it's the only one
			/// (see WaitForBusyChest), and giving up when no chest holds it any more, or it can't get to the chest, unless it
			/// already carries what one craft takes, which it starts on
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="ingredient">The ingredient's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>True when it gives up</returns>
			private bool Fetch(float dt, string ingredient, int needed)
			{
				if (giving != null)
				{
					if (giving.Tick(dt))
					{
						giving = null;
					}
					return(false);
				}
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(ingredient, from, plan);
					actAt = -1f;
					if (chest == null)
					{
						if (!life.MissingCraft(plan, out string _, out int _))
						{
							EndBusyWait("it carried what one takes");
							fetched = true;
							return(false);
						}
						// What it leaves for a cook in its chest is also left with those bringing it there
						bool leaves = (plan.Leaves != null && plan.Leaves.ContainsKey(ingredient));
						giving = ((from == null && !leaves) ? HandOver.Start(life, ingredient, needed, CarryCraft) : null);
						if (giving != null)
						{
							EndBusyWait("another viking carried it");
							return(false);
						}
						if (WaitForBusyChest(dt, ingredient))
						{
							return(false);
						}
						ending = "no chest held its " + ingredient;
						LogIngredientGone(ingredient, needed);
						return(true);
					}
					EndBusyWait("a chest was free");
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				if (life.TakeCraft(chest, ingredient, Mathf.Min(needed, SpareIn(chest, ingredient, plan))) <= 0)
				{
					// Carrying all it can, it makes what it carries the makings of
					if (!life.MissingCraft(plan, out string _, out int _))
					{
						fetched = true;
					}
					else
					{
						life.Avoid(chest.m_nview);
					}
				}
				chest = null;
				actAt = -1f;
				return(false);
			}

			/// <summary>
			/// Stops working at the station a while, for a cook seeing to its cooking stations (see CookJob) - keeping its
			/// claim on the station and what it carries, and starting a craft it was partway through again once it's back
			/// </summary>
			public void Pause()
			{
				life.SetCrafting(0);
				craftUntil = -1f;
				actAt = -1f;
			}

			/// <summary>
			/// Stops working at the cauldron and lets go of it, carrying what it carries for cooking back to a chest, and
			/// counts for the test log how the job ended
			/// </summary>
			public override void End()
			{
				if (TestLog.On)
				{
					TestLog.Count("Meals at the cauldron and food preparation table, by how the job ended", plan.Prefab + (AheadOfCooking ? " ahead of cooking" : ((from != null) ? " while food cooked" : "")) + ": " + (ending ?? "stopped for other work"));
				}
				EndBusyWait("the job ended");
				if (giving != null)
				{
					giving.End();
				}
				life.SetCrafting(0);
				if (cauldron != null)
				{
					life.ReleaseObject(cauldron.GetComponent<ZNetView>());
				}
				life.ReturnCraft();
			}
		}

		/// <summary>
		/// Carries a meal the viking made, as loot to put away in a chest - dropping what it has no room to carry at its
		/// feet, where it's picked up like any loot
		/// </summary>
		/// <param name="prefab">The meal's prefab name</param>
		/// <param name="amount">How many it made</param>
		private void CarryMeal(string prefab, int amount)
		{
			GameObject item = ObjectDB.instance.GetItemPrefab(prefab);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return;
			}
			ItemDrop.ItemData meal = drop.m_itemData.Clone();
			meal.m_dropPrefab = item;
			TestLog.Count("Made at the cauldron and food preparation table", TestLog.ItemName(meal), amount);
			FoodLedger.In(village, "made into meals", meal, amount);
			CityOrderLog.Done(village, CityWorkOrders.Kind.Make, prefab, amount);
			int carried = Carry(meal, amount, CarryLoot);
			if (carried < amount)
			{
				ItemDrop.DropItem(meal, amount - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
		}
	}
}
