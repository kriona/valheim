using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Loot lying around - what a viking picks up after a fight and puts away, the drops it collects, and the gear it
	/// takes up from the village's chests when it's better than its own
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near loot has to be for a viking going by it to grab it, the same as a player's autopickup reach, and
		/// how often it looks, in meters and seconds
		/// </summary>
		internal const float GrabRange = 2f;
		private const float GrabInterval = 0.5f;

		/// <summary>
		/// When the viking next looks for loot to grab as it goes by, in Time.time seconds (see UpdateGrab)
		/// </summary>
		private float nextGrab;

		/// <summary>
		/// How long after a kill a viking picks up the loot it comes near the way a player's autopickup does, in seconds,
		/// and, the same as Player.AutoPickup, how fast it pulls an item in, in meters a second, and how near the item has
		/// to come before it's picked up, in meters
		/// </summary>
		internal const float KillPickupTime = 10f;
		private const float PullSpeed = 15f;
		private const float PickupNear = 0.3f;

		/// <summary>
		/// For KillPickupTime after a kill, has the viking pick up loot within GrabRange of it the way Player.AutoPickup
		/// does for a player - pulling each item it wants and has room for toward its middle at PullSpeed and picking it
		/// up once it's within PickupNear, as much as the chests take (see LootAmount), as loot it carries, which it puts
		/// away later (see FindLootWork) - fighting or
		/// not, anywhere, on its owner. An item another viking is after, set out as a piece, a fish, one a viking dropped
		/// outside the village, feed for the hens, one stuck in tar or one that doesn't pick itself up for a player is
		/// left alone, and another game's item is asked for and pulled in once it's this client's. Not while it sets out on a
		/// quest, which would take the loot along
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		private void UpdateKillPickup(float dt)
		{
			if (killAt < 0f || Time.time - killAt >= KillPickupTime || nview == null || !nview.IsValid() || !nview.IsOwner() || village == null)
			{
				return;
			}
			if (attachPoint != null || inBed || body.IsEncumbered() || SettingOutOnQuest())
			{
				return;
			}
			Vector3 middle = transform.position + Vector3.up;
			List<Container> chests = null;
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				// What's still flying or settling is taken too, as a player's autopickup takes it, unlike loot lying about (see
				// IsLoot)
				if (view == null || !view.IsValid() || Vector3.Distance(drop.transform.position, middle) > GrabRange || !drop.m_autoPickup || !IsKillDrop(view) || view.GetZDO().GetBool(FeedKey))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (HeldByOther(id))
				{
					continue;
				}
				if (chests == null)
				{
					chests = UsableChests();
				}
				if (CarryRoom(drop.m_itemData, CarryLoot) <= 0 || !WantsKillLoot(drop.m_itemData, chests, CarriedLootOf(drop.m_itemData)))
				{
					continue;
				}
				if (!OwnItem(view))
				{
					RequestItem(view);
					continue;
				}
				if (drop.InTar())
				{
					continue;
				}
				if (PullItem(drop, middle, dt) && PickUpDrop(view, "Looted from kills", true, true, null, true))
				{
					TakeUpGear();
				}
			}
			// A viking's tombstone can't be pulled in, so what's in it within GrabRange is taken as it would be once it came
			foreach (Container grave in LoadedGraves())
			{
				ZNetView view = ((grave != null) ? grave.m_nview : null);
				if (view == null || !IsGraveKillDrop(view) || Vector3.Distance(view.transform.position, middle) > GrabRange || HeldByOther(view.GetZDO().m_uid) || VikingGraves.InTar(view))
				{
					continue;
				}
				if (chests == null)
				{
					chests = UsableChests();
				}
				foreach (ItemDrop.ItemData item in GraveThings(grave))
				{
					if (CarryRoom(item, CarryLoot) > 0 && WantsKillLoot(item, chests, CarriedLootOf(item)) && PickUpDrop(view, "Looted from kills", true, true, item, true))
					{
						TakeUpGear();
					}
				}
			}
		}

		/// <summary>
		/// Pulls an item toward a viking's middle the way Player.AutoPickup does, at PullSpeed, until it's within
		/// PickupNear to be picked up
		/// </summary>
		/// <param name="drop">The item</param>
		/// <param name="middle">The viking's middle, a meter above its feet</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True once it's within PickupNear</returns>
		private static bool PullItem(ItemDrop drop, Vector3 middle, float dt)
		{
			if (Vector3.Distance(drop.transform.position, middle) < PickupNear)
			{
				return(true);
			}
			drop.transform.position += Vector3.Normalize(middle - drop.transform.position) * PullSpeed * dt;
			return(false);
		}

		/// <summary>
		/// Has a viking going about its job grab loot it passes - within GrabRange of it, lying in or near the village,
		/// that no other viking is after and that it wants and has room for (see WantsLoot and NeededToRebuild) - picking
		/// up at once as much of it as the chests take (see LootAmount) as loot it carries, which it puts away later (see
		/// FindLootWork), every GrabInterval seconds on its owner. Not while there's danger near, it's seated or swimming,
		/// it's lightening its load, or it's setting out on a quest, which would take the loot along
		/// </summary>
		private void UpdateGrab()
		{
			if (Time.time < nextGrab || nview == null || !nview.IsValid() || !nview.IsOwner() || village == null)
			{
				return;
			}
			nextGrab = Time.time + GrabInterval;
			if (viking == null || !viking.NoDangerNear() || attachPoint != null || inBed || humanoid.IsSwimming() || job is UnburdenJob || SettingOutOnQuest() || body.IsEncumbered())
			{
				return;
			}
			List<Container> chests = null;
			bool carriesOut = false;
			foreach (Lying lying in LoadedLyingNear(transform.position, GrabRange))
			{
				ZNetView view = lying.View;
				if (Vector3.Distance(view.transform.position, transform.position) > GrabRange || !village.Within(view.transform.position, LootReach) || !IsLoot(view))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (HeldByOther(id))
				{
					continue;
				}
				ItemDrop.ItemData item = lying.Item;
				long weighStart = PerfLog.Start();
				if (chests == null)
				{
					chests = UsableChests();
					carriesOut = CarriesOut();
				}
				bool wanted = (CarryRoom(item, CarryLoot) > 0 && (WantsLoot(item, chests, TakesOut(village, item, carriesOut), CarriedLootOf(item), LootWithOthers(PrefabNames.Of(item)), PutInCheck(item, false)) || NeededToRebuild(item)));
				PerfLog.End(PerfLog.LifeGroup, "grabbing loot going by: weighing up", weighStart);
				if (!wanted)
				{
					continue;
				}
				// Another game's item is asked for, and grabbed on a later look once it's this client's
				if (!OwnItem(view))
				{
					RequestItem(view);
					continue;
				}
				if (PickUpLoot(view, true, false, ((lying.Drop == null) ? item : null)))
				{
					TestLog.Count("Looted", "grabbed going by");
				}
				return;
			}
		}

		/// <summary>
		/// Finds loot work for the viking - putting away the loot it carries, by day cooking the raw food among it first
		/// at a cooking station with room, or else picking up the nearest loot lying around the village that it wants
		/// </summary>
		/// <param name="fight">True for clearing up after a fight, which goes on through dusk and night</param>
		/// <returns>The job, or null when there's no loot work</returns>
		private Job FindLootWork(bool fight)
		{
			bool carrying = (CarriedLoot() != null);
			if (carrying)
			{
				if (!IsNight() && !IsDusk() && TendsStations() && FindCookStation(true) != null)
				{
					Job cook = FindCookWork();
					if (cook != null)
					{
						return(cook);
					}
				}
				// The job puts the raw food away too rather than leaving it for a station, since no cooking work could be
				// had for it. A viking holding on to something for now doesn't pick up more, and puts away only the rest of
				// what it carries, when a chest takes any of it
				return(MayPutLootAway() ? new LootJob(this, null, fight, false, false) : null);
			}
			dumpNowhereSince = -1f;
			ZNetView loot = FindLoot(out Vector3 stand, out bool fromBelow, fight);
			if (loot != null && ClaimWork(loot.GetZDO().m_uid))
			{
				UpdateOuting(!village.Contains(loot.transform.position));
				return(new LootJob(this, loot, fight, false, true, ReachFromStand(Utils.DistanceXZ(stand, loot.transform.position)), false, (fromBelow ? stand : (Vector3?)null)));
			}
			return(null);
		}

		/// <summary>
		/// Checks whether there's any use in a job putting away the loot the viking carries - when a chest takes any of
		/// it, or else unless it's holding on to it for now, for DumpRetryTime or until day (see HoldsUntilDay)
		/// </summary>
		/// <returns>True when there is</returns>
		private bool MayPutLootAway()
		{
			return((Time.time >= dumpAgainAt && !HoldsUntilDay()) || CarriedLootHasChest());
		}

		/// <summary>
		/// Checks whether the viking holds on to loot until day (see LootJob.HoldUntilDay), so it doesn't take up a job
		/// for it again and again through the night
		/// </summary>
		/// <returns>True while it does, at dusk and at night</returns>
		private bool HoldsUntilDay()
		{
			if (holdsUntilDay && !IsNight() && !IsDusk())
			{
				holdsUntilDay = false;
			}
			return(holdsUntilDay);
		}

		/// <summary>
		/// Checks whether a chest takes any of the loot the viking carries (see FindChestFor), but for the arrows a city's
		/// Smith holds on to (see HoldsCityArrows) and the food its Jarl is delivering (see CarriesForTrip) - for a viking
		/// another game runs too (see CarriedBy)
		/// </summary>
		/// <returns>True when one does</returns>
		internal bool CarriedLootHasChest()
		{
			foreach (ItemDrop.ItemData item in CarriedBy(humanoid))
			{
				if (IsCarriedFor(item, CarryLoot) && !HoldsCityArrows(item) && !CarriesForTrip(PrefabNames.Of(item)) && FindChestFor(item) != null)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds work putting away the loot the viking carries at dusk or at night when food is among it - like the food
		/// a cook takes off the stations as the village gathers - so it's in a chest for the village to eat that night,
		/// rather than carried until morning, when the rest of the day's loot is put away. Food whose chest is outside its
		/// city's walls it holds on to until then (see WaitsForMorning)
		/// </summary>
		/// <returns>The job, or null when it carries no food for a chest, or is holding on to what it carries for now</returns>
		private Job FindCarriedFoodWork()
		{
			bool holding = (Time.time < dumpAgainAt);
			ItemDrop.ItemData food = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && VikingFood.IsFood(item) && (holding ? (FindChestFor(item, true) != null) : !WaitsForMorning(item, true)));
			if (food == null)
			{
				return(null);
			}
			return(new LootJob(this, null, true, false, false, ItemReach, true));
		}

		/// <summary>
		/// Notes the enemy the viking fights now, and where and when the one it fought before died, when it did - its
		/// corpse gone or dead - so it can pick up what that drops (see FindKillLoot)
		/// </summary>
		/// <param name="target">The enemy it fights now, or null</param>
		private void NoteFought(Character target)
		{
			if (!ReferenceEquals(fought, null) && !ReferenceEquals(fought, target) && (fought == null || fought.IsDead()))
			{
				killSpot = foughtAt;
				killAt = Time.time;
			}
			fought = target;
			if (target != null)
			{
				foughtAt = target.transform.position;
			}
		}

		/// <summary>
		/// Checks whether the viking picks up what an enemy it fought dropped - within KillLootTime of the kill, while
		/// it isn't hurt enough to rest first (see Wounded) or held back by its load, and with nothing to do it wouldn't
		/// drop for loot after a fight (see YieldsToLoot) - the night watch included, which goes back to its watch after
		/// </summary>
		/// <returns>True when it does</returns>
		private bool PicksUpKillLoot()
		{
			if (killAt < 0f || Time.time - killAt >= KillLootTime || Wounded() || body.IsEncumbered())
			{
				return(false);
			}
			return(job == null || job is WatchJob || YieldsToLoot());
		}

		/// <summary>
		/// Finds what an enemy the viking fought dropped - the nearest loot within KillLootRadius of where it died that a
		/// chest has room for or the viking would put on (see WantsKillLoot), however far from the village, once there's no
		/// danger there, and not lying in a fire's flames or FlameStep past them, lit or not, or down in a city's moat - to
		/// pick up and put away with the loot near it
		/// </summary>
		/// <returns>The job, or null when there's none, or danger near</returns>
		private Job FindKillLoot()
		{
			List<Container> chests = UsableChests();
			if (DangerNear(killSpot))
			{
				return(null);
			}
			ZNetView best = null;
			float bestDistance = float.MaxValue;
			List<Vector3> gathering = OthersGathering();
			foreach (Lying lying in LoadedLying())
			{
				ZNetView view = lying.View;
				if (!IsLoot(view) || Utils.DistanceXZ(view.transform.position, killSpot) > KillLootRadius || FireSafety.ByFire(view.transform.position, FlameStep) || CityMoat.DownInMoat(view.transform.position))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (Avoided(id) || HeldByOther(id) || InCluster(view.transform.position, gathering))
				{
					continue;
				}
				if (CarryRoom(lying.Item, CarryLoot) <= 0 || !WantsKillLoot(lying.Item, chests, CarriedLootOf(lying.Item)))
				{
					continue;
				}
				float distance = Vector3.Distance(view.transform.position, transform.position);
				if (distance < bestDistance)
				{
					best = view;
					bestDistance = distance;
				}
			}
			if (best == null || !ClaimWork(best.GetZDO().m_uid))
			{
				return(null);
			}
			UpdateOuting(!village.Contains(best.transform.position));
			return(new LootJob(this, best, true, true));
		}

		/// <summary>
		/// Checks whether the viking fought within LootRushTime, so it clears up the loot before going back to what it
		/// was doing
		/// </summary>
		/// <returns>True when it did</returns>
		private bool AfterFight()
		{
			return(Time.time - lastFightAt < LootRushTime);
		}

		/// <summary>
		/// Checks whether the viking drops its job to clear up loot after a fight - standing about, strolling, petting a
		/// boar, talking, gathering at the fire or resting for the night, a city's Jarl delivering food in their idle time
		/// (see DeliversInIdleTime), and the work loot comes ahead of (repairing, rebuilding, keeping the fire stacked,
		/// stocking the chests with wood, crafting arrows and repairing its gear), which it picks up again after. Not
		/// keeping watch, cooking, eating or resting while wounded, going out to hunt or forage, or held back by what a
		/// piece it builds back takes (see HaulsForRebuild)
		/// </summary>
		/// <remarks>
		/// A fight interrupts the viking's job, and the loot it leaves is still coming to rest when the viking picks the
		/// next one, so the work it picks over the loot gives way to it once it's there
		/// </remarks>
		/// <returns>True when it does</returns>
		private bool YieldsToLoot()
		{
			if (Wounded() || IsWatch() || HaulsForRebuild())
			{
				return(false);
			}
			if (job is RepairJob || job is RebuildJob || job is FuelJob || job is StockJob || job is ArrowJob || job is GearJob)
			{
				return(true);
			}
			return(job is IdleJob || job is StrollJob || job is PetJob || job is LookoutJob || AtIdleAddedJob() || job is TalkJob || job is RestJob || DeliversInIdleTime() || (job is GatherJob gather && !gather.Heals() && !gather.Warms()));
		}

		/// <summary>
		/// Finds the nearest loot lying around the village that no other viking is after and that the viking wants -
		/// the village's chests have room for it past what it already carries of it and what the others carry there (see
		/// LootWithOthers) or are going for, it's something the vikings don't use to drop outside the village by day (see
		/// WantsLoot and CarriesOut), or a missing piece takes it to build back (see NeededToRebuild) - only in the village
		/// while the viking may not leave it (see MayLeave), in a city only where loot may take it (see LootRange) and not past
		/// the gates at night (see PastGatesTonight), never with a monster near it out of the village or outside a city's walls
		/// (see DangerNear), nor for an NPC viking in the village (see AvoidsVillageLoot), nor out past where danger turned
		/// it back while the danger is still there (see LeftForDanger), never by a refinery while it runs (see
		/// RefineryRooms), and never lying in a fire's flames or FlameStep past them, lit or not, or down in a city's moat,
		/// where the vikings' paths don't go
		/// </summary>
		/// <param name="stand">Given where the viking can stand to reach the loot - its own spot for loot in a pen</param>
		/// <param name="fromBelow">Set to true when that's on the floor below the loot, which the viking has to walk to
		/// rather than at the loot (see FloorBelowLoot)</param>
		/// <param name="anywhere">True when it puts the loot away for a job that takes it anywhere, so every chest's room
		/// counts, and otherwise only the room in the chests it may put it in (see MayPutIn)</param>
		/// <returns>The loot, or null when there's none</returns>
		private ZNetView FindLoot(out Vector3 stand, out bool fromBelow, bool anywhere)
		{
			stand = Vector3.zero;
			fromBelow = false;
			List<Container> chests = UsableChests();
			if (chests.Count == 0)
			{
				return(null);
			}
			float reach = (MayLeave() ? LootReach : 0f);
			bool carriesOut = CarriesOut();
			// A city's ground reaches past its walls, so a city viking is kept to its range as well
			bool city = (village.IsCity() && !Travelling());
			CityRange.Range range = (city ? LootRange(CityRangeNow(), Peaceful(), RangeProfession()) : CityRange.Range.Anywhere);
			List<KeyValuePair<float, ZNetView>> found = new List<KeyValuePair<float, ZNetView>>();
			HashSet<ZNetView> listed = new HashSet<ZNetView>();
			Dictionary<string, int> fetched = new Dictionary<string, int>();
			List<Vector3> gathering = OthersGathering(fetched);
			foreach (Lying lying in LoadedLying())
			{
				ZNetView view = lying.View;
				// A viking's tombstone is listed once, for the first of its things the viking wants
				if (listed.Contains(view) || !village.Within(view.transform.position, reach) || !IsLoot(view) || RefineryRooms.Running(view.transform.position) || FireSafety.ByFire(view.transform.position, FlameStep) || CityMoat.DownInMoat(view.transform.position))
				{
					continue;
				}
				if ((range != CityRange.Range.Anywhere && !CityRange.Allows(village, range, view.transform.position)) || PastGatesTonight(view.transform.position))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (Avoided(id))
				{
					continue;
				}
				if (HeldByOther(id))
				{
					continue;
				}
				// The pile another viking is going for is left to it, which gathers the rest as it picks that up
				if (InCluster(view.transform.position, gathering))
				{
					continue;
				}
				ItemDrop.ItemData item = lying.Item;
				// What the others are still walking to counts only here, as loot is chosen - counted on the way too, two
				// vikings going for the same thing would each leave it to the other
				string name = PrefabNames.Of(item);
				int coming = LootWithOthers(name) + ((name != null) ? CountOf(fetched, name) : 0);
				if (CarryRoom(item, CarryLoot) > 0 && (WantsLoot(item, chests, TakesOut(village, item, carriesOut), CarriedLootOf(item), coming, PutInCheck(item, anywhere)) || NeededToRebuild(item)))
				{
					found.Add(new KeyValuePair<float, ZNetView>(Vector3.Distance(view.transform.position, transform.position), view));
					listed.Add(view);
				}
			}
			found.Sort((KeyValuePair<float, ZNetView> a, KeyValuePair<float, ZNetView> b) => a.Key.CompareTo(b.Key));
			// Loot it can't get within reach of is left alone for a while, and the next nearest tried - except in a pen,
			// which has no way in but over its fence, which the viking jumps. Loot lying up on a pen's fence is told by the
			// ground it's reached from, which lies in the pen, since its own spot is above the fence, and loot at the far
			// side of a pen too big to see as fenced in by the way there (see PennedByPaths)
			int tries = 0;
			bool dangerStays = TurnedBackDangerStays();
			foreach (KeyValuePair<float, ZNetView> entry in found)
			{
				Vector3 lying = entry.Value.transform.position;
				if (dangerStays && !village.Contains(lying) && LeftForDanger(lying))
				{
					continue;
				}
				// Loot out of the village, or outside a city's walls, with a monster near it is left for now, and by an NPC
				// viking loot in the village too
				if ((!LootInVillage(lying) && DangerNear(lying)) || AvoidsVillageLoot(lying))
				{
					continue;
				}
				if (InPen(entry.Value.GetZDO().m_uid, entry.Value.transform.position))
				{
					stand = entry.Value.transform.position;
					return(entry.Value);
				}
				if (CanReach(entry.Value.transform.position, out stand, out string why, out bool noPath) || (noPath && (Village.FencedIn(stand) || PennedByPaths(stand))))
				{
					if (!PassesOverForSwim(entry.Value, stand))
					{
						return(entry.Value);
					}
				}
				else if (noPath && FloorBelowLoot(entry.Value, stand, out Vector3 floor))
				{
					if (!PassesOverForSwim(entry.Value, floor))
					{
						stand = floor;
						fromBelow = true;
						TestLog.Count("Loot gone for from the floor below it, by item", Utils.GetPrefabName(entry.Value.gameObject));
						return(entry.Value);
					}
				}
				else
				{
					Avoid(entry.Value);
					DebugAvoid(entry.Value, why);
				}
				if (++tries >= ReachTries)
				{
					break;
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether loot lies where an NPC viking leaves it for an enemy near it (see AvoidsWorkAt) - on the ground
		/// of its village, but for a city
		/// </summary>
		/// <param name="lying">Where the loot lies</param>
		/// <returns>True when it does</returns>
		private bool AvoidsVillageLoot(Vector3 lying)
		{
			return(LeavesVillageLoot(lying) && AvoidsWorkAt(lying));
		}

		/// <summary>
		/// Checks whether an enemy near loot would have the viking leave it (see AvoidsVillageLoot) - an NPC viking's, on
		/// the ground of its village, but for a city
		/// </summary>
		/// <param name="lying">Where the loot lies</param>
		/// <returns>True when it would</returns>
		private bool LeavesVillageLoot(Vector3 lying)
		{
			return(Peaceful() && !village.IsCity() && village.Contains(lying));
		}

		/// <summary>
		/// Checks whether loot lies in the village - inside a city's walls, or anywhere on another village's ground (see
		/// CountsAsInVillage) - where a PC viking gathers it whatever monsters are near
		/// </summary>
		/// <param name="lying">Where the loot lies</param>
		/// <returns>True when it does</returns>
		private bool LootInVillage(Vector3 lying)
		{
			bool walls = village.IsCity();
			return(CountsAsInVillage(walls, walls && CityBounds.Inside(village, lying), !walls && village.Contains(lying)));
		}

		/// <summary>
		/// Finds where the loot the other vikings of this client are going for lies, so the loot near it is left to them
		/// to gather with it (see InCluster)
		/// </summary>
		/// <param name="fetched">Added to how many of each item those of the viking's village are going for, by prefab
		/// name, or null</param>
		/// <returns>Where each one's loot lies</returns>
		private List<Vector3> OthersGathering(Dictionary<string, int> fetched = null)
		{
			List<Vector3> spots = new List<Vector3>();
			HashSet<VillageLife> seen = new HashSet<VillageLife>();
			foreach (object key in workClaims.Keys)
			{
				VillageLife holder = ClaimHolder(key);
				if (holder == null || holder == this || !seen.Add(holder))
				{
					continue;
				}
				if (holder.job is LootJob looting && looting.Gathering(out Vector3 at))
				{
					spots.Add(at);
					ItemDrop.ItemData item = ((fetched != null && holder.village == village) ? looting.Fetches() : null);
					AddHeld(fetched, PrefabNames.Of(item), ((item != null) ? item.m_stack : 0));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether loot lies within LootClusterReach of loot another viking is going for, seen from above, which
		/// leaves it to that viking to pick up along with the rest of the pile
		/// </summary>
		/// <param name="point">Where the loot lies</param>
		/// <param name="gathering">Where the loot the other vikings are going for lies (see OthersGathering)</param>
		/// <returns>True when it's left to another viking</returns>
		internal static bool InCluster(Vector3 point, List<Vector3> gathering)
		{
			foreach (Vector3 spot in gathering)
			{
				float x = point.x - spot.x;
				float z = point.z - spot.z;
				if (x * x + z * z <= LootClusterReach * LootClusterReach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an object is loot the viking puts away - an item at rest that has lain on the ground for
		/// DropSettle, or LootSettle for one a player dropped outside ghost mode, so what a player just put down is left a
		/// while, and not a fish, food set out as a piece, one a viking dropped because the chests hold enough of it (see
		/// IsDiscarded), feed a viking put down for the village's hens (see FeedJob), or food and potions a viking
		/// threw to a player who respawned (see GiveAid). Arrows and bolts that
		/// dropped where they landed are loot like the rest, put away for the village's archers. A viking's tombstone is
		/// loot while it holds any (see IsGraveLoot)
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsLoot(ZNetView view)
		{
			if (IsGrave(view))
			{
				return(IsGraveLoot(view));
			}
			if (!view.IsValid() || view.GetZDO().GetBool(FeedKey) || view.GetZDO().GetBool(CityRespawnAid.GiftKey))
			{
				return(false);
			}
			ItemDrop drop = view.GetComponent<ItemDrop>();
			if (drop == null || IsDiscarded(drop) || drop.m_itemData == null || drop.m_itemData.m_shared == null || drop.IsPiece() || view.GetComponent<Fish>() != null)
			{
				return(false);
			}
			// What's still flying or rolling isn't loot until it comes to rest, so where it can be reached from is judged
			// where it ends up
			Rigidbody body = drop.m_body;
			if (body != null && !body.isKinematic && body.linearVelocity.sqrMagnitude > LootRestSpeed * LootRestSpeed)
			{
				return(false);
			}
			// A player's drop no longer picks itself up, which tells it from what drops from a kill - but what a player in
			// ghost mode drops is taken like a kill's
			bool playerDrop = (!drop.m_autoPickup && !view.GetZDO().GetBool(GhostPlayers.GhostDropKey));
			return(drop.GetTimeSinceSpawned() >= (playerDrop ? LootSettle : DropSettle) && ItemOf(drop) != null);
		}

		/// <summary>
		/// Checks whether an item is one a viking dropped because no chest takes it, which is left lying to despawn. One
		/// put down inside a village, where nothing despawns, is loot again after DiscardRetryTime, so a viking puts it
		/// away or carries it out
		/// </summary>
		/// <param name="drop">The item, whose ZDO is valid</param>
		/// <returns>True when it's left lying</returns>
		private static bool IsDiscarded(ItemDrop drop)
		{
			if (!drop.m_nview.GetZDO().GetBool(DiscardKey))
			{
				return(false);
			}
			if (drop.GetTimeSinceSpawned() < DiscardRetryTime)
			{
				return(true);
			}
			Village around = Village.Find(drop.transform.position);
			return(around == null || !around.Contains(drop.transform.position));
		}

		/// <summary>
		/// Picks up loot the viking has reached, as much of it as its inventory has room for - and when it's for the
		/// chests, no more than they take (see LootAmount), leaving the rest lying
		/// </summary>
		/// <param name="view">The loot</param>
		/// <param name="forChests">True when it's picked up to put away in the village's chests</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere, so every chest's room
		/// counts (see MayPutIn)</param>
		/// <param name="graveThing">For a viking's tombstone, the thing in it the viking picked, or null for the first it
		/// has room to carry</param>
		/// <param name="fromKill">True for loot from a kill (see WantsKillLoot)</param>
		/// <returns>False when it was gone or there was no room</returns>
		private bool PickUpLoot(ZNetView view, bool forChests = false, bool anywhere = false, ItemDrop.ItemData graveThing = null, bool fromKill = false)
		{
			if (view == null || !IsLoot(view) || !OwnItem(view))
			{
				return(false);
			}
			ItemDrop.ItemData item = TakingOf(view, graveThing);
			if (item == null)
			{
				return(false);
			}
			int stack = item.m_stack;
			Vector3 lay = view.transform.position;
			int amount = (forChests ? LootAmount(item, stack, anywhere, fromKill) : stack);
			int taken = ((amount > 0) ? Carry(item, amount, CarryLoot) : 0);
			if (taken <= 0)
			{
				return(false);
			}
			TakeLying(view, item, taken);
			TestLog.Count("Looted", TestLog.ItemName(item), taken);
			FoodLedger.In(village, "picked up", item, taken);
			// Coins lying in the village already count as its own, so only those picked up outside it come in
			if (GoldLedger.IsCoins(item) && village != null && !(village.OwnsPiece(lay) && village.Contains(lay)))
			{
				GoldLedger.In(village, "picked up outside the village", "", taken);
			}
			TakeUpGear();
			return(true);
		}

		/// <summary>
		/// Gets what the viking takes of loot this client owns - an item on the ground, loaded with what its owner
		/// changed, or a thing in a viking's tombstone (see GraveThing)
		/// </summary>
		/// <param name="view">The item or tombstone</param>
		/// <param name="graveThing">For a tombstone, the thing in it the viking picked, or null for the first it has room
		/// to carry</param>
		/// <returns>The item, or null when it's gone or the game doesn't know it</returns>
		private ItemDrop.ItemData TakingOf(ZNetView view, ItemDrop.ItemData graveThing)
		{
			Container grave = GraveOf(view);
			if (grave != null)
			{
				return(GraveThing(grave, graveThing));
			}
			ItemDrop drop = view.GetComponent<ItemDrop>();
			drop.Load();
			return(ItemOf(drop));
		}

		/// <summary>
		/// Takes some of loot this client owns away from where it lies once the viking carries it - out of a viking's
		/// tombstone, or off the ground, destroying the item when it's all taken
		/// </summary>
		/// <param name="view">The item or tombstone</param>
		/// <param name="item">The item, or the thing in the tombstone</param>
		/// <param name="taken">How many the viking took</param>
		private static void TakeLying(ZNetView view, ItemDrop.ItemData item, int taken)
		{
			Container grave = GraveOf(view);
			if (grave != null)
			{
				grave.GetInventory().RemoveItem(item, taken);
				return;
			}
			ItemDrop drop = view.GetComponent<ItemDrop>();
			if (taken >= item.m_stack)
			{
				ZNetScene.instance.Destroy(drop.gameObject);
			}
			else
			{
				drop.SetStack(item.m_stack - taken);
			}
		}

		/// <summary>
		/// Asks the game that owns an item on the ground to hand it over, the way a player's game does as they pick it
		/// up, so it's this client's by the time the viking reaching for it takes it (see OwnItem)
		/// </summary>
		/// <param name="view">The item, or a branch or a viking's tombstone, which need no asking</param>
		private static void RequestItem(ZNetView view)
		{
			ItemDrop drop = ((view != null && view.IsValid()) ? view.GetComponent<ItemDrop>() : null);
			if (drop != null)
			{
				drop.RequestOwn();
			}
		}

		/// <summary>
		/// Makes an item on the ground the viking has reached this client's to take, the way only its owner may - left
		/// alone while another game owns it, which hasn't handed it over yet (see RequestItem) or is picking it up - or a
		/// viking's tombstone, taken over as a chest is (see OwnGrave)
		/// </summary>
		/// <param name="view">The item or tombstone</param>
		/// <returns>True when this client owns it</returns>
		private static bool OwnItem(ZNetView view)
		{
			if (IsGrave(view))
			{
				return(OwnGrave(view));
			}
			if (view.IsOwner())
			{
				return(true);
			}
			if (view.GetZDO().HasOwner())
			{
				return(false);
			}
			view.ClaimOwnership();
			return(true);
		}

		/// <summary>
		/// Has the viking take up gear among the loot it carries that's better than its own - armor, a shield, the
		/// trinket it prefers or a weapon - so it wears or wields it rather than putting it in a chest, putting it on in the piece's equip time
		/// the way a player does (see FoundGearDone). In a city, a strength belt goes to whoever is first in line for one
		/// instead (see HandBeltOn)
		/// </summary>
		private void TakeUpGear()
		{
			if (viking == null || GearHeld())
			{
				return;
			}
			Inventory inventory = humanoid.GetInventory();
			bool changed = false;
			foreach (ItemDrop.ItemData item in inventory.m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && IsGear(carried) && !body.GearQueued(carried)))
			{
				if (HandBeltOn(item))
				{
					changed = true;
					continue;
				}
				// It's its own while it's weighed up, since a viking never wields what it carries for a chest
				item.m_customData.Remove(VikingItems.CarryKey);
				if (!viking.WouldTakeUp(item))
				{
					item.m_customData[VikingItems.CarryKey] = CarryLoot;
					continue;
				}
				body.QueueGear(item, true, false, true);
				changed = true;
			}
			if (changed)
			{
				inventory.Changed();
			}
		}

		/// <summary>
		/// Checks whether the viking would put on a piece of gear lying about once it picked it up (see TakeUpGear) - not
		/// while a player has its inventory open, or while it's still putting on another piece the new one would be weighed
		/// against (see PlayerLikeVikingBody.PuttingOnInPlaceOf)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it would</returns>
		private bool WouldPutOn(ItemDrop.ItemData item)
		{
			return(viking != null && !GearHeld() && IsGear(item) && !body.PuttingOnInPlaceOf(item.m_shared.m_itemType) && viking.WouldTakeUp(item));
		}

		/// <summary>
		/// Finishes taking up a piece of gear the viking found as loot or in a chest - carrying what it replaced to a
		/// chest, or the piece itself when it turned out not to be better by the time it was put on
		/// </summary>
		/// <param name="item">The piece</param>
		/// <param name="tookUp">Whether the viking took it up</param>
		/// <param name="replaced">The armor, shield or weapon it replaced, or null</param>
		private void FoundGearDone(ItemDrop.ItemData item, bool tookUp, ItemDrop.ItemData replaced)
		{
			if (!tookUp)
			{
				item.m_customData[VikingItems.CarryKey] = CarryLoot;
				humanoid.GetInventory().Changed();
				return;
			}
			if (replaced != null)
			{
				replaced.m_equipped = false;
				replaced.m_customData[VikingItems.CarryKey] = CarryLoot;
				humanoid.GetInventory().Changed();
			}
			TestLog.Count("Gear taken up", TestLog.ItemName(item));
			Plugin.Log.LogInfo(LogName() + " took up " + Localization.instance.Localize(item.m_shared.m_name) + ((replaced != null) ? " in place of " + Localization.instance.Localize(replaced.m_shared.m_name) : ""));
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding gear the viking would take up over its own (see
		/// VikingCore.WouldTakeUp)
		/// </summary>
		/// <returns>The chest, or null when none holds any</returns>
		private Container FindUpgradeChest()
		{
			if (viking == null || IsDvergr())
			{
				return(null);
			}
			return(Nearest(UsableChests().FindAll((Container chest) => UpgradeIn(chest) != null)));
		}

		/// <summary>
		/// Finds gear in a chest the viking would take up over its own (see WantsFromChest), leaving a city's tools in the
		/// Smithy's chest (see CityTools.KeptAsTool)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="weapon">True for only a weapon</param>
		/// <returns>The gear, or null when there's none</returns>
		private ItemDrop.ItemData UpgradeIn(Container chest, bool weapon = false)
		{
			string role = CityChests.RoleNameOf(chest);
			return(chest.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => (!weapon || item.IsWeapon()) && !CityTools.KeptAsTool(role, PrefabNames.Of(item)) && WantsFromChest(item)));
		}

		/// <summary>
		/// Checks whether an item in a chest is gear the viking would take up over its own - for an NPC viking, only what
		/// none of the village's PC vikings would take up, so a spare dverger circlet or strength belt goes to a PC viking
		/// first, and for a city viking, no cape (see CityGear.FromWeaver). Any city viking without a strength belt goes for
		/// one in a chest, since it hands it to whoever is first in line (see HandBeltOn)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private bool WantsFromChest(ItemDrop.ItemData item)
		{
			return(IsGear(item) && !CityGear.FromWeaver(CityProfessions.OwnOf(nview.GetZDO()), item.m_shared.m_itemType) && viking.WouldTakeUp(item) && !(Peaceful() && !(village.IsCity() && IsBelt(item)) && PCWants(item)));
		}

		/// <summary>
		/// Checks whether any of the village's PC vikings loaded here would take up a piece of gear
		/// </summary>
		/// <param name="item">The gear</param>
		/// <returns>True when one would</returns>
		private bool PCWants(ItemDrop.ItemData item)
		{
			return(village.Vikings().Exists((Character other) => VikingCore.IsPCViking(other) && other.TryGetComponent(out VikingCore core) && core.WouldTakeUp(item)));
		}

		/// <summary>
		/// Takes gear the viking would take up out of a chest it has reached and takes it up, carrying what it replaces
		/// to put back
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when there was no such gear left in it, no room to carry it, or the chest couldn't be used</returns>
		private bool TakeUpgrade(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			ItemDrop.ItemData item = UpgradeIn(chest);
			if (item == null || Carry(item, 1, CarryLoot) <= 0)
			{
				return(false);
			}
			chest.GetInventory().RemoveItem(item);
			TakeUpGear();
			return(true);
		}

		/// <summary>
		/// How many full stacks of ammo for its bow a viking carries at most, counting the spares it takes when no chest
		/// has room for them (see GiveSpareAmmo)
		/// </summary>
		private const int SpareAmmoStacks = 3;

		/// <summary>
		/// Hands ammo the viking carries as loot, when no chest has room for it, to the village's vikings whose bows shoot
		/// it, so it isn't thrown away - the viking itself first, then the others this client runs, those with the least
		/// ammo for their bows first - each carrying it as its own up to SpareAmmoStacks full stacks of its bow's ammo in
		/// all, as far as its inventory and the weight it can carry go, and readying its best arrows
		/// </summary>
		/// <param name="loot">The ammo, carried as loot</param>
		/// <returns>True when any of it was handed out</returns>
		private bool GiveSpareAmmo(ItemDrop.ItemData loot)
		{
			ItemDrop.ItemData.ItemType type = loot.m_shared.m_itemType;
			if (village == null || (type != ItemDrop.ItemData.ItemType.Ammo && type != ItemDrop.ItemData.ItemType.AmmoNonEquipable) || string.IsNullOrEmpty(loot.m_shared.m_ammoType))
			{
				return(false);
			}
			string ammoType = loot.m_shared.m_ammoType;
			List<VillageLife> archers = new List<VillageLife>();
			foreach (VillageLife other in All)
			{
				if (other.village == village && other.nview != null && other.nview.IsValid() && other.nview.IsOwner() && other.humanoid != null && !other.humanoid.IsDead() && !other.IsTraveler() && other.BowAmmo() == ammoType)
				{
					archers.Add(other);
				}
			}
			archers.Sort((VillageLife a, VillageLife b) => ((a == this) != (b == this)) ? ((a == this) ? -1 : 1) : a.OwnAmmo(ammoType).CompareTo(b.OwnAmmo(ammoType)));
			int maxStack = Mathf.Max(1, loot.m_shared.m_maxStackSize);
			int given = 0;
			foreach (VillageLife archer in archers)
			{
				if (loot.m_stack <= 0)
				{
					break;
				}
				int amount = Mathf.Min(loot.m_stack, SpareAmmoStacks * maxStack - archer.OwnAmmo(ammoType));
				// What the viking keeps for itself it already carries, so only another's load is weighed
				if (archer != this)
				{
					amount = Mathf.Min(amount, archer.WeightRoom(loot));
				}
				// Keeping all of it, the viking's carried stack becomes its own where it lies
				if (archer == this && amount >= loot.m_stack)
				{
					loot.m_customData.Remove(VikingItems.CarryKey);
					NoteSpareAmmo(archer, loot, loot.m_stack);
					humanoid.GetInventory().Changed();
					return(true);
				}
				int placed = archer.TakeAsOwn(loot, amount);
				if (placed <= 0)
				{
					continue;
				}
				loot.m_stack -= placed;
				given += placed;
				NoteSpareAmmo(archer, loot, placed);
			}
			if (given <= 0)
			{
				return(false);
			}
			Inventory inventory = humanoid.GetInventory();
			if (loot.m_stack <= 0)
			{
				inventory.RemoveItem(loot);
			}
			inventory.Changed();
			return(true);
		}

		/// <summary>
		/// Has an archer ready its best arrows once it has taken spare ammo, and logs it - in a city with the chests that
		/// keep the ammo (see DescribeKeepers)
		/// </summary>
		/// <param name="archer">The archer</param>
		/// <param name="ammo">The ammo</param>
		/// <param name="count">How many it took</param>
		private void NoteSpareAmmo(VillageLife archer, ItemDrop.ItemData ammo, int count)
		{
			archer.ReadyBestArrows();
			TestLog.Count("Spare ammo carried", TestLog.ItemName(ammo), count);
			Plugin.Log.LogInfo(archer.LogName() + " carries " + count + " " + Localization.instance.Localize(ammo.m_shared.m_name) + " as spares" + ((archer != this) ? ", from " + LogName() : "") + " - no chest has room for them" + DescribeKeepers(ammo));
		}

		/// <summary>
		/// Counts the ammo of a type the viking carries as its own - not as loot or a prop - silver arrows included
		/// </summary>
		/// <param name="ammoType">The ammo type</param>
		/// <returns>How many</returns>
		private int OwnAmmo(string ammoType)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
				if ((type == ItemDrop.ItemData.ItemType.Ammo || type == ItemDrop.ItemData.ItemType.AmmoNonEquipable) && item.m_shared.m_ammoType == ammoType && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item))
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Puts items in the viking's inventory as its own - onto its own stacks of the item first, then into empty slots,
		/// never onto what it carries as loot or wood
		/// </summary>
		/// <param name="template">The item, whose stack is ignored</param>
		/// <param name="amount">How many</param>
		/// <returns>How many it had room for</returns>
		private int TakeAsOwn(ItemDrop.ItemData template, int amount)
		{
			if (amount <= 0)
			{
				return(0);
			}
			Inventory inventory = humanoid.GetInventory();
			int maxStack = Mathf.Max(1, template.m_shared.m_maxStackSize);
			int placed = 0;
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (placed >= amount)
				{
					break;
				}
				bool same = (!VikingItems.IsCarried(item) && !VikingItems.IsProp(item) && item.m_shared.m_name == template.m_shared.m_name && item.m_quality == template.m_quality && item.m_variant == template.m_variant && item.m_worldLevel == template.m_worldLevel);
				if (same && item.m_stack < maxStack)
				{
					int added = Mathf.Min(amount - placed, maxStack - item.m_stack);
					item.m_stack += added;
					placed += added;
				}
			}
			while (placed < amount)
			{
				Vector2i slot = inventory.FindEmptySlot(false);
				if (slot.x < 0)
				{
					break;
				}
				ItemDrop.ItemData copy = template.Clone();
				copy.m_stack = Mathf.Min(amount - placed, maxStack);
				copy.m_gridPos = slot;
				copy.m_equipped = false;
				copy.m_customData.Remove(VikingItems.CarryKey);
				inventory.m_inventory.Add(copy);
				placed += copy.m_stack;
			}
			if (placed > 0)
			{
				inventory.Changed();
			}
			return(placed);
		}

		/// <summary>
		/// Checks whether an item is gear a viking could take up - armor, a shield, a utility item like a strength belt,
		/// a trinket, or a weapon other than a torch
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsGear(ItemDrop.ItemData item)
		{
			ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
			bool armor = (type == ItemDrop.ItemData.ItemType.Helmet || type == ItemDrop.ItemData.ItemType.Chest || type == ItemDrop.ItemData.ItemType.Legs || type == ItemDrop.ItemData.ItemType.Shoulder || type == ItemDrop.ItemData.ItemType.Shield || type == ItemDrop.ItemData.ItemType.Utility || type == ItemDrop.ItemData.ItemType.Trinket);
			return(armor || (item.IsWeapon() && type != ItemDrop.ItemData.ItemType.Torch));
		}

		/// <summary>
		/// Finds the nearest item lying within CollectRadius of a hunter's kill - its meat, hide and the rest, dropped as
		/// it or its zombie died - leaving out what another viking has claimed to pick up
		/// </summary>
		/// <param name="kill">Where the kill was made</param>
		/// <returns>The item, or null when there's none</returns>
		private ZNetView FindDrop(Vector3 kill)
		{
			ZNetView nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (ZNetView view in KillDrops(kill))
			{
				float distance = Vector3.Distance(view.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = view;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Claims every item lying around a hunter's kill that it can gather (see KillDrops), so the village's other
		/// vikings leave them to it rather than going for the same items as it gathers them
		/// </summary>
		/// <param name="kill">Where the kill was made</param>
		/// <param name="held">The items it holds claims on, added to</param>
		private void ClaimKillDrops(Vector3 kill, List<ZDOID> held)
		{
			foreach (ZNetView view in KillDrops(kill))
			{
				ZDOID id = view.GetZDO().m_uid;
				if (!held.Contains(id) && ClaimWork(id))
				{
					held.Add(id);
				}
			}
		}

		/// <summary>
		/// Lists the items lying within CollectRadius of a hunter's kill that it can gather - ones it has room for, isn't
		/// leaving alone and no other viking has claimed
		/// </summary>
		/// <param name="kill">Where the kill was made</param>
		/// <returns>The items</returns>
		private List<ZNetView> KillDrops(Vector3 kill)
		{
			List<ZNetView> found = new List<ZNetView>();
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view == null || !view.IsValid() || Utils.DistanceXZ(view.transform.position, kill) > CollectRadius || !IsKillDrop(view))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				if (CarryRoom(drop.m_itemData, CarryLoot) > 0 && !Avoided(id) && !HeldByOther(id))
				{
					found.Add(view);
				}
			}
			return(found);
		}

		/// <summary>
		/// Writes to the log what a hunter done gathering from its kill leaves lying within three times CollectRadius of
		/// it, in test or debug mode - how far from the kill each thing lies and why it was left
		/// </summary>
		/// <param name="kill">Where the kill was made</param>
		private void LogDropsLeft(Vector3 kill)
		{
			if (!(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			List<string> left = new List<string>();
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view == null || !view.IsValid() || !IsKillDrop(view))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(view.transform.position, kill);
				if (distance > CollectRadius * 3f)
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				string why = "not gathered in time";
				if (distance > CollectRadius)
				{
					why = "too far";
				}
				else if (HeldByOther(id))
				{
					why = "left to " + ClaimHolder(id).LogName();
				}
				else if (Avoided(id))
				{
					why = "couldn't be reached";
				}
				else if (CarryRoom(drop.m_itemData, CarryLoot) <= 0)
				{
					why = "no room to carry it";
				}
				left.Add(Utils.GetPrefabName(view.gameObject) + " " + distance.ToString("F1") + "m from the kill, " + why);
			}
			if (left.Count > 0)
			{
				Plugin.Log.LogInfo("Kill loot: " + LogName() + " is done gathering from the kill at " + Coords.Of(kill, "F1") + ", leaving " + string.Join("; ", left));
			}
		}

		/// <summary>
		/// Checks whether an object is an item a hunter gathers from its kill - one lying on the ground that isn't set
		/// out as a piece, a fish, one a viking dropped outside the village, or one a viking threw to a player who
		/// respawned, however long it has lain there - or a viking's tombstone holding any (see IsGraveKillDrop)
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsKillDrop(ZNetView view)
		{
			if (IsGrave(view))
			{
				return(IsGraveKillDrop(view));
			}
			if (!view.IsValid() || view.GetZDO().GetBool(DiscardKey) || view.GetZDO().GetBool(CityRespawnAid.GiftKey))
			{
				return(false);
			}
			ItemDrop drop = view.GetComponent<ItemDrop>();
			return(drop != null && drop.m_itemData != null && drop.m_itemData.m_shared != null && !drop.IsPiece() && view.GetComponent<Fish>() == null && ItemOf(drop) != null);
		}

		/// <summary>
		/// Picks up an item from a hunter's kill, or one pulled in the way a player's autopickup pulls it, whether or not
		/// it has come to rest - as much of it as the viking has room for, and when it's for the chests, no more than they
		/// take (see LootAmount), leaving the rest lying
		/// </summary>
		/// <param name="view">The item</param>
		/// <param name="countAs">The test log total it's counted in</param>
		/// <param name="forChests">True when it's picked up to put away in the village's chests</param>
		/// <param name="anywhere">True when it puts things away for a job that takes it anywhere, so every chest's room
		/// counts (see MayPutIn)</param>
		/// <param name="graveThing">For a viking's tombstone, the thing in it the viking picked, or null for the first it
		/// has room to carry</param>
		/// <param name="fromKill">True to take no more than the chests have room for, whatever the item is, but for gear
		/// the viking would put on (see WantsKillLoot)</param>
		/// <returns>False when it was gone or there was no room</returns>
		private bool PickUpDrop(ZNetView view, string countAs = "Looted from kills", bool forChests = false, bool anywhere = false, ItemDrop.ItemData graveThing = null, bool fromKill = false)
		{
			if (view == null || !IsKillDrop(view) || !OwnItem(view))
			{
				return(false);
			}
			ItemDrop.ItemData item = TakingOf(view, graveThing);
			if (item == null)
			{
				return(false);
			}
			int stack = item.m_stack;
			int amount = (forChests ? LootAmount(item, stack, anywhere, fromKill) : stack);
			int taken = ((amount > 0) ? Carry(item, amount, CarryLoot) : 0);
			if (taken <= 0)
			{
				return(false);
			}
			TakeLying(view, item, taken);
			TestLog.Count(countAs, TestLog.ItemName(item), taken);
			// On the road it's what a quest or disbanded village carries, which the ledger notes as it comes home
			if (road != Road.Travelling && road != Road.Waiting)
			{
				FoodLedger.In(village, ((countAs == "Looted") ? "picked up" : "picked up from kills"), item, taken);
			}
			return(true);
		}
	}
}
