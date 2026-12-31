using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Picking the wisps drawn to a Mistlands village's wisp fountain at night (see WispJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// On a PC viking, until when in ZNet time ticks it's picking wisps, so only one viking does at once (see
		/// VikingsPerJob)
		/// </summary>
		internal static readonly int WispKey = "kriona.VikingVillages.vikingPickingWisps".GetStableHashCode();

		/// <summary>
		/// How often the watch looks for wisps to pick, how long it leaves them alone after a trip to the fountain, so it
		/// spends most of the night on its rounds, and how long it waits at the fountain for one to fly within reach, in
		/// seconds
		/// </summary>
		private const float WispCheck = 5f;
		private const float WispRest = 120f;
		private const float WispWait = 10f;

		/// <summary>
		/// How near the fountain's top a wisp has to be to count as drawn to it, circling it rather than still flying in,
		/// and how near the fountain a viking walks to pick it, in meters
		/// </summary>
		private const float WispNear = 4f;
		private const float FountainReach = 2.5f;

		/// <summary>
		/// When the viking next looks for wisps to pick, in Time.time seconds
		/// </summary>
		private float wispsAgainAt;

		/// <summary>
		/// Finds the watch's work picking wisps at the village's fountain (see WispsToPick)
		/// </summary>
		/// <returns>The job, or null when there's none</returns>
		private Job FindWispWork()
		{
			return(WispsToPick(out WispSpawner fountain) ? new WispJob(this, fountain) : null);
		}

		/// <summary>
		/// Checks whether the viking has wisps to pick at a wisp fountain of its Mistlands village - at night, while it
		/// keeps watch, isn't wounded or freezing and has no relief to wake, with no raid on, no other viking picking them,
		/// and room for more in the chests (see MayPickWisp)
		/// </summary>
		/// <param name="fountain">Set to the fountain, or null</param>
		/// <returns>True when it has</returns>
		private bool WispsToPick(out WispSpawner fountain)
		{
			fountain = null;
			if (village == null || Time.time < wispsAgainAt || !VillageWisps.GetsWisps(VillageCooking.GameBiomeAt(village.Farm)) || !OnWispWatch() || OtherDoing(WispKey))
			{
				return(false);
			}
			foreach (WispSpawner standing in VillageWisps.Fountains(village))
			{
				Pickable wisp = WispAt(standing);
				if (wisp != null && MayPickWisp(wisp))
				{
					fountain = standing;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether the viking is free to pick wisps - keeping watch at night, neither wounded nor freezing, with no
		/// raid on the village and no relief to wake
		/// </summary>
		/// <returns>True when it is</returns>
		private bool OnWispWatch()
		{
			return(IsNight() && IsWatch() && !Wounded() && !VikingWeather.FreezingFor(humanoid) && !VillageRaids.On(village) && VillageWatch.ReliefFor(village, nview.GetZDO().m_uid) == ZDOID.None);
		}

		/// <summary>
		/// Finds the wisp nearest the viking among those circling a fountain (see WispNear) that can be picked and no other
		/// viking is after
		/// </summary>
		/// <param name="fountain">The fountain</param>
		/// <returns>The wisp, or null when there's none</returns>
		private Pickable WispAt(WispSpawner fountain)
		{
			Pickable nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (LuredWisp lured in LuredWisp.m_wisps)
			{
				Pickable wisp = ((lured != null) ? lured.GetComponent<Pickable>() : null);
				if (!PickableWisp(wisp) || Vector3.Distance(wisp.transform.position, fountain.m_spawnPoint.position) > WispNear || HeldByOther(wisp.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				float distance = Vector3.Distance(wisp.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = wisp;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether a pickable is a wisp that's still there to pick
		/// </summary>
		/// <param name="wisp">The pickable, or null</param>
		/// <returns>True when it is</returns>
		private static bool PickableWisp(Pickable wisp)
		{
			return(wisp != null && wisp.m_nview != null && wisp.m_nview.IsValid() && wisp.m_itemPrefab != null && wisp.m_itemPrefab.name == VillageWisps.WispItem && wisp.CanBePicked());
		}

		/// <summary>
		/// Checks whether the viking may pick a wisp - when it can carry what it gives, and that keeps the village within
		/// the stacks of wisps its chests keep and have room for, counting what its vikings carry (see
		/// VillageWisps.LeftToPick)
		/// </summary>
		/// <param name="wisp">The wisp</param>
		/// <returns>True when it may</returns>
		private bool MayPickWisp(Pickable wisp)
		{
			ItemDrop.ItemData item = ForageItem(wisp);
			if (item == null)
			{
				return(false);
			}
			int amount = ForageAmount(wisp);
			if (CarryRoom(item, CarryLoot) < amount)
			{
				return(false);
			}
			int held = 0;
			foreach (Container chest in VillageChests(village))
			{
				held += CityChests.Held(chest, VillageWisps.WispItem);
			}
			int carried = 0;
			foreach (Character each in village.Vikings())
			{
				Humanoid carrier = each as Humanoid;
				if (carrier == null)
				{
					continue;
				}
				foreach (ItemDrop.ItemData thing in carrier.GetInventory().GetAllItems())
				{
					carried += ((thing.m_dropPrefab != null && PrefabNames.Of(thing.m_dropPrefab) == VillageWisps.WispItem) ? thing.m_stack : 0);
				}
			}
			int stacks = KeptStacks(item, village.IsCity());
			int stackSize = Mathf.Max(1, item.m_shared.m_maxStackSize);
			int room = LootRoom(item, UsableChests(), stacks * stackSize);
			return(VillageWisps.LeftToPick(stacks, stackSize, held, room, carried) >= amount);
		}

		/// <summary>
		/// Picking the wisps drawn to the village's fountain - the watch walks up to it, picks each wisp circling it as it
		/// comes within reach, and puts them away in the village's chests before going back to its rounds. One viking picks
		/// them at a time
		/// </summary>
		private class WispJob : Job
		{
			private readonly WispSpawner fountain;
			private Pickable target;
			private ZDOID targetId;
			private float pickAt = -1f;
			private int picked;
			private float nextRenew;

			/// <summary>
			/// Whether the viking has got to the fountain, and when it gives up waiting there for a wisp to come within
			/// reach
			/// </summary>
			private bool there;
			private float waitUntil;

			/// <summary>
			/// Whether the viking is done picking and puts away what it carries, the chest it takes it to, and when it puts
			/// it in, or -1 before it has reached the chest
			/// </summary>
			private bool puttingAway;
			private Container chest;
			private float putAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="spawner">The fountain</param>
			public WispJob(VillageLife owner, WispSpawner spawner) : base(owner)
			{
				fountain = spawner;
			}

			/// <summary>
			/// Marks the viking as picking wisps, so no other viking starts
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(WispKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing, and how many wisps it has picked</returns>
			public override string Describe()
			{
				return((puttingAway ? "Put away wisps" : "Pick wisps") + ", " + picked + " picked" + ((!puttingAway && there) ? ", at the fountain" : ""));
			}

			/// <summary>
			/// Picks the wisps at the fountain, then puts them away
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they're put away, or once the viking isn't free to pick wisps (see OnWispWatch)</returns>
			public override bool Tick(float dt)
			{
				if (!life.OnWispWatch())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(WispKey, true);
				}
				if (puttingAway)
				{
					return(PutAway(dt));
				}
				if (pickAt >= 0f)
				{
					if (Time.time >= pickAt)
					{
						PickTarget();
					}
					return(false);
				}
				target = ((fountain != null) ? life.WispAt(fountain) : null);
				if (target == null)
				{
					puttingAway = true;
					return(false);
				}
				if (life.Reaches(target.gameObject))
				{
					ReachForTarget();
					return(false);
				}
				if (!there)
				{
					there = life.Go(dt, fountain.transform.position, FountainReach, false);
					waitUntil = Time.time + WispWait;
					if (life.moveFailed)
					{
						life.moveFailed = false;
						puttingAway = true;
					}
					return(false);
				}
				life.ai.StopMoving();
				life.Face(target.transform.position);
				puttingAway = (Time.time >= waitUntil);
				return(false);
			}

			/// <summary>
			/// Reaches out for the wisp, when there's room for it, taking it over from whichever game runs it - so only this
			/// game says who picks it, and a player reaching for it at the same moment doesn't get it as well
			/// </summary>
			private void ReachForTarget()
			{
				targetId = target.m_nview.GetZDO().m_uid;
				if (!life.MayPickWisp(target) || !Claim(targetId))
				{
					puttingAway = true;
					return;
				}
				target.m_nview.ClaimOwnership();
				life.ai.StopMoving();
				life.Face(target.transform.position);
				VikingPoses.Interact(life.humanoid);
				Worked();
				pickAt = Time.time + ReachTime;
			}

			/// <summary>
			/// Picks the wisp the viking reached for - unless a player picked it or another game took it over meanwhile
			/// </summary>
			private void PickTarget()
			{
				pickAt = -1f;
				if (PickableWisp(target) && target.m_nview.IsOwner() && life.MayPickWisp(target))
				{
					ItemDrop.ItemData item = ForageItem(target);
					int got = life.Pick(target, item);
					TestLog.Count("Gathered", TestLog.ItemName(item), got);
					picked += got;
				}
				Release(targetId);
				target = null;
				waitUntil = Time.time + WispWait;
			}

			/// <summary>
			/// Finds the wisps the viking carries for a chest
			/// </summary>
			/// <returns>The stack, or null when it carries none</returns>
			private ItemDrop.ItemData Carried()
			{
				return(life.humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == VillageWisps.WispItem));
			}

			/// <summary>
			/// Takes the wisps the viking carries to the best chest for them (see FindChestFor) and puts them in, going on to
			/// the next with what it doesn't take. What no chest takes just now it keeps, to put away with the rest of its
			/// loot
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it carries none, or no chest takes them</returns>
			private bool PutAway(float dt)
			{
				ItemDrop.ItemData carried = Carried();
				if (carried == null)
				{
					return(true);
				}
				if (chest == null || !life.Usable(chest))
				{
					chest = life.FindChestFor(carried);
					putAt = -1f;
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
				if (putAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					putAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < putAt)
				{
					return(false);
				}
				// A chest that took none of them is left alone for a while
				if (!life.PutLoot(chest, carried))
				{
					life.Avoid(chest.m_nview);
				}
				chest = null;
				return(false);
			}

			/// <summary>
			/// Lets go of the viking's mark as the one picking wisps, and has it leave them alone for WispRest
			/// </summary>
			public override void End()
			{
				life.SetDoing(WispKey, false);
				life.wispsAgainAt = Time.time + WispRest;
			}
		}
	}
}
