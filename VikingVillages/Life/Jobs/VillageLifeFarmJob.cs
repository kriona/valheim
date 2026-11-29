using System.Collections.Generic;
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
		/// On a PC or NPC viking, until when in ZNet time ticks it's tending the fields, so only a few of the village's
		/// vikings do at once (see VikingsPerJob)
		/// </summary>
		private static readonly int FarmingKey = "kriona.VikingVillages.vikingFarming".GetStableHashCode();

		/// <summary>
		/// How often a viking looks for work in the fields, in seconds, how much it picks before putting it away, how
		/// near a spot it plants from, and how often what grows in a village's fields is looked at again, in seconds
		/// </summary>
		private const float FarmCheckInterval = 15f;
		private const int FarmLoad = 40;
		private const float PlantReach = 2f;
		private const float FieldLookInterval = 10f;

		/// <summary>
		/// How much a plant raises Farming, the way a pick does
		/// </summary>
		private const float PlantSkill = 1f;

		/// <summary>
		/// When the viking next looks for work in the fields, by Time.time
		/// </summary>
		private float nextFarmCheck;

		/// <summary>
		/// What was last seen of a village's fields - its plots, the spots with nothing growing or something growing on
		/// ground that isn't tilled, which won't grow until it is, how many of each thing its spots are planted with take
		/// between them (see FieldHeld), and when it was looked at, by Time.time
		/// </summary>
		private class FieldLook
		{
			public float At;
			public List<FarmPlots.Plot> Plots;
			public List<FarmPlots.Spot> Empty;
			public Dictionary<string, int> Held;
		}

		/// <summary>
		/// What was last seen of each village's fields, by its generator's ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, FieldLook> fieldLooks = new Dictionary<ZDOID, FieldLook>();

		/// <summary>
		/// Looks at a village's fields, or gets what was seen of them in the last FieldLookInterval seconds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>What was seen</returns>
		private static FieldLook LookAtFields(Village village)
		{
			if (fieldLooks.TryGetValue(village.Zdo.m_uid, out FieldLook known) && Time.time - known.At < FieldLookInterval)
			{
				return(known);
			}
			FieldLook look = new FieldLook { At = Time.time, Plots = FarmPlots.Of(village.Zdo), Empty = new List<FarmPlots.Spot>(), Held = new Dictionary<string, int>() };
			foreach (FarmPlots.Plot plot in look.Plots)
			{
				bool loaded = ZoneSystem.instance.IsZoneLoaded(plot.Center);
				foreach (FarmPlots.Spot spot in FarmPlots.Spots(plot))
				{
					string cost = PlantCost(spot, out int amount);
					if (cost != null)
					{
						look.Held.TryGetValue(cost, out int held);
						look.Held[cost] = held + amount;
					}
					if (loaded && (!FarmFields.Growing(spot) || !FarmFields.Tilled(spot.Position)))
					{
						look.Empty.Add(spot);
					}
				}
			}
			fieldLooks[village.Zdo.m_uid] = look;
			return(look);
		}

		/// <summary>
		/// Works out what a village holds back in its chests to plant its fields with - as many of a thing as its spots
		/// planted with it take, so its seed plants always have a carrot or onion to grow from and its barley something
		/// to sow, rather than all of it going into meals or being eaten
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="item">The prefab name of what a spot is planted with</param>
		/// <returns>How many, or 0 for something no spot takes</returns>
		internal static int FieldHeld(Village village, string item)
		{
			return((item != null && LookAtFields(village).Held.TryGetValue(item, out int held)) ? held : 0);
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
			return(held > 0 && Stored(item, UsableChests()) <= held);
		}

		/// <summary>
		/// Finds work for the viking in the village's fields by day, a few vikings of the village at a time - something
		/// grown to harvest, or a spot with nothing growing to plant when the village has a cultivator and what the spot
		/// is planted with. Short of what a spot is planted with, it goes out for it instead, foraging the wild plants
		/// that give it (see GatherFor)
		/// </summary>
		/// <returns>The job, or null when there's nothing it can do in the fields</returns>
		private Job FindFarmWork()
		{
			if (Time.time < nextFarmCheck || IsNight() || IsDusk() || OtherDoing(FarmingKey))
			{
				return(null);
			}
			nextFarmCheck = Time.time + FarmCheckInterval;
			FieldLook look = LookAtFields(village);
			if (look.Plots.Count == 0)
			{
				return(null);
			}
			if (FindHarvest(look.Plots) != null)
			{
				return(new FarmJob(this));
			}
			if (look.Empty.Count == 0 || (OwnTool(CultivatorPrefab) == null && ChestWithCraft(CultivatorPrefab) == null))
			{
				return(null);
			}
			string missing = null;
			foreach (FarmPlots.Spot spot in look.Empty)
			{
				string cost = PlantCost(spot, out int _);
				if (cost == null)
				{
					continue;
				}
				// A plant on ground that isn't tilled only needs its ground tilled again
				if (FarmFields.Growing(spot) || CarriedCraft(cost) > 0 || ChestWithCraft(cost) != null)
				{
					return(new FarmJob(this));
				}
				missing = (missing ?? cost);
			}
			return(GatherFor(missing));
		}

		/// <summary>
		/// Finds work in the fields for the kri_vv_job console command, without waiting out FarmCheckInterval
		/// </summary>
		/// <returns>The job, or null when there's nothing it can do in the fields</returns>
		private Job ForcedFarm()
		{
			nextFarmCheck = 0f;
			return(FindFarmWork());
		}

		/// <summary>
		/// Gets what planting a spot takes - its crop's seeds, or the crop itself for a spot that grows seeds
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="amount">Set to how many</param>
		/// <returns>The prefab name, or null when the crop isn't known</returns>
		private static string PlantCost(FarmPlots.Spot spot, out int amount)
		{
			Crops.Growth growth = Crops.GrowthOf(Crops.Find(spot.Crop));
			amount = 0;
			if (growth == null)
			{
				return(null);
			}
			if (spot.Seed && growth.SeedCost != null)
			{
				amount = growth.SeedCostAmount;
				return(growth.SeedCost);
			}
			amount = growth.CostAmount;
			return(growth.Cost);
		}

		/// <summary>
		/// Finds the nearest thing grown in the village's fields to harvest - a crop ready to pick, or berries on a
		/// vine - that no other viking is after and the viking has room to carry, with a chest that has room for it
		/// </summary>
		/// <param name="plots">The village's plots</param>
		/// <returns>The pickable, or null when there's none</returns>
		private Pickable FindHarvest(List<FarmPlots.Plot> plots)
		{
			List<Container> chests = UsableChests();
			Pickable nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Pickable pickable in LoadedPickables())
			{
				ZNetView view = ((pickable != null) ? pickable.m_nview : null);
				if (view == null || !view.IsValid() || pickable.m_itemPrefab == null || !pickable.CanBePicked() || FarmFields.PlotAt(plots, view.transform.position) == null)
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (Avoided(id) || (workClaims.TryGetValue(id, out VillageLife holder) && holder != this && holder != null && holder.job != null))
				{
					continue;
				}
				float distance = Vector3.Distance(view.transform.position, transform.position);
				if (distance >= nearestDistance)
				{
					continue;
				}
				ItemDrop.ItemData gives = ItemOf(pickable.m_itemPrefab.name);
				if (gives == null)
				{
					continue;
				}
				ItemDrop.ItemData load = gives.Clone();
				int amount = ForageAmount(pickable);
				load.m_stack = CarriedLootOf(load) + amount;
				if (CarryRoom(load, CarryLoot) < amount || !chests.Exists((Container chest) => HasRoom(chest, load, chests)))
				{
					continue;
				}
				nearest = pickable;
				nearestDistance = distance;
			}
			return(nearest);
		}

		/// <summary>
		/// Tending the village's fields by day - harvesting what's grown the way a player picks it, the bonus from Farming
		/// included, and planting each spot with nothing growing the way a player's cultivator does: taking a cultivator
		/// from a chest and what the spot is planted with, then swinging it at the spot - tilling it first when its
		/// ground has lost its tilling - which uses up what it's planted with and wears the cultivator down. A cultivator
		/// that breaks is repaired at the workbench before it plants on. What it harvests is put away as loot, and once
		/// it's done it repairs the cultivator at the workbench, then puts it and what's left back in a chest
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
			private bool finishing;
			private int done;
			private float actAt = -1f;
			private float hitAt = -1f;
			private float nextSwing;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public FarmJob(VillageLife owner) : base(owner)
			{
				repair = new ToolRepair(owner);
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
			/// Notes that the viking is tending the fields, so only a few vikings of the village do at once
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(FarmingKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Harvests what's grown, then plants the spots with nothing growing, until it has done FarmLoad of them,
			/// there's nothing left to do or it's dusk - then repairs the cultivator at the workbench when it's worn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done and the cultivator repaired, the cultivator can't be repaired, or it's night</returns>
			public override bool Tick(float dt)
			{
				if (IsNight())
				{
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
					repair.Renew();
				}
				if (!finishing && (IsDusk() || done >= FarmLoad || (harvest == null && planting == null && !PickNext())))
				{
					finishing = true;
					ReleaseHarvest();
					NextSpot();
				}
				if (finishing)
				{
					return(Finish(dt));
				}
				return((harvest != null) ? Harvest(dt) : Plant(dt));
			}

			/// <summary>
			/// Repairs the cultivator at the workbench once the work is done, when it's worn, so it goes back in a chest
			/// whole
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's repaired, needs no repair, or can't be repaired</returns>
			private bool Finish(float dt)
			{
				ItemDrop.ItemData cultivator = life.OwnTool(CultivatorPrefab);
				if (cultivator == null || !cultivator.m_shared.m_useDurability || cultivator.m_durability >= cultivator.GetMaxDurability())
				{
					return(true);
				}
				return(repair.Tick(dt, cultivator, out bool gaveUp) || gaveUp);
			}

			/// <summary>
			/// Picks what to do next - the nearest thing grown to harvest, or else the nearest spot with nothing growing
			/// that it has or can get what to plant it with, while the village has a cultivator - claiming it
			/// </summary>
			/// <returns>False when there's nothing left to do</returns>
			private bool PickNext()
			{
				FieldLook look = LookAtFields(life.village);
				harvest = life.FindHarvest(look.Plots);
				if (harvest != null)
				{
					harvestId = harvest.m_nview.GetZDO().m_uid;
					life.ClaimWork(harvestId);
					actAt = -1f;
					return(true);
				}
				if (life.OwnTool(CultivatorPrefab) == null && life.ChestWithCraft(CultivatorPrefab) == null)
				{
					return(false);
				}
				float nearest = float.MaxValue;
				foreach (FarmPlots.Spot spot in look.Empty)
				{
					string cost = PlantCost(spot, out int _);
					Vector3Int key = SpotKey(spot);
					float distance = Utils.DistanceXZ(spot.Position, life.transform.position);
					if (cost == null || distance >= nearest || (!FarmFields.Growing(spot) && life.CarriedCraft(cost) <= 0 && life.ChestWithCraft(cost) == null))
					{
						continue;
					}
					if (!life.ClaimWork(key))
					{
						continue;
					}
					if (planting != null)
					{
						life.ReleaseWork(plantingKey);
					}
					planting = spot;
					plantingKey = key;
					nearest = distance;
				}
				hitAt = -1f;
				return(planting != null);
			}

			/// <summary>
			/// Gets the key a spot is claimed by - where it stands, to the nearest 10 centimeters
			/// </summary>
			/// <param name="spot">The spot</param>
			/// <returns>The key</returns>
			private static Vector3Int SpotKey(FarmPlots.Spot spot)
			{
				return(Vector3Int.RoundToInt(spot.Position * 10f));
			}

			/// <summary>
			/// Walks to what it's harvesting and picks it, leaving what it can't get to alone for a while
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
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					ItemDrop.ItemData gives = ItemOf(harvest.m_itemPrefab.name);
					int got = ((gives != null) ? life.Pick(harvest, gives) : 0);
					if (got > 0)
					{
						TestLog.Count("Harvested from the fields", TestLog.ItemName(gives), got);
					}
					if (got > 0 && VikingFood.IsFood(gives))
					{
						life.NoteFoodFound();
					}
					done++;
					ReleaseHarvest();
					return(false);
				}
				if (Utils.DistanceXZ(harvest.transform.position, life.transform.position) > ItemReach)
				{
					life.Go(dt, harvest.transform.position, ItemReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(harvest.m_nview);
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
			/// Lets go of what it was harvesting
			/// </summary>
			private void ReleaseHarvest()
			{
				if (harvestId != ZDOID.None)
				{
					life.ReleaseWork(harvestId);
					harvestId = ZDOID.None;
				}
				harvest = null;
				actAt = -1f;
			}

			/// <summary>
			/// Plants the spot it picked - getting a cultivator and what the spot is planted with first, repairing the
			/// cultivator at the workbench when it's broken, then walking to the spot and swinging the cultivator at it,
			/// tilling it first when it has lost its tilling
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it can't get a cultivator, or can't repair a broken one, so the job ends</returns>
			private bool Plant(float dt)
			{
				FarmPlots.Spot spot = planting.Value;
				ItemDrop.ItemData cultivator = life.OwnTool(CultivatorPrefab);
				if (cultivator == null)
				{
					if (cultivatorRun == null)
					{
						Container store = life.ChestWithCraft(CultivatorPrefab);
						if (store == null)
						{
							return(true);
						}
						cultivatorRun = new ItemRun(life, store, (ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == CultivatorPrefab, CultivatorPrefab, null);
					}
					if (cultivatorRun.Tick(dt, out ItemDrop.ItemData _) && life.OwnTool(CultivatorPrefab) == null)
					{
						return(true);
					}
					return(false);
				}
				if (cultivator.m_shared.m_useDurability && cultivator.m_durability <= 0f)
				{
					// A broken cultivator is repaired at the workbench before it plants on
					return(!repair.Tick(dt, cultivator, out bool gaveUp) && gaveUp);
				}
				string cost = PlantCost(spot, out int amount);
				// Something growing on ground that isn't tilled only has its ground tilled again, which takes nothing
				bool tillOnly = FarmFields.Growing(spot);
				if (cost == null || (tillOnly && FarmFields.Tilled(spot.Position)))
				{
					NextSpot();
					return(false);
				}
				if (!tillOnly && life.CarriedCraft(cost) < amount)
				{
					if (Fetch(dt, cost, amount - life.CarriedCraft(cost)))
					{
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
			/// it, using up what it's planted with - wearing the cultivator down either way, the way a player's does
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
				if (!FarmFields.Tilled(spot.Position))
				{
					FarmFields.Till(spot.Position);
					TestLog.Count("Field spots tilled again", spot.Crop);
					// What already grows there grows once its ground is tilled
					if (FarmFields.Growing(spot))
					{
						done++;
						NextSpot();
					}
					return;
				}
				if (life.UseCarried(cost, amount) && FarmFields.Plant(spot) != null)
				{
					life.RaiseSkill(Skills.SkillType.Farming, PlantSkill);
					TestLog.Count("Planted in the fields", spot.Crop + (spot.Seed ? " (for seeds)" : ""));
					done++;
				}
				NextSpot();
			}

			/// <summary>
			/// Walks to the nearest chest holding what the spot is planted with and takes it - giving up when no chest
			/// holds it any more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="item">The item's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>True when it gives up</returns>
			private bool Fetch(float dt, string item, int needed)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.ChestWithCraft(item);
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
				int took = life.TakeCraft(chest, item, Mathf.Max(needed, FetchMore(item)));
				if (took <= 0)
				{
					life.Avoid(chest.m_nview);
				}
				chest = null;
				actAt = -1f;
				return(false);
			}

			/// <summary>
			/// Works out how many of what it plants with it takes from a chest at once - as many as the spots with
			/// nothing growing that take it, up to what's left of its load
			/// </summary>
			/// <param name="item">The item's prefab name</param>
			/// <returns>How many</returns>
			private int FetchMore(string item)
			{
				int wanted = 0;
				foreach (FarmPlots.Spot spot in LookAtFields(life.village).Empty)
				{
					string cost = PlantCost(spot, out int amount);
					if (cost == item)
					{
						wanted += amount;
					}
				}
				return(Mathf.Min(wanted, FarmLoad - done));
			}

			/// <summary>
			/// Lets go of the spot it was planting, to pick the next - leaving it out of what was seen of the fields, since
			/// it's planted now, had something growing after all or couldn't be reached
			/// </summary>
			private void NextSpot()
			{
				if (planting != null)
				{
					life.ReleaseWork(plantingKey);
					Vector3Int key = plantingKey;
					LookAtFields(life.village).Empty.RemoveAll((FarmPlots.Spot spot) => SpotKey(spot) == key);
				}
				planting = null;
				hitAt = -1f;
				actAt = -1f;
				chest = null;
			}

			/// <summary>
			/// Lets go of what it was after, puts the cultivator away, carries what's left of what it plants with back to
			/// a chest and notes it's no longer tending the fields
			/// </summary>
			public override void End()
			{
				ReleaseHarvest();
				NextSpot();
				if (cultivatorRun != null)
				{
					cultivatorRun.Release();
				}
				repair.Release();
				life.PutToolAway(CultivatorPrefab);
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
	}
}
