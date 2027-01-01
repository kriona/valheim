using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Resting at night in a bed, chair or on the floor (see RestJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far ahead of every other bed a viking puts the bed a sign marks as the bed of the one who works in its
		/// building, when it's the one (see CityMarks.WorkBeds) - ahead of the bed it holds as its own too, in the score
		/// FindBed picks by
		/// </summary>
		private const float WorkBedFirst = 20000f;

		/// <summary>
		/// The beds the vikings this client runs couldn't get to, which each passes over for a game day (see
		/// UnreachableBeds)
		/// </summary>
		private static readonly UnreachableBeds unreachableBeds = new UnreachableBeds();

		/// <summary>
		/// The game's time now, in seconds, for the beds the vikings pass over (see UnreachableBeds)
		/// </summary>
		/// <returns>The time</returns>
		private static double BedClock()
		{
			return((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : 0.0);
		}

		/// <summary>
		/// Resting at night - lying in a free bed in the village, or else sitting on a chair or the floor of its house
		/// until a bed comes free (see TakeFreedBed) - and getting up in the morning, after a moment and maybe with a
		/// stretch
		/// </summary>
		private class RestJob : Job
		{
			private Bed bed;
			private Chair chair;
			private VillagePaths.House house;
			private bool hasHouse;
			private Vector3 spot;
			private bool hasSpot;

			/// <summary>
			/// Where the viking walks to for its bed - the floor beside it, or the bed's own spot when that has no navmesh
			/// (see AimAt)
			/// </summary>
			private Vector3 walkTo;
			private bool spotIndoors;
			private bool settled;
			private Vector3 settledAt;
			private int floorTries;
			private int bedTries;

			/// <summary>
			/// Whether it has gone around an open door between it and its bed on this try, which it does once a try
			/// </summary>
			private bool wentAroundLeaf;
			private float retryAt;
			private float nextRenew;
			private float nextBedLook;
			private float wakeAt = -1f;
			private float stretchUntil = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			public RestJob(VillageLife owner) : base(owner)
			{
			}

			/// <summary>
			/// Describes where the viking rests and whether it's settled down there
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				string where = ((bed != null) ? "bed" : ((chair != null) ? "chair" : (!hasSpot ? "nowhere" : (hasHouse ? "floor" : "the ground by the fire"))));
				return("Rest on " + where + (settled ? ", settled" : ", on the way") + ((wakeAt >= 0f) ? ", waking" : ""));
			}

			/// <summary>
			/// Picks where the viking rests - a free bed, its home's first, then a chair in its home, then a spot on its
			/// home's floor, or by the fire when it has no home standing. A city's guest, the trader of a merchant's party
			/// too, has a tavern in place of a home (see GuestTavern), never the house a trader shelters in by day
			/// </summary>
			public override void Begin()
			{
				// A city's guest has the nearest tavern for the night, sitting there when no bed is free
				hasHouse = (life.IsTraveler() ? life.GuestTavern(out house) : life.Home(out house));
				nextBedLook = NextBedLook();
				bed = FindBed(true);
				if (bed != null)
				{
					AimAt(bed);
					return;
				}
				// With no house of the village standing, it rests out by the fire
				if (!hasHouse)
				{
					spot = life.village.RallyPoint();
					hasSpot = true;
					return;
				}
				chair = FindChair(house);
				if (chair != null)
				{
					spot = chair.m_attachPoint.position;
					hasSpot = true;
					return;
				}
				PickFloorSpot();
			}

			/// <summary>
			/// Sets where the viking lies down in a bed and where it walks to for it - the floor beside the bed, on the side
			/// facing the viking where that has navmesh (see FloorBeside), since the bed's own spot stands on its top, often
			/// with no navmesh within a meter and a half. The door checks, climbing path and walk all head there, so a path
			/// to a loft's bed runs up the stairs to its foot rather than to wherever the navmesh nearest the bed's top
			/// happens to be. With no navmesh on the floor beside the bed, it walks to the bed's own spot
			/// </summary>
			/// <param name="target">The bed</param>
			private void AimAt(Bed target)
			{
				spot = target.m_spawnPoint.position;
				walkTo = (life.FloorBeside(target, out Vector3 floor, out int _) ? floor : spot);
				hasSpot = true;
				wentAroundLeaf = false;
			}

			/// <summary>
			/// Picks a spot on its home's floor to rest on (see FloorSpot), noting whether it's indoors
			/// </summary>
			private void PickFloorSpot()
			{
				spot = FloorSpot(house, out spotIndoors);
				hasSpot = true;
			}

			/// <summary>
			/// Checks whether the viking stands inside its home - within its bounds, not on its roof, and indoors (see
			/// Indoors) when the spot it walked to is
			/// </summary>
			/// <returns>True when it does</returns>
			private bool Inside()
			{
				Vector3 position = life.transform.position;
				if (!hasHouse || !Village.InHouse(house, position, -0.5f) || NavmeshRoofs.OnRoof(position))
				{
					return(false);
				}
				return(!spotIndoors || Indoors(position, Village.HasDownstairsDoor(house, Village.Doors(house))));
			}

			/// <summary>
			/// Checks whether the viking stands level with the chair it sits on - its feet within SeatLevelHeight of the
			/// piece's own height - or rests on the floor or by the fire
			/// </summary>
			/// <returns>True when it does</returns>
			private bool LevelWithSeat()
			{
				if (chair == null)
				{
					return(true);
				}
				ZNetView view = chair.GetComponentInParent<ZNetView>();
				Transform piece = ((view != null) ? view.transform : chair.transform);
				return(Mathf.Abs(life.transform.position.y - piece.position.y) <= SeatLevelHeight);
			}

			/// <summary>
			/// Walks to where it rests and lies or sits down, keeps its bed claimed through the night, and gets up once
			/// the night is over, or a city viking once its schedule's sleep is (see SleepTime) - sitting on its home's floor only once it's inside, or by the fire with no house of the
			/// village standing, and going back to its spot when it's pushed off it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's up in the morning</returns>
			public override bool Tick(float dt)
			{
				if (!life.SleepTime())
				{
					return(WakeUp());
				}
				// Once the players have slept through the night, a village viking still on its way to bed stays up (see
				// Bedtime), while a city viking keeps to its schedule, which says when it sleeps and gets up (see SleepTime)
				if (!settled && SleepSkip.SleptThroughNight() && !life.CityActivity().HasValue)
				{
					return(true);
				}
				// A viking picked as the watch after it settled down gets up to keep watch, with a word when it was asleep in
				// bed - woken by the one handing it over, most likely
				if (life.IsWatch())
				{
					if (life.inBed)
					{
						VikingSpeech.Chatter(life.humanoid, VikingSpeech.Woken(), VikingSpeech.TalkTime, true);
					}
					return(true);
				}
				if (bed == null && Time.time >= nextBedLook)
				{
					nextBedLook = NextBedLook();
					TakeFreedBed();
				}
				if (!hasSpot || Time.time < retryAt)
				{
					life.ai.StopMoving();
					return(false);
				}
				if (!settled)
				{
					if (bed != null && bed.GetOwner() != 0L)
					{
						// A player claimed the bed
						return(true);
					}
					if (bed != null && Time.time >= nextRenew)
					{
						nextRenew = Time.time + ClaimRenew;
						if (!life.ClaimObject(bed.GetComponent<ZNetView>()))
						{
							// Another viking got there first
							return(true);
						}
					}
					// A bed or chair is walked to within reach of it, since the piece itself stands in the way, and a bed is lain
					// on as soon as the viking reaches it on the way, as a player does
					float reach = ((bed != null || chair != null) ? 1.5f : 0.6f);
					if (bed != null && life.Reaches(bed.gameObject))
					{
						life.ai.StopMoving();
						life.ResetStuck();
						life.EndLeafWalkInReach();
						life.moveFailed = false;
					}
					// One standing under its bed or chair on the floor below, like in a barracks' training room under its bunks,
					// climbs its path to the stairs rather than taking itself as there (see GoUp)
					else if (!life.GoUp(dt, ((bed != null) ? walkTo : ((chair != null) ? life.SeatFloor(chair) : spot)), reach, false))
					{
						return(false);
					}
					else if (!life.moveFailed && (bed != null || !LevelWithSeat()))
					{
						// The walk measures how near it got from above, so one that stopped on the stairs, or stands on a floor
						// above the chair, is held up short of it - as is one whose walk ended where it can't reach its bed
						if (bed != null)
						{
							// The house's own door, swung open into the room, can stand between it and the bed
							if (!wentAroundLeaf && life.GoAroundLeafInReach(bed.gameObject, walkTo))
							{
								wentAroundLeaf = true;
								return(false);
							}
							// The walk stops up to its reach short of the floor beside the bed, where a pole or wall can still stand
							// between, so it steps on the rest of the way first
							if (life.StepOnAlongPath(bed.gameObject, walkTo))
							{
								return(false);
							}
							life.NoteReachMiss(bed.gameObject, walkTo);
						}
						life.moveFailed = true;
					}
					bool failed = life.moveFailed;
					life.moveFailed = false;
					// Held up on the way, like in a crowded doorway, it keeps its bed and tries again after a moment
					if (failed && bed != null && bedTries < BedRetries)
					{
						bedTries++;
						wentAroundLeaf = false;
						retryAt = Time.time + BedRetryWait;
						return(false);
					}
					// Still held up, it tries another bed, and only once there's none does it rest on the floor
					bool missedBed = (failed && bed != null);
					if (missedBed && PassOverBed())
					{
						return(false);
					}
					if (missedBed || (failed && chair != null))
					{
						if (chair != null)
						{
							life.ReleaseObject(chair.GetComponentInParent<ZNetView>());
						}
						bed = null;
						chair = null;
						// With no house of the village standing, it rests out by the fire instead
						if (!hasHouse)
						{
							spot = life.village.RallyPoint();
							return(false);
						}
						// Held up short of the bed, it can be in a doorway, which the house's bounds can take in - so it walks to a
						// spot on the floor clear of the doors, and only sits where it stands when it can't get there either
						PickFloorSpot();
						return(false);
					}
					// One resting out by the fire, with no house standing, settles wherever it got to
					if (bed == null && chair == null && hasHouse && !Inside())
					{
						// Its way in was blocked, or its spot is just past a wall from where it stands
						floorTries++;
						if (floorTries % RestFloorTries == 0)
						{
							retryAt = Time.time + RestRetryWait;
						}
						PickFloorSpot();
						return(false);
					}
					SettleDown();
					return(false);
				}
				// A player who claims the bed has it at once - the viking gets straight up and finds another
				if (bed != null && bed.GetOwner() != 0L)
				{
					return(true);
				}
				if (bed != null && Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(bed.GetComponent<ZNetView>());
				}
				if (life.attachPoint == null)
				{
					life.ai.StopMoving();
					if (Utils.DistanceXZ(life.transform.position, settledAt) > PushedDistance)
					{
						StandUp();
						spot = settledAt;
						walkTo = settledAt;
					}
				}
				return(false);
			}

			/// <summary>
			/// Picks when a viking resting without a bed next looks for one that has come free, spread so the vikings of a
			/// village don't all look at once
			/// </summary>
			/// <returns>The time, in Time.time's seconds</returns>
			private static float NextBedLook()
			{
				return(Time.time + BedLookInterval * Random.Range(1f - BedLookSpread, 1f + BedLookSpread));
			}

			/// <summary>
			/// Takes a bed that has come free since the viking began resting on a chair, the floor or by the fire - getting
			/// up, letting go of its chair and heading for the bed, as it would have at bedtime had the bed been free then.
			/// The beds a tavern shares fill up at bedtime with vikings on their way to them, and come free again when one
			/// is passed over or its claim runs out
			/// </summary>
			private void TakeFreedBed()
			{
				Bed free = FindBed(false);
				if (free == null)
				{
					return;
				}
				string from = ((chair != null) ? "chair" : (hasHouse ? "floor" : "ground by the fire"));
				Plugin.Log.LogInfo("Rest: " + life.LogName() + " gets up off the " + from + " for the bed at " + Coords.Of(free.transform.position) + ", which has come free" + (settled ? "" : ", before it got there"));
				TestLog.Count("Beds come free in the night, by where the viking rested", from);
				StandUp();
				if (chair != null)
				{
					life.ReleaseObject(chair.GetComponentInParent<ZNetView>());
					chair = null;
				}
				bed = free;
				AimAt(free);
				bedTries = 0;
				floorTries = 0;
				retryAt = 0f;
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Gives up on the bed it couldn't get to, passing it over for a game day (see UnreachableBeds), and looks for
			/// another free bed (see FindBed) - writing to the log what it does next, and counting it
			/// </summary>
			/// <returns>True when it found another bed and is on its way there, or false when it rests on the floor, or by
			/// the fire with no house of the village standing, with the bed let go</returns>
			private bool PassOverBed()
			{
				Bed missed = bed;
				ZNetView view = missed.GetComponent<ZNetView>();
				if (view != null && view.IsValid())
				{
					double day = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800.0);
					unreachableBeds.Note(life.nview.GetZDO().m_uid, view.GetZDO().m_uid, BedClock(), day);
				}
				life.ReleaseObject(view);
				bed = null;
				Bed next = FindBed(true);
				string rests = ((next != null) ? "another bed" : (hasHouse ? "the floor" : "by the fire"));
				string then = ((next != null) ? "tries the bed at " + Coords.Of(next.transform.position) + " instead" : (hasHouse ? "rests on the floor instead" : "rests out by the fire instead"));
				Plugin.Log.LogInfo(life.LogName() + " couldn't reach the bed at " + Coords.Of(missed.transform.position) + ", so it passes it over for a day and " + then + life.DescribeBedMiss(missed, walkTo));
				TestLog.Count("Beds out of reach, by where the viking rests then", rests);
				if (next == null)
				{
					return(false);
				}
				bed = next;
				AimAt(next);
				bedTries = 0;
				nextRenew = Time.time + ClaimRenew;
				return(true);
			}

			/// <summary>
			/// Lies down on the bed, sits on the chair, or sits on the floor, putting away its torch - counting for the test
			/// log whether a viking sitting on its home's floor is indoors
			/// </summary>
			private void SettleDown()
			{
				settled = true;
				settledAt = life.transform.position;
				nextRenew = Time.time + ClaimRenew;
				life.ai.StopMoving();
				if (life.viking != null)
				{
					life.viking.UpdateTorch();
				}
				if (bed != null)
				{
					life.Attach(bed.m_spawnPoint, bed.gameObject);
					VikingPoses.SetLying(life.humanoid, true);
				}
				else if (chair != null)
				{
					life.Attach(chair.m_attachPoint, chair.gameObject);
					VikingPoses.SetChair(life.humanoid, true);
				}
				else
				{
					VikingPoses.SetSitting(life.humanoid, true);
					if (hasHouse)
					{
						TestLog.Count("Rests on the floor, by where", (Indoors(life.transform.position, Village.HasDownstairsDoor(house, Village.Doors(house))) ? "indoors" : "outside the walls"));
					}
					Plugin.Log.LogInfo("Rest: " + life.LogName() + " sits down for the night " + DescribeFloor(life.transform.position));
				}
			}

			/// <summary>
			/// Describes where the viking sits down on the floor for the log - how far in from the edge of its home's
			/// bounds, with their size and which way the house is turned, whether it's under a roof and in a door's room
			/// and whether an indoor spot was found, or out by the fire with no house standing
			/// </summary>
			/// <param name="position">Where it sits</param>
			/// <returns>The description</returns>
			private string DescribeFloor(Vector3 position)
			{
				if (!hasHouse)
				{
					return("out by the fire, with no house of the village standing");
				}
				Vector2 half = Village.HouseHalf(house);
				bool hasDoors = Village.HasDownstairsDoor(house, Village.Doors(house));
				bool roofed = VikingWeather.UnderRoof(position + Vector3.up * IndoorRoofHeight);
				bool inRoom = (hasDoors && VikingDoors.InRoom(position));
				string room = (!hasDoors ? "with no doors downstairs" : (inRoom ? "in a door's room" : "in no door's room"));
				return("on the floor of its home at " + Coords.Of(house.Center) + ", " + Village.HouseDepth(house, position).ToString("F1") + "m in from the edge of its bounds - " + (half.x * 2f).ToString("F1") + " by " + (half.y * 2f).ToString("F1") + "m, turned " + house.Yaw.ToString("F0") + " degrees - " + (roofed ? "under a roof" : "open to the sky") + ", " + room + (spotIndoors ? "" : ", no spot indoors found") + (NavmeshRoofs.OnRoof(position) ? ", on its roof" : "") + ", after " + floorTries + " tries to get in");
			}

			/// <summary>
			/// Gets up a while after the night ends (see WakeDelayMin), stretching half the time and otherwise yawning half
			/// the time
			/// </summary>
			/// <returns>True once it's up and done stretching</returns>
			private bool WakeUp()
			{
				life.ai.StopMoving();
				if (!settled)
				{
					return(true);
				}
				if (wakeAt < 0f)
				{
					wakeAt = Time.time + WakeDelayMin + SpreadDelay();
				}
				if (Time.time < wakeAt)
				{
					return(false);
				}
				if (stretchUntil < 0f)
				{
					if (bed != null)
					{
						life.body.Rest.Woke(bed.m_spawnPoint.position);
					}
					StandUp();
					if (Random.value >= StretchChance)
					{
						if (Random.value < WakeYawnChance)
						{
							VikingPoses.Yawn(life.humanoid);
						}
						return(true);
					}
					VikingPoses.Stretch(life.humanoid);
					stretchUntil = Time.time + StretchTime;
				}
				return(Time.time >= stretchUntil);
			}

			/// <summary>
			/// Checks whether the viking sits for the night, on a chair or the floor
			/// </summary>
			/// <returns>True while it does</returns>
			public override bool Sitting()
			{
				return(settled && bed == null);
			}

			/// <summary>
			/// Gets off the bed, chair or floor - off a bed onto the floor spot it lay down from, while that's still beside
			/// the bed (see BedLeaveReach), on the floor rather than up on the bed's top and on the navmesh (see
			/// BedSides.GetsUpWhereItLayDown), and otherwise onto the floor beside the bed (see VillageLife.Detach)
			/// </summary>
			private void StandUp()
			{
				if (!settled)
				{
					return;
				}
				settled = false;
				// Every pose is ended, whichever it took, since the bed or chair can be broken while the viking is on it
				VikingPoses.SetLying(life.humanoid, false);
				VikingPoses.SetChair(life.humanoid, false);
				VikingPoses.SetSitting(life.humanoid, false);
				// Standing up on top of the bed, where the game puts a player getting out of one, can leave a viking on a
				// patch of navmesh on the bed with no way down to the floor
				if (bed != null && life.attachPoint != null)
				{
					bool found = NavmeshPoints.FindValidPoint(out Vector3 navmesh, settledAt, BedSides.NavmeshSnap, life.ai.m_pathAgentType);
					bool near = BedSides.NearNavmesh(found, navmesh.y - settledAt.y);
					if (BedSides.GetsUpWhereItLayDown(Utils.DistanceXZ(settledAt, bed.m_spawnPoint.position), BedLeaveReach, settledAt.y, bed.transform.position.y, near))
					{
						life.DetachTo(settledAt);
						return;
					}
				}
				life.Detach();
			}

			/// <summary>
			/// Gets up at once and lets go of its bed or chair
			/// </summary>
			public override void End()
			{
				StandUp();
				if (bed != null)
				{
					life.ReleaseObject(bed.GetComponent<ZNetView>());
				}
				if (chair != null)
				{
					life.ReleaseObject(chair.GetComponentInParent<ZNetView>());
				}
			}

			/// <summary>
			/// Checks whether the viking is lying or sitting down for the night - from settling down until it stands up in
			/// the morning, which can be a while after dawn (see WakeUp)
			/// </summary>
			/// <returns>True while it is</returns>
			public override bool Resting()
			{
				return(settled && (life.SleepTime() || stretchUntil < 0f));
			}

			/// <summary>
			/// Finds a free bed in the village's core, or one a player put up that brought a viking (see VillageBeds) -
			/// one no player has claimed, no other viking holds tonight and no other viking of the village calls its own
			/// - its own bed first, then one in its home, then the nearest, and notes it as the viking's own. The
			/// outposts are left out otherwise, so no one sleeps out there. A city's viking only sleeps in its home or a
			/// tavern, never the Player House, and a bed in the barracks is shared, never noted as anyone's (see CityHomes), nor one a city's guest
			/// sleeps in. An Adventurer only takes a bed in the barracks when it has one to spare (see BarracksSparesBed). A traveler has no home, so a city's guest only sleeps in a tavern. A bed a sign marks as the bed of the one who works in its building (see CityMarks.WorkBeds) is
			/// only ever theirs, and theirs ahead of any other. A tavern's bed a player has rented for the night (see CityInn)
			/// is left to them, and a bed the viking couldn't get to less than a game day ago is passed over (see
			/// UnreachableBeds). A PC or NPC Dvergr only sleeps in a Dvergr's bed, and no one else does (see
			/// PCDvergr.SleepsIn). Passing over the bed it calls its own is logged, with why
			/// </summary>
			/// <param name="logMiss">Whether passing over its own bed is logged when no other bed is found either, which a
			/// viking looking again through the night leaves out</param>
			/// <returns>The bed, or null</returns>
			private Bed FindBed(bool logMiss)
			{
				life.Home(out VillagePaths.House home);
				bool traveler = life.IsTraveler();
				ZDO self = life.nview.GetZDO();
				bool hasOwn = VillageBeds.BedLink.IsSet(self);
				List<CityHomes.Place> places = CityHomes.Places(life.village);
				bool city = (places.Count > 0);
				List<CityMarks.WorkBed> workBeds = (city ? CityMarks.WorkBeds(life.village) : new List<CityMarks.WorkBed>());
				double now = BedClock();
				bool adventurer = (city && !traveler && CityProfessions.OwnOf(self) == CityProfessions.Profession.Adventurer);
				bool? barracksSpares = null;
				Bed best = null;
				bool bestShared = false;
				float bestScore = float.MaxValue;
				foreach (Bed candidate in VillageBeds.Loaded())
				{
					if (!candidate || candidate.m_nview == null || !candidate.m_nview.IsValid())
					{
						continue;
					}
					ZNetView view = candidate.m_nview;
					ZDO zdo = view.GetZDO();
					if (!life.village.InCoreHouse(view.transform.position, 0.5f) && !(zdo.GetBool(VillageBeds.BroughtKey) && life.village.Contains(view.transform.position)))
					{
						continue;
					}
					if (candidate.m_spawnPoint == null || !PCDvergr.SleepsIn(life.IsDvergr(), zdo.GetPrefab()) || candidate.GetOwner() != 0L || !life.IsFree(view) || CityInn.RenterNow(zdo) != 0L || unreachableBeds.PassesOver(self.m_uid, zdo.m_uid, now))
					{
						continue;
					}
					bool inHome = (!traveler && Village.InHouse(home, view.transform.position, 0.5f));
					string design = (city ? CityHomes.DesignAt(places, view.transform.position, 0.5f) : null);
					// A bed a sign marks is only ever the bed of the one who works in its building, who takes it whoever else
					// holds it, and wherever they live
					bool workBed = CityMarks.IsWorkBed(workBeds, zdo, out CityHomes.Place workPlace);
					if (workBed && !CityHomes.WorksIn(self, workPlace))
					{
						continue;
					}
					if (city && (CityPlayerHouse.HasBed(places, zdo) || (!workBed && !CityHomes.MaySleepIn(design, inHome))))
					{
						continue;
					}
					if (adventurer && design != null && CityDesigns.Is(design, CityDesigns.BarracksName))
					{
						if (!barracksSpares.HasValue)
						{
							barracksSpares = BarracksSparesBed(places, self);
						}
						if (!barracksSpares.Value)
						{
							continue;
						}
					}
					bool shared = (city && CityHomes.SharedBed(design));
					ZDO holder = ((shared || workBed) ? null : VillageBeds.Holder(zdo, life.village));
					if (holder != null && holder != self)
					{
						continue;
					}
					float score = Vector3.Distance(view.transform.position, life.transform.position) + (inHome ? 0f : 1000f) - ((holder == self) ? 10000f : 0f) - (workBed ? WorkBedFirst : 0f);
					if (score < bestScore)
					{
						best = candidate;
						bestShared = shared;
						bestScore = score;
					}
				}
				if (best != null && !life.ClaimObject(best.GetComponent<ZNetView>()))
				{
					best = null;
				}
				if (hasOwn && (best == null || !VillageBeds.BedLink.Points(self, best.GetComponent<ZNetView>().GetZDO())) && (logMiss || best != null))
				{
					Plugin.Log.LogInfo("Rest: " + life.LogName() + " passes over its own bed - " + OwnBedMiss(self) +((best != null) ? ", and takes the one at " + Coords.Of(best.transform.position) : ", and has no bed tonight"));
				}
				if (best == null)
				{
					return(null);
				}
				// A city's guest only has the bed for the night, never as its own
				if (!bestShared && !traveler)
				{
					VillageBeds.Hold(self, best.GetComponent<ZNetView>());
				}
				return(best);
			}

			/// <summary>
			/// Checks whether the city's barracks has a bed to spare for the viking, an Adventurer, tonight - counting its
			/// loaded beds, those other Adventurers hold, and the other vikings who call it home (see
			/// CityHomes.SparesBarracksBed), all of its own people, since Vikings and Dvergr each have their own beds
			/// </summary>
			/// <param name="places">The city's buildings (see CityHomes.Places)</param>
			/// <param name="self">The viking's ZDO</param>
			/// <returns>True when it has</returns>
			private bool BarracksSparesBed(List<CityHomes.Place> places, ZDO self)
			{
				List<CityHomes.Place> barracks = places.FindAll((CityHomes.Place place) => CityDesigns.Is(place.Design, CityDesigns.BarracksName));
				int beds = 0;
				int adventurers = 0;
				foreach (Bed candidate in VillageBeds.Loaded())
				{
					if (!candidate || candidate.m_nview == null || !candidate.m_nview.IsValid() || candidate.m_spawnPoint == null || !PCDvergr.SleepsIn(life.IsDvergr(), candidate.m_nview.GetZDO().GetPrefab()) || CityHomes.DesignAt(barracks, candidate.transform.position, 0.5f) == null)
					{
						continue;
					}
					beds++;
					ZNetView view = candidate.m_nview;
					if (!life.IsFree(view) && CityProfessions.OwnOf(ZDOMan.instance.GetZDO(view.GetZDO().GetZDOID(ClaimKey))) == CityProfessions.Profession.Adventurer)
					{
						adventurers++;
					}
				}
				List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>> others = new List<KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>>();
				foreach (Character viking in life.village.Vikings())
				{
					ZDO zdo = viking.m_nview.GetZDO();
					Vector3 home = zdo.GetVec3(Village.HomeKey, Vector3.zero);
					if (CityProfessions.OwnOf(zdo) != CityProfessions.Profession.Adventurer && PCDvergr.Is(zdo) == life.IsDvergr() && barracks.Exists((CityHomes.Place place) => Utils.DistanceXZ(place.House.Center, home) <= CityHomes.Match))
					{
						others.Add(new KeyValuePair<CityProfessions.Profession, CityProfessions.Shift>(CityProfessions.Of(zdo), CityProfessions.ShiftOf(zdo)));
					}
				}
				return(CityHomes.SparesBarracksBed(beds, adventurers, others, DayClock.Now() * 24f, CitySchedule.UntilPartEndNow(self)));
			}

			/// <summary>
			/// Works out why the viking passes over the bed it calls its own, for the log - the first of the reasons
			/// FindBed leaves a bed out that holds for it
			/// </summary>
			/// <param name="self">The viking's ZDO</param>
			/// <returns>The reason</returns>
			private string OwnBedMiss(ZDO self)
			{
				ZDO zdo = VillageBeds.BedLink.Find(self, VillageBeds.LoadedBeds());
				if (zdo == null)
				{
					return("it's gone, or not loaded");
				}
				ZNetView view = ZNetScene.instance.FindInstance(zdo);
				if (view == null || !view.IsValid())
				{
					return("the one at " + Coords.Of(zdo.GetPosition()) + " isn't loaded");
				}
				Vector3 position = view.transform.position;
				string where = "the one at " + Coords.Of(position);
				if (!life.village.InCoreHouse(position, 0.5f) && !zdo.GetBool(VillageBeds.BroughtKey))
				{
					string near = (life.village.NearestCoreHouse(position, out VillagePaths.House core) ? ", " + (-Village.HouseDepth(core, position)).ToString("F1") + "m past the walls of the nearest, at " + Coords.Of(core.Center) : "");
					return(where + " isn't in a house of the village's core" + near);
				}
				Bed candidate = view.GetComponent<Bed>();
				if (candidate == null || candidate.m_spawnPoint == null)
				{
					return(where + " has nowhere to lie");
				}
				if (!PCDvergr.SleepsIn(life.IsDvergr(), zdo.GetPrefab()))
				{
					return(where + (life.IsDvergr() ? " isn't a Dvergr's bed" : " is a Dvergr's bed"));
				}
				if (candidate.GetOwner() != 0L)
				{
					return(where + " was claimed by a player");
				}
				if (unreachableBeds.PassesOver(self.m_uid, zdo.m_uid, BedClock()))
				{
					return(where + " couldn't be reached less than a day ago, so it's passed over for a day from then");
				}
				if (!life.IsFree(view))
				{
					return(where + " is held tonight by another viking");
				}
				if (CityInn.RenterNow(zdo) != 0L)
				{
					return(where + " is rented to " + zdo.GetString(CityInn.RenterNameKey, "a player") + " for the night");
				}
				List<CityHomes.Place> places = CityHomes.Places(life.village);
				if (CityPlayerHouse.HasBed(places, zdo))
				{
					return(where + " is in the Player House");
				}
				string design = CityHomes.DesignAt(places, position, 0.5f);
				if (CityHomes.SharedBed(design))
				{
					return(where + " is in the " + design + ", whose beds are shared, the nearest free first");
				}
				if (CityMarks.IsWorkBed(CityMarks.WorkBeds(life.village), zdo, out CityHomes.Place workPlace) && !CityHomes.WorksIn(self, workPlace))
				{
					return(where + " is marked as the bed of whoever works in the " + workPlace.Design);
				}
				ZDO holder = VillageBeds.Holder(zdo, life.village);
				if (holder != null && holder != self)
				{
					return(where + " is noted as another viking's");
				}
				return(where + " was free, but another won out");
			}

			/// <summary>
			/// Finds a chair in the viking's home that no other viking holds
			/// </summary>
			/// <param name="house">Its home</param>
			/// <returns>The chair, or null</returns>
			private Chair FindChair(VillagePaths.House house)
			{
				List<Chair> seats = LoadedObjects.Chairs.Loaded();
				List<ZNetView> views = LoadedObjects.Chairs.Views();
				for (int i = 0; i < seats.Count; i++)
				{
					ZNetView view = views[i];
					if (!Village.InHouse(house, view.transform.position, 0.5f))
					{
						continue;
					}
					Chair candidate = seats[i];
					if (candidate.m_attachPoint != null && !candidate.m_inShip && life.IsFree(view) && life.ClaimObject(view))
					{
						return(candidate);
					}
				}
				return(null);
			}
		}
	}
}
