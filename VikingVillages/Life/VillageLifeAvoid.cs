using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking stays away from for a while after it couldn't get to it or work at it, what it can reach on its
	/// navmesh, and the pens it keeps out of
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How many chests in a row the viking has failed to get to since it last opened one, and when it last failed, in
		/// Time.time seconds - the row starts over once ChestMissMemory has passed since then (see ChestMissCounts)
		/// </summary>
		private int chestMissesInRow;
		private float lastChestMissAt = float.NegativeInfinity;

		/// <summary>
		/// How many chests in a row a viking can fail to get to with each failure still leaving that chest's food out of
		/// its village's food (see ChestFoodWithinReach) - past that, it's the viking that can't get anywhere
		/// </summary>
		private const int ChestMissesCounted = 2;

		/// <summary>
		/// Checks whether a viking's failure to get to a chest leaves the chest's food out of its village's food - only
		/// while it hasn't failed to get to ChestMissesCounted chests in a row before it, without opening one between
		/// </summary>
		/// <param name="missesInRow">How many chests in a row it failed to get to before this one</param>
		/// <returns>True when it does</returns>
		internal static bool ChestMissCounts(int missesInRow)
		{
			return(missesInRow < ChestMissesCounted);
		}

		/// <summary>
		/// Leaves a chest, loot or piece the viking couldn't get to alone for a while, and notes the failed try at
		/// anything but a chest or cooking station for the viking itself and for the village, whose vikings all leave it
		/// alone for longer once enough of them have failed (see VillageGiveUps) - unless the try says nothing about the
		/// thing (see TryNotCounted, DroppedBeforeNavmesh and ChestHeldUpElsewhere)
		/// </summary>
		/// <param name="view">The chest, loot or piece</param>
		/// <param name="seconds">How long it's left alone</param>
		/// <param name="walkNotCounted">Why the viking's walk there says nothing about the thing, as its caller sees it,
		/// or null - used when none of TryNotCounted's reasons holds</param>
		private void Avoid(ZNetView view, float seconds = AvoidTime, string walkNotCounted = null)
		{
			Avoid(avoided, view, seconds, walkNotCounted);
		}

		/// <summary>
		/// Leaves a piece the viking couldn't get to to repair or clear snow off to the others for RepairAvoidTime - for
		/// that work alone (see HammerAvoided), so a chest it gave up on is still one it uses - noting the failed try for
		/// the village the way Avoid does, but for a walk kept inside where its profession keeps it, which says nothing
		/// about the piece
		/// </summary>
		/// <param name="view">The piece</param>
		/// <param name="stuck">True when its walk there failed, false when its time ran out</param>
		private void AvoidHammerWork(ZNetView view, bool stuck)
		{
			Avoid(hammerAvoided, view, RepairAvoidTime, (HammerWalkKeptInside(stuck) ? WalkKeptInside : null));
		}

		/// <summary>
		/// Why a try whose walk was kept inside where the viking's profession keeps it says nothing about the thing it
		/// walked to, for the log and the totals (see Avoid)
		/// </summary>
		private const string WalkKeptInside = "the walk kept inside where its profession keeps it";

		/// <summary>
		/// Works out why the viking's failed walk to a chest says nothing about the chest, for Avoid - its walk was kept
		/// inside where its profession keeps it (see CityRefuses)
		/// </summary>
		/// <returns>Why, or null when the walk got stuck</returns>
		private string ChestWalkNotCounted()
		{
			return(cityRefused ? WalkKeptInside : null);
		}

		/// <summary>
		/// Why a try at a chest says nothing about it when the viking is held up at a door that isn't one of the chest's
		/// house, for the log and the totals (see HeldUpAtOtherDoor)
		/// </summary>
		private const string HeldUpAtDoor = "the viking held up at another door";

		/// <summary>
		/// Checks whether the viking is on its way through a door, or around an open door's leaf, that isn't one of the
		/// house a chest stands in - like a field's gate, across the village from the chest
		/// </summary>
		/// <param name="chest">Where the chest stands</param>
		/// <returns>True when it is</returns>
		private bool HeldUpAtOtherDoor(Vector3 chest)
		{
			if (!VikingDoors.CrossingDoorway(humanoid, out Vector3 doorway))
			{
				if (walkLeafUntil < 0f)
				{
					return(false);
				}
				doorway = walkLeafDoorway;
			}
			return(village != null && !SharesHouse(village.Houses, chest, doorway));
		}

		/// <summary>
		/// Checks whether a doorway, or the spot a viking stands on, is in or at the house something stands in - within
		/// HeldUpHouseReach of its walls
		/// </summary>
		/// <param name="houses">The village's houses</param>
		/// <param name="thing">Where the thing stands</param>
		/// <param name="doorway">The middle of the doorway, or the spot</param>
		/// <returns>True when it is, false when it isn't or the thing stands in none of the houses</returns>
		internal static bool SharesHouse(List<VillagePaths.House> houses, Vector3 thing, Vector3 doorway)
		{
			return(Village.HouseAround(houses, thing, 0f, out VillagePaths.House house) && Village.InHouse(house, doorway, HeldUpHouseReach));
		}

		/// <summary>
		/// Why a try at a chest says nothing about it when the viking is held up neither near it nor at its house, for the
		/// log and the totals (see ChestMissNear)
		/// </summary>
		private const string HeldUpFarOff = "the viking held up far from it";

		/// <summary>
		/// Checks whether a viking that couldn't get to a chest was held up near enough for that to say something about
		/// the chest - within WalkTryNear of it seen from above, or in or at the house it stands in (see SharesHouse) -
		/// rather than somewhere along the way, as against a gate across the village
		/// </summary>
		/// <param name="houses">The village's houses</param>
		/// <param name="chest">Where the chest stands</param>
		/// <param name="feet">Where the viking was held up</param>
		/// <returns>True when it was</returns>
		internal static bool ChestMissNear(List<VillagePaths.House> houses, Vector3 chest, Vector3 feet)
		{
			return(Utils.DistanceXZ(chest, feet) <= WalkTryNear || SharesHouse(houses, chest, feet));
		}

		/// <summary>
		/// Works out why where the viking was held up says nothing about the chest it couldn't get to, for Avoid - at a
		/// door that isn't one of the chest's house (see HeldUpAtOtherDoor), or far from the chest and its house (see
		/// ChestMissNear)
		/// </summary>
		/// <param name="chest">Where the chest stands</param>
		/// <returns>Why, or null when it was held up by the chest</returns>
		private string ChestHeldUpElsewhere(Vector3 chest)
		{
			if (HeldUpAtOtherDoor(chest))
			{
				return(HeldUpAtDoor);
			}
			return((village != null && !ChestMissNear(village.Houses, chest, transform.position)) ? HeldUpFarOff : null);
		}

		/// <summary>
		/// Notes in a list of the things the viking leaves alone that it couldn't get to a chest, loot or piece (see
		/// Avoid)
		/// </summary>
		/// <param name="list">The list, by ZDO, with until when each is left alone</param>
		/// <param name="view">The chest, loot or piece</param>
		/// <param name="seconds">How long it's left alone - at least DeckGraveAvoidTime for a viking's tombstone in the water
		/// under a deck (see GraveUnderDeck)</param>
		/// <param name="walkNotCounted">Why the viking's walk there says nothing about the thing, as its caller sees it,
		/// or null - used when none of TryNotCounted's reasons holds</param>
		private void Avoid(Dictionary<ZDOID, float> list, ZNetView view, float seconds, string walkNotCounted = null)
		{
			if (view == null || !view.IsValid())
			{
				return;
			}
			DropExpired(list);
			ZDOID thing = view.GetZDO().m_uid;
			// A try that says nothing about the thing counts toward neither its village giving up on it nor its food being
			// out of reach - and one where the navmesh by it isn't built yet, or not rebuilt since it dropped, is made
			// again after NavmeshWait, before the game drops the tiles it poked
			// A viking's tombstone has a chest's container but is loot, so it's given up on the way other loot is
			bool chest = (view.GetComponent<Container>() != null && !IsGrave(view));
			string notCounted = (TryNotCounted(view.transform.position) ?? DroppedBeforeNavmesh(view) ?? walkNotCounted ?? ((swimRefusedFrame == Time.frameCount) ? SwimNotCounted : null) ?? (chest ? ChestHeldUpElsewhere(view.transform.position) : null));
			bool navmeshDue = (notCounted == NavmeshNotBuilt || notCounted == NavmeshNotRebuilt);
			if (GraveUnderDeck(view))
			{
				seconds = Mathf.Max(seconds, DeckGraveAvoidTime);
			}
			list[thing] = Time.time + (navmeshDue ? Mathf.Min(seconds, NavmeshWait) : seconds);
			string name = Utils.GetPrefabName(view.gameObject);
			// A chest is counted with its place, since a village has several and the one out of reach is worth knowing - and
			// counted apart when the viking got to it and took nothing, or was held up at another house, neither of which
			// says the chest is out of reach
			string thingKey = (chest ? name + " at " + Coords.Of(view.transform.position) : name);
			if (chest && AtChest(view.GetComponent<Container>()))
			{
				TestLog.Count("Chests reached with nothing taken, by thing", thingKey);
			}
			else
			{
				// With no job, it's looking for one - like FindLootWork leaving loot it can't reach for the next nearest
				TestLog.Count("Couldn't reach, by job", ((job != null) ? LogJobName() : "choosing a job"));
				if (chest && TestLog.On && HeldUpAtOtherHouse(view.transform.position, out VillagePaths.House _))
				{
					TestLog.Count("Couldn't reach, held up at another house, by thing", thingKey);
				}
				else
				{
					TestLog.Count("Couldn't reach, by thing", thingKey);
				}
			}
			if (Time.time >= nextGiveUpPrune)
			{
				nextGiveUpPrune = Time.time + GiveUpPruneInterval;
				giveUps.Prune(Time.time);
			}
			// A chest is never given up on by the whole village - without it the vikings would have nowhere to put away
			// what they find or eat from - only by the viking that couldn't get to it, for a while
			if (chest)
			{
				Container store = view.GetComponent<Container>();
				// A chest it got to but found nothing in is still within reach, and a miss that says nothing about the chest
				// doesn't count either, so neither leaves the chest's food out of the village's (see ChestFoodWithinReach) -
				// nor does a viking that missed the chests before it too, which says more about the viking than the chest
				bool counted = false;
				bool missed = !AtChest(store);
				if (missed && notCounted != null)
				{
					TestLog.Count("Chest misses not counted for the village", notCounted);
				}
				else if (missed)
				{
					if (Time.time - lastChestMissAt >= ChestMissMemory)
					{
						chestMissesInRow = 0;
					}
					counted = ChestMissCounts(chestMissesInRow);
					if (counted)
					{
						NoteChestMissed(store);
					}
					else
					{
						TestLog.Count("Chest misses not counted for the village", "the viking missed the chests before it too");
					}
					chestMissesInRow++;
					lastChestMissAt = Time.time;
				}
				LogChestMiss(store, counted, notCounted);
				return;
			}
			// Nor is a cooking station - the village's fire's stations are all it cooks at, so a few vikings that can't get
			// to them don't stop the rest cooking
			if (view.GetComponent<CookingStation>() != null)
			{
				return;
			}
			// Only the viking leaves it alone, for a while
			if (notCounted != null)
			{
				TestLog.Count("Tries not counted for the village, " + notCounted, name);
				return;
			}
			ownGiveUps.Prune(Time.time);
			float own = ownGiveUps.Fail(thing, nview.GetZDO().m_uid, Time.time);
			if (own > 0f)
			{
				TestLog.Count("Given up on by a viking alone", name);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Given up: " + LogName() + " (" + LogJobName() + ") leaves " + name + " at " + Coords.Of(view.transform.position, "F1") + " alone for " + (own / 60f).ToString("F0") + " minutes, after " + VillageGiveUps.Tries + " tries of its own failed to reach it");
				}
			}
			float shared = giveUps.Fail(thing, nview.GetZDO().m_uid, Time.time);
			if (shared <= 0f)
			{
				return;
			}
			TestLog.Count("Given up on by every viking", name);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Given up: the vikings leave " + name + " at " + Coords.Of(view.transform.position, "F1") + " alone for " + (shared / 60f).ToString("F0") + " minutes, after " + VillageGiveUps.Tries + " tries by " + VillageGiveUps.Vikings + " or more of them failed to reach it - the last by " + LogName() + " (" + LogJobName() + ")");
			}
		}

		/// <summary>
		/// Leaves something alone for a while for a reason other than not getting to it - a bird that flew off or that it
		/// kept missing, say - without noting a failed try for the viking or its village the way Avoid does
		/// </summary>
		/// <param name="view">The thing</param>
		/// <param name="seconds">How long it's left alone</param>
		private void LeaveAlone(ZNetView view, float seconds = AvoidTime)
		{
			if (view == null || !view.IsValid())
			{
				return;
			}
			DropExpired(avoided);
			avoided[view.GetZDO().m_uid] = Time.time + seconds;
		}

		/// <summary>
		/// Takes out of a list of the things the viking leaves alone those whose time is up
		/// </summary>
		/// <typeparam name="T">What tells the things apart</typeparam>
		/// <param name="list">The list, by thing, with until when each is left alone</param>
		private static void DropExpired<T>(Dictionary<T, float> list)
		{
			List<T> expired = new List<T>();
			foreach (KeyValuePair<T, float> entry in list)
			{
				if (Time.time >= entry.Value)
				{
					expired.Add(entry.Key);
				}
			}
			foreach (T thing in expired)
			{
				list.Remove(thing);
			}
		}

		/// <summary>
		/// How near the viking its navmesh has to be for it to count as standing on it, in meters
		/// </summary>
		private const float OwnNavmeshReach = 1f;

		/// <summary>
		/// Checks whether the viking stands off its navmesh - on a roof in a village, or with none within OwnNavmeshReach -
		/// where it can't walk anywhere from. A city's vikings walk its roofs (see VikingCore.AvoidsRoofs), so a roof is
		/// on their navmesh
		/// </summary>
		/// <returns>True when it does</returns>
		private bool OffItsNavmesh()
		{
			if (!OfCity() && NavmeshRoofs.OnRoof(transform.position))
			{
				return(true);
			}
			return(Pathfinding.instance != null && !NavmeshPoints.FindValidPoint(out Vector3 _, transform.position, OwnNavmeshReach, Pathfinding.AgentType.Humanoid));
		}

		/// <summary>
		/// Why a try at a thing says nothing about it when the navmesh tiles within PickReach of it haven't been built
		/// yet, as just after a city's vikings move in (see TryNotCounted)
		/// </summary>
		private const string NavmeshNotBuilt = "the navmesh by it not built yet";

		/// <summary>
		/// Why a try at an item says nothing about it when it dropped only just now and has no navmesh by it, as where a
		/// piece broke - the game builds a tile again only once it's poked 5 seconds after its last build
		/// (Pathfinding.m_updateInterval), so until then the ground the piece stood on is still left out of it (see
		/// DroppedBeforeNavmesh)
		/// </summary>
		private const string NavmeshNotRebuilt = "the navmesh by it not rebuilt since it dropped";

		/// <summary>
		/// How long the viking leaves a thing alone when the navmesh by it hasn't been built yet, or rebuilt since it
		/// dropped, in seconds - well under the 30 seconds the game keeps a tile nobody pokes (Pathfinding.m_tileTimeout),
		/// so its next try keeps the tiles there until they're built
		/// </summary>
		private const float NavmeshWait = 5f;

		/// <summary>
		/// How long after an item drops a try that finds no navmesh by it says nothing about it, in seconds (see
		/// DroppedBeforeNavmesh)
		/// </summary>
		internal const float FreshDropTime = 10f;

		/// <summary>
		/// Checks whether an item dropped only just now - within FreshDropTime - and has no navmesh within PickReach of
		/// it, as when a piece breaks and the vikings look at what it dropped before the game has built the ground it
		/// stood on into the navmesh again. Looking pokes the tile, so the game builds it
		/// </summary>
		/// <param name="view">The thing tried for</param>
		/// <returns>NavmeshNotRebuilt when it is, or null for anything else</returns>
		private string DroppedBeforeNavmesh(ZNetView view)
		{
			ItemDrop drop = view.GetComponent<ItemDrop>();
			if (drop == null || Pathfinding.instance == null || !DroppedJustNow(drop.GetTimeSinceSpawned()))
			{
				return(null);
			}
			return(NavmeshPoints.FindValidPoint(out Vector3 _, view.transform.position, PickReach, Pathfinding.AgentType.Humanoid) ? null : NavmeshNotRebuilt);
		}

		/// <summary>
		/// Checks whether an item dropped too lately for a missing navmesh by it to say anything about it (see
		/// DroppedBeforeNavmesh)
		/// </summary>
		/// <param name="lying">How long it has been lying, in seconds</param>
		/// <returns>True when it has lain less than FreshDropTime</returns>
		internal static bool DroppedJustNow(double lying)
		{
			return(lying < FreshDropTime);
		}

		/// <summary>
		/// Works out why a viking's failed try at a thing says nothing about the thing (see Avoid), the first of these
		/// that holds - the navmesh tiles within PickReach of the thing not built yet, which pokes them so the game
		/// builds them, or the viking stranded where it can't walk from, up on a roof or anywhere else off its navmesh,
		/// where it fails to get to everything, or held up in or at another house than the thing's (see
		/// HeldUpAtOtherHouse), as on its way out of its own, with the thing further than HeldUpHouseReach outside that
		/// house's walls, so something lying right by them, which it may be held up trying to reach, still counts - or
		/// shut in somewhere else it can't walk out of, like a pen, with the thing out where the village's open ground
		/// has a way to it (see ShutIn), so a thing shut in with it, like loot in the same pen, still counts
		/// </summary>
		/// <param name="thing">Where the thing stands</param>
		/// <returns>Why, for the log and the totals, or null when the try counts</returns>
		private string TryNotCounted(Vector3 thing)
		{
			if (Pathfinding.instance != null && !NavmeshPoints.TilesBuilt(thing, PickReach, Pathfinding.AgentType.Humanoid))
			{
				return(NavmeshNotBuilt);
			}
			if (OffItsNavmesh())
			{
				return("the viking off its navmesh");
			}
			if (HeldUpAtOtherHouse(thing, out VillagePaths.House held) && !Village.InHouse(held, thing, HeldUpHouseReach))
			{
				return("the viking held up at another house");
			}
			if (ShutIn() && WayToOpenGround(thing, village.RallyPoint()))
			{
				return("the viking shut in away from it");
			}
			return(null);
		}

		/// <summary>
		/// Whether the viking was shut in, and the frame that was worked out in (see ShutIn)
		/// </summary>
		private bool shutIn;
		private int shutInFrame = -1;

		/// <summary>
		/// Checks whether the viking stands in its village shut in where it can't walk out of - with no whole path from
		/// where it stands to the village's open ground (see Village.RallyPoint), as in a pen, or a house cut off by its
		/// shut door - worked out once a frame, since FindLoot can fail to reach several things in one look
		/// </summary>
		/// <returns>True when it does</returns>
		private bool ShutIn()
		{
			if (shutInFrame != Time.frameCount)
			{
				shutInFrame = Time.frameCount;
				Vector3 feet = transform.position;
				shutIn = (village != null && Pathfinding.instance != null && village.Contains(feet) && !WayToOpenGround(feet, village.RallyPoint()));
			}
			return(shutIn);
		}

		/// <summary>
		/// How far outside a house's walls a viking can be held up and still be held up at that house, as at its door,
		/// in meters (see HeldUpAtOtherHouse)
		/// </summary>
		private const float HeldUpHouseReach = 2f;

		/// <summary>
		/// Checks whether the viking stands in or at another house than the one a thing it couldn't get to stands in -
		/// within HeldUpHouseReach of the walls of a house (see Village.HouseAround), with the thing outside that house's
		/// walls - as when it's held up on its way out of its own house, so the thing itself isn't what kept it away
		/// </summary>
		/// <param name="thing">Where the thing stands</param>
		/// <param name="held">Given the house it stands in or at</param>
		/// <returns>True when it does</returns>
		private bool HeldUpAtOtherHouse(Vector3 thing, out VillagePaths.House held)
		{
			held = new VillagePaths.House();
			if (village == null || !village.HouseAround(transform.position, HeldUpHouseReach, out held))
			{
				return(false);
			}
			return(!Village.InHouse(held, thing, 0f));
		}

		/// <summary>
		/// Checks whether the viking can get within reach of something lying on the ground - the nearest point it can
		/// stand at is near enough, and it has a whole way there, or a way through a door, which can't be told until
		/// it's walked
		/// </summary>
		/// <remarks>
		/// A thing tucked against a rock or a wall can be further from where the viking can stand than it reaches, so
		/// walking at it would only press it against what's in the way
		/// </remarks>
		/// <param name="point">Where it lies</param>
		/// <param name="stand">Where the viking can stand to reach it</param>
		/// <returns>False when it can't get within reach</returns>
		private bool CanReach(Vector3 point, out Vector3 stand)
		{
			return(CanReach(point, out stand, out string _, out bool _));
		}

		/// <summary>
		/// Checks whether the viking can get within reach of something lying on the ground, saying why not when it can't
		/// (see CanReach)
		/// </summary>
		/// <param name="point">Where it lies</param>
		/// <param name="stand">Where the viking can stand to reach it</param>
		/// <param name="why">Why it can't, for the log, or null when it can - for a missing whole path, with how long ago
		/// the zones around were loaded in test or debug mode (see ZonesLoadedNote)</param>
		/// <param name="noPath">True when there's a spot near enough to stand at, and only the whole path there is
		/// missing</param>
		/// <returns>False when it can't get within reach</returns>
		private bool CanReach(Vector3 point, out Vector3 stand, out string why, out bool noPath)
		{
			stand = point;
			why = null;
			noPath = false;
			if (Pathfinding.instance == null)
			{
				return(true);
			}
			if (!NavmeshPoints.FindValidPoint(out stand, point, PickReach, Pathfinding.AgentType.Humanoid))
			{
				why = "no navmesh within " + PickReach.ToString("F1") + "m of it" + ((NavmeshPoints.TilesNotBuilt(point, PickReach, Pathfinding.AgentType.Humanoid) > 0) ? ", its tiles not built" : "");
				return(false);
			}
			if (Utils.DistanceXZ(stand, point) > PickReach)
			{
				why = "the nearest navmesh, at " + Coords.Of(stand, "F1") + ", is " + Utils.DistanceXZ(stand, point).ToString("F1") + "m from it";
				return(false);
			}
			if (VikingDoors.WayThroughDoor(humanoid, stand))
			{
				return(true);
			}
			if (!PathSearch.HavePath(transform.position, stand))
			{
				bool onMesh = NavmeshPoints.FindValidPoint(out Vector3 from, transform.position, 1f, Pathfinding.AgentType.Humanoid);
				why = "no whole path from the viking to " + Coords.Of(stand, "F1") + (onMesh ? "" : " - the viking isn't on the navmesh itself") + ((TestLog.On || Player.m_debugMode) ? " - " + ZonesLoadedNote(stand, "the spot's", true) : "");
				noPath = true;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// How many of the spots on the floor below loot, each in its reach, a path is searched for to before the viking
		/// leaves the loot alone (see FloorBelowLoot)
		/// </summary>
		private const int FloorPathTries = 2;

		/// <summary>
		/// Finds the spot on the floor below loot to pick it up from, when there's no way to the navmesh nearest it - as
		/// for a mead on a shelf, whose top has its own navmesh cut off from the floor. The viking has to reach the loot
		/// from the spot the way a player would (see ReachesFrom), so never through a floor, wall or roof, and the spot
		/// has to be on the same side of a city's walls, out of a fire's flames, and have a way to it. Paths cost the
		/// most, so they're searched for last, one spot a floor and no more than FloorPathTries
		/// </summary>
		/// <param name="view">The loot</param>
		/// <param name="nearest">The navmesh nearest it, which there's no way to</param>
		/// <param name="stand">Set to the spot, when there's one</param>
		/// <returns>False when there's none</returns>
		private bool FloorBelowLoot(ZNetView view, Vector3 nearest, out Vector3 stand)
		{
			stand = nearest;
			long start = PerfLog.Start();
			Vector3 lying = view.transform.position;
			Vector3 toward = Flat(transform.position - lying);
			bool found = false;
			int tries = 0;
			foreach (float floor in StandRules.LowerFloors(lying.y, ChestStandDrops, new List<float> { nearest.y }, StandRise))
			{
				foreach (Vector3 candidate in StandRules.RingSpots(lying, toward, floor))
				{
					if (!StandFloor(candidate, StandRise, out Vector3 spot) || LootInVillage(spot) != LootInVillage(lying) || FireSafety.ByFire(spot, 0f) || !ReachesFrom(EyesAt(spot), view.gameObject, null, false, out string _))
					{
						continue;
					}
					tries++;
					if (VikingDoors.WayThroughDoor(humanoid, spot) || PathSearch.HavePath(transform.position, spot))
					{
						stand = spot;
						found = true;
					}
					break;
				}
				if (found || tries >= FloorPathTries)
				{
					break;
				}
			}
			PerfLog.End(PerfLog.LifeGroup, "looking for the floor below loot", start);
			return(found);
		}

		/// <summary>
		/// How far past the spot CanReach found to stand at the viking reaches, in meters, so it reaches from wherever
		/// on that spot its walk ends
		/// </summary>
		private const float StandSlack = 0.3f;

		/// <summary>
		/// Works out how near the viking has to get to something lying on the ground to reach it - ItemReach for
		/// something on open ground, and just past the spot it can stand at for something tucked against a wall or a
		/// piece, which CanReach lets lie up to PickReach from that spot
		/// </summary>
		/// <param name="standOff">How far the spot it can stand at is from the thing, in meters</param>
		/// <returns>The distance, in meters</returns>
		internal static float ReachFromStand(float standOff)
		{
			return(Mathf.Max(ItemReach, Mathf.Min(standOff, PickReach) + StandSlack));
		}

		/// <summary>
		/// Notes in the log, in debug mode, that the viking leaves loot or a crop alone and why - for as long as Avoid set,
		/// so it's called after it
		/// </summary>
		/// <param name="view">The loot or crop</param>
		/// <param name="why">Why</param>
		/// <param name="kind">What the line starts with, saying what it's about</param>
		private void DebugAvoid(ZNetView view, string why, string kind = "Loot")
		{
			if (!Player.m_debugMode || view == null || !view.IsValid())
			{
				return;
			}
			float seconds = (avoided.TryGetValue(view.GetZDO().m_uid, out float until) ? until - Time.time : AvoidTime);
			Plugin.Log.LogInfo(kind + ": " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") leaves " + Utils.GetPrefabName(view.gameObject) + " at " + Coords.Of(view.transform.position, "F1") + " alone for " + seconds.ToString("F0") + "s - " + why);
		}

		/// <summary>
		/// Checks whether the viking's job takes it into pens - foraging, tending the fields, feeding the hens, petting a
		/// boar, slaughtering one, picking up loot, feeding a fire that stands in one, getting wood lying in one,
		/// repairing a piece it can only reach from inside one, building back a piece of a pen's fence with what it takes
		/// in hand, or shaking hands with someone in one or having its hand shaken there, the only things it goes into or
		/// stays in one for. Carrying loot to the chests isn't, since no chest stands in a pen
		/// </summary>
		/// <returns>True when it does</returns>
		private bool GoesIntoPens()
		{
			return(job is ForageJob || job is FarmJob || job is FeedJob || job is PetJob || (job is LootJob looting && looting.Fetching()) || job is FuelJob || (job is HuntJob hunt && hunt.Slaughters()) || (job is RepairJob repair && repair.InPen) || (job is RebuildJob rebuild && rebuild.IntoPen) || (job != null && inPenForWood) || Shaking());
		}

		/// <summary>
		/// Checks whether something lies in a pen, which the vikings keep out of - remembering the answer for
		/// PenCheckTime, since what lies on the ground doesn't move
		/// </summary>
		/// <param name="id">Its ZDO</param>
		/// <param name="point">Where it lies</param>
		/// <returns>True when it's in a pen</returns>
		private static bool InPen(ZDOID id, Vector3 point)
		{
			if (penChecks.TryGetValue(id, out KeyValuePair<bool, float> known) && Time.time < known.Value)
			{
				return(known.Key);
			}
			if (penChecks.Count > PenChecksMax)
			{
				penChecks.Clear();
			}
			bool inPen = Village.FencedIn(point);
			penChecks[id] = new KeyValuePair<bool, float>(inPen, Time.time + PenCheckTime);
			return(inPen);
		}

		/// <summary>
		/// Checks whether the viking is leaving a chest or loot alone after it couldn't get to it or gave up on it after
		/// failing again and again, or every viking is after they all gave up on it (see VillageGiveUps)
		/// </summary>
		/// <param name="id">The chest's or loot's ZDO</param>
		/// <returns>True while it is</returns>
		private bool Avoided(ZDOID id)
		{
			return((avoided.TryGetValue(id, out float until) && Time.time < until) || ownGiveUps.GivenUp(id, Time.time) || giveUps.GivenUp(id, Time.time));
		}

		/// <summary>
		/// Checks whether the viking is leaving a piece alone for repairing and clearing snow off, after it couldn't get
		/// to it for that work or it couldn't get to it at all (see Avoided)
		/// </summary>
		/// <param name="id">The piece's ZDO</param>
		/// <returns>True while it is</returns>
		private bool HammerAvoided(ZDOID id)
		{
			return((hammerAvoided.TryGetValue(id, out float until) && Time.time < until) || Avoided(id));
		}
	}
}
