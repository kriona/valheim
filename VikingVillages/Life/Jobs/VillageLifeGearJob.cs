using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Repairing gear at the village's workbench, forge, black forge or galdr table (see GearJob), and crafting gear a
	/// viking is missing
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds gear for the viking to repair - a piece of it worn down to GearWornShare, at the village's station it
		/// repairs that piece at (see FindRepairStation). The stations are only looked for once some of its gear has worn
		/// that far
		/// </summary>
		/// <returns>The job, or null when there's nothing to repair</returns>
		private Job FindGearWork()
		{
			if (!HasWornGear(GearWornShare))
			{
				return(null);
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!KeepsRepaired(item) || DurabilityShare(item.m_durability, item.GetMaxDurability()) >= GearWornShare)
				{
					continue;
				}
				CraftingStation bench = FindRepairStation(item);
				if (bench != null)
				{
					return(new GearJob(this, bench));
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds gear worn far enough for the viking to repair ahead of the loot, or of its bed (see UrgentlyWorn) - only
		/// where it can go now, so not while it's wounded or freezing, in a raid, or outside its city's walls at night, and
		/// never at a station past the gates for the night (see FindRepairStation). Its gear's durability is looked at
		/// first, and after finding no station it waits UrgentGearRecheck before it looks again
		/// </summary>
		/// <param name="before">What it repairs its gear ahead of, for the log</param>
		/// <returns>The job, or null when none is that worn or it can't be repaired now</returns>
		private Job FindUrgentGearWork(string before)
		{
			if (Time.time < nextUrgentGear)
			{
				return(null);
			}
			List<ItemDrop.ItemData> worn = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_useDurability && UrgentlyWorn(DurabilityShare(item.m_durability, item.GetMaxDurability()), IsFarmTool(item)) && KeepsRepaired(item))
				{
					worn = (worn ?? new List<ItemDrop.ItemData>());
					worn.Add(item);
				}
			}
			if (worn == null || village == null || Wounded() || VillageRaids.On(village) || ShutOutAtNight() || VikingWeather.FreezingFor(humanoid))
			{
				return(null);
			}
			foreach (ItemDrop.ItemData item in worn)
			{
				CraftingStation bench = FindRepairStation(item);
				if (bench == null)
				{
					continue;
				}
				TestLog.Count("Urgent gear repairs set out on, by what they came ahead of", before);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Repair first: " + LogName() + " goes to repair its " + Localization.instance.Localize(item.m_shared.m_name) + ", at " + Mathf.RoundToInt(DurabilityShare(item.m_durability, item.GetMaxDurability()) * 100f) + "%, at the " + Utils.GetPrefabName(bench.gameObject) + " at " + Coords.Of(bench.transform.position, "F1") + " ahead of " + before);
				}
				return(new GearJob(this, bench, true));
			}
			nextUrgentGear = Time.time + UrgentGearRecheck;
			return(null);
		}

		/// <summary>
		/// Finds gear worn far enough for the viking to repair before it goes to bed (see FindUrgentGearWork) - unless it's
		/// one of a city's Watch whose watch is near, like one woken late in its sleep
		/// </summary>
		/// <returns>The job, or null when it goes to bed</returns>
		private Job FindBedtimeGearWork()
		{
			return((HasWornGear(GearUrgentShare) && !WatchBeforeGear()) ? FindUrgentGearWork("bed") : null);
		}

		/// <summary>
		/// Checks whether a piece of gear is worn far enough for its repair to come ahead of the loot and bed - below
		/// GearUrgentShare, but not a cultivator or a scythe, which whoever works the fields repairs as it goes (see
		/// RepairsBeforeSwing)
		/// </summary>
		/// <param name="share">The share of its durability left (see DurabilityShare)</param>
		/// <param name="farmTool">Whether it's a cultivator or a scythe</param>
		/// <returns>True when it is</returns>
		internal static bool UrgentlyWorn(float share, bool farmTool)
		{
			return(!farmTool && share < GearUrgentShare);
		}

		/// <summary>
		/// Finds a piece of the viking's own gear that a crafting station can repair and that has worn below a share of
		/// its durability - at a city farm's station, only the tools it works the fields with (see
		/// RepairStationRules.RepairsAt)
		/// </summary>
		/// <param name="bench">The station</param>
		/// <param name="below">The share of its durability it has to be below - 1 for any wear</param>
		/// <returns>The most worn piece, or null when there's none</returns>
		private ItemDrop.ItemData WornGear(CraftingStation bench, float below)
		{
			ItemDrop.ItemData worst = null;
			float worstShare = below;
			bool onFarm = !CityRange.Allows(village, CityRange.Range.City, bench.transform.position);
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!KeepsRepaired(item) || (onFarm && !RepairStationRules.RepairsAt(RepairStationRules.Place.Farm, IsFarmTool(item))))
				{
					continue;
				}
				float share = DurabilityShare(item.m_durability, item.GetMaxDurability());
				if (share < worstShare && CanRepairAt(item, bench))
				{
					worst = item;
					worstShare = share;
				}
			}
			return(worst);
		}

		/// <summary>
		/// Checks whether any of the viking's own gear has worn below a share of its durability, whichever station
		/// repairs it
		/// </summary>
		/// <param name="below">The share of its durability it has to be below</param>
		/// <returns>True when some has</returns>
		private bool HasWornGear(float below)
		{
			return(humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => KeepsRepaired(item) && DurabilityShare(item.m_durability, item.GetMaxDurability()) < below));
		}

		/// <summary>
		/// Works out how much of an item's durability is left, as a share of its most - all of it for an item with none
		/// </summary>
		/// <param name="durability">The durability it has</param>
		/// <param name="max">The most it can have</param>
		/// <returns>The share - 1 for all of it</returns>
		internal static float DurabilityShare(float durability, float max)
		{
			return((max > 0f) ? durability / max : 1f);
		}

		/// <summary>
		/// Checks whether a piece of gear is worn out - worn below GearWornShare with no station its village counts on to
		/// repair it, so a viking gives it up for one it can keep repaired (see VikingCore.WornOut)
		/// </summary>
		/// <param name="share">The share of its durability left (see DurabilityShare)</param>
		/// <param name="stationTheyUse">Whether a station the village counts on repairs it (see RepairedAtStationTheyUse)</param>
		/// <returns>True when it's worn out</returns>
		internal static bool WornOut(float share, bool stationTheyUse)
		{
			return(!stationTheyUse && share < GearWornShare);
		}

		/// <summary>
		/// Checks whether a piece of the viking's gear is worn out in its village (see WornOut)
		/// </summary>
		/// <param name="item">The piece</param>
		/// <returns>True when it is</returns>
		internal bool IsWornOut(ItemDrop.ItemData item)
		{
			return(IsWornOut(item, village));
		}

		/// <summary>
		/// Checks whether a piece of a viking's gear is worn out (see WornOut) - worn below GearWornShare, and not
		/// repaired at a station its village counts on (see IsStationTheyUse), which is only worked out once it's worn
		/// that far
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="home">The viking's village, or null when it has none</param>
		/// <returns>True when it is</returns>
		internal static bool IsWornOut(ItemDrop.ItemData item, Village home)
		{
			if (!item.m_shared.m_useDurability || !WornOut(DurabilityShare(item.m_durability, item.GetMaxDurability()), false))
			{
				return(false);
			}
			return(!RepairedAtStationTheyUse(item, RepairBiome(home)));
		}

		/// <summary>
		/// Gets the biome a village's stations it counts on to repair its gear go by (see IsStationTheyUse)
		/// </summary>
		/// <param name="home">The village, or null for a viking with none</param>
		/// <returns>The village's biome's index into VikingGear.Biomes, or -1 with no village</returns>
		private static int RepairBiome(Village home)
		{
			return((home != null) ? VillageCooking.VillageBiome(home) : -1);
		}

		/// <summary>
		/// Checks whether a piece of gear is repaired at a station a village counts on - one that can be repaired, whose
		/// recipe names a station the village counts on (see StationTheyUse)
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes, or -1 with no village</param>
		/// <returns>True when it is</returns>
		internal static bool RepairedAtStationTheyUse(ItemDrop.ItemData item, int biome)
		{
			if (!item.m_shared.m_canBeReparied || ObjectDB.instance == null)
			{
				return(false);
			}
			return(StationTheyUse(ObjectDB.instance.GetRecipe(item), biome) != null);
		}

		/// <summary>
		/// Finds the station a village counts on to repair gear that a recipe names (see IsStationTheyUse) - the one it's
		/// repaired or crafted at, its repair station first
		/// </summary>
		/// <param name="recipe">The recipe, or null</param>
		/// <param name="biome">The village's biome's index into VikingGear.Biomes, or -1 with no village</param>
		/// <returns>The station, or null when it names none the village counts on</returns>
		private static CraftingStation StationTheyUse(Recipe recipe, int biome)
		{
			if (recipe == null)
			{
				return(null);
			}
			foreach (CraftingStation station in new[] { recipe.m_repairStation, recipe.m_craftingStation })
			{
				if (station != null && IsStationTheyUse(station.gameObject.name, biome))
				{
					return(station);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a viking keeps an item of its own repaired - gear that wears, but not what it carries for the
		/// village, its props or its torch
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		private static bool KeepsRepaired(ItemDrop.ItemData item)
		{
			return(!VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && item.m_shared.m_useDurability && item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Torch);
		}

		/// <summary>
		/// Checks whether a crafting station can repair an item, the way the game decides for a player - the station
		/// its recipe is crafted or repaired at, upgraded far enough
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="bench">The station</param>
		/// <returns>True when it can</returns>
		private static bool CanRepairAt(ItemDrop.ItemData item, CraftingStation bench)
		{
			Recipe recipe = RepairRecipe(item);
			return(recipe != null && CanRepairWith(item, recipe, bench));
		}

		/// <summary>
		/// Gets the recipe that says where an item is repaired, the way the game looks it up for a player
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The recipe, or null when the item can't be repaired or its recipe names no station</returns>
		private static Recipe RepairRecipe(ItemDrop.ItemData item)
		{
			if (!item.m_shared.m_canBeReparied || ObjectDB.instance == null)
			{
				return(null);
			}
			Recipe recipe = ObjectDB.instance.GetRecipe(item);
			if (recipe == null || (recipe.m_craftingStation == null && recipe.m_repairStation == null))
			{
				return(null);
			}
			return(recipe);
		}

		/// <summary>
		/// Checks whether a crafting station can repair an item with its recipe already looked up (see CanRepairAt)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="recipe">Its recipe (see RepairRecipe)</param>
		/// <param name="bench">The station</param>
		/// <returns>True when it can</returns>
		private static bool CanRepairWith(ItemDrop.ItemData item, Recipe recipe, CraftingStation bench)
		{
			return((RecipeStation(recipe, bench) || item.m_worldLevel < Game.m_worldLevel) && LevelRepairs(bench.GetLevel(), recipe.m_minStationLevel));
		}

		/// <summary>
		/// Checks whether a crafting station is of the kind a recipe is repaired or crafted at
		/// </summary>
		/// <param name="recipe">The recipe</param>
		/// <param name="bench">The station</param>
		/// <returns>True when it is</returns>
		private static bool RecipeStation(Recipe recipe, CraftingStation bench)
		{
			return((recipe.m_repairStation != null && recipe.m_repairStation.m_name == bench.m_name) || (recipe.m_craftingStation != null && recipe.m_craftingStation.m_name == bench.m_name));
		}

		/// <summary>
		/// Checks whether a station's level is high enough to repair what a recipe makes, the way the game decides for a
		/// player - a level past 4 counting as 4
		/// </summary>
		/// <param name="level">The station's level</param>
		/// <param name="needed">The level the recipe needs</param>
		/// <returns>True when it is</returns>
		internal static bool LevelRepairs(int level, int needed)
		{
			return(Mathf.Min(level, 4) >= needed);
		}

		/// <summary>
		/// Finds the village's station the viking repairs an item at, among those the vikings repair at (see
		/// RepairStationHashes) that can repair it (see CanRepairAt) - a hoe at a workbench, say, and a cultivator at a
		/// forge. It's the nearest, but in a city the Smithy's for gear and a farm's for a tool to work the fields with,
		/// and never one the viking's profession keeps it from (see RepairStationRules.Pick)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The station, or null when the village has none loaded it can use that can repair it</returns>
		private CraftingStation FindRepairStation(ItemDrop.ItemData item)
		{
			Recipe recipe = RepairRecipe(item);
			// The city's farm in the Meadows has no station to repair at
			if (recipe == null || lookAcross || AtOutpost())
			{
				return(null);
			}
			List<CraftingStation> benches = new List<CraftingStation>();
			List<RepairStationRules.Station> stations = new List<RepairStationRules.Station>();
			List<CityHomes.Place> places = null;
			foreach (CraftingStation bench in CraftingStation.m_allStations)
			{
				ZNetView view = ((bench != null) ? bench.m_nview : null);
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || System.Array.IndexOf(RepairStationHashes, zdo.GetPrefab()) < 0)
				{
					continue;
				}
				Vector3 at = bench.transform.position;
				if (!CanRepairWith(item, recipe, bench) || !village.OwnsPiece(at) || Avoided(zdo.m_uid) || !StationUsable(bench, zdo.m_uid))
				{
					continue;
				}
				places = (places ?? CityHomes.Places(village));
				benches.Add(bench);
				stations.Add(new RepairStationRules.Station { Place = RepairPlace(at, places), InRange = CityReaches(at), PastGates = PastGatesTonight(at), Distance = Vector3.Distance(at, transform.position) });
			}
			int pick = RepairStationRules.Pick(stations, IsFarmTool(item));
			return((pick >= 0) ? benches[pick] : null);
		}

		/// <summary>
		/// Works out where a station of the viking's village stands, for which gear is repaired at it (see
		/// RepairStationRules)
		/// </summary>
		/// <param name="point">Where the station stands</param>
		/// <param name="places">The city's buildings, none in a village that isn't a city (see CityHomes.Places)</param>
		/// <returns>Where</returns>
		private RepairStationRules.Place RepairPlace(Vector3 point, List<CityHomes.Place> places)
		{
			if (!village.IsCity())
			{
				return(RepairStationRules.Place.Village);
			}
			if (!CityRange.Allows(village, CityRange.Range.City, point))
			{
				return(RepairStationRules.Place.Farm);
			}
			string design = CityHomes.DesignAt(places, point, 0.5f);
			return((design != null && CityDesigns.Is(design, CityHomes.SmithName)) ? RepairStationRules.Place.Smithy : RepairStationRules.Place.InWalls);
		}

		/// <summary>
		/// The kinds of gear a viking crafts for itself, in the order it crafts them - a melee weapon, a bow or crossbow, a
		/// shield, armor for its chest, legs, head and shoulders, then the trinket it prefers (see TrinketKind)
		/// </summary>
		private static readonly string[] CraftedGearKinds = { "melee", "ranged", "Shield", "Chest", "Legs", "Helmet", "Shoulder", TrinketKind };

		/// <summary>
		/// The kind of gear a trinket is - one a viking crafts only while it wears none, and that its village works
		/// toward only once no viking has other gear to work toward (see PickGoal)
		/// </summary>
		private const string TrinketKind = "Trinket";

		/// <summary>
		/// The best gear of each kind FindGearCraftWork finds the viking can craft, with how much it's worth to it, filled
		/// again on each call rather than made anew
		/// </summary>
		private static readonly Dictionary<string, KeyValuePair<float, ArrowPlan>> gearCraftPicks = new Dictionary<string, KeyValuePair<float, ArrowPlan>>();

		/// <summary>
		/// Finds a weapon, armor, a shield or a trinket for the viking to craft - any the game has a recipe for that it
		/// would take up over its own (see VikingCore.WouldTakeUp), a trinket only while it wears none, when the village
		/// has a station of the recipe's level and its chests hold everything it takes, wood included, so it never goes
		/// out gathering for it, beyond what the village's missing pieces take (see LeavesRebuild) - the best of each kind it
		/// can make, in the order of CraftedGearKinds, one viking of the village arming itself at a time. It takes the piece
		/// up once it's crafted
		/// </summary>
		/// <remarks>
		/// A village seldom has what better gear takes unless players put it in its chests
		/// </remarks>
		/// <returns>The job, or null when there's nothing better it can craft</returns>
		private Job FindGearCraftWork()
		{
			if (IsDvergr() || viking == null || ObjectDB.instance == null || Time.time < nextGearCraftCheck || OtherDoing(ArmingKey))
			{
				return(null);
			}
			nextGearCraftCheck = Time.time + GearCraftCheckInterval;
			Dictionary<string, KeyValuePair<float, ArrowPlan>> picks = gearCraftPicks;
			picks.Clear();
			int wood = VillageWood();
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (!Crafts(recipe))
				{
					continue;
				}
				ItemDrop.ItemData item = ItemOf(recipe.m_item);
				string kind = ((item != null) ? CraftedGearKind(item) : null);
				if (kind == null || (kind == TrinketKind && humanoid.m_trinketItem != null) || !viking.WouldTakeUp(item))
				{
					continue;
				}
				float value = viking.GearValue(item);
				if (picks.TryGetValue(kind, out KeyValuePair<float, ArrowPlan> known) && known.Key >= value)
				{
					continue;
				}
				ArrowPlan plan = PlanCraft(item.m_dropPrefab.name, out string _);
				if (plan != null && plan.Wood <= wood && LeavesRebuild(plan))
				{
					picks[kind] = new KeyValuePair<float, ArrowPlan>(value, plan);
				}
			}
			foreach (string kind in CraftedGearKinds)
			{
				if (!picks.TryGetValue(kind, out KeyValuePair<float, ArrowPlan> pick))
				{
					continue;
				}
				ArrowPlan plan = pick.Value;
				string name = Localization.instance.Localize(ItemOf(plan.Prefab).m_shared.m_name);
				return(new WeaponJob(this, plan, plan.Prefab, "Crafting " + name, false, true));
			}
			return(null);
		}

		/// <summary>
		/// Finds which kind of gear a viking crafts for itself an item is (see CraftedGearKinds)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its kind, or null when it isn't a weapon other than a torch or a pickaxe, armor, a shield or one of
		/// the trinkets vikings wear (see AdrenalineTrinkets)</returns>
		private static string CraftedGearKind(ItemDrop.ItemData item)
		{
			ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
			if (type == ItemDrop.ItemData.ItemType.Shield || type == ItemDrop.ItemData.ItemType.Chest || type == ItemDrop.ItemData.ItemType.Legs || type == ItemDrop.ItemData.ItemType.Helmet || type == ItemDrop.ItemData.ItemType.Shoulder)
			{
				return(type.ToString());
			}
			if (type == ItemDrop.ItemData.ItemType.Trinket)
			{
				return((item.m_dropPrefab != null && AdrenalineTrinkets.IsTrinket(item.m_dropPrefab.name)) ? TrinketKind : null);
			}
			if (!item.IsWeapon() || type == ItemDrop.ItemData.ItemType.Torch || item.m_shared.m_damages.m_pickaxe > 0f)
			{
				return(null);
			}
			return(VikingCore.IsRanged(item) ? "ranged" : "melee");
		}

		/// <summary>
		/// Repairing its gear at the village's workbench, forge, black forge or galdr table - walking to the station and
		/// working at it with the player's crafting animation, then repairing a piece the station can repair, the most
		/// worn first, with the station's repair sound, until every piece it can repair there is as good as new
		/// </summary>
		private class GearJob : Job
		{
			private readonly CraftingStation bench;
			private readonly bool urgent;
			private readonly float giveUpAt;
			private float workUntil = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="workbench">The workbench</param>
			/// <param name="first">Whether the repair came ahead of its other work or its bed (see FindUrgentGearWork), so
			/// it leaves such repairs for UrgentGearRetry when it can't get there within UrgentGearGiveUp</param>
			public GearJob(VillageLife owner, CraftingStation workbench, bool first = false) : base(owner)
			{
				bench = workbench;
				urgent = first;
				giveUpAt = Time.time + UrgentGearGiveUp;
			}

			/// <summary>
			/// Walks to the workbench and repairs its gear there a piece at a time
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once there's nothing left to repair, or it can't get to the workbench</returns>
			public override bool Tick(float dt)
			{
				if (bench == null)
				{
					return(true);
				}
				ItemDrop.ItemData worn = life.WornGear(bench, 1f);
				if (workUntil >= 0f)
				{
					life.Face(bench.transform.position);
					if (Time.time < workUntil)
					{
						return(false);
					}
					workUntil = -1f;
					if (worn != null)
					{
						// The more worn it was, the more repairing it raises the skill, the same as a player's
						float max = worn.GetMaxDurability();
						life.RaiseSkill(Skills.SkillType.Crafting, ((max > 0f) ? 1f - worn.m_durability / max : 0f));
						life.LogGearRepaired(worn, bench);
						worn.m_durability = max;
						VillageSignals.SendEffect(VillageSignals.GearRepairEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
					}
					return(false);
				}
				if (worn == null)
				{
					return(true);
				}
				if (!life.GoToStation(dt, bench))
				{
					bool late = (urgent && Time.time >= giveUpAt);
					if (urgent && (late || life.moveFailed))
					{
						GiveUpUrgent(late);
					}
					return(late || life.moveFailed);
				}
				life.Face(bench.transform.position);
				life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
				workUntil = Time.time + GearRepairTime;
				return(false);
			}

			/// <summary>
			/// Leaves urgent repairs for UrgentGearRetry, so the viking goes on to its bed or its other work, and writes it to
			/// the log in a test run or debug mode
			/// </summary>
			/// <param name="late">Whether its time to get there ran out, rather than its walk failing</param>
			private void GiveUpUrgent(bool late)
			{
				life.nextUrgentGear = Time.time + UrgentGearRetry;
				string why = (late ? "its time to get there ran out" : "its walk there failed");
				TestLog.Count("Urgent gear repairs given up on, by why", why);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Repair first: " + life.LogName() + " gives up on repairing its gear at the " + Utils.GetPrefabName(bench.gameObject) + " at " + Coords.Of(bench.transform.position, "F1") + " for " + UrgentGearRetry.ToString("F0") + "s, as " + why);
				}
			}

			/// <summary>
			/// Stops working at the workbench, putting away the village's butcher knife when the viking kept it for
			/// repairing (see PutButcherKnifeAway)
			/// </summary>
			public override void End()
			{
				life.SetCrafting(0);
				life.PutButcherKnifeAway();
			}
		}
	}
}
