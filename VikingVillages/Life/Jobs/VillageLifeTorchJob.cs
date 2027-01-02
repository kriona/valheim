using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Taking a torch from the village's chests (see TakeTorchJob) or crafting a new one (see TorchJob), and when a
	/// viking needs one
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether an item is a torch a viking can carry
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsTorch(ItemDrop.ItemData item)
		{
			return(item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch);
		}

		/// <summary>
		/// Checks whether a torch in a chest has enough burn left for a viking to take it up in place of crafting one -
		/// more than TorchReplaceShare of its strength, or it would need another as soon as it had it (see NeedsTorch)
		/// </summary>
		/// <param name="item">The item in the chest</param>
		/// <returns>True when it's such a torch</returns>
		private static bool IsSpareTorch(ItemDrop.ItemData item)
		{
			return(IsTorch(item) && item.m_dropPrefab != null && !VikingItems.IsCarried(item) && item.m_durability > item.GetMaxDurability() * TorchReplaceShare);
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding a torch the viking can take up (see IsSpareTorch)
		/// </summary>
		/// <returns>The chest, or null when none holds one</returns>
		private Container FindTorchChest()
		{
			return(Nearest(UsableChests().FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists(IsSpareTorch))));
		}

		/// <summary>
		/// Finds a torch for the viking - when its own is half burnt or it has none, and it has no spare (see NeedsTorch) -
		/// one from the village's chests, or else one to craft with what the torch takes in the chests or carried, and wood
		/// it can get, or else the job that gets what the village is short of, like a hunt for resin (see GatherFor)
		/// </summary>
		/// <returns>The job, or null when it needs no torch or can't get what one takes</returns>
		private Job FindTorchWork()
		{
			if (!NeedsTorch())
			{
				return(null);
			}
			if (FindTorchChest() != null)
			{
				return(new TakeTorchJob(this));
			}
			ArrowPlan plan = PlanCraft(TorchPrefab, out string missing);
			if (plan == null)
			{
				return(GatherFor(missing));
			}
			bool woodLeft = (Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
			return(woodLeft ? new TorchJob(this, plan) : null);
		}

		/// <summary>
		/// Checks whether the viking goes without torches - with its own dverger circlet to light its way, or as one of a
		/// city's, whose PC vikings and Jarl have a circlet and whose other NPC vikings carry no light (see CityGear), or
		/// as a PC or NPC Dvergr
		/// </summary>
		/// <returns>True when it does</returns>
		private bool NoTorches()
		{
			return(IsDvergr() || (viking != null && viking.HasCirclet()) || CityFolk.IsTownsfolk(nview.GetZDO()));
		}

		/// <summary>
		/// Checks whether the viking needs a new torch - it has none of its own, or its only one has burnt down to
		/// TorchReplaceShare of its strength - which it never does when it goes without torches (see NoTorches)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool NeedsTorch()
		{
			if (NoTorches())
			{
				return(false);
			}
			List<ItemDrop.ItemData> torches = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && !VikingItems.IsCarried(item));
			if (torches.Count != 1)
			{
				return(torches.Count == 0);
			}
			ItemDrop.ItemData torch = torches[0];
			return(torch.m_durability <= torch.GetMaxDurability() * TorchReplaceShare);
		}

		/// <summary>
		/// Checks whether the viking's torches won't see it through the dark - for the night watch, when they don't hold
		/// enough burn between them to last the rest of its shift (see WatchLeft), and for any other viking, when it has
		/// none of its own at all. A viking that goes without torches (see NoTorches) needs none
		/// </summary>
		/// <returns>True when they won't</returns>
		private bool TorchShort()
		{
			if (NoTorches())
			{
				return(false);
			}
			List<ItemDrop.ItemData> torches = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && !VikingItems.IsCarried(item));
			if (torches.Count == 0)
			{
				return(true);
			}
			if (!IsWatch())
			{
				return(false);
			}
			float burn = 0f;
			foreach (ItemDrop.ItemData torch in torches)
			{
				float drain = torch.m_shared.m_durabilityDrain * Game.m_durabilityRate;
				if (!torch.m_shared.m_useDurability || drain <= 0f)
				{
					return(false);
				}
				burn += torch.m_durability / drain;
			}
			return(burn < WatchLeft());
		}

		/// <summary>
		/// Finds a torch for the viking at dusk or night, when its torches won't see it through the dark (see TorchShort) -
		/// one from the village's chests, or else one to craft, only from wood and what else a torch takes that it carries
		/// or the chests hold, since it doesn't go out gathering in the dark - leaving it for NightTorchRetry seconds when
		/// they can't give it that
		/// </summary>
		/// <returns>The job, or null when its torches will do or it can't craft one</returns>
		private Job FindNightTorchWork()
		{
			if (Time.time < nightTorchAgainAt || !TorchShort())
			{
				return(null);
			}
			if (FindTorchChest() != null)
			{
				return(new TakeTorchJob(this));
			}
			ArrowPlan plan = PlanCraft(TorchPrefab, out string _);
			if (plan == null || VillageWood() < plan.Wood)
			{
				nightTorchAgainAt = Time.time + NightTorchRetry;
				return(null);
			}
			return(new TorchJob(this, plan, true));
		}

		/// <summary>
		/// Takes a torch out of a chest the viking has reached for its own (see IsSpareTorch)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when the chest is in use or has none left, or the viking has no room for it</returns>
		private bool TakeTorch(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			Inventory store = chest.GetInventory();
			ItemDrop.ItemData torch = store.GetAllItems().Find(IsSpareTorch);
			if (torch == null || Carry(torch, 1, CarryCraft) <= 0)
			{
				return(false);
			}
			store.RemoveItem(torch, 1);
			ItemDrop.ItemData taken = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsTorch(item) && IsCarriedFor(item, CarryCraft));
			if (taken != null)
			{
				taken.m_customData.Remove(VikingItems.CarryKey);
				humanoid.GetInventory().Changed();
			}
			TestLog.Count("Torches taken from the chests", TestLog.ItemName(torch));
			return(true);
		}

		/// <summary>
		/// Taking a torch from the village's chests to carry, in place of crafting one (see FindTorchWork and
		/// FindNightTorchWork)
		/// </summary>
		private class TakeTorchJob : Job
		{
			private Container chest;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public TakeTorchJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Walks to the nearest chest holding a torch it can take up and takes it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has the torch, or no chest it can get to holds one</returns>
			public override bool Tick(float dt)
			{
				if (chest == null || !life.Usable(chest))
				{
					chest = life.FindTorchChest();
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
				if (life.TakeTorch(chest))
				{
					return(true);
				}
				// A chest it took nothing from - no room to carry it, say - is left alone for a while
				life.Avoid(chest.m_nview);
				chest = null;
				actAt = -1f;
				return(false);
			}
		}

		/// <summary>
		/// Crafting a new torch for itself (see FindTorchWork) - getting what it takes from the village's chests and
		/// wood, then crafting it at the station its recipe needs, or where it stands when it needs none - raising the
		/// viking's crafting skill the way a player's rises. At dusk and night (see FindNightTorchWork), and before
		/// leaving on a quest its torches won't last (see QuestLeaveJob), it takes only wood it carries or the chests
		/// hold, rather than going out to gather it
		/// </summary>
		private class TorchJob : Job
		{
			private readonly ArrowPlan plan;
			private readonly CraftingStation bench;
			private readonly bool night;
			private WoodRun run;
			private Container chest;
			private float actAt = -1f;
			private float craftUntil = -1f;

			/// <summary>
			/// For a torch crafted before leaving on a quest, how long the viking holds one out on it, in seconds, or -1
			/// </summary>
			private readonly float questBurn;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="torch">What the torch takes</param>
			/// <param name="dark">True for one crafted at dusk or night, from what it carries and the chests hold</param>
			/// <param name="quest">For one crafted before leaving on a quest, from what it carries and the chests hold,
			/// how long it holds one out on the quest in seconds (see QuestGame.TorchSeconds), or -1</param>
			public TorchJob(VillageLife owner, ArrowPlan torch, bool dark = false, float quest = -1f) : base(owner)
			{
				plan = torch;
				bench = torch.Station;
				night = dark;
				questBurn = quest;
			}

			/// <summary>
			/// Checks whether the viking still wants the torch - for a quest, while its torches won't last it, at dusk or
			/// night while they won't see it through the dark, and otherwise while it needs one
			/// </summary>
			/// <returns>True when it does</returns>
			private bool Wanted()
			{
				if (questBurn >= 0f)
				{
					return(life.QuestTorchShort(questBurn));
				}
				return(night ? life.TorchShort() : life.NeedsTorch());
			}

			/// <summary>
			/// Gets the ingredients and wood, goes to the station when there is one, works and crafts the torch
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's crafted, it no longer needs one, what it takes is gone, there's no wood left to get -
			/// carried or in the chests, in the dark or before a quest - or it can't get to the station</returns>
			public override bool Tick(float dt)
			{
				if (craftUntil >= 0f)
				{
					if (bench != null)
					{
						life.Face(bench.transform.position);
					}
					if (Time.time < craftUntil)
					{
						return(false);
					}
					craftUntil = -1f;
					life.SetCrafting(0);
					if (life.CarriedWood() >= plan.Wood && life.UseCraft(plan))
					{
						life.UseWood(plan.Wood);
						life.humanoid.GetInventory().AddItem(plan.Prefab, plan.Batch, 1, 0, 0L, "", false);
						Skills.SkillType skill = ((bench != null && bench.m_craftingSkill != Skills.SkillType.None) ? bench.m_craftingSkill : Skills.SkillType.Crafting);
						life.RaiseSkill(skill, 1f);
						if (bench != null)
						{
							VillageSignals.SendEffect(VillageSignals.CraftDoneEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
						}
					}
					return(true);
				}
				if (!Wanted())
				{
					return(true);
				}
				if (life.MissingCraft(plan, out string ingredient, out int needed))
				{
					return(Fetch(dt, ingredient, needed));
				}
				// In the dark, and before a quest, it only takes wood it carries or the chests hold
				if ((night || questBurn >= 0f) && life.CarriedWood() < plan.Wood && life.FindWoodChest() == null)
				{
					if (night)
					{
						life.nightTorchAgainAt = Time.time + NightTorchRetry;
					}
					return(true);
				}
				if (!life.HaveWood(plan.Wood, ref run, dt, out bool done))
				{
					return(done);
				}
				if (bench != null)
				{
					if (!life.GoToStation(dt, bench))
					{
						return(life.moveFailed);
					}
					life.Face(bench.transform.position);
					life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
					VillageSignals.SendEffect(VillageSignals.CraftEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
				}
				else
				{
					life.ai.StopMoving();
					VikingPoses.Interact(life.humanoid);
				}
				craftUntil = Time.time + CraftTime;
				return(false);
			}

			/// <summary>
			/// Walks to the nearest chest holding an ingredient it needs and takes it - giving up when no chest holds it
			/// any more, or it can't get to the chest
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
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Stops working and lets go of the wood it was after, carrying what it carries for crafting back to a chest
			/// </summary>
			public override void End()
			{
				life.SetCrafting(0);
				if (run != null)
				{
					run.Release();
				}
				life.ReturnCraft();
			}
		}
	}
}
