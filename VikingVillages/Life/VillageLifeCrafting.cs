using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Crafting - planning what a viking crafts from the game's recipes, getting what it takes from the village's
	/// chests or gathering it, and the station it crafts at
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds the job that gets something the viking is short of to craft with - foraging for it when it's picked,
		/// like flint or stone, or else hunting only the prey or birds that drop it, like greylings for resin, boars for
		/// leather or birds for feathers - from the Plains on, as a party for prey that isn't only for archers (see
		/// HuntParty) - or with nothing wild about that drops it, slaughtering one of the village's livestock that does -
		/// one viking at a time for each, and none while it's badly hurt
		/// </summary>
		/// <remarks>
		/// What drops what comes from the game's own drop tables (see Drops), so a recipe's ingredients are gathered
		/// wherever the game has them come from
		/// </remarks>
		/// <param name="item">The ingredient's prefab name, or null</param>
		/// <returns>The job, or null when there's nothing to gather it from</returns>
		private Job GatherFor(string item)
		{
			if (string.IsNullOrEmpty(item) || Wounded())
			{
				return(null);
			}
			if (!OtherDoing(ForagingKey) && FindForage(item, out Vector3 _) != null)
			{
				return(new ForageJob(this, item));
			}
			bool archer = HasBow(humanoid);
			if (OtherDoing(HuntingKey))
			{
				return(null);
			}
			if (FindPrey(archer, item, false) != null || (archer && FindBird(item) != null))
			{
				return(new HuntJob(this, archer, item, false));
			}
			// From the Plains on, prey that isn't only for archers is hunted by a party (see HuntParty)
			if (CanLeadParty(item))
			{
				Job led = LeadParty(item);
				if (led != null)
				{
					return(led);
				}
			}
			// With nothing wild about that drops it, it slaughters one of the village's livestock, which its pen brings
			// back (see VikingFarmRespawnPatch)
			if (FindPrey(archer, item, true) != null && !WaitsForButcherKnife())
			{
				return(new HuntJob(this, archer, item, true));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a creature or bird drops something when it's killed, from the game's drop tables for its prefab,
		/// remembering what each prefab drops
		/// </summary>
		/// <param name="creature">The creature or bird</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it drops it</returns>
		private static bool Drops(GameObject creature, string item)
		{
			string name = Utils.GetPrefabName(creature);
			if (!dropsByPrefab.TryGetValue(name, out HashSet<string> drops))
			{
				drops = new HashSet<string>();
				GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
				CharacterDrop characterDrop = ((prefab != null) ? prefab.GetComponent<CharacterDrop>() : null);
				if (characterDrop != null)
				{
					foreach (CharacterDrop.Drop drop in characterDrop.m_drops)
					{
						if (drop != null && drop.m_prefab != null)
						{
							drops.Add(drop.m_prefab.name);
						}
					}
				}
				DropOnDestroyed destroyed = ((prefab != null) ? prefab.GetComponent<DropOnDestroyed>() : null);
				if (destroyed != null && destroyed.m_dropWhenDestroyed != null)
				{
					foreach (DropTable.DropData drop in destroyed.m_dropWhenDestroyed.m_drops)
					{
						if (drop.m_item != null)
						{
							drops.Add(drop.m_item.name);
						}
					}
				}
				dropsByPrefab[name] = drops;
			}
			return(drops.Contains(item));
		}

		/// <summary>
		/// Works out what an item the viking crafts for itself takes, like its torch or a hoe, from the game's recipe for
		/// it - the wood, everything else, which has to be carried for crafting or in the village's chests, and the
		/// station it's crafted at, if any, which the village has to have at the recipe's level
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="missing">Set to the first ingredient the village is short of, or null</param>
		/// <param name="turnedOff">True to use the game's recipe even when the game has turned it off</param>
		/// <param name="from">The chests the ingredients come from, or null for all the village's chests the viking may
		/// use</param>
		/// <returns>The item, or null when the game has no recipe for it, the village has no station for it, or it's
		/// short of an ingredient</returns>
		private ArrowPlan PlanCraft(string prefab, out string missing, bool turnedOff = false, List<Container> from = null)
		{
			missing = null;
			Recipe recipe = CraftRecipe(prefab, turnedOff);
			if (recipe == null)
			{
				return(null);
			}
			CraftingStation station = null;
			if (recipe.m_craftingStation != null)
			{
				station = FindStation(recipe.m_craftingStation.gameObject.name.GetStableHashCode());
				if (station == null || station.GetLevel() < recipe.m_minStationLevel)
				{
					return(null);
				}
			}
			ArrowPlan plan = new ArrowPlan { Prefab = prefab, Batch = Mathf.Max(1, recipe.m_amount), Station = station };
			List<Container> chests = (from ?? UsableChests());
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				int amount = CraftAmount(requirement, 1);
				if (amount <= 0)
				{
					continue;
				}
				string name = requirement.m_resItem.gameObject.name;
				if (WoodItems.Contains(name))
				{
					plan.Wood += amount;
				}
				else if (CraftStock(name, chests) >= amount)
				{
					plan.Others.Add(new KeyValuePair<string, int>(name, amount));
				}
				else
				{
					missing = name;
					return(null);
				}
			}
			return(plan);
		}

		/// <summary>
		/// Checks whether a recipe crafts its item, rather than only upgrading one a player already has
		/// </summary>
		/// <param name="recipe">The recipe, or null</param>
		/// <returns>True when it does</returns>
		private static bool Crafts(Recipe recipe)
		{
			return(recipe != null && recipe.m_enabled && recipe.m_item != null && !recipe.m_noCraftOnlyUpgrade);
		}

		/// <summary>
		/// Finds the game's first recipe that crafts an item (see Crafts)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="turnedOff">True to take its first recipe even when the game has turned it off or it only
		/// upgrades</param>
		/// <returns>The recipe, or null when there's none</returns>
		private static Recipe CraftRecipe(string prefab, bool turnedOff = false)
		{
			foreach (Recipe recipe in RecipeIndex.For(prefab))
			{
				if (turnedOff || Crafts(recipe))
				{
					return(recipe);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets how much of an ingredient crafting or upgrading an item at a workbench or forge takes - none of one only
		/// an upgrader station takes, which the game leaves out at any other station, the way the vikings craft
		/// </summary>
		/// <param name="requirement">The ingredient, or null</param>
		/// <param name="quality">The quality crafted, 1 for a new item</param>
		/// <returns>How much it takes, or 0</returns>
		private static int CraftAmount(Piece.Requirement requirement, int quality)
		{
			if (requirement == null || requirement.m_resItem == null || requirement.m_upgraderResource)
			{
				return(0);
			}
			return(requirement.GetAmount(quality));
		}

		/// <summary>
		/// Arrows, a torch or a hoe a viking can craft, or a piece of its gear it can upgrade - what it crafts, how many a
		/// craft makes, the wood it takes, what else it takes and how much, the station it's crafted at, or null for one
		/// crafted anywhere, how much an arrow deals, whether they're silver arrows (see FindSilverArrowWork) or wooden
		/// arrows to train with (see TrainingArrowPlan), what a city's Smith, Weaver or Tavernkeeper crafts for its chests
		/// (see FindCityArrowWork and FindCityCraftWork) with whether the city still wants it, null for the Smith's arrows,
		/// and for an upgrade, the piece and the quality it's raised to, or for a weapon lined with
		/// silver (see FindLiningWork), the weapon at its own quality
		/// </summary>
		private class ArrowPlan
		{
			public bool ForCity;
			public System.Func<bool> CityWanted;
			public string Prefab;
			public int Batch;
			public int Wood;
			public readonly List<KeyValuePair<string, int>> Others = new List<KeyValuePair<string, int>>();
			public CraftingStation Station;
			public float Damage;
			public bool Silver;
			public bool Training;
			public ItemDrop.ItemData Upgrade;
			public int Quality;
			public bool Lines;
		}

		/// <summary>
		/// Picks a material the vikings build or craft with that's in the village's chests, at random, for a talk (see
		/// VikingSpeech.IsMaterial) - each kind of item looked at once, and only the one picked put in words, as a
		/// city's chests hold thousands of stacks
		/// </summary>
		/// <returns>Its name, in lowercase, or "" when the chests hold none</returns>
		private string VillageMaterial()
		{
			if (village == null)
			{
				return("");
			}
			ZDOID id = village.Zdo.m_uid;
			if (!materialKinds.TryGetValue(id, out MaterialKinds known) || Time.time >= known.Until)
			{
				known = new MaterialKinds { Until = Time.time + MaterialKindsLife };
				HashSet<string> seen = new HashSet<string>();
				foreach (Container chest in UsableChests())
				{
					foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
					{
						if (item != null && seen.Add(item.m_shared.m_name) && VikingSpeech.IsMaterial(item))
						{
							known.Kinds.Add(item);
						}
					}
				}
				materialKinds[id] = known;
			}
			return((known.Kinds.Count > 0) ? VikingSpeech.MaterialName(known.Kinds[Random.Range(0, known.Kinds.Count)]) : "");
		}

		/// <summary>
		/// The kinds of material each village's chests held when they were last looked through for a talk (see
		/// VillageMaterial), by its generator's ZDO, and how long that's kept, in seconds - talks come often, and a city's
		/// chests hold thousands of stacks
		/// </summary>
		private static readonly Dictionary<ZDOID, MaterialKinds> materialKinds = new Dictionary<ZDOID, MaterialKinds>();
		private const float MaterialKindsLife = 30f;

		/// <summary>
		/// The kinds of material a village's chests held, one item of each, and until when, by Time.time
		/// </summary>
		private class MaterialKinds
		{
			public readonly List<ItemDrop.ItemData> Kinds = new List<ItemDrop.ItemData>();
			public float Until;
		}

		/// <summary>
		/// Counts how many of an ingredient the viking carries for crafting and the village's chests hold
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <returns>How many</returns>
		private int CraftStock(string name, List<Container> chests)
		{
			int count = CarriedCraft(name);
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == name && !VikingItems.IsCarried(item))
					{
						count += item.m_stack;
					}
				}
			}
			return(count);
		}

		/// <summary>
		/// What the viking has written to the log that it leaves for its village's goal, each as the goal, what it would
		/// craft and the ingredient (see NoteLeftForGoal), so each is written once
		/// </summary>
		private readonly HashSet<string> leftForGoal = new HashSet<string>();

		/// <summary>
		/// Checks whether the viking has enough of an ingredient to craft or upgrade something with - in what it carries
		/// for crafting and the village's chests, beyond what the village's goal needs of it (see GoalHold), noting it
		/// when it leaves the ingredient for the goal
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="amount">How many it takes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="crafting">The prefab name of what it would craft or upgrade</param>
		/// <param name="quality">The quality it would craft or upgrade it to - 1 for a new item</param>
		/// <returns>True when it has</returns>
		private bool HasSpare(string name, int amount, List<Container> chests, string crafting, int quality)
		{
			int stock = CraftStock(name, chests);
			if (stock < amount)
			{
				return(false);
			}
			int held = GoalHold(name, crafting, quality);
			if (stock - held >= amount)
			{
				return(true);
			}
			NoteLeftForGoal(name, crafting, held, stock);
			return(false);
		}

		/// <summary>
		/// Writes to the log, once for each goal, craft and ingredient, that the viking leaves an ingredient for its
		/// village's goal rather than craft or upgrade something else with it
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="crafting">The prefab name of what it would have crafted or upgraded</param>
		/// <param name="held">How many the goal needs</param>
		/// <param name="stock">How many it carries for crafting and the chests hold</param>
		private void NoteLeftForGoal(string name, string crafting, int held, int stock)
		{
			if (!(TestLog.On || Player.m_debugMode) || village == null || village.Zdo == null)
			{
				return;
			}
			string goal = GoalHoldKey(village.Zdo.GetString(GoalKey, ""), village.Zdo.GetInt(GoalQualityKey, 1));
			if (!leftForGoal.Add(goal + "|" + crafting + "|" + name))
			{
				return;
			}
			TestLog.Count("Left for the village's goal", name);
			Plugin.Log.LogInfo("Goal: " + TestLog.Name(humanoid) + " leaves the village's " + stock + " " + name + " for its goal of " + goal + ", which needs " + held + ", rather than using it for " + crafting);
		}

		/// <summary>
		/// Counts how many of an ingredient the viking carries for crafting
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <returns>How many</returns>
		private int CarriedCraft(string name)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryCraft) && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == name)
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds an ingredient other than wood the viking still needs for a batch of arrows
		/// </summary>
		/// <param name="plan">The arrows</param>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="needed">How many more it needs</param>
		/// <returns>False when it carries everything</returns>
		private bool MissingCraft(ArrowPlan plan, out string name, out int needed)
		{
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				int shortBy = other.Value - CarriedCraft(other.Key);
				if (shortBy > 0)
				{
					name = other.Key;
					needed = shortBy;
					return(true);
				}
			}
			name = null;
			needed = 0;
			return(false);
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding an ingredient
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="from">The chests to look in, or null for all the village's chests the viking may use</param>
		/// <returns>The chest, or null when none holds any</returns>
		private Container ChestWithCraft(string name, List<Container> from = null)
		{
			return(Nearest(((from != null) ? from.FindAll(Usable) : UsableChests()).FindAll((Container chest) => !Avoided(chest.m_nview.GetZDO().m_uid) && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == name && !VikingItems.IsCarried(item)))));
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding an ingredient that the viking would use but for another
		/// viking or a player having it open (see OpenByOther) - not one it's leaving alone after it couldn't get to it
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="from">The chests to look in, or null for all the village's chests</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container BusyChestWithCraft(string name, List<Container> from = null)
		{
			return(Nearest(((from != null) ? from : VillageChests(village)).FindAll((Container chest) => chest != null && chest.m_nview != null && chest.m_nview.IsValid() && IsVillageChest(village, chest) && !Avoided(chest.m_nview.GetZDO().m_uid) && OpenByOther(chest) && CityChests.Held(chest, name) > 0)));
		}

		/// <summary>
		/// Takes an ingredient out of a chest the viking has reached, as many as it needs and can carry, to carry for
		/// crafting
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="wanted">How many it needs</param>
		/// <returns>How many it took</returns>
		private int TakeCraft(Container chest, string name, int wanted)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int taken = 0;
			foreach (ItemDrop.ItemData item in store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == name && !VikingItems.IsCarried(stored)))
			{
				if (taken >= wanted)
				{
					break;
				}
				int took = Carry(item, Mathf.Min(wanted - taken, item.m_stack), CarryCraft);
				if (took <= 0)
				{
					break;
				}
				store.RemoveItem(item, took);
				taken += took;
			}
			return(taken);
		}

		/// <summary>
		/// Uses up the ingredients other than wood a batch of arrows takes from what the viking carries for crafting
		/// </summary>
		/// <param name="plan">The arrows</param>
		/// <returns>False when it didn't carry them all, and nothing was used</returns>
		private bool UseCraft(ArrowPlan plan)
		{
			if (MissingCraft(plan, out string _, out int _))
			{
				return(false);
			}
			Inventory inventory = humanoid.GetInventory();
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				int left = other.Value;
				foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == other.Key))
				{
					if (left <= 0)
					{
						break;
					}
					int used = Mathf.Min(left, item.m_stack);
					inventory.RemoveItem(item, used);
					left -= used;
				}
			}
			return(true);
		}

		/// <summary>
		/// Has the viking carry what it carries for crafting back to a chest as loot, once it's done crafting
		/// </summary>
		private void ReturnCraft()
		{
			Inventory inventory = humanoid.GetInventory();
			bool changed = false;
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft)))
			{
				item.m_customData[VikingItems.CarryKey] = CarryLoot;
				LogCraftLeftover(item);
				changed = true;
			}
			if (changed)
			{
				inventory.Changed();
			}
		}

		/// <summary>
		/// Finds the nearest crafting station of a kind in the village that a viking can use (see StationUsable) and
		/// isn't leaving alone after it couldn't get to it (see GoToStation)
		/// </summary>
		/// <param name="prefab">The station's prefab hash</param>
		/// <returns>The station, or null when the village has none loaded it can use</returns>
		private CraftingStation FindStation(int prefab)
		{
			CraftingStation nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (CraftingStation bench in CraftingStation.m_allStations)
			{
				ZNetView view = ((bench != null) ? bench.m_nview : null);
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || zdo.GetPrefab() != prefab || !village.OwnsPiece(bench.transform.position) || Avoided(zdo.m_uid))
				{
					continue;
				}
				float distance = Vector3.Distance(bench.transform.position, transform.position);
				if (distance < nearestDistance && StationUsable(bench, zdo.m_uid))
				{
					nearest = bench;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// How recently the viking has to have walked toward a crafting station for its job for being freed on the way
		/// to leave the station alone, in seconds (see GiveUpStationWalk)
		/// </summary>
		private const float StationWalkRecent = 1f;

		/// <summary>
		/// The crafting station the viking last walked toward for its job, and when, so being freed on the way there
		/// leaves it alone (see GiveUpStationWalk)
		/// </summary>
		private CraftingStation stationWalk;
		private float stationWalkAt = -1f;

		/// <summary>
		/// How far out in front of a crafting station a viking walks to use it, in meters - its front being the way it
		/// faces, which furnishing keeps clear (see VillageFurnishing.StationFrontClear), or its back when only that has
		/// floor to stand on (see StationFront)
		/// </summary>
		private const float StationFrontOut = 1f;

		/// <summary>
		/// How near the spot in front of or behind a crafting station the navmesh has to come across the ground, and how
		/// far above or below the spot it can lie, for the spot to count as on floor a viking can stand on, in meters
		/// (see StationFront)
		/// </summary>
		internal const float StationFrontFloor = 1f;
		private const float StationFrontRise = 0.5f;

		/// <summary>
		/// The crafting station whose spot to work at it from the viking last settled on, and the spot, kept while it
		/// walks there, since GoToStation runs every update (see StationFront)
		/// </summary>
		private CraftingStation stationFrontOf;
		private Vector3 stationFront;

		/// <summary>
		/// The crafting stations worked from behind that have been written to the log this session (see StationFront)
		/// </summary>
		private static readonly HashSet<ZDOID> stationBackLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Works out the spot a viking walks to to work at a crafting station - StationFrontOut out in front of it, the
		/// way it faces, or as far out behind it when only that side has floor to stand on (see StationFrontBehind), like
		/// a forge in a mirrored city building, which is turned half round to stand as its mirror image (see
		/// BlueprintMirror) and so faces the wall behind it. The spot is kept for the station once either side has floor,
		/// and worked out again while neither has, as before the navmesh there is built
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The spot</returns>
		private Vector3 StationFront(CraftingStation station)
		{
			if (station == stationFrontOf)
			{
				return(stationFront);
			}
			Vector3 forward = Flat(station.transform.forward) * StationFrontOut;
			Vector3 ahead = station.transform.position + forward;
			Vector3 behind = station.transform.position - forward;
			float aheadOff = StationFloorOff(ahead);
			float behindOff = StationFloorOff(behind);
			bool back = StationFrontBehind(aheadOff, behindOff);
			Vector3 front = (back ? behind : ahead);
			if (aheadOff <= StationFrontFloor || behindOff <= StationFrontFloor)
			{
				stationFrontOf = station;
				stationFront = front;
			}
			if (back)
			{
				LogStationBack(station, ahead, behind, behindOff);
			}
			return(front);
		}

		/// <summary>
		/// Checks whether a viking works at a crafting station from behind it - when the spot in front of it has no floor
		/// to stand on and the spot behind it has, so a station facing a wall is worked at from the room it stands in,
		/// while one with floor in front, or none on either side, is worked at from the front
		/// </summary>
		/// <param name="aheadOff">How far across the ground the navmesh nearest the spot in front of it is from that spot,
		/// in meters, or float.MaxValue when none is near (see StationFloorOff)</param>
		/// <param name="behindOff">The same for the spot behind it</param>
		/// <returns>True when it does</returns>
		internal static bool StationFrontBehind(float aheadOff, float behindOff)
		{
			return(aheadOff > StationFrontFloor && behindOff <= StationFrontFloor);
		}

		/// <summary>
		/// Measures how far across the ground the navmesh nearest a spot by a crafting station is from it, counting only
		/// navmesh within StationFrontRise above or below the spot - so the ground outside a house, a floor below the
		/// station's, isn't taken for floor in front of it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The distance, in meters, or float.MaxValue when no navmesh is near</returns>
		private static float StationFloorOff(Vector3 spot)
		{
			if (!NavmeshPoints.FindValidPoint(out Vector3 point, spot, StationFrontFloor + StationFrontRise, Pathfinding.AgentType.Humanoid) || Mathf.Abs(point.y - spot.y) > StationFrontRise)
			{
				return(float.MaxValue);
			}
			return(Utils.DistanceXZ(point, spot));
		}

		/// <summary>
		/// Counts a crafting station worked at from behind (see StationFront), and in a test run or debug mode writes it
		/// to the log the first time this session
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="ahead">The spot in front of it, with no floor</param>
		/// <param name="behind">The spot behind it</param>
		/// <param name="behindOff">How far the navmesh nearest the spot behind it is from that spot, in meters</param>
		private void LogStationBack(CraftingStation station, Vector3 ahead, Vector3 behind, float behindOff)
		{
			ZNetView view = station.GetComponent<ZNetView>();
			if (view == null || !view.IsValid() || !stationBackLogged.Add(view.GetZDO().m_uid))
			{
				return;
			}
			TestLog.Count("Stations worked from behind", Utils.GetPrefabName(station.gameObject));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Station back: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") works at the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " from behind it, at " + Coords.Of(behind, "F1") + " with the navmesh " + behindOff.ToString("F2") + "m from it - the spot in front of it at " + Coords.Of(ahead, "F1") + " has no floor within " + StationFrontFloor.ToString("F0") + "m across and " + StationFrontRise.ToString("F1") + "m up or down");
			}
		}

		/// <summary>
		/// The height above the ground the viking looks at a crafting station from, and the height above the station's
		/// foot it looks at, in meters (see SeesStation)
		/// </summary>
		private const float StationEyeHeight = 1.2f;
		private const float StationLookHeight = 0.8f;

		/// <summary>
		/// The layers a wall between a viking and a crafting station is looked for on
		/// </summary>
		private static int stationSightMask;

		/// <summary>
		/// Walks the viking to the front of a crafting station to work at it (see StationFront) - near enough to it (see
		/// WithinStationReach), with no wall, floor or roof between them, so it doesn't work at one from the far side of
		/// a house's wall - leaving the station alone (see Avoid) when the walk fails or ends out of its reach or with a
		/// wall still between them, so a station it can't get to - in a house with no navmesh inside, say - isn't walked
		/// to again and again by one viking after another (see FindStation)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="station">The station</param>
		/// <returns>True once it's within reach, false while it walks there or once it gave up, which sets
		/// moveFailed</returns>
		private bool GoToStation(float dt, CraftingStation station)
		{
			Vector3 front = StationFront(station);
			if (AtStation(station, front, out Collider _))
			{
				stationWalk = null;
				return(true);
			}
			stationWalk = station;
			stationWalkAt = Time.time;
			// Go counts the viking there within ArriveReach of the spot, whatever reach it's given
			if (Go(dt, front, ArriveReach, false))
			{
				stationWalk = null;
				Collider blocker = null;
				if (!moveFailed && AtStation(station, front, out blocker))
				{
					return(true);
				}
				Avoid(station.GetComponent<ZNetView>());
				LogStationNavmesh(station, StationMissWhy(moveFailed, blocker), StationMissHow(front, moveFailed, blocker));
				moveFailed = true;
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking is near enough a crafting station to work at it - within CraftReach of it, or within
		/// ArriveReach of the spot in front of it that it walks to (see GoToStation), since walking counts it there once
		/// it's that near
		/// </summary>
		/// <param name="toStation">How far it stands from the station, seen from above, in meters</param>
		/// <param name="toFront">How far it stands from the spot in front of the station, seen from above, in
		/// meters</param>
		/// <returns>True when it is</returns>
		internal static bool WithinStationReach(float toStation, float toFront)
		{
			return(toStation <= CraftReach || toFront <= ArriveReach);
		}

		/// <summary>
		/// Checks whether the viking can work at a crafting station from where it stands - near enough to it (see
		/// WithinStationReach) and with nothing between them (see SeesStation)
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="front">The spot in front of the station it walks to</param>
		/// <param name="blocker">Set to what stands between them when it's near enough but can't see the station, or
		/// null</param>
		/// <returns>True when it can</returns>
		private bool AtStation(CraftingStation station, Vector3 front, out Collider blocker)
		{
			blocker = null;
			if (!WithinStationReach(Utils.DistanceXZ(station.transform.position, transform.position), Utils.DistanceXZ(front, transform.position)))
			{
				return(false);
			}
			return(SeesStation(transform.position, station, out blocker));
		}

		/// <summary>
		/// Says for the totals why a viking's walk to a crafting station failed (see GoToStation)
		/// </summary>
		/// <param name="walkFailed">True when its walk there gave up</param>
		/// <param name="blocker">What stood between it and the station, or null</param>
		/// <returns>The words, like "stopped out of its reach"</returns>
		private static string StationMissWhy(bool walkFailed, Collider blocker)
		{
			if (walkFailed)
			{
				return("walk gave up");
			}
			return((blocker != null) ? "a " + BlockerName(blocker) + " between them" : "stopped out of its reach");
		}

		/// <summary>
		/// Describes for the log how a viking's walk to a crafting station failed (see GoToStation)
		/// </summary>
		/// <param name="front">The spot in front of the station it walked to</param>
		/// <param name="walkFailed">True when its walk there gave up</param>
		/// <param name="blocker">What stood between it and the station, or null</param>
		/// <returns>The words, like "it reached the spot in front of it at (...), 0.4m off, with the woodwall at (...)
		/// between them"</returns>
		private string StationMissHow(Vector3 front, bool walkFailed, Collider blocker)
		{
			string spot = "the spot in front of it at " + Coords.Of(front, "F1");
			string off = Utils.DistanceXZ(front, transform.position).ToString("F1") + "m";
			if (walkFailed)
			{
				return("its walk to " + spot + " gave up " + off + " short of it");
			}
			if (blocker == null)
			{
				return("it stopped " + off + " from " + spot + ", out of its reach");
			}
			Piece piece = blocker.GetComponentInParent<Piece>();
			Vector3 at = ((piece != null) ? piece.transform.position : blocker.bounds.center);
			return("it reached " + spot + ", " + off + " off, with the " + BlockerName(blocker) + " at " + Coords.Of(at, "F1") + " between them");
		}

		/// <summary>
		/// Names what stands between a viking and a crafting station (see SeesStation)
		/// </summary>
		/// <param name="blocker">Its collider</param>
		/// <returns>The prefab name of its piece, or the collider's object's name when it isn't a piece's</returns>
		private static string BlockerName(Collider blocker)
		{
			Piece piece = blocker.GetComponentInParent<Piece>();
			return((piece != null) ? Utils.GetPrefabName(piece.gameObject) : blocker.gameObject.name);
		}

		/// <summary>
		/// Turns a direction flat onto the ground
		/// </summary>
		/// <param name="direction">The direction</param>
		/// <returns>It, level and of length 1, or forward when it points straight up or down</returns>
		private static Vector3 Flat(Vector3 direction)
		{
			direction.y = 0f;
			return((direction.sqrMagnitude > 0.0001f) ? direction.normalized : Vector3.forward);
		}

		/// <summary>
		/// Checks whether a viking standing at a spot could work at a crafting station - that no wall, floor, roof or
		/// door stands between its eyes and the station, the way a player can only use a station they can see. The
		/// station, its upgrades and furniture don't count, since they don't part a room
		/// </summary>
		/// <param name="spot">Where the viking stands</param>
		/// <param name="station">The station</param>
		/// <param name="blocker">Set to the collider of what stands between them, or null</param>
		/// <returns>True when nothing stands between them</returns>
		private static bool SeesStation(Vector3 spot, CraftingStation station, out Collider blocker)
		{
			blocker = null;
			if (stationSightMask == 0)
			{
				stationSightMask = LayerMask.GetMask("piece", "static_solid");
			}
			Vector3 from = spot + Vector3.up * StationEyeHeight;
			Vector3 to = station.transform.position + Vector3.up * StationLookHeight;
			Vector3 line = to - from;
			foreach (RaycastHit hit in Physics.RaycastAll(from, line.normalized, line.magnitude, stationSightMask, QueryTriggerInteraction.Ignore))
			{
				Piece piece = hit.collider.GetComponentInParent<Piece>();
				if (piece == null)
				{
					blocker = hit.collider;
					return(false);
				}
				if (piece.GetComponent<CraftingStation>() != null || piece.GetComponent<StationExtension>() != null)
				{
					continue;
				}
				if (piece.m_category == Piece.PieceCategory.BuildingWorkbench || piece.m_category == Piece.PieceCategory.BuildingStonecutter || piece.m_category == Piece.PieceCategory.DeepNorth)
				{
					blocker = hit.collider;
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// The crafting stations whose house's navmesh has been written to the log this session (see LogStationNavmesh)
		/// </summary>
		private static readonly HashSet<ZDOID> stationNavmeshLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Counts in the totals why a viking couldn't get to a crafting station, each time, and writes to the log, in a
		/// test run or debug mode, the navmesh across the floor of the house the station stands in (see
		/// VillageFurnishing.DescribeStationNavmesh) the first time this session a viking couldn't get to it - showing
		/// whether its house's floor has too little headroom for the navmesh or has headroom but no navmesh, like a house
		/// too small to keep its own once its doors are shut
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="why">Why, for the totals, like "walk gave up"</param>
		/// <param name="how">How the viking failed to get there, like "its walk to the spot in front of it at (...) gave
		/// up 2.5m short of it"</param>
		private void LogStationNavmesh(CraftingStation station, string why, string how)
		{
			TestLog.Count("Stations out of reach, by why", why);
			if (!(TestLog.On || Player.m_debugMode) || village == null)
			{
				return;
			}
			ZNetView view = station.GetComponent<ZNetView>();
			if (view == null || !view.IsValid() || !stationNavmeshLogged.Add(view.GetZDO().m_uid))
			{
				return;
			}
			TestLog.Count("Stations out of reach, by station", Utils.GetPrefabName(station.gameObject));
			Plugin.Log.LogInfo("Station navmesh: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") couldn't get to the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - " + how + ", " + Utils.DistanceXZ(transform.position, station.transform.position).ToString("F1") + "m from it - " + VillageFurnishing.DescribeStationNavmesh(village, station));
		}

		/// <summary>
		/// Leaves the crafting station the viking was walking to for its job alone, the way a failed walk there does
		/// (see GoToStation), when it was walking there just now - for a viking freed after getting nowhere on its way
		/// (see FreeIfTrapped)
		/// </summary>
		/// <returns>The station, or null when it wasn't walking to one</returns>
		private CraftingStation GiveUpStationWalk()
		{
			CraftingStation station = stationWalk;
			stationWalk = null;
			if (station == null || job == null || Time.time - stationWalkAt > StationWalkRecent)
			{
				return(null);
			}
			Avoid(station.GetComponent<ZNetView>());
			LogStationNavmesh(station, "freed on its way", "it was freed on its way there");
			return(station);
		}

		/// <summary>
		/// Describes for the log the crafting station a freed viking leaves alone (see GiveUpStationWalk)
		/// </summary>
		/// <param name="station">The station, or null</param>
		/// <returns>The words, like ", leaving the forge at (...) it was walking to alone", or nothing for no
		/// station</returns>
		private static string StationLeftNote(CraftingStation station)
		{
			return((station != null) ? ", leaving the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " it was walking to alone" : "");
		}

		/// <summary>
		/// Checks whether a viking can use a crafting station, the same as a player - under a roof and covered enough
		/// when the station needs one, like a workbench or forge, and with a fire going when it needs one - remembering
		/// the answer for StationCheckTime, since the roof check casts many rays
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="id">Its ZDO</param>
		/// <returns>True when it can</returns>
		private static bool StationUsable(CraftingStation station, ZDOID id)
		{
			if (stationChecks.TryGetValue(id, out KeyValuePair<float, bool> known) && Time.time < known.Key)
			{
				return(known.Value);
			}
			if (stationChecks.Count > StationChecksMax)
			{
				stationChecks.Clear();
			}
			bool usable = true;
			if (station.m_craftRequireRoof && station.m_roofCheckPoint != null)
			{
				Cover.GetCoverForPoint(station.m_roofCheckPoint.position, out float cover, out bool underRoof);
				usable = (underRoof && cover >= StationMinCover);
			}
			if (station.m_craftRequireFire && !station.m_haveFire)
			{
				usable = false;
			}
			stationChecks[id] = new KeyValuePair<float, bool>(Time.time + StationCheckTime, usable);
			return(usable);
		}

		/// <summary>
		/// Sets the viking's crafting animation - the station's, or 0 to stop
		/// </summary>
		/// <param name="animation">The animation</param>
		private void SetCrafting(int animation)
		{
			if (humanoid != null && humanoid.m_zanim != null)
			{
				humanoid.m_zanim.SetInt(VikingPoses.CraftingInt, animation);
			}
		}
	}
}
