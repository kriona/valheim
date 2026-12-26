using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Plains' stations of a village - grinding its barley into flour at its windmill and spinning its flax into
	/// linen thread at its spinning wheel, the way a smelter is filled (see MillJob), and keeping its oven fueled (see
	/// OvenFuelJob), which bakes like a cooking station (see CookJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Grinding barley at a windmill or spinning flax at a spinning wheel, which go the way smelting does (see
		/// SmeltJob) with no fuel, kept apart from it so the log and the job's label name it for what it is
		/// </summary>
		private class MillJob : SmeltJob
		{
			/// <summary>
			/// Makes the job, with the station already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The windmill or spinning wheel</param>
			/// <param name="fromPrefab">What it puts in, or null to only take out what the station made</param>
			/// <param name="load">How much it puts in</param>
			/// <param name="madePrefab">What the station makes, for a viking that takes it out afterwards, or null</param>
			/// <param name="givers">True to take what no chest holds from another viking who carries it</param>
			public MillJob(VillageLife owner, Smelter target, string fromPrefab, int load, string madePrefab, bool givers) : base(owner, target, fromPrefab, load, null, 0, madePrefab, givers)
			{
			}
		}

		/// <summary>
		/// The spinning wheel a village from the Plains on spins its flax at
		/// </summary>
		internal const string SpinningWheelPrefab = "piece_spinningwheel";

		/// <summary>
		/// How many of what its windmill and spinning wheel make a village keeps in its chests before it stops making more,
		/// and how often a viking looks at them, in seconds
		/// </summary>
		internal const int MillKeep = 20;
		private const float MillCheckInterval = 20f;

		/// <summary>
		/// The flour a city grinds for its Baker, and the Bakery's chest that keeps it, by its role's name (see
		/// CityChests.RoleName) - a city grinds until that chest is full rather than up to MillKeep
		/// </summary>
		private const string CityFlour = "BarleyFlour";
		private const string CityFlourChest = "Bakery:1";

		/// <summary>
		/// When the viking next looks at the village's windmill, spinning wheel and oven, by Time.time
		/// </summary>
		private float nextMillCheck;

		/// <summary>
		/// The share of a windmill or spinning wheel a trip to it fills at the least, unless that's more than the chests
		/// want or have to spare (see MillLoadWorth)
		/// </summary>
		private const float MillLeastShare = 0.5f;

		/// <summary>
		/// The bread dough a city's Baker bakes bread from, and how much barley flour a craft of it takes, read from the
		/// game's recipe on first use, or -1 before it has been (see DoughFlour)
		/// </summary>
		private const string BreadDoughPrefab = "BreadDough";
		private static int doughFlour = -1;

		/// <summary>
		/// Finds work at the village's Plains stations by day, one viking at each station - fuel for an oven running low,
		/// then barley to grind or flax to spin while the chests want more of what they make (see MillWanted) than the
		/// village's stations of the kind already have queued, and hold more of it than the fields hold back for planting
		/// (see FieldHeld), past what the other vikings filling a station with it are still to fetch (see
		/// OthersMillPending) - at the free station with room for the most, the nearest of those alike, when a trip is worth
		/// it (see MillTripWorth). In a city, a viking works only its profession's kind of station (see MillsAt). A
		/// city's Baker counts the flour a windmill holds ground toward it too - which while the Bakery is short of flour
		/// is worth the trip however little it is (see MillLeast) - and takes that
		/// flour out and picks up what the windmill dropped once it has filled it (see MillJob). A Baker working late
		/// only fuels the ovens, leaving the windmills out on the farms for the day
		/// </summary>
		/// <param name="flourOnly">True to look only at the windmills, for a Baker short of flour to bake with (see
		/// BakerShortOfFlour)</param>
		/// <returns>The job, or null when there's nothing to do at them</returns>
		private Job FindMillWork(bool flourOnly = false)
		{
			if (Time.time < nextMillCheck || KitchenDayOver())
			{
				return(null);
			}
			nextMillCheck = Time.time + MillCheckInterval;
			Job fuel = FindOvenFuelWork();
			if (fuel != null || workingLate)
			{
				return(fuel);
			}
			bool baker = IsCityBaker();
			List<Container> chests = UsableChests();
			List<Smelter> mills = (MillsAt(CropUse.WindmillPrefab) ? VillageSmelters(CropUse.WindmillPrefab) : new List<Smelter>());
			if (!flourOnly && MillsAt(SpinningWheelPrefab))
			{
				mills.AddRange(VillageSmelters(SpinningWheelPrefab));
			}
			int bakeryFlour = 0;
			int dayNeed = 0;
			int maxStack = 0;
			if (baker)
			{
				FlourNeeds(out bakeryFlour, out dayNeed, out maxStack);
			}
			Smelter best = null;
			string bestFrom = null;
			string bestMade = null;
			int bestLoad = 0;
			int bestWeight = 0;
			float bestDistance = 0f;
			foreach (Smelter mill in mills)
			{
				foreach (Smelter.ItemConversion conversion in mill.m_conversion)
				{
					if (conversion.m_from == null || conversion.m_to == null)
					{
						continue;
					}
					string from = conversion.m_from.gameObject.name;
					int spare = Stored(from, chests) + CarriedByOthers(from) - FieldHeld(village, from) - OthersMillPending(from);
					string made = conversion.m_to.gameObject.name;
					int wanted = MillWanted(made, chests);
					int needed = MillLoad(wanted, QueuedFor(mills, from), spare, int.MaxValue);
					int load = Mathf.Min(needed, mill.m_maxOre - mill.GetQueueSize());
					bool takesOut = (baker && made == CityFlour);
					int held = (takesOut ? MillHeldTaken(mill.GetProcessedQueueSize(), wanted) : 0);
					int least = Mathf.Max(1, Mathf.CeilToInt(mill.m_maxOre * MillLeastShare));
					// The flour it takes out may be worth the trip on its own while the Bakery is short of it (see MillLeast)
					bool flourWorth = (takesOut && MillTripWorth(0, 0, held, MillLeast(mill.m_maxOre, bakeryFlour, dayNeed, maxStack)));
					if (!(MillTripWorth(load, needed, held, least) || flourWorth) || !IsFree(mill.m_nview))
					{
						continue;
					}
					float distance = Vector3.Distance(mill.transform.position, transform.position);
					if (best == null || load + held > bestWeight || (load + held == bestWeight && distance < bestDistance))
					{
						best = mill;
						bestFrom = from;
						bestMade = (takesOut ? made : null);
						bestLoad = load;
						bestWeight = load + held;
						bestDistance = distance;
					}
				}
			}
			if (best != null && ClaimObject(best.m_nview))
			{
				return(new MillJob(this, best, bestFrom, bestLoad, bestMade, true));
			}
			return(null);
		}

		/// <summary>
		/// When a city's Maintenance Worker next looks at the windmills for flour to bring in (see FindFlourWork), by
		/// Time.time
		/// </summary>
		private float nextFlourCheck;

		/// <summary>
		/// The windmills a city's Maintenance Worker has emptied in the round of them it's on while the Bakery is short of
		/// flour (see FindFlourWork), by their ZDOs, which last only the session as a round does
		/// </summary>
		private readonly HashSet<ZDOID> flourRound = new HashSet<ZDOID>();

		/// <summary>
		/// Finds a windmill for a city's Maintenance Worker to bring the flour in from by day - the one with the most
		/// flour ground inside it and lying at its output, no more than the Bakery's flour chest has room for (see
		/// MillWanted), the nearest of those alike, when that's at least half a windmill, or any at all while the Bakery
		/// is short of flour (see MillLeast). It leaves out a windmill another viking is at and one with an enemy near
		/// it outside the walls (see AvoidsWorkAt). It empties the windmill and picks up the flour, carrying it as loot
		/// for the Bakery's flour chest (see MillJob), so the flour comes in whatever the Baker is busy with. While the
		/// Bakery is short, it goes on to the next windmill holding flour as soon as it's done, a round of them that
		/// visits each once and ends when none it hasn't been to holds any
		/// </summary>
		/// <returns>The job, or null when no windmill holds enough flour or the Bakery wants none</returns>
		private Job FindFlourWork()
		{
			if (Time.time < nextFlourCheck || IsNight() || IsDusk())
			{
				return(null);
			}
			nextFlourCheck = Time.time + MillCheckInterval;
			int wanted = MillWanted(CityFlour, UsableChests());
			if (wanted <= 0)
			{
				EndFlourRound();
				return(null);
			}
			FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack);
			Smelter best = null;
			int bestHeld = 0;
			int bestLeast = 0;
			float bestDistance = 0f;
			foreach (Smelter mill in VillageSmelters(CropUse.WindmillPrefab))
			{
				int held = MillHeldTaken(mill.GetProcessedQueueSize() + MadeLying(mill, CityFlour), wanted);
				int least = MillLeast(mill.m_maxOre, bakeryFlour, dayNeed, maxStack);
				if (!MillTripWorth(0, 0, held, least) || flourRound.Contains(mill.m_nview.GetZDO().m_uid) || !IsFree(mill.m_nview) || AvoidsWorkAt(mill.transform.position))
				{
					continue;
				}
				float distance = Vector3.Distance(mill.transform.position, transform.position);
				if (best == null || held > bestHeld || (held == bestHeld && distance < bestDistance))
				{
					best = mill;
					bestHeld = held;
					bestLeast = least;
					bestDistance = distance;
				}
			}
			if (best == null || !ClaimObject(best.m_nview))
			{
				EndFlourRound();
				return(null);
			}
			flourRound.Add(best.m_nview.GetZDO().m_uid);
			if (bestLeast <= 1)
			{
				// The Bakery is short, so it looks for the next windmill as soon as this one is done
				nextFlourCheck = 0f;
			}
			TestLog.Count("Windmills emptied by the Maintenance Worker", "trips");
			TestLog.Count("Windmills emptied by the Maintenance Worker", "flour seen to bring in", bestHeld);
			if (bestLeast > 1)
			{
				EndFlourRound();
			}
			return(new MillJob(this, best, null, 0, CityFlour, false));
		}

		/// <summary>
		/// Ends a city's Maintenance Worker's round of the windmills (see FindFlourWork), counting for the test log how
		/// many it emptied in it
		/// </summary>
		private void EndFlourRound()
		{
			if (flourRound.Count == 0)
			{
				return;
			}
			TestLog.Count("Windmill rounds by the Maintenance Worker, by trips", flourRound.Count.ToString());
			flourRound.Clear();
		}

		/// <summary>
		/// Counts what a station made lying at its output, within MadePickRadius of it - what a windmill drops by itself
		/// once a stack is ground, waiting to be picked up
		/// </summary>
		/// <param name="mill">The station</param>
		/// <param name="made">The prefab name of what it makes</param>
		/// <returns>How many</returns>
		private int MadeLying(Smelter mill, string made)
		{
			Vector3 output = MadeOutput(mill);
			int lying = 0;
			foreach (ItemDrop drop in LoadedDrops())
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData != null && drop.m_itemData.m_dropPrefab != null && drop.m_itemData.m_dropPrefab.name == made && Vector3.Distance(drop.transform.position, output) <= MadePickRadius && !HeldByOther(drop.m_nview.GetZDO().m_uid))
				{
					lying += drop.m_itemData.m_stack;
				}
			}
			return(lying);
		}

		/// <summary>
		/// Checks whether the viking works a kind of Plains station - any outside a city, and in a city only those of its
		/// profession or the one it works at today (see CityChores.MillsAt)
		/// </summary>
		/// <param name="station">The station's prefab name</param>
		/// <returns>True when it does</returns>
		private bool MillsAt(string station)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			CityProfessions.Profession own = ((dayWorkTrial == CityProfessions.Profession.None) ? CityProfessions.Of(nview.GetZDO()) : CityProfessions.Profession.None);
			return(CityChores.MillsAt(own, station) || CityChores.MillsAt(DayProfession(), station));
		}

		/// <summary>
		/// Counts what the village's windmills and spinning wheels that take an item have queued between them, so the
		/// vikings filling several at once grind or spin no more than the chests want
		/// </summary>
		/// <param name="mills">The village's windmills and spinning wheels</param>
		/// <param name="from">The prefab name of what goes in</param>
		/// <returns>How many</returns>
		private static int QueuedFor(List<Smelter> mills, string from)
		{
			int queued = 0;
			foreach (Smelter mill in mills)
			{
				if (TakesIn(mill, from))
				{
					queued += mill.GetQueueSize();
				}
			}
			return(queued);
		}

		/// <summary>
		/// Works out how many of a load the vikings choosing a load of their own would still count as spare though it's
		/// bound for a station - what's left of it to fetch from the chests, and what the viking carries toward it when
		/// what it carries is counted as the village's (see CarriedByOthers)
		/// </summary>
		/// <param name="load">How many it puts in</param>
		/// <param name="added">How many it has put in</param>
		/// <param name="carried">How many it carries</param>
		/// <param name="fetching">Whether it's still fetching them</param>
		/// <param name="carriedCounts">Whether what it carries is counted as the village's</param>
		/// <returns>How many</returns>
		internal static int MillPending(int load, int added, int carried, bool fetching, bool carriedCounts)
		{
			int left = Mathf.Max(0, load - added);
			int inHand = Mathf.Min(Mathf.Max(0, carried), left);
			return((fetching ? left - inHand : 0) + (carriedCounts ? inHand : 0));
		}

		/// <summary>
		/// Counts what the village's other vikings filling a station with an item still count as spare of it (see
		/// MillPending), so vikings choosing their loads at once don't each spend the same spare and grind into what the
		/// fields hold back
		/// </summary>
		/// <param name="from">The item's prefab name</param>
		/// <returns>How many</returns>
		private int OthersMillPending(string from)
		{
			int pending = 0;
			foreach (VillageLife life in All)
			{
				if (life == null || life == this || life.village == null || life.village.Zdo.m_uid != village.Zdo.m_uid || !(life.job is MillJob mill) || life.nview == null || !life.nview.IsValid())
				{
					continue;
				}
				pending += mill.Pending(from, KeepsForFields(life.nview.GetZDO(), village, life.job));
			}
			return(pending);
		}

		/// <summary>
		/// Checks whether a windmill or spinning wheel takes an item to grind or spin
		/// </summary>
		/// <param name="mill">The station</param>
		/// <param name="from">The item's prefab name</param>
		/// <returns>True when it does</returns>
		private static bool TakesIn(Smelter mill, string from)
		{
			foreach (Smelter.ItemConversion conversion in mill.m_conversion)
			{
				if (conversion.m_from != null && conversion.m_from.gameObject.name == from)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a trip to a windmill or spinning wheel is worth it - for its load (see MillLoadWorth), or for a
		/// city's Baker, for what it puts in and the flour the windmill holds ground, which the Baker takes out, coming to
		/// at least the least a trip fills
		/// </summary>
		/// <param name="load">How many it would put in</param>
		/// <param name="needed">How many the chests want ground or spun and have to spare (see MillLoad)</param>
		/// <param name="held">How much the station holds ground that the viking takes out - 0 for any but the Baker</param>
		/// <param name="least">The least a trip fills</param>
		/// <returns>True when it's worth it</returns>
		internal static bool MillTripWorth(int load, int needed, int held, int least)
		{
			return(MillLoadWorth(load, needed, least) || (held > 0 && load + held >= least));
		}

		/// <summary>
		/// Works out how much of what a windmill holds ground a city's Baker counts toward a trip to it - no more than the
		/// chests want, since what they have no room for would be left lying
		/// </summary>
		/// <param name="held">How much the windmill holds ground</param>
		/// <param name="wanted">How many more the chests want (see MillWanted)</param>
		/// <returns>How much, or 0</returns>
		internal static int MillHeldTaken(int held, int wanted)
		{
			return(Mathf.Max(0, Mathf.Min(held, wanted)));
		}

		/// <summary>
		/// Works out the least flour a windmill holds ground for a trip to take it out to be worth it - half a windmill
		/// (see MillLeastShare), or any at all while the Bakery's flour chest is short, holding less than a day's baking
		/// or less than a stack
		/// </summary>
		/// <param name="maxOre">How much barley the windmill holds</param>
		/// <param name="bakeryFlour">How much flour the Bakery's flour chest holds</param>
		/// <param name="dayNeed">How much flour a day's baking takes (see DayBakingFlour), 0 when it isn't known</param>
		/// <param name="maxStack">How much flour makes a stack, 0 when it isn't known</param>
		/// <returns>The least, at least 1</returns>
		internal static int MillLeast(int maxOre, int bakeryFlour, int dayNeed, int maxStack)
		{
			if (bakeryFlour < Mathf.Max(dayNeed, maxStack))
			{
				return(1);
			}
			return(Mathf.Max(1, Mathf.CeilToInt(maxOre * MillLeastShare)));
		}

		/// <summary>
		/// Gets what decides how little flour a windmill may hold for a trip to it (see MillLeast) - what the Bakery's
		/// flour chest holds, how much flour a day's baking takes and how much flour makes a stack
		/// </summary>
		/// <param name="bakeryFlour">Given what the Bakery's flour chest holds</param>
		/// <param name="dayNeed">Given how much flour a day's baking takes, 0 when it isn't known</param>
		/// <param name="maxStack">Given how much flour makes a stack, 0 when it isn't known</param>
		private void FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack)
		{
			bakeryFlour = 0;
			foreach (Container chest in VillageChests(village))
			{
				if (CityChests.RoleNameOf(chest) == CityFlourChest)
				{
					bakeryFlour += CityChests.Held(chest, CityFlour);
				}
			}
			dayNeed = DayBakingFlour();
			ItemDrop.ItemData sample = RoomSample(CityFlour);
			maxStack = ((sample != null) ? sample.m_shared.m_maxStackSize : 0);
		}

		/// <summary>
		/// Works out how much flour a day of the Baker's foods takes (see DayBaking)
		/// </summary>
		/// <returns>How much, or 0 when the city's food hasn't been counted or it has no oven loaded</returns>
		private int DayBakingFlour()
		{
			return(DayBaking(CityFlour));
		}

		/// <summary>
		/// Works out how much of an ingredient a day of the Baker's foods takes - for each food the oven bakes that the
		/// Baker makes (see CityFood.Makes), what the city's vikings whose diet has it eat of it in a day (see
		/// CityDeliveries.Target) and what a day's feasts take of it, in crafts of what the oven bakes it from, and how much
		/// of the ingredient each craft takes, with what the feasts take of the ingredient themselves
		/// </summary>
		/// <param name="ingredient">The ingredient's prefab name</param>
		/// <returns>How much, or 0 when the city's food hasn't been counted or it has no oven loaded</returns>
		private int DayBaking(string ingredient)
		{
			CookingStation oven = ((village != null && village.IsCity()) ? VillageOven() : null);
			if (oven == null || ObjectDB.instance == null || !CityFood.LastCount(village, out CityFood.Level _, out CityFood.Count count))
			{
				return(0);
			}
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			CityFood.Diet diet = CityFood.DietOf(village);
			Recipe feast = CraftRecipe(CityFeasts.Item);
			float feasts = CityFood.Eaten(CityFood.PlainsFeast, 1f, count.PCs, count.NPCs, dayLength, CityFood.BurnTime(CityFood.PlainsFeast), diet) / (float)CityFeasts.Servings;
			int total = Mathf.CeilToInt(feasts * AmountIn(feast, ingredient));
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				ItemDrop baked = BakedFrom(recipe, oven);
				string food = ((baked != null) ? baked.gameObject.name : null);
				if (food == null || !CityFood.Makes(CityProfessions.Profession.Baker, food))
				{
					continue;
				}
				int perCraft = AmountIn(recipe, ingredient);
				if (perCraft <= 0)
				{
					continue;
				}
				float perDay = (CityFood.DietFood(food) ? CityDeliveries.Target(food, count.PCs, count.NPCs, dayLength, CityFood.BurnTime(food), diet) / CityDeliveries.Days : 0f) + feasts * AmountIn(feast, food);
				total += Mathf.CeilToInt(perDay / Mathf.Max(1, recipe.m_amount)) * perCraft;
			}
			return(total);
		}

		/// <summary>
		/// Gets how much of an ingredient a craft of a recipe takes
		/// </summary>
		/// <param name="recipe">The recipe, or null</param>
		/// <param name="ingredient">The ingredient's prefab name</param>
		/// <returns>How much, 0 when it takes none</returns>
		private static int AmountIn(Recipe recipe, string ingredient)
		{
			int amount = 0;
			foreach (Piece.Requirement requirement in ((recipe != null) ? recipe.m_resources : new Piece.Requirement[0]))
			{
				if (requirement != null && requirement.m_resItem != null && requirement.m_resItem.gameObject.name == ingredient)
				{
					amount += CraftAmount(requirement, 1);
				}
			}
			return(amount);
		}

		/// <summary>
		/// Checks whether the viking is a city's Baker
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsCityBaker()
		{
			return(village != null && village.IsCity() && nview != null && nview.IsValid() && CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Baker);
		}

		/// <summary>
		/// Checks whether a city's Baker goes to the windmills ahead of baking - when the chests hold too little flour for
		/// a craft of bread dough and the Bakery's flour chest has room (see BakerMillsFirst). It's only worked out when
		/// the viking would look at the windmills (see MillCheckInterval)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool BakerShortOfFlour()
		{
			if (Time.time < nextMillCheck || !IsCityBaker())
			{
				return(false);
			}
			List<Container> chests = UsableChests();
			return(BakerMillsFirst(Stored(CityFlour, chests), DoughFlour(), RoleRoom(CityFlourChest, CityFlour, chests)));
		}

		/// <summary>
		/// Works out whether a city's Baker goes to the windmills ahead of baking - with less flour in the chests than a
		/// craft of bread dough takes, while the Bakery's flour chest has room
		/// </summary>
		/// <param name="flour">How much flour the chests hold</param>
		/// <param name="perCraft">How much flour a craft of bread dough takes, 0 when it isn't known</param>
		/// <param name="room">How much more flour the Bakery's flour chest takes, int.MaxValue when it isn't loaded</param>
		/// <returns>True when it does</returns>
		internal static bool BakerMillsFirst(int flour, int perCraft, int room)
		{
			return(perCraft > 0 && flour < perCraft && room > 0 && room != int.MaxValue);
		}

		/// <summary>
		/// For the log, the game hour a city's viking last wrote up a meal it couldn't make for want of flour, counted from
		/// the first day's (see NoteFlourMiss), or -1 before it has
		/// </summary>
		private int flourMissHour = -1;

		/// <summary>
		/// Writes to the log, once a game hour, that a city's viking couldn't make a meal for want of flour - the flour in
		/// the chests it may use and in the Bakery's flour chest, what the windmills hold ground and have queued, the
		/// flour lying in the city, and the most one windmill holds against the least a trip takes (see MillLeast) - and
		/// counts the misses by whether that windmill held enough for a trip
		/// </summary>
		/// <param name="food">The prefab name of the food it couldn't make</param>
		/// <param name="near">True when it looked only in the chests by its cooking stations</param>
		/// <param name="chests">The village's chests it may use</param>
		private void NoteFlourMiss(string food, bool near, List<Container> chests)
		{
			if (EnvMan.instance == null)
			{
				return;
			}
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			if (hour == flourMissHour)
			{
				return;
			}
			flourMissHour = hour;
			string bakery = "not loaded";
			foreach (Container chest in VillageChests(village))
			{
				if (CityChests.RoleNameOf(chest) == CityFlourChest)
				{
					bakery = CityChests.Held(chest, CityFlour).ToString();
					break;
				}
			}
			int ground = 0;
			int queued = 0;
			int most = 0;
			int mostMaxOre = 0;
			List<Smelter> mills = VillageSmelters(CropUse.WindmillPrefab);
			foreach (Smelter mill in mills)
			{
				ground += mill.GetProcessedQueueSize();
				queued += mill.GetQueueSize();
				int at = mill.GetProcessedQueueSize() + MadeLying(mill, CityFlour);
				if (at > most || mostMaxOre == 0)
				{
					most = Mathf.Max(most, at);
					mostMaxOre = mill.m_maxOre;
				}
			}
			FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack);
			int least = MillLeast(mostMaxOre, bakeryFlour, dayNeed, maxStack);
			string trip = "the most at one windmill, ground and lying at its output, " + most + ", and " + DescribeMillLeast(least, bakeryFlour, dayNeed, maxStack);
			int lying = 0;
			foreach (ItemDrop drop in LoadedDrops())
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData != null && drop.m_itemData.m_dropPrefab != null && drop.m_itemData.m_dropPrefab.name == CityFlour && village.Contains(drop.transform.position))
				{
					lying += drop.m_itemData.m_stack;
				}
			}
			Plugin.Log.LogInfo("Flour: " + TestLog.Name(humanoid) + " makes no " + food + (near ? " from the chests by its cooking stations" : "") + " for want of " + CityFlour + " - the chests it may use hold " + Stored(CityFlour, chests) + ", the Bakery's flour chest " + bakery + ", " + mills.Count + " windmills hold " + ground + " ground and " + queued + " barley queued, and " + lying + " lies in the city - " + trip);
			TestLog.Count("Meals not made for want of flour, by food", food);
			TestLog.Count("Meals not made for want of flour, by the most at one windmill", ((most <= 0) ? "none ground" : ((most < least) ? "less than a trip takes" : "enough for a trip")));
		}

		/// <summary>
		/// Describes for the log the least flour a windmill holds for a trip to take it out (see MillLeast), and what
		/// decided it - the Bakery's flour chest against a day's baking and a stack
		/// </summary>
		/// <param name="least">The least</param>
		/// <param name="bakeryFlour">How much flour the Bakery's flour chest holds</param>
		/// <param name="dayNeed">How much flour a day's baking takes, 0 when it isn't known</param>
		/// <param name="maxStack">How much flour makes a stack, 0 when it isn't known</param>
		/// <returns>Like "a trip takes at least 1, the Bakery's flour chest holding 9, below the larger of a day's baking
		/// of 120 and a stack of 50"</returns>
		internal static string DescribeMillLeast(int least, int bakeryFlour, int dayNeed, int maxStack)
		{
			string day = ((dayNeed > 0) ? "a day's baking of " + dayNeed : "a day's baking not known");
			string stack = ((maxStack > 0) ? "a stack of " + maxStack : "a stack not known");
			bool bakeryShort = (bakeryFlour < Mathf.Max(dayNeed, maxStack));
			string against = (bakeryShort ? ", below the larger of " : ", at or above both ");
			string which = (bakeryShort ? "" : ", half a windmill");
			return("a trip takes at least " + least + which + ", the Bakery's flour chest holding " + bakeryFlour + against + day + " and " + stack);
		}

		/// <summary>
		/// Gets how much barley flour a craft of bread dough takes, from the game's recipe - read once it's there
		/// </summary>
		/// <returns>How much, or 0 when the game has no recipe for it yet</returns>
		private static int DoughFlour()
		{
			if (doughFlour >= 0)
			{
				return(doughFlour);
			}
			Recipe recipe = CraftRecipe(BreadDoughPrefab);
			if (recipe == null)
			{
				return(0);
			}
			doughFlour = 0;
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				if (requirement != null && requirement.m_resItem != null && requirement.m_resItem.gameObject.name == CityFlour)
				{
					doughFlour += CraftAmount(requirement, 1);
				}
			}
			return(doughFlour);
		}

		/// <summary>
		/// Checks whether a load is worth a trip to a windmill or spinning wheel - at least the least a trip fills, or else
		/// all the chests want or have to spare, so the vikings don't walk out to a station that's nearly full with a few
		/// barley while another stands empty
		/// </summary>
		/// <param name="load">How many it would put in</param>
		/// <param name="needed">How many the chests want ground or spun and have to spare (see MillLoad)</param>
		/// <param name="least">The least a trip fills</param>
		/// <returns>True when it's worth it</returns>
		internal static bool MillLoadWorth(int load, int needed, int least)
		{
			return(load > 0 && (load >= least || load >= needed));
		}

		/// <summary>
		/// Works out how many more of what a windmill or spinning wheel makes the village wants in its chests - in a city,
		/// as much flour as the Bakery's barley flour chest has room for, so the Baker has enough to bake with, and
		/// otherwise, or while that chest isn't loaded, up to MillKeep
		/// </summary>
		/// <param name="made">The prefab name of what the station makes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, which may be 0 or less</returns>
		private int MillWanted(string made, List<Container> chests)
		{
			if (village.IsCity() && made == CityFlour)
			{
				int room = RoleRoom(CityFlourChest, made, chests);
				if (room != int.MaxValue)
				{
					return(room);
				}
			}
			return(MillKeep - Stored(made, chests));
		}

		/// <summary>
		/// Works out how much a viking puts in a windmill or spinning wheel - what the chests want more of past what the
		/// village's stations of the kind already have queued, no more than the chests hold beyond what the fields hold
		/// back, and no more than the station has room for
		/// </summary>
		/// <param name="wanted">How many more of what it makes the chests want (see MillWanted)</param>
		/// <param name="queued">How many the village's stations of the kind already have queued between them</param>
		/// <param name="spare">How many of what it takes the chests hold beyond what the fields hold back</param>
		/// <param name="stationRoom">How many more the station holds</param>
		/// <returns>How many, or 0</returns>
		internal static int MillLoad(int wanted, int queued, int spare, int stationRoom)
		{
			return(Mathf.Max(0, Mathf.Min(Mathf.Min(wanted - queued, spare), stationRoom)));
		}

		/// <summary>
		/// Finds work at the village's Plains stations for the vv_job console command, without waiting out
		/// MillCheckInterval
		/// </summary>
		/// <returns>The job, or null when there's nothing to do at them</returns>
		private Job ForcedMill()
		{
			nextMillCheck = 0f;
			return(FindMillWork());
		}

		/// <summary>
		/// Finds an oven of the village's to fuel - the one with the least fuel left, once it's down to half (see
		/// OvenToFuel), no other viking at it and not one the viking couldn't get to lately (see Avoided), when the
		/// chests hold its fuel. In a city, only the Baker fuels the Bakery's ovens, which the Farmers grinding on the
		/// farms are nowhere near
		/// </summary>
		/// <returns>The job, or null when no oven needs fuel the village has, or for a city's viking other than the
		/// Baker</returns>
		private Job FindOvenFuelWork()
		{
			if (village.IsCity() && !IsCityBaker())
			{
				return(null);
			}
			List<CookingStation> ovens = FueledOvens().FindAll((CookingStation candidate) => IsFree(candidate.m_nview) && !Avoided(candidate.m_nview.GetZDO().m_uid));
			int emptiest = OvenToFuel(ovens.ConvertAll(FuelShare));
			if (emptiest < 0)
			{
				return(null);
			}
			CookingStation oven = ovens[emptiest];
			string fuel = oven.m_fuelItem.gameObject.name;
			int adding = Mathf.Min(Mathf.FloorToInt(oven.m_maxFuel - oven.GetFuel()), CraftStock(fuel, UsableChests()));
			if (adding <= 0 || !ClaimObject(oven.m_nview))
			{
				return(null);
			}
			return(new OvenFuelJob(this, oven, fuel, adding));
		}

		/// <summary>
		/// Lists the village's loaded ovens that burn fuel
		/// </summary>
		/// <returns>The ovens</returns>
		private List<CookingStation> FueledOvens()
		{
			List<CookingStation> ovens = new List<CookingStation>();
			foreach (CookingStation oven in LoadedObjects.CookingStations.Loaded())
			{
				if (oven.m_useFuel && oven.m_fuelItem != null && oven.m_nview.GetZDO().GetPrefab() == VillageCooking.OvenHash && village.OwnsPiece(oven.transform.position))
				{
					ovens.Add(oven);
				}
			}
			return(ovens);
		}

		/// <summary>
		/// Works out how full of fuel an oven is
		/// </summary>
		/// <param name="oven">The oven</param>
		/// <returns>From 0 for out of fuel to 1 for full</returns>
		private static float FuelShare(CookingStation oven)
		{
			return((oven.m_maxFuel > 0) ? oven.GetFuel() / oven.m_maxFuel : 1f);
		}

		/// <summary>
		/// Picks the oven to fuel - the one with the least fuel left, the first of those alike, once it's down to half
		/// </summary>
		/// <param name="shares">How full of fuel each oven is, from 0 to 1</param>
		/// <returns>Its index, or -1 when none is down to half</returns>
		internal static int OvenToFuel(List<float> shares)
		{
			int emptiest = -1;
			for (int i = 0; i < shares.Count; i++)
			{
				if (shares[i] <= 0.5f && (emptiest < 0 || shares[i] < shares[emptiest]))
				{
					emptiest = i;
				}
			}
			return(emptiest);
		}

		/// <summary>
		/// Counts for the test log the fuel the viking put in an oven, and in a test run or debug mode writes it, with the
		/// fuel each of the village's ovens has now
		/// </summary>
		/// <param name="oven">The oven</param>
		/// <param name="fuel">The fuel's prefab name</param>
		/// <param name="added">How much it put in</param>
		private void NoteOvenFueled(CookingStation oven, string fuel, int added)
		{
			TestLog.Count("Put in ovens as fuel", fuel, added);
			if ((!TestLog.On && !Player.m_debugMode) || village == null)
			{
				return;
			}
			List<string> ovens = FueledOvens().ConvertAll((CookingStation each) => Coords.Of(each.transform.position, "F1") + " " + each.GetFuel().ToString("F1") + " of " + each.m_maxFuel);
			Plugin.Log.LogInfo("Fueled: " + TestLog.Name(humanoid) + " put " + added + " " + fuel + " in " + Utils.GetPrefabName(oven.gameObject) + " at " + Coords.Of(oven.transform.position, "F1") + " - the village's ovens hold " + string.Join(", ", ovens));
		}

		/// <summary>
		/// Fueling one of the village's ovens by day - taking its fuel from the chests, walking to the oven, which it has
		/// claimed, and putting it in a piece at a time, the way a player does. What it doesn't put in goes back in a
		/// chest
		/// </summary>
		private class OvenFuelJob : Job
		{
			private readonly CookingStation oven;
			private readonly string fuel;
			private readonly int fuelCount;
			private Container chest;
			private bool fetching = true;
			private int added;
			private float actAt = -1f;
			private float feedAt;
			private float nextRenew;

			/// <summary>
			/// Makes the job, with the oven already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The oven</param>
			/// <param name="fuelPrefab">The fuel it puts in</param>
			/// <param name="count">How much</param>
			public OvenFuelJob(VillageLife owner, CookingStation target, string fuelPrefab, int count) : base(owner)
			{
				oven = target;
				fuel = fuelPrefab;
				fuelCount = count;
			}

			/// <summary>
			/// Claims the oven again, since a city's Baker that was cooking at it lets go of it as that job ends, and sets
			/// when the viking next renews its claim
			/// </summary>
			public override void Begin()
			{
				life.ClaimObject(oven.m_nview);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and how much it has put in</returns>
			public override string Describe()
			{
				return("Fueling the oven (" + added + "/" + fuelCount + " " + fuel + ")");
			}

			/// <summary>
			/// Fetches the fuel, then walks to the oven and puts it in
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has put in all it carries, can't get to the oven, or it's dusk and it isn't working
			/// late</returns>
			public override bool Tick(float dt)
			{
				if (life.KitchenDayOver() || oven == null || oven.m_nview == null || !oven.m_nview.IsValid())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(oven.m_nview);
				}
				if (fetching)
				{
					int needed = fuelCount - life.CarriedCraft(fuel);
					if (needed > 0)
					{
						Fetch(dt, needed);
						return(false);
					}
					fetching = false;
				}
				if (added >= fuelCount || life.CarriedCraft(fuel) <= 0 || oven.GetFuel() >= oven.m_maxFuel - 0.5f)
				{
					return(true);
				}
				Vector3 spot = ((oven.m_addFuelSwitch != null) ? oven.m_addFuelSwitch.transform.position : oven.transform.position);
				if (!life.WalkToReach(dt, oven.gameObject, spot, SmelterReach))
				{
					if (!life.moveFailed)
					{
						return(false);
					}
					// Left alone for a while, so the next look goes to another oven rather than back to the emptiest
					life.moveFailed = false;
					life.Avoid(oven.m_nview);
					return(true);
				}
				life.Face(spot);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				VikingPoses.Interact(life.humanoid);
				if (life.UseOneCraft(fuel))
				{
					oven.m_nview.InvokeRPC("RPC_AddFuel");
					added++;
				}
				return(false);
			}

			/// <summary>
			/// Walks to the nearest chest holding the fuel and takes what it needs - fueling with what it has once no chest
			/// holds any more, or it can carry no more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="needed">How many more it needs</param>
			private void Fetch(float dt, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(fuel);
					actAt = -1f;
					if (chest == null)
					{
						fetching = false;
						return;
					}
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
					return;
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return;
				}
				if (Time.time < actAt)
				{
					return;
				}
				actAt = -1f;
				if (life.TakeCraft(chest, fuel, needed) <= 0)
				{
					fetching = false;
				}
				chest = null;
			}

			/// <summary>
			/// Lets go of the oven, noting what it put in, and carries what it didn't back to a chest
			/// </summary>
			public override void End()
			{
				if (oven != null && oven.m_nview != null)
				{
					life.ReleaseObject(oven.m_nview);
					if (added > 0 && oven.m_nview.IsValid())
					{
						life.NoteOvenFueled(oven, fuel, added);
					}
				}
				life.ReturnCraft();
			}
		}
	}
}
