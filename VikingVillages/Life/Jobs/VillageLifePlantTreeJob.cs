using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Planting a city's trees again once they've been cut down (see PlantTreeJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long the viking leaves a tree it couldn't plant alone, in seconds
		/// </summary>
		private const float TreeAvoidTime = 300f;

		/// <summary>
		/// How much planting a tree raises the Farming skill, as planting a crop does
		/// </summary>
		private const float TreePlantSkill = 1f;

		/// <summary>
		/// The share of its durability a tool used to plant a tree is down to when it's repaired before it's put away
		/// </summary>
		private const float TreeToolWorn = 0.5f;

		/// <summary>
		/// Until when the viking leaves each of its city's trees it couldn't plant alone, in Time.time seconds, by the
		/// tree's index in the city's plan
		/// </summary>
		private readonly Dictionary<int, float> avoidedTrees = new Dictionary<int, float>();

		/// <summary>
		/// Finds the nearest of a city's trees that are gone for the viking to plant again (see CityRegrowth.MissingTrees),
		/// claiming it - not in a thunderstorm
		/// </summary>
		/// <returns>The job, or null when there's none to plant, or no seeds, cultivator or axe for one</returns>
		private Job FindTreeWork()
		{
			if (village == null || !village.IsCity() || VikingWeather.Storming())
			{
				return(null);
			}
			CityRegrowth.TreeSpot spot = NextTree();
			return((spot != null) ? new PlantTreeJob(this, spot) : null);
		}

		/// <summary>
		/// Picks the nearest of the city's trees that are gone that the viking can plant now (see CanPlantTree), and claims
		/// it
		/// </summary>
		/// <returns>The tree, or null when there's none</returns>
		private CityRegrowth.TreeSpot NextTree()
		{
			List<CityRegrowth.TreeSpot> missing = CityRegrowth.MissingTrees(village);
			if (missing.Count == 0)
			{
				return(null);
			}
			List<CityRegrowth.TreeSpot> nearest = new List<CityRegrowth.TreeSpot>(missing);
			nearest.Sort((CityRegrowth.TreeSpot first, CityRegrowth.TreeSpot second) => Utils.DistanceXZ(first.Position, transform.position).CompareTo(Utils.DistanceXZ(second.Position, transform.position)));
			return(nearest.Find((CityRegrowth.TreeSpot spot) => CanPlantTree(spot) && ClaimWork(TreeKey(spot))));
		}

		/// <summary>
		/// Gets what one of the city's trees is claimed by (see ClaimWork)
		/// </summary>
		/// <param name="spot">The tree</param>
		/// <returns>The key</returns>
		private string TreeKey(CityRegrowth.TreeSpot spot)
		{
			return("cityTree:" + village.Zdo.m_uid + ":" + spot.Index);
		}

		/// <summary>
		/// Checks whether the viking can plant one of the city's trees now - it's still gone, nothing is built in its place,
		/// the viking can go there, and it has or can get the seeds, a cultivator, and with a stump or log in the way, an
		/// axe
		/// </summary>
		/// <param name="spot">The tree</param>
		/// <returns>True when it can</returns>
		private bool CanPlantTree(CityRegrowth.TreeSpot spot)
		{
			if (avoidedTrees.TryGetValue(spot.Index, out float until) && Time.time < until)
			{
				return(false);
			}
			if (HeldByOther(TreeKey(spot)) || !CityReaches(spot.Position) || AvoidsWorkAt(spot.Position) || Warded(spot.Position) || CityRegrowth.BuiltOver(spot.Position) || CityRegrowth.TreeStands(spot))
			{
				return(false);
			}
			string seeds = CityRegrowth.SeedsOf(spot.Kind, out int amount);
			if (seeds == null || (CarriedCraft(seeds) < amount && ChestWithCraft(seeds) == null) || !FieldToolReady(CultivatorPrefab, out bool _))
			{
				return(false);
			}
			return(CityRegrowth.LeftBy(spot) == null || CarriedAxe() != null || SmithyAxeChest() != null);
		}

		/// <summary>
		/// Finds an axe the viking carries for the Smithy's chest, broken or not
		/// </summary>
		/// <returns>The axe, or null when it carries none</returns>
		private ItemDrop.ItemData CarriedAxe()
		{
			return(humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && IsSmithyAxe(item)));
		}

		/// <summary>
		/// Checks whether an item is one of the axes the Smithy keeps
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsSmithyAxe(ItemDrop.ItemData item)
		{
			return(item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == CityTools.AxePrefab);
		}

		/// <summary>
		/// Finds the Smithy's chest while it holds an axe no other viking is on its way to take - the axes in other chests
		/// are weapons
		/// </summary>
		/// <returns>The chest, or null when it holds none or isn't free to use</returns>
		private Container SmithyAxeChest()
		{
			return(UsableChests().Find((Container chest) => CityChests.RoleNameOf(chest) == CityTools.SmithyChest && !Avoided(chest.m_nview.GetZDO().m_uid) && UnclaimedTools(chest, IsSmithyAxe, CityTools.AxePrefab) > 0));
		}

		/// <summary>
		/// Planting a city's trees again, one after another - for each, getting its seeds and a cultivator from the chests,
		/// and an axe from the Smithy's when a stump or log is in the way, chopping those up a swing per hit, then planting
		/// the tree's sapling with a swing of the cultivator. The tools wear as a player's do. One that breaks is repaired
		/// before it carries on, and one worn past TreeToolWorn once the trees are planted, then they go back to their
		/// chests
		/// </summary>
		private class PlantTreeJob : Job
		{
			private readonly CraftFetch fetch;
			private readonly ToolRepair repair;
			private CityRegrowth.TreeSpot spot;
			private ItemRun axeRun;
			private ItemRun cultivatorRun;

			/// <summary>
			/// Whether the swing under way is the cultivator's, what the axe is swung at when it isn't, and when the swing
			/// lands, in Time.time seconds, or below 0 with no swing under way
			/// </summary>
			private bool planting;
			private Collider chopping;
			private float hitAt = -1f;
			private float nextSwing;
			private float nextRenew;
			private float nextEnemyCheck;
			private string doing = "getting ready";

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="first">The tree it plants first, claimed already</param>
			public PlantTreeJob(VillageLife owner, CityRegrowth.TreeSpot first) : base(owner)
			{
				spot = first;
				fetch = new CraftFetch(owner);
				repair = new ToolRepair(owner);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, the tree and what it's doing</returns>
			public override string Describe()
			{
				return("Planting a tree" + ((spot != null) ? " (" + spot.Kind + " at " + Coords.Of(spot.Position, "F1") + ")" : "") + ", " + doing);
			}

			/// <summary>
			/// Gets what the tree takes, clears its spot and plants it, then goes on to the next, and repairs the worn tools
			/// after the last
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once there's no tree left it can plant and its tools are repaired, at dusk, or with an enemy
			/// near the tree that keeps it off</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					RenewRun(axeRun);
					RenewRun(cultivatorRun);
				}
				if (spot == null)
				{
					return(RepairWorn(dt));
				}
				if (life.DropsWorkAt(spot.Position, ref nextEnemyCheck))
				{
					return(true);
				}
				if (hitAt >= 0f)
				{
					life.Face((chopping != null) ? chopping.bounds.center : spot.Position);
					if (Time.time >= hitAt)
					{
						hitAt = -1f;
						Land();
					}
					return(false);
				}
				string seeds = CityRegrowth.SeedsOf(spot.Kind, out int amount);
				int needed = amount - life.CarriedCraft(seeds);
				if (needed > 0)
				{
					doing = "getting " + seeds;
					if (fetch.Tick(dt, seeds, needed))
					{
						GiveUp("no seeds");
					}
					return(false);
				}
				if (!GetCultivator(dt, out ItemDrop.ItemData cultivator))
				{
					return(false);
				}
				Collider left = CityRegrowth.LeftBy(spot);
				if (left == null)
				{
					doing = "planting it";
					Work(dt, cultivator, spot.Position, null);
				}
				else if (GetAxe(dt, out ItemDrop.ItemData axe))
				{
					doing = "chopping up what's in the way";
					Work(dt, axe, left.bounds.center, left);
				}
				return(false);
			}

			/// <summary>
			/// Keeps the viking's claim on the tool in the chest it's on its way to
			/// </summary>
			/// <param name="run">The run for the tool, or null when it isn't after it</param>
			private static void RenewRun(ItemRun run)
			{
				if (run != null)
				{
					run.Renew();
				}
			}

			/// <summary>
			/// Gets a cultivator - its own, one it carries for a chest, or one from a chest
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="cultivator">Set to the cultivator, or null while it has none</param>
			/// <returns>True once it has it</returns>
			private bool GetCultivator(float dt, out ItemDrop.ItemData cultivator)
			{
				cultivator = (life.OwnTool(CultivatorPrefab) ?? life.ReclaimCarriedTool(CultivatorPrefab));
				if (cultivator != null)
				{
					return(true);
				}
				doing = "getting a cultivator";
				if (cultivatorRun == null)
				{
					System.Predicate<ItemDrop.ItemData> wanted = (ItemDrop.ItemData item) => item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == CultivatorPrefab;
					bool leaves = life.LeavesToolToKeepers(CultivatorPrefab, life.ChestFieldTools(CultivatorPrefab).Count);
					Container chest = (leaves ? null : life.Nearest(life.UsableChests().FindAll((Container each) => !life.Avoided(each.m_nview.GetZDO().m_uid) && life.UnclaimedTools(each, wanted, CultivatorPrefab) > 0)));
					if (chest == null)
					{
						GiveUp("no cultivator");
						return(false);
					}
					cultivatorRun = new ItemRun(life, chest, wanted, CultivatorPrefab, null, false);
				}
				if (cultivatorRun.Tick(dt, out ItemDrop.ItemData got))
				{
					cultivatorRun = null;
					if (got == null)
					{
						GiveUp("no cultivator");
					}
				}
				return(false);
			}

			/// <summary>
			/// Gets an axe from the Smithy's chest, which stays carried for that chest while it's in hand, so the Smith
			/// counts it as coming back and the viking never takes it for its own weapon
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="axe">Set to the axe, or null while it has none</param>
			/// <returns>True once it has it</returns>
			private bool GetAxe(float dt, out ItemDrop.ItemData axe)
			{
				axe = life.CarriedAxe();
				if (axe != null)
				{
					return(true);
				}
				doing = "getting an axe";
				if (axeRun == null)
				{
					Container smithy = life.SmithyAxeChest();
					if (smithy == null)
					{
						GiveUp("no axe");
						return(false);
					}
					axeRun = new ItemRun(life, smithy, IsSmithyAxe, CityTools.AxePrefab, null, false);
				}
				if (axeRun.Tick(dt, out ItemDrop.ItemData got))
				{
					axeRun = null;
					if (got == null)
					{
						GiveUp("no axe");
						return(false);
					}
					got.m_customData[VikingItems.CarryKey] = CarryLoot;
					life.humanoid.GetInventory().Changed();
				}
				return(false);
			}

			/// <summary>
			/// Walks up to the work and swings a tool at it, repairing the tool first when it's broken
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="tool">The tool</param>
			/// <param name="point">Where the work is</param>
			/// <param name="target">What the tool is swung at, or null for the ground</param>
			private void Work(float dt, ItemDrop.ItemData tool, Vector3 point, Collider target)
			{
				if (tool.m_shared.m_useDurability && tool.m_durability <= 0f)
				{
					doing = "repairing its " + PrefabNames.Of(tool.m_dropPrefab);
					if (!repair.Tick(dt, tool, out bool gaveUp) && gaveUp)
					{
						life.moveFailed = false;
						GiveUp("a broken tool it couldn't repair");
					}
					return;
				}
				if (Utils.DistanceXZ(point, life.transform.position) > WorkReach)
				{
					life.Go(dt, point, WorkReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						GiveUp("couldn't get to it");
					}
					return;
				}
				// Swimming there, when it may not swing a tool in water, it can't work on the spot (see WaterTools)
				if (!WaterTools.MayUseGear(life.humanoid))
				{
					GiveUp("in the water");
					return;
				}
				life.Face(point);
				if (!life.humanoid.IsItemEquiped(tool))
				{
					life.humanoid.EquipItem(tool, false);
				}
				if (Time.time < nextSwing)
				{
					return;
				}
				VikingPoses.Swing(life.humanoid, tool);
				planting = (target == null);
				chopping = target;
				hitAt = Time.time + SwingHitTime;
				nextSwing = Time.time + SwingInterval;
				Worked();
			}

			/// <summary>
			/// Finishes a swing - hitting what the axe was swung at, or planting the tree with the cultivator
			/// </summary>
			private void Land()
			{
				if (!planting)
				{
					ItemDrop.ItemData axe = life.CarriedAxe();
					// What it swung at may have been destroyed before the swing landed
					if (axe != null && chopping != null)
					{
						Chop(axe, chopping);
						Wear(axe);
					}
					chopping = null;
					return;
				}
				string seeds = CityRegrowth.SeedsOf(spot.Kind, out int amount);
				ItemDrop.ItemData cultivator = life.OwnTool(CultivatorPrefab);
				if (cultivator != null && !CityRegrowth.TreeStands(spot) && life.CarriedCraft(seeds) >= amount && CityRegrowth.PlantTree(spot))
				{
					life.UseCarriedCraft(seeds, amount);
					Wear(cultivator);
					life.RaiseSkill(Skills.SkillType.Farming, TreePlantSkill);
					life.NoteWorkDone(EmoteSpeech.TreeWork);
				}
				NextSpot();
			}

			/// <summary>
			/// Hits a stump or log with the axe the way a player's swing does (see Attack.DoMeleeAttack) - with the axe's
			/// damage and tool tier, scaled by the viking's skill at chopping wood, which it raises
			/// </summary>
			/// <param name="axe">The axe</param>
			/// <param name="target">The stump's or log's collider</param>
			private void Chop(ItemDrop.ItemData axe, Collider target)
			{
				IDestructible wood = target.GetComponentInParent<IDestructible>();
				if (wood == null)
				{
					return;
				}
				Attack attack = axe.m_shared.m_attack;
				Skills.SkillType skill = ((attack.m_specialHitSkill != Skills.SkillType.None) ? attack.m_specialHitSkill : axe.m_shared.m_skillType);
				float factor = life.humanoid.GetRandomSkillFactor(skill) * attack.m_damageMultiplier;
				Vector3 eye = life.humanoid.m_eye.position;
				HitData hit = new HitData();
				hit.m_toolTier = (short)axe.m_shared.m_toolTier;
				hit.m_itemLevel = (short)axe.m_quality;
				hit.m_itemWorldLevel = (byte)axe.m_worldLevel;
				hit.m_skill = skill;
				hit.m_damage = axe.GetDamage();
				hit.m_damage.Modify(factor);
				hit.m_pushForce = axe.m_shared.m_attackForce * factor * attack.m_forceMultiplier;
				hit.m_point = target.bounds.ClosestPoint(eye);
				hit.m_dir = (hit.m_point - eye).normalized;
				hit.m_hitCollider = target;
				hit.m_hitType = HitData.HitType.EnemyHit;
				hit.SetAttacker(life.humanoid);
				life.humanoid.GetSEMan().ModifyAttack(skill, ref hit);
				axe.m_shared.m_hitEffect.Create(hit.m_point, Quaternion.identity);
				attack.m_hitEffect.Create(hit.m_point, Quaternion.identity);
				wood.Damage(hit);
				life.RaiseSkill(skill, attack.m_raiseSkillAmount);
			}

			/// <summary>
			/// Wears a tool down by a swing, the way a player's is
			/// </summary>
			/// <param name="tool">The tool</param>
			private static void Wear(ItemDrop.ItemData tool)
			{
				if (tool.m_shared.m_useDurability)
				{
					tool.m_durability = Mathf.Max(0f, tool.m_durability - tool.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
				}
			}

			/// <summary>
			/// Leaves the tree alone for TreeAvoidTime and goes on to the next
			/// </summary>
			/// <param name="why">Why, for the log's totals</param>
			private void GiveUp(string why)
			{
				TestLog.Count("City trees not planted, by why", why);
				life.avoidedTrees[spot.Index] = Time.time + TreeAvoidTime;
				NextSpot();
			}

			/// <summary>
			/// Lets go of the tree and picks the next one, if any
			/// </summary>
			private void NextSpot()
			{
				Release(life.TreeKey(spot));
				chopping = null;
				spot = life.NextTree();
			}

			/// <summary>
			/// Repairs the axe and cultivator if they're worn past TreeToolWorn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once neither is, or one can't be repaired</returns>
			private bool RepairWorn(float dt)
			{
				doing = "repairing its tools";
				foreach (ItemDrop.ItemData tool in new[] { life.CarriedAxe(), life.OwnTool(CultivatorPrefab) })
				{
					if (tool != null && tool.m_shared.m_useDurability && tool.m_durability < tool.GetMaxDurability() * TreeToolWorn)
					{
						repair.Tick(dt, tool, out bool gaveUp);
						return(gaveUp);
					}
				}
				return(true);
			}

			/// <summary>
			/// Stops working and has the tools and any seeds left carried back to their chests
			/// </summary>
			public override void End()
			{
				if (axeRun != null)
				{
					axeRun.Release();
				}
				if (cultivatorRun != null)
				{
					cultivatorRun.Release();
				}
				repair.Release();
				ItemDrop.ItemData axe = life.CarriedAxe();
				if (axe != null && life.humanoid.IsItemEquiped(axe))
				{
					life.humanoid.UnequipItem(axe, false);
				}
				if (!life.KeepsFarmTool(CultivatorPrefab))
				{
					life.PutToolAway(CultivatorPrefab);
				}
				life.ReturnCraft();
			}
		}
	}
}
