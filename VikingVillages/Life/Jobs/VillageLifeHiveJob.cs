using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Building a beehive (see HiveJob), and taking the honey from the village's hives
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a beehive for the viking to build - when it has a hammer that works (see HasHammer), the village's biome
		/// keeps them (see VillageHives.AllowedIn),
		/// it has fewer than VillageHives.HivesMax, no other
		/// viking is building one, there's a queen bee it carries or can take from a chest, wood it can get, and a spot
		/// for one
		/// </summary>
		/// <returns>The job, or null when there's no hive to build</returns>
		private Job FindHiveWork()
		{
			if (!HasHammer() || !VillageHives.AllowedIn(VillageCooking.VillageBiome(village)) || OtherDoing(HiveKey) || VillageHives.Count(village) >= VillageHives.HivesMax)
			{
				return(null);
			}
			int wood = VillageHives.WoodCost();
			ItemDrop.ItemData queen = ItemOf(VillageHives.QueenBeePrefab);
			if (wood < 0 || queen == null || (CarriedLootOf(queen) <= 0 && FindQueenChest() == null))
			{
				return(null);
			}
			if (Time.time < noWoodUntil && CarriedWood() < wood && FindWoodChest() == null)
			{
				return(null);
			}
			if (!VillageHives.FindSpot(village, out Vector3 spot, out Quaternion rotation))
			{
				return(null);
			}
			return(new HiveJob(this, spot, rotation, wood));
		}

		/// <summary>
		/// Finds the nearest of the village's chests with a queen bee in it, leaving out those the viking couldn't get to
		/// </summary>
		/// <returns>The chest, or null when there's none</returns>
		private Container FindQueenChest()
		{
			Container nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Container chest in UsableChests())
			{
				if (Avoided(chest.m_nview.GetZDO().m_uid) || QueenIn(chest) == null)
				{
					continue;
				}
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
		/// Finds a queen bee in a chest
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>The queen bee's stack, or null when there's none</returns>
		private static ItemDrop.ItemData QueenIn(Container chest)
		{
			return(chest.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == VillageHives.QueenBeePrefab));
		}

		/// <summary>
		/// Takes a queen bee out of a chest the viking has reached, to carry
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when there was none, or it couldn't be used or carried</returns>
		private bool TakeQueen(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			ItemDrop.ItemData queen = QueenIn(chest);
			if (queen == null || Carry(queen, 1, CarryLoot) <= 0)
			{
				return(false);
			}
			chest.GetInventory().RemoveItem(queen, 1);
			chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
			return(true);
		}

		/// <summary>
		/// Uses up a queen bee the viking carries
		/// </summary>
		/// <returns>False when it carries none</returns>
		private bool UseQueen()
		{
			ItemDrop.ItemData carried = humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && item.m_dropPrefab.name == VillageHives.QueenBeePrefab);
			if (carried == null)
			{
				return(false);
			}
			UseCarried(carried, 1);
			return(true);
		}

		/// <summary>
		/// Building a beehive by day - taking a queen bee from a chest when it carries none, getting the wood, then
		/// walking to the hive's spot and hammering it together, using up the queen bee and the wood. One viking builds a
		/// hive at a time
		/// </summary>
		private class HiveJob : Job
		{
			private readonly Vector3 spot;
			private readonly Quaternion rotation;
			private readonly int wood;
			private Container chest;
			private float takeAt = -1f;
			private WoodRun run;
			private HammerWork work;
			private float nextRenew;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="where">Where the hive goes, on the ground</param>
			/// <param name="facing">Which way it faces</param>
			/// <param name="cost">The wood it takes</param>
			public HiveJob(VillageLife owner, Vector3 where, Quaternion facing, int cost) : base(owner)
			{
				spot = where;
				rotation = facing;
				wood = cost;
				work = new HammerWork(owner, RebuildSwings);
			}

			/// <summary>
			/// Marks the viking as building a hive, so no other viking starts one
			/// </summary>
			public override void Begin()
			{
				life.SetDoing(HiveKey, true);
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Build beehive at " + Coords.Of(spot));
			}

			/// <summary>
			/// Gets the queen bee and the wood, then builds the hive
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's built, or it can't be - there's no queen bee, wood or room left, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.SetDoing(HiveKey, true);
				}
				ItemDrop.ItemData queen = ItemOf(VillageHives.QueenBeePrefab);
				if (queen == null)
				{
					return(true);
				}
				if (life.CarriedLootOf(queen) <= 0)
				{
					return(FetchQueen(dt));
				}
				if (!life.HaveWood(wood, ref run, dt, out bool done))
				{
					return(done);
				}
				if (!work.Tick(dt, spot))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						return(true);
					}
					return(false);
				}
				// Someone may have built or dropped something there while it was getting the wood
				if (VillageHives.HasRoom(life.village, spot, rotation) && life.CarriedWood() >= wood && life.UseQueen())
				{
					life.UseWood(wood);
					VillageHives.Build(life.village, spot, rotation);
				}
				return(true);
			}

			/// <summary>
			/// Walks to the nearest chest with a queen bee and takes one
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when there's no queen bee to be had, which ends the job</returns>
			private bool FetchQueen(float dt)
			{
				if (chest == null || !life.Usable(chest) || QueenIn(chest) == null)
				{
					chest = life.FindQueenChest();
					takeAt = -1f;
					if (chest == null)
					{
						return(true);
					}
				}
				if (takeAt >= 0f)
				{
					if (Time.time < takeAt)
					{
						return(false);
					}
					takeAt = -1f;
					if (!life.TakeQueen(chest))
					{
						chest = null;
					}
					return(false);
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
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				chest.m_openEffects.Create(chest.transform.position, chest.transform.rotation);
				takeAt = Time.time + ReachTime;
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
			/// Lets go of the wood it was after and its mark as the one building a hive
			/// </summary>
			public override void End()
			{
				if (run != null)
				{
					run.Release();
				}
				life.SetDoing(HiveKey, false);
			}
		}

		/// <summary>
		/// A beehive with honey in it that FindHive passed over, and why, for the log
		/// </summary>
		private struct PassedHive
		{
			public ZDOID Id;
			public Vector3 Position;
			public int Level;
			public bool Ripe;
			public bool PackFull;
			public string Why;
		}

		/// <summary>
		/// Works out how much honey makes a beehive ripe - one short of full, since a full hive makes no more until its
		/// honey is taken, or two short on the Harvest Festival's day, when it would fill before the next day's round
		/// </summary>
		/// <param name="maxHoney">The most honey the hive holds</param>
		/// <param name="festival">Whether it's the Harvest Festival's day (see FestivalToday)</param>
		/// <returns>The honey it's ripe at, at least 1</returns>
		internal static int RipeAt(int maxHoney, bool festival)
		{
			return(Mathf.Max(1, maxHoney - (festival ? 2 : 1)));
		}

		/// <summary>
		/// Checks whether a beehive is taken before the best one found so far - a ripe hive before one that isn't, then
		/// the nearer
		/// </summary>
		/// <param name="ripe">Whether the hive is ripe (see RipeAt)</param>
		/// <param name="distance">How far it is</param>
		/// <param name="bestRipe">Whether the best one so far is ripe</param>
		/// <param name="bestDistance">How far the best one so far is, float.MaxValue when there's none</param>
		/// <returns>True when it's taken first</returns>
		internal static bool TakenBefore(bool ripe, float distance, bool bestRipe, float bestDistance)
		{
			if (ripe != bestRipe && bestDistance < float.MaxValue)
			{
				return(ripe);
			}
			return(distance < bestDistance);
		}

		/// <summary>
		/// Finds the beehive built in the village to take the honey from next - a ripe one first (see RipeAt), then the
		/// nearest - with honey in it that no other viking is after, that the viking has room to carry the honey of and
		/// one of the village's chests has room for
		/// </summary>
		/// <param name="ripeOnly">True to look only at ripe hives</param>
		/// <param name="passed">Filled with the hives with honey in them it passed over and why, or null to leave
		/// them out, which skips the checks on a hive that wouldn't come before the best one found</param>
		/// <returns>The beehive, or null when there's none</returns>
		private Beehive FindHive(bool ripeOnly = false, List<PassedHive> passed = null)
		{
			List<Container> chests = UsableChests();
			if (chests.Count == 0 && passed == null)
			{
				return(null);
			}
			Beehive best = null;
			bool bestRipe = false;
			float bestDistance = float.MaxValue;
			bool festival = FestivalToday();
			foreach (Beehive hive in LoadedHives())
			{
				ZNetView view = ((hive != null) ? hive.m_nview : null);
				if (view == null || !view.IsValid() || !village.OwnsPiece(view.transform.position))
				{
					continue;
				}
				ZDOID id = view.GetZDO().m_uid;
				int level = hive.GetHoneyLevel();
				bool ripe = (level >= RipeAt(hive.m_maxHoney, festival));
				if (hive.m_honeyItem == null || level <= 0 || (ripeOnly && !ripe))
				{
					continue;
				}
				float distance = Vector3.Distance(view.transform.position, transform.position);
				if (passed == null && !TakenBefore(ripe, distance, bestRipe, bestDistance))
				{
					continue;
				}
				string why = null;
				bool packFull = false;
				if (chests.Count == 0)
				{
					why = "no chest it may use";
				}
				else if (Avoided(id))
				{
					why = "left alone after it couldn't get to it or take it";
				}
				else if (HeldByOther(id))
				{
					VillageLife holder = ClaimHolder(id);
					why = "claimed by " + TestLog.Name(holder.humanoid) + " (" + holder.LogJobName() + ")";
				}
				else
				{
					ItemDrop.ItemData honey = ItemOf(hive.m_honeyItem.gameObject.name);
					if (honey == null)
					{
						continue;
					}
					int amount = HoneyIn(hive, honey);
					int carried = CarriedLootOf(honey);
					honey.m_stack = carried + amount;
					if (CarryRoom(honey, CarryLoot) < amount)
					{
						packFull = true;
						why = "no room to carry its " + amount + " honey";
					}
					else if (!AnyHasRoom(honey, chests))
					{
						why = "no chest with room for " + (carried + amount) + " honey, what it carries with this hive's";
					}
				}
				if (why != null)
				{
					if (passed != null)
					{
						passed.Add(new PassedHive { Id = id, Position = view.transform.position, Level = level, Ripe = ripe, PackFull = packFull, Why = why });
					}
					continue;
				}
				if (TakenBefore(ripe, distance, bestRipe, bestDistance))
				{
					best = hive;
					bestRipe = ripe;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out how much honey a beehive gives, the way it gives a player - one for each of its honey, scaled by the
		/// world's resource rate
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <param name="honey">Its honey</param>
		/// <returns>How much</returns>
		private static int HoneyIn(Beehive hive, ItemDrop.ItemData honey)
		{
			int amount = 0;
			for (int i = hive.GetHoneyLevel(); i > 0; i--)
			{
				amount += ((Game.instance != null) ? Game.instance.ScaleDrops(honey, 1) : 1);
			}
			return(amount);
		}

		/// <summary>
		/// Takes the honey out of a beehive the viking has reached, the same as a player, carried for a chest rather than
		/// dropped
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <returns>How much it took</returns>
		private int TakeHoney(Beehive hive)
		{
			if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid() || hive.m_honeyItem == null)
			{
				return(0);
			}
			if (!hive.m_nview.IsOwner())
			{
				hive.m_nview.ClaimOwnership();
			}
			ItemDrop.ItemData honey = ItemOf(hive.m_honeyItem.gameObject.name);
			int amount = ((honey != null) ? HoneyIn(hive, honey) : 0);
			if (amount <= 0 || CarryRoom(honey, CarryLoot) < amount)
			{
				return(0);
			}
			int level = hive.GetHoneyLevel();
			int taken = Carry(honey, amount, CarryLoot);
			if (taken > 0)
			{
				TestLog.Count("Gathered", TestLog.ItemName(honey), taken);
				TestLog.Count("Beehives emptied, by honey in them", level.ToString());
				FoodLedger.In(village, "gathered", honey, taken);
				NoteFoodFound();
				hive.ResetLevel();
				hive.m_spawnEffect.Create(hive.m_spawnPoint.position, Quaternion.identity);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Honey: " + TestLog.Name(humanoid) + " (" + LogJobName() + ") took " + taken + " honey from the beehive at " + Coords.Of(hive.transform.position, "F1") + ", which held " + level + " of " + hive.m_maxHoney);
					HiveWatch.NoteTaken(hive.m_nview.GetZDO().m_uid, TestLog.Name(humanoid) + " (" + LogJobName() + ")");
				}
			}
			return(taken);
		}

		/// <summary>
		/// The honey's prefab
		/// </summary>
		private const string HoneyPrefab = "Honey";

		/// <summary>
		/// Below how much honey in the city's chests its Brewer goes round the beehives before they hold a honey each, and
		/// the least the hives have to hold between them for that round
		/// </summary>
		internal const int HoneyLow = 20;
		internal const int HoneyRoundLeast = 8;

		/// <summary>
		/// How often a city's Brewer looks at the beehives for a round of them, in seconds
		/// </summary>
		private const float HoneyCheckInterval = 15f;

		/// <summary>
		/// How often the log notes a round of the beehives due that the Brewer puts off or finds no hive for, in seconds
		/// </summary>
		private const float HoneyLogInterval = 60f;

		/// <summary>
		/// Why a round of a city's beehives is due - a hive ripe (see RipeAt), the hives holding a honey each on average,
		/// or the chests low on honey - or None
		/// </summary>
		internal enum HoneyDue
		{
			None,
			Ripe,
			Plenty,
			Low
		}

		/// <summary>
		/// When the viking next looks at the beehives for a round of them, by Time.time
		/// </summary>
		private float nextHoneyCheck;

		/// <summary>
		/// Why the Brewer's last look at the beehives found a round due, and for the log why in words and the hives'
		/// honey (see CheckHoneyRound)
		/// </summary>
		private HoneyDue honeyDue;
		private string honeyDueWhy;
		private string honeyHivesNote;

		/// <summary>
		/// When the log next notes a round of the beehives due that the Brewer puts off, or finds no hive for, by
		/// Time.time
		/// </summary>
		private float nextHoneyPutOffLog;
		private float nextHoneyNoHiveLog;

		/// <summary>
		/// When the viking next looks at whether its city has a Brewer for the beehives, by Time.time, and what it last
		/// found (see LeavesHoneyToBrewer)
		/// </summary>
		private float nextBrewerCheck;
		private bool brewerTakesHoney;

		/// <summary>
		/// Checks whether the viking leaves the beehives to its city's Brewer (see CityChores.LeavesHoney), looking again
		/// every HoneyCheckInterval - never in a village, which has no Brewer
		/// </summary>
		/// <returns>True when it does</returns>
		private bool LeavesHoneyToBrewer()
		{
			if (village == null || !village.IsCity())
			{
				return(false);
			}
			if (Time.time >= nextBrewerCheck)
			{
				nextBrewerCheck = Time.time + HoneyCheckInterval;
				brewerTakesHoney = CityChores.LeavesHoney(VillageAcquaintances.Residents(village).ConvertAll((ZDO zdo) => CityProfessions.Of(zdo)));
			}
			return(brewerTakesHoney);
		}

		/// <summary>
		/// Looks at the city's beehives every HoneyCheckInterval, by day, for whether a round of them is due (see
		/// HoneyRoundDue), noting why and, while the log is written, each hive's honey and how long the fullest has stood
		/// full
		/// </summary>
		private void CheckHoneyRound()
		{
			if (Time.time < nextHoneyCheck)
			{
				return;
			}
			nextHoneyCheck = Time.time + HoneyCheckInterval;
			honeyDue = HoneyDue.None;
			if (village == null || !village.IsCity() || IsNight() || IsDusk())
			{
				return;
			}
			int inHives = 0;
			int making = 0;
			bool anyRipe = false;
			bool festival = FestivalToday();
			List<int> levels = new List<int>();
			Beehive fullest = null;
			foreach (Beehive hive in LoadedHives())
			{
				ZNetView view = ((hive != null) ? hive.m_nview : null);
				if (view == null || !view.IsValid() || !village.OwnsPiece(view.transform.position))
				{
					continue;
				}
				int level = hive.GetHoneyLevel();
				inHives += level;
				// A hive whose bees can't make honey, like one too covered, has no honey and none on the way
				if (level > 0 || view.GetZDO().GetFloat(ZDOVars.s_product) > 0f)
				{
					making++;
				}
				anyRipe = (anyRipe || level >= RipeAt(hive.m_maxHoney, festival));
				levels.Add(level);
				if (fullest == null || level > fullest.GetHoneyLevel())
				{
					fullest = hive;
				}
			}
			int stored = Stored(HoneyPrefab, UsableChests());
			honeyDue = HoneyRoundDue(anyRipe, stored, inHives, making);
			if (honeyDue == HoneyDue.None || !(TestLog.On || Player.m_debugMode))
			{
				return;
			}
			honeyDueWhy = HoneyDueWhy(honeyDue) + (festival ? ", ripe a honey sooner on the Harvest Festival's day" : "") + " - " + inHives + " honey in " + making + " beehives making honey, " + stored + " in the chests";
			levels.Sort((int a, int b) => b.CompareTo(a));
			honeyHivesNote = "the beehives' honey: " + string.Join(" ", levels) + ", the fullest at " + Coords.Of(fullest.transform.position, "F1") + " " + FullNote(fullest);
		}

		/// <summary>
		/// Describes for the log how long a beehive has stood full, as HiveWatch saw it
		/// </summary>
		/// <param name="hive">The beehive</param>
		/// <returns>The words, like "full for 8.0 game hours"</returns>
		private static string FullNote(Beehive hive)
		{
			if (hive.GetHoneyLevel() < hive.m_maxHoney)
			{
				return("not full");
			}
			double since = HiveWatch.FullFor(hive.m_nview.GetZDO().m_uid);
			return((since < 0.0) ? "full, for how long unknown" : "full for " + HiveWatch.GameHours(since));
		}

		/// <summary>
		/// Puts why a round of the beehives is due in words, for the log
		/// </summary>
		/// <param name="due">Why it's due</param>
		/// <returns>The words, like "due as a beehive is ripe"</returns>
		internal static string HoneyDueWhy(HoneyDue due)
		{
			switch (due)
			{
				case HoneyDue.Ripe:
					return("due as a beehive is ripe, one honey short of full or full");
				case HoneyDue.Plenty:
					return("due as the beehives hold a honey each on average");
				case HoneyDue.Low:
					return("due as the chests hold under " + HoneyLow + " honey");
				default:
					return("not due");
			}
		}

		/// <summary>
		/// Finds a round of the city's beehives for its Brewer to take the honey from - those at the Brewery and on the
		/// farms' apiaries - by day, once one of them is ripe, they hold a honey each on average or the chests run low on
		/// honey (see HoneyRoundDue). A ripe hive's round comes ahead of the loot and the cooking (see FindOwnWork), so
		/// it's asked for on its own there
		/// </summary>
		/// <param name="ripeOnly">True for a round only when a hive is ripe</param>
		/// <returns>The job, or null when no round is due or no hive's honey can be taken</returns>
		private Job FindBrewerHoneyWork(bool ripeOnly)
		{
			CheckHoneyRound();
			if (honeyDue == HoneyDue.None || (ripeOnly && honeyDue != HoneyDue.Ripe))
			{
				return(null);
			}
			bool logs = ((TestLog.On || Player.m_debugMode) && Time.time >= nextHoneyNoHiveLog);
			List<PassedHive> passed = (logs ? new List<PassedHive>() : null);
			if (FindHive(false, passed) == null)
			{
				if (logs)
				{
					LogNoHive(passed);
				}
				// Looked for again at the next check
				honeyDue = HoneyDue.None;
				return(null);
			}
			TestLog.Count("Honey rounds, by why due", honeyDue.ToString());
			Job round = new HoneyJob(this, honeyDueWhy, honeyHivesNote);
			honeyDue = HoneyDue.None;
			return(round);
		}

		/// <summary>
		/// Writes to the log that a round of the beehives is due but no hive is one the Brewer can take from, with why for
		/// each ripe hive - or each hive with honey, when none is ripe
		/// </summary>
		/// <param name="passed">The hives with honey in them FindHive passed over</param>
		private void LogNoHive(List<PassedHive> passed)
		{
			nextHoneyNoHiveLog = Time.time + HoneyLogInterval;
			List<PassedHive> listed = passed.FindAll((PassedHive hive) => hive.Ripe);
			if (listed.Count == 0)
			{
				listed = passed;
			}
			List<string> whys = listed.ConvertAll((PassedHive hive) => "the beehive at " + Coords.Of(hive.Position, "F1") + " with " + hive.Level + " honey, " + hive.Why);
			TestLog.Count("Honey rounds due with no beehive to take from", HoneyDueWhy(honeyDue));
			Plugin.Log.LogInfo("Honey: " + TestLog.Name(humanoid) + " has a round of the beehives " + honeyDueWhy + ", but finds no beehive it can take from - " + ((whys.Count > 0) ? string.Join("; ", whys) : "none holds honey"));
		}

		/// <summary>
		/// Writes to the log, at most every HoneyLogInterval, that a city's Brewer with a round of the beehives due takes
		/// up other work first, naming it
		/// </summary>
		/// <param name="taken">The work it takes up</param>
		private void NoteHoneyPutOff(Job taken)
		{
			if (taken == null || taken is HoneyJob || !(TestLog.On || Player.m_debugMode) || Time.time < nextHoneyPutOffLog || village == null || !village.IsCity() || !CityLets(CityChores.Chore.Honey))
			{
				return;
			}
			CheckHoneyRound();
			if (honeyDue == HoneyDue.None)
			{
				return;
			}
			nextHoneyPutOffLog = Time.time + HoneyLogInterval;
			TestLog.Count("Honey rounds put off, by the work taken", JobName(taken));
			Plugin.Log.LogInfo("Honey: " + TestLog.Name(humanoid) + " has a round of the beehives " + honeyDueWhy + ", but takes up other work first - " + taken.Describe());
		}

		/// <summary>
		/// Describes for the log who takes a village's honey and what they're doing, with the time of day - a city's
		/// Brewer with its job, where its schedule has it and whether its last look found a round due, or the vikings of a
		/// village out foraging
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The words, like "the Brewer Dag Greycloak at (2412 -2599 38), job: none, at Work, no round due at its
		/// last look - day 4 11:20, by day"</returns>
		internal static string DescribeHoneyTakers(Village village)
		{
			List<string> takers = new List<string>();
			bool city = village.IsCity();
			foreach (VillageLife life in All)
			{
				if (life == null || life.village != village || life.nview == null || !life.nview.IsValid())
				{
					continue;
				}
				if (city && CityProfessions.Of(life.nview.GetZDO()) == CityProfessions.Profession.Brewer)
				{
					string schedule = (life.lastCityActivity.HasValue ? "at " + life.lastCityActivity.Value : "on no schedule");
					takers.Add("the Brewer " + TestLog.Name(life.humanoid) + ", " + life.LogJob() + ", " + schedule + ", " + ((life.honeyDue != HoneyDue.None) ? "a round " + HoneyDueWhy(life.honeyDue) : "no round due") + " at its last look");
				}
				else if (!city && life.job is ForageJob)
				{
					takers.Add(TestLog.Name(life.humanoid) + " foraging");
				}
			}
			string none = (city ? "no Brewer this client runs" : "none of its vikings foraging - they take a ripe hive's honey as their own work");
			string time = "";
			if (EnvMan.instance != null)
			{
				float hours = EnvMan.instance.GetDayFraction() * 24f;
				int hour = Mathf.FloorToInt(hours);
				int minute = Mathf.Clamp(Mathf.FloorToInt((hours - hour) * 60f), 0, 59);
				time = " - day " + EnvMan.instance.GetDay() + " " + hour.ToString("00") + ":" + minute.ToString("00") + (EnvMan.IsDaylight() ? ", by day" : ", at night");
			}
			return(((takers.Count > 0) ? string.Join("; ", takers) : none) + time);
		}

		/// <summary>
		/// Checks whether a city's Brewer goes round the beehives - once one is ripe, since a hive that fills makes no
		/// more until its honey is taken, once they hold a honey each on average, which is worth the walk, or once the
		/// chests hold less than HoneyLow and the hives HoneyRoundLeast between them
		/// </summary>
		/// <param name="anyRipe">Whether a hive is ripe (see RipeAt)</param>
		/// <param name="stored">How much honey the city's chests hold</param>
		/// <param name="inHives">How much honey the hives hold between them</param>
		/// <param name="making">How many of the hives make honey</param>
		/// <returns>Why it's due, or HoneyDue.None</returns>
		internal static HoneyDue HoneyRoundDue(bool anyRipe, int stored, int inHives, int making)
		{
			if (anyRipe)
			{
				return(HoneyDue.Ripe);
			}
			if (making > 0 && inHives >= making)
			{
				return(HoneyDue.Plenty);
			}
			if (stored < HoneyLow && inHives >= HoneyRoundLeast)
			{
				return(HoneyDue.Low);
			}
			return(HoneyDue.None);
		}

		/// <summary>
		/// A city's Brewer going round the city's beehives by day, the ripe ones first and then the nearest, taking the
		/// honey from each that holds any, until none is left that it can carry and a chest has room for - then the honey
		/// it carries is put away as loot, in the Brewery's honey chest
		/// </summary>
		/// <remarks>
		/// When an enemy comes for it or it's hurt outside the city, UpdateFlee runs it home for help
		/// </remarks>
		private class HoneyJob : Job
		{
			private Beehive hive;
			private ZDOID hiveId;
			private float takeAt = -1f;
			private int taken;
			private int hives;

			/// <summary>
			/// Why the round is due and the hives' honey as it was found, for the log, or null while it isn't written
			/// </summary>
			private readonly string why;
			private readonly string hivesNote;

			/// <summary>
			/// The hives the log has noted the round passing over
			/// </summary>
			private readonly HashSet<ZDOID> passedNoted = new HashSet<ZDOID>();

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="dueWhy">Why the round is due, for the log</param>
			/// <param name="hivesHoney">The hives' honey as it was found, for the log</param>
			public HoneyJob(VillageLife owner, string dueWhy, string hivesHoney) : base(owner)
			{
				why = dueWhy;
				hivesNote = hivesHoney;
			}

			/// <summary>
			/// Writes to the log that the round starts, why it's due and the hives' honey
			/// </summary>
			public override void Begin()
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Honey: " + TestLog.Name(life.humanoid) + " starts a round of the beehives " + why + "; " + hivesNote);
				}
			}

			/// <summary>
			/// Finds the next beehive to take the honey from (see FindHive), writing to the log once a round each hive with
			/// honey it passes over, and why
			/// </summary>
			/// <returns>The beehive, or null when there's none</returns>
			private Beehive NextHive()
			{
				if (!(TestLog.On || Player.m_debugMode))
				{
					return(life.FindHive());
				}
				List<PassedHive> passed = new List<PassedHive>();
				Beehive next = life.FindHive(false, passed);
				foreach (PassedHive over in passed)
				{
					if (passedNoted.Add(over.Id))
					{
						TestLog.Count("Beehives passed over on a honey round, by why", PassedKind(over.Why));
						Plugin.Log.LogInfo("Honey: " + TestLog.Name(life.humanoid) + " (Honey) passes over the beehive at " + Coords.Of(over.Position, "F1") + " with " + over.Level + " honey - " + over.Why);
					}
				}
				return(next);
			}

			/// <summary>
			/// Names why a hive was passed over for the totals, leaving out who claimed it and how much honey it had
			/// </summary>
			/// <param name="why">Why, as FindHive wrote it</param>
			/// <returns>The kind, like "claimed by another viking"</returns>
			private static string PassedKind(string why)
			{
				if (why.StartsWith("claimed by "))
				{
					return("claimed by another viking");
				}
				if (why.StartsWith("no room to carry"))
				{
					return("no room to carry it");
				}
				if (why.StartsWith("no chest with room"))
				{
					return("no chest with room");
				}
				return(why);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and the honey taken so far</returns>
			public override string Describe()
			{
				return("Honey, " + taken + " taken from " + hives + " beehives");
			}

			/// <summary>
			/// Checks whether the beehive it's after is outside the city's walls, like one on a farm's apiary
			/// </summary>
			/// <returns>True when it is</returns>
			public override bool Outing()
			{
				return(hive != null && !life.village.Contains(hive.transform.position));
			}

			/// <summary>
			/// Walks to the next beehive with honey in it, a ripe one first and then the nearest, and takes the honey, one
			/// after another - leaving a hive it can't get to alone, and heading home as soon as an enemy comes near
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once no hive is left to take honey from, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				if (!life.village.Contains(life.transform.position) && life.DangerNear(life.transform.position))
				{
					life.fleeing = true;
					return(true);
				}
				if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid() || hive.GetHoneyLevel() <= 0)
				{
					Release();
					hive = NextHive();
					if (hive == null)
					{
						life.EndFestivalHoney();
						return(true);
					}
					hiveId = hive.m_nview.GetZDO().m_uid;
					Claim(hiveId);
					life.UpdateOuting(Outing());
					takeAt = -1f;
					return(false);
				}
				if (takeAt >= 0f)
				{
					if (Time.time < takeAt)
					{
						return(false);
					}
					int got = life.TakeHoney(hive);
					if (got > 0)
					{
						taken += got;
						hives++;
					}
					else
					{
						// Honey it couldn't take, so it doesn't come back to the hive over and over
						life.Avoid(hive.m_nview);
					}
					Release();
					hive = null;
					return(false);
				}
				if (!life.WalkToReach(dt, hive.gameObject, hive.transform.position, ChestReach))
				{
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(hive.m_nview);
						Release();
						hive = null;
					}
					return(false);
				}
				life.Face(hive.transform.position);
				VikingPoses.Interact(life.humanoid);
				Worked();
				takeAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Lets go of the beehive it was after
			/// </summary>
			private void Release()
			{
				if (hiveId != ZDOID.None)
				{
					Release(hiveId);
					hiveId = ZDOID.None;
				}
			}

			/// <summary>
			/// Lets go of the beehive it was after, keeping the honey it took to put away, and writes to the log how much it
			/// took from how many hives
			/// </summary>
			public override void End()
			{
				Release();
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Honey: " + TestLog.Name(life.humanoid) + " took " + taken + " honey from " + hives + " beehives on day " + EnvMan.instance.GetDay() + (life.fleeing ? ", heading home from danger" : ""));
				}
				TestLog.Count("Honey rounds, by honey taken", ((taken <= 0) ? "none" : ((taken < 20) ? "1-19" : ((taken < 40) ? "20-39" : "40 or more"))));
			}
		}
	}
}
