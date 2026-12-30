using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The wood a viking gathers and stores - work that takes wood, the branches and wood on the ground near the village,
	/// and the chests it puts wood in and takes it from
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds work that takes wood - with a hammer that works (see HasHammer), the lowest missing piece whose other
		/// needs are at hand (see HasRebuildNeeds) and the village's training dummies when destroyed, then the
		/// village's fire or one of its gathering fires to stack, then one of its other fires that burn wood that's burnt
		/// down to half (see Village.OtherFires) to restock, but for a fire filled from the chests (see FilledFromChests) or
		/// waiting for a refinery to stop (see RefineryRooms.LeavesFire) - each part timed for the test log's PerfLog
		/// </summary>
		/// <returns>The job, or null when nothing needs it</returns>
		private Job FindWoodWork()
		{
			// A ward keeps the vikings from building in it, the same as it keeps out players it doesn't permit. The lowest
			// pieces go back first, so walls and roofs have what holds them up
			long start = PerfLog.Start();
			List<PieceRecord> missing = VillageRecords.Missing(village);
			missing.Sort((PieceRecord a, PieceRecord b) => a.Position.y.CompareTo(b.Position.y));
			start = PerfLog.Next(PerfLog.FindGroup, "wood: missing pieces", start);
			// With no more wood to get for now, it only builds back what the wood it carries is enough for, rather than
			// starting a piece it gives up on as soon as it looks for the rest of the wood
			bool moreWood = (Time.time >= noWoodUntil || FindWoodChest() != null);
			int carried = CarriedWood();
			start = PerfLog.Next(PerfLog.FindGroup, "wood: wood in the chests", start);
			// Building a piece back takes a hammer, while stacking a fire doesn't
			bool hammer = HasHammer();
			Job job = (hammer ? FirstRebuild(missing, moreWood, carried) : null);
			// The village's training dummies, destroyed, are built back like its pieces (see VillageTraining)
			if (job == null && hammer)
			{
				job = FirstRebuild(VillageTraining.Missing(village), moreWood, carried);
			}
			start = PerfLog.Next(PerfLog.FindGroup, "wood: pieces to build back", start);
			if (job != null)
			{
				return(job);
			}
			// A house razed to the ground goes back up once the rest of the village is whole, lowest pieces first - once
			// one of its pieces stands it's no longer in ruins, and the rest of it is built back with the others
			List<PieceRecord> ruins = VillageRecords.MissingInRuins(village);
			ruins.Sort((PieceRecord a, PieceRecord b) => a.Position.y.CompareTo(b.Position.y));
			start = PerfLog.Next(PerfLog.FindGroup, "wood: missing pieces", start);
			job = (hammer ? FirstRebuild(ruins, moreWood, carried) : null);
			start = PerfLog.Next(PerfLog.FindGroup, "wood: pieces to build back", start);
			if (job != null)
			{
				return(job);
			}
			foreach (Fireplace fire in village.GatherFires())
			{
				if (fire == null || IsFull(fire) || RefineryRooms.LeavesFire(fire))
				{
					continue;
				}
				long filledStart = PerfLog.Start();
				bool filled = FilledFromChests(fire);
				PerfLog.End(PerfLog.FindGroup, "wood: fires filled from the chests", filledStart);
				if (!filled && ClaimObject(fire.GetComponent<ZNetView>()))
				{
					job = new FuelJob(this, fire);
					break;
				}
			}
			PerfLog.End(PerfLog.FindGroup, "wood: fires to stack", start);
			if (job != null)
			{
				return(job);
			}
			// The village's other fires, like its houses' fire pits, are restocked once they burn down to half, so the
			// vikings aren't forever topping them up a piece at a time
			start = PerfLog.Start();
			foreach (Fireplace fire in village.OtherFires())
			{
				if (fire == null || !VillageLighting.Low(fire) || RefineryRooms.LeavesFire(fire) || FilledFromChests(fire))
				{
					continue;
				}
				if (ClaimObject(fire.GetComponent<ZNetView>()))
				{
					job = new FuelJob(this, fire);
					break;
				}
			}
			PerfLog.End(PerfLog.FindGroup, "wood: other fires to restock", start);
			return(job);
		}

		/// <summary>
		/// Finds the first of a list of missing pieces the viking takes on building back (see MayRebuild)
		/// </summary>
		/// <param name="records">The pieces, in the order they're built back</param>
		/// <param name="moreWood">Whether there's more wood to get</param>
		/// <param name="carried">How much wood the viking carries</param>
		/// <returns>The job building it back, with the piece claimed, or null when it takes on none</returns>
		private Job FirstRebuild(List<PieceRecord> records, bool moreWood, int carried)
		{
			foreach (PieceRecord record in records)
			{
				if (MayRebuild(record, moreWood, carried))
				{
					return(new RebuildJob(this, record, false));
				}
			}
			return(null);
		}

		/// <summary>
		/// How long a viking leaves a missing piece of a pen's fence out of the work it does first after its walk there
		/// failed, in seconds - it's still built back in its turn with the rest of the missing pieces
		/// </summary>
		private const float PenFenceAvoidTime = 300f;

		/// <summary>
		/// The missing pieces of pens' fences the viking's walk to failed, by RecordKey, and until when it leaves them out
		/// of the work it does first, in Time.time seconds (see FindPenFenceWork)
		/// </summary>
		private readonly Dictionary<Vector3Int, float> penFenceAvoided = new Dictionary<Vector3Int, float>();

		/// <summary>
		/// Finds a missing piece of one of the village's pens' fences, walls or gates to build back, ahead of the loot and
		/// the rest of the chores, since the gap lets the pen's animals out - the lowest first, leaving out one whose walk
		/// failed in the last PenFenceAvoidTime, the way the other missing pieces are taken on (see FindWoodWork), and left
		/// to a free NPC viking first (see NPCFirst)
		/// </summary>
		/// <returns>The job, or null when no pen's fence is missing a piece the viking can build back, it has no hammer
		/// that works, or it's left to an NPC viking</returns>
		private Job FindPenFenceWork()
		{
			if (village == null || village.Pens.Count == 0 || !HasHammer() || (Time.time < noWoodUntil && CarriedWood() <= 0 && FindWoodChest() == null))
			{
				return(null);
			}
			List<PieceRecord> missing = VillageRecords.Missing(village).FindAll((PieceRecord record) => PenOf(record) != null);
			if (missing.Count == 0)
			{
				return(null);
			}
			missing.Sort((PieceRecord a, PieceRecord b) => a.Position.y.CompareTo(b.Position.y));
			bool moreWood = (Time.time >= noWoodUntil || FindWoodChest() != null);
			int carried = CarriedWood();
			foreach (PieceRecord record in missing)
			{
				if (penFenceAvoided.TryGetValue(RecordKey(record), out float until) && Time.time < until)
				{
					continue;
				}
				if (!MayRebuild(record, moreWood, carried))
				{
					continue;
				}
				// Like the rest of the rebuilding, it's left to a free NPC viking first
				Job job = NPCFirst(new RebuildJob(this, record, false), "Wood");
				if (job != null && (TestLog.On || Player.m_debugMode))
				{
					Plugin.Log.LogInfo("Rebuild: " + TestLog.Name(humanoid, "F1") + " builds back the " + RecordName(record) + " at " + Coords.Of(record.Position, "F1") + " in the fence of the " + PenOf(record).Animal + " pen, ahead of its other work");
				}
				return(job);
			}
			return(null);
		}

		/// <summary>
		/// Notes that the viking didn't build back a missing piece it set out to - its walk there failed, or it dropped the
		/// job to get out of a pen - so a piece of a pen's fence is left out of the work it does first for PenFenceAvoidTime
		/// (see FindPenFenceWork), counting it by why
		/// </summary>
		/// <param name="record">The piece</param>
		/// <param name="escaped">True when it dropped the job to get out of a pen, rather than failing to get there</param>
		private void NoteRebuildStuck(PieceRecord record, bool escaped)
		{
			FarmPens.Pen pen = PenOf(record);
			if (pen == null)
			{
				return;
			}
			penFenceAvoided[RecordKey(record)] = Time.time + PenFenceAvoidTime;
			TestLog.Count("Pen fence pieces left for a while, by why", (escaped ? "got out of a pen first" : "couldn't get to it"));
			if (TestLog.On || Player.m_debugMode)
			{
				string what = (escaped ? " got out of a pen before building back the " : " couldn't get to the ");
				Plugin.Log.LogInfo("Rebuild: " + TestLog.Name(humanoid, "F1") + what + RecordName(record) + " at " + Coords.Of(record.Position, "F1") + " in the fence of the " + pen.Animal + " pen, leaving it to its turn with the other missing pieces for " + PenFenceAvoidTime.ToString("F0") + "s");
			}
		}

		/// <summary>
		/// The missing pieces the viking's walk to failed, by RecordKey, and until when it leaves them alone, in Time.time
		/// seconds (see NoteRebuildMissed)
		/// </summary>
		private readonly Dictionary<Vector3Int, float> rebuildAvoided = new Dictionary<Vector3Int, float>();

		/// <summary>
		/// Notes the viking's failed walk to a missing piece it set out to build back. The viking leaves it alone for
		/// AvoidTime, so its tries are spread out and it gets on with something else between them. The try counts for the
		/// viking itself and for the village, whose vikings all leave it alone for longer once enough of them have failed,
		/// the way Avoid does for what stands (see VillageGiveUps) - unless the walk was kept inside where its profession
		/// keeps it (see CityRefuses), or the try says nothing about the piece (see TryNotCounted)
		/// </summary>
		/// <param name="record">The piece</param>
		private void NoteRebuildMissed(PieceRecord record)
		{
			DropExpired(rebuildAvoided);
			rebuildAvoided[RecordKey(record)] = Time.time + AvoidTime;
			if (cityRefused)
			{
				return;
			}
			string name = RecordName(record);
			TestLog.Count("Couldn't reach, by job", LogJobName());
			TestLog.Count("Couldn't reach, by thing", "missing " + name);
			string notCounted = TryNotCounted(record.Position);
			if (notCounted != null)
			{
				TestLog.Count("Tries not counted for the village, " + notCounted, "missing " + name);
				return;
			}
			Vector3Int spot = RecordKey(record);
			ZDOID me = nview.GetZDO().m_uid;
			ownGiveUps.Prune(Time.time);
			float own = ownGiveUps.Fail(spot, me, Time.time);
			if (own > 0f)
			{
				TestLog.Count("Given up on by a viking alone", "missing " + name);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Given up: " + LogName() + " (" + LogJobName() + ") leaves the missing " + name + " at " + Coords.Of(record.Position, "F1") + " alone for " + (own / 60f).ToString("F0") + " minutes, after " + VillageGiveUps.Tries + " tries of its own failed to reach it");
				}
			}
			if (Time.time >= nextGiveUpPrune)
			{
				nextGiveUpPrune = Time.time + GiveUpPruneInterval;
				giveUps.Prune(Time.time);
			}
			float shared = giveUps.Fail(spot, me, Time.time);
			if (shared <= 0f)
			{
				return;
			}
			TestLog.Count("Given up on by every viking", "missing " + name);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Given up: the vikings leave the missing " + name + " at " + Coords.Of(record.Position, "F1") + " alone for " + (shared / 60f).ToString("F0") + " minutes, after " + VillageGiveUps.Tries + " tries by " + VillageGiveUps.Vikings + " or more of them failed to reach it - the last by " + LogName() + " (" + LogJobName() + ")");
			}
		}

		/// <summary>
		/// Checks whether the viking leaves a missing piece alone, after its last walk there failed, or it or every viking
		/// gave up on building it back (see NoteRebuildMissed)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True while it does</returns>
		private bool RebuildGivenUp(PieceRecord record)
		{
			Vector3Int spot = RecordKey(record);
			return((rebuildAvoided.TryGetValue(spot, out float until) && Time.time < until) || ownGiveUps.GivenUp(spot, Time.time) || giveUps.GivenUp(spot, Time.time));
		}

		/// <summary>
		/// Finds the village's pen whose fence, wall or gate a noted piece is part of (see FarmPens.OnFence)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>The pen, or null when it's part of none</returns>
		private FarmPens.Pen PenOf(PieceRecord record)
		{
			return(village.Pens.Find((FarmPens.Pen pen) => FarmPens.OnFence(pen, record.Position)));
		}

		/// <summary>
		/// Names a noted piece, for the log and the village's goal (see VillageRecords.NameOf)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>The name, or "piece" when it isn't known</returns>
		private static string RecordName(PieceRecord record)
		{
			return(VillageRecords.NameOf(record) ?? "piece");
		}

		/// <summary>
		/// Checks whether the viking takes on building back a missing piece - with the wood for it to get, or enough
		/// carried when there's none to get for now, in a city where its profession lets it walk (see CityReaches), with
		/// no enemy near it that keeps the viking off it (see AvoidsWorkAt), not given up on (see RebuildGivenUp), what it
		/// takes besides wood at hand (see HasRebuildNeeds), outside any ward, and claiming it from the other vikings -
		/// however heavy what it takes is (see RebuildJob)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <param name="moreWood">Whether there's more wood to get</param>
		/// <param name="carried">How much wood the viking carries</param>
		/// <returns>True when it does, with the piece claimed</returns>
		private bool MayRebuild(PieceRecord record, bool moreWood, int carried)
		{
			return((moreWood || carried >= record.Wood) && CityReaches(record.Position) && !AvoidsWorkAt(record.Position) && !RebuildGivenUp(record) && HasRebuildNeeds(record) && !Warded(record.Position) && ClaimWork(RecordKey(record)));
		}

		/// <summary>
		/// Checks whether what a missing piece takes to build back besides its wood is at hand (see HasBuildNeeds) - a
		/// village short of something works toward it ahead of its gear (see RebuildStep)
		/// </summary>
		/// <param name="record">The piece</param>
		/// <returns>True when it is, or the piece takes nothing besides wood</returns>
		private bool HasRebuildNeeds(PieceRecord record)
		{
			return(HasBuildNeeds(PieceCosts.OthersOf(record.Prefab, record.Skin), PieceCosts.BossDropsOf(record.Prefab, record.Skin)));
		}

		/// <summary>
		/// Checks whether what a piece takes to build besides its wood is at hand - the rest of what it's built from
		/// carried by the viking or in the village's chests, enough of each, and its boss drops in the village's hidden
		/// store (see PieceCosts)
		/// </summary>
		/// <param name="others">What it takes from the chests, each item's prefab name and how many</param>
		/// <param name="bossDrops">The boss drops it takes, each drop's prefab name and how many</param>
		/// <returns>True when they are</returns>
		private bool HasBuildNeeds(List<KeyValuePair<string, int>> others, List<KeyValuePair<string, int>> bossDrops)
		{
			List<Container> chests = null;
			foreach (KeyValuePair<string, int> need in others)
			{
				if (CarriedCraft(need.Key) >= need.Value)
				{
					continue;
				}
				if (chests == null)
				{
					chests = UsableChests().FindAll((Container chest) => !Avoided(chest.m_nview.GetZDO().m_uid));
				}
				if (CraftStock(need.Key, chests) < need.Value)
				{
					return(false);
				}
			}
			foreach (KeyValuePair<string, int> need in bossDrops)
			{
				if (BossStore.Count(village, need.Key) < need.Value)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds a missing piece of the village, in ruins or not, that takes an item to build back besides its wood (see
		/// PieceCosts.OthersOf) - looked for only when the item is one that some missing piece takes (see
		/// NeededToRebuild), since listing the missing pieces reads every noted piece
		/// </summary>
		/// <param name="item">The item</param>
		/// <param name="needing">Set to the piece, when one takes it</param>
		/// <returns>False when none takes it</returns>
		private bool PieceNeeding(ItemDrop.ItemData item, out PieceRecord needing)
		{
			needing = default(PieceRecord);
			string name = PrefabNames.Of(item);
			if (!NeededToRebuild(item))
			{
				return(false);
			}
			System.Predicate<PieceRecord> takes = (PieceRecord record) => PieceCosts.OthersOf(record.Prefab, record.Skin).Exists((KeyValuePair<string, int> need) => need.Key == name);
			foreach (List<PieceRecord> missing in new[] { MissingSpecial(village), VillageRecords.Missing(village), VillageRecords.MissingInRuins(village) })
			{
				int index = missing.FindIndex(takes);
				if (index >= 0)
				{
					needing = missing[index];
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the village's missing pieces that aren't noted among the rest, as they're built back on their own - its
		/// fire (see Village.FireRecord) and its training dummies (see VillageTraining)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The pieces, empty when none is missing</returns>
		private static List<PieceRecord> MissingSpecial(Village village)
		{
			List<PieceRecord> missing = new List<PieceRecord>();
			if (village.FireMissing(out PieceRecord fire))
			{
				missing.Add(fire);
			}
			missing.AddRange(VillageTraining.Missing(village));
			return(missing);
		}

		/// <summary>
		/// How long the items a village's missing pieces take are kept before they're listed again, in seconds (see
		/// RebuildMaterials)
		/// </summary>
		private const float RebuildMaterialsKeep = 10f;

		/// <summary>
		/// The items each village's missing pieces take to build back besides their wood, by the village's ZDO, with
		/// when they were listed, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, HashSet<string>>> rebuildMaterials = new Dictionary<ZDOID, KeyValuePair<float, HashSet<string>>>();

		/// <summary>
		/// Checks whether a missing piece of the village takes an item to build back besides its wood, like a barrel's
		/// hoop while one of its barrels is down, or the stone of a pyre - asked of every item lying about the village,
		/// so the items its missing pieces take are listed only every RebuildMaterialsKeep seconds
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when one does</returns>
		private bool NeededToRebuild(ItemDrop.ItemData item)
		{
			string name = PrefabNames.Of(item);
			if (village == null || village.Zdo == null || !PieceCosts.IsMaterial(name))
			{
				return(false);
			}
			return(RebuildMaterials(village).Contains(name));
		}

		/// <summary>
		/// Lists the items a village's missing pieces, in ruins or not, take to build back besides their wood, listed
		/// again once the last list is RebuildMaterialsKeep seconds old
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The items' prefab names</returns>
		private static HashSet<string> RebuildMaterials(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (rebuildMaterials.TryGetValue(id, out KeyValuePair<float, HashSet<string>> kept) && Time.time - kept.Key < RebuildMaterialsKeep)
			{
				return(kept.Value);
			}
			HashSet<string> items = new HashSet<string>();
			foreach (List<PieceRecord> missing in new[] { MissingSpecial(village), VillageRecords.Missing(village), VillageRecords.MissingInRuins(village) })
			{
				foreach (PieceRecord record in missing)
				{
					foreach (KeyValuePair<string, int> need in PieceCosts.OthersOf(record.Prefab, record.Skin))
					{
						items.Add(need.Key);
					}
				}
			}
			rebuildMaterials[id] = new KeyValuePair<float, HashSet<string>>(Time.time, items);
			return(items);
		}

		/// <summary>
		/// Keeps loot the viking carries that a missing piece takes to build back, like a barrel's hoop, when no chest has
		/// room for it - carried for building the piece back from then on (see HasRebuildNeeds), rather than carried out
		/// of the village and dropped. Building it back puts it to use, and a job that ends with it unused hands it back
		/// as loot (see ReturnCraft), which is kept again while the piece is still missing
		/// </summary>
		/// <param name="item">The loot</param>
		/// <returns>False when no missing piece takes it, and it's left as loot</returns>
		private bool KeepForRebuild(ItemDrop.ItemData item)
		{
			if (!PieceNeeding(item, out PieceRecord needing))
			{
				return(false);
			}
			item.m_customData[VikingItems.CarryKey] = CarryCraft;
			humanoid.GetInventory().Changed();
			TestLog.Count("Kept to build back, with no chest for it", TestLog.ItemName(item), item.m_stack);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Rebuild: " + TestLog.Name(humanoid, "F1") + " keeps " + ((item.m_stack > 1) ? item.m_stack + " " : "") + TestLog.ItemName(item) + " to build back the " + RecordName(needing) + " at " + Coords.Of(needing.Position, "F1") + " - no chest has room for it");
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the viking carries something a missing piece takes to build back besides its wood, like a
		/// barrel's hoop it kept (see KeepForRebuild), so it builds the piece back itself rather than leaving it to an
		/// NPC viking, who can't use what it carries
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CarriesRebuildNeed()
		{
			return(humanoid.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => IsCarriedFor(item, CarryCraft) && item.m_dropPrefab != null && NeededToRebuild(item)));
		}

		/// <summary>
		/// Finds the chest to stock with wood among the village's chests the viking may use with room for more - one with
		/// an unfinished stack of wood to top up first, so the wood fills a stack before it's spread over new ones (see
		/// NearestStacking). A city's chests are never stocked this way, since no branches lie in the Plains - its wood
		/// comes from its quests for it (see CityNeeds.WantsWood)
		/// </summary>
		/// <returns>The chest, or null in a city or when none has room</returns>
		private Container FindStockChest()
		{
			ItemDrop.ItemData plain = ItemOf("Wood");
			if (plain == null || village.IsCity())
			{
				return(null);
			}
			return(NearestStacking(UsableChests().FindAll((Container chest) => ChestRoom(chest, plain, null) > 0), plain, CarryMax));
		}

		/// <summary>
		/// Checks whether a chest is a city's own wood chest - keeping wood by its share, like the Storage Hall's, and not
		/// only as overflow
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private static bool WoodStoreChest(Container chest)
		{
			CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
			return(keeps != null && System.Array.Exists(keeps, (CityChests.Kept kept) => kept.Item == "Wood" && kept.Count == 0 && !kept.Overflow));
		}

		/// <summary>
		/// Finds the job stocking the chests with wood for a stranded village in the Meadows (see Stranded), where wood
		/// lies about to gather - while no other viking of the village is stocking them and there's wood near it
		/// </summary>
		/// <returns>The job, or null when the village isn't in the Meadows, another is at it, or there's no wood about</returns>
		private Job FindStrandedStockWork()
		{
			if (VillageCooking.VillageBiome(village) != ResourceBook.Meadows || OtherDoing(StockingKey) || FindWood() == null)
			{
				return(null);
			}
			Container store = FindStockChest();
			return((store != null) ? new StockJob(this, store) : null);
		}

		/// <summary>
		/// Puts the wood the viking carries in a chest it has reached, as much as the chest may hold
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>How much it put in</returns>
		private int PutWood(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			Inventory inventory = humanoid.GetInventory();
			int put = 0;
			foreach (ItemDrop.ItemData carried in inventory.m_inventory.FindAll((ItemDrop.ItemData held) => IsCarriedFor(held, CarryWood)))
			{
				int amount = Mathf.Min(carried.m_stack, ChestRoom(chest, carried, null));
				if (amount <= 0)
				{
					continue;
				}
				ItemDrop.ItemData item = carried.Clone();
				item.m_customData.Remove(VikingItems.CarryKey);
				item.m_equipped = false;
				item.m_stack = amount;
				if (!store.AddItem(item))
				{
					break;
				}
				inventory.RemoveItem(carried, amount);
				put += amount;
			}
			if (put > 0)
			{
				chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			}
			return(put);
		}

		/// <summary>
		/// Finds the nearest of the village's chests the viking may use that has wood in it - one with an unfinished stack
		/// of wood first, so the wood left stays in full stacks
		/// </summary>
		/// <returns>The chest, or null when none has</returns>
		private Container FindWoodChest()
		{
			List<Container> stocked = UsableChests().FindAll((Container chest) => ChestWood(chest) > 0);
			Container unfinished = Nearest(stocked.FindAll((Container chest) => chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData stored) => IsWoodItem(stored) && stored.m_stack < stored.m_shared.m_maxStackSize)));
			return((unfinished != null) ? unfinished : Nearest(stocked));
		}

		/// <summary>
		/// Finds the chest nearest the viking
		/// </summary>
		/// <param name="chests">The chests</param>
		/// <returns>The nearest, or null when there are none</returns>
		private Container Nearest(List<Container> chests)
		{
			Container nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Container chest in chests)
			{
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = chest;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether an item in a chest is wood
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsWoodItem(ItemDrop.ItemData item)
		{
			return(item != null && item.m_dropPrefab != null && WoodItems.Contains(PrefabNames.Of(item.m_dropPrefab)));
		}

		/// <summary>
		/// Counts the wood in a chest
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>The wood, of every kind</returns>
		private static int ChestWood(Container chest)
		{
			int wood = 0;
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (IsWoodItem(item))
				{
					wood += item.m_stack;
				}
			}
			return(wood);
		}

		/// <summary>
		/// Takes wood from a chest the viking has reached, as much as it needs and can carry, from its smallest stack first
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="wanted">How much it needs</param>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it (see WoodRoom)</param>
		/// <returns>How much it took</returns>
		private int TakeWood(Container chest, int wanted, int load, int laden)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int taken = 0;
			// The smallest stack is used up first, so the wood left stays in full stacks
			List<ItemDrop.ItemData> stacks = store.m_inventory.FindAll((ItemDrop.ItemData stored) => IsWoodItem(stored));
			stacks.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => a.m_stack.CompareTo(b.m_stack));
			foreach (ItemDrop.ItemData item in stacks)
			{
				if (taken >= wanted)
				{
					break;
				}
				int took = AddWood(item, Mathf.Min(wanted - taken, item.m_stack), load, laden);
				if (took <= 0)
				{
					break;
				}
				store.RemoveItem(item, took);
				taken += took;
			}
			if (taken > 0)
			{
				chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			}
			return(taken);
		}

		/// <summary>
		/// Finds the nearest wood near the village that no other viking is after - a branch, or wood lying on the
		/// ground - only in the village while the viking may not leave it (see MayLeave), and none out past where danger
		/// turned it back while the danger is still there (see LeftForDanger)
		/// </summary>
		/// <returns>The branch or wood, or null when there's none</returns>
		private ZNetView FindWood()
		{
			float reach = (MayLeave() ? WoodReach : 0f);
			bool dangerStays = TurnedBackDangerStays();
			ZNetView nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (ZNetView view in LoadedWood())
			{
				if (!IsWood(view) || village.DistanceOutside(view.transform.position) > reach)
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
				Vector3 lying = view.transform.position;
				float distance = Vector3.Distance(lying, transform.position);
				if (distance < nearestDistance && (village.Contains(lying) || (!(dangerStays && LeftForDanger(lying)) && !DangerNear(lying))))
				{
					nearest = view;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Goes through the loaded objects that can be wood the viking gathers (see IsWood) - the items on the ground,
		/// the vikings' tombstones and the branches
		/// </summary>
		/// <returns>Their objects, leaving out those destroyed since they were listed (see ListLoaded)</returns>
		private static IEnumerable<ZNetView> LoadedWood()
		{
			foreach (ItemDrop drop in LoadedDrops())
			{
				ZNetView view = ((drop != null) ? drop.m_nview : null);
				if (view != null && view.IsValid() && view.GetZDO().GetPrefab() != BranchHash)
				{
					yield return(view);
				}
			}
			foreach (Container grave in LoadedGraves())
			{
				ZNetView view = ((grave != null) ? grave.m_nview : null);
				if (view != null && view.IsValid())
				{
					yield return(view);
				}
			}
			foreach (Pickable pickable in LoadedPickables())
			{
				ZNetView view = ((pickable != null) ? pickable.m_nview : null);
				if (view != null && view.IsValid() && view.GetZDO().GetPrefab() == BranchHash)
				{
					yield return(view);
				}
			}
		}

		/// <summary>
		/// Checks whether an object is wood the viking can gather - a branch that hasn't been picked, wood lying on the
		/// ground, or a viking's tombstone with wood in it that no player has open
		/// </summary>
		/// <param name="view">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsWood(ZNetView view)
		{
			if (!view.IsValid())
			{
				return(false);
			}
			Container grave = GraveOf(view);
			if (grave != null)
			{
				return(GraveWood(grave) != null);
			}
			if (view.GetZDO().GetPrefab() == BranchHash)
			{
				Pickable branch = view.GetComponent<Pickable>();
				return(branch != null && !branch.GetPicked());
			}
			ItemDrop drop = view.GetComponent<ItemDrop>();
			return(drop != null && drop.m_itemData != null && drop.m_itemData.m_dropPrefab != null && WoodItems.Contains(PrefabNames.Of(drop.m_itemData.m_dropPrefab)));
		}

		/// <summary>
		/// Gathers wood the viking has reached into its inventory - picking a branch, or picking up as much of the wood
		/// on the ground, or of a stack of it in a viking's tombstone, as it can carry, leaving the rest
		/// </summary>
		/// <param name="view">The branch, wood or tombstone</param>
		/// <param name="load">The most wood it carries (see WoodLoad)</param>
		/// <param name="laden">How much wood it carries however laden that leaves it (see WoodRoom)</param>
		/// <returns>How much wood it gathered</returns>
		private int GatherWood(ZNetView view, int load, int laden)
		{
			if (view == null || !IsWood(view))
			{
				return(0);
			}
			Pickable branch = view.GetComponent<Pickable>();
			if (branch != null)
			{
				ItemDrop.ItemData picked = ItemOf((branch.m_itemPrefab != null) ? branch.m_itemPrefab.name : "Wood");
				if (picked == null || WoodRoom(picked, load, laden) <= 0 || !PickBranch(branch))
				{
					return(0);
				}
				return(AddWood(picked, 1, load, laden));
			}
			Container grave = GraveOf(view);
			ItemDrop drop = view.GetComponent<ItemDrop>();
			if ((grave == null && drop == null) || !OwnItem(view))
			{
				return(0);
			}
			ItemDrop.ItemData wood = ((grave != null) ? GraveWood(grave) : TakingOf(view, null));
			if (wood == null)
			{
				return(0);
			}
			int taken = AddWood(wood, wood.m_stack, load, laden);
			if (taken <= 0)
			{
				return(0);
			}
			TakeLying(view, wood, taken);
			return(taken);
		}

		/// <summary>
		/// Finds a stack of wood in a viking's tombstone that no player has open, which the viking gathers as it would
		/// the same stack lying on the ground
		/// </summary>
		/// <param name="grave">The tombstone's chest</param>
		/// <returns>The stack, or null when there's none</returns>
		private static ItemDrop.ItemData GraveWood(Container grave)
		{
			return(GraveOpen(grave) ? null : GraveThings(grave).Find((ItemDrop.ItemData item) => IsWoodItem(item)));
		}

		/// <summary>
		/// Picks up a branch the viking has reached, the same as a player picking it, so it grows back as usual - the
		/// viking keeps the wood rather than dropping it
		/// </summary>
		/// <param name="branch">The branch</param>
		/// <returns>False when it was already gone</returns>
		private static bool PickBranch(Pickable branch)
		{
			if (branch == null || branch.GetPicked() || branch.m_nview == null || !branch.m_nview.IsValid())
			{
				return(false);
			}
			branch.m_pickEffector.Create(branch.transform.position, Quaternion.identity);
			branch.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", true);
			TestLog.Count("Work done", "branches picked up");
			return(true);
		}
	}
}
