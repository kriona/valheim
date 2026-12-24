using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Repairing a tool partway through a job, at one of the village's stations that can repair it (see ToolRepair)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking repairing a tool does while another viking holds the station it picked (see
		/// ToolRepair.WaitForHeldStation) - claims it once it's free, goes to a free station that repairs the tool, waits
		/// by it, or gives up on the repair
		/// </summary>
		internal enum HeldStationStep
		{
			Claim,
			Switch,
			Wait,
			GiveUp
		}

		/// <summary>
		/// Works out what a viking repairing a tool does while another viking holds the station it picked - it claims the
		/// station once it's free, else goes to a free station that repairs the tool when there is one, and otherwise waits
		/// by it until it has waited ToolBusyWait seconds
		/// </summary>
		/// <param name="free">Whether the station it picked is free now</param>
		/// <param name="otherFree">Whether another station that repairs the tool is free</param>
		/// <param name="waited">How long it has waited by the station, in seconds</param>
		/// <returns>What it does</returns>
		internal static HeldStationStep RepairStationStep(bool free, bool otherFree, float waited)
		{
			if (free)
			{
				return(HeldStationStep.Claim);
			}
			if (otherFree)
			{
				return(HeldStationStep.Switch);
			}
			return((waited >= ToolBusyWait) ? HeldStationStep.GiveUp : HeldStationStep.Wait);
		}

		/// <summary>
		/// A viking repairing the tool it works with at the village's station it repairs it at (see
		/// FindRepairStation), a free one first - the way a player does: claiming the station, walking to it and working
		/// at it with the player's crafting animation for GearRepairTime, then bringing the tool back to its full
		/// durability and raising its Crafting skill by how worn it was. While another viking holds every station that
		/// repairs it, it waits by the nearest for it to come free (see WaitForHeldStation)
		/// </summary>
		private class ToolRepair
		{
			private readonly VillageLife life;
			private CraftingStation bench;
			private float until = -1f;

			/// <summary>
			/// Whether it holds the claim on the station it picked, when it started waiting by that station while another
			/// viking held it, in Time.time seconds, or -1 while it isn't, and when it next looks for a free station
			/// </summary>
			private bool claimed;
			private float heldSince = -1f;
			private float nextFreeLook;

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
			/// <param name="gaveUp">Set to true when there's no station that can repair it, another viking held it for as
			/// long as it waits (see WaitForHeldStation), or it can't get there - noting why (see GaveUpWhy), naming the
			/// stations seen and the level the tool needs when there's none (see RepairMissWhy)</param>
			/// <returns>True once it's repaired</returns>
			public bool Tick(float dt, ItemDrop.ItemData tool, out bool gaveUp)
			{
				gaveUp = false;
				if (bench == null)
				{
					bench = (life.FindRepairStation(tool, true) ?? life.FindRepairStation(tool));
					if (bench == null)
					{
						GaveUp("no station", (TestLog.On || Player.m_debugMode) ? life.RepairMissWhy(tool) : "no station it can use repairs it");
						gaveUp = true;
						return(false);
					}
					claimed = life.ClaimObject(bench.GetComponent<ZNetView>());
				}
				if (!claimed)
				{
					return(WaitForHeldStation(dt, tool, out gaveUp));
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
					claimed = false;
					return(true);
				}
				if (!life.GoToStation(dt, bench))
				{
					gaveUp = life.moveFailed;
					if (gaveUp)
					{
						WalkFailed();
						Release();
					}
					return(false);
				}
				life.Face(bench.transform.position);
				life.SetCrafting(Mathf.Max(1, bench.m_useAnimation));
				until = Time.time + GearRepairTime;
				return(false);
			}

			/// <summary>
			/// Goes on with the repair while another viking holds the station it picked - claiming it once it's free, going
			/// to a free station that repairs the tool when it finds one, looking every ToolBusyLook seconds, and otherwise
			/// walking up to the station and waiting by it for up to ToolBusyWait seconds, after which it gives up on the
			/// repair (see RepairStationStep)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="tool">The tool</param>
			/// <param name="gaveUp">Set to true when it gives up on the repair, or can't get to the station</param>
			/// <returns>False, as the tool isn't repaired yet</returns>
			private bool WaitForHeldStation(float dt, ItemDrop.ItemData tool, out bool gaveUp)
			{
				gaveUp = false;
				ZNetView view = bench.GetComponent<ZNetView>();
				bool free = life.IsFree(view);
				CraftingStation other = null;
				if (!free && Time.time >= nextFreeLook)
				{
					nextFreeLook = Time.time + ToolBusyLook;
					other = life.FindRepairStation(tool, true);
				}
				HeldStationStep step = RepairStationStep(free, other != null && other != bench, ((heldSince >= 0f) ? Time.time - heldSince : 0f));
				if (step == HeldStationStep.Claim)
				{
					claimed = life.ClaimObject(view);
					if (claimed)
					{
						EndHeldWait("it came free");
					}
					return(false);
				}
				if (step == HeldStationStep.Switch)
				{
					EndHeldWait("went to another station");
					bench = other;
					claimed = life.ClaimObject(other.GetComponent<ZNetView>());
					return(false);
				}
				if (step == HeldStationStep.GiveUp)
				{
					string holder = ((TestLog.On || Player.m_debugMode) ? " - " + HolderName() : "");
					GaveUp("station held", "another viking held the " + StationName() + " that repairs it for the " + ToolBusyWait.ToString("F0") + "s it waited by it" + holder);
					EndHeldWait("gave up after " + ToolBusyWait.ToString("F0") + "s");
					bench = null;
					gaveUp = true;
					return(false);
				}
				if (!life.GoToStation(dt, bench))
				{
					gaveUp = life.moveFailed;
					if (gaveUp)
					{
						WalkFailed();
						EndHeldWait("couldn't get to it");
						bench = null;
					}
					return(false);
				}
				if (heldSince < 0f)
				{
					heldSince = Time.time;
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Busy station: " + TestLog.Name(life.humanoid, "F1") + " (" + life.LogJobName() + ") waits by the " + StationName() + ", held by " + HolderName() + ", to repair its " + Localization.instance.Localize(tool.m_shared.m_name) + " at " + Mathf.RoundToInt(tool.m_durability / Mathf.Max(1f, tool.GetMaxDurability()) * 100f) + "% - no free station repairs it");
					}
				}
				life.ai.StopMoving();
				life.Face(bench.transform.position);
				return(false);
			}

			/// <summary>
			/// Stops waiting by a station another viking held, counting how the wait ended when it had started
			/// </summary>
			/// <param name="how">How it ended, for the totals</param>
			private void EndHeldWait(string how)
			{
				if (heldSince >= 0f)
				{
					TestLog.Count("Repair stations waited by while another held them, by how the wait ended", how);
				}
				heldSince = -1f;
			}

			/// <summary>
			/// Names the viking holding the station it picked, for the log
			/// </summary>
			/// <returns>Its name, or what's known of the claim when the viking isn't found</returns>
			private string HolderName()
			{
				ZDOID holder = bench.GetComponent<ZNetView>().GetZDO().GetZDOID(ClaimKey);
				ZDO zdo = ((holder != ZDOID.None && ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(holder) : null);
				return((zdo != null) ? TestLog.Name(zdo) : "a viking no longer in the world");
			}

			/// <summary>
			/// Keeps the station claimed while it's working toward the repair
			/// </summary>
			public void Renew()
			{
				if (bench != null && claimed)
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
				EndHeldWait("the job ended");
				if (bench != null)
				{
					if (claimed)
					{
						life.ReleaseObject(bench.GetComponent<ZNetView>());
					}
					bench = null;
					claimed = false;
				}
			}

			/// <summary>
			/// Notes that it gave up on the repair because its walk to the station failed, or was refused for lying outside
			/// where the viking's profession keeps it (see CityRefuses). It leaves the station alone for a while (see
			/// GoToStation), so its next try picks another that repairs the tool
			/// </summary>
			private void WalkFailed()
			{
				if (life.cityRefused)
				{
					GaveUp("walk refused", "the " + StationName() + " that repairs it is outside where its profession keeps it");
					return;
				}
				GaveUp("walk failed", "it couldn't get to the " + StationName() + " that repairs it");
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
