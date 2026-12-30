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
		/// like flint or stone, or else hunting only the prey or birds that drop it, like greylings and greydwarfs for resin,
		/// boars for leather or birds for feathers - from the Plains on, as a party for prey that isn't only for archers (see
		/// HuntParty) - or with nothing wild about that drops it, slaughtering one of the village's livestock that does -
		/// one viking at a time for each, and none while it's badly hurt. An NPC viking only forages and slaughters for it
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
			// An NPC viking never hunts wild prey, though it slaughters livestock with its knife
			bool hunter = !Peaceful();
			if (hunter && (FindPrey(archer, item, false) != null || (archer && FindBird(item) != null)))
			{
				return(new HuntJob(this, archer, item, false));
			}
			// From the Plains on, prey that isn't only for archers is hunted by a party (see HuntParty)
			if (hunter && CanLeadParty(item))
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
		/// it - the wood, any boss drops, which come from the village's hidden store as far as it holds them (see
		/// BossStore), everything else, which has to be carried for crafting or in the village's chests, and the station
		/// it's crafted at, if any, which the village has to have at the recipe's level
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="missing">Set to the first ingredient the village is short of, or null</param>
		/// <param name="turnedOff">True to use the game's recipe even when the game has turned it off</param>
		/// <param name="from">The chests the ingredients come from, or null for all the village's chests the viking may
		/// use</param>
		/// <param name="givers">True to count what the village's other vikings would hand over too (see
		/// SpareWithOthers)</param>
		/// <param name="counted">What those chests hold, when it's counted already (see CraftStock), or null</param>
		/// <returns>The item, or null when the game has no recipe for it, the village has no station for it, or it's
		/// short of an ingredient</returns>
		private ArrowPlan PlanCraft(string prefab, out string missing, bool turnedOff = false, List<Container> from = null, bool givers = false, Dictionary<string, int> counted = null)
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
				else
				{
					int stored = (BossStore.IsBossDrop(name) ? Mathf.Min(amount, BossStore.Count(village, name)) : 0);
					if (stored > 0)
					{
						plan.BossDrops.Add(new KeyValuePair<string, int>(name, stored));
						amount -= stored;
					}
					if (amount > 0 && CraftStock(name, chests, counted) + (givers ? SpareWithOthers(name) : 0) < amount)
					{
						missing = name;
						return(null);
					}
					if (amount > 0)
					{
						plan.Others.Add(new KeyValuePair<string, int>(name, amount));
					}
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
		/// (see FindCityArrowWork and FindCityCraftWork) with whether the city still wants it, null for the Smith's good
		/// arrows, and whether they're the Smith's practice arrows, crafted batch after batch (see PlanPracticeArrows), and
		/// for an upgrade, the piece and the quality it's raised to, or for a weapon lined with
		/// silver (see FindLiningWork), the weapon at its own quality
		/// </summary>
		private class ArrowPlan
		{
			/// <summary>
			/// What it takes out of the village's hidden store as it's finished, like an antler pickaxe's hard antler (see
			/// BossStore)
			/// </summary>
			public readonly List<KeyValuePair<string, int>> BossDrops = new List<KeyValuePair<string, int>>();


			public bool ForCity;
			public System.Func<bool> CityWanted;
			public bool Practice;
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

			/// <summary>
			/// For a mead base, how many of each ingredient the city also delivers, by prefab name, the viking leaves in the
			/// chest it's delivered from (see BrewerLeaves and SpareIn), or null for anything else
			/// </summary>
			public Dictionary<string, int> Leaves;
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
		/// <param name="counted">What those chests hold (see CountStock), counted in the same look for work, for one that
		/// asks about many ingredients, or null to go through the chests</param>
		/// <returns>How many</returns>
		private int CraftStock(string name, List<Container> chests, Dictionary<string, int> counted = null)
		{
			int count = CarriedCraft(name);
			if (counted != null)
			{
				return(count + CountOf(counted, name));
			}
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
		/// Counts everything chests hold to craft with, by the same rules CraftStock counts one ingredient
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <returns>How many of each item, by its prefab name</returns>
		private static Dictionary<string, int> CountStock(List<Container> chests)
		{
			Dictionary<string, int> stock = new Dictionary<string, int>();
			foreach (Container chest in chests)
			{
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && !VikingItems.IsCarried(item))
					{
						string prefab = PrefabNames.Of(item.m_dropPrefab);
						stock[prefab] = CountOf(stock, prefab) + item.m_stack;
					}
				}
			}
			return(stock);
		}

		/// <summary>
		/// What the viking has written to the log that it leaves for its village's goal or missing pieces, each as what it's
		/// left for, what it would craft and the ingredient (see NoteLeftForGoal), so each is written once
		/// </summary>
		private readonly HashSet<string> leftForGoal = new HashSet<string>();

		/// <summary>
		/// What the viking has written to the log that it leaves for its city's tools and arrows, each as what it would
		/// craft and the material (see NoteLeftInReserve), so each is written once
		/// </summary>
		private readonly HashSet<string> leftInReserve = new HashSet<string>();

		/// <summary>
		/// Checks whether the viking has enough of an ingredient to craft or upgrade something with - in what it carries
		/// for crafting and the village's chests, beyond what the village's goal needs of it (see GoalHold), noting it
		/// when it leaves the ingredient for the goal. In a city, it also leaves what the others are crafting with (see
		/// PromisedToOthers), and for a viking's gear, what the city keeps for tools and arrows (see ReserveHold)
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="amount">How many it takes</param>
		/// <param name="chests">The village's chests the viking may use</param>
		/// <param name="crafting">The prefab name of what it would craft or upgrade</param>
		/// <param name="quality">The quality it would craft or upgrade it to - 1 for a new item</param>
		/// <param name="gear">True for a viking's gear, whose materials a city keeps some of</param>
		/// <param name="counted">What those chests hold, when it's counted already (see CraftStock), or null</param>
		/// <returns>True when it has</returns>
		private bool HasSpare(string name, int amount, List<Container> chests, string crafting, int quality, bool gear = false, Dictionary<string, int> counted = null)
		{
			int stock = CraftStock(name, chests, counted);
			if (stock < amount)
			{
				return(false);
			}
			int held = GoalHold(name, crafting, quality);
			if (stock - held < amount)
			{
				NoteLeftForGoal(name, crafting, held, stock);
				return(false);
			}
			int reserve = (gear ? ReserveHold(name, crafting, quality) : 0);
			if (stock - held - reserve < amount)
			{
				NoteLeftInReserve(name, crafting, reserve, stock);
				return(false);
			}
			return(stock - held - reserve - PromisedToOthers(name) >= amount);
		}

		/// <summary>
		/// Checks whether the village's hidden store holds enough of a boss drop to craft or upgrade something with,
		/// beyond what the village's goal needs of it (see BossStore and GoalHold)
		/// </summary>
		/// <param name="drop">The drop's prefab name</param>
		/// <param name="amount">How many it takes</param>
		/// <param name="crafting">The prefab name of what it would craft or upgrade</param>
		/// <param name="quality">The quality it would craft or upgrade it to - 1 for a new item</param>
		/// <returns>True when it does</returns>
		private bool HasStored(string drop, int amount, string crafting, int quality)
		{
			return(BossStore.Count(village, drop) - GoalHold(drop, crafting, quality) >= amount);
		}

		/// <summary>
		/// Gets how much of a material the viking leaves in a city's chests for tools and arrows when it works on a
		/// viking's gear (see ReserveFor)
		/// </summary>
		/// <param name="name">The material's prefab name</param>
		/// <param name="crafting">The prefab name of what it would craft or upgrade, with LiningGoalPrefix for a
		/// lining</param>
		/// <param name="quality">The quality it would craft or upgrade it to - 1 for a new item or a lining</param>
		/// <returns>How many it leaves, or 0 outside a city</returns>
		private int ReserveHold(string name, string crafting, int quality)
		{
			if (village == null || village.Zdo == null || !village.IsCity())
			{
				return(0);
			}
			return(ReserveFor(name, village.Zdo.GetString(GoalKey, ""), village.Zdo.GetInt(GoalQualityKey, 1), crafting, quality));
		}

		/// <summary>
		/// Works out how much of a material work on a viking's gear leaves in a city's chests for tools and arrows (see
		/// CityTools.Reserve) - none of it when the gear is the city's goal, which would otherwise wait with everything it
		/// takes at hand
		/// </summary>
		/// <param name="name">The material's prefab name</param>
		/// <param name="goal">The city's goal, or ""</param>
		/// <param name="goalQuality">The goal's quality</param>
		/// <param name="crafting">What's crafted, upgraded or lined, named the way a goal is</param>
		/// <param name="quality">The quality it's crafted or upgraded to - 1 for a new item or a lining</param>
		/// <returns>How many it leaves</returns>
		internal static int ReserveFor(string name, string goal, int goalQuality, string crafting, int quality)
		{
			return((crafting == goal && quality == goalQuality) ? 0 : CityTools.Reserve(name));
		}

		/// <summary>
		/// Counts how much of an ingredient the city's other vikings this client runs still have to take from the chests
		/// for what they're crafting, upgrading or lining (see Job.Making), so no two set out for the same materials
		/// </summary>
		/// <param name="name">The ingredient's prefab name, or RecipeWood for wood of every kind</param>
		/// <returns>How many, or 0 outside a city</returns>
		private int PromisedToOthers(string name)
		{
			if (village == null || !village.IsCity())
			{
				return(0);
			}
			int promised = 0;
			foreach (VillageLife other in All)
			{
				ArrowPlan plan = ((other != this && other != null && other.village == village && other.humanoid != null && !other.humanoid.IsDead() && other.job != null) ? other.job.Making : null);
				if (plan == null)
				{
					continue;
				}
				if (name == RecipeWood)
				{
					promised += StillToTake(plan.Wood, (plan.Wood > 0) ? other.CarriedWood() : 0);
					continue;
				}
				foreach (KeyValuePair<string, int> need in plan.Others)
				{
					if (need.Key == name)
					{
						promised += StillToTake(need.Value, other.CarriedCraft(name));
					}
				}
			}
			return(promised);
		}

		/// <summary>
		/// Works out how much of an ingredient a viking still has to take from the chests for what it's crafting
		/// </summary>
		/// <param name="needed">How much it takes</param>
		/// <param name="carried">How much the viking carries for it</param>
		/// <returns>How much is left to take</returns>
		internal static int StillToTake(int needed, int carried)
		{
			return(Mathf.Max(0, needed - carried));
		}

		/// <summary>
		/// Checks whether the chests hold what a craft takes besides wood past what the city's other vikings are crafting
		/// with (see PromisedToOthers)
		/// </summary>
		/// <param name="plan">The craft</param>
		/// <returns>True when they do, or outside a city</returns>
		private bool LeavesPromised(ArrowPlan plan)
		{
			if (!village.IsCity())
			{
				return(true);
			}
			List<Container> chests = UsableChests();
			return(plan.Others.TrueForAll((KeyValuePair<string, int> other) => CraftStock(other.Key, chests) - PromisedToOthers(other.Key) >= other.Value));
		}

		/// <summary>
		/// Checks whether a craft leaves what the village's missing pieces take besides their wood (see RebuildHold), in the
		/// chests and in the village's hidden store, noting it when the viking leaves an ingredient for them
		/// </summary>
		/// <param name="plan">The craft</param>
		/// <returns>True when it does</returns>
		private bool LeavesRebuild(ArrowPlan plan)
		{
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				int held = RebuildHold(other.Key);
				if (held <= 0)
				{
					continue;
				}
				int stock = CraftStock(other.Key, UsableChests());
				if (stock - held < other.Value)
				{
					NoteLeftForGoal(other.Key, plan.Prefab, held, stock);
					return(false);
				}
			}
			return(plan.BossDrops.TrueForAll((KeyValuePair<string, int> drop) => BossStore.Count(village, drop.Key) - RebuildHold(drop.Key) >= drop.Value));
		}

		/// <summary>
		/// Writes to the log, once for each craft and material, that the viking leaves a material in its city's chests for
		/// tools and arrows rather than work on a viking's gear with it
		/// </summary>
		/// <param name="name">The material's prefab name</param>
		/// <param name="crafting">The prefab name of what it would have crafted, upgraded or lined</param>
		/// <param name="reserve">How many the city keeps</param>
		/// <param name="stock">How many the viking carries for crafting and the chests hold</param>
		private void NoteLeftInReserve(string name, string crafting, int reserve, int stock)
		{
			if (!(TestLog.On || Player.m_debugMode) || !leftInReserve.Add(crafting + "|" + name))
			{
				return;
			}
			TestLog.Count("Left for the city's tools and arrows", name);
			Plugin.Log.LogInfo("Reserve: " + TestLog.Name(humanoid) + " leaves the city's " + stock + " " + name + ", of which it keeps " + reserve + " for tools and arrows, rather than using it for " + crafting);
		}

		/// <summary>
		/// Writes to the log, once for each goal, craft and ingredient, that the viking leaves an ingredient for its
		/// village's goal or its missing pieces (see RebuildHold) rather than craft or upgrade something else with it
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="crafting">The prefab name of what it would have crafted or upgraded</param>
		/// <param name="held">How many it leaves, for the missing pieces and the goal together</param>
		/// <param name="stock">How many it carries for crafting and the chests hold</param>
		private void NoteLeftForGoal(string name, string crafting, int held, int stock)
		{
			if (!(TestLog.On || Player.m_debugMode) || village == null || village.Zdo == null)
			{
				return;
			}
			int rebuild = Mathf.Min(RebuildHold(name), held);
			string goal = GoalHoldKey(village.Zdo.GetString(GoalKey, ""), village.Zdo.GetInt(GoalQualityKey, 1));
			string pieces = ((rebuild > 0) ? "its missing pieces, which take " + rebuild : "");
			string wanted = ((held > rebuild) ? "its goal of " + goal + ", which needs " + (held - rebuild) : "");
			string what = pieces + ((pieces.Length > 0 && wanted.Length > 0) ? ", and " : "") + wanted;
			if (!leftForGoal.Add(what + "|" + crafting + "|" + name))
			{
				return;
			}
			TestLog.Count((rebuild > 0) ? "Left for the village's missing pieces" : "Left for the village's goal", name);
			Plugin.Log.LogInfo("Goal: " + TestLog.Name(humanoid) + " leaves the village's " + stock + " " + name + " for " + what + ", rather than using it for " + crafting);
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
		/// <param name="plan">What it's for, which only a chest that can spare it some counts for (see SpareIn), or null
		/// for any chest holding it</param>
		/// <returns>The chest, or null when none holds any</returns>
		private Container ChestWithCraft(string name, List<Container> from = null, ArrowPlan plan = null)
		{
			return(Nearest(((from != null) ? from.FindAll(Usable) : UsableChests()).FindAll((Container chest) => !Avoided(chest.m_nview.GetZDO().m_uid) && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == name && !VikingItems.IsCarried(item)) && (plan == null || SpareIn(chest, name, plan) > 0))));
		}

		/// <summary>
		/// Counts how many of an ingredient a chest can spare for what the viking makes - all it holds, less what a mead
		/// base leaves for the city's cook and households (see ArrowPlan.Leaves and CityDeliveries.Spare)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="plan">What it's for</param>
		/// <returns>How many</returns>
		private static int SpareIn(Container chest, string name, ArrowPlan plan)
		{
			int held = CityChests.Held(chest, name);
			return((plan.Leaves != null && plan.Leaves.TryGetValue(name, out int left)) ? CityDeliveries.Spare(CityChests.RoleNameOf(chest), name, held, left) : held);
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding an ingredient that the viking would use but for another
		/// viking or a player having it open (see OpenByOther) - not one it's leaving alone after it couldn't get to it
		/// </summary>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="from">The chests to look in, or null for all the village's chests</param>
		/// <param name="plan">What it's for, which only a chest that can spare it some counts for (see SpareIn), or null
		/// for any chest holding it</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container BusyChestWithCraft(string name, List<Container> from = null, ArrowPlan plan = null)
		{
			return(Nearest(((from != null) ? from : VillageChests(village)).FindAll((Container chest) => chest != null && chest.m_nview != null && chest.m_nview.IsValid() && IsVillageChest(village, chest) && !Avoided(chest.m_nview.GetZDO().m_uid) && OpenByOther(chest) && ((plan != null) ? SpareIn(chest, name, plan) : CityChests.Held(chest, name)) > 0)));
		}

		/// <summary>
		/// Takes an ingredient out of a chest the viking has reached, as many as it needs and can carry, to carry for
		/// crafting
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="name">The ingredient's prefab name</param>
		/// <param name="wanted">How many it needs</param>
		/// <param name="laden">True to take as many as it has slots for, however laden that leaves it</param>
		/// <param name="purpose">What it carries it for</param>
		/// <returns>How many it took</returns>
		private int TakeCraft(Container chest, string name, int wanted, bool laden = false, string purpose = CarryCraft)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int taken = 0;
			foreach (ItemDrop.ItemData item in store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && PrefabNames.Of(stored.m_dropPrefab) == name && !VikingItems.IsCarried(stored)))
			{
				if (taken >= wanted)
				{
					break;
				}
				int amount = Mathf.Min(wanted - taken, item.m_stack);
				int took = (laden ? CarryLaden(item, amount, purpose) : Carry(item, amount, purpose));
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
		/// Uses up the ingredients other than wood something takes to craft - from what the viking carries for crafting,
		/// and boss drops from the village's hidden store (see BossStore)
		/// </summary>
		/// <param name="plan">What it crafts</param>
		/// <returns>False when it didn't carry them all or the store holds too few, and nothing was used</returns>
		private bool UseCraft(ArrowPlan plan)
		{
			if (MissingCraft(plan, out string _, out int _) || plan.BossDrops.Exists((KeyValuePair<string, int> drop) => BossStore.Count(village, drop.Key) < drop.Value))
			{
				return(false);
			}
			foreach (KeyValuePair<string, int> drop in plan.BossDrops)
			{
				BossStore.Take(village, drop.Key, drop.Value, "to craft its " + plan.Prefab);
			}
			Inventory inventory = humanoid.GetInventory();
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				int left = other.Value;
				foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft) && carried.m_dropPrefab != null && PrefabNames.Of(carried.m_dropPrefab) == other.Key))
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
		/// Finds the nearest crafting station of a kind in the village that a viking can use (see StationUsable), that its
		/// profession lets its jobs take it to (see CityReaches) and that it isn't leaving alone after it couldn't get to
		/// it (see GoToStation)
		/// </summary>
		/// <param name="prefab">The station's prefab hash</param>
		/// <param name="within">The house it has to stand in, or null for anywhere in the village</param>
		/// <returns>The station, or null when there's none loaded it can use</returns>
		private CraftingStation FindStation(int prefab, VillagePaths.House? within = null)
		{
			CraftingStation nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (CraftingStation bench in CraftingStation.m_allStations)
			{
				ZNetView view = ((bench != null) ? bench.m_nview : null);
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || zdo.GetPrefab() != prefab || !village.OwnsPiece(bench.transform.position) || Avoided(zdo.m_uid) || (within.HasValue && !Village.InHouse(within.Value, bench.transform.position, 0f)))
				{
					continue;
				}
				float distance = Vector3.Distance(bench.transform.position, transform.position);
				if (distance < nearestDistance && CityReaches(bench.transform.position) && StationUsable(bench, zdo.m_uid))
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
		/// The spot the viking works at a crafting station from (see PickStationSpot) - what was found of the station's
		/// spots when it picked one, whether it shares the station's front with others since every spot was taken, and the
		/// station it's working at from the spot, or null while it's on its way there
		/// </summary>
		private Vector3 stationSpot;
		private StandLook stationLook;
		private bool sharesStationFront;
		private CraftingStation stationWorked;

		/// <summary>
		/// Where the others at a crafting station stand, reused by every look (see FindOthersAtStation)
		/// </summary>
		private static readonly List<Vector3> stationOthers = new List<Vector3>();

		/// <summary>
		/// How far out in front of a crafting station a viking walks to use it, in meters - its front being the way it
		/// faces, which furnishing keeps clear (see VillageFurnishing.StationFrontClear), or its back when only that has
		/// floor to stand on, when no spot around it passed the tests for one to use it from (see StationSpot)
		/// </summary>
		private const float StationFrontOut = 1f;

		/// <summary>
		/// How near the spot in front of or behind a crafting station the navmesh has to come across the ground, and how
		/// far above or below the spot it can lie, for the spot to count as on floor a viking can stand on, in meters
		/// (see StationSpot)
		/// </summary>
		internal const float StationFrontFloor = 1f;
		private const float StationFrontRise = 0.5f;

		/// <summary>
		/// The crafting stations worked from behind that have been written to the log this session (see LogStationBack)
		/// </summary>
		private static readonly HashSet<ZDOID> stationBackLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Picks the spot a viking walks to to work at a crafting station - the station's front, the way it faces, or
		/// behind it when it can only be used from there (see FindStand), like a forge in a mirrored city building, which
		/// is turned half round to stand as its mirror image (see BlueprintMirror) and so faces the wall behind it. With
		/// someone at the front, it's the next spot around the station with room for it, and with every one taken, the
		/// front, which it shares
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="look">What was found of its spots, or null for a station no longer in the world</param>
		private void PickStationSpot(CraftingStation station, StandLook look)
		{
			stationLook = look;
			stationSpot = ((look != null) ? look.Spot : StationSpot(station.transform));
			sharesStationFront = true;
			if (look == null || look.Spots.Count == 0)
			{
				return;
			}
			FindOthersAtStation(station);
			int free = StandRules.FreeSpot(look.Spots, stationOthers);
			while (free < 0 && FindNextStationSpot(look, station))
			{
				free = StandRules.FreeSpot(look.Spots, stationOthers);
			}
			if (free >= 0)
			{
				sharesStationFront = false;
				stationSpot = look.Spots[free];
			}
			LogStationSpot(station, stationSpot == look.Spot, stationOthers.Count);
		}

		/// <summary>
		/// Finds where the others at a crafting station stand (see stationOthers) - every other viking of the village and
		/// player near enough to it to be in the way, whichever client runs them, and the spots this client's vikings are
		/// walking to to work at it. A Smith working at it for show is left out, since they step away for anyone who comes
		/// (see MindShopJob)
		/// </summary>
		/// <param name="station">The station</param>
		private void FindOthersAtStation(CraftingStation station)
		{
			stationOthers.Clear();
			Vector3 at = station.transform.position;
			float near = station.m_useDistance + StandRules.StandApart;
			if (village != null)
			{
				foreach (Character other in village.Vikings())
				{
					if (other != humanoid && Vector3.Distance(other.transform.position, at) < near && !(other.TryGetComponent(out VillageLife life) && life.job is MindShopJob minding && minding.ForgeTurn))
					{
						stationOthers.Add(other.transform.position);
					}
				}
			}
			foreach (Player player in Player.GetAllPlayers())
			{
				if (player != null && !player.IsDead() && Vector3.Distance(player.transform.position, at) < near)
				{
					stationOthers.Add(player.transform.position);
				}
			}
			foreach (VillageLife other in All)
			{
				if (other != null && other != this && other.stationWalk == station && Time.time - other.stationWalkAt <= StationWalkRecent)
				{
					stationOthers.Add(other.stationSpot);
				}
			}
		}

		/// <summary>
		/// Checks whether the viking is in the way of others at a crafting station where it stands (see
		/// StandRules.Clear)
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True when it is</returns>
		private bool CrowdsStation(CraftingStation station)
		{
			FindOthersAtStation(station);
			return(!StandRules.Clear(transform.position, stationOthers));
		}

		/// <summary>
		/// Counts which of a crafting station's spots a viking picked to work at it from, and in a test run or debug mode
		/// writes one other than its front, or a front it shares, to the log
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="front">Whether it's the station's front</param>
		/// <param name="others">How many others are at the station or on their way there</param>
		private void LogStationSpot(CraftingStation station, bool front, int others)
		{
			string which = (sharesStationFront ? "the front, shared" : (front ? "the front" : "another"));
			TestLog.Count("Spots picked to work at crafting stations from, by which", which);
			if ((TestLog.On || Player.m_debugMode) && (sharesStationFront || !front))
			{
				Plugin.Log.LogInfo("Station spot: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") goes to the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + ", others there or on their way: " + others + ", to " + (sharesStationFront ? "share its front" : "a spot beside them") + " at " + Coords.Of(stationSpot, "F1"));
			}
		}

		/// <summary>
		/// Works out the spot a viking walks to to work at a crafting station that no spot around it passed the tests for
		/// (see FallBackStand) - StationFrontOut out in front of it, or as far out behind it when only that side has floor
		/// to stand on (see StationFrontBehind)
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>The spot</returns>
		private static Vector3 StationSpot(Transform station)
		{
			Vector3 forward = Flat(station.forward) * StationFrontOut;
			Vector3 ahead = station.position + forward;
			Vector3 behind = station.position - forward;
			return(StationFrontBehind(StationFloorOff(ahead), StationFloorOff(behind)) ? behind : ahead);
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
		/// Counts a crafting station worked at from behind (see LookForStand), and in a test run or debug mode writes it to
		/// the log, the first time this session
		/// </summary>
		/// <param name="id">The station's ZDO</param>
		/// <param name="station">The station</param>
		/// <param name="behind">The spot behind it</param>
		/// <param name="misses">What was wrong with each spot tried before it, or null when it isn't noted</param>
		private void LogStationBack(ZDOID id, GameObject station, Vector3 behind, List<string> misses)
		{
			if (!stationBackLogged.Add(id))
			{
				return;
			}
			TestLog.Count("Stations worked from behind", Utils.GetPrefabName(station));
			if (misses != null)
			{
				Plugin.Log.LogInfo("Station back: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") works at the " + Utils.GetPrefabName(station) + " at " + Coords.Of(station.transform.position, "F1") + " from behind it, at " + Coords.Of(behind, "F1") + " - tried " + string.Join("; ", misses));
			}
		}

		/// <summary>
		/// Walks the viking to its spot at a crafting station to work at it (see PickStationSpot), working at it as soon
		/// as it can on the way (see AtStation) where it isn't in the way of anyone there (see CrowdsStation). It keeps
		/// where it works until it leaves the station. A walk that stops by the spot with the viking still out of reach or
		/// in the way steps on to the spot itself (see StepOnTo). When it can't work from a spot other than the station's
		/// front, no viking takes that spot until the station's are looked for again, and it shares the front instead. The
		/// station is left alone (see Avoid) when the walk to its front fails or ends out of its reach, so a station it
		/// can't get to - in a house with no navmesh inside, say - isn't walked to again and again by one viking after
		/// another (see FindStation). A walk its profession refuses (see CityRefuses) has only this viking leave it alone,
		/// since it says nothing about the station
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="station">The station</param>
		/// <returns>True once it's within reach, false while it walks there or once it gave up, which sets
		/// moveFailed</returns>
		private bool GoToStation(float dt, CraftingStation station)
		{
			bool reaches = AtStation(station);
			if (!reaches)
			{
				stationWorked = null;
			}
			else if ((stationWorked == station && Utils.DistanceXZ(transform.position, stationSpot) < StandRules.StandApart) || !CrowdsStation(station))
			{
				return(WorksAtStation(station));
			}
			StandLook look = FindStand(station.GetComponent<ZNetView>(), station.gameObject, StandKind.Station, station.transform.position, ArriveReach);
			if (stationWalk != station || Time.time - stationWalkAt > StationWalkRecent || look != stationLook)
			{
				PickStationSpot(station, look);
			}
			if (reaches && sharesStationFront)
			{
				return(WorksAtStation(station));
			}
			stationWalk = station;
			stationWalkAt = Time.time;
			// Go counts the viking there within ArriveReach of the spot, whatever reach it's given
			if (!Go(dt, stationSpot, ArriveReach, false))
			{
				return(false);
			}
			if (!moveFailed && StepOnTo(station.gameObject, stationSpot))
			{
				return(false);
			}
			if (reaches)
			{
				moveFailed = false;
				return(WorksAtStation(station));
			}
			if (!sharesStationFront && stationSpot != look.Spot)
			{
				LogStationSpotFailed(station);
				look.Spots.Remove(stationSpot);
				stationSpot = look.Spot;
				sharesStationFront = true;
				moveFailed = false;
				return(false);
			}
			stationWalk = null;
			Vector3 front = stationSpot;
			if (moveFailed && cityRefused)
			{
				Avoid(station.GetComponent<ZNetView>(), AvoidTime, WalkKeptInside);
				LogStationRefused(station, front);
				return(false);
			}
			bool near = station.InUseDistance(humanoid);
			Reaches(station.gameObject);
			NoteStandFailed(station.GetComponent<ZNetView>(), StandKind.Station);
			Avoid(station.GetComponent<ZNetView>());
			LogStationNavmesh(station, StationMissWhy(moveFailed, near, reachBlocker), StationMissHow(station, front, moveFailed, near));
			moveFailed = true;
			return(false);
		}

		/// <summary>
		/// Notes that the viking works at a crafting station from where it stands, which is its spot until it leaves
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True, as it's at the station (see GoToStation)</returns>
		private bool WorksAtStation(CraftingStation station)
		{
			stationWalk = null;
			stationWorked = station;
			stationSpot = transform.position;
			return(true);
		}

		/// <summary>
		/// Counts a spot beside others at a crafting station the viking couldn't work from, and in a test run or debug mode
		/// writes it to the log (see GoToStation)
		/// </summary>
		/// <param name="station">The station</param>
		private void LogStationSpotFailed(CraftingStation station)
		{
			string why = (moveFailed ? (cityRefused ? "walk refused" : "walk gave up") : "stopped out of its reach");
			TestLog.Count("Spots beside others at crafting stations given up for the front, by why", why);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Station spot: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") couldn't work at the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " from the spot at " + Coords.Of(stationSpot, "F1") + " - " + why + ", " + Utils.DistanceXZ(transform.position, stationSpot).ToString("F1") + "m from it - so it goes to share its front");
			}
		}

		/// <summary>
		/// Checks whether the viking can work at a crafting station from where it stands, the way a player can - within
		/// the station's own use distance of it (see CraftingStation.InUseDistance) and reaching it (see Reaches), so
		/// never through a house's wall, floor or roof
		/// </summary>
		/// <param name="station">The station</param>
		/// <returns>True when it can</returns>
		private bool AtStation(CraftingStation station)
		{
			return(station.InUseDistance(humanoid) && Reaches(station.gameObject));
		}

		/// <summary>
		/// Says for the totals why a viking's walk to a crafting station failed (see GoToStation)
		/// </summary>
		/// <param name="walkFailed">True when its walk there gave up</param>
		/// <param name="near">Whether it stood within the station's use distance</param>
		/// <param name="blocker">What its reach ray met first in the way, or null</param>
		/// <returns>The words, like "stopped out of its reach"</returns>
		private static string StationMissWhy(bool walkFailed, bool near, Collider blocker)
		{
			if (walkFailed)
			{
				return("walk gave up");
			}
			if (!near)
			{
				return("stopped past its use distance");
			}
			return((blocker != null) ? "a " + BlockerName(blocker) + " between them" : "stopped out of its reach");
		}

		/// <summary>
		/// Describes for the log how a viking's walk to a crafting station failed (see GoToStation) - after its last
		/// reach check to the station
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="front">The spot in front of the station it walked to</param>
		/// <param name="walkFailed">True when its walk there gave up</param>
		/// <param name="near">Whether it stood within the station's use distance</param>
		/// <returns>The words, like "it stopped 0.4m from the spot in front of it at (...); its eyes 1.6m from it, the ray
		/// hitting first the woodwall at (...)"</returns>
		private string StationMissHow(CraftingStation station, Vector3 front, bool walkFailed, bool near)
		{
			string spot = "the spot in front of it at " + Coords.Of(front, "F1");
			string off = Utils.DistanceXZ(front, transform.position).ToString("F1") + "m";
			if (walkFailed)
			{
				return("its walk to " + spot + " gave up " + off + " short of it");
			}
			string feet = (near ? "" : ", its feet " + Vector3.Distance(station.transform.position, transform.position).ToString("F1") + "m from it, past the " + station.m_useDistance.ToString("F1") + "m it's used within");
			return("it stopped " + off + " from " + spot + feet + "; " + DescribeReach());
		}

		/// <summary>
		/// Names what stands between a viking and what it reaches for (see Reaches)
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
		/// The crafting stations whose house's navmesh has been written to the log this session (see LogStationNavmesh)
		/// </summary>
		private static readonly HashSet<ZDOID> stationNavmeshLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Counts in the totals why a viking couldn't get to a crafting station and which station, each time, and writes
		/// each miss to the log in a test run or debug mode - the first time this session for the station with the
		/// navmesh across the floor of the house it stands in (see VillageFurnishing.DescribeStationNavmesh), showing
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
			TestLog.Count("Stations out of reach, by station", Utils.GetPrefabName(station.gameObject));
			if (!(TestLog.On || Player.m_debugMode) || village == null)
			{
				return;
			}
			ZNetView view = station.GetComponent<ZNetView>();
			bool first = (view != null && view.IsValid() && stationNavmeshLogged.Add(view.GetZDO().m_uid));
			string navmesh = (first ? " - " + VillageFurnishing.DescribeStationNavmesh(village, station) : "");
			Plugin.Log.LogInfo("Station navmesh: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") couldn't get to the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - " + how + ", " + Utils.DistanceXZ(transform.position, station.transform.position).ToString("F1") + "m from it" + navmesh);
		}

		/// <summary>
		/// Counts a walk to a crafting station refused for lying outside where the viking's profession keeps it (see
		/// CityRefuses), and writes it to the log in a test run or debug mode
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="front">The spot it would have walked to</param>
		private void LogStationRefused(CraftingStation station, Vector3 front)
		{
			string name = Utils.GetPrefabName(station.gameObject);
			TestLog.Count("Stations walks were refused to, by job and station", LogJobName() + ": " + name);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Station refused: " + TestLog.Name(humanoid, "F1") + " (" + LogJobName() + ") was refused the walk to the " + name + " at " + Coords.Of(station.transform.position, "F1") + " - the spot to use it from at " + Coords.Of(front, "F1") + " is outside where its profession keeps it, " + CityRangeNow() + (VillageRaids.On(village) ? ", in a raid" : ""));
			}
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
			bool checkedBefore = stationChecks.TryGetValue(id, out KeyValuePair<float, bool> known);
			if (checkedBefore && Time.time < known.Key)
			{
				return(known.Value);
			}
			if (stationChecks.Count > StationChecksMax)
			{
				stationChecks.Clear();
			}
			bool roofed = true;
			if (station.m_craftRequireRoof && station.m_roofCheckPoint != null)
			{
				Cover.GetCoverForPoint(station.m_roofCheckPoint.position, out float cover, out bool underRoof);
				roofed = (underRoof && cover >= StationMinCover);
			}
			bool heated = (!station.m_craftRequireFire || station.m_haveFire);
			bool usable = (roofed && heated);
			stationChecks[id] = new KeyValuePair<float, bool>(Time.time + StationCheckTime, usable);
			// A station looks for its fire a second after it loads, so only one turned down twice running is written up
			if (!usable && checkedBefore && !known.Value && (TestLog.On || Player.m_debugMode))
			{
				LogStationUnusable(station, id, roofed, heated);
			}
			return(usable);
		}

		/// <summary>
		/// The crafting stations no viking can use that have been written to the log this session (see
		/// LogStationUnusable)
		/// </summary>
		private static readonly HashSet<ZDOID> stationUnusableLogged = new HashSet<ZDOID>();

		/// <summary>
		/// Writes a crafting station the vikings can't use to the log the first time this session, with why (see
		/// StationUnusableWhy)
		/// </summary>
		/// <param name="station">The station</param>
		/// <param name="id">Its ZDO</param>
		/// <param name="roofed">Whether it has the roof and cover it needs</param>
		/// <param name="heated">Whether it has the fire it needs</param>
		private static void LogStationUnusable(CraftingStation station, ZDOID id, bool roofed, bool heated)
		{
			if (!stationUnusableLogged.Add(id))
			{
				return;
			}
			string why = StationUnusableWhy(roofed, heated);
			TestLog.Count("Stations no viking can use, by why", Utils.GetPrefabName(station.gameObject) + ": " + why);
			Plugin.Log.LogInfo("Station unusable: the " + Utils.GetPrefabName(station.gameObject) + " at " + Coords.Of(station.transform.position, "F1") + " - " + why);
		}

		/// <summary>
		/// Says for the log why a crafting station can't be used - for want of a burning fire under it, of a roof and cover
		/// over it, or of both
		/// </summary>
		/// <param name="roofed">Whether it has the roof and cover it needs</param>
		/// <param name="heated">Whether it has the fire it needs</param>
		/// <returns>Why, in few words</returns>
		internal static string StationUnusableWhy(bool roofed, bool heated)
		{
			if (roofed)
			{
				return("not in a burning fire's flames");
			}
			return(heated ? "too little roof or cover" : "not in a burning fire's flames, and too little roof or cover");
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
