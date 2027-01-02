using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Putting loot lying around the village away (see LootJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How much nearer a viking has to have got to loot on a walk there that failed, or how near it has to have
		/// ended up, for the try to count toward giving up on it, in meters (see WalkTryCounts) - and how near a chest,
		/// for a walk there that failed to say something about the chest (see ChestMissNear)
		/// </summary>
		private const float WalkTryHeadway = 5f;
		private const float WalkTryNear = 10f;

		/// <summary>
		/// Checks whether a failed walk to loot counts toward the viking and its village giving up on it (see Avoid) -
		/// when the viking got at least WalkTryHeadway nearer than where it set out, or ended up within WalkTryNear of
		/// it, rather than being held up somewhere along the way, which says nothing about the loot
		/// </summary>
		/// <param name="setOut">How far it was from the loot as it set out, in meters</param>
		/// <param name="ended">How far it is from the loot where its walk failed, in meters</param>
		/// <returns>True when the try counts</returns>
		internal static bool WalkTryCounts(float setOut, float ended)
		{
			return(ended <= WalkTryNear || setOut - ended >= WalkTryHeadway);
		}

		/// <summary>
		/// Sorts something a city's Farmer or Farm Guard handled in a loot job into what it was and why they had it, for
		/// the totals (see LootJob.CountFarmLoot)
		/// </summary>
		/// <param name="tool">Whether it's a farm tool the Farmhouses keep (see CityTools)</param>
		/// <param name="crop">Whether it's what a crop gives</param>
		/// <param name="pickedUp">Whether the viking picked it up from the ground in the job, rather than carrying it in</param>
		/// <param name="afterFight">Whether the job was clearing up after a fight</param>
		/// <returns>The kind, like "its own harvest"</returns>
		internal static string FarmLootKind(bool tool, bool crop, bool pickedUp, bool afterFight)
		{
			if (tool)
			{
				return("farm tools");
			}
			if (!pickedUp)
			{
				return(crop ? "its own harvest" : "other things it carried");
			}
			if (afterFight)
			{
				return("loot after a fight");
			}
			return(crop ? "crops lying about" : "others' drops");
		}

		/// <summary>
		/// Puts together the key a city farm worker's loot job is counted under - its profession and the kinds of things it
		/// handled (see FarmLootKind), each once and in order
		/// </summary>
		/// <param name="profession">The viking's profession, like "Farmer"</param>
		/// <param name="kinds">The kinds of things it handled</param>
		/// <returns>The key, like "Farmer: farm tools, its own harvest"</returns>
		internal static string FarmLootKey(string profession, IEnumerable<string> kinds)
		{
			List<string> sorted = new List<string>(new HashSet<string>(kinds));
			sorted.Sort(System.StringComparer.Ordinal);
			return(profession + ": " + ((sorted.Count > 0) ? string.Join(", ", sorted) : "nothing"));
		}

		/// <summary>
		/// Checks whether an item is what one of the crops gives - its yield, its seed plant's or its vine's berries
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>True when it is</returns>
		private static bool CropYield(string prefab)
		{
			foreach (Crops.Crop crop in Crops.All)
			{
				if (crop.VineYield == prefab)
				{
					return(true);
				}
				Crops.Growth growth = Crops.GrowthOf(crop);
				if (growth != null && (growth.Yield == prefab || growth.SeedYield == prefab))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Putting loot away - by day, or at any hour to clear up after a fight - picking up an item lying around the
		/// village, when one of its chests has room for it, and carrying it to the nearest chest with room, or putting
		/// away what it already carries - and carrying what the vikings don't use out of the village when no chest takes
		/// it
		/// </summary>
		private class LootJob : Job
		{
			private readonly bool afterFight;
			private readonly bool cookFirst;

			/// <summary>
			/// Whether the loot the viking is going for is what an enemy dropped (see FindKillLoot), wanted only while a
			/// chest has room for it or the viking would put it on (see WantsKillLoot)
			/// </summary>
			private bool killLoot;

			/// <summary>
			/// Whether the job puts away the food the viking carries at dusk or at night (see FindCarriedFoodWork)
			/// </summary>
			private readonly bool nightFood;
			private ZNetView loot;
			private ZDOID lootId;

			/// <summary>
			/// When the loot is a viking's tombstone, the thing in it the viking last found it wants (see WantedItem)
			/// </summary>
			private ItemDrop.ItemData graveThing;

			/// <summary>
			/// How many times in a row the viking reached for each piece of loot and got nothing, how many of those it
			/// takes before it leaves the loot alone for a while, and what the totals say of it then (see NoteTake)
			/// </summary>
			private readonly Dictionary<ZDOID, int> takeMisses = new Dictionary<ZDOID, int>();
			private const int TakeTries = 3;
			private const string NothingTaken = "the viking reached it and got nothing";
			private Container chest;
			private float actAt = -1f;
			private float nextRoomCheck;

			/// <summary>
			/// When an NPC viking next looks for an enemy near loot in its village (see DropsWorkAt)
			/// </summary>
			private float nextEnemyCheck;
			private bool dumping;
			private Vector3 dumpSpot;

			/// <summary>
			/// Why no chest takes what the viking is carrying out of the village, and the chests' description for the log,
			/// as they were when it set out (see NoChestWhy)
			/// </summary>
			private string dumpWhy;
			private string dumpDetail;

			/// <summary>
			/// The stack the viking is carrying out of the village to drop there
			/// </summary>
			private ItemDrop.ItemData dumpItem;

			/// <summary>
			/// The stacks of loot the viking has turned back with in this job, as the chests had room for them after all
			/// (see RoomForDump) - each only once, so a chest it can't get to never has it turn around over and over
			/// </summary>
			private readonly HashSet<ItemDrop.ItemData> turnedBackWith = new HashSet<ItemDrop.ItemData>();

			/// <summary>
			/// The stacks of loot the viking holds on to for now in this job - it can't put them in a chest or drop them
			/// outside yet - so it goes on to put away the rest of what it carries (see HoldOn)
			/// </summary>
			private readonly HashSet<ItemDrop.ItemData> heldOn = new HashSet<ItemDrop.ItemData>();

			/// <summary>
			/// The chest with room for what the viking carries that another viking or a player has open, which it waits by
			/// rather than give up on it (see WaitForBusyChest), when it started waiting, in Time.time seconds, or -1 while
			/// it isn't, and whether it has given up waiting in this job
			/// </summary>
			private Container busyChest;
			private float busySince = -1f;
			private bool busyGivenUp;

			/// <summary>
			/// The chest it gave up waiting by, or null, and whether the chest it's taking what it carries to is a stop-gap
			/// in the same building (see StopGapChestFor)
			/// </summary>
			private Container givenUpChest;
			private bool stopGap;

			/// <summary>
			/// How long the viking waits for chests a player or another game has open, in all, in seconds
			/// </summary>
			private const float BusyWaitTime = 20f;

			/// <summary>
			/// Whether the viking pulls in the loot it couldn't walk up to, the way a player's autopickup does (see Pull)
			/// </summary>
			private bool pulling;

			/// <summary>
			/// How near the viking walks to the loot, in meters (see ReachFromStand) - it picks it up as soon as it reaches
			/// it on the way (see Reaches)
			/// </summary>
			private float reach;

			/// <summary>
			/// The spot on the floor below the loot the viking picks it up from, or null when it walks to the loot itself
			/// (see FloorBelowLoot)
			/// </summary>
			private Vector3? floorBelow;

			/// <summary>
			/// How far the viking was from the loot as it set out for it, in meters (see WalkTryCounts)
			/// </summary>
			private float setOut;

			/// <summary>
			/// The profession of a city's Farmer or Farm Guard while the test log is on, or null, and the prefab names of
			/// what it picked up from the ground in the job and of everything it handled, for the totals (see
			/// CountFarmLoot)
			/// </summary>
			private readonly string farmWorker;
			private readonly HashSet<string> pickedHere = new HashSet<string>();
			private readonly HashSet<string> handled = new HashSet<string>();

			/// <summary>
			/// Makes the job, with the loot already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The loot to pick up, or null to put away what it carries</param>
			/// <param name="fight">True for clearing up after a fight, which goes on through dusk and night</param>
			/// <param name="kill">True when the loot is what an enemy dropped (see FindKillLoot)</param>
			/// <param name="cook">True to leave raw food it carries for a cooking station with room by day (see
			/// FindWork), false when no cooking work could be had for it, so the job doesn't end only to be picked
			/// again</param>
			/// <param name="lootReach">How near the viking walks to the loot, in meters - more than
			/// ItemReach for loot tucked away from where it can stand (see ReachFromStand)</param>
			/// <param name="night">True for putting away the food it carries at dusk or at night (see
			/// FindCarriedFoodWork)</param>
			/// <param name="below">The spot on the floor below the loot to pick it up from, or null to walk to the loot
			/// itself (see FloorBelowLoot)</param>
			public LootJob(VillageLife owner, ZNetView target, bool fight, bool kill = false, bool cook = true, float lootReach = ItemReach, bool night = false, Vector3? below = null) : base(owner)
			{
				floorBelow = below;
				loot = target;
				lootId = ((target != null) ? target.GetZDO().m_uid : ZDOID.None);
				afterFight = fight;
				killLoot = kill;
				cookFirst = cook;
				nightFood = night;
				reach = lootReach;
				setOut = ((target != null) ? Utils.DistanceXZ(target.transform.position, owner.transform.position) : 0f);
				if (TestLog.On && owner.village != null && owner.village.IsCity())
				{
					CityProfessions.Profession profession = CityProfessions.Of(owner.nview.GetZDO());
					if (profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.FarmGuard)
					{
						farmWorker = CityProfessions.Name(profession);
					}
				}
			}

			/// <summary>
			/// Picks up the loot, and more lying near it as long as it can carry more without being held back by its load -
			/// part of a stack when that's all it has room for - then takes it to the chests and puts it in, putting down
			/// where it stands what no chest has room for anymore
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's all put away, gone, or the day's over (see DayOver), unless it's clearing up after a
			/// fight</returns>
			public override bool Tick(float dt)
			{
				if (!afterFight && life.DayOver())
				{
					return(true);
				}
				if (loot != null)
				{
					return(PickUp(dt));
				}
				// Raw meat it picked up goes straight to a cooking station with room by day, and the rest is put away
				// along with what it cooked (see FindWork)
				if (cookFirst && !dumping && !IsNight() && !IsDusk() && life.TendsStations() && life.FindCookStation(true) != null)
				{
					return(true);
				}
				ItemDrop.ItemData carried = NextCarried();
				return((carried != null) ? PutAway(dt, carried) : true);
			}

			/// <summary>
			/// Finds the next stack of loot the viking carries to put away, passing over those it holds on to for now
			/// </summary>
			/// <returns>The stack, or null when there's none left</returns>
			private ItemDrop.ItemData NextCarried()
			{
				return(life.CarriedLoot(heldOn));
			}

			/// <summary>
			/// Holds on to a stack of loot the viking can't put in a chest or drop outside yet, for the next time it puts
			/// loot away, and goes on to the next stack it carries
			/// </summary>
			/// <param name="carried">The stack</param>
			/// <returns>True when it carries nothing else to put away</returns>
			private bool HoldOn(ItemDrop.ItemData carried)
			{
				heldOn.Add(carried);
				chest = null;
				stopGap = false;
				actAt = -1f;
				nextRoomCheck = 0f;
				return(NextCarried() == null);
			}

			/// <summary>
			/// Holds on to a stack of loot until day (see HoldOn and HoldsUntilDay), so the viking goes on to bed or whatever
			/// else it does at night rather than take up a job for it again
			/// </summary>
			/// <param name="carried">The stack</param>
			/// <param name="why">Why, for the log and the totals</param>
			/// <returns>True when it carries nothing else to put away</returns>
			private bool HoldUntilDay(ItemDrop.ItemData carried, string why)
			{
				life.dumpAgainAt = Time.time + DumpRetryTime;
				life.dumpNowhereSince = -1f;
				life.holdsUntilDay = true;
				TestLog.Count("Loot held on to until day, by why", why + " - " + TestLog.ItemName(carried), carried.m_stack);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " (" + Describe() + ") holds on to " + carried.m_stack + " " + TestLog.ItemName(carried) + " until day - " + why);
				}
				return(HoldOn(carried));
			}

			/// <summary>
			/// Checks whether the viking holds on to what no chest takes (see HoldOn), rather than putting it down, handing it
			/// out or carrying it out of the village
			/// </summary>
			/// <returns>True when it does (see QuestLootJob)</returns>
			protected virtual bool KeepsUnstored()
			{
				return(false);
			}

			/// <summary>
			/// Checks whether the job is clearing up after a fight, like picking up what an enemy the viking killed dropped,
			/// rather than putting away loot lying around
			/// </summary>
			/// <returns>True when it is</returns>
			public bool FightLoot()
			{
				return(afterFight);
			}

			/// <summary>
			/// Checks whether the job is putting away the food the viking carries at dusk or at night (see
			/// FindCarriedFoodWork)
			/// </summary>
			/// <returns>True when it is</returns>
			public bool NightFood()
			{
				return(nightFood);
			}

			/// <summary>
			/// Checks whether the job is taking a farm tool to a Farmhouse's chest (see CityTools) - as a city's Smith does
			/// with one it made - which takes the viking out to the farm, wherever its profession keeps it
			/// </summary>
			/// <returns>True when it is</returns>
			public bool DeliversFarmTool()
			{
				return(FarmToolChest(NextCarried(), chest));
			}

			/// <summary>
			/// Checks whether the job is going for loot - walking to it, pulling it in or picking it up - rather than
			/// carrying what the viking picked up to the chests or out of the village
			/// </summary>
			/// <returns>True while it is</returns>
			public bool Fetching()
			{
				return(loot != null);
			}

			/// <summary>
			/// Leaves a viking's tombstone in the water under a deck alone when the viking tires swimming to it (see
			/// GraveUnderDeck), before the job ends, so it doesn't swim back to it as soon as it has rested
			/// </summary>
			public void LeaveGraveTiring()
			{
				if (loot == null || !GraveUnderDeck(loot))
				{
					return;
				}
				float off = Utils.DistanceXZ(loot.transform.position, life.transform.position);
				life.Avoid(loot, DeckGraveAvoidTime, (WalkTryCounts(setOut, off) ? null : "the viking's walk there made no headway"));
				life.DebugAvoid(loot, "it tired swimming to it under a deck, " + off.ToString("F1") + "m from it, having set out " + setOut.ToString("F1") + "m from it");
			}

			/// <summary>
			/// Gets where the loot the viking is going for lies, which the loot lying near it is left to the viking for
			/// (see OthersGathering)
			/// </summary>
			/// <param name="at">Set to where it lies</param>
			/// <returns>False when it isn't going for any</returns>
			public bool Gathering(out Vector3 at)
			{
				at = ((loot != null) ? loot.transform.position : Vector3.zero);
				return(loot != null);
			}

			/// <summary>
			/// Gets the item the viking is going for, all of its pile, so another choosing loot leaves room in the chests for
			/// it (see OthersGathering)
			/// </summary>
			/// <returns>The item, or null when it isn't going for any</returns>
			public ItemDrop.ItemData Fetches()
			{
				if (loot == null)
				{
					return(null);
				}
				if (IsGrave(loot))
				{
					return(graveThing);
				}
				ItemDrop drop = loot.GetComponent<ItemDrop>();
				return((drop != null) ? drop.m_itemData : null);
			}

			/// <summary>
			/// Checks whether loot it carries is on its way out of the village, or held on to until it can be (see HoldOn)
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True when it is</returns>
			public override bool TakesElsewhere(ItemDrop.ItemData item)
			{
				return((dumping && item == dumpItem) || heldOn.Contains(item));
			}

			/// <summary>
			/// Goes for more loot lying near the viking after it picked some up, while it can carry more without being
			/// held back by its load (see FindLoot)
			/// </summary>
			private void PickNext()
			{
				ZNetView next = life.FindLoot(out Vector3 stand, out bool fromBelow, life.PutsAnywhere());
				if (next == null || Utils.DistanceXZ(next.transform.position, life.transform.position) > LootBatchReach || !Claim(next.GetZDO().m_uid))
				{
					return;
				}
				loot = next;
				lootId = next.GetZDO().m_uid;
				killLoot = false;
				reach = ReachFromStand(Utils.DistanceXZ(stand, next.transform.position));
				floorBelow = (fromBelow ? stand : (Vector3?)null);
				setOut = Utils.DistanceXZ(next.transform.position, life.transform.position);
				life.UpdateOuting(Outing());
			}

			/// <summary>
			/// Walks to the loot and picks it up, while the viking still wants it and has room to carry it (see Wants)
			/// and it isn't lying in a fire's flames or FlameStep past them, or past a city's gates at night unless an enemy
			/// dropped it (see PastGatesTonight) - checked every RoomCheckInterval on the way, and the room again once it's
			/// there, when it takes only what the chests take of wood, food or what an enemy dropped (see LootAmount) - then
			/// goes for the next lying near it, as it does when the loot is gone before it got there, grabbed going by or taken
			/// by another. It picks it up once it reaches it (see Reaches), and when its walk there gets stuck or ends without
			/// reaching it within GrabRange of it, it pulls it in instead (see Pull)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it's gone with no more lying near it, there's no room for it, or there's no way to it,
			/// and it carries nothing to put away</returns>
			private bool PickUp(float dt)
			{
				// Loot being pulled in is on the move, so it isn't at rest the way loot lying about is (see IsLoot). With the
				// loot gone - often grabbed by the viking itself as it came near (see UpdateGrab) - it goes for the next lying
				// near it
				if (loot == null || (pulling ? !IsKillDrop(loot) : !IsLoot(loot)))
				{
					Release();
					loot = null;
					pulling = false;
					PickNext();
					return(loot == null && life.CarriedLoot() == null);
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					actAt = -1f;
					NotePicked(loot);
					NoteTake(life.PickUpLoot(loot, true, life.PutsAnywhere(), graveThing, killLoot));
					Release();
					loot = null;
					PickNext();
					return(loot == null && life.CarriedLoot() == null);
				}
				// Out of the village with a monster in sight, it leaves the loot and heads home before it's seen
				if (!life.village.Contains(loot.transform.position) && life.TurnsBack("loot"))
				{
					Release();
					loot = null;
					return(life.CarriedLoot() == null);
				}
				if (LeavesFarmLoot())
				{
					return(life.CarriedLoot() == null);
				}
				// An NPC viking leaves loot in its village with an enemy near it - but for what a kill dropped, which was
				// weighed for danger as it was picked (see FindKillLoot)
				if (!killLoot && life.LeavesVillageLoot(loot.transform.position) && life.DropsWorkAt(loot.transform.position, ref nextEnemyCheck))
				{
					life.ai.StopMoving();
					Release();
					loot = null;
					pulling = false;
					return(life.CarriedLoot() == null);
				}
				bool reached = life.Reaches(loot.gameObject);
				if (reached || Time.time >= nextRoomCheck)
				{
					nextRoomCheck = Time.time + RoomCheckInterval;
					ItemDrop.ItemData item = WantedItem();
					// Loot that has come to rest in a fire's flames since it was picked is left there, where paths don't go, and
					// so is loot outside the walls once night falls before the viking is out of them, and loot by a refinery
					// that has started
					if (item == null || !Wants(item, life.UsableChests()) || (!reached && !pulling && (FireSafety.ByFire(loot.transform.position, FlameStep) || (!killLoot && RefineryRooms.Running(loot.transform.position)) || (!killLoot && life.PastGatesTonight(loot.transform.position)))))
					{
						Release();
						loot = null;
						pulling = false;
						return(life.CarriedLoot() == null);
					}
				}
				if (pulling)
				{
					return(Pull(dt));
				}
				if (!reached)
				{
					bool there = life.Go(dt, floorBelow ?? loot.transform.position, ((floorBelow != null) ? ArriveReach : reach), false);
					if (life.moveFailed || there)
					{
						// The game stops a walk short of its end, which can leave loot above the floor just out of reach
						if (floorBelow != null && !life.moveFailed && life.StepOnTo(loot.gameObject, floorBelow.Value))
						{
							return(false);
						}
						// A walk that ended by the loot without reaching it, with something in its way, counts as a try
						bool walked = !life.moveFailed;
						life.moveFailed = false;
						life.ai.StopMoving();
						string how = (walked ? "its walk there ended out of its reach" : "it got no nearer on its way there") + " - " + life.DescribeReach();
						// Loot above the floor is only taken in reach, as pulling it in would bring it through what's in the way
						if (floorBelow == null && InPullRange())
						{
							pulling = true;
							RequestItem(loot);
							if (TestLog.On || Player.m_debugMode)
							{
								Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " (" + Describe() + ") pulls in " + Utils.GetPrefabName(loot.gameObject) + " at " + Coords.Of(loot.transform.position, "F1") + " the way a player's autopickup does, " + Vector3.Distance(loot.transform.position, life.transform.position + Vector3.up).ToString("F1") + "m from its middle - " + how);
							}
							return(false);
						}
						if (walked)
						{
							life.NoteReachMiss(loot.gameObject, loot.transform.position);
						}
						// A walk that got it nowhere, like one held up where it set out, says nothing about the loot
						float off = Utils.DistanceXZ(loot.transform.position, life.transform.position);
						life.Avoid(loot, AvoidTime, ((walked || WalkTryCounts(setOut, off)) ? null : "the viking's walk there made no headway"));
						life.DebugAvoid(loot, how + ", " + off.ToString("F1") + "m from it, having set out " + setOut.ToString("F1") + "m from it");
						Release();
						loot = null;
						return(life.CarriedLoot() == null);
					}
					return(false);
				}
				life.Face(loot.transform.position);
				VikingPoses.Interact(life.humanoid);
				RequestItem(loot);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Has the viking leave loot lying on a city's ground outside its walls, like on its farms, once a monster is near
			/// the loot (see DangerNear) - heading home when it's outside the walls itself. It goes by where the loot lies, as
			/// FindLoot does, so it doesn't pick the same loot again while the monster is there
			/// </summary>
			/// <returns>True when it left the loot</returns>
			private bool LeavesFarmLoot()
			{
				Vector3 lying = loot.transform.position;
				if (life.LootInVillage(lying) || !life.village.Contains(lying) || !life.DangerNear(lying))
				{
					return(false);
				}
				bool outside = !CityBounds.Inside(life.village, life.transform.position);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " leaves " + Utils.GetPrefabName(loot.gameObject) + " at " + Coords.Of(lying, "F1") + " outside the city's walls, a monster near it" + (outside ? ", and heads home" : ""));
				}
				TestLog.Count("Loot outside a city's walls left on the way there, a monster near it", (outside ? "headed home" : "still inside the walls"));
				Release();
				loot = null;
				pulling = false;
				if (outside)
				{
					life.Flee(FleeReason.Forage);
				}
				return(true);
			}

			/// <summary>
			/// Checks whether the loot lies within GrabRange of the viking's middle, a meter above its feet, as the reach of
			/// a player's autopickup is measured, and isn't stuck in tar
			/// </summary>
			/// <returns>True when it does</returns>
			private bool InPullRange()
			{
				if (IsGrave(loot))
				{
					return(!VikingGraves.InTar(loot) && Vector3.Distance(loot.transform.position, life.transform.position + Vector3.up) <= GrabRange);
				}
				ItemDrop drop = loot.GetComponent<ItemDrop>();
				return(drop != null && !drop.InTar() && Vector3.Distance(drop.transform.position, life.transform.position + Vector3.up) <= GrabRange);
			}

			/// <summary>
			/// Gets the item the viking goes for - the loot on the ground, or for a viking's tombstone the first thing in it
			/// the viking has room for and wants (see Wants), which is noted as graveThing
			/// </summary>
			/// <returns>The item, or null for a tombstone holding nothing the viking wants</returns>
			private ItemDrop.ItemData WantedItem()
			{
				Container grave = GraveOf(loot);
				if (grave == null)
				{
					graveThing = null;
					return(loot.GetComponent<ItemDrop>().m_itemData);
				}
				List<Container> chests = life.UsableChests();
				graveThing = GraveThings(grave).Find((ItemDrop.ItemData item) => Wants(item, chests));
				return(graveThing);
			}

			/// <summary>
			/// Checks whether the viking still wants the loot it's going for and has room to carry it, weighed the way it was
			/// picked - what an enemy dropped the way FindKillLoot weighs it, and anything else the way FindLoot does
			/// </summary>
			/// <param name="item">The loot, or a thing in the tombstone</param>
			/// <param name="chests">The village's chests the viking may use</param>
			/// <returns>True when it does</returns>
			private bool Wants(ItemDrop.ItemData item, List<Container> chests)
			{
				if (life.CarryRoom(item, CarryLoot) <= 0)
				{
					return(false);
				}
				int carried = life.CarriedLootOf(item);
				System.Predicate<Container> mayPutIn = life.PutInCheck(item, life.PutsAnywhere(), killLoot);
				if (killLoot)
				{
					return(life.WantsKillLoot(item, chests, carried, mayPutIn));
				}
				return(WantsLoot(item, chests, TakesOut(life.village, item, life.CarriesOut()), carried, life.LootWithOthers(PrefabNames.Of(item)), mayPutIn) || life.NeededToRebuild(item));
			}

			/// <summary>
			/// Pulls in the loot the viking couldn't walk up to, the way Player.AutoPickup does (see PullItem), standing
			/// where it got to, and picks up as much of it as the chests take once it's there (see LootAmount) - asking
			/// another game that owns it to hand it over first - then goes for the next lying near it. It's left alone when
			/// it ends up out of reach
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it's gone, or out of reach, and it carries nothing to put away</returns>
			private bool Pull(float dt)
			{
				if (!InPullRange())
				{
					life.Avoid(loot);
					life.DebugAvoid(loot, "it got out of reach as it was pulled in, " + Vector3.Distance(loot.transform.position, life.transform.position + Vector3.up).ToString("F1") + "m from its middle");
					Release();
					loot = null;
					pulling = false;
					return(life.CarriedLoot() == null);
				}
				if (!OwnItem(loot))
				{
					RequestItem(loot);
					return(false);
				}
				life.ai.StopMoving();
				life.Face(loot.transform.position);
				// A viking's tombstone can't be pulled in, so what's in it is taken as it would be once it came
				if (!IsGrave(loot) && !PullItem(loot.GetComponent<ItemDrop>(), life.transform.position + Vector3.up, dt))
				{
					return(false);
				}
				NotePicked(loot);
				bool took = life.PickUpDrop(loot, "Looted", true, life.PutsAnywhere(), graveThing, killLoot);
				if (took)
				{
					life.TakeUpGear();
				}
				NoteTake(took);
				Release();
				loot = null;
				pulling = false;
				PickNext();
				return(loot == null && life.CarriedLoot() == null);
			}

			/// <summary>
			/// Notes whether the viking got any of the loot it reached for, writing a miss to the log, and has it leave the
			/// loot alone for AvoidTime after TakeTries misses in a row, rather than reach for it over and over
			/// </summary>
			/// <param name="took">Whether it got any</param>
			private void NoteTake(bool took)
			{
				if (took)
				{
					takeMisses.Remove(lootId);
					return;
				}
				if (loot == null || !loot.IsValid())
				{
					return;
				}
				takeMisses.TryGetValue(lootId, out int misses);
				misses++;
				string why = TakeMissWhy();
				TestLog.Count("Loot reached with nothing taken, by why", why);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " reached " + Utils.GetPrefabName(loot.gameObject) + " at " + Coords.Of(loot.transform.position, "F1") + " and took nothing - " + why + ", try " + misses + " of " + TakeTries + ((misses >= TakeTries) ? ", so it leaves it alone for a while" : ""));
				}
				if (misses < TakeTries)
				{
					takeMisses[lootId] = misses;
					return;
				}
				takeMisses.Remove(lootId);
				life.Avoid(loot, AvoidTime, NothingTaken);
			}

			/// <summary>
			/// Works out why the viking got nothing of the loot it just reached for, for the log and the totals (see
			/// PickUpLoot and PickUpDrop)
			/// </summary>
			/// <returns>Why</returns>
			private string TakeMissWhy()
			{
				if (pulling ? !IsKillDrop(loot) : !IsLoot(loot))
				{
					return("it's on the move, open or not loot anymore");
				}
				if (!loot.IsOwner())
				{
					return("another game owns it");
				}
				Container grave = GraveOf(loot);
				if (grave != null && life.GraveThing(grave, graveThing) == null)
				{
					return("what it wanted isn't in the tombstone");
				}
				return("no room for it");
			}

			/// <summary>
			/// Walks to the best chest for what it carries (see FindChestFor), opens it and puts in as much as it takes,
			/// going on to the next chest with the rest - leaving a chest it can't get to alone and trying another. With no
			/// chest it may use taking any of it, it waits by one with room that a player or another game has open, for up
			/// to BusyWaitTime seconds (see WaitForBusyChest), as a city keeps each item in only a chest or two, and then
			/// puts it in another chest of the same building for now (see StopGapChestFor). Once no
			/// chest takes any more of it, what a missing piece takes to build back, like a destroyed barrel's hoop, it keeps
			/// to build the piece back (see KeepForRebuild), and ammo goes to the village's archers whose bows shoot it, as
			/// spares (see GiveSpareAmmo). Something the vikings don't use that no chest takes - because the chests hold enough of
			/// it, or have no slot left for it (see NoChestWhy) - it carries out of the village and drops on the
			/// village's pile there instead (see FindDumpSpot). It holds on to it at dusk and at night (see HoldUntilDay),
			/// while it may not leave (see HoldOn), and while there's nowhere to drop it or still danger where it last turned
			/// back (see DumpDangerStays), for up to DumpGiveUpTime seconds before it puts it down where it stands - looking
			/// again only once DumpRetryTime has passed since it last held on to something, in this job or one before. A city
			/// viking whose profession keeps it in the city puts it down where it stands, for one who may leave to carry out,
			/// as it does wood or food no chest has room for, and any city viking puts down coins, to lie there until a coin
			/// chest has room (see TakesOut). At night inside its city's walls it holds on to what only a chest outside them
			/// takes until the morning (see WaitsForMorning)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="carried">The loot it carries</param>
			/// <returns>True once it carries nothing else to put away but what it holds on to for now</returns>
			private bool PutAway(float dt, ItemDrop.ItemData carried)
			{
				if (farmWorker != null && carried.m_dropPrefab != null)
				{
					handled.Add(carried.m_dropPrefab.name);
				}
				if (dumping)
				{
					return(Dump(dt));
				}
				// Waiting by a chest another has open, it looks again as soon as that chest is free, and for any other chest
				// every RoomCheckInterval
				if (busyChest != null && Time.time < nextRoomCheck && !life.Usable(busyChest))
				{
					WaitByBusyChest(dt);
					return(false);
				}
				if (chest == null || !life.Usable(chest) || Time.time >= nextRoomCheck)
				{
					nextRoomCheck = Time.time + RoomCheckInterval;
					// A chest that takes only part of it stays the one it's at while it's still the best there is, and a
					// stop-gap chest while no chest that keeps it takes any. Night falling with it still inside its city's walls
					// turns it back from one outside them
					bool shutOff = (chest != null && life.KeepsLootInside() && !CityBounds.Inside(life.village, chest.transform.position));
					if (chest == null || shutOff || !life.Usable(chest) || stopGap || !HasRoom(chest, carried, life.UsableChests()))
					{
						Container found = life.FindChestFor(carried);
						if (found == null && stopGap && !shutOff && chest != null && life.Usable(chest) && StopGapRoom(chest, carried) > 0)
						{
							found = chest;
						}
						else
						{
							stopGap = false;
						}
						if (found != chest)
						{
							chest = found;
							actAt = -1f;
						}
					}
					if (chest == null && WaitForBusyChest(dt, carried))
					{
						return(false);
					}
					// Once it has given up waiting, it puts it in a chest of the same building for now
					if (chest == null && givenUpChest != null)
					{
						chest = life.StopGapChestFor(carried, givenUpChest);
						stopGap = (chest != null);
						actAt = -1f;
					}
					if (chest == null)
					{
						life.ai.StopMoving();
						if (KeepsUnstored())
						{
							return(HoldOn(carried));
						}
						// What a missing piece takes to build back, like a destroyed barrel's hoop, it keeps to build it
						if (life.KeepForRebuild(carried))
						{
							return(NextCarried() == null);
						}
						if (life.WaitsForMorning(carried, life.PutsAnywhere()))
						{
							return(HoldUntilDay(carried, "its chest is outside the city's walls"));
						}
						if (KindOf(carried) != StoreKind.Other)
						{
							life.PutDownLoot(false, "no chest has room for it", life.DescribeKeepers(carried), carried);
							return(NextCarried() == null);
						}
						// Ammo the village's archers shoot they carry as spares, and only what's past that is thrown away
						if (life.GiveSpareAmmo(carried))
						{
							return(NextCarried() == null);
						}
						if (!TakesOut(life.village, carried, true))
						{
							life.PutDownLoot(false, "no chest has room for it, and it stays in the city", life.DescribeKeepers(carried), carried);
							return(NextCarried() == null);
						}
						// A city viking whose profession keeps it in the city never may carry it out, so it leaves it where it
						// stands for one who may
						if (life.KeptToCity())
						{
							life.PutDownLoot(false, "no chest has room for it, and its work keeps it in the city", life.DescribeKeepers(carried), carried);
							return(NextCarried() == null);
						}
						if (IsNight() || IsDusk())
						{
							return(HoldUntilDay(carried, "no chest takes it, and it's only carried out by day"));
						}
						// The wait lasts past the job it began in, which ends as the viking runs home, so a job putting away the
						// rest of what it carries holds on to this until it's over
						if (Time.time < life.dumpAgainAt)
						{
							return(HoldOn(carried));
						}
						if (!life.MayLeave())
						{
							life.dumpAgainAt = Time.time + DumpRetryTime;
							return(HoldOn(carried));
						}
						dumpWhy = life.NoChestWhy(carried, out dumpDetail);
						if (life.DumpDangerStays() || !life.FindDumpSpot(carried, out dumpSpot))
						{
							if (life.DumpLater())
							{
								return(HoldOn(carried));
							}
							life.PutDownLoot(true, dumpWhy, dumpDetail + ", and there's been nowhere outside the village to drop it for " + DumpGiveUpTime.ToString("F0") + "s - on the last look: " + life.dumpMissWhy, carried);
							return(NextCarried() == null);
						}
						life.dumpNowhereSince = -1f;
						dumpItem = carried;
						dumping = true;
						life.UpdateOuting(true);
						return(false);
					}
					EndBusyWait("a chest was free");
				}
				if (actAt >= 0f)
				{
					if (Time.time < actAt)
					{
						return(false);
					}
					actAt = -1f;
					if (life.PutLoot(chest, carried, int.MaxValue, stopGap))
					{
						// What it still carries - the rest of a stack the chest took part of, or more loot - goes in the
						// same chest when that takes all of it, or else in the best chest for it
						nextRoomCheck = 0f;
						return(NextCarried() == null);
					}
					chest = null;
					return(false);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview, AvoidTime, life.ChestWalkNotCounted());
						chest = null;
					}
					return(false);
				}
				life.Face(chest.transform.position);
				VikingPoses.Interact(life.humanoid);
				life.ShowChestOpen(chest);
				actAt = Time.time + ReachTime;
				return(false);
			}

			/// <summary>
			/// Waits by the nearest chest with room for what the viking carries that another viking or a player has open
			/// (see BusyChestFor), walking up to it first - for up to BusyWaitTime seconds in all in the job, after which it
			/// doesn't wait again
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="carried">The loot it carries</param>
			/// <returns>True while it waits, false once there's no such chest or it has waited long enough</returns>
			private bool WaitForBusyChest(float dt, ItemDrop.ItemData carried)
			{
				if (busyGivenUp)
				{
					return(false);
				}
				Container busy = life.BusyChestFor(carried);
				if (busy == null)
				{
					EndBusyWait("no chest another had open had room for it any more");
					return(false);
				}
				if (busySince < 0f)
				{
					busySince = Time.time;
					if (TestLog.On || Player.m_debugMode)
					{
						string holder = life.ChestHolder(busy, out string holderKind);
						TestLog.Count("Busy chests written to the log, by who had them open", holderKind);
						Plugin.Log.LogInfo("Busy chest: " + TestLog.Name(life.humanoid, "F1") + " (" + Describe() + ") waits by " + Utils.GetPrefabName(busy.gameObject) + " at " + Coords.Of(busy.transform.position, "F1") + ", " + Utils.DistanceXZ(busy.transform.position, life.transform.position).ToString("F1") + "m off, " + holder + ", to put away " + carried.m_stack + " " + TestLog.ItemName(carried) + " - no chest it may use takes any of it" + life.DescribeKeepers(carried));
					}
				}
				else if (Time.time - busySince >= BusyWaitTime)
				{
					EndBusyWait("gave up after " + BusyWaitTime.ToString("F0") + "s");
					busyGivenUp = true;
					givenUpChest = busy;
					return(false);
				}
				busyChest = busy;
				WaitByBusyChest(dt);
				return(true);
			}

			/// <summary>
			/// Walks up to the chest the viking waits for and stands by it, leaving it alone for a while, like any chest,
			/// when it can't get to it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void WaitByBusyChest(float dt)
			{
				if (busyChest == null)
				{
					return;
				}
				if (!life.AtChest(busyChest))
				{
					life.GoToChest(dt, busyChest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(busyChest.m_nview);
						busyChest = null;
					}
					return;
				}
				life.ai.StopMoving();
				life.Face(busyChest.transform.position);
			}

			/// <summary>
			/// Stops waiting for a chest another viking or a player has open, counting how the wait ended when there was one
			/// </summary>
			/// <param name="how">How it ended, for the totals</param>
			private void EndBusyWait(string how)
			{
				if (busySince >= 0f)
				{
					TestLog.Count("Waits by a chest another had open, by how they ended", how);
				}
				busySince = -1f;
				busyChest = null;
			}

			/// <summary>
			/// Lets go of the loot it was after
			/// </summary>
			private void Release()
			{
				if (lootId != ZDOID.None)
				{
					Release(lootId);
					lootId = ZDOID.None;
				}
			}

			/// <summary>
			/// Walks out of the village to where it drops what no chest takes, and drops it there, marked so no viking
			/// stores it again - dropping it where it got to when it can't get there. When dusk falls with it still on the
			/// village's ground, it turns back and holds on to it until day (see HoldUntilDay), and once past the village's
			/// edge it goes on to drop it, then heads home as its job is done. With danger near it outside, it heads home with
			/// it at once (see TurnBackFromDanger). When the chests have room for all of it before it's past the village's
			/// edge, it goes back to putting it away (see RoomForDump)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's dropped it, or turned back, and carries nothing else to put away</returns>
			private bool Dump(float dt)
			{
				if (!life.LootInVillage(life.transform.position) && life.DangerNear(life.transform.position))
				{
					return(TurnBackFromDanger());
				}
				if ((IsNight() || IsDusk()) && life.village.Contains(life.transform.position))
				{
					ItemDrop.ItemData kept = dumpItem;
					life.ai.StopMoving();
					dumpItem = null;
					dumping = false;
					return(HoldUntilDay(kept, "dusk fell on its way out of the village with it"));
				}
				if (RoomForDump())
				{
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " turns back with the " + dumpItem.m_stack + " " + TestLog.ItemName(dumpItem) + " it was carrying out of the village, the chests having room for all of it now");
					}
					TestLog.Count("Trips carrying loot out of the village turned back, the chests having room", TestLog.ItemName(dumpItem));
					turnedBackWith.Add(dumpItem);
					life.ai.StopMoving();
					dumpItem = null;
					dumping = false;
					chest = null;
					nextRoomCheck = 0f;
					life.UpdateOuting(false);
					return(false);
				}
				if (Utils.DistanceXZ(dumpSpot, life.transform.position) > DumpArrive && !life.Go(dt, dumpSpot, DumpArrive, false))
				{
					return(false);
				}
				life.moveFailed = false;
				life.ai.StopMoving();
				VikingPoses.Interact(life.humanoid);
				life.PutDownLoot(true, dumpWhy, dumpDetail, dumpItem);
				dumpItem = null;
				dumping = false;
				chest = null;
				return(NextCarried() == null);
			}

			/// <summary>
			/// Checks whether the chests have room after all for what the viking is carrying out of the village, looking every
			/// RoomCheckInterval while it's still in the village - for all of it, past what others bring there (see
			/// FitsAfterAll), in the chests it may put it in (see PutInCheck), and never again for a stack it has turned back
			/// with already
			/// </summary>
			/// <returns>True when they do</returns>
			private bool RoomForDump()
			{
				if (Time.time < nextRoomCheck || turnedBackWith.Contains(dumpItem) || !life.village.Contains(life.transform.position))
				{
					return(false);
				}
				nextRoomCheck = Time.time + RoomCheckInterval;
				int coming = life.LootWithOthers(PrefabNames.Of(dumpItem));
				int room = LootRoom(dumpItem, life.UsableChests(), dumpItem.m_stack + coming, life.PutInCheck(dumpItem, life.PutsAnywhere()));
				return(FitsAfterAll(dumpItem.m_stack, room, coming));
			}

			/// <summary>
			/// Has the viking head home with what it's carrying out of the village, with danger near it (see DangerNear) -
			/// holding on to it for DumpRetryTime (see DumpLater), or until day at dusk or at night, and noting where it
			/// turned back, so it doesn't set out again while there's still danger near there (see DumpDangerStays)
			/// </summary>
			/// <returns>True when it carries nothing else to put away</returns>
			private bool TurnBackFromDanger()
			{
				ItemDrop.ItemData kept = dumpItem;
				dumpItem = null;
				dumping = false;
				life.dumpDangerAt = life.transform.position;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Loot: " + TestLog.Name(life.humanoid, "F1") + " heads home with the " + kept.m_stack + " " + TestLog.ItemName(kept) + " it was carrying out of the village, a monster near it, " + Utils.DistanceXZ(dumpSpot, life.transform.position).ToString("F1") + "m short of where it drops it");
				}
				TestLog.Count("Trips carrying loot out of the village turned back, a monster near", TestLog.ItemName(kept));
				life.Flee(FleeReason.Forage);
				if (IsNight() || IsDusk())
				{
					return(HoldUntilDay(kept, "a monster was near on its way out of the village with it"));
				}
				life.DumpLater();
				return(HoldOn(kept));
			}

			/// <summary>
			/// Checks whether the loot the viking is after lies outside the village, or it's taking what no chest takes
			/// out of the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(dumping || (loot != null && !life.village.Contains(loot.transform.position)));
			}

			/// <summary>
			/// Notes for the totals that a city's Farmer or Farm Guard picks up loot from the ground (see CountFarmLoot)
			/// </summary>
			/// <param name="view">The loot - for a viking's tombstone, the thing in it is graveThing</param>
			private void NotePicked(ZNetView view)
			{
				if (farmWorker == null || view == null)
				{
					return;
				}
				string prefab = ((IsGrave(view) && graveThing != null) ? graveThing.m_dropPrefab.name : Utils.GetPrefabName(view.gameObject));
				pickedHere.Add(prefab);
				handled.Add(prefab);
			}

			/// <summary>
			/// Counts a city's Farmer's or Farm Guard's loot job for the totals by the kinds of things it handled (see
			/// FarmLootKind), and each thing by its kind
			/// </summary>
			private void CountFarmLoot()
			{
				if (farmWorker == null)
				{
					return;
				}
				List<string> kinds = new List<string>();
				foreach (string prefab in handled)
				{
					bool tool = (System.Array.IndexOf(CityTools.Tools, prefab) >= 0);
					string kind = FarmLootKind(tool, !tool && CropYield(prefab), pickedHere.Contains(prefab), afterFight);
					kinds.Add(kind);
					TestLog.Count("City farm workers' loot, by what it was", farmWorker + ", " + kind + ": " + prefab);
				}
				TestLog.Count("City farm workers' loot jobs, by what they handled", FarmLootKey(farmWorker, kinds));
			}

			/// <summary>
			/// Lets go of the loot it was after, keeping what it carries for the next time it puts loot away, and counts it
			/// for a city's Farmer or Farm Guard (see CountFarmLoot)
			/// </summary>
			public override void End()
			{
				Release();
				EndBusyWait("the job ended");
				CountFarmLoot();
			}
		}
	}
}
