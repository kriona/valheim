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
		/// SmeltJob) with no fuel, kept apart from it so the log and the job's label name it for what it is. A city's viking
		/// taking out the flour makes a round of it - once it's done at one windmill it goes on to the next on the same farm
		/// that holds flour or has room for the barley it still carries, and takes all the flour home at once
		/// </summary>
		private class MillJob : SmeltJob
		{
			/// <summary>
			/// The farm whose windmills the round goes around, or -1 for a job at the one station
			/// </summary>
			private readonly int farm;

			/// <summary>
			/// Where it takes what it puts in from - a farm's index, OffFarms or AnyChest
			/// </summary>
			private readonly int source;

			/// <summary>
			/// The windmills the round is done with, by their ZDOs, and how many of them it couldn't get to
			/// </summary>
			private readonly HashSet<ZDOID> visited = new HashSet<ZDOID>();
			private int missed;

			/// <summary>
			/// How much of what the windmills make it carried as it set out
			/// </summary>
			private int carriedBefore;

			/// <summary>
			/// Why the round ended, for its line in the log
			/// </summary>
			private string endedBy = "interrupted";

			/// <summary>
			/// Makes the job, with the station already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The windmill or spinning wheel, the first of a round</param>
			/// <param name="fromPrefab">What it puts in, or null to only take out what the station made</param>
			/// <param name="load">How much it puts in, over the whole round</param>
			/// <param name="madePrefab">What the station makes, for a viking that takes it out afterwards, or null</param>
			/// <param name="roundOn">The farm whose windmills it goes around, or -1 for only the one station</param>
			/// <param name="takenFrom">Where it takes what it puts in from - a farm's index, OffFarms or AnyChest</param>
			public MillJob(VillageLife owner, Smelter target, string fromPrefab, int load, string madePrefab, int roundOn, int takenFrom) : base(owner, target, fromPrefab, load, null, 0, madePrefab, takenFrom < 0)
			{
				farm = roundOn;
				source = takenFrom;
			}

			/// <summary>
			/// Notes what it carries as it sets out, for the round's line in the log
			/// </summary>
			public override void Begin()
			{
				base.Begin();
				carriedBefore = ((made != null) ? life.CarriedLootOf(made) : 0);
			}

			/// <summary>
			/// Checks whether it's a round of a farm's windmills
			/// </summary>
			/// <param name="of">The farm's index</param>
			/// <returns>True when it is</returns>
			public bool GoesAround(int of)
			{
				return(farm >= 0 && farm == of);
			}

			/// <summary>
			/// Checks whether what it puts in comes from a place
			/// </summary>
			/// <param name="place">A farm's index, OffFarms or AnyChest</param>
			/// <returns>True when it does</returns>
			public bool TakesFrom(int place)
			{
				return(source == place);
			}

			/// <summary>
			/// Finds the chest it takes what it puts in from - the nearest holding it at its source
			/// </summary>
			/// <param name="name">The item's prefab name</param>
			/// <returns>The chest, or null when none there holds any</returns>
			protected override Container SourceChest(string name)
			{
				return((source == AnyChest) ? base.SourceChest(name) : life.ChestWithCraft(name, life.MillChests(source, life.UsableChests())));
			}

			/// <summary>
			/// Works out how many of what it puts in it may take from its source as it takes it - no more than is spare by
			/// then, so the fields keep what they hold back though others have taken some since it set out
			/// </summary>
			/// <param name="name">The item's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>How many</returns>
			protected override int MayTake(string name, int needed)
			{
				if (source == AnyChest)
				{
					return(needed);
				}
				List<Container> chests = life.UsableChests();
				return(Mathf.Min(needed, life.MillSpareAt(name, source, chests, life.MillSpare(name, chests))));
			}

			/// <summary>
			/// Goes on to the nearest windmill left of the round (see NextOfRound), in its work time by day, while the
			/// Bakery's flour chest and its pack have room for more flour - leaving one it couldn't get to alone for a
			/// while
			/// </summary>
			/// <param name="couldNotReach">Whether it couldn't get to the one it's done at</param>
			/// <returns>True when it goes on</returns>
			protected override bool NextStation(bool couldNotReach)
			{
				if (farm < 0 || made == null)
				{
					return(false);
				}
				if (smelter != null && smelter.m_nview != null && smelter.m_nview.IsValid())
				{
					visited.Add(smelter.m_nview.GetZDO().m_uid);
					if (couldNotReach)
					{
						missed++;
						life.Avoid(smelter.m_nview);
					}
				}
				if (IsNight() || IsDusk() || life.workingLate || !(life.CityLets(CityChores.Chore.Mill) || life.CityLets(CityChores.Chore.Flour)))
				{
					endedBy = "its work day over";
					return(false);
				}
				ItemDrop.ItemData sample = RoomSample(made);
				int packRoom = ((sample != null) ? life.CarryRoom(sample, CarryLoot) : 0);
				if (RoundRoom(RoleRoom(CityFlourChest, made, life.UsableChests()), life.CarriedLootOf(made), packRoom) <= 0)
				{
					endedBy = "no room for more flour";
					return(false);
				}
				Smelter next = life.NextOfRound(farm, ((ore != null) ? life.CarriedCraft(ore) : 0), visited);
				if (next == null || !life.ClaimObject(next.m_nview))
				{
					endedBy = "no windmill left to go to";
					return(false);
				}
				GoOnTo(next);
				return(true);
			}

			/// <summary>
			/// Writes a round to the log, then ends as smelting does, the flour and any barley left in hand going to the
			/// chests as loot
			/// </summary>
			public override void End()
			{
				if (farm >= 0 && made != null)
				{
					NoteRound();
				}
				base.End();
			}

			/// <summary>
			/// Counts a round for the test log, and in a test run or debug mode writes what it did - the windmills it was
			/// done with, the flour it brings home, the barley it put in and still carries, how long it took and why it
			/// ended
			/// </summary>
			private void NoteRound()
			{
				int flour = Mathf.Max(0, life.CarriedLootOf(made) - carriedBefore);
				TestLog.Count("Windmill rounds, by windmills visited", visited.Count.ToString());
				TestLog.Count("Windmill rounds, by what they moved", made + " taken out", flour);
				TestLog.Count("Windmill rounds, by what they moved", "barley put in", oreAdded);
				if (!TestLog.On && !Player.m_debugMode)
				{
					return;
				}
				string from = ((ore == null) ? "" : ((source >= 0) ? " from farm " + source : " from off the farms"));
				int left = ((ore != null) ? life.CarriedCraft(ore) : 0);
				Plugin.Log.LogInfo("Mill round: " + TestLog.Name(life.humanoid) + " ends a round of farm " + farm + "'s windmills - done with " + visited.Count + ", " + missed + " of them out of reach, in " + (Time.time - StartedAt).ToString("F0") + "s; " + flour + " " + made + " taken out, " + oreAdded + " barley put in" + from + ", " + left + " still in hand - " + endedBy);
			}
		}

		/// <summary>
		/// Where a viking takes what it grinds or spins from, in place of a farm's index - the city's chests that are on no
		/// farm and the vikings who carry some, or the nearest chest wherever it is
		/// </summary>
		internal const int OffFarms = -1;
		internal const int AnyChest = -2;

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
		/// The flour ground from barley, and the Bakery's chest that keeps a city's flour, by its role's name (see
		/// CityChests.RoleName) - a city grinds until that chest is full rather than up to MillKeep
		/// </summary>
		private const string BarleyFlour = "BarleyFlour";
		private const string CityFlourChest = "Bakery:1";

		/// <summary>
		/// The flour the viking's city grinds for its Baker (see MilledIn)
		/// </summary>
		private string CityFlour => MilledIn(CityKind.BaseOf(village))[0];

		/// <summary>
		/// What a city's windmills make for it, the flour its Baker takes first - barley flour, or in a Deep North city oat
		/// flour and the oats that's ground from, which are themselves ground from the seeds an oat harvest gives
		/// </summary>
		private static readonly string[] BarleyMilled = { BarleyFlour };
		private static readonly string[] OatsMilled = { CityFood.OatFlour, CityFood.Oat };

		/// <summary>
		/// Lists what a kind of city's windmills make for it, its flour first
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The prefab names, only read</returns>
		internal static string[] MilledIn(CityKind city)
		{
			return((city == CityKind.DeepNorth) ? OatsMilled : BarleyMilled);
		}

		/// <summary>
		/// The chests that keep what a city's windmills and spinning wheels make, by their roles' names, for each thing they
		/// make by prefab name - a city makes more of it until they're full (see MillWanted)
		/// </summary>
		internal static readonly Dictionary<string, string[]> CityMillChests = new Dictionary<string, string[]>
		{
			{ BarleyFlour, new[] { CityFlourChest } },
			{ CityFood.OatFlour, new[] { CityFlourChest } },
			{ CityFood.Oat, new[] { CityFlourChest } },
			{ CityExcess.ThreadPrefab, new[] { CityHomes.WeaverName + ":0", CityHomes.WeaverName + ":1" } }
		};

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
		/// it (see MillLoadWorth). In a city, a viking works only its profession's kind of station (see MillsAt), and the
		/// windmills go by farm (see FindCityMillWork) - but for a Deep North city's, which grind oats in two steps and so
		/// are filled as a village's are, with what they've ground brought in first by a Baker while the Bakery is short of
		/// flour. A Baker working late only fuels the ovens, leaving the windmills out on the farms for the day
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
			List<Container> chests = UsableChests();
			List<Smelter> mills = new List<Smelter>();
			if (MillsAt(CropUse.WindmillPrefab))
			{
				bool oats = (CityKind.BaseOf(village) == CityKind.DeepNorth);
				Job grinding = null;
				if (oats || !village.IsCity())
				{
					mills.AddRange(VillageSmelters(CropUse.WindmillPrefab));
					grinding = ((oats && IsCityBaker() && BakeryShort()) ? BringMilled(mills, chests) : null);
				}
				else
				{
					grinding = FindCityMillWork(chests);
				}
				if (grinding != null)
				{
					return(grinding);
				}
			}
			if (!flourOnly && MillsAt(SpinningWheelPrefab))
			{
				mills.AddRange(VillageSmelters(SpinningWheelPrefab));
			}
			Smelter best = null;
			string bestFrom = null;
			int bestLoad = 0;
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
					int needed = MillLoad(MillWanted(conversion.m_to.gameObject.name, chests), QueuedFor(mills, from), MillSpare(from, chests), int.MaxValue);
					int load = Mathf.Min(needed, mill.m_maxOre - mill.GetQueueSize());
					if (!MillLoadWorth(load, needed, HalfMill(mill)) || !IsFree(mill.m_nview))
					{
						continue;
					}
					float distance = Vector3.Distance(mill.transform.position, transform.position);
					if (best == null || load > bestLoad || (load == bestLoad && distance < bestDistance))
					{
						best = mill;
						bestFrom = from;
						bestLoad = load;
						bestDistance = distance;
					}
				}
			}
			if (best != null && ClaimObject(best.m_nview))
			{
				return(new MillJob(this, best, bestFrom, bestLoad, null, -1, AnyChest));
			}
			return(null);
		}

		/// <summary>
		/// Finds work at a city's windmills - for a Baker while the Bakery is short of flour, a round of the farm with the
		/// most flour (see FindFlourFarm), and otherwise barley to grind, from the windmill's own farm, or once no farm has
		/// enough of its own for a trip, from the city's other chests (see FindGrinding)
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The job, or null when there's nothing to do at them</returns>
		private Job FindCityMillWork(List<Container> chests)
		{
			List<Smelter> mills = VillageSmelters(CropUse.WindmillPrefab);
			string barley = MillInput(mills, CityFlour);
			if (barley == null)
			{
				return(null);
			}
			bool baker = IsCityBaker();
			int wanted = MillWanted(CityFlour, chests);
			if (baker && wanted > 0 && BakeryShort())
			{
				Job round = FlourRound(FindFlourFarm(mills, wanted, true), mills, barley, wanted, chests);
				if (round != null)
				{
					return(round);
				}
			}
			int needed = MillLoad(wanted, QueuedFor(mills, barley), MillSpare(barley, chests), int.MaxValue);
			return(FindGrinding(mills, barley, needed, wanted, baker, true, chests) ?? FindGrinding(mills, barley, needed, wanted, baker, false, chests));
		}

		/// <summary>
		/// Finds the free windmill of a city's that a trip with barley moves the most at, the nearest of those alike, when
		/// it's worth it (see MillTripWorth). The Baker counts the flour there toward it, which it takes out, and goes on
		/// around that farm's windmills (see MillJob), taking barley for them all, but leaves out a farm another viking is
		/// going around
		/// </summary>
		/// <param name="mills">The city's windmills</param>
		/// <param name="barley">The prefab name of what they grind</param>
		/// <param name="needed">How much barley the city wants ground and has to spare (see MillLoad)</param>
		/// <param name="wanted">How much more flour the Bakery wants (see MillWanted)</param>
		/// <param name="baker">Whether the viking is the Baker</param>
		/// <param name="ownFarm">True to take the barley from the windmill's own farm, false from the city's chests that are
		/// on no farm</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The job, or null when no trip is worth it</returns>
		private Job FindGrinding(List<Smelter> mills, string barley, int needed, int wanted, bool baker, bool ownFarm, List<Container> chests)
		{
			Smelter best = null;
			int bestFarm = -1;
			int bestLoad = 0;
			int bestNeeded = 0;
			int bestWeight = 0;
			float bestDistance = 0f;
			for (int farm = (ownFarm ? 0 : -1); farm < FarmCount(); farm++)
			{
				List<Smelter> free = FreeWindmills(mills, farm);
				if (free.Count == 0 || (baker && RoundOnFarm(farm)))
				{
					continue;
				}
				int here = MillSpareAt(barley, (ownFarm ? farm : OffFarms), chests, needed);
				foreach (Smelter mill in free)
				{
					int load = Mathf.Max(0, Mathf.Min(here, mill.m_maxOre - mill.GetQueueSize()));
					int held = (baker ? MillHeldTaken(FlourAt(mill, CityFlour), wanted) : 0);
					if (!MillTripWorth(load, here, held, HalfMill(mill)))
					{
						continue;
					}
					float distance = Vector3.Distance(mill.transform.position, transform.position);
					if (best == null || load + held > bestWeight || (load + held == bestWeight && distance < bestDistance))
					{
						best = mill;
						bestFarm = farm;
						bestLoad = load;
						bestNeeded = here;
						bestWeight = load + held;
						bestDistance = distance;
					}
				}
			}
			if (best == null || !ClaimObject(best.m_nview))
			{
				return(null);
			}
			if (baker && bestFarm >= 0)
			{
				bestLoad = Mathf.Max(bestLoad, RoundBarley(FreeWindmills(mills, bestFarm), barley, bestNeeded));
			}
			return(new MillJob(this, best, ((bestLoad > 0) ? barley : null), bestLoad, (baker ? CityFlour : null), (baker ? bestFarm : -1), (ownFarm ? bestFarm : OffFarms)));
		}

		/// <summary>
		/// When a city's Maintenance Worker next looks at the windmills for flour to bring in (see FindFlourWork), by
		/// Time.time
		/// </summary>
		private float nextFlourCheck;

		/// <summary>
		/// The windmills a viking has emptied in the round of them it's on in a village with no farms while its chests are
		/// short of flour (see FindFlourWork), by their ZDOs, which last only the session as a round does
		/// </summary>
		private readonly HashSet<ZDOID> flourRound = new HashSet<ZDOID>();

		/// <summary>
		/// Finds windmills to bring the flour in from by day, carrying it as loot for the chests. In a city it's the
		/// Maintenance Worker's, a round of a farm's windmills for the Bakery's flour chest (see FindFlourFarm and
		/// FlourRound), so the flour comes in whatever the Baker is busy with. With no farms it's from one windmill at a time
		/// (see BringMilled)
		/// </summary>
		/// <returns>The job, or null when no windmill holds enough flour or the chests want none</returns>
		private Job FindFlourWork()
		{
			if (Time.time < nextFlourCheck || IsNight() || IsDusk())
			{
				return(null);
			}
			nextFlourCheck = Time.time + MillCheckInterval;
			List<Container> chests = UsableChests();
			List<Smelter> mills = VillageSmelters(CropUse.WindmillPrefab);
			if (FarmCount() == 0)
			{
				return(BringMilled(mills, chests));
			}
			int wanted = MillWanted(CityFlour, chests);
			return((wanted > 0) ? FlourRound(FindFlourFarm(mills, wanted, BakeryShort()), mills, MillInput(mills, CityFlour), wanted, chests) : null);
		}

		/// <summary>
		/// Finds a windmill of a city with no farms to bring in what it ground from - its flour first, and then in a Deep
		/// North city the oats its flour is ground from (see MilledIn)
		/// </summary>
		/// <param name="mills">The city's windmills</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The job, or null when no windmill holds enough or the chests want none</returns>
		private Job BringMilled(List<Smelter> mills, List<Container> chests)
		{
			foreach (string made in MilledIn(CityKind.BaseOf(village)))
			{
				int wanted = MillWanted(made, chests);
				Job trip = ((wanted > 0) ? MilledTrip(mills, made, wanted) : null);
				if (trip != null)
				{
					return(trip);
				}
			}
			flourRound.Clear();
			return(null);
		}

		/// <summary>
		/// Finds the one windmill with the most of something ground inside it and lying at its output, no more than the
		/// chests have room for (see MillWanted), the nearest of those alike, when that's enough for a trip (see MillLeast) -
		/// and while any at all is enough, it goes on to the next windmill holding some as soon as it's done, visiting each
		/// once. It leaves out a windmill another viking is at and one with an enemy near it (see AvoidsWorkAt)
		/// </summary>
		/// <param name="mills">The city's windmills</param>
		/// <param name="made">The prefab name of what was ground</param>
		/// <param name="wanted">How much more of it the chests want</param>
		/// <returns>The job, or null when no windmill holds enough</returns>
		private Job MilledTrip(List<Smelter> mills, string made, int wanted)
		{
			FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack);
			Smelter best = null;
			int bestHeld = 0;
			int bestLeast = 0;
			float bestDistance = 0f;
			foreach (Smelter mill in mills)
			{
				int held = MillHeldTaken(FlourAt(mill, made), wanted);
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
				return(null);
			}
			if (bestLeast <= 1)
			{
				// The chests are short, so it looks for the next windmill as soon as this one is done
				flourRound.Add(best.m_nview.GetZDO().m_uid);
				nextFlourCheck = 0f;
			}
			else
			{
				flourRound.Clear();
			}
			return(new MillJob(this, best, null, 0, made, -1, AnyChest));
		}

		/// <summary>
		/// Finds the farm of a city's whose free windmills hold the most flour, ground inside them and lying at their
		/// outputs - when one of them holds at least half a windmill, or while the Bakery is short, when they hold enough
		/// between them for a bread dough (see DoughFlour). It leaves out a farm another viking is going around
		/// </summary>
		/// <param name="mills">The city's windmills</param>
		/// <param name="wanted">How much more flour the Bakery wants (see MillWanted)</param>
		/// <param name="bakeryShort">Whether the Bakery is short of flour (see BakeryShort)</param>
		/// <returns>The farm's index, or -1 when none holds enough</returns>
		private int FindFlourFarm(List<Smelter> mills, int wanted, bool bakeryShort)
		{
			List<int> flour = new List<int>();
			for (int farm = 0; farm < FarmCount(); farm++)
			{
				int total = 0;
				bool worth = bakeryShort;
				if (!RoundOnFarm(farm))
				{
					foreach (Smelter mill in FreeWindmills(mills, farm))
					{
						int held = MillHeldTaken(FlourAt(mill, CityFlour), wanted);
						total += held;
						worth = worth || held >= HalfMill(mill);
					}
				}
				flour.Add(worth ? total : 0);
			}
			return(MostFlour(flour, (bakeryShort ? DoughFlour() : 1)));
		}

		/// <summary>
		/// Starts a round of a farm's windmills for their flour, at the nearest that holds some, taking along barley from
		/// that farm for them (see RoundBarley)
		/// </summary>
		/// <param name="farm">The farm's index, or -1 for none</param>
		/// <param name="mills">The city's windmills</param>
		/// <param name="barley">The prefab name of what they grind</param>
		/// <param name="wanted">How much more flour the Bakery wants (see MillWanted)</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The job, or null when there's no farm or no windmill of it to start at</returns>
		private Job FlourRound(int farm, List<Smelter> mills, string barley, int wanted, List<Container> chests)
		{
			Smelter first = ((farm >= 0) ? NextOfRound(farm, 0, new HashSet<ZDOID>()) : null);
			if (first == null || !ClaimObject(first.m_nview))
			{
				return(null);
			}
			int needed = MillLoad(wanted, QueuedFor(mills, barley), MillSpare(barley, chests), int.MaxValue);
			int load = RoundBarley(FreeWindmills(mills, farm), barley, MillSpareAt(barley, farm, chests, needed));
			return(new MillJob(this, first, ((load > 0) ? barley : null), load, CityFlour, farm, farm));
		}

		/// <summary>
		/// Finds the nearest free windmill on a farm for a round to go to - one with flour ground or lying at its output,
		/// or with enough room for the barley the viking carries (see MillLoadWorth)
		/// </summary>
		/// <param name="farm">The farm's index</param>
		/// <param name="carried">How much barley the viking still carries to grind</param>
		/// <param name="visited">The windmills the round is done with</param>
		/// <returns>The windmill, or null when there's none left to go to</returns>
		private Smelter NextOfRound(int farm, int carried, HashSet<ZDOID> visited)
		{
			Smelter nearest = null;
			float nearestDistance = 0f;
			foreach (Smelter mill in FreeWindmills(VillageSmelters(CropUse.WindmillPrefab), farm))
			{
				int load = Mathf.Min(carried, mill.m_maxOre - mill.GetQueueSize());
				if (visited.Contains(mill.m_nview.GetZDO().m_uid) || (FlourAt(mill, CityFlour) <= 0 && !MillLoadWorth(load, carried, HalfMill(mill))))
				{
					continue;
				}
				float distance = Vector3.Distance(mill.transform.position, transform.position);
				if (nearest == null || distance < nearestDistance)
				{
					nearest = mill;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Works out how much barley a round of a farm's windmills takes along (see RoundLoad)
		/// </summary>
		/// <param name="mills">The farm's free windmills</param>
		/// <param name="barley">The prefab name of what they grind</param>
		/// <param name="needed">How much the city wants ground and the farm has to spare</param>
		/// <returns>How much, or 0</returns>
		private int RoundBarley(List<Smelter> mills, string barley, int needed)
		{
			ItemDrop.ItemData sample = ((barley != null) ? RoomSample(barley) : null);
			if (sample == null || mills.Count == 0)
			{
				return(0);
			}
			int room = 0;
			foreach (Smelter mill in mills)
			{
				room += Mathf.Max(0, mill.m_maxOre - mill.GetQueueSize());
			}
			return(RoundLoad(room, needed, CarryRoom(sample, CarryCraft), HalfMill(mills[0])));
		}

		/// <summary>
		/// Works out how much barley a round of windmills takes along - what they have room for between them, no more than
		/// can be spared, and no more than half of what the viking has room to carry, which leaves the rest for the flour -
		/// or none when that's less than a trip fills
		/// </summary>
		/// <param name="room">How much barley the windmills have room for between them</param>
		/// <param name="needed">How much is wanted ground and can be spared</param>
		/// <param name="carryRoom">How much the viking has room to carry</param>
		/// <param name="least">The least a trip fills</param>
		/// <returns>How much, or 0</returns>
		internal static int RoundLoad(int room, int needed, int carryRoom, int least)
		{
			int load = Mathf.Min(Mathf.Min(room, needed), carryRoom / 2);
			return((load >= Mathf.Max(1, least)) ? load : 0);
		}

		/// <summary>
		/// Works out how much more flour a round of windmills can bring home - what the Bakery's flour chest has room for
		/// past what the viking carries, and no more than it has room to carry
		/// </summary>
		/// <param name="chestRoom">How much more the chest takes, int.MaxValue when it isn't loaded</param>
		/// <param name="carried">How much the viking carries</param>
		/// <param name="packRoom">How much more it has room to carry</param>
		/// <returns>How much, 0 or less for none</returns>
		internal static int RoundRoom(int chestRoom, int carried, int packRoom)
		{
			return(Mathf.Min(chestRoom - carried, packRoom));
		}

		/// <summary>
		/// Picks the farm whose windmills hold the most flour, the first of those alike
		/// </summary>
		/// <param name="flour">How much each farm's hold</param>
		/// <param name="least">The least that's worth going for</param>
		/// <returns>The farm's index, or -1 when none holds that much</returns>
		internal static int MostFlour(List<int> flour, int least)
		{
			int most = -1;
			for (int farm = 0; farm < flour.Count; farm++)
			{
				if (flour[farm] >= Mathf.Max(1, least) && (most < 0 || flour[farm] > flour[most]))
				{
					most = farm;
				}
			}
			return(most);
		}

		/// <summary>
		/// Counts the farms of the viking's city
		/// </summary>
		/// <returns>How many, or 0 outside a city or when its plan can't be made</returns>
		private int FarmCount()
		{
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			return((plan != null) ? plan.Farms.Count : 0);
		}

		/// <summary>
		/// Lists the windmills on a farm the viking may go to - none another viking is at, that it couldn't get to lately
		/// (see Avoided) or with an enemy near it outside the walls (see AvoidsWorkAt)
		/// </summary>
		/// <param name="mills">The city's windmills</param>
		/// <param name="farm">The farm's index, or -1 for those on no farm</param>
		/// <returns>The windmills</returns>
		private List<Smelter> FreeWindmills(List<Smelter> mills, int farm)
		{
			return(mills.FindAll((Smelter mill) => FarmOf(mill.transform.position) == farm && IsFree(mill.m_nview) && !Avoided(mill.m_nview.GetZDO().m_uid) && !AvoidsWorkAt(mill.transform.position)));
		}

		/// <summary>
		/// Checks whether another of the city's vikings is on a round of a farm's windmills (see MillJob), so two don't go
		/// around the same ones
		/// </summary>
		/// <param name="farm">The farm's index</param>
		/// <returns>True when one is</returns>
		private bool RoundOnFarm(int farm)
		{
			foreach (VillageLife life in All)
			{
				if (life != null && life != this && life.village != null && life.village.Zdo.m_uid == village.Zdo.m_uid && life.job is MillJob mill && mill.GoesAround(farm))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the flour or oats at a windmill - ground inside it, which is one or the other at a time, and lying at its
		/// output (see MadeLying)
		/// </summary>
		/// <param name="mill">The windmill</param>
		/// <param name="made">The prefab name of what was ground</param>
		/// <returns>How much</returns>
		private int FlourAt(Smelter mill, string made)
		{
			int ground = mill.GetProcessedQueueSize();
			if (ground > 0)
			{
				Smelter.ItemConversion conversion = mill.GetItemConversion(mill.m_nview.GetZDO().GetString(ZDOVars.s_spawnOre));
				ground = ((conversion != null && conversion.m_to != null && conversion.m_to.gameObject.name == made) ? ground : 0);
			}
			return(ground + MadeLying(mill, made));
		}

		/// <summary>
		/// Works out the least a trip to a windmill or spinning wheel fills (see MillLeastShare)
		/// </summary>
		/// <param name="mill">The station</param>
		/// <returns>How many, at least 1</returns>
		private static int HalfMill(Smelter mill)
		{
			return(Mathf.Max(1, Mathf.CeilToInt(mill.m_maxOre * MillLeastShare)));
		}

		/// <summary>
		/// Checks whether the Bakery's flour chest is short of flour (see FlourShort)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool BakeryShort()
		{
			FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack);
			return(FlourShort(bakeryFlour, dayNeed, maxStack));
		}

		/// <summary>
		/// Works out whether the Bakery's flour chest is short of flour - holding less than a day's baking or less than a
		/// stack
		/// </summary>
		/// <param name="bakeryFlour">How much flour it holds</param>
		/// <param name="dayNeed">How much flour a day's baking takes, 0 when it isn't known</param>
		/// <param name="maxStack">How much flour makes a stack, 0 when it isn't known</param>
		/// <returns>True when it is</returns>
		private static bool FlourShort(int bakeryFlour, int dayNeed, int maxStack)
		{
			return(bakeryFlour < Mathf.Max(dayNeed, maxStack));
		}

		/// <summary>
		/// Finds what a village's windmills make something from
		/// </summary>
		/// <param name="mills">The windmills</param>
		/// <param name="made">The prefab name of what they make</param>
		/// <returns>The prefab name of what goes in, or null when none makes it</returns>
		private static string MillInput(List<Smelter> mills, string made)
		{
			foreach (Smelter mill in mills)
			{
				foreach (Smelter.ItemConversion conversion in mill.m_conversion)
				{
					if (conversion.m_from != null && conversion.m_to != null && conversion.m_to.gameObject.name == made)
					{
						return(conversion.m_from.gameObject.name);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Counts how many of what a windmill or spinning wheel takes the village has to spare - what the chests hold and
		/// the other vikings carry, past what the fields hold back for planting (see FieldHeld) and what other vikings are
		/// taking to a station (see OthersMillPending)
		/// </summary>
		/// <param name="from">The prefab name of what goes in</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, which may be less than 0</returns>
		private int MillSpare(string from, List<Container> chests)
		{
			return(Stored(from, chests) + CarriedByOthers(from) - FieldHeld(village, from) - OthersMillPending(from));
		}

		/// <summary>
		/// Lists a city's chests on a farm, its Farmhouse's
		/// </summary>
		/// <param name="farm">The farm's index, or OffFarms for the chests on no farm</param>
		/// <param name="chests">The city's chests to look through</param>
		/// <returns>The chests</returns>
		private List<Container> MillChests(int farm, List<Container> chests)
		{
			return(chests.FindAll((Container chest) => FarmOf(chest.transform.position) == farm));
		}

		/// <summary>
		/// Counts how much of a city's spare barley a viking may take from a farm, or from the chests on no farm and the
		/// vikings who carry some (see FarmSpare)
		/// </summary>
		/// <param name="from">The prefab name of the barley</param>
		/// <param name="farm">The farm's index, or OffFarms</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="spare">How much the whole city can spare</param>
		/// <returns>How much, or 0</returns>
		private int MillSpareAt(string from, int farm, List<Container> chests, int spare)
		{
			if (spare <= 0)
			{
				return(0);
			}
			int held = Stored(from, MillChests(farm, chests));
			if (farm == OffFarms)
			{
				// Everything on its way to a windmill is left out, since what's carried there is counted whichever farm it's
				// from
				return(FarmSpare(held + CarriedByOthers(from), 0, 1, OthersMillPending(from), spare));
			}
			return(FarmSpare(held, FieldHeld(village, from), FarmCount(), OthersMillPending(from, farm), spare));
		}

		/// <summary>
		/// Works out how much barley a farm can spare - what its chests hold past its share of what the fields hold back
		/// for planting and what other vikings are taking from it, and never more than the whole city can spare
		/// </summary>
		/// <param name="held">How much its chests hold</param>
		/// <param name="fieldHeld">How much the fields of all the city's farms hold back</param>
		/// <param name="farms">How many farms share that</param>
		/// <param name="pending">How much other vikings are taking from it to a windmill</param>
		/// <param name="citySpare">How much the whole city can spare</param>
		/// <returns>How much, or 0</returns>
		internal static int FarmSpare(int held, int fieldHeld, int farms, int pending, int citySpare)
		{
			int share = Mathf.CeilToInt(fieldHeld / (float)Mathf.Max(1, farms));
			return(Mathf.Max(0, Mathf.Min(held - share - pending, citySpare)));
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
		/// Counts how many of an item the village's windmills and spinning wheels have queued between them, so the vikings
		/// filling several at once grind or spin no more than the chests want
		/// </summary>
		/// <param name="mills">The village's windmills and spinning wheels</param>
		/// <param name="from">The prefab name of what goes in</param>
		/// <returns>How many</returns>
		private static int QueuedFor(List<Smelter> mills, string from)
		{
			int queued = 0;
			foreach (Smelter mill in mills)
			{
				if (!TakesIn(mill, from))
				{
					continue;
				}
				ZDO zdo = mill.m_nview.GetZDO();
				int size = mill.GetQueueSize();
				for (int i = 0; i < size; i++)
				{
					queued += ((zdo.GetString("item" + i) == from) ? 1 : 0);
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
		/// <param name="source">Where they take it from - a farm's index, or AnyChest for wherever it is</param>
		/// <returns>How many</returns>
		private int OthersMillPending(string from, int source = AnyChest)
		{
			int pending = 0;
			foreach (VillageLife life in All)
			{
				if (life == null || life == this || life.village == null || life.village.Zdo.m_uid != village.Zdo.m_uid || !(life.job is MillJob mill) || life.nview == null || !life.nview.IsValid())
				{
					continue;
				}
				if (source == AnyChest)
				{
					pending += mill.Pending(from, KeepsForFields(life.nview.GetZDO(), village, life.job));
				}
				else if (mill.TakesFrom(source))
				{
					// What they already carry is out of the farm's chests
					pending += mill.Pending(from, false);
				}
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
			if (FlourShort(bakeryFlour, dayNeed, maxStack))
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
			Recipe feast = CraftRecipe(CityFeasts.Of(village).Item);
			float feasts = FeastsADay(count.PCs, count.NPCs, diet);
			CityKind kind = CityKind.BaseOf(village);
			int total = Mathf.CeilToInt(feasts * AmountIn(feast, ingredient));
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				ItemDrop baked = BakedFrom(recipe, oven);
				string food = ((baked != null) ? baked.gameObject.name : null);
				if (food == null || !CityFood.Makes(CityProfessions.Profession.Baker, food, kind))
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
		/// Works out how many of its feasts the viking's city eats in a day
		/// </summary>
		/// <param name="pcs">How many of its vikings eat the PC vikings' diet (see CityFood.CountDiets)</param>
		/// <param name="npcs">How many of its vikings eat the NPC vikings' diet</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>How many, a part of one included, and 0 on a diet without them</returns>
		private float FeastsADay(int pcs, int npcs, CityFood.Diet diet)
		{
			string served = CityFeasts.Of(village).Served;
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			return(CityFood.Eaten(served, 1f, pcs, npcs, dayLength, CityFood.BurnTime(served), diet) / (float)CityFeasts.Servings);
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
		/// flour lying in the city, the most one windmill holds, or while the Bakery is short, one farm's windmills hold
		/// between them, against the least a trip takes (see FindFlourFarm), and the barley at each Farmhouse against what
		/// the fields hold back - and counts the misses by whether there was enough flour for a trip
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
			int[] atFarms = new int[FarmCount()];
			List<Smelter> mills = VillageSmelters(CropUse.WindmillPrefab);
			foreach (Smelter mill in mills)
			{
				ground += mill.GetProcessedQueueSize();
				queued += mill.GetQueueSize();
				int at = FlourAt(mill, CityFlour);
				if (at > most || mostMaxOre == 0)
				{
					most = Mathf.Max(most, at);
					mostMaxOre = mill.m_maxOre;
				}
				int farm = FarmOf(mill.transform.position);
				if (farm >= 0 && farm < atFarms.Length)
				{
					atFarms[farm] += at;
				}
			}
			FlourNeeds(out int bakeryFlour, out int dayNeed, out int maxStack);
			int least = MillLeast(mostMaxOre, bakeryFlour, dayNeed, maxStack);
			bool byFarm = (atFarms.Length > 0 && FlourShort(bakeryFlour, dayNeed, maxStack));
			if (byFarm)
			{
				most = Mathf.Max(atFarms);
				least = Mathf.Max(1, DoughFlour());
			}
			string trip = "the most at one " + (byFarm ? "farm's windmills" : "windmill") + ", ground and lying at the output, " + most + ", and " + DescribeMillLeast(least, bakeryFlour, dayNeed, maxStack) + DescribeFarmBarley(MillInput(mills, CityFlour));
			int lying = 0;
			foreach (ItemDrop drop in LoadedDrops())
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData != null && drop.m_itemData.m_dropPrefab != null && drop.m_itemData.m_dropPrefab.name == CityFlour && village.Contains(drop.transform.position))
				{
					lying += drop.m_itemData.m_stack;
				}
			}
			Plugin.Log.LogInfo("Flour: " + TestLog.Name(humanoid) + " makes no " + food + (near ? " from the chests by its cooking stations" : "") + " for want of " + CityFlour + " - the chests it may use hold " + Stored(CityFlour, chests) + ", the Bakery's flour chest " + bakery + ", " + mills.Count + " windmills hold " + ground + " ground and " + queued + " queued to grind, and " + lying + " lies in the city - " + trip);
			TestLog.Count("Meals not made for want of flour, by food", food);
			TestLog.Count("Meals not made for want of flour, by the most at one windmill", ((most <= 0) ? "none ground" : ((most < least) ? "less than a trip takes" : "enough for a trip")));
		}

		/// <summary>
		/// Describes for the log the barley in each of a city's Farmhouses, and what the fields hold back of the city's
		/// (see FieldHeld)
		/// </summary>
		/// <param name="barley">The prefab name of what the windmills grind, or null when there's none</param>
		/// <returns>Like " - the Farmhouses hold 520 and 610 Barley, and the fields hold back 882 of the city's", or nothing
		/// for a city with no farms</returns>
		private string DescribeFarmBarley(string barley)
		{
			if (barley == null || FarmCount() == 0)
			{
				return("");
			}
			List<Container> chests = VillageChests(village);
			List<string> held = new List<string>();
			for (int farm = 0; farm < FarmCount(); farm++)
			{
				held.Add(Stored(barley, MillChests(farm, chests)).ToString());
			}
			return(" - the Farmhouses hold " + string.Join(" and ", held) + " " + barley + ", and the fields hold back " + FieldHeld(village, barley) + " of the city's");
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
			bool bakeryShort = FlourShort(bakeryFlour, dayNeed, maxStack);
			string against = (bakeryShort ? ", below the larger of " : ", at or above both ");
			string which = (bakeryShort ? "" : ", half a windmill");
			return("a trip takes at least " + least + which + ", the Bakery's flour chest holding " + bakeryFlour + against + day + " and " + stack);
		}

		/// <summary>
		/// Gets how much flour a craft of what the city's Baker makes takes - barley flour for bread dough, or in a Deep
		/// North city oat flour for its feast - from the game's recipe, the dough's read once it's there
		/// </summary>
		/// <returns>How much, or 0 when the game has no recipe for it yet</returns>
		private int DoughFlour()
		{
			if (CityKind.BaseOf(village) == CityKind.DeepNorth)
			{
				return(AmountIn(CraftRecipe(CityFeasts.DeepNorthItem), CityFood.OatFlour));
			}
			if (doughFlour >= 0)
			{
				return(doughFlour);
			}
			Recipe recipe = CraftRecipe(BreadDoughPrefab);
			if (recipe == null)
			{
				return(0);
			}
			doughFlour = AmountIn(recipe, BarleyFlour);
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
		/// as much as the chests that keep it have room for (see CityMillChests), so the Baker has enough flour to bake with
		/// and the Merchant has linen thread to sell, and otherwise, or while none of those chests is loaded, up to MillKeep
		/// </summary>
		/// <param name="made">The prefab name of what the station makes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many, which may be 0 or less</returns>
		private int MillWanted(string made, List<Container> chests)
		{
			if (village.IsCity() && CityMillChests.TryGetValue(made, out string[] roles))
			{
				int room = MillChestRoom(System.Array.ConvertAll(roles, (string role) => RoleRoom(role, made, chests)));
				if (room != int.MaxValue)
				{
					return(room);
				}
			}
			return(MillKeep - Stored(made, chests));
		}

		/// <summary>
		/// Adds up the room in the chests that keep what a city's windmill or spinning wheel makes, leaving out those that
		/// aren't loaded
		/// </summary>
		/// <param name="rooms">How many more each takes, int.MaxValue for one that isn't loaded (see RoleRoom)</param>
		/// <returns>How many more they take between them, or int.MaxValue when none is loaded</returns>
		internal static int MillChestRoom(int[] rooms)
		{
			int total = 0;
			bool loaded = false;
			foreach (int room in rooms)
			{
				if (room != int.MaxValue)
				{
					total += room;
					loaded = true;
				}
			}
			return(loaded ? total : int.MaxValue);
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
