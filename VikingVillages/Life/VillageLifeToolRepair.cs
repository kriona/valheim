using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Repairing a tool partway through a job, at the village's workbench (see ToolRepair)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A viking repairing the tool it works with at the village's workbench, the way a player does - claiming the
		/// workbench, walking to it and working at it with the player's crafting animation for GearRepairTime, then
		/// bringing the tool back to its full durability and raising its Crafting skill by how worn it was
		/// </summary>
		private class ToolRepair
		{
			private readonly VillageLife life;
			private CraftingStation bench;
			private float until = -1f;

			/// <summary>
			/// Makes the repair
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public ToolRepair(VillageLife owner)
			{
				life = owner;
			}

			/// <summary>
			/// Works toward repairing the tool
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="tool">The tool</param>
			/// <param name="gaveUp">Set to true when there's no workbench that can repair it, or it can't get there</param>
			/// <returns>True once it's repaired</returns>
			public bool Tick(float dt, ItemDrop.ItemData tool, out bool gaveUp)
			{
				gaveUp = false;
				if (bench == null)
				{
					bench = life.FindStation(WorkbenchHash);
					if (bench == null || !CanRepairAt(tool, bench) || !life.ClaimObject(bench.GetComponent<ZNetView>()))
					{
						bench = null;
						gaveUp = true;
						return(false);
					}
				}
				if (until >= 0f)
				{
					life.Face(bench.transform.position);
					if (Time.time < until)
					{
						return(false);
					}
					until = -1f;
					life.SetCrafting(0);
					float max = tool.GetMaxDurability();
					life.RaiseSkill(Skills.SkillType.Crafting, ((max > 0f) ? 1f - tool.m_durability / max : 0f));
					tool.m_durability = max;
					VillageSignals.SendEffect(VillageSignals.GearRepairEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
					life.ReleaseObject(bench.GetComponent<ZNetView>());
					bench = null;
					return(true);
				}
				if (Utils.DistanceXZ(bench.transform.position, life.transform.position) > CraftReach)
				{
					life.Go(dt, bench.transform.position, CraftReach, false);
					gaveUp = life.moveFailed;
					return(false);
				}
				life.Face(bench.transform.position);
				life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
				until = Time.time + GearRepairTime;
				return(false);
			}

			/// <summary>
			/// Keeps the workbench claimed while it's working toward the repair
			/// </summary>
			public void Renew()
			{
				if (bench != null)
				{
					life.ClaimObject(bench.GetComponent<ZNetView>());
				}
			}

			/// <summary>
			/// Stops working at the workbench and lets go of it, when it had claimed it
			/// </summary>
			public void Release()
			{
				if (until >= 0f)
				{
					until = -1f;
					life.SetCrafting(0);
				}
				if (bench != null)
				{
					life.ReleaseObject(bench.GetComponent<ZNetView>());
					bench = null;
				}
			}
		}
	}
}
