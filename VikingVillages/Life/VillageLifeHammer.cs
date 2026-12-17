using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The viking's own hammer, which every piece it builds, repairs or takes down takes (see VikingHammers) - worn down
	/// by each piece the way a player's is, and got again when it has none that works (see HammerJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between a viking's looks at getting a hammer, when it has none that works
		/// </summary>
		private const float HammerCheckInterval = 20f;

		/// <summary>
		/// When the viking next looks at getting a hammer, in Time.time seconds
		/// </summary>
		private float nextHammerCheck;

		/// <summary>
		/// Checks whether a tool works - one that doesn't wear, or isn't broken
		/// </summary>
		/// <param name="item">The tool</param>
		/// <returns>True when it does</returns>
		internal static bool Works(ItemDrop.ItemData item)
		{
			return(!item.m_shared.m_useDurability || item.m_durability > 0f);
		}

		/// <summary>
		/// Finds the viking's own hammer - not one it carries for a chest or holds for show - one that works first
		/// </summary>
		/// <returns>The hammer, or null when it has none</returns>
		private ItemDrop.ItemData OwnHammer()
		{
			if (humanoid == null)
			{
				return(null);
			}
			ItemDrop.ItemData best = null;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (!VikingHammers.IsHammer(item) || VikingItems.IsCarried(item) || VikingItems.IsProp(item))
				{
					continue;
				}
				if (best == null || (!Works(best) && Works(item)))
				{
					best = item;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether the viking has a hammer of its own that works, which it needs to build, repair or take down
		/// anything
		/// </summary>
		/// <returns>True when it has</returns>
		private bool HasHammer()
		{
			ItemDrop.ItemData own = OwnHammer();
			return(own != null && Works(own));
		}

		/// <summary>
		/// Wears down the viking's hammer for a piece it built, repaired or took down, the way Player.Repair wears a
		/// player's
		/// </summary>
		private void WearHammer()
		{
			ItemDrop.ItemData hammer = OwnHammer();
			if (hammer != null && hammer.m_shared.m_useDurability)
			{
				hammer.m_durability = Mathf.Max(0f, hammer.m_durability - hammer.m_shared.m_useDurabilityDrain * Game.m_durabilityRate);
			}
		}

		/// <summary>
		/// Finds the job that gets the viking a hammer that works, when it has none - repairing a broken one of its own at
		/// the workbench or forge that repairs it (see FindRepairStation), or else taking one from the nearest chest that
		/// holds one, or else crafting one, gathering what the village is short of for it (see GatherFor)
		/// </summary>
		/// <returns>The job, or null when it has a hammer that works, or can't get one for now</returns>
		private Job FindHammerWork()
		{
			if (Time.time < nextHammerCheck || HasHammer())
			{
				return(null);
			}
			nextHammerCheck = Time.time + HammerCheckInterval;
			ItemDrop.ItemData broken = OwnHammer();
			CraftingStation bench = ((broken != null) ? FindRepairStation(broken) : null);
			if (bench != null)
			{
				return(ClaimObject(bench.GetComponent<ZNetView>()) ? new GearJob(this, bench) : null);
			}
			Container chest = Nearest(UsableChests().FindAll((Container candidate) => !Avoided(candidate.m_nview.GetZDO().m_uid) && candidate.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => VikingHammers.IsHammer(item) && Works(item) && !VikingItems.IsCarried(item))));
			if (chest != null)
			{
				return(new HammerJob(this, chest, null, "Taking a hammer from a chest"));
			}
			ArrowPlan plan = PlanCraft(HammerPrefab, out string missing);
			if (plan == null)
			{
				return(GatherFor(missing));
			}
			bool woodLeft = (Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
			if (!woodLeft || (plan.Station != null && !ClaimObject(plan.Station.GetComponent<ZNetView>())))
			{
				return(null);
			}
			return(new HammerJob(this, null, plan, "Crafting a hammer"));
		}

		/// <summary>
		/// Carries the viking's broken hammers to put away in a chest, once it has one that works
		/// </summary>
		private void PutBrokenHammersAway()
		{
			if (!HasHammer())
			{
				return;
			}
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (VikingHammers.IsHammer(item) && !Works(item) && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item))
				{
					item.m_customData[VikingItems.CarryKey] = CarryLoot;
				}
			}
			humanoid.GetInventory().Changed();
		}

		/// <summary>
		/// Getting a hammer by day for a viking with none that works - taking one from a chest, or crafting one when the
		/// chest has none left (see ItemRun) - then carrying any broken one it has to put away
		/// </summary>
		private class HammerJob : Job
		{
			private readonly ItemRun run;
			private readonly string label;
			private float nextRenew;

			/// <summary>
			/// Makes the job, with the station the hammer is crafted at already claimed when it's crafted
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="chest">The chest it takes the hammer from, or null to craft one</param>
			/// <param name="plan">What a hammer takes to craft, or null when it's taken from the chest</param>
			/// <param name="name">What the job shows as in the debug hover text</param>
			public HammerJob(VillageLife owner, Container chest, ArrowPlan plan, string name) : base(owner)
			{
				run = new ItemRun(owner, chest, (ItemDrop.ItemData item) => VikingHammers.IsHammer(item) && Works(item), HammerPrefab, plan);
				label = name;
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return(label);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(run.Outing());
			}

			/// <summary>
			/// Takes or crafts the hammer
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has the hammer or can't get one, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					run.Renew();
				}
				if (!run.Tick(dt, out ItemDrop.ItemData hammer))
				{
					return(false);
				}
				TestLog.Count("Hammers got", ((hammer == null) ? "none" : ((run.Tried != null && run.Missed == null) ? "from a chest" : "crafted")));
				life.PutBrokenHammersAway();
				return(true);
			}

			/// <summary>
			/// Lets go of the station and the wood it was after, and carries what it carries for crafting back to a chest
			/// </summary>
			public override void End()
			{
				run.Release();
			}
		}
	}
}
