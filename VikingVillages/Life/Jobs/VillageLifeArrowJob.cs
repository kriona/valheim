using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Crafting arrows (see ArrowJob) - the arrows a viking's bow shoots, the best it can make and fill its quiver with
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds arrows for the viking to craft - when it has a bow and wants a batch of the best arrows the village can
		/// make (see MissingArrows and PlanArrows), and there's wood it can get. While it still has arrows to shoot, it
		/// first gets what the best arrows its station allows are short of, like flint or feathers, when there's a way to
		/// (see GatherFor)
		/// </summary>
		/// <returns>The job, or null when there's nothing to craft</returns>
		private Job FindArrowWork()
		{
			ArrowPlan plan = (IsDvergr() ? null : PlanArrows());
			if (plan == null || !MissingArrows(plan.Batch, plan.Wood))
			{
				return(null);
			}
			// A viking with arrows still to shoot gets what the best arrows it could make take first, rather than
			// making worse ones
			string ammoType = BowAmmo();
			if (ammoType != null && OwnArrows(ammoType, out float _) > 0)
			{
				Job gather = GatherFor(BestArrowsMissing(ammoType));
				if (gather != null)
				{
					return(gather);
				}
			}
			bool woodLeft = (Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
			return(woodLeft ? new ArrowJob(this, plan) : null);
		}

		/// <summary>
		/// Checks whether the viking has a bow and wants a batch of arrows crafted - it's missing at least a batch from
		/// its quiver, and it has fewer than QuiverImportant or the village can spare the wood (see WoodRules.Spares)
		/// </summary>
		/// <param name="batch">How many arrows a craft makes</param>
		/// <param name="wood">The wood a craft takes</param>
		/// <returns>True when it wants a batch</returns>
		private bool MissingArrows(int batch, int wood)
		{
			string ammoType = BowAmmo();
			if (ammoType == null)
			{
				return(false);
			}
			int own = OwnArrows(ammoType, out float _);
			if (own > QuiverFull - batch)
			{
				return(false);
			}
			return(own < QuiverImportant || WoodRules.Spares(VillageWood(), wood));
		}

		/// <summary>
		/// Works out the best arrows the viking can craft for its bow - the ones that deal the most damage of those the
		/// game has a recipe for that the village has a station of the recipe's level for, and whose ingredients other
		/// than wood the viking carries for crafting or the village's chests hold beyond what the village's goal needs
		/// (see HasSpare), since wood can always be gathered.
		/// Wood arrows need only wood, so there are always some. Silver arrows are left out, being crafted apart (see
		/// PlanSilverArrows)
		/// </summary>
		/// <returns>The arrows, or null when it has no bow, or the village has no station for any</returns>
		private ArrowPlan PlanArrows()
		{
			return(PlanArrows(BowAmmo(), null));
		}

		/// <summary>
		/// Works out the best arrows of an ammo type the village can craft (see PlanArrows), among those allowed
		/// </summary>
		/// <param name="ammoType">The ammo type</param>
		/// <param name="allowed">Checks whether arrows may be crafted, by their prefab name, or null for any</param>
		/// <returns>The arrows, or null when the village has no station for any</returns>
		private ArrowPlan PlanArrows(string ammoType, System.Func<string, bool> allowed)
		{
			if (ammoType == null || ObjectDB.instance == null)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			Dictionary<int, CraftingStation> stations = new Dictionary<int, CraftingStation>();
			ArrowPlan best = null;
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (!Crafts(recipe) || recipe.m_craftingStation == null)
				{
					continue;
				}
				ItemDrop.ItemData arrow = recipe.m_item.m_itemData;
				if (arrow.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Ammo || arrow.m_shared.m_ammoType != ammoType || VikingSilver.IsSilverArrows(arrow) || (allowed != null && !allowed(recipe.m_item.gameObject.name)))
				{
					continue;
				}
				int stationHash = recipe.m_craftingStation.gameObject.name.GetStableHashCode();
				if (!stations.TryGetValue(stationHash, out CraftingStation station))
				{
					station = FindStation(stationHash);
					stations[stationHash] = station;
				}
				if (station == null || station.GetLevel() < recipe.m_minStationLevel)
				{
					continue;
				}
				ArrowPlan plan = new ArrowPlan { Prefab = recipe.m_item.gameObject.name, Batch = Mathf.Max(1, recipe.m_amount), Station = station, Damage = AmmoDamage(arrow) };
				bool makeable = true;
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
					else if (HasSpare(name, amount, chests, plan.Prefab, 1))
					{
						plan.Others.Add(new KeyValuePair<string, int>(name, amount));
					}
					else
					{
						makeable = false;
						break;
					}
				}
				if (makeable && (best == null || plan.Damage > best.Damage))
				{
					best = plan;
				}
			}
			return(best);
		}

		/// <summary>
		/// Finds what the best arrows the viking could make for its bow are short of - the ones that deal the most damage
		/// of those the village has a station of the recipe's level for, whatever they take - from what it carries for
		/// crafting and the village's chests, beyond what the village's goal needs (see GoalHold)
		/// </summary>
		/// <param name="ammoType">The ammo its bow takes</param>
		/// <returns>The first ingredient other than wood they're short of, or null when they're short of nothing</returns>
		private string BestArrowsMissing(string ammoType)
		{
			if (ObjectDB.instance == null)
			{
				return(null);
			}
			Recipe best = null;
			float bestDamage = float.MinValue;
			foreach (Recipe recipe in ObjectDB.instance.m_recipes)
			{
				if (!Crafts(recipe) || recipe.m_craftingStation == null)
				{
					continue;
				}
				ItemDrop.ItemData arrow = recipe.m_item.m_itemData;
				if (arrow.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Ammo || arrow.m_shared.m_ammoType != ammoType || VikingSilver.IsSilverArrows(arrow))
				{
					continue;
				}
				CraftingStation station = FindStation(recipe.m_craftingStation.gameObject.name.GetStableHashCode());
				float damage = AmmoDamage(arrow);
				if (station != null && station.GetLevel() >= recipe.m_minStationLevel && damage > bestDamage)
				{
					best = recipe;
					bestDamage = damage;
				}
			}
			if (best == null)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			foreach (Piece.Requirement requirement in best.m_resources)
			{
				int amount = CraftAmount(requirement, 1);
				if (amount <= 0)
				{
					continue;
				}
				string name = requirement.m_resItem.gameObject.name;
				if (!WoodItems.Contains(name) && CraftStock(name, chests) - GoalHold(name, best.m_item.gameObject.name, 1) < amount)
				{
					return(name);
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the ammo type of the bow or crossbow the viking has of its own
		/// </summary>
		/// <returns>The ammo type, or null when it has none</returns>
		private string BowAmmo()
		{
			return(BowAmmoIn(humanoid.GetInventory().GetAllItems()));
		}

		/// <summary>
		/// Lists the arrows each of a village's loaded archers has in its quiver - those who fill it from the chests (see
		/// FindArrowChest) and whose bow takes arrows rather than bolts, whichever game runs them
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>Each archer's arrows, an empty list for one with none</returns>
		private static List<List<ArrowStack>> ArcherQuivers(Village village)
		{
			List<List<ArrowStack>> quivers = new List<List<ArrowStack>>();
			ItemDrop.ItemData arrow = ItemOf(ArrowPrefab);
			if (arrow == null)
			{
				return(quivers);
			}
			string ammoType = arrow.m_shared.m_ammoType;
			foreach (Character viking in village.Vikings())
			{
				if (!viking.TryGetComponent(out VillageLife life) || life.Peaceful() || life.IsDvergr())
				{
					continue;
				}
				List<ItemDrop.ItemData> items = CarriedBy(life.humanoid);
				if (BowAmmoIn(items) != ammoType)
				{
					continue;
				}
				List<ArrowStack> quiver = new List<ArrowStack>();
				foreach (ItemDrop.ItemData item in items)
				{
					if (IsAmmoOf(item, ammoType))
					{
						quiver.Add(new ArrowStack(item, AmmoDamage(item), true, item.m_stack));
					}
				}
				quivers.Add(quiver);
			}
			return(quivers);
		}

		/// <summary>
		/// Finds the ammo type of the first bow or crossbow among what a viking carries that's its own
		/// </summary>
		/// <param name="items">What it carries</param>
		/// <returns>The ammo type, or null when it has none</returns>
		private static string BowAmmoIn(List<ItemDrop.ItemData> items)
		{
			foreach (ItemDrop.ItemData item in items)
			{
				if (!VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && item.IsWeapon() && !string.IsNullOrEmpty(item.m_shared.m_ammoType) && item.m_shared.m_attack != null && item.m_shared.m_attack.m_attackType == Attack.AttackType.Projectile)
				{
					return(item.m_shared.m_ammoType);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether an item is ammo of a type for the viking's quiver, of its own or in a chest - silver arrows
		/// being kept apart from it, for the dead (see FindSilverArrowWork)
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="ammoType">The ammo type</param>
		/// <returns>True when it is</returns>
		private static bool IsAmmoOf(ItemDrop.ItemData item, string ammoType)
		{
			return(item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo && item.m_shared.m_ammoType == ammoType && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && !VikingSilver.IsSilverArrows(item));
		}

		/// <summary>
		/// Adds up the damage one of a kind of ammo deals
		/// </summary>
		/// <param name="ammo">The ammo</param>
		/// <returns>Its damage</returns>
		private static float AmmoDamage(ItemDrop.ItemData ammo)
		{
			return(ammo.GetDamage().GetTotalDamage());
		}

		/// <summary>
		/// Counts the viking's own arrows of its bow's ammo type and finds how much its best deal
		/// </summary>
		/// <param name="ammoType">The ammo type</param>
		/// <param name="best">How much one of its best arrows deals, or -1 when it has none</param>
		/// <returns>How many it has</returns>
		private int OwnArrows(string ammoType, out float best)
		{
			int count = 0;
			best = -1f;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsAmmoOf(item, ammoType))
				{
					count += item.m_stack;
					best = Mathf.Max(best, AmmoDamage(item));
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds the chest an archer fills its quiver from (see ArrowChest) - with any arrows of its bow's ammo type while
		/// it's missing at least a batch from its quiver, or ones better than its best otherwise. Wooden arrows are left
		/// for training (see TrainJob) to an archer with better arrows
		/// </summary>
		/// <returns>The chest, or null when there's none, or the viking isn't an archer</returns>
		private Container FindArrowChest()
		{
			string ammoType = (IsDvergr() ? null : BowAmmo());
			if (ammoType == null)
			{
				return(null);
			}
			ArrowRecipe(out int batch, out int _);
			int count = OwnArrows(ammoType, out float best);
			bool missing = (count <= QuiverFull - batch);
			bool wooden = PrefersTrainingArrows();
			return(ArrowChest(ammoType, false, (ItemDrop.ItemData item) => IsAmmoOf(item, ammoType) && (wooden || !IsStoredTrainingArrow(item)), (missing ? float.MinValue : best)));
		}

		/// <summary>
		/// Finds the chest the viking fetches arrows from - the nearest in a village, and in a city the barracks' first
		/// (see NearestArrowChest), leaving out one whose arrows others are already on their way to take
		/// </summary>
		/// <param name="ammoType">The arrows' ammo type</param>
		/// <param name="silver">True for silver arrows, false for its quiver's</param>
		/// <param name="takes">Which arrows it takes</param>
		/// <param name="betterThan">The damage an arrow has to beat to be worth fetching</param>
		/// <returns>The chest, or null when there's none</returns>
		private Container ArrowChest(string ammoType, bool silver, System.Predicate<ItemDrop.ItemData> takes, float betterThan)
		{
			List<Container> stocked = UsableChests().FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => takes(item) && AmmoDamage(item) > betterThan));
			if (village != null && village.IsCity())
			{
				stocked.RemoveAll((Container chest) => !CityArrows.LeavesArrows(StacksIn(chest, takes), ArrowsSpokenFor(chest, ammoType, silver), betterThan));
			}
			return(NearestArrowChest(stocked));
		}

		/// <summary>
		/// Picks the chest to fetch arrows from among those holding some - the nearest in a village, and in a city the
		/// barracks' first (see CityArrows.PickChest), but through a raid not one an enemy inside the walls cuts the
		/// viking off from while there's another
		/// </summary>
		/// <param name="stocked">The chests</param>
		/// <returns>The chest, or null when there are none</returns>
		private Container NearestArrowChest(List<Container> stocked)
		{
			if (stocked.Count < 2 || village == null || !village.IsCity())
			{
				return(Nearest(stocked));
			}
			CityPlan plan = (VillageRaids.On(village) ? CityBuilder.PlanOf(village.Zdo) : null);
			List<Vector2> enemies = ((plan != null) ? EnemiesInsideWalls(plan, village.Zdo.GetPosition()) : new List<Vector2>());
			Vector2 here = new Vector2(transform.position.x, transform.position.z);
			List<CityArrows.Source> sources = new List<CityArrows.Source>();
			foreach (Container chest in stocked)
			{
				Vector3 at = chest.transform.position;
				sources.Add(new CityArrows.Source { Role = CityChests.RoleNameOf(chest), Distance = Vector3.Distance(at, transform.position), Cut = CityArrows.WayCut(here, new Vector2(at.x, at.z), enemies) });
			}
			return(stocked[CityArrows.PickChest(sources)]);
		}

		/// <summary>
		/// Lists the arrows in a chest the viking takes
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="takes">Which arrows it takes</param>
		/// <returns>The arrows</returns>
		private static List<ArrowStack> StacksIn(Container chest, System.Predicate<ItemDrop.ItemData> takes)
		{
			List<ArrowStack> stacks = new List<ArrowStack>();
			foreach (ItemDrop.ItemData item in chest.GetInventory().m_inventory)
			{
				if (takes(item))
				{
					stacks.Add(new ArrowStack(item, AmmoDamage(item), false, item.m_stack));
				}
			}
			return(stacks);
		}

		/// <summary>
		/// Counts the arrows in a chest the other vikings this client runs are on their way to take (see AmmoJob)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="ammoType">The arrows' ammo type</param>
		/// <param name="silver">True for silver arrows, false for the rest</param>
		/// <returns>How many</returns>
		private int ArrowsSpokenFor(Container chest, string ammoType, bool silver)
		{
			int count = 0;
			foreach (VillageLife other in All)
			{
				if (other != this && other.job is AmmoJob fetch)
				{
					count += fetch.TakingFrom(chest, ammoType, silver);
				}
			}
			return(count);
		}

		/// <summary>
		/// Works out how many arrows the viking would take from a chest to fill its quiver (see TakeArrows), or to restock
		/// its silver arrows (see TakeSilverArrows)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="silver">True for its silver arrows, false for its quiver</param>
		/// <returns>How many</returns>
		private int ArrowsToTake(Container chest, bool silver)
		{
			string ammoType = BowAmmo();
			if (ammoType == null)
			{
				return(0);
			}
			if (silver)
			{
				return(Mathf.Max(0, VikingSilver.ArrowStack - OwnSilverArrows(ammoType)));
			}
			int count = 0;
			foreach (ArrowStack arrows in QuiverChoice(chest, ammoType))
			{
				count += (arrows.Own ? 0 : arrows.Keep);
			}
			return(count);
		}

		/// <summary>
		/// Works out which of an archer's own arrows and a chest's go in its quiver, up to QuiverFull (see FillQuiver) -
		/// leaving out the chest's wooden arrows when it has better
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="ammoType">The ammo its bow takes</param>
		/// <returns>The arrows, best first, each with how many it keeps</returns>
		private List<ArrowStack> QuiverChoice(Container chest, string ammoType)
		{
			List<ArrowStack> pool = new List<ArrowStack>();
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().m_inventory.FindAll((ItemDrop.ItemData stored) => IsAmmoOf(stored, ammoType)))
			{
				pool.Add(new ArrowStack(item, AmmoDamage(item), true, item.m_stack));
			}
			bool wooden = PrefersTrainingArrows();
			pool.AddRange(StacksIn(chest, (ItemDrop.ItemData stored) => IsAmmoOf(stored, ammoType) && (wooden || !IsStoredTrainingArrow(stored))));
			FillQuiver(pool, QuiverFull);
			return(pool);
		}

		/// <summary>
		/// Fills an archer's quiver from a chest it has reached with the best arrows among its own and the chest's, up
		/// to QuiverFull, putting back in the chest its own that don't make the cut while the chest has room, then
		/// readies its best - leaving the chest's wooden arrows for training when it has better
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when it took and put back nothing, or the chest couldn't be used</returns>
		private bool TakeArrows(Container chest)
		{
			string ammoType = BowAmmo();
			if (ammoType == null || !OpenChest(chest))
			{
				return(false);
			}
			Inventory own = humanoid.GetInventory();
			Inventory store = chest.GetInventory();
			bool changed = false;
			foreach (ArrowStack arrows in QuiverChoice(chest, ammoType))
			{
				ItemDrop.ItemData item = arrows.Item;
				int keep = arrows.Keep;
				if (arrows.Own)
				{
					int extra = item.m_stack - keep;
					if (extra > 0)
					{
						ItemDrop.ItemData back = item.Clone();
						back.m_stack = extra;
						back.m_equipped = false;
						if (store.CanAddItem(back) && store.AddItem(back))
						{
							own.RemoveItem(item, extra);
							changed = true;
						}
					}
					continue;
				}
				if (keep <= 0)
				{
					continue;
				}
				ItemDrop.ItemData taken = item.Clone();
				taken.m_stack = keep;
				taken.m_equipped = false;
				if (own.CanAddItem(taken) && own.AddItem(taken))
				{
					store.RemoveItem(item, keep);
					changed = true;
				}
			}
			if (changed)
			{
				own.Changed();
				ReadyBestArrows();
				Plugin.Log.LogInfo(LogName() + " filled its quiver from a chest, " + OwnArrows(ammoType, out float _) + " arrows now");
			}
			return(changed);
		}

		/// <summary>
		/// A stack of arrows an archer weighs filling its quiver from, its own or a chest's
		/// </summary>
		internal class ArrowStack
		{
			/// <summary>
			/// The arrows, or null when only the numbers are weighed
			/// </summary>
			public readonly ItemDrop.ItemData Item;

			/// <summary>
			/// How much damage each arrow does
			/// </summary>
			public readonly float Damage;

			/// <summary>
			/// Whether the archer carries them, rather than the chest holding them
			/// </summary>
			public readonly bool Own;

			/// <summary>
			/// How many arrows the stack holds
			/// </summary>
			public readonly int Stack;

			/// <summary>
			/// How many of them go in the quiver (see FillQuiver)
			/// </summary>
			public int Keep;

			/// <summary>
			/// Makes a stack of arrows to weigh
			/// </summary>
			/// <param name="item">The arrows, or null</param>
			/// <param name="damage">How much damage each does</param>
			/// <param name="own">Whether the archer carries them</param>
			/// <param name="stack">How many the stack holds</param>
			public ArrowStack(ItemDrop.ItemData item, float damage, bool own, int stack)
			{
				Item = item;
				Damage = damage;
				Own = own;
				Stack = stack;
			}
		}

		/// <summary>
		/// Sorts an archer's arrows and a chest's best first, and of two as good its own before the chest's so it
		/// doesn't swap like for like, and works out how many of each go in its quiver, filling it from the best down -
		/// any of its own left over go back in the chest
		/// </summary>
		/// <param name="stacks">The stacks, sorted in place, each given how many it keeps</param>
		/// <param name="quiver">How many arrows the quiver holds</param>
		internal static void FillQuiver(List<ArrowStack> stacks, int quiver)
		{
			stacks.Sort((ArrowStack a, ArrowStack b) =>
			{
				int better = b.Damage.CompareTo(a.Damage);
				return((better != 0) ? better : b.Own.CompareTo(a.Own));
			});
			int room = quiver;
			foreach (ArrowStack arrows in stacks)
			{
				arrows.Keep = Mathf.Min(room, arrows.Stack);
				room -= arrows.Keep;
			}
		}

		/// <summary>
		/// Readies an archer's best arrows, so its bow shoots them before the rest - in place of silver arrows it readied
		/// against the dead, which it readies again when it next fights them (see VikingCore.BestAmmo)
		/// </summary>
		private void ReadyBestArrows()
		{
			// Shooting at the training dummy, it keeps its wooden arrows readied (see TrainJob)
			if (SparringWithBow())
			{
				return;
			}
			string ammoType = (GearHeld() ? null : BowAmmo());
			if (ammoType == null)
			{
				return;
			}
			ItemDrop.ItemData best = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsAmmoOf(item, ammoType) && (best == null || AmmoDamage(item) > AmmoDamage(best)))
				{
					best = item;
				}
			}
			ItemDrop.ItemData readied = humanoid.GetAmmoItem();
			if (best != null && readied != best && (readied == null || !humanoid.GetInventory().ContainsItem(readied) || VikingSilver.IsSilverArrows(readied) || AmmoDamage(best) > AmmoDamage(readied)))
			{
				humanoid.EquipItem(best, false);
			}
		}

		/// <summary>
		/// Reads how many arrows the game's recipe makes and how much wood it takes
		/// </summary>
		/// <param name="batch">How many arrows a craft makes</param>
		/// <param name="wood">The wood it takes</param>
		private static void ArrowRecipe(out int batch, out int wood)
		{
			batch = ArrowBatchDefault;
			wood = ArrowWoodDefault;
			ItemDrop.ItemData arrow = ItemOf(ArrowPrefab);
			Recipe recipe = ((arrow != null && ObjectDB.instance != null) ? ObjectDB.instance.GetRecipe(arrow) : null);
			if (recipe == null)
			{
				return;
			}
			batch = Mathf.Max(1, recipe.m_amount);
			foreach (Piece.Requirement requirement in recipe.m_resources)
			{
				if (requirement.m_resItem != null && requirement.m_resItem.gameObject.name == RecipeWood)
				{
					wood = Mathf.Max(1, requirement.m_amount);
				}
			}
		}

		/// <summary>
		/// Adds arrows the viking crafted to its quiver, and readies the best it has
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <param name="count">How many</param>
		private void AddArrows(string prefab, int count)
		{
			humanoid.GetInventory().AddItem(prefab, count, 1, 0, 0L, "", false);
			ReadyBestArrows();
		}

		/// <summary>
		/// Crafting arrows - the best the village can make (see PlanArrows) - at the station their recipe needs: getting
		/// what they take besides wood from the village's chests, getting a batch's wood when it carries too little,
		/// walking to the station and working at it with the player's crafting animation and the station's sounds, then
		/// trading what it carries for the arrows, a batch at a time until its quiver is nearly full - the game's
		/// crafting isn't run. Once it's done, what it carries for crafting goes back to a chest. Wooden arrows to train
		/// with (see TrainingArrowPlan) are crafted the same way, until the viking has TrainArrows of them or the village
		/// can't spare the wood for more (see WantsTrainingArrows), and so is what a city's Smith, Weaver or Tavernkeeper
		/// crafts for its chests (see ArrowPlan.ForCity), carried as loot for them
		/// </summary>
		private class ArrowJob : Job
		{
			private ArrowPlan plan;
			private readonly CraftingStation bench;
			private WoodRun run;
			private Container chest;
			private float actAt = -1f;
			private float craftUntil = -1f;
			private float nextRenew;

			/// <summary>
			/// The batch it's crafting
			/// </summary>
			public override ArrowPlan Making
			{
				get
				{
					return(plan);
				}
			}

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="arrows">The arrows it crafts</param>
			public ArrowJob(VillageLife owner, ArrowPlan arrows) : base(owner)
			{
				plan = arrows;
				bench = arrows.Station;
			}

			/// <summary>
			/// Notes what the viking crafts for its city, so another viking of the city counts it (see NoteCityCraft)
			/// </summary>
			public override void Begin()
			{
				NoteForCity();
			}

			/// <summary>
			/// Notes what the viking crafts for its city for the next ClaimTime seconds, when it crafts for the city
			/// </summary>
			private void NoteForCity()
			{
				if (plan.ForCity)
				{
					nextRenew = Time.time + ClaimRenew;
					life.NoteCityCraft(plan.Prefab);
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and the arrows it crafts</returns>
			public override string Describe()
			{
				return("Arrow (" + plan.Prefab + ")");
			}

			/// <summary>
			/// Gets the ingredients and wood, walks to the station, works at it and crafts a batch of arrows
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it isn't missing a batch, what it takes is gone, there's no wood left to get, or it can't
			/// get to the station</returns>
			public override bool Tick(float dt)
			{
				if (bench == null)
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					NoteForCity();
				}
				if (craftUntil >= 0f)
				{
					life.Face(bench.transform.position);
					if (Time.time < craftUntil)
					{
						return(false);
					}
					craftUntil = -1f;
					life.SetCrafting(0);
					if (life.CarriedWood() >= plan.Wood && life.UseCraft(plan))
					{
						life.UseWood(plan.Wood);
						int made = plan.Batch + life.CraftBonus(bench);
						if (plan.ForCity)
						{
							life.CarryCityCraft(plan.Prefab, made);
						}
						else
						{
							life.AddArrows(plan.Prefab, made);
						}
						TestLog.Count("Crafted", TestLog.ItemName(ItemOf(plan.Prefab)), made);
						VillageSignals.SendEffect(VillageSignals.CraftDoneEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
					}
					// Wooden arrows to train with are crafted while it wants more, and nothing better after them
					if (plan.Training)
					{
						return(!life.WantsTrainingArrows(plan.Wood));
					}
					// What a city's Weaver or Tavernkeeper crafts is crafted one at a time, each found again, and its Smith's
					// practice arrows until the barracks has enough
					if (plan.CityWanted != null)
					{
						return(!plan.Practice || !plan.CityWanted());
					}
					// The next batch is the best the village can make now, at this station
					ArrowPlan next = (plan.ForCity ? life.PlanCityArrows() : (plan.Silver ? life.PlanSilverArrows() : life.PlanArrows()));
					if (next == null || next.Station != bench)
					{
						return(true);
					}
					plan = next;
					NoteForCity();
					return(false);
				}
				if (plan.ForCity ? !((plan.CityWanted != null) ? plan.CityWanted() : life.CityArrowsWanted(plan.Prefab, plan.Batch)) :(plan.Training ? !life.WantsTrainingArrows(plan.Wood) : !(plan.Silver ? life.MissingSilverArrows(plan.Batch) : life.MissingArrows(plan.Batch, plan.Wood))))
				{
					return(true);
				}
				if (life.MissingCraft(plan, out string ingredient, out int needed))
				{
					return(Fetch(dt, ingredient, needed));
				}
				if (!life.HaveWood(plan.Wood, ref run, dt, out bool done))
				{
					return(done);
				}
				if (!life.GoToStation(dt, bench))
				{
					return(life.moveFailed);
				}
				life.Face(bench.transform.position);
				life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
				VillageSignals.SendEffect(VillageSignals.CraftEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
				craftUntil = Time.time + CraftTime;
				return(false);
			}

			/// <summary>
			/// Walks to the nearest chest holding an ingredient it needs and takes it - giving up when no chest holds it
			/// any more, or it can't get to the chest. When the village can't spare the ingredient any more (see
			/// StillSpare), it takes none and crafts other arrows with what it carries, or gives up (see CraftWithCarried)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="ingredient">The ingredient's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>True when it gives up</returns>
			private bool Fetch(float dt, string ingredient, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(ingredient);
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
				if (!StillSpare(ingredient))
				{
					chest = null;
					actAt = -1f;
					return(!CraftWithCarried());
				}
				// A chest it took nothing from - no room to carry it, say - is left alone for a while
				if (life.TakeCraft(chest, ingredient, needed) <= 0)
				{
					life.Avoid(chest.m_nview);
				}
				chest = null;
				actAt = -1f;
				return(false);
			}

			/// <summary>
			/// Checks whether the village still has enough of an ingredient for the batch beyond what its goal and missing
			/// pieces need (see HasSpare), as other archers may have taken some since the batch was planned. Every chest of
			/// the village counts, even one that's open or left alone, so a batch refused here is one PlanArrows, which
			/// counts fewer, refuses too. Always true in a city, whose vikings leave each other's ingredients as they plan
			/// (see PromisedToOthers), and for silver arrows and those to train with, which are planned without the goal
			/// </summary>
			/// <param name="ingredient">The ingredient's prefab name</param>
			/// <returns>True when it has</returns>
			private bool StillSpare(string ingredient)
			{
				if (plan.Silver || plan.Training || life.village == null || life.village.IsCity())
				{
					return(true);
				}
				int amount = plan.Others.Find((KeyValuePair<string, int> other) => other.Key == ingredient).Value;
				return(life.HasSpare(ingredient, amount, VillageChests(life.village), plan.Prefab, 1));
			}

			/// <summary>
			/// Goes on to the best arrows the village can make now at this station, when the viking already carries some of
			/// what its batch takes, so it uses what it can of that rather than carry it all back
			/// </summary>
			/// <returns>False when it carries none of it, or there's nothing to craft at this station</returns>
			private bool CraftWithCarried()
			{
				if (!plan.Others.Exists((KeyValuePair<string, int> other) => life.CarriedCraft(other.Key) > 0))
				{
					return(false);
				}
				ArrowPlan next = life.PlanArrows();
				if (next == null || next.Station != bench)
				{
					return(false);
				}
				plan = next;
				return(true);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Stops working at the station and lets go of the wood it was after, carrying what it carries for crafting back
			/// to a chest, and notes it's no longer crafting for its city
			/// </summary>
			public override void End()
			{
				life.SetCrafting(0);
				if (run != null)
				{
					run.Release();
				}
				if (plan.ForCity)
				{
					life.NoteCityCraft(null);
				}
				life.ReturnCraft();
			}
		}
	}
}
