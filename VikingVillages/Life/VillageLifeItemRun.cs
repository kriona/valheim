using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Getting an item a viking works or fights with, taken from a chest or crafted (see ItemRun)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a viking getting an item does while the chest holding it is open for another viking or a player (see
		/// ItemRun.WaitForBusyChest) - waits by it, goes to a free chest holding one, or gives up on it
		/// </summary>
		internal enum BusyToolStep
		{
			Wait,
			Switch,
			GiveUp
		}

		/// <summary>
		/// How long a viking waits by a chest another viking or a player has open for the item it's after, in seconds, and
		/// how often it looks for a free chest holding one meanwhile
		/// </summary>
		internal const float ToolBusyWait = 20f;
		private const float ToolBusyLook = 2f;

		/// <summary>
		/// Works out what a viking does while the chest holding the item it's after is open for another - it goes to a
		/// free chest holding one when there is one, and otherwise waits by the chest until it has waited ToolBusyWait
		/// seconds
		/// </summary>
		/// <param name="freeChest">Whether a chest it may use that no one has open holds one</param>
		/// <param name="waited">How long it has waited by the chest, in seconds</param>
		/// <returns>What it does</returns>
		internal static BusyToolStep ToolChestBusyStep(bool freeChest, float waited)
		{
			if (freeChest)
			{
				return(BusyToolStep.Switch);
			}
			return((waited >= ToolBusyWait) ? BusyToolStep.GiveUp : BusyToolStep.Wait);
		}

		/// <summary>
		/// Counts the items in a chest a viking takes as a tool that no other viking at work is on its way to take (see
		/// ToolClaims) - those it wants that aren't carried for a chest, less the others' claims on the tool there
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">Which items it takes</param>
		/// <param name="prefab">The tool's prefab name the claims are made by, or null to count every one</param>
		/// <returns>How many</returns>
		private int UnclaimedTools(Container chest, System.Predicate<ItemDrop.ItemData> wanted, string prefab)
		{
			int held = ToolsIn(chest, wanted, out int _);
			if (held <= 0 || prefab == null || chest.m_nview == null || !chest.m_nview.IsValid())
			{
				return(held);
			}
			return(ToolClaims.Free(held, ToolClaims.ClaimedByOthers(chest.m_nview.GetZDO().m_uid, prefab, this, ClaimantAtWork, Time.time)));
		}

		/// <summary>
		/// Checks whether the viking a tool claim is for is still at work, so its claim holds (see ToolClaims)
		/// </summary>
		/// <param name="owner">The viking's life</param>
		/// <returns>True when it is</returns>
		private static bool ClaimantAtWork(object owner)
		{
			VillageLife other = owner as VillageLife;
			return(other != null && other.job != null && other.humanoid != null && !other.humanoid.IsDead());
		}

		/// <summary>
		/// Getting an item a viking works or fights with - taking it from a chest as its own, or else crafting it from
		/// the game's recipe: getting what it takes besides wood from the village's chests, gathering the wood, then
		/// working at the station with the player's crafting animation and the station's sounds, raising the viking's
		/// skill the way a player's rises. A plan for an upgrade (see PlanUpgrade) raises a piece it has a quality
		/// instead of crafting a new one. While another viking or a player has the chest open, it goes to a free chest
		/// holding one or waits by it (see WaitForBusyChest)
		/// </summary>
		private class ItemRun
		{
			private readonly VillageLife life;
			private readonly System.Predicate<ItemDrop.ItemData> takes;
			private readonly string prefab;
			private readonly bool mayCraft;
			private Container source;
			private ArrowPlan craft;
			private WoodRun run;
			private Container chest;
			private float actAt = -1f;
			private float craftUntil = -1f;

			/// <summary>
			/// Whether it found the chest it's after open for another viking or a player (see WaitForBusyChest), when it
			/// started waiting by it, in Time.time seconds, or -1 while it isn't, and when it next looks for a free chest
			/// holding the item
			/// </summary>
			private bool busyFound;
			private float busySince = -1f;
			private float nextFreeLook;

			/// <summary>
			/// The chest the viking set out to take the item from, or null when it crafts it from the start, why it came
			/// away from that chest without the item, for the log, or null when it didn't, and that in short, for the
			/// totals, like "took nothing from its chest"
			/// </summary>
			public readonly Container Tried;
			public string Missed;
			public string MissedKind;

			/// <summary>
			/// When the viking picked the chest it's after, in Time.time seconds, where it stood then, and how many of the
			/// item the chest held that weren't carried for a chest, for the log when it takes nothing from it
			/// </summary>
			private float pickedAt;
			private Vector3 pickedFrom;
			private int heldAtPick;

			/// <summary>
			/// Starts getting the item, with the station it's crafted at already claimed when it's crafted
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="fromChest">The chest it takes the item from, or null to craft it</param>
			/// <param name="wanted">Which items in the chest it takes</param>
			/// <param name="craftPrefab">The prefab it crafts when the chest has none</param>
			/// <param name="recipe">What it takes to craft, or null when it's taken from the chest</param>
			/// <param name="craftsWhenMissed">False to never craft the item when it comes away from the chest without it</param>
			public ItemRun(VillageLife owner, Container fromChest, System.Predicate<ItemDrop.ItemData> wanted, string craftPrefab, ArrowPlan recipe, bool craftsWhenMissed = true)
			{
				life = owner;
				source = fromChest;
				Tried = fromChest;
				takes = wanted;
				prefab = craftPrefab;
				craft = recipe;
				mayCraft = craftsWhenMissed;
				NotePick();
			}

			/// <summary>
			/// Notes when and where the viking picked the chest it's after, and how many of the item it held then, and
			/// claims one of the item there (see ToolClaims)
			/// </summary>
			private void NotePick()
			{
				pickedAt = Time.time;
				pickedFrom = life.transform.position;
				heldAtPick = ((source != null && (TestLog.On || Player.m_debugMode)) ? ToolsIn(source, takes, out int _) : 0);
				if (source != null && prefab != null && source.m_nview != null && source.m_nview.IsValid())
				{
					ToolClaims.Set(this, life, source.m_nview.GetZDO().m_uid, prefab, Time.time);
				}
			}

			/// <summary>
			/// Takes the item from the chest, or from another while another viking or a player has it open (see
			/// WaitForBusyChest), or else crafts it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="got">Set to the item once it has it, or null</param>
			/// <returns>True once it has it, or can't get it</returns>
			public bool Tick(float dt, out ItemDrop.ItemData got)
			{
				got = null;
				if (source != null)
				{
					if (!life.Usable(source))
					{
						if (life.BusyForOther(source))
						{
							return(WaitForBusyChest(dt));
						}
						FromChestFailed(false, (TestLog.On || Player.m_debugMode) ? life.UnusableWhy(source) : null, "its chest not free to use");
						return(craft == null);
					}
					EndBusyWait("the chest was free");
					if (!Reach(dt, source))
					{
						return(false);
					}
					bool logging = (TestLog.On || Player.m_debugMode);
					int beforeOpen = (logging ? ToolsIn(source, takes, out int _) : 0);
					got = life.TakeTool(source, takes);
					if (got == null)
					{
						FromChestFailed(true, (logging ? LogTookNothing(beforeOpen) : "it took nothing from it"), "took nothing from its chest");
						return(craft == null);
					}
					source = null;
					ToolClaims.Release(this);
					return(true);
				}
				if (craft == null)
				{
					return(true);
				}
				return(Craft(dt, out got));
			}

			/// <summary>
			/// Gives up on the chest - leaving it alone for a while when it couldn't be used - and crafts the item instead
			/// when the village has what it takes, unless the run never crafts it
			/// </summary>
			/// <param name="avoid">True to leave the chest alone for a while</param>
			/// <param name="why">Why it came away without the item, for the log (see Missed), or null</param>
			/// <param name="kind">Why in short, for the totals (see MissedKind)</param>
			private void FromChestFailed(bool avoid, string why, string kind)
			{
				Missed = why;
				MissedKind = kind;
				if (avoid && source != null)
				{
					life.Avoid(source.m_nview);
				}
				source = null;
				ToolClaims.Release(this);
				craft = (mayCraft ? life.PlanCraft(prefab, out string _) : null);
				if (craft != null && craft.Station != null && !life.ClaimObject(craft.Station.GetComponent<ZNetView>()))
				{
					craft = null;
				}
			}

			/// <summary>
			/// Writes to the log that the viking reached the chest it's after and took nothing from it - why (see
			/// DescribeToolMiss), and when and where it picked the chest
			/// </summary>
			/// <param name="beforeOpen">How many of the item the chest held just before the viking opened it, not carried
			/// for a chest</param>
			/// <returns>Why, in short, for Missed</returns>
			private string LogTookNothing(int beforeOpen)
			{
				string why = life.DescribeToolMiss(source, takes, heldAtPick, beforeOpen, out ToolMiss miss);
				string picked = "picked " + (Time.time - pickedAt).ToString("F0") + "s ago from " + Coords.Of(pickedFrom, "F1") + ", " + Utils.DistanceXZ(pickedFrom, source.transform.position).ToString("F1") + "m from it";
				Plugin.Log.LogInfo("Tool chest: " + TestLog.Name(life.humanoid, "F1") + " (" + life.LogJobName() + ") took no " + prefab + " from " + Utils.GetPrefabName(source.gameObject) + " at " + Coords.Of(source.transform.position, "F1") + ", " + picked + " - " + why);
				return("it took nothing from it - " + ToolMissName(miss));
			}

			/// <summary>
			/// Goes on for the item while another viking or a player has the chest holding it open - going to a free chest
			/// holding one when it finds one, looking every ToolBusyLook seconds, and otherwise walking up to the chest and
			/// waiting by it for up to ToolBusyWait seconds, after which it gives up on it (see ToolChestBusyStep)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it gives up on the chest with nothing to craft instead (see Tick)</returns>
			private bool WaitForBusyChest(float dt)
			{
				Container free = null;
				if (Time.time >= nextFreeLook)
				{
					nextFreeLook = Time.time + ToolBusyLook;
					free = life.FreeChestWith(takes, prefab);
				}
				BusyToolStep step = ToolChestBusyStep(free != null, ((busySince >= 0f) ? Time.time - busySince : 0f));
				if (step == BusyToolStep.Switch)
				{
					busyFound = true;
					EndBusyWait("went to another chest holding one");
					source = free;
					NotePick();
					actAt = -1f;
					return(false);
				}
				if (step == BusyToolStep.GiveUp)
				{
					string holder = ((TestLog.On || Player.m_debugMode) ? " - " + life.ChestHolder(source, out string _) : "");
					EndBusyWait("gave up after " + ToolBusyWait.ToString("F0") + "s");
					FromChestFailed(false, "it waited " + ToolBusyWait.ToString("F0") + "s by it while another had it open" + holder, "its chest open for another");
					return(craft == null);
				}
				busyFound = true;
				actAt = -1f;
				if (!life.AtChest(source))
				{
					life.GoToChest(dt, source);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						EndBusyWait("couldn't get to it");
						FromChestFailed(true, "it couldn't get to it", "couldn't get to its chest");
						return(craft == null);
					}
					return(false);
				}
				if (busySince < 0f)
				{
					busySince = Time.time;
					if (TestLog.On || Player.m_debugMode)
					{
						LogBusyChest();
					}
				}
				life.ai.StopMoving();
				life.Face(source.transform.position);
				return(false);
			}

			/// <summary>
			/// Writes to the log that the viking waits by the chest holding the item it's after while another has it open,
			/// counting who had it open
			/// </summary>
			private void LogBusyChest()
			{
				string itemName = prefab;
				foreach (ItemDrop.ItemData stored in source.GetInventory().GetAllItems())
				{
					if (!VikingItems.IsCarried(stored) && takes(stored))
					{
						itemName = TestLog.ItemName(stored);
						break;
					}
				}
				string holder = life.ChestHolder(source, out string holderKind);
				TestLog.Count("Busy chests written to the log, by who had them open", holderKind);
				Plugin.Log.LogInfo("Busy chest: " + TestLog.Name(life.humanoid, "F1") + " (" + ((life.job != null) ? life.job.Describe() : "no job") + ") waits by " + Utils.GetPrefabName(source.gameObject) + " at " + Coords.Of(source.transform.position, "F1") + ", " + holder + ", for the " + (itemName ?? "item") + " it takes from it - no free chest it may use holds one");
			}

			/// <summary>
			/// Stops going on for the item at a chest another viking or a player has open, counting how it ended when it
			/// found one open
			/// </summary>
			/// <param name="how">How it ended, for the totals</param>
			private void EndBusyWait(string how)
			{
				if (busyFound)
				{
					TestLog.Count("Tool chests found open for another, by how the wait ended", how);
				}
				busyFound = false;
				busySince = -1f;
			}

			/// <summary>
			/// Crafts the item - getting what it takes besides wood from the village's chests and its wood, then working
			/// at the station - as many as its recipe makes
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="got">Set to the item once it's crafted, or null</param>
			/// <returns>True once it's crafted, or what it takes is gone, there's no wood left to get, or it can't get to
			/// the station</returns>
			private bool Craft(float dt, out ItemDrop.ItemData got)
			{
				got = null;
				CraftingStation bench = craft.Station;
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
					// A piece to upgrade that's gone, or was upgraded meanwhile, takes nothing
					if (craft.Upgrade != null && !life.CanStillUpgrade(craft))
					{
						return(true);
					}
					if (life.CarriedWood() < craft.Wood || !life.UseCraft(craft))
					{
						return(true);
					}
					life.UseWood(craft.Wood);
					// A recipe that makes several, like nails, gives them all, the way it does a player
					got = ((craft.Upgrade != null) ? life.UpgradeGear(craft) : life.humanoid.GetInventory().AddItem(craft.Prefab, Mathf.Max(1, craft.Batch), 1, 0, 0L, "", false));
					if (got != null && craft.Upgrade == null)
					{
						TestLog.Count("Crafted", TestLog.ItemName(got));
					}
					life.RaiseSkill(((bench != null && bench.m_craftingSkill != Skills.SkillType.None) ? bench.m_craftingSkill : Skills.SkillType.Crafting), 1f);
					if (bench != null)
					{
						VillageSignals.SendEffect(VillageSignals.CraftDoneEffect, bench.GetComponent<ZNetView>().GetZDO().m_uid);
					}
					return(true);
				}
				if (life.MissingCraft(craft, out string ingredient, out int needed))
				{
					return(Fetch(dt, ingredient, needed));
				}
				if (!life.HaveWood(craft.Wood, ref run, dt, out bool done))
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
			/// Walks to the nearest chest holding an ingredient the item takes and takes it - giving up when no chest
			/// holds it any more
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
				if (!Reach(dt, chest))
				{
					return(false);
				}
				// A chest it took nothing from - no room to carry it, say - is left alone for a while
				if (life.TakeCraft(chest, ingredient, needed) <= 0)
				{
					life.Avoid(chest.m_nview);
				}
				chest = null;
				return(false);
			}

			/// <summary>
			/// Walks to the spot to stand at to use a chest (see GoToChest) and reaches into it, the way a player opens one
			/// - leaving a chest it can't get to alone for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="target">The chest</param>
			/// <returns>True once it has reached into it</returns>
			private bool Reach(float dt, Container target)
			{
				if (!life.AtChest(target))
				{
					life.GoToChest(dt, target);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						if (target == source)
						{
							FromChestFailed(true, "it couldn't get to it", "couldn't get to its chest");
						}
						else
						{
							life.Avoid(target.m_nview);
							chest = null;
						}
					}
					actAt = -1f;
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(target.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(target);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				return(true);
			}

			/// <summary>
			/// Checks whether the wood the viking is after lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public bool Outing()
			{
				return(run != null && run.Outing());
			}

			/// <summary>
			/// Renews the viking's claim on the station it crafts at, and on the item in the chest it's on its way to
			/// </summary>
			public void Renew()
			{
				if (craft != null && craft.Station != null)
				{
					life.ClaimObject(craft.Station.GetComponent<ZNetView>());
				}
				ToolClaims.Renew(this, Time.time);
			}

			/// <summary>
			/// Stops working at the station and lets go of it, the item in the chest it was on its way to and the wood it
			/// was after, carrying what it carries for crafting back to a chest
			/// </summary>
			public void Release()
			{
				ToolClaims.Release(this);
				EndBusyWait("the job ended");
				life.SetCrafting(0);
				if (run != null)
				{
					run.Release();
				}
				if (craft != null && craft.Station != null)
				{
					life.ReleaseObject(craft.Station.GetComponent<ZNetView>());
				}
				life.ReturnCraft();
			}
		}
	}
}
