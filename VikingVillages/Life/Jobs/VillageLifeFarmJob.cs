using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Tending the village's fields by day - harvesting what's grown and planting the spots that have nothing growing
	/// (see FarmJob) - and what the village holds back in its chests to plant them with
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The cultivator a viking plants with
		/// </summary>
		internal const string CultivatorPrefab = "Cultivator";

		/// <summary>
		/// The scythe a viking harvests with, when a chest it may use holds one
		/// </summary>
		internal const string ScythePrefab = "Scythe";

		/// <summary>
		/// The colliders a swing of the scythe finds around where it harvests, and the layers it looks on - those the
		/// game's scythe looks on (see Attack.DoMeleeAttack), looked up on first use
		/// </summary>
		private static readonly Collider[] scytheHits = new Collider[128];
		private static int scytheMask;

		/// <summary>
		/// Works out where a swing of the scythe harvests around, the way the game's scythe does for a player (see
		/// Attack.DoMeleeAttack) - out from the swinger's middle by the attack's height, offset and range, along the way it
		/// faces seen from above
		/// </summary>
		/// <param name="position">Where the swinger stands</param>
		/// <param name="forward">The way it faces</param>
		/// <param name="right">Its right</param>
		/// <param name="height">The attack's height</param>
		/// <param name="offset">The attack's offset to the right</param>
		/// <param name="range">The attack's range</param>
		/// <returns>The middle of where it harvests</returns>
		internal static Vector3 ScytheMiddle(Vector3 position, Vector3 forward, Vector3 right, float height, float offset, float range)
		{
			Vector3 flat = new Vector3(forward.x, 0f, forward.z).normalized;
			return(position + Vector3.up * height + right * offset + flat * range);
		}

		/// <summary>
		/// On a PC or NPC viking, until when in ZNet time ticks it's tending the fields, so only a few of the village's
		/// vikings do at once (see VikingsPerJob)
		/// </summary>
		private static readonly int FarmingKey = "kriona.VikingVillages.vikingFarming".GetStableHashCode();

		/// <summary>
		/// How often a viking looks for work in the fields, in seconds, how near a spot it plants from, and how often what
		/// grows in a village's fields is looked at again, in seconds
		/// </summary>
		private const float FarmCheckInterval = 15f;
		private const float PlantReach = 2f;
		private const float FieldLookInterval = 10f;

		/// <summary>
		/// How long a viking replanting a spot it just harvested waits for the crop it picked to go, in seconds, and how
		/// near a crop in a village's plot stands to the spot it grows on, in meters
		/// </summary>
		private const float ReplantSettle = 3f;
		private const float CropOnSpot = 0.5f;

		/// <summary>
		/// The share of its durability a viking keeps in hand in a cultivator or scythe, going to the forge before a swing
		/// would take it under that (see RepairsBeforeSwing), and in a weapon it trains with, stopping before one would -
		/// so neither breaks in its hands - and how long it works on with a tool before trying again when it couldn't
		/// repair it, in seconds
		/// </summary>
		internal const float ToolRepairReserve = 0.1f;
		private const float ToolRepairRetry = 30f;

		/// <summary>
		/// Checks whether a tool or weapon is due a repair before its next swing (see RepairsBeforeSwing below), as the
		/// swing wears it down in this world
		/// </summary>
		/// <param name="item">The tool or weapon</param>
		/// <returns>True when it is</returns>
		private static bool RepairsBeforeSwing(ItemDrop.ItemData item)
		{
			return(RepairsBeforeSwing(item.m_shared.m_useDurability, item.m_durability, item.GetMaxDurability(), item.m_shared.m_useDurabilityDrain * Game.m_durabilityRate));
		}

		/// <summary>
		/// Checks whether a viking repairs a tool before its next swing - when the swing would leave it under
		/// ToolRepairReserve of its durability, or it's broken
		/// </summary>
		/// <param name="usesDurability">Whether the tool wears down</param>
		/// <param name="durability">Its durability</param>
		/// <param name="max">Its full durability</param>
		/// <param name="wear">How much a swing wears it down</param>
		/// <returns>True when it does</returns>
		internal static bool RepairsBeforeSwing(bool usesDurability, float durability, float max, float wear)
		{
			if (!usesDurability || max <= 0f)
			{
				return(false);
			}
			return(durability <= 0f || durability - wear < max * ToolRepairReserve);
		}

		/// <summary>
		/// Works out how many of something it plants with a viking takes from the chests as it sets out to tend the
		/// fields - its share (see SeedShare) of what the spots to plant take past what the crops to harvest give, less
		/// what it already carries
		/// </summary>
		/// <param name="needed">How many the spots to plant take, those harvested and planted again included</param>
		/// <param name="harvestGives">How many the crops to harvest give</param>
		/// <param name="carried">How many it carries for planting</param>
		/// <param name="sharing">How many vikings plant those spots, itself included</param>
		/// <returns>How many it takes, never less than none</returns>
		internal static int SeedsToTake(int needed, int harvestGives, int carried, int sharing)
		{
			return(Mathf.Max(0, SeedShare(needed - harvestGives, sharing) - carried));
		}

		/// <summary>
		/// The least a viking sharing the planting takes from the chests at once while the spots take that many, so the
		/// last few spots aren't a walk to the chest each
		/// </summary>
		internal const int SeedShareLeast = 20;

		/// <summary>
		/// Works out one viking's share of what some spots take to plant, when several plant them - an even part, rounded
		/// up, but at least SeedShareLeast, and never more than the spots take
		/// </summary>
		/// <param name="wanted">How many the spots take</param>
		/// <param name="sharing">How many vikings plant them, itself included</param>
		/// <returns>Its share, never less than none</returns>
		internal static int SeedShare(int wanted, int sharing)
		{
			int share = Mathf.CeilToInt(wanted / (float)Mathf.Max(1, sharing));
			return(Mathf.Max(0, Mathf.Min(wanted, Mathf.Max(SeedShareLeast, share))));
		}

		/// <summary>
		/// Checks whether a viking plants the spot of a crop it just harvested before it harvests on - with a cultivator
		/// that works in its pack, or one it can get. Otherwise it goes on to the next ripe crop
		/// </summary>
		/// <param name="noCultivator">Whether it already failed to get a cultivator for this job</param>
		/// <param name="holds">Whether it holds a cultivator that isn't broken</param>
		/// <param name="canGet">Works out whether it can get one it can plant with, asked only when that decides it, as
		/// it looks through the village's chests</param>
		/// <returns>True when it does</returns>
		internal static bool ReplantsNow(bool noCultivator, bool holds, System.Func<bool> canGet)
		{
			return(!noCultivator && (holds || canGet()));
		}

		/// <summary>
		/// Finds which of some spots a point stands on - the nearest within a distance of it, seen from above
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="point">The point</param>
		/// <param name="reach">How near the point has to be to a spot, in meters</param>
		/// <returns>The spot's index, or -1 when none is near enough</returns>
		internal static int NearestSpot(List<FarmPlots.Spot> spots, Vector3 point, float reach)
		{
			int nearest = -1;
			float nearestDistance = reach;
			for (int i = 0; i < spots.Count; i++)
			{
				float distance = Utils.DistanceXZ(spots[i].Position, point);
				if (distance <= nearestDistance)
				{
					nearest = i;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the spot of the village's fields a crop it harvests grows on, to plant it again right after - not a
		/// vine's, which goes on growing, a spot the viking leaves to others (see LeavesSpot), one the Harvest Festival
		/// leaves (see FestivalLeaves), one where the heat would kill it (see FarmFields.TooHot), or in a city one outside
		/// today's quarter while it keeps to today's (see PlantsAnyQuarter)
		/// </summary>
		/// <param name="look">What was seen of the village's fields</param>
		/// <param name="point">Where the crop stands</param>
		/// <param name="spot">Set to the spot</param>
		/// <returns>True when it plants the spot again</returns>
		private bool ReplantSpot(FieldLook look, Vector3 point, out FarmPlots.Spot spot)
		{
			spot = default(FarmPlots.Spot);
			bool found = false;
			if (village.IsCity())
			{
				foreach (CityFarms.FieldRecord field in CityFields.Fields(village))
				{
					Crops.Crop fieldCrop = Crops.Find(field.Crop);
					if (CityFields.SpotAt(field, point, fieldCrop != null && fieldCrop.SeedSapling != null, out spot))
					{
						found = !CityFields.LeftToday(village, spot.Position, false, false, PlantsAnyQuarter());
						break;
					}
				}
			}
			else
			{
				FarmPlots.Plot plot = FarmFields.PlotAt(look.Plots, point);
				List<FarmPlots.Spot> spots = ((plot != null) ? FarmPlots.Spots(plot) : null);
				int index = ((spots != null) ? NearestSpot(spots, point, CropOnSpot) : -1);
				if (index >= 0)
				{
					spot = spots[index];
					found = true;
				}
			}
			if (!found)
			{
				return(false);
			}
			Crops.Crop crop = Crops.Find(spot.Crop);
			return(crop != null && !crop.Vine && !LeavesSpot(spot, CityFieldWork.Works(TendsFlaxOnly(), false)) && !FestivalLeaves(spot.Position) && !FarmFields.TooHot(spot));
		}

		/// <summary>
		/// How much a plant raises Farming, the way a pick does
		/// </summary>
		private const float PlantSkill = 1f;

		/// <summary>
		/// When the viking next looks for work in the fields, by Time.time
		/// </summary>
		private float nextFarmCheck;

		/// <summary>
		/// What was last seen of a village's fields - whether it has any to work, its plots (none in a city, whose fields
		/// are its own, see CityFields), the spots with nothing growing or something growing on ground that isn't tilled,
		/// which won't grow until it is - in a city, those of today's quarter - how many of each thing it holds back to
		/// plant every spot of its fields with (see FieldHeld), and when the look at it started, by Time.time. In a city,
		/// also today's quarter, the spots like that outside it, which are planted after today's (see PlantsAnyQuarter),
		/// and when the look at those started, by Time.time. Untilled holds the spots of both lists seen with something
		/// growing, which only need their ground tilled again, by SpotKey
		/// </summary>
		private class FieldLook
		{
			public float At;
			public bool Any;
			public List<FarmPlots.Plot> Plots;
			public List<FarmPlots.Spot> Empty;
			public Dictionary<string, int> Held;
			public int Ready = -1;
			public List<FarmPlots.Spot> Other;
			public float OtherAt;
			public HashSet<Vector3Int> Untilled;
		}

		/// <summary>
		/// Gets the key a spot of the fields is known by - where it stands, to the nearest 10 centimeters - as it's
		/// claimed and noted in what was seen of the fields (see FieldLook.Untilled)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The key</returns>
		private static Vector3Int SpotKey(FarmPlots.Spot spot)
		{
			return(Vector3Int.RoundToInt(spot.Position * 10f));
		}

		/// <summary>
		/// What was last seen of each village's fields, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, FieldLook> fieldLooks = new Dictionary<ZDOID, FieldLook>();

		/// <summary>
		/// How often a city's fields outside today's quarter are looked at for spots with nothing growing, in seconds
		/// </summary>
		private const float OtherLookInterval = 60f;

		/// <summary>
		/// How many of a city's spots a look at its fields goes through in a frame (see LookAtCityFields)
		/// </summary>
		private const int ScanSpotsPerFrame = 150;

		/// <summary>
		/// A look at a city's fields under way, spread over frames (see LookAtCityFields) - what's seen so far, whether
		/// it takes in the quarters outside today's, where it has got to, what notes each spot it goes through, and the
		/// frame it last went on in
		/// </summary>
		private class FieldScan
		{
			public FieldLook Look;
			public bool Others;
			public CityFields.ScanCursor Cursor = new CityFields.ScanCursor();
			public System.Action<FarmPlots.Spot, bool> Visit;
			public int Frame = -1;
		}

		/// <summary>
		/// The looks at each city's fields under way, by its anchor's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, FieldScan> fieldScans = new Dictionary<ZDOID, FieldScan>();

		/// <summary>
		/// What each city holds back to plant every spot of its fields with (see CountReserve), by its anchor's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, Dictionary<string, int>> cityReserves = new Dictionary<ZDOID, Dictionary<string, int>>();

		/// <summary>
		/// Forgets what was seen of each village's fields, the looks at a city's under way, what each city holds back for
		/// its fields and the pickables in each village's fields, as the world is left or the mod is turned off
		/// </summary>
		internal static void ForgetFieldLooks()
		{
			fieldPickables.Clear();
			fieldLooks.Clear();
			fieldScans.Clear();
			cityReserves.Clear();
		}

		/// <summary>
		/// Forgets what a city holds back for its fields and the look at them under way, as its fields change
		/// </summary>
		/// <param name="id">The city's anchor's ZDO</param>
		internal static void ForgetReserve(ZDOID id)
		{
			cityReserves.Remove(id);
			fieldScans.Remove(id);
		}

		/// <summary>
		/// Starts what's seen of a village's fields, with nothing seen yet
		/// </summary>
		/// <returns>What's seen</returns>
		private static FieldLook NewLook()
		{
			return(new FieldLook { At = Time.time, Plots = new List<FarmPlots.Plot>(), Empty = new List<FarmPlots.Spot>(), Held = new Dictionary<string, int>(), Other = new List<FarmPlots.Spot>(), OtherAt = -1f, Untilled = new HashSet<Vector3Int>() });
		}

		/// <summary>
		/// Looks at a village's fields, or gets what was seen of them in the last FieldLookInterval seconds - a city's
		/// over several frames, giving what was seen before until the new look is done (see LookAtCityFields)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What was seen</returns>
		private static FieldLook LookAtFields(Village village)
		{
			if (fieldLooks.TryGetValue(village.Zdo.m_uid, out FieldLook known) && Time.time - known.At < FieldLookInterval)
			{
				return(known);
			}
			if (village.IsCity())
			{
				return(LookAtCityFields(village, known));
			}
			long start = PerfLog.Start();
			FieldLook look = NewLook();
			look.Plots = FarmPlots.Of(village.Zdo);
			look.Any = (look.Plots.Count > 0);
			foreach (FarmPlots.Plot plot in look.Plots)
			{
				bool loaded = ZoneSystem.instance.IsZoneLoaded(plot.Center);
				foreach (FarmPlots.Spot spot in FarmPlots.Spots(plot))
				{
					LookAtSpot(look, spot, loaded);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "fields: look at a village's", start);
			fieldLooks[village.Zdo.m_uid] = look;
			return(look);
		}

		/// <summary>
		/// Looks at the quarter of a city's fields that's ready today (see CityFields), and every OtherLookInterval
		/// seconds at the other quarters too, for spots with nothing growing - one left empty while no one was near, or
		/// barley harvested beside today's quarter while the city was low on food - and holds back what every spot of
		/// its fields takes, whatever is growing on it, so the city never runs out of what it plants with (see
		/// CountReserve). The look goes through ScanSpotsPerFrame spots a frame, today's quarter first, giving what was
		/// seen before until it's done, so a city's many spots don't all take their time in one frame - all at once when
		/// nothing was seen before
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="known">What was seen of its fields before, or null</param>
		/// <returns>What was seen</returns>
		private static FieldLook LookAtCityFields(Village village, FieldLook known)
		{
			ZDOID id = village.Zdo.m_uid;
			int ready = CityFields.ReadyToday(village);
			List<FarmPlots.Spot>[] spots = CityFields.QuarterSpots(village);
			if (spots == null || ready < 0)
			{
				fieldScans.Remove(id);
				FieldLook none = NewLook();
				if (spots != null)
				{
					none.Held = CityReserve(id, spots);
				}
				fieldLooks[id] = none;
				return(none);
			}
			// A look started on another day starts over, since today's quarter comes first
			if (!fieldScans.TryGetValue(id, out FieldScan scan) || scan.Look.Ready != ready)
			{
				scan = StartScan(known, ready);
				fieldScans[id] = scan;
			}
			else if (known != null && scan.Frame == Time.frameCount)
			{
				return(known);
			}
			long start = PerfLog.Start();
			scan.Frame = Time.frameCount;
			bool done = CityFields.StepScan(spots, ready, scan.Others, scan.Cursor, ((known == null) ? int.MaxValue : ScanSpotsPerFrame), scan.Visit);
			if (done)
			{
				fieldScans.Remove(id);
				scan.Look.Held = CityReserve(id, spots);
				fieldLooks[id] = scan.Look;
			}
			PerfLog.End(PerfLog.FindGroup, "fields: look at a city's", start);
			return(done ? scan.Look : known);
		}

		/// <summary>
		/// Starts a look at a city's fields - taking in the quarters outside today's when they were last looked at
		/// OtherLookInterval seconds ago or more, or on another day, and otherwise keeping what was seen of them, which
		/// of them only need tilling included
		/// </summary>
		/// <param name="known">What was seen of its fields before, or null</param>
		/// <param name="ready">Today's ready quarter</param>
		/// <returns>The look</returns>
		private static FieldScan StartScan(FieldLook known, int ready)
		{
			FieldLook look = NewLook();
			look.Any = true;
			look.Ready = ready;
			bool others = (known == null || known.OtherAt < 0f || known.Ready != ready || Time.time - known.OtherAt >= OtherLookInterval);
			if (others)
			{
				look.OtherAt = Time.time;
			}
			else
			{
				look.Other = known.Other;
				look.OtherAt = known.OtherAt;
				foreach (FarmPlots.Spot spot in known.Other)
				{
					Vector3Int key = SpotKey(spot);
					if (known.Untilled.Contains(key))
					{
						look.Untilled.Add(key);
					}
				}
			}
			return(new FieldScan { Look = look, Others = others, Visit = (FarmPlots.Spot spot, bool today) => LookAtCitySpot(look, spot, today) });
		}

		/// <summary>
		/// Notes a spot of a city's fields as one to plant when its ground is loaded and it needs planting (see
		/// NoteNeedsPlanting) - with today's quarter's, or with those outside it. One where the heat would kill its crop
		/// waits for a shield generator's dome (see FarmFields.TooHot)
		/// </summary>
		/// <param name="look">What's seen, added to</param>
		/// <param name="spot">The spot</param>
		/// <param name="today">Whether it's in today's quarter</param>
		private static void LookAtCitySpot(FieldLook look, FarmPlots.Spot spot, bool today)
		{
			if (ZoneSystem.instance.IsZoneLoaded(spot.Position) && !FarmFields.TooHot(spot))
			{
				NoteNeedsPlanting(look, (today ? look.Empty : look.Other), spot);
			}
		}

		/// <summary>
		/// Notes a spot of the fields as one to plant when it needs planting - nothing growing on it, or something growing
		/// on ground that isn't tilled, which won't grow until it is and only needs its ground tilled again (see
		/// FieldLook.Untilled)
		/// </summary>
		/// <param name="look">What's seen, added to</param>
		/// <param name="spots">The list of what's seen it goes in</param>
		/// <param name="spot">The spot</param>
		private static void NoteNeedsPlanting(FieldLook look, List<FarmPlots.Spot> spots, FarmPlots.Spot spot)
		{
			bool growing = FarmFields.Growing(spot);
			if (growing && FarmFields.Tilled(spot.Position))
			{
				return;
			}
			if (growing)
			{
				look.Untilled.Add(SpotKey(spot));
			}
			spots.Add(spot);
		}

		/// <summary>
		/// Notes the spot of a village's fields as one to plant when its ground is loaded and it needs planting (see
		/// NoteNeedsPlanting), and what it's planted with toward what's held back for them
		/// </summary>
		/// <param name="look">What's seen, added to</param>
		/// <param name="spot">The spot</param>
		/// <param name="loaded">Whether its ground is loaded</param>
		private static void LookAtSpot(FieldLook look, FarmPlots.Spot spot, bool loaded)
		{
			string cost = PlantCost(spot, out int amount);
			AddHeld(look.Held, cost, amount);
			if (loaded)
			{
				NoteNeedsPlanting(look, look.Empty, spot);
			}
		}

		/// <summary>
		/// Checks whether the viking has or can get what a spot is planted with, working it out only once for each
		/// thing - a look through every spot with nothing growing asks for the same few things again and again
		/// </summary>
		/// <param name="cost">The prefab name of what the spot is planted with</param>
		/// <param name="known">What's been worked out so far, by prefab name, added to</param>
		/// <param name="check">Works out whether the viking has or can get something</param>
		/// <returns>True when it has or can get it</returns>
		internal static bool CanPlantWith(string cost, Dictionary<string, bool> known, System.Func<string, bool> check)
		{
			if (!known.TryGetValue(cost, out bool has))
			{
				has = check(cost);
				known[cost] = has;
			}
			return(has);
		}

		/// <summary>
		/// Looks up how a crop grows by its name, for CountReserve
		/// </summary>
		private static readonly System.Func<string, Crops.Growth> growthOfCrop = (string crop) => Crops.GrowthOf(Crops.Find(crop));

		/// <summary>
		/// Counts what planting some spots of the fields takes toward what's held back for them - each spot's crop's seeds,
		/// or the crop itself for a spot that grows seeds (see SpotCost)
		/// </summary>
		/// <param name="held">How many of each thing are held back, by prefab name, added to</param>
		/// <param name="spots">The spots</param>
		/// <param name="growthOf">Looks up how a crop grows by its name, giving null for one that isn't known</param>
		internal static void CountHeld(Dictionary<string, int> held, List<FarmPlots.Spot> spots, System.Func<string, Crops.Growth> growthOf)
		{
			foreach (FarmPlots.Spot spot in spots)
			{
				string cost = SpotCost(growthOf(spot.Crop), spot.Seed, out int amount);
				AddHeld(held, cost, amount);
			}
		}

		/// <summary>
		/// Counts what planting every spot of a city's fields takes, in every quarter and whatever is growing on it - the
		/// reserve the city holds back so it never runs out of what it plants with (see CountHeld)
		/// </summary>
		/// <param name="byQuarter">The city's spots, by quarter (see CityFields.SpotsByQuarter)</param>
		/// <param name="growthOf">Looks up how a crop grows by its name, giving null for one that isn't known</param>
		/// <returns>How many of each thing are held back, by prefab name</returns>
		internal static Dictionary<string, int> CountReserve(List<FarmPlots.Spot>[] byQuarter, System.Func<string, Crops.Growth> growthOf)
		{
			Dictionary<string, int> reserve = new Dictionary<string, int>();
			foreach (List<FarmPlots.Spot> spots in byQuarter)
			{
				CountHeld(reserve, spots, growthOf);
			}
			return(reserve);
		}

		/// <summary>
		/// Gets what a city holds back to plant every spot of its fields with (see CountReserve), worked out once until
		/// its fields change (see ForgetReserve) - callers only read it
		/// </summary>
		/// <param name="id">The city's anchor's ZDO</param>
		/// <param name="byQuarter">The city's spots, by quarter (see CityFields.QuarterSpots)</param>
		/// <returns>How many of each thing are held back, by prefab name</returns>
		private static Dictionary<string, int> CityReserve(ZDOID id, List<FarmPlots.Spot>[] byQuarter)
		{
			if (!cityReserves.TryGetValue(id, out Dictionary<string, int> reserve))
			{
				reserve = CountReserve(byQuarter, growthOfCrop);
				cityReserves[id] = reserve;
			}
			return(reserve);
		}

		/// <summary>
		/// Adds what planting a spot takes to what's held back for the fields
		/// </summary>
		/// <param name="held">How many of each thing are held back, by prefab name, added to</param>
		/// <param name="cost">The prefab name of what planting it takes, or null when that isn't known</param>
		/// <param name="amount">How many</param>
		private static void AddHeld(Dictionary<string, int> held, string cost, int amount)
		{
			if (cost == null)
			{
				return;
			}
			held.TryGetValue(cost, out int before);
			held[cost] = before + amount;
		}

		/// <summary>
		/// Works out what a village holds back in its chests to plant its fields with, so its seed plants always have a
		/// carrot or onion to grow from and its barley something to sow, rather than all of it going into meals, being
		/// eaten or ground - as many of a thing as all its spots planted with it take, whatever is growing on them (see
		/// LookAtSpot and LookAtCityFields)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The prefab name of what a spot is planted with</param>
		/// <returns>How many, or 0 for something no spot takes</returns>
		internal static int FieldHeld(Village village, string item)
		{
			return((item != null && LookAtFields(village).Held.TryGetValue(item, out int held)) ? held : 0);
		}

		/// <summary>
		/// For the test log, counts a village's spots of the fields that need planting with something (see FieldLook.Empty)
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The prefab name of what they're planted with</param>
		/// <returns>How many</returns>
		private static int UnplantedFor(Village village, string item)
		{
			int count = 0;
			foreach (FarmPlots.Spot spot in LookAtFields(village).Empty)
			{
				if (PlantCost(spot, out int _) == item)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks whether the village's chests hold no more of a food than its fields hold back for planting (see
		/// FieldHeld), so the vikings leave it for the fields rather than eat it or cook with it
		/// </summary>
		/// <param name="item">The food's prefab name</param>
		/// <returns>True when the fields need all the chests hold</returns>
		private bool FieldsNeed(string item)
		{
			int held = FieldHeld(village, item);
			return(held > 0 && FrameStored(item) <= held);
		}

		/// <summary>
		/// How much of each food the chests the viking may use held when FieldsNeed counted them, by prefab name, and the
		/// frame they were counted in
		/// </summary>
		private readonly Dictionary<string, int> frameStored = new Dictionary<string, int>();
		private int frameStoredAt = -1;

		/// <summary>
		/// Counts how much of a food the chests the viking may use hold (see Stored), once a frame for each food - a
		/// viking choosing what to eat asks for every stack it might eat in every chest
		/// </summary>
		/// <param name="item">The food's prefab name</param>
		/// <returns>How many</returns>
		private int FrameStored(string item)
		{
			if (Time.frameCount != frameStoredAt)
			{
				frameStored.Clear();
				frameStoredAt = Time.frameCount;
			}
			if (!frameStored.TryGetValue(item, out int stored))
			{
				stored = Stored(item, UsableChests());
				frameStored[item] = stored;
			}
			return(stored);
		}

		/// <summary>
		/// Finds work for the viking in the village's fields by day - or at any hour for a city's Farmer working late (see
		/// workingLate) - a few vikings of the village at a time - something
		/// grown to harvest, or a spot with nothing growing to plant when the village has a cultivator it can plant with
		/// (see FieldToolReady) and what the spot is planted with. Short of what a spot is planted with, it goes out for
		/// it instead, foraging the wild plants that give it (see GatherFor)
		/// </summary>
		/// <returns>The job, or null when there's nothing it can do in the fields</returns>
		private Job FindFarmWork()
		{
			if (Time.time < nextFarmCheck || ((IsNight() || IsDusk()) && !workingLate) || OtherDoing(FarmingKey))
			{
				return(null);
			}
			nextFarmCheck = Time.time + FarmCheckInterval;
			if (FarmWorkHere(out string missing))
			{
				return(new FarmJob(this));
			}
			return(GatherFor(missing));
		}

		/// <summary>
		/// Checks whether the viking only tends the flax in the fields - harvesting it, then planting its spots - a
		/// city's Weaver
		/// </summary>
		/// <returns>True when it does</returns>
		private bool TendsFlaxOnly()
		{
			return(village != null && village.IsCity() && CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Weaver);
		}

		/// <summary>
		/// Works out which crops of the fields the viking works now - only the flax for a city's Weaver (see
		/// TendsFlaxOnly), and all but the flax for one working late (see CityFieldWork.Works)
		/// </summary>
		/// <param name="asLate">True to look as one working late would</param>
		/// <returns>The crops</returns>
		private CityFieldWork.Part FieldWork(bool asLate = false)
		{
			return(CityFieldWork.Works(TendsFlaxOnly(), asLate || workingLate));
		}

		/// <summary>
		/// Checks whether the viking leaves a spot of the fields alone, its crop not among those it works
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="part">The crops it works (see FieldWork)</param>
		/// <returns>True when it does</returns>
		private static bool LeavesSpot(FarmPlots.Spot spot, CityFieldWork.Part part)
		{
			return(!CityFieldWork.Takes(part, spot.Crop));
		}

		/// <summary>
		/// Checks whether the viking has work in the village's fields - something grown to harvest, or a spot with nothing
		/// growing to plant when the village has a cultivator it can plant with and what the spot is planted with - only
		/// among the crops it works (see FieldWork), and in a city, a spot to plant in any quarter (see PlantsAnyQuarter)
		/// </summary>
		/// <param name="missing">Set to the first thing a spot is planted with that the village is short of, or null</param>
		/// <param name="todayOnly">True to look as for working late - only at a city's quarter for today, leaving out the
		/// flax, the harvest a Farm Guard leaves to the Farmers until it works late included (see
		/// LeavesHarvestToFarmers)</param>
		/// <returns>True when it has</returns>
		private bool FarmWorkHere(out string missing, bool todayOnly = false)
		{
			missing = null;
			FieldLook look = LookAtFields(village);
			if (!look.Any)
			{
				return(false);
			}
			if (AnyHarvest(look, -1, todayOnly))
			{
				return(true);
			}
			bool anyQuarter = PlantsAnyQuarter(todayOnly);
			if ((look.Empty.Count == 0 && !(anyQuarter && look.Other.Count > 0)) || !FieldToolReady(CultivatorPrefab, out bool _))
			{
				return(false);
			}
			CityFieldWork.Part part = FieldWork(todayOnly);
			Dictionary<string, bool> available = new Dictionary<string, bool>();
			return(PlantableSpot(look, look.Empty, part, available, ref missing) || (anyQuarter && PlantableSpot(look, look.Other, part, available, ref missing)));
		}

		/// <summary>
		/// Checks whether one of some spots of the fields with nothing growing is one the viking can plant - not one it
		/// or the Harvest Festival leaves, nor one too far from the Farmers it guards (see
		/// NearGuarded), and one it has or the chests hold what it's planted with
		/// </summary>
		/// <param name="look">What was seen of the village's fields</param>
		/// <param name="spots">The spots</param>
		/// <param name="part">The crops it works (see FieldWork)</param>
		/// <param name="available">Whether it has or the chests hold each thing a spot is planted with, by prefab name,
		/// added to (see CanPlantWith)</param>
		/// <param name="missing">Set to the first thing a spot is planted with that the village is short of, when it's
		/// still null</param>
		/// <returns>True when one is</returns>
		private bool PlantableSpot(FieldLook look, List<FarmPlots.Spot> spots, CityFieldWork.Part part, Dictionary<string, bool> available, ref string missing)
		{
			System.Func<string, bool> canGet = (string item) => CarriedCraft(item) > 0 || ChestWithCraft(item) != null || CityHas(() => ChestWithCraft(item) != null);
			List<Vector3> guarded = GuardedPoints();
			foreach (FarmPlots.Spot spot in spots)
			{
				string cost = PlantCost(spot, out int _);
				if (cost == null || LeavesSpot(spot, part) || AcrossPortal(spot.Position) || FestivalLeaves(spot.Position) || !NearGuarded(spot.Position, guarded))
				{
					continue;
				}
				// A plant on ground that isn't tilled only needs its ground tilled again
				if (look.Untilled.Contains(SpotKey(spot)) || CanPlantWith(cost, available, canGet))
				{
					return(true);
				}
				missing = (missing ?? cost);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking plants a city's spots with nothing growing in any quarter, today's first, rather
		/// than only today's - unless it's working late, which keeps to today's quarter. Harvests keep to today's quarter
		/// either way (see CityFields.WorkedToday)
		/// </summary>
		/// <param name="todayOnly">True when only today's quarter counts anyway, as for working late</param>
		/// <returns>True when it does</returns>
		private bool PlantsAnyQuarter(bool todayOnly = false)
		{
			return(!todayOnly && !workingLate);
		}

		/// <summary>
		/// Finds work in the fields for the vv_job console command, without waiting out FarmCheckInterval
		/// </summary>
		/// <returns>The job, or null when there's nothing it can do in the fields</returns>
		private Job ForcedFarm()
		{
			nextFarmCheck = 0f;
			return(FindFarmWork());
		}

		/// <summary>
		/// Checks whether the viking has a tool to work the fields with - its own, one it carries for a chest, which it
		/// takes back (see ReclaimCarriedTool), or one in a chest it may use, even one another viking or a player has
		/// open, which it waits for (see ItemRun), that isn't broken, or a broken one the village's workbench or forge can
		/// repair (see FindRepairStation) - leaving the chests' scythes and cultivators set aside for a city's Farmers,
		/// Farm Guards and Weaver to them (see LeavesToolToKeepers)
		/// </summary>
		/// <param name="prefab">The tool's prefab name, like CultivatorPrefab or ScythePrefab</param>
		/// <param name="broken">Set to true when there are such tools, but every one is broken and no station it can use
		/// repairs them</param>
		/// <returns>True when it has one to work with</returns>
		private bool FieldToolReady(string prefab, out bool broken)
		{
			broken = false;
			List<ItemDrop.ItemData> tools = ChestFieldTools(prefab);
			ItemDrop.ItemData own = (OwnTool(prefab) ?? ToolCarriedForChest(prefab));
			if (own != null)
			{
				tools.Insert(0, own);
			}
			else if (LeavesToolToKeepers(prefab, tools.Count))
			{
				return(false);
			}
			if (CityHas(() => ChestFieldTools(prefab).Exists(UnbrokenTool)))
			{
				return(true);
			}
			if (tools.Count == 0)
			{
				return(false);
			}
			if (tools.Exists(UnbrokenTool) || FindRepairStation(tools[0]) != null)
			{
				return(true);
			}
			broken = true;
			return(false);
		}

		/// <summary>
		/// Checks whether a tool isn't broken
		/// </summary>
		/// <param name="item">The tool</param>
		/// <returns>True when it isn't</returns>
		private static bool UnbrokenTool(ItemDrop.ItemData item)
		{
			return(!item.m_shared.m_useDurability || item.m_durability > 0f);
		}

		/// <summary>
		/// Lists the tools to work the fields with that the village's loaded chests hold, leaving out the chests it
		/// couldn't get to lately and, in each chest, as many as other vikings at work are on their way to take (see
		/// ToolClaims) - the most durable, which they take first (see TakeTool)
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>The tools</returns>
		private List<ItemDrop.ItemData> ChestFieldTools(string prefab)
		{
			List<ItemDrop.ItemData> tools = new List<ItemDrop.ItemData>();
			foreach (Container chest in ((village != null) ? SideChests() : new List<Container>()))
			{
				if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || Avoided(chest.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				List<ItemDrop.ItemData> held = chest.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => IsFieldTool(item, prefab) && !VikingItems.IsCarried(item));
				int claimed = held.Count - UnclaimedTools(chest, (ItemDrop.ItemData item) => IsFieldTool(item, prefab), prefab);
				if (claimed > 0)
				{
					held.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => b.m_durability.CompareTo(a.m_durability));
					held.RemoveRange(0, Mathf.Min(claimed, held.Count));
				}
				tools.AddRange(held);
			}
			return(tools);
		}

		/// <summary>
		/// Checks whether an item is a tool to work the fields with, by its prefab name
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool IsFieldTool(ItemDrop.ItemData item, string prefab)
		{
			return(item.m_dropPrefab != null && item.m_dropPrefab.name == prefab);
		}

		/// <summary>
		/// Checks whether an item is a cultivator or a scythe, the tools a viking works the fields with
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsFarmTool(ItemDrop.ItemData item)
		{
			return(IsFieldTool(item, CultivatorPrefab) || IsFieldTool(item, ScythePrefab));
		}

		/// <summary>
		/// Checks whether a city viking that doesn't keep a farm tool through its workday, like one farming for the day,
		/// leaves the chests' scythes or cultivators to those they're set aside for - the Farmers and Farm Guards short of
		/// one and the Weaver (see CityTools.HeldBackFor, Reserved and LeftToKeepers)
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="inChests">How many of it the chests it may take from hold</param>
		/// <returns>True when it leaves them</returns>
		private bool LeavesToolToKeepers(string prefab, int inChests)
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid() || IsTraveler())
			{
				return(false);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (!CityTools.HeldBackFor(profession, prefab))
			{
				return(false);
			}
			return(CityTools.LeftToKeepers(inChests, ToolsReserved(prefab)));
		}

		/// <summary>
		/// Works out how many of the chests' scythes or cultivators are set aside for the city's Farmers and Farm Guards
		/// short of one and its Weaver (see CityTools.Reserved), from its vikings loaded here
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <returns>How many</returns>
		private int ToolsReserved(string prefab)
		{
			int keepersWithout = KeepersWithoutTool(prefab, out bool weaver, out int weaverHolds);
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			return(CityTools.Reserved(prefab, keepersWithout, weaver, weaverHolds, (plan != null) ? plan.Farms.Count : 0));
		}

		/// <summary>
		/// Counts the city's vikings loaded here that keep a farm tool through their workday (see CityTools.Keeps) and
		/// hold none of it - in their pack, in their hands or carried for a chest, broken or not - and how many of it its
		/// Weaver holds
		/// </summary>
		/// <param name="prefab">The tool's prefab name</param>
		/// <param name="weaver">Set to whether the city has a Weaver loaded here, other than the viking itself</param>
		/// <param name="weaverHolds">Set to how many of the tool the Weaver holds</param>
		/// <returns>How many keepers hold none</returns>
		private int KeepersWithoutTool(string prefab, out bool weaver, out int weaverHolds)
		{
			int count = 0;
			weaver = false;
			weaverHolds = 0;
			foreach (Character other in village.Vikings())
			{
				Humanoid keeper = other as Humanoid;
				if (keeper == null || keeper == humanoid || keeper.IsDead() || keeper.m_nview == null || !keeper.m_nview.IsValid())
				{
					continue;
				}
				CityProfessions.Profession profession = CityProfessions.Of(keeper.m_nview.GetZDO());
				bool isWeaver = (profession == CityProfessions.Profession.Weaver);
				if (!isWeaver && !CityTools.Keeps(profession, prefab))
				{
					continue;
				}
				int holds = keeper.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab && !VikingItems.IsProp(item)).Count;
				if (isWeaver)
				{
					weaver = true;
					weaverHolds += holds;
				}
				else if (holds == 0)
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Gets what planting a spot takes - its crop's seeds, or the crop itself for a spot that grows seeds
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="amount">Set to how many</param>
		/// <returns>The prefab name, or null when the crop isn't known</returns>
		private static string PlantCost(FarmPlots.Spot spot, out int amount)
		{
			return(SpotCost(Crops.GrowthOf(Crops.Find(spot.Crop)), spot.Seed, out amount));
		}

		/// <summary>
		/// Gets what planting a spot of a crop takes - its seeds, or the crop itself for a spot that grows seeds
		/// </summary>
		/// <param name="growth">How the crop grows, or null when it isn't known</param>
		/// <param name="seed">Whether the spot grows seeds</param>
		/// <param name="amount">Set to how many</param>
		/// <returns>The prefab name, or null when the crop isn't known</returns>
		internal static string SpotCost(Crops.Growth growth, bool seed, out int amount)
		{
			amount = 0;
			if (growth == null)
			{
				return(null);
			}
			if (seed && growth.SeedCost != null)
			{
				amount = growth.SeedCostAmount;
				return(growth.SeedCost);
			}
			amount = growth.CostAmount;
			return(growth.Cost);
		}

		/// <summary>
		/// Checks whether a point stands in the village's fields - inside one of its plots, or in a city, among the
		/// plants of one of its own fields (see CityFields.CropAt)
		/// </summary>
		/// <param name="look">What was seen of the village's fields</param>
		/// <param name="point">The point</param>
		/// <param name="city">Whether the village is a city</param>
		/// <returns>True when it does</returns>
		private bool InFields(FieldLook look, Vector3 point, bool city)
		{
			return(city ? CityFields.CropAt(village, point) != null : FarmFields.PlotAt(look.Plots, point) != null);
		}

		/// <summary>
		/// Checks whether a scythe's swing clears away a plant so its spot can be planted again - one in the village's
		/// fields that isn't healthy, in a city only in today's quarter (see CityFields.WorkedToday). A plant with no
		/// room to grow is left, since a crop grown beside it crowds it until that crop is picked, and the game's status
		/// is only looked at again once the game's slow-update loop next reaches the plant (see Plant.SUpdate)
		/// </summary>
		/// <param name="look">What was seen of the village's fields</param>
		/// <param name="plant">The plant</param>
		/// <param name="crowded">Set to true for an unhealthy plant in the fields left because it has no room to grow</param>
		/// <returns>True when it clears it</returns>
		private bool ClearsUnhealthy(FieldLook look, global::Plant plant, out bool crowded)
		{
			crowded = false;
			global::Plant.Status status = plant.GetStatus();
			Vector3 point = plant.transform.position;
			bool city = village.IsCity();
			if (status == global::Plant.Status.Healthy || !InFields(look, point, city) || (city && CityFields.LeftToday(village, point, false, false, false)))
			{
				return(false);
			}
			crowded = (status == global::Plant.Status.NoSpace);
			return(!crowded);
		}

		/// <summary>
		/// Finds the nearest thing grown in the village's fields to harvest - a crop ready to pick, or berries on a
		/// vine - that no other viking is after and the viking has room to carry, with a chest that has room for it. In a
		/// city, the Farmers harvest, the Weaver its flax, a Farm Guard while it works late, near the Farmers it guards
		/// (see NearGuarded), and one who took up Farmer for the day only once the Farmers' work time is half over (see
		/// LeavesHarvestToFarmers), and only today's quarter of the fields (see CityFields) - on the Harvest Festival's
		/// morning only its onions and barley (see FestivalLeaves), and working late all but the flax (see FieldWork)
		/// </summary>
		/// <param name="look">What was seen of the village's fields (see LookAtFields)</param>
		/// <param name="farm">The only city farm it harvests on (see HomeFarm), or -1 for any</param>
		/// <param name="asLate">True to look as one working late would, for one starting to</param>
		/// <param name="part">The only crops it looks for, of those it works, or null for all it works</param>
		/// <param name="any">True to stop at the first it could harvest rather than the nearest (see AnyHarvest)</param>
		/// <returns>The pickable, or null when there's none</returns>
		private Pickable FindHarvest(FieldLook look, int farm = -1, bool asLate = false, CityFieldWork.Part? part = null, bool any = false)
		{
			long start = PerfLog.Start();
			HarvestRules rules = RulesForHarvest(look, asLate);
			if (rules == null)
			{
				return(null);
			}
			rules.Part = (part ?? rules.Part);
			Pickable nearest = null;
			float nearestDistance = float.MaxValue;
			List<Vector3> guarded = GuardedPoints();
			Vector3 from = transform.position;
			foreach (FieldPickable crop in PickablesInFields(rules))
			{
				float distance = Vector3.Distance(crop.Point, from);
				if (distance >= nearestDistance || (farm >= 0 && crop.Farm != farm) || !NearGuarded(crop.Point, guarded) || !Harvests(rules, crop, out ItemDrop.ItemData _))
				{
					continue;
				}
				nearest = crop.Pickable;
				nearestDistance = distance;
				if (any)
				{
					break;
				}
			}
			PerfLog.End(PerfLog.FindGroup, "fields: look for a harvest", start);
			return(nearest);
		}

		/// <summary>
		/// Checks whether the village's fields have anything for the viking to harvest (see FindHarvest), without looking
		/// for the nearest
		/// </summary>
		/// <param name="look">What was seen of the village's fields (see LookAtFields)</param>
		/// <param name="farm">The only city farm it harvests on (see HomeFarm), or -1 for any</param>
		/// <param name="asLate">True to look as one working late would, for one starting to</param>
		/// <returns>True when they have</returns>
		private bool AnyHarvest(FieldLook look, int farm = -1, bool asLate = false)
		{
			return(FindHarvest(look, farm, asLate, null, true) != null);
		}

		/// <summary>
		/// A pickable in a village's fields, with what stays the same about it - its ZNetView, where it stands, the prefab
		/// name of what it gives, and in a city, its field's crop, its quarter of the field and the farm it's on, or null
		/// and -1 in any other village. Berries on a city's vine are in no quarter, -1 (see CityVines)
		/// </summary>
		private class FieldPickable
		{
			public Pickable Pickable;
			public ZNetView View;
			public Vector3 Point;
			public string Gives;
			public string Crop;
			public int Quarter;
			public int Farm;
		}

		/// <summary>
		/// The pickables loaded in a village's fields, ripe or not, when the loaded pickables were last listed (see
		/// PickablesInFields) - when that was, the city's fields or the village's plots they were looked for in, and every
		/// pickable looked at in those so far, with null for one outside them, so only new ones are placed again
		/// </summary>
		private class FieldPickables
		{
			public float ListedAt = -1f;
			public object Fields;
			public readonly List<FieldPickable> Inside = new List<FieldPickable>();
			public readonly Dictionary<Pickable, FieldPickable> Known = new Dictionary<Pickable, FieldPickable>();
		}

		/// <summary>
		/// The pickables in each village's fields, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, FieldPickables> fieldPickables = new Dictionary<ZDOID, FieldPickables>();

		/// <summary>
		/// How many pickables a village's list knows, past twice those loaded, before it forgets them all, as those gone
		/// are never taken out one by one
		/// </summary>
		private const int KnownPickablesSpare = 256;

		/// <summary>
		/// Lists the pickables in the village's fields for all its vikings to look through, listed again whenever the
		/// loaded pickables are (see ListLoaded) - some may have been picked or destroyed since, so each is checked before
		/// it's used (see Harvests)
		/// </summary>
		/// <param name="rules">What decides what the viking harvests, for the village's fields</param>
		/// <returns>The pickables, not to be changed</returns>
		private List<FieldPickable> PickablesInFields(HarvestRules rules)
		{
			List<Pickable> loaded = LoadedPickables();
			object fields = (rules.City ? (object)rules.Fields : rules.Look.Plots);
			if (!fieldPickables.TryGetValue(village.Zdo.m_uid, out FieldPickables list))
			{
				list = new FieldPickables();
				fieldPickables[village.Zdo.m_uid] = list;
			}
			if (list.ListedAt == loadedListedAt && ReferenceEquals(list.Fields, fields))
			{
				return(list.Inside);
			}
			long start = PerfLog.Start();
			if (!ReferenceEquals(list.Fields, fields) || list.Known.Count > loaded.Count * 2 + KnownPickablesSpare)
			{
				list.Known.Clear();
			}
			list.ListedAt = loadedListedAt;
			list.Fields = fields;
			list.Inside.Clear();
			foreach (Pickable pickable in loaded)
			{
				if (pickable == null)
				{
					continue;
				}
				if (!list.Known.TryGetValue(pickable, out FieldPickable crop))
				{
					crop = PlaceInFields(rules, pickable);
					list.Known[pickable] = crop;
				}
				if (crop != null)
				{
					list.Inside.Add(crop);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "fields: list the pickables in them", start);
			return(list.Inside);
		}

		/// <summary>
		/// Works out where in the village's fields a pickable stands
		/// </summary>
		/// <param name="rules">What decides what the viking harvests, for the village's fields</param>
		/// <param name="pickable">The pickable</param>
		/// <returns>The pickable with its place, or null when it's outside the fields or gives nothing</returns>
		private FieldPickable PlaceInFields(HarvestRules rules, Pickable pickable)
		{
			if (pickable == null || pickable.m_nview == null || pickable.m_itemPrefab == null)
			{
				return(null);
			}
			Vector3 point = pickable.transform.position;
			int quarter = -1;
			string gives = PrefabNames.Of(pickable.m_itemPrefab);
			string crop = (rules.City ? CityFields.CropAt(rules.Fields, point, out quarter) : null);
			if (rules.City && CityVines.Bears(CityVines.Of(village), gives, point))
			{
				crop = CityVines.Crop;
				quarter = -1;
			}
			else if (rules.City ? quarter < 0 : !InFields(rules.Look, point, false))
			{
				return(null);
			}
			return(new FieldPickable { Pickable = pickable, View = pickable.m_nview, Point = point, Gives = gives, Crop = crop, Quarter = quarter, Farm = FarmOf(point) });
		}

		/// <summary>
		/// What decides whether the viking harvests something in the village's fields now (see Harvests) - what was seen
		/// of them, whether it's a city, and if so its fields and today's ready quarter, whether it's low on food, which
		/// crops the viking works (see FieldWork), and the chests it may use, with how many of each thing they take in all,
		/// by prefab name, once that's been worked out (see RoomPastOthers). Gives holds what the viking gets from each
		/// thing it may pick, by its prefab and how many a pick gives, or null for one there's no room for (see
		/// GivesWithRoom) - only until it picks something, which changes what it carries
		/// </summary>
		private class HarvestRules
		{
			public FieldLook Look;
			public bool City;
			public List<CityFarms.FieldRecord> Fields;
			public int Ready;
			public bool FoodLow;
			public CityFieldWork.Part Part;
			public List<Container> Chests;
			public readonly Dictionary<string, int> Room = new Dictionary<string, int>();
			public readonly Dictionary<(GameObject Prefab, int Amount), ItemDrop.ItemData> Gives = new Dictionary<(GameObject Prefab, int Amount), ItemDrop.ItemData>();
		}

		/// <summary>
		/// Gets what a pickable gives when the viking has room to carry it and the chests have room for it, past what the
		/// other vikings bring there (see RoomPastOthers), or only room to carry it when the chests aren't known (see
		/// HarvestChests) - worked out once for each thing, as every ripe crop asks (see HarvestRules.Gives)
		/// </summary>
		/// <param name="rules">What decides what it harvests, which keeps the answers</param>
		/// <param name="pickable">The pickable</param>
		/// <returns>What it gives, which callers only read, or null when there's no room for it</returns>
		private ItemDrop.ItemData GivesWithRoom(HarvestRules rules, Pickable pickable)
		{
			int amount = ForageAmount(pickable);
			(GameObject Prefab, int Amount) key = (pickable.m_itemPrefab, amount);
			if (rules.Gives.TryGetValue(key, out ItemDrop.ItemData gives))
			{
				return(gives);
			}
			gives = ItemOf(PrefabNames.Of(pickable.m_itemPrefab));
			if (gives != null)
			{
				ItemDrop.ItemData load = gives.Clone();
				load.m_stack = CarriedLootOf(load) + amount;
				if (CarryRoom(load, CarryLoot) < amount || (rules.Chests != null && (!RoomPastOthers(rules, load) || !AnyHasRoom(load, rules.Chests))))
				{
					gives = null;
				}
			}
			rules.Gives[key] = gives;
			return(gives);
		}

		/// <summary>
		/// Checks whether the chests the viking may use take what it harvests past what the village's other vikings are
		/// already carrying there (see LootWithOthers) - the chests' room looked at once for each thing, as it stays the
		/// same through a swing of the scythe that picks many crops
		/// </summary>
		/// <param name="rules">What decides what it harvests, which keeps the chests' room</param>
		/// <param name="load">What it harvests, all it would then carry of it in one stack</param>
		/// <returns>True when they do, or when no other viking carries any</returns>
		private bool RoomPastOthers(HarvestRules rules, ItemDrop.ItemData load)
		{
			string name = PrefabNames.Of(load);
			int coming = LootWithOthers(name);
			if (coming <= 0)
			{
				return(true);
			}
			if (!rules.Room.TryGetValue(name, out int room))
			{
				room = LootRoom(load, rules.Chests, int.MaxValue);
				rules.Room[name] = room;
			}
			return(room - coming >= load.m_stack);
		}

		/// <summary>
		/// Works out what decides whether the viking harvests something in the village's fields now (see Harvests)
		/// </summary>
		/// <param name="look">What was seen of the village's fields (see LookAtFields)</param>
		/// <param name="asLate">True to look as one working late would, for one starting to</param>
		/// <returns>The rules, or null when it harvests nothing - the fields have nothing to work, or it leaves the harvest
		/// to its city's Farmers (see LeavesHarvestToFarmers)</returns>
		private HarvestRules RulesForHarvest(FieldLook look, bool asLate = false)
		{
			bool city = village.IsCity();
			if (!look.Any || (city && LeavesHarvestToFarmers(asLate)))
			{
				return(null);
			}
			return(new HarvestRules { Look = look, City = city, Fields = CityFields.Fields(village), Ready = CityFields.ReadyToday(village), FoodLow = (city && FoodLow(village)), Part = FieldWork(asLate), Chests = HarvestChests() });
		}

		/// <summary>
		/// Checks whether a city viking leaves the harvest, which raises the Farming skill, to its city's Farmers - a Farm
		/// Guard until it works late, harvesting with the spare scythe beside the Farmers then, and one who took up Farmer
		/// for the day until the Farmers' work time is half over (see CitySchedule.WorkHalfOver), so the Farmers get the
		/// harvest first - but not one helping with the Harvest Festival's morning (see FestivalCropsOnly)
		/// </summary>
		/// <param name="asLate">True to look as one working late would, for one starting to</param>
		/// <returns>True when it does</returns>
		private bool LeavesHarvestToFarmers(bool asLate = false)
		{
			CityProfessions.Profession own = CityProfessions.Of(nview.GetZDO());
			if (own == CityProfessions.Profession.FarmGuard)
			{
				return(!asLate && !workingLate);
			}
			if (own == CityProfessions.Profession.Farmer || own == CityProfessions.Profession.Weaver || FestivalCropsOnly() || EnvMan.instance == null)
			{
				return(false);
			}
			return(!CitySchedule.WorkHalfOver(CityProfessions.Profession.Farmer, CityProfessions.Shift.Morning, EnvMan.instance.GetDayFraction() * 24f));
		}

		/// <summary>
		/// Checks whether the viking harvests a pickable - a crop ready to pick in the village's fields, or berries on a
		/// vine, that no other viking is after and the viking has room to carry, with a chest that has room for it and
		/// room in the chests past what the other vikings bring there (see RoomPastOthers), among the crops it
		/// works, and in a city only today's quarter of the fields (see CityFields) - on the Harvest Festival's morning
		/// only its onions and barley (see FestivalLeaves)
		/// </summary>
		/// <param name="rules">What decides it (see RulesForHarvest)</param>
		/// <param name="crop">The pickable, with its place in the fields (see PlaceInFields), or null for one outside
		/// them</param>
		/// <param name="gives">Set to what picking it gives, or null when it doesn't harvest it</param>
		/// <returns>True when it does</returns>
		private bool Harvests(HarvestRules rules, FieldPickable crop, out ItemDrop.ItemData gives)
		{
			gives = null;
			if (crop == null || !CityFieldWork.Takes(rules.Part, crop.Gives) || AcrossPortal(crop.Point))
			{
				return(false);
			}
			// A city harvests only the quarter of its fields that's ready today, and while it's low on food, the barley
			// beside it (see CityFields)
			if (rules.City && (!CityFields.HarvestedToday(crop.Crop, crop.Quarter, rules.Ready, rules.FoodLow) || (FestivalCropsOnly() && !CityFestival.WorksCrop(crop.Crop))))
			{
				return(false);
			}
			if (crop.Pickable == null || crop.View == null || !crop.View.IsValid() || !crop.Pickable.CanBePicked())
			{
				return(false);
			}
			ZDOID id = crop.View.GetZDO().m_uid;
			if (Avoided(id))
			{
				return(false);
			}
			ItemDrop.ItemData item = GivesWithRoom(rules, crop.Pickable);
			if (item == null || HeldByOther(id))
			{
				return(false);
			}
			gives = item;
			return(true);
		}

		/// <summary>
		/// Tending the village's fields by day - setting out with the scythe, the cultivator and what it plants with (see
		/// GetReady), then harvesting what's grown the way a player does, each swing of the scythe harvesting every crop
		/// around where it lands the way a player's scythe does (see Swept), or else picking each by hand, the bonus from
		/// Farming included either way, and planting each harvested spot again right after (see QueueReplant). Once
		/// nothing's left to harvest, it plants each spot with nothing growing the way a player's cultivator does,
		/// swinging it at the spot - tilling it first when its ground has lost its tilling - which uses up what it's
		/// planted with, from what it carries for planting, then what it harvested, then a chest, and wears the
		/// cultivator down. A cultivator or scythe is repaired at the forge before a swing would wear it out (see
		/// RepairsFirst), and it plants nothing while every cultivator is broken and no station can repair one, and
		/// harvests by hand while every scythe is. What it harvests is put away as loot once the planting is done or its
		/// pack is full - it repairs its tools at the forge, then puts them and what's left back in a chest, all but the
		/// tools a city's Farmer or Farm Guard keeps through its workday (see CityTools.Keeps), which it keeps even worn
		/// or broken, to repair rather than take another
		/// </summary>
		private class FarmJob : Job
		{
			private Pickable harvest;
			private ZDOID harvestId;
			private FarmPlots.Spot? planting;
			private Vector3Int plantingKey;
			private Container chest;
			private ItemRun cultivatorRun;
			private readonly ToolRepair repair;

			/// <summary>
			/// The farm a city's Farmer or Farm Guard works first (see HomeFarm), or -1 for any other viking, who keeps to
			/// no farm
			/// </summary>
			private readonly int homeFarm;

			/// <summary>
			/// The farm whose flax it turned to once the other crops were done, and finishes before looking at them again
			/// (see CityFieldWork.FinishesFlax), or -1 for none
			/// </summary>
			private int flaxFarm = -1;

			/// <summary>
			/// Getting ready to set out (see GetReady) - whether it's ready, whether it has looked at what it needs, whether
			/// it takes the scythe and the cultivator, whether it couldn't get a cultivator, so it only harvests, and how many
			/// of each thing it plants with it means to carry, by prefab name, with the next of them it gets
			/// </summary>
			private bool ready;
			private bool planned;
			private bool wantsScythe;
			private bool wantsCultivator;
			private bool noCultivator;
			private readonly List<KeyValuePair<string, int>> startSeeds = new List<KeyValuePair<string, int>>();
			private int startSeed;

			/// <summary>
			/// The spots of the crops it harvested, to plant again before it harvests on (see QueueReplant), each with
			/// when it was harvested, by Time.time, and when the spot it's planting was harvested, or -1 for a spot that
			/// had nothing growing
			/// </summary>
			private readonly List<KeyValuePair<FarmPlots.Spot, float>> replants = new List<KeyValuePair<FarmPlots.Spot, float>>();
			private float plantingHarvested = -1f;

			/// <summary>
			/// Getting and keeping the scythe it harvests with - its run to the chest holding one, its repair, whether it
			/// harvests by hand for the rest of the job, with no scythe it can get or use, whether its last swing missed
			/// what it was harvesting, which it then picks by hand, and whether it's done repairing each tool as it finishes
			/// </summary>
			private ItemRun scytheRun;
			private Container scytheChest;
			private readonly ToolRepair scytheRepair;
			private bool byHand;
			private bool swingMissed;
			private bool cultivatorFinished;
			private bool scytheFinished;

			/// <summary>
			/// Until when it works on with a worn cultivator or scythe it couldn't repair before trying again, in Time.time
			/// seconds (see RepairsFirst)
			/// </summary>
			private float cultivatorRetryAt = -1f;
			private float scytheRetryAt = -1f;

			/// <summary>
			/// Whether it's done working the fields and repairs its tools before putting things away (see Finish), whether
			/// its pack is too full to take what a spot is planted with, and how many harvests and plantings it has done
			/// </summary>
			private bool finishing;
			private bool packFull;
			private int done;
			private float actAt = -1f;
			private float hitAt = -1f;
			private float nextSwing;
			private float nextRenew;

			/// <summary>
			/// Whether it stopped to eat while working late (see FinishToEat)
			/// </summary>
			private bool toEat;

			/// <summary>
			/// For the log, whether the job began - a job left to an NPC viking before it began (see NPCFirst) isn't
			/// written - how many spots it planted, whether it picked any spot to plant, the chest it went to for a
			/// cultivator, why it last gave up on a spot (see GiveUpSpot), and why it stopped with its short form for the
			/// totals (see Stop)
			/// </summary>
			private bool begun;
			private int planted;
			private bool triedPlanting;
			private Container cultivatorChest;
			private string spotWhy;
			private string stopWhy;
			private string stopKey;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public FarmJob(VillageLife owner) : base(owner)
			{
				repair = new ToolRepair(owner);
				scytheRepair = new ToolRepair(owner);
				homeFarm = owner.HomeFarm();
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and what it's at</returns>
			public override string Describe()
			{
				if (harvest != null)
				{
					return("Tend the fields (harvesting " + harvest.m_itemPrefab.name + ")");
				}
				return((planting != null) ? "Tend the fields (planting " + planting.Value.Crop + (planting.Value.Seed ? " seeds" : "") + ")" : "Tend the fields");
			}

			/// <summary>
			/// Lists the city's Farm order while it's planting a spot
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				if (harvest == null && planting != null)
				{
					orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Farm });
				}
			}

			/// <summary>
			/// Notes that the viking is tending the fields, so only a few vikings of the village do at once
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(FarmingKey, true);
				nextRenew = Time.time + ClaimRenew;
				begun = true;
			}

			/// <summary>
			/// Gets ready (see GetReady), then harvests what's grown, planting each harvested spot again right after, then
			/// plants the spots with nothing growing, until there's nothing left to do, its pack is too full to take what a
			/// spot is planted with, it's dusk or the Harvest Festival's morning in the fields is over (see
			/// CityFestival.FieldsEndHour) - then repairs the cultivator at the forge when it's worn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done and the cultivator repaired, the cultivator can't be repaired, or it's night -
			/// though a city's Farmer working late (see workingLate) carries on through dusk and night until it stops to eat
			/// (see FinishToEat)</returns>
			public override bool Tick(float dt)
			{
				if (toEat)
				{
					return(true);
				}
				bool late = life.workingLate;
				if (IsNight() && !late)
				{
					Stop("night", "night fell");
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(FarmingKey, true);
					if (cultivatorRun != null)
					{
						cultivatorRun.Renew();
					}
					if (scytheRun != null)
					{
						scytheRun.Renew();
					}
				}
				bool festivalOver = (life.FestivalCropsOnly() && EnvMan.instance.GetDayFraction() * 24f >= CityFestival.FieldsEndHour);
				if (!finishing && ((IsDusk() && !late) || festivalOver))
				{
					if (IsDusk() && !late)
					{
						Stop("dusk", "dusk came");
					}
					else
					{
						Stop("festival's morning over", "the Harvest Festival's morning in the fields ended");
					}
					FinishWork();
				}
				if (!finishing && !ready)
				{
					ready = GetReady(dt);
					return(false);
				}
				if (!finishing && (packFull || (harvest == null && planting == null && !PickNext())))
				{
					FinishWork();
				}
				if (finishing)
				{
					return(Finish(dt));
				}
				return((harvest != null) ? Harvest(dt) : Plant(dt));
			}

			/// <summary>
			/// Stops working the fields, letting go of what it was harvesting or planting, to repair its tools and put
			/// things away (see Finish)
			/// </summary>
			private void FinishWork()
			{
				finishing = true;
				ReleaseHarvest();
				NextSpot();
				replants.Clear();
			}

			/// <summary>
			/// Ends the job on its next tick so a viking working late can eat (see EatWhileLate) - it keeps the tools it
			/// keeps through its work time, which working late counts as (see KeepOrPutAway)
			/// </summary>
			internal void FinishToEat()
			{
				toEat = true;
				Stop("stopped to eat while working late", "it stopped to eat while working late");
			}

			/// <summary>
			/// Gets what it works the fields with before it sets out (see PlanReady) - the scythe when it harvests a crop a
			/// scythe harvests, the cultivator when it plants a spot, and enough of what the spots it plants take, so it
			/// isn't back and forth to the chests. Without a cultivator it can get it only harvests
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has all it gets</returns>
			private bool GetReady(float dt)
			{
				if (!planned)
				{
					planned = true;
					PlanReady();
				}
				if (wantsScythe && !byHand && life.OwnTool(ScythePrefab) == null)
				{
					GetScythe(dt);
					return(false);
				}
				if (!wantsCultivator || noCultivator)
				{
					return(true);
				}
				if (life.OwnTool(CultivatorPrefab) == null)
				{
					if (GetCultivator(dt, out bool failed) && failed)
					{
						noCultivator = true;
					}
					return(false);
				}
				while (startSeed < startSeeds.Count)
				{
					KeyValuePair<string, int> seeds = startSeeds[startSeed];
					int carried = life.CarriedCraft(seeds.Key);
					if (carried >= seeds.Value || Fetch(dt, seeds.Key, seeds.Value - carried))
					{
						startSeed++;
						chest = null;
						actAt = -1f;
						continue;
					}
					return(false);
				}
				return(true);
			}

			/// <summary>
			/// Works out what it gets before it sets out (see GetReady) - whether it harvests a crop a scythe harvests,
			/// whether it plants any spot, those of the crops it harvests included (see ReplantSpot) and in a city those
			/// outside today's quarter (see PlantsAnyQuarter), and its share of how many of each thing those spots take
			/// that the crops it harvests don't give, less what it carries (see SeedsToTake and SharesPlanting) - only on
			/// its own farm, when it has one with work left (see WorkFarm)
			/// </summary>
			private void PlanReady()
			{
				long start = PerfLog.Start();
				FieldLook look = LookAtFields(life.village);
				Dictionary<string, int> needed = new Dictionary<string, int>();
				Dictionary<string, int> gives = new Dictionary<string, int>();
				CityFieldWork.Part part = life.FieldWork();
				int farm = WorkFarm(look, part);
				PlanSpots(look.Empty, part, needed, farm);
				if (life.PlantsAnyQuarter())
				{
					PlanSpots(look.Other, part, needed, farm);
				}
				HarvestRules rules = life.RulesForHarvest(look);
				if (rules != null)
				{
					foreach (FieldPickable crop in life.PickablesInFields(rules))
					{
						if ((farm >= 0 && crop.Farm != farm) || !life.Harvests(rules, crop, out ItemDrop.ItemData _))
						{
							continue;
						}
						wantsScythe |= crop.Pickable.m_harvestable;
						AddHeld(gives, crop.Gives, ForageAmount(crop.Pickable));
						if (!life.ReplantSpot(look, crop.Point, out FarmPlots.Spot spot))
						{
							continue;
						}
						string cost = PlantCost(spot, out int amount);
						if (cost != null)
						{
							wantsCultivator = true;
							AddHeld(needed, cost, amount);
						}
					}
				}
				bool wanted = wantsCultivator;
				wantsCultivator &= life.FieldToolReady(CultivatorPrefab, out bool _);
				if (TestLog.On && wanted && !wantsCultivator && life.OwnTool(CultivatorPrefab) == null && life.LeavesToolToKeepers(CultivatorPrefab, life.ChestFieldTools(CultivatorPrefab).Count))
				{
					TestLog.Count("Farm jobs leaving the chests' cultivators to the Farmers, Farm Guards and Weaver, by profession", CityProfessions.Name(CityProfessions.Of(life.nview.GetZDO())));
				}
				// What waits for last is taken last too, so the pack has room for the rest first
				foreach (CityFieldWork.Part turn in CityFieldWork.Turns(life.village.IsCity(), part))
				{
					foreach (KeyValuePair<string, int> entry in needed)
					{
						if (!CityFieldWork.Takes(turn, entry.Key))
						{
							continue;
						}
						gives.TryGetValue(entry.Key, out int given);
						int carried = life.CarriedCraft(entry.Key);
						int take = SeedsToTake(entry.Value, given, carried, life.SharesPlanting(entry.Key, farm));
						if (take > 0)
						{
							startSeeds.Add(new KeyValuePair<string, int>(entry.Key, carried + take));
						}
					}
				}
				TestLog.Count("Farm jobs setting out, by what they take", (wantsScythe ? "scythe, " : "") + (wantsCultivator ? "cultivator, " : "") + ((wantsCultivator && startSeeds.Count > 0) ? "seeds" : "no seeds"));
				PerfLog.End(PerfLog.FindGroup, "fields: plan setting out", start);
			}

			/// <summary>
			/// Works out which farm it sets out to work - its own (see HomeFarm) while that has a crop to harvest or a spot
			/// to plant for it, or else any
			/// </summary>
			/// <param name="look">What was seen of the village's fields</param>
			/// <param name="part">The crops it works (see FieldWork)</param>
			/// <returns>The farm's index, or -1 for any</returns>
			private int WorkFarm(FieldLook look, CityFieldWork.Part part)
			{
				if (homeFarm < 0)
				{
					return(-1);
				}
				if (HasSpotOn(look.Empty, part) || (life.PlantsAnyQuarter() && HasSpotOn(look.Other, part)) || life.AnyHarvest(look, homeFarm))
				{
					return(homeFarm);
				}
				return(-1);
			}

			/// <summary>
			/// Checks whether any of some spots with nothing growing is on its own farm and one it plants
			/// </summary>
			/// <param name="spots">The spots</param>
			/// <param name="part">The crops it works (see FieldWork)</param>
			/// <returns>True when one is</returns>
			private bool HasSpotOn(List<FarmPlots.Spot> spots, CityFieldWork.Part part)
			{
				return(spots.Exists((FarmPlots.Spot spot) => PlantCost(spot, out int _) != null && !LeavesSpot(spot, part) && !life.FestivalLeaves(spot.Position) && life.OnFarm(spot.Position, homeFarm)));
			}

			/// <summary>
			/// Works out which farm it takes what it plants with for - the one the spot it's planting is on, or else its own
			/// </summary>
			/// <returns>The farm's index, or -1 for none</returns>
			public int FetchFarm()
			{
				return((planting != null) ? life.FarmOf(planting.Value.Position) : homeFarm);
			}

			/// <summary>
			/// Checks whether it plants in this job, so it shares what the spots take with the others planting them (see
			/// SharesPlanting) - until it's finishing, and not when it only harvests, with nothing to plant or no
			/// cultivator it can get
			/// </summary>
			/// <returns>True when it does, or before it has looked at what it needs</returns>
			public bool Plants()
			{
				return(!finishing && !noCultivator && (!planned || wantsCultivator || planting != null));
			}

			/// <summary>
			/// Adds what some spots with nothing growing take to what it means to carry, leaving out those it or the
			/// Harvest Festival leaves, and those off the farm it works, and notes that it takes the
			/// cultivator when there are any
			/// </summary>
			/// <param name="spots">The spots</param>
			/// <param name="part">The crops it works (see FieldWork)</param>
			/// <param name="needed">How many of each thing it plants with the spots take, by prefab name, added to</param>
			/// <param name="farm">The farm it works (see WorkFarm), or -1 for every spot</param>
			private void PlanSpots(List<FarmPlots.Spot> spots, CityFieldWork.Part part, Dictionary<string, int> needed, int farm)
			{
				foreach (FarmPlots.Spot spot in spots)
				{
					string cost = PlantCost(spot, out int amount);
					if (cost == null || LeavesSpot(spot, part) || life.FestivalLeaves(spot.Position) || !life.OnFarm(spot.Position, farm))
					{
						continue;
					}
					wantsCultivator = true;
					AddHeld(needed, cost, amount);
				}
			}

			/// <summary>
			/// Gets a cultivator - taking back one it carries for a chest (see ReclaimCarriedTool), or else from the nearest
			/// chest holding one, unless it leaves them to a city's Farmers, Farm Guards and Weaver (see
			/// LeavesToolToKeepers) - noting for the log why it couldn't
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="failed">Set to true when it can't get one</param>
			/// <returns>True once it has one, or can't get one</returns>
			private bool GetCultivator(float dt, out bool failed)
			{
				failed = false;
				if (life.OwnTool(CultivatorPrefab) != null)
				{
					return(true);
				}
				if (cultivatorRun == null)
				{
					if (life.ReclaimCarriedTool(CultivatorPrefab) != null)
					{
						return(true);
					}
					int inChests = life.ChestFieldTools(CultivatorPrefab).Count;
					if (life.LeavesToolToKeepers(CultivatorPrefab, inChests))
					{
						if (TestLog.On || Player.m_debugMode)
						{
							Stop("cultivators left to the Farmers", "the chests' " + inChests + " cultivators are left to the " + life.ToolsReserved(CultivatorPrefab) + " set aside for the Farmers and Farm Guards holding none and the Weaver");
						}
						failed = true;
						return(true);
					}
					Container store = FieldToolChest(CultivatorPrefab);
					if (store == null)
					{
						if (TestLog.On || Player.m_debugMode)
						{
							Stop("no cultivator", "no chest it may use holds a cultivator - the village's " + life.DescribeHolders(CultivatorPrefab));
						}
						failed = true;
						return(true);
					}
					cultivatorChest = store;
					cultivatorRun = new ItemRun(life, store, (ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == CultivatorPrefab, CultivatorPrefab, null, !life.village.IsCity());
				}
				if (cultivatorRun.Tick(dt, out ItemDrop.ItemData _) && life.OwnTool(CultivatorPrefab) == null)
				{
					if (TestLog.On || Player.m_debugMode)
					{
						// What went wrong at the chest comes first, as for the scythe (see GetScythe)
						string left = (cultivatorRun.Missed ?? life.ChestLeftOut(cultivatorChest, out string _));
						string chestName = ((cultivatorChest != null) ? Utils.GetPrefabName(cultivatorChest.gameObject) + " at " + Coords.Of(cultivatorChest.transform.position, "F1") : "its chest, now gone");
						Stop("couldn't get the cultivator, " + (cultivatorRun.MissedKind ?? "no miss noted"), "it didn't get the cultivator from " + chestName + " - " + (left ?? "the chest is one it may use, so its walk there or taking it failed") + ", " + Utils.DistanceXZ(life.transform.position, (cultivatorChest != null) ? cultivatorChest.transform.position : life.transform.position).ToString("F1") + "m from it");
					}
					failed = true;
					return(true);
				}
				return(life.OwnTool(CultivatorPrefab) != null);
			}

			/// <summary>
			/// Repairs the cultivator and then the scythe at the forge once the work is done, each when it's worn, so they
			/// go back in a chest whole (see FinishTool)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once each is repaired, needs no repair, or can't be repaired</returns>
			private bool Finish(float dt)
			{
				if (!cultivatorFinished)
				{
					cultivatorFinished = FinishTool(dt, CultivatorPrefab, "cultivator", repair);
					if (!cultivatorFinished)
					{
						return(false);
					}
				}
				if (!scytheFinished)
				{
					scytheFinished = FinishTool(dt, ScythePrefab, "scythe", scytheRepair);
				}
				return(scytheFinished);
			}

			/// <summary>
			/// Repairs a tool it worked the fields with at the forge, when it's worn - writing to the log why, when it goes
			/// back worn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="prefab">The tool's prefab name</param>
			/// <param name="name">What it's called, for the log, like "cultivator"</param>
			/// <param name="toolRepair">The tool's repair</param>
			/// <returns>True once it's repaired, needs no repair, can't be repaired or the viking holds none</returns>
			private bool FinishTool(float dt, string prefab, string name, ToolRepair toolRepair)
			{
				ItemDrop.ItemData tool = life.OwnTool(prefab);
				if (tool == null || !tool.m_shared.m_useDurability || tool.m_durability >= tool.GetMaxDurability())
				{
					return(true);
				}
				if (toolRepair.Tick(dt, tool, out bool gaveUp))
				{
					return(true);
				}
				if (gaveUp)
				{
					TestLog.Count(char.ToUpperInvariant(name[0]) + name.Substring(1) + "s put away worn, by why", toolRepair.GaveUpKey);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + (life.KeepsFarmTool(prefab) ? " keeps its " + name + " worn" : " puts its " + name + " away worn") + " at " + Mathf.RoundToInt(tool.m_durability / tool.GetMaxDurability() * 100f) + "% - " + toolRepair.GaveUpWhy);
					}
				}
				return(gaveUp);
			}

			/// <summary>
			/// Repairs a tool at the forge before its next swing when the swing would wear it under its reserve, or it's
			/// broken (see RepairsBeforeSwing), so it never breaks in the viking's hands. A worn one it couldn't repair -
			/// its walk to the forge failed, say - it works on with, trying again after ToolRepairRetry seconds, writing to
			/// the log why and counting it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="tool">The tool</param>
			/// <param name="name">What it's called, for the log, like "cultivator"</param>
			/// <param name="toolRepair">The tool's repair</param>
			/// <param name="retryAt">Until when it works on before trying again, in Time.time seconds, set when it couldn't
			/// repair a worn one</param>
			/// <param name="brokenGaveUp">Set to true when the tool is broken and it couldn't repair it</param>
			/// <returns>True while it's repairing the tool, so it doesn't swing it yet</returns>
			private bool RepairsFirst(float dt, ItemDrop.ItemData tool, string name, ToolRepair toolRepair, ref float retryAt, out bool brokenGaveUp)
			{
				brokenGaveUp = false;
				bool broken = (tool.m_shared.m_useDurability && tool.m_durability <= 0f);
				if (!broken && (Time.time < retryAt || !RepairsBeforeSwing(tool)))
				{
					return(false);
				}
				if (toolRepair.Tick(dt, tool, out bool gaveUp))
				{
					return(false);
				}
				if (!gaveUp)
				{
					return(true);
				}
				if (broken)
				{
					brokenGaveUp = true;
					return(true);
				}
				// A failed walk to the forge mustn't read as a failed walk to the spot it works next
				life.moveFailed = false;
				retryAt = Time.time + ToolRepairRetry;
				TestLog.Count("Worn farm tools worked on unrepaired, by why", name + ", " + toolRepair.GaveUpKey);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + " works on with its " + name + " at " + Mathf.RoundToInt(tool.m_durability / tool.GetMaxDurability() * 100f) + "%, trying the forge again in " + ToolRepairRetry.ToString("F0") + "s - " + toolRepair.GaveUpWhy);
				}
				return(false);
			}

			/// <summary>
			/// Picks what to do next - the nearest spot it harvested to plant again (see PickReplant), then on its own farm
			/// (see HomeFarm), and only once that has nothing left for it on the city's other farms, the nearest thing grown
			/// to harvest, or else the nearest spot with nothing growing that it has or can get what to plant it with
			/// (see PickOn) - claiming it. Once it has turned to a farm's flax, it finishes that first (see
			/// CityFieldWork.FinishesFlax)
			/// </summary>
			/// <returns>False when there's nothing left to do</returns>
			private bool PickNext()
			{
				if (PickReplant())
				{
					return(true);
				}
				FieldLook look = LookAtFields(life.village);
				bool plants = false;
				if (CityFieldWork.FinishesFlax(life.FieldWork(), flaxFarm) && PickCrops(look, flaxFarm, CityFieldWork.Part.Flax, ref plants))
				{
					return(true);
				}
				flaxFarm = -1;
				if (PickOn(look, homeFarm, out plants))
				{
					return(true);
				}
				if (homeFarm >= 0 && PickOn(look, -1, out plants))
				{
					TestLog.Count("Farm work on another farm than their own, by profession", CityProfessions.Name(CityProfessions.Of(life.nview.GetZDO())));
					return(true);
				}
				if (plants && planted == 0 && (TestLog.On || Player.m_debugMode))
				{
					StopNoSpot(look);
				}
				return(false);
			}

			/// <summary>
			/// Picks what to do next on a farm among the crops it works, in their turns - in a city the flax once the other
			/// crops there have nothing left for it to harvest or plant (see CityFieldWork.Turns) - claiming it and noting
			/// the farm whose flax it turned to
			/// </summary>
			/// <param name="look">What was seen of the village's fields</param>
			/// <param name="farm">The city farm it keeps to, or -1 for any</param>
			/// <param name="plants">Set to whether it could plant, having a cultivator</param>
			/// <returns>True when it picked something</returns>
			private bool PickOn(FieldLook look, int farm, out bool plants)
			{
				plants = false;
				foreach (CityFieldWork.Part turn in CityFieldWork.Turns(life.village.IsCity(), life.FieldWork()))
				{
					if (!PickCrops(look, farm, turn, ref plants))
					{
						continue;
					}
					if (turn == CityFieldWork.Part.Flax)
					{
						flaxFarm = life.FarmOf((harvest != null) ? harvest.transform.position : planting.Value.Position);
					}
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Picks the nearest thing grown to harvest on a farm, or else the nearest spot there with nothing growing that it
			/// has or can get what to plant it with, while it has or the village has a cultivator it can plant with (see
			/// FieldToolReady) - claiming it. In a city, today's quarter comes first, then the rest (see PlantsAnyQuarter)
			/// </summary>
			/// <param name="look">What was seen of the village's fields</param>
			/// <param name="farm">The city farm it keeps to, or -1 for any</param>
			/// <param name="part">The crops it picks among</param>
			/// <param name="plants">Set to true when it could plant, having a cultivator</param>
			/// <returns>True when it picked something</returns>
			private bool PickCrops(FieldLook look, int farm, CityFieldWork.Part part, ref bool plants)
			{
				harvest = life.FindHarvest(look, farm, false, part);
				if (harvest != null)
				{
					harvestId = harvest.m_nview.GetZDO().m_uid;
					Claim(harvestId);
					actAt = -1f;
					return(true);
				}
				if (noCultivator)
				{
					return(false);
				}
				if (!life.FieldToolReady(CultivatorPrefab, out bool broken))
				{
					if (TestLog.On || Player.m_debugMode)
					{
						if (broken)
						{
							Stop("broken cultivator, no station to repair it", "every cultivator it may use is broken and no workbench or forge it can use repairs one");
						}
						else
						{
							Stop("no cultivator", "it carries no cultivator and no chest it may use holds one - the village's " + life.DescribeHolders(CultivatorPrefab));
						}
					}
					return(false);
				}
				plants = true;
				// Today's quarter comes first, and a city plants the rest after it
				Dictionary<string, bool> available = new Dictionary<string, bool>();
				PickSpot(look, look.Empty, part, farm, available);
				if (planting == null && life.PlantsAnyQuarter())
				{
					PickSpot(look, look.Other, part, farm, available);
				}
				plantingHarvested = -1f;
				hitAt = -1f;
				if (planting != null)
				{
					triedPlanting = true;
				}
				return(planting != null);
			}

			/// <summary>
			/// Picks the nearest of some spots with nothing growing that it has or can get what to plant it with, claiming it
			/// - only of the crops it picks among, and not one the Harvest Festival leaves, nor one off the farm it keeps to
			/// or too far from the Farmers it guards (see NearGuarded). A spot seen with something growing only needs
			/// tilling, which takes nothing
			/// </summary>
			/// <param name="look">What was seen of the village's fields</param>
			/// <param name="spots">The spots</param>
			/// <param name="part">The crops it picks among</param>
			/// <param name="farm">The city farm it keeps to, or -1 for any</param>
			/// <param name="available">Whether it has or can get each thing a spot is planted with, by prefab name, added
			/// to (see CanPlantWith)</param>
			private void PickSpot(FieldLook look, List<FarmPlots.Spot> spots, CityFieldWork.Part part, int farm, Dictionary<string, bool> available)
			{
				float nearest = float.MaxValue;
				System.Func<string, bool> hasToPlant = HasToPlant;
				List<Vector3> guarded = life.GuardedPoints();
				foreach (FarmPlots.Spot spot in spots)
				{
					string cost = PlantCost(spot, out int _);
					Vector3Int key = SpotKey(spot);
					float distance = Utils.DistanceXZ(spot.Position, life.transform.position);
					if (cost == null || distance >= nearest || LeavesSpot(spot, part) || life.FestivalLeaves(spot.Position) || !life.OnFarm(spot.Position, farm) || !NearGuarded(spot.Position, guarded) || (!look.Untilled.Contains(key) && !CanPlantWith(cost, available, hasToPlant)))
					{
						continue;
					}
					if (!Claim(key))
					{
						continue;
					}
					if (planting != null)
					{
						Release(plantingKey);
					}
					planting = spot;
					plantingKey = key;
					nearest = distance;
				}
			}

			/// <summary>
			/// Notes the spot of a crop it just harvested to plant again before it harvests on (see ReplantSpot) - while it
			/// has or can get a cultivator (see ReplantsNow), leaving the spot to whoever has one otherwise
			/// </summary>
			/// <param name="at">Where the crop stood</param>
			private void QueueReplant(Vector3 at)
			{
				ItemDrop.ItemData own = life.OwnTool(CultivatorPrefab);
				bool holds = (own != null && (!own.m_shared.m_useDurability || own.m_durability > 0f));
				if (!ReplantsNow(noCultivator, holds, () => life.FieldToolReady(CultivatorPrefab, out bool _)) || !life.ReplantSpot(LookAtFields(life.village), at, out FarmPlots.Spot spot))
				{
					return;
				}
				replants.Add(new KeyValuePair<FarmPlots.Spot, float>(spot, Time.time));
			}

			/// <summary>
			/// Counts what the spots it's about to plant take - the one it's planting and those it harvested (see
			/// QueueReplant) - which what it harvested goes into rather than a chest
			/// </summary>
			/// <returns>How many of each thing, by prefab name</returns>
			public Dictionary<string, int> StillPlants()
			{
				Dictionary<string, int> takes = new Dictionary<string, int>();
				if (planting != null)
				{
					AddHeld(takes, PlantCost(planting.Value, out int amount), amount);
				}
				foreach (KeyValuePair<FarmPlots.Spot, float> entry in replants)
				{
					AddHeld(takes, PlantCost(entry.Key, out int amount), amount);
				}
				return(takes);
			}

			/// <summary>
			/// Picks the nearest spot it harvested to plant again (see QueueReplant) that no other viking has claimed,
			/// claiming it
			/// </summary>
			/// <returns>True when it picked one</returns>
			private bool PickReplant()
			{
				while (replants.Count > 0)
				{
					int nearest = 0;
					for (int i = 1; i < replants.Count; i++)
					{
						if (Utils.DistanceXZ(replants[i].Key.Position, life.transform.position) < Utils.DistanceXZ(replants[nearest].Key.Position, life.transform.position))
						{
							nearest = i;
						}
					}
					KeyValuePair<FarmPlots.Spot, float> entry = replants[nearest];
					replants.RemoveAt(nearest);
					Vector3Int key = SpotKey(entry.Key);
					if (!Claim(key))
					{
						continue;
					}
					planting = entry.Key;
					plantingKey = key;
					plantingHarvested = entry.Value;
					hitAt = -1f;
					triedPlanting = true;
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Counts how many of what a spot is planted with the viking has to plant with - what it carries for planting
			/// and what it harvested
			/// </summary>
			/// <param name="cost">The prefab name of what the spot is planted with</param>
			/// <returns>How many</returns>
			private int PlantStock(string cost)
			{
				return(life.CarriedCraft(cost) + life.CarriedLootOf(cost));
			}

			/// <summary>
			/// Checks whether the viking has what a spot is planted with (see PlantStock) or a chest it may use holds it
			/// </summary>
			/// <param name="cost">The prefab name of what the spot is planted with</param>
			/// <returns>True when it has or can get it</returns>
			private bool HasToPlant(string cost)
			{
				return(PlantStock(cost) > 0 || life.ChestWithCraft(cost) != null);
			}

			/// <summary>
			/// Uses up what a spot is planted with - from what it carries for planting first, then from what it harvested
			/// </summary>
			/// <param name="cost">The prefab name of what the spot is planted with</param>
			/// <param name="amount">How many</param>
			/// <returns>False when it has fewer, and nothing was used</returns>
			private bool UsePlantStock(string cost, int amount)
			{
				if (PlantStock(cost) < amount)
				{
					return(false);
				}
				int fromCraft = Mathf.Min(amount, life.CarriedCraft(cost));
				if (fromCraft > 0)
				{
					life.UseCarried(cost, fromCraft);
				}
				int left = amount - fromCraft;
				if (left <= 0)
				{
					return(true);
				}
				Inventory inventory = life.humanoid.GetInventory();
				foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == cost))
				{
					if (left <= 0)
					{
						break;
					}
					int used = Mathf.Min(left, item.m_stack);
					inventory.RemoveItem(item, used);
					left -= used;
				}
				FoodLedger.Out(life.village, "planted from the harvest", cost, amount - fromCraft);
				TestLog.Count("Planted from the harvest", cost, amount - fromCraft);
				return(true);
			}

			/// <summary>
			/// Notes for the log why it found no spot left to plant (see Stop) - how many spots with nothing growing there
			/// are, how many another viking has claimed, and for each thing a spot is planted with that it neither carries
			/// nor finds in a chest it may use, how many spots take it and why the chests holding it are left out (see
			/// DescribeHolders), after why it gave up on its last spot (see GiveUpSpot) - those outside a city's quarter for
			/// today included (see PlantsAnyQuarter)
			/// </summary>
			/// <param name="look">What was seen of the fields</param>
			private void StopNoSpot(FieldLook look)
			{
				int claimed = 0;
				Dictionary<string, int> lacking = new Dictionary<string, int>();
				Dictionary<string, bool> available = new Dictionary<string, bool>();
				System.Func<string, bool> hasToPlant = HasToPlant;
				CityFieldWork.Part part = life.FieldWork();
				List<FarmPlots.Spot> empty = look.Empty;
				if (life.PlantsAnyQuarter() && look.Other.Count > 0)
				{
					empty = new List<FarmPlots.Spot>(look.Empty);
					empty.AddRange(look.Other);
				}
				foreach (FarmPlots.Spot spot in empty)
				{
					string cost = PlantCost(spot, out int _);
					if (cost == null || LeavesSpot(spot, part))
					{
						continue;
					}
					Vector3Int spotKey = SpotKey(spot);
					if (life.HeldByOther(spotKey))
					{
						claimed++;
						continue;
					}
					if (look.Untilled.Contains(spotKey))
					{
						continue;
					}
					if (!CanPlantWith(cost, available, hasToPlant))
					{
						lacking.TryGetValue(cost, out int spots);
						lacking[cost] = spots + 1;
					}
				}
				List<string> parts = new List<string>();
				foreach (KeyValuePair<string, int> entry in lacking)
				{
					parts.Add(entry.Value + " take " + entry.Key + ", where the village's " + life.DescribeHolders(entry.Key));
				}
				string key = ((empty.Count == 0) ? "nothing left to plant" : ((lacking.Count > 0) ? "no chest it may use holds what the spots take" : ((claimed > 0) ? "the spots claimed by others" : "no spot left to plant")));
				string why = "no spot left it can plant - " + empty.Count + " with nothing growing seen, " + claimed + " claimed by another viking" + ((parts.Count > 0) ? "; " + string.Join("; ", parts) : "");
				Stop(key, why + ((spotWhy != null) ? "; the last spot given up: " + spotWhy : ""));
			}

			/// <summary>
			/// Notes for the log why the job stopped, with its short form for the totals (see End)
			/// </summary>
			/// <param name="key">The short form</param>
			/// <param name="why">Why, in full</param>
			private void Stop(string key, string why)
			{
				stopKey = key;
				stopWhy = why;
			}

			/// <summary>
			/// Notes for the log why it gave up on the spot it was planting, and that the job would stop for that reason if
			/// no other spot is left (see Stop)
			/// </summary>
			/// <param name="key">The short form, for the totals</param>
			/// <param name="why">Why, in full</param>
			private void GiveUpSpot(string key, string why)
			{
				string spot = ((planting != null) ? planting.Value.Crop + (planting.Value.Seed ? " seeds" : "") + " spot at " + Coords.Of(planting.Value.Position, "F1") : "spot");
				spotWhy = "the " + spot + " - " + why;
				Stop(key, spotWhy);
			}

			/// <summary>
			/// Walks to what it's harvesting and harvests it - with the scythe when it's a crop a scythe harvests and the
			/// viking has or can get one (see Scythe), and otherwise by picking it by hand once it reaches it (see Reaches) -
			/// leaving what it can't get to alone for a while. Each crop's spot is planted again next (see QueueReplant)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>False, so the job goes on</returns>
			private bool Harvest(float dt)
			{
				if (harvest == null || !harvest.m_nview.IsValid() || !harvest.CanBePicked())
				{
					ReleaseHarvest();
					return(false);
				}
				if (harvest.m_harvestable && !byHand && !swingMissed && actAt < 0f)
				{
					Scythe(dt);
					return(false);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					long start = PerfLog.Start();
					ItemDrop.ItemData gives = ItemOf(harvest.m_itemPrefab.name);
					Vector3 at = harvest.transform.position;
					int got = ((gives != null) ? life.Pick(harvest, gives) : 0);
					Picked(gives, got);
					if (got > 0)
					{
						QueueReplant(at);
					}
					PerfLog.End(PerfLog.LifeGroup, "fields: pick by hand", start);
					done++;
					ReleaseHarvest();
					return(false);
				}
				if (!life.Reaches(harvest.gameObject))
				{
					// Berries high up a wall are picked from the ground below them
					Vector3 below = harvest.transform.position;
					if (harvest.GetComponent<Vine>() != null)
					{
						below.y = ZoneSystem.instance.GetGroundHeight(below);
					}
					bool there = life.Go(dt, below, ItemReach, false);
					if (life.moveFailed || there)
					{
						bool walked = !life.moveFailed;
						life.moveFailed = false;
						if (walked)
						{
							life.NoteReachMiss(harvest.gameObject, harvest.transform.position);
						}
						string why = (walked ? "its walk there ended out of its reach" : "its walk there failed") + " - " + life.DescribeReach();
						life.Avoid(harvest.m_nview);
						life.DebugAvoid(harvest.m_nview, why, "Crops");
						ReleaseHarvest();
					}
					return(false);
				}
				life.Face(harvest.transform.position);
				VikingPoses.Interact(life.humanoid);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Notes what a pick gave, for the totals, the village's food ledger and the viking's note that it found food
			/// </summary>
			/// <param name="gives">What picking it gives, or null</param>
			/// <param name="got">How many it carried away</param>
			private void Picked(ItemDrop.ItemData gives, int got)
			{
				if (gives == null || got <= 0)
				{
					return;
				}
				TestLog.Count("Harvested from the fields", TestLog.ItemName(gives), got);
				FoodLedger.In(life.village, "harvested", gives, got);
				if (VikingFood.IsFood(gives))
				{
					life.NoteFoodFound();
				}
			}

			/// <summary>
			/// Harvests with the scythe - getting one from a chest first, repairing it at the forge before a swing would wear
			/// it out (see RepairsFirst), then walking to within the scythe's range of what it's harvesting and swinging it
			/// there the way a player does, the swing harvesting around where it lands (see Swept). With no scythe it can
			/// get or use, it harvests by hand for the rest of the job (see HarvestByHand)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void Scythe(float dt)
			{
				ItemDrop.ItemData scythe = life.OwnTool(ScythePrefab);
				if (scythe == null)
				{
					GetScythe(dt);
					return;
				}
				if (scythe.m_shared.m_attack == null || !scythe.m_shared.m_attack.m_harvest)
				{
					HarvestByHand("scythe doesn't harvest", "its scythe has no attack that harvests");
					return;
				}
				if (RepairsFirst(dt, scythe, "scythe", scytheRepair, ref scytheRetryAt, out bool scytheBroken))
				{
					if (scytheBroken)
					{
						HarvestByHand("broken scythe", "its scythe broke and it couldn't repair it - " + scytheRepair.GaveUpWhy);
					}
					return;
				}
				if (hitAt >= 0f)
				{
					life.Face(harvest.transform.position);
					if (Time.time < hitAt)
					{
						return;
					}
					hitAt = -1f;
					long start = PerfLog.Start();
					Swept(scythe);
					PerfLog.End(PerfLog.LifeGroup, "fields: a scythe's swing", start);
					return;
				}
				float range = Mathf.Max(ItemReach, scythe.m_shared.m_attack.m_attackRange);
				if (Utils.DistanceXZ(harvest.transform.position, life.transform.position) > range)
				{
					life.Go(dt, harvest.transform.position, range, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(harvest.m_nview);
						ReleaseHarvest();
					}
					return;
				}
				if (!life.humanoid.IsItemEquiped(scythe))
				{
					life.humanoid.EquipItem(scythe, false);
				}
				life.Face(harvest.transform.position);
				if (Time.time < nextSwing)
				{
					return;
				}
				VikingPoses.Swing(life.humanoid, scythe);
				hitAt = Time.time + SwingHitTime;
				nextSwing = Time.time + SwingInterval;
			}

			/// <summary>
			/// Finds the chest to take a tool to work the fields with from - the nearest it may use holding one no other
			/// viking at work is on its way to take (see ToolClaims), its own farm's first (see HomeFarm), or else the
			/// nearest holding such a one that another viking or a player has open, which it waits for (see ItemRun)
			/// </summary>
			/// <param name="prefab">The tool's prefab name</param>
			/// <returns>The chest, or null when none holds one</returns>
			private Container FieldToolChest(string prefab)
			{
				System.Predicate<Container> holdsFree = (Container store) => life.UnclaimedTools(store, (ItemDrop.ItemData item) => IsFieldTool(item, prefab), prefab) > 0;
				List<Container> free = life.UsableChests().FindAll(holdsFree);
				if (homeFarm >= 0)
				{
					Container local = life.Nearest(free.FindAll((Container store) => life.FarmOf(store.transform.position) == homeFarm));
					if (local != null)
					{
						return(local);
					}
				}
				return(life.Nearest(free) ?? life.BusyChestWithCraft(prefab, life.SideChests().FindAll((Container store) => store != null && store.m_nview != null && store.m_nview.IsValid() && holdsFree(store))));
			}

			/// <summary>
			/// Gets a scythe - taking back one it carries for a chest (see ReclaimCarriedTool), or else from the nearest
			/// chest it may use that holds one, the way it gets a cultivator, unless it leaves them to a city's Farmers and
			/// Weaver (see LeavesToolToKeepers) - harvesting by hand for the rest of the job when no chest holds one it can
			/// use or may take, or it couldn't take it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void GetScythe(float dt)
			{
				if (scytheRun == null)
				{
					if (life.ReclaimCarriedTool(ScythePrefab) != null)
					{
						return;
					}
					Container store = (life.FieldToolReady(ScythePrefab, out bool _) ? FieldToolChest(ScythePrefab) : null);
					if (store == null)
					{
						int inChests = life.ChestFieldTools(ScythePrefab).Count;
						if (life.LeavesToolToKeepers(ScythePrefab, inChests))
						{
							HarvestByHand("scythes left to the Farmers", "the chests' " + inChests + " scythes are left to the " + life.ToolsReserved(ScythePrefab) + " set aside for the Farmers holding none and the Weaver");
							return;
						}
						HarvestByHand("no scythe", "no chest it may use holds a scythe it can harvest with - the village's " + life.DescribeHolders(ScythePrefab));
						return;
					}
					scytheChest = store;
					scytheRun = new ItemRun(life, store, (ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == ScythePrefab, ScythePrefab, null, !life.village.IsCity());
				}
				if (scytheRun.Tick(dt, out ItemDrop.ItemData _) && life.OwnTool(ScythePrefab) == null)
				{
					// What went wrong at the chest comes first - once the run gives up on it, the chest is left alone, which
					// ChestLeftOut would give whether or not the viking got to it
					string left = (scytheRun.Missed ?? life.ChestLeftOut(scytheChest, out string _));
					HarvestByHand("couldn't get the scythe, " + (scytheRun.MissedKind ?? "no miss noted"), "it didn't get the scythe from " + ((scytheChest != null) ? Utils.GetPrefabName(scytheChest.gameObject) + " at " + Coords.Of(scytheChest.transform.position, "F1") : "its chest, now gone") + " - " + (left ?? "the chest is one it may use, so its walk there or taking it failed"));
				}
			}

			/// <summary>
			/// Has the viking harvest by hand for the rest of the job, with no scythe it can get or use - counting why, and
			/// writing it to the log in test or debug mode
			/// </summary>
			/// <param name="key">Why, in short for the totals</param>
			/// <param name="why">Why, in full</param>
			private void HarvestByHand(string key, string why)
			{
				byHand = true;
				TestLog.Count("Harvests by hand, by why", key);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + " harvests by hand - " + why);
				}
			}

			/// <summary>
			/// Finishes a swing of the scythe, the way the game's scythe harvests for a player (see Attack.DoMeleeAttack) -
			/// around where it lands, out to its harvest radius at the viking's Farming skill, picking every crop a scythe
			/// harvests that's ready and the viking harvests (see VillageLife.Harvests), each the way it picks one by hand
			/// (see VillageLife.Pick), and taking away the plants in the fields that aren't healthy, so their spots can be
			/// planted again (see VillageLife.ClearsUnhealthy). A swing that harvests anything wears the scythe down the way a player's swing that hits
			/// does, and one that misses what it was harvesting leaves it to be picked by hand
			/// </summary>
			/// <param name="scythe">The scythe</param>
			private void Swept(ItemDrop.ItemData scythe)
			{
				Attack attack = scythe.m_shared.m_attack;
				Transform body = life.transform;
				Vector3 middle = ScytheMiddle(body.position, body.forward, body.right, attack.m_attackHeight, attack.m_attackOffset, attack.m_attackRange);
				float radius = Mathf.Lerp(attack.m_harvestRadius, attack.m_harvestRadiusMaxLevel, life.humanoid.GetSkillFactor(Skills.SkillType.Farming));
				if (scytheMask == 0)
				{
					scytheMask = LayerMask.GetMask("piece", "piece_nonsolid", "item");
				}
				int count = Physics.OverlapSphereNonAlloc(middle, radius, scytheHits, scytheMask);
				FieldLook look = LookAtFields(life.village);
				HarvestRules rules = life.RulesForHarvest(look);
				HashSet<GameObject> seen = new HashSet<GameObject>();
				bool reached = false;
				int picked = 0;
				int cleared = 0;
				for (int i = 0; i < count; i++)
				{
					Pickable pickable = scytheHits[i].GetComponentInParent<Pickable>();
					if (pickable != null && seen.Add(pickable.gameObject))
					{
						if (!pickable.m_harvestable || !pickable.CanBePicked())
						{
							continue;
						}
						reached |= (pickable == harvest);
						if (rules != null && life.Harvests(rules, life.PlaceInFields(rules, pickable), out ItemDrop.ItemData gives))
						{
							Vector3 at = pickable.transform.position;
							int got = life.Pick(pickable, gives);
							// It carries more now, so what it has room for is worked out again for the next crop
							rules.Gives.Clear();
							Picked(gives, got);
							if (got > 0)
							{
								picked++;
								done++;
								QueueReplant(at);
							}
						}
						continue;
					}
					global::Plant plant = scytheHits[i].GetComponentInParent<global::Plant>();
					if (plant == null || !seen.Add(plant.gameObject) || plant.m_nview == null || !plant.m_nview.IsValid())
					{
						continue;
					}
					if (!life.ClearsUnhealthy(look, plant, out bool crowded))
					{
						if (crowded)
						{
							TestLog.Count("Crowded plants a scythe's swing left", plant.m_name);
						}
						continue;
					}
					Destructible destructible = plant.GetComponent<Destructible>();
					if (destructible != null)
					{
						TestLog.Count("Unhealthy plants cleared with a scythe, by why", plant.m_name + " (" + plant.GetStatus() + ")");
						plant.m_nview.ClaimOwnership();
						destructible.Destroy();
						cleared++;
					}
				}
				if (picked > 0 && scythe.m_shared.m_useDurability)
				{
					scythe.m_durability = Mathf.Max(0f, scythe.m_durability - scythe.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
				}
				TestLog.Count("Scythe swings, by crops harvested", ((picked >= 5) ? "5 or more" : picked.ToString()));
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + " swings its scythe at " + Coords.Of(middle, "F1") + ", " + radius.ToString("F1") + "m around, harvesting " + picked + " and clearing " + cleared + " unhealthy plants" + (reached ? "" : ", missing the " + harvest.m_itemPrefab.name + " at " + Coords.Of(harvest.transform.position, "F1") + ", which it picks by hand"));
				}
				if (!reached && harvest != null && harvest.m_nview.IsValid() && harvest.CanBePicked())
				{
					swingMissed = true;
					return;
				}
				ReleaseHarvest();
			}

			/// <summary>
			/// Lets go of what it was harvesting
			/// </summary>
			private void ReleaseHarvest()
			{
				if (harvestId != ZDOID.None)
				{
					Release(harvestId);
					harvestId = ZDOID.None;
				}
				harvest = null;
				actAt = -1f;
				hitAt = -1f;
				swingMissed = false;
			}

			/// <summary>
			/// Plants the spot it picked - getting a cultivator first when it has none (see GetCultivator), repairing it at
			/// the forge before a swing would wear it out (see RepairsFirst), and what the spot is planted with, from what
			/// it carries for planting, then what it harvested, then a chest - then walking to the spot and swinging the
			/// cultivator at it, tilling it first when it has lost its tilling. A spot it just harvested waits up to
			/// ReplantSettle seconds for the crop it picked to go. When it can't get a cultivator, it lets go of the spots
			/// it was to plant and only harvests for the rest of the job
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it can't repair a broken cultivator, so the job ends</returns>
			private bool Plant(float dt)
			{
				FarmPlots.Spot spot = planting.Value;
				ItemDrop.ItemData cultivator = life.OwnTool(CultivatorPrefab);
				if (cultivator == null)
				{
					if (noCultivator || (GetCultivator(dt, out bool failed) && failed))
					{
						noCultivator = true;
						// A failed walk to the chest mustn't read as a failed walk to the next crop
						life.moveFailed = false;
						replants.Clear();
						NextSpot();
					}
					return(false);
				}
				if (RepairsFirst(dt, cultivator, "cultivator", repair, ref cultivatorRetryAt, out bool brokenStop))
				{
					if (brokenStop)
					{
						Stop("broken cultivator", "its cultivator broke and it couldn't repair it - " + repair.GaveUpWhy);
					}
					return(brokenStop);
				}
				string cost = PlantCost(spot, out int amount);
				// Something growing on ground that isn't tilled only has its ground tilled again, which takes nothing
				bool tillOnly = FarmFields.Growing(spot);
				// The crop it just picked from the spot is taken away by the game a moment later, on its owner
				if (tillOnly && plantingHarvested >= 0f && Time.time - plantingHarvested < ReplantSettle)
				{
					life.ai.StopMoving();
					return(false);
				}
				if (cost == null || (tillOnly && FarmFields.Tilled(spot.Position)))
				{
					NextSpot();
					return(false);
				}
				if (!tillOnly && PlantStock(cost) < amount)
				{
					ItemDrop.ItemData seeds = ItemOf(cost);
					if (seeds != null && life.CarryRoom(seeds, CarryCraft) <= 0)
					{
						packFull = true;
						Stop("pack full", "its pack is too full to take the " + cost + " the " + spot.Crop + " spot at " + Coords.Of(spot.Position, "F1") + " takes");
						return(false);
					}
					if (Fetch(dt, cost, amount - PlantStock(cost)))
					{
						if (TestLog.On || Player.m_debugMode)
						{
							GiveUpSpot("no chest it may use holds what the spot takes", "no chest it may use holds " + cost + ", carrying " + PlantStock(cost) + " of the " + amount + " it takes - the village's " + life.DescribeHolders(cost));
						}
						NextSpot();
					}
					return(false);
				}
				if (hitAt >= 0f)
				{
					life.Face(spot.Position);
					if (Time.time < hitAt)
					{
						return(false);
					}
					hitAt = -1f;
					Swung(spot, cultivator, cost, amount);
					return(false);
				}
				if (Utils.DistanceXZ(spot.Position, life.transform.position) > PlantReach)
				{
					life.Go(dt, spot.Position, PlantReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						GiveUpSpot("its walk to the spot failed", "its walk there failed, " + Utils.DistanceXZ(spot.Position, life.transform.position).ToString("F1") + "m off, carrying " + PlantStock(cost) + " " + cost);
						NextSpot();
					}
					return(false);
				}
				if (!life.humanoid.IsItemEquiped(cultivator))
				{
					life.humanoid.EquipItem(cultivator, false);
				}
				life.Face(spot.Position);
				if (Time.time < nextSwing)
				{
					return(false);
				}
				VikingPoses.Swing(life.humanoid, cultivator);
				hitAt = Time.time + SwingHitTime;
				nextSwing = Time.time + SwingInterval;
				return(false);
			}

			/// <summary>
			/// Finishes a swing of the cultivator at a spot - tilling its ground when it has lost its tilling, so the next
			/// swing plants it, or for a spot with something growing there already, that's all it needs; or else planting
			/// it, using up what it's planted with (see UsePlantStock) - wearing the cultivator down either way, the way a
			/// player's does
			/// </summary>
			/// <param name="spot">The spot</param>
			/// <param name="cultivator">The cultivator</param>
			/// <param name="cost">The prefab name of what the spot is planted with</param>
			/// <param name="amount">How many</param>
			private void Swung(FarmPlots.Spot spot, ItemDrop.ItemData cultivator, string cost, int amount)
			{
				if (cultivator.m_shared.m_useDurability)
				{
					cultivator.m_durability = Mathf.Max(0f, cultivator.m_durability - cultivator.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
				}
				long start = PerfLog.Start();
				if (!FarmFields.Tilled(spot.Position))
				{
					FarmFields.Till(spot.Position);
					PerfLog.End(PerfLog.LifeGroup, "fields: till a spot", start);
					TestLog.Count("Field spots tilled again", spot.Crop);
					// What already grows there grows once its ground is tilled
					if (FarmFields.Growing(spot))
					{
						done++;
						NextSpot();
					}
					return;
				}
				if (UsePlantStock(cost, amount) && FarmFields.Plant(spot, true) != null)
				{
					life.RaiseSkill(Skills.SkillType.Farming, PlantSkill);
					TestLog.Count("Planted in the fields", spot.Crop + (spot.Seed ? " (for seeds)" : ""));
					CityOrderLog.Done(life.village, CityWorkOrders.Kind.Farm, "", 1);
					done++;
					planted++;
				}
				PerfLog.End(PerfLog.LifeGroup, "fields: plant a spot", start);
				NextSpot();
			}

			/// <summary>
			/// Walks to the nearest chest holding what the spot is planted with and takes it - a chest on the farm it's
			/// planting first, its Farmhouse's, and any other only when none there holds it (see FetchFarm) - giving up
			/// when no chest holds it any more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="item">The item's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>True when it gives up</returns>
			private bool Fetch(float dt, string item, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.FarmChestWithCraft(item, FetchFarm());
					actAt = -1f;
					if (chest == null)
					{
						return(true);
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
				// It takes enough for several spots at once, so it isn't back and forth for each
				int took = life.TakeCraft(chest, item, Mathf.Max(needed, FetchMore(item, out int wanted, out int sharing)));
				if (took <= 0)
				{
					life.Avoid(chest.m_nview);
				}
				else
				{
					TestLog.Count("Taken to plant with", item, took);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + " takes " + took + " " + item + " to plant with from the chest at " + Coords.Of(chest.transform.position, "F1") + ", needing " + needed + " more - the spots with nothing growing take " + wanted + ", " + ((sharing > 1) ? "shared by " + sharing + " vikings" : "all left to it"));
					}
				}
				chest = null;
				actAt = -1f;
				return(false);
			}

			/// <summary>
			/// Works out how many of what it plants with it takes from a chest at once - its share (see SeedShare) of what
			/// the spots with nothing growing take, those outside a city's quarter for today included (see
			/// PlantsAnyQuarter), on the farm it's planting (see FetchFarm), as much of it as fits in its pack (see
			/// TakeCraft). Once it has planted its share it comes back for one of what's left
			/// </summary>
			/// <param name="item">The item's prefab name</param>
			/// <param name="wanted">Set to how many the spots take in all</param>
			/// <param name="sharing">Set to how many vikings plant them, itself included (see SharesPlanting)</param>
			/// <returns>How many</returns>
			private int FetchMore(string item, out int wanted, out int sharing)
			{
				FieldLook look = LookAtFields(life.village);
				int farm = FetchFarm();
				wanted = WantedFor(look.Empty, item, farm);
				if (life.PlantsAnyQuarter())
				{
					wanted += WantedFor(look.Other, item, farm);
				}
				sharing = life.SharesPlanting(item, farm);
				return(SeedShare(wanted, sharing));
			}

			/// <summary>
			/// Works out how many of something some spots with nothing growing on a farm take to plant
			/// </summary>
			/// <param name="spots">The spots</param>
			/// <param name="item">The item's prefab name</param>
			/// <param name="farm">The city farm, or -1 for every spot</param>
			/// <returns>How many</returns>
			private int WantedFor(List<FarmPlots.Spot> spots, string item, int farm)
			{
				int wanted = 0;
				foreach (FarmPlots.Spot spot in spots)
				{
					string cost = PlantCost(spot, out int amount);
					if (cost == item && life.OnFarm(spot.Position, farm))
					{
						wanted += amount;
					}
				}
				return(wanted);
			}

			/// <summary>
			/// Lets go of the spot it was planting, to pick the next - leaving it out of what was seen of the fields, since
			/// it's planted now, had something growing after all or couldn't be reached
			/// </summary>
			private void NextSpot()
			{
				if (planting != null)
				{
					long start = PerfLog.Start();
					Release(plantingKey);
					Vector3Int key = plantingKey;
					FieldLook look = LookAtFields(life.village);
					look.Empty.RemoveAll((FarmPlots.Spot spot) => SpotKey(spot) == key);
					look.Other.RemoveAll((FarmPlots.Spot spot) => SpotKey(spot) == key);
					look.Untilled.Remove(key);
					PerfLog.End(PerfLog.LifeGroup, "fields: let go of a spot", start);
				}
				planting = null;
				plantingHarvested = -1f;
				hitAt = -1f;
				actAt = -1f;
				chest = null;
			}

			/// <summary>
			/// Puts a tool it worked the fields with away, unless it keeps it through its workday (see KeepsFarmTool), when
			/// it only takes it out of its hands - a worn or broken one too, which its next job repairs before working with
			/// it (see RepairsFirst) rather than taking another from a chest, unless no station the viking can use repairs
			/// it
			/// </summary>
			/// <param name="prefab">The tool's prefab name</param>
			private void KeepOrPutAway(string prefab)
			{
				ItemDrop.ItemData tool = life.OwnTool(prefab);
				if (tool == null)
				{
					return;
				}
				bool broken = (tool.m_shared.m_useDurability && tool.m_durability <= 0f);
				if ((broken && life.FindRepairStation(tool) == null) || !life.KeepsFarmTool(prefab))
				{
					life.PutToolAway(prefab);
					return;
				}
				if (life.humanoid.IsItemEquiped(tool))
				{
					life.humanoid.UnequipItem(tool, false);
				}
				TestLog.Count("Farm tools kept for the workday after a farm job", prefab);
			}

			/// <summary>
			/// Lets go of what it was after, puts the cultivator and scythe away unless it keeps them through its workday
			/// (see KeepOrPutAway), carries what's left of what it plants with back to a chest and notes it's no longer
			/// tending the fields - writing to the log why, when it began and planted nothing after picking a spot to plant
			/// or with nothing done at all, naming what it was stopped for when something else came first (see
			/// stoppingFor)
			/// </summary>
			public override void End()
			{
				if (begun && planted == 0 && (triedPlanting || done == 0))
				{
					string stoppedFor = life.stoppingFor;
					string key = (stopKey ?? ((stoppedFor != null) ? "stopped for " + stoppedFor : "ended with no reason noted"));
					TestLog.Count("Farm jobs that planted nothing, by why", key);
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Farm: " + TestLog.Name(life.humanoid, "F1") + " stops tending the fields after " + (Time.time - StartedAt).ToString("F0") + "s, planting nothing" + ((done > 0) ? " (harvested " + done + ")" : "") + " - " + (stopWhy ?? ((stoppedFor != null) ? "it was stopped for " + stoppedFor : "it ended with no reason noted")) + ((life.OwnTool(CultivatorPrefab) != null) ? "" : ", holding no cultivator"));
					}
				}
				ReleaseHarvest();
				NextSpot();
				if (cultivatorRun != null)
				{
					cultivatorRun.Release();
				}
				if (scytheRun != null)
				{
					scytheRun.Release();
				}
				repair.Release();
				scytheRepair.Release();
				KeepOrPutAway(CultivatorPrefab);
				KeepOrPutAway(ScythePrefab);
				life.ReturnCraft();
				life.SetDoing(FarmingKey, false);
			}
		}

		/// <summary>
		/// Uses up some of what the viking carries for crafting
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="amount">How many</param>
		/// <returns>False when it carries fewer, and nothing was used</returns>
		private bool UseCarried(string name, int amount)
		{
			if (CarriedCraft(name) < amount)
			{
				return(false);
			}
			Inventory inventory = humanoid.GetInventory();
			int left = amount;
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == name))
			{
				if (left <= 0)
				{
					break;
				}
				int used = Mathf.Min(left, item.m_stack);
				inventory.RemoveItem(item, used);
				left -= used;
			}
			return(true);
		}

		/// <summary>
		/// Describes for the log the village's loaded chests holding an item - how many each holds and, for one the
		/// viking may not use, why it's left out (see ChestLeftOut)
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>The description, like "chests holding it: piece_chest_barrel at (...) with 20, open for another
		/// viking", or that the loaded chests hold none</returns>
		private string DescribeHolders(string name)
		{
			List<string> parts = new List<string>();
			foreach (Container chest in LoadedChests())
			{
				if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || !IsVillageChest(village, chest))
				{
					continue;
				}
				int count = 0;
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == name && !VikingItems.IsCarried(item))
					{
						count += item.m_stack;
					}
				}
				if (count > 0)
				{
					string left = ChestLeftOut(chest, out string _);
					parts.Add(Utils.GetPrefabName(chest.gameObject) + " at " + Coords.Of(chest.transform.position, "F1") + " with " + count + ", " + Utils.DistanceXZ(chest.transform.position, transform.position).ToString("F1") + "m off, " + (left ?? "one it may use"));
				}
			}
			return((parts.Count > 0) ? "chests holding it: " + string.Join("; ", parts) : "loaded chests hold none");
		}

		/// <summary>
		/// Works out for the log why the viking may not use a chest - the reverse of Usable, naming which of its checks
		/// leaves the chest out
		/// </summary>
		/// <param name="chest">The chest, or null</param>
		/// <param name="kind">Set to the short form, for the totals - "usable" when it may use it</param>
		/// <returns>Why, or null when it may use it</returns>
		private string ChestLeftOut(Container chest, out string kind)
		{
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid())
			{
				kind = "gone";
				return("it's gone");
			}
			if (!IsVillageChest(village, chest))
			{
				kind = "not the village's";
				return("not one of the village's chests the vikings use");
			}
			ZDO zdo = chest.m_nview.GetZDO();
			if (avoided.TryGetValue(zdo.m_uid, out float until) && Time.time < until)
			{
				kind = "couldn't get to it lately";
				return("left alone for " + (until - Time.time).ToString("F0") + "s more after it couldn't get to it");
			}
			if (Avoided(zdo.m_uid))
			{
				kind = "given up on";
				return("given up on after tries to get to it failed again and again");
			}
			if (HeldByPlayer(chest))
			{
				kind = "held by a player";
				return("a player has it");
			}
			if (OpenByOther(chest))
			{
				kind = "open for another";
				return("open for another viking (" + ChestHolder(chest, out string _) + ")");
			}
			kind = "usable";
			return(null);
		}
	}
}
