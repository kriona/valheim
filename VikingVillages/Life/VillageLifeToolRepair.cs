using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Repairing a tool partway through a job, at the nearest of the village's stations that can repair it (see ToolRepair)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// A viking repairing the tool it works with at the nearest of the village's stations that can repair it (see
		/// FindRepairStation) - the way a player does: claiming the station, walking to it and working at it with
		/// the player's crafting animation for GearRepairTime, then bringing the tool back to its full durability and
		/// raising its Crafting skill by how worn it was
		/// </summary>
		private class ToolRepair
		{
			private readonly VillageLife life;
			private CraftingStation bench;
			private float until = -1f;

			/// <summary>
			/// For the log, why it last gave up on the repair - in short for the totals, and in full
			/// </summary>
			public string GaveUpKey { get; private set; }
			public string GaveUpWhy { get; private set; }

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
			/// <param name="gaveUp">Set to true when there's no station that can repair it, another viking holds it, or it
			/// can't get there - noting why (see GaveUpWhy), naming the stations seen and the level the tool needs when
			/// there's none (see RepairMissWhy)</param>
			/// <returns>True once it's repaired</returns>
			public bool Tick(float dt, ItemDrop.ItemData tool, out bool gaveUp)
			{
				gaveUp = false;
				if (bench == null)
				{
					bench = life.FindRepairStation(tool);
					if (bench == null)
					{
						GaveUp("no station", (TestLog.On || Player.m_debugMode) ? life.RepairMissWhy(tool) : "no station it can use repairs it");
						gaveUp = true;
						return(false);
					}
					if (!life.ClaimObject(bench.GetComponent<ZNetView>()))
					{
						GaveUp("station held", "another viking holds the " + StationName() + " that repairs it");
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
					life.LogGearRepaired(tool, bench);
					tool.m_durability = max;
					VillageSignals.SendEffect(VillageSignals.GearRepairEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
					life.ReleaseObject(bench.GetComponent<ZNetView>());
					bench = null;
					return(true);
				}
				if (!life.GoToStation(dt, bench))
				{
					gaveUp = life.moveFailed;
					if (gaveUp)
					{
						GaveUp("walk failed", "it couldn't get to the " + StationName() + " that repairs it");
					}
					return(false);
				}
				life.Face(bench.transform.position);
				life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
				until = Time.time + GearRepairTime;
				return(false);
			}

			/// <summary>
			/// Keeps the station claimed while it's working toward the repair
			/// </summary>
			public void Renew()
			{
				if (bench != null)
				{
					life.ClaimObject(bench.GetComponent<ZNetView>());
				}
			}

			/// <summary>
			/// Stops working at the station and lets go of it, when it had claimed it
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

			/// <summary>
			/// Notes why it gave up on the repair (see GaveUpWhy)
			/// </summary>
			/// <param name="key">The short form, for the totals</param>
			/// <param name="why">Why, in full</param>
			private void GaveUp(string key, string why)
			{
				GaveUpKey = key;
				GaveUpWhy = why;
			}

			/// <summary>
			/// Names the station it's after, for the log
			/// </summary>
			/// <returns>Its prefab name and where it stands</returns>
			private string StationName()
			{
				return(Utils.GetPrefabName(bench.gameObject) + " at " + Coords.Of(bench.transform.position, "F1"));
			}
		}
	}
}
