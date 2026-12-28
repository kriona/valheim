using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The jobs other mods add (see AddedJobs) - finding one for the viking to do, and what a mod can have it do at one
	/// (see VikingWorker and AddedJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near an object the viking walks to use it at an added job, and the nearest a mod can have it walk to a spot,
		/// in meters
		/// </summary>
		private const float AddedReachNear = 1.5f;
		private const float AddedWalkNear = 0.3f;

		/// <summary>
		/// When the viking next looks for each added job, by its ID, in Time.time seconds
		/// </summary>
		private readonly Dictionary<string, float> addedLookAt = new Dictionary<string, float>();

		/// <summary>
		/// The chest the viking reaches into at an added job, or null, and when it has it open
		/// </summary>
		private Container addedChest;
		private float addedChestAt;

		/// <summary>
		/// The seat the viking has claimed or sits on at an added job, and the chair it's part of, or null, and whether it
		/// sits on the floor
		/// </summary>
		private IdleSeat addedSeat;
		private Chair addedChair;
		private bool addedSat;

		/// <summary>
		/// Finds a job another mod added for the viking to do now, asking each in turn - in the order they were added, or
		/// when it's idle, in a random order, each by its chance
		/// </summary>
		/// <param name="when">When in its day the viking looks</param>
		/// <returns>The job, or null when there's none</returns>
		private Job FindAddedWork(VikingJobTime when)
		{
			if (AddedJobs.All.Jobs.Count == 0 || IsTraveler() || !AddedWorkTime(when))
			{
				return(null);
			}
			List<AddedJobs.Entry> jobs = AddedJobs.All.For(when, AddedLines.KindOf(humanoid), village.IsCity(), VikingGear.Get(VillageCooking.VillageBiome(village)).Biome, CityProfessions.Of(nview.GetZDO()));
			bool idle = (when == VikingJobTime.WhenIdle);
			while (jobs.Count > 0)
			{
				int next = (idle ? Random.Range(0, jobs.Count) : 0);
				AddedJobs.Entry entry = jobs[next];
				jobs.RemoveAt(next);
				if ((addedLookAt.TryGetValue(entry.Id, out float at) && Time.time < at) || (idle && Random.value >= entry.Chance))
				{
					continue;
				}
				PauseAdded(entry);
				VikingWorker worker = new VikingWorker(this, humanoid, VikingVillage.Of(village), entry.Id);
				if (AddedJobs.All.Find(entry, worker))
				{
					return(new AddedJob(this, entry, worker));
				}
				worker.End(true);
				DropPendingClaims();
			}
			return(null);
		}

		/// <summary>
		/// Has the viking leave an added job alone for its pause
		/// </summary>
		/// <param name="entry">The job</param>
		private void PauseAdded(AddedJobs.Entry entry)
		{
			addedLookAt[entry.Id] = Time.time + entry.Pause;
		}

		/// <summary>
		/// Lets go of what the viking claimed as it looked for an added job that had no work for it, so the claims aren't
		/// held for the job it finds instead
		/// </summary>
		private void DropPendingClaims()
		{
			foreach (object key in pendingClaims.ToArray())
			{
				ReleaseWork(key);
			}
		}

		/// <summary>
		/// Checks whether it's a time of day the viking does added jobs at - by day in a village, and in a city in its work
		/// time, or in its free time too for one done when idle - never through a raid or while it's working late
		/// </summary>
		/// <param name="when">When the job is done</param>
		/// <returns>True when it is</returns>
		private bool AddedWorkTime(VikingJobTime when)
		{
			if (village == null || humanoid == null || workingLate || VillageRaids.On(village))
			{
				return(false);
			}
			if (!village.IsCity())
			{
				return(!IsNight() && !IsDusk());
			}
			CitySchedule.Activity? activity = CityActivity();
			return(activity == CitySchedule.Activity.Work || (when == VikingJobTime.WhenIdle && activity == CitySchedule.Activity.Free));
		}

		/// <summary>
		/// Checks whether the viking is at an added job it does when idle, which gives way to any work
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AtIdleAddedJob()
		{
			return(job is AddedJob added && added.Idles);
		}

		/// <summary>
		/// Checks whether the viking would work at a spot (see VikingWorker.WorksAt) - outside a village only while it may
		/// leave it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it would</returns>
		internal bool AddedWorksAt(Vector3 spot)
		{
			return(village != null && CityReaches(spot) && (village.IsCity() || village.Contains(spot) || MayLeave()) && !AvoidsWorkAt(spot) && !Warded(spot));
		}

		/// <summary>
		/// Claims something for the added job the viking looks for or is at
		/// </summary>
		/// <param name="key">What's claimed</param>
		/// <returns>False when another viking has it</returns>
		internal bool AddedClaim(object key)
		{
			return(ClaimWork(key));
		}

		/// <summary>
		/// Walks the viking to a spot
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="spot">The spot</param>
		/// <param name="within">How near it gets, in meters</param>
		/// <param name="run">Whether it runs</param>
		/// <returns>How it's going</returns>
		internal VikingStep AddedWalk(float dt, Vector3 spot, float within, bool run)
		{
			AddedStandUp();
			return(AddedWalked(Go(dt, spot, Mathf.Max(AddedWalkNear, within), run)));
		}

		/// <summary>
		/// Walks the viking up to an object until it reaches it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="thing">The object</param>
		/// <returns>How it's going</returns>
		internal VikingStep AddedReach(float dt, GameObject thing)
		{
			AddedStandUp();
			return(AddedWalked(WalkToReach(dt, thing, thing.transform.position, AddedReachNear)));
		}

		/// <summary>
		/// Works out how a walk is going after a step of it
		/// </summary>
		/// <param name="there">Whether the viking is there or gave up</param>
		/// <returns>How it's going</returns>
		private VikingStep AddedWalked(bool there)
		{
			if (moveFailed)
			{
				moveFailed = false;
				ai.StopMoving();
				return(VikingStep.Failed);
			}
			if (!there)
			{
				return(VikingStep.Going);
			}
			ai.StopMoving();
			return(VikingStep.Done);
		}

		/// <summary>
		/// Turns the viking to face a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		internal void AddedFace(Vector3 spot)
		{
			if (attachPoint == null)
			{
				Face(spot);
			}
		}

		/// <summary>
		/// Sits the viking down on the floor
		/// </summary>
		internal void AddedSit()
		{
			if (!addedSat)
			{
				AddedStandUp();
				ai.StopMoving();
				VikingPoses.SetSitting(humanoid, true);
				addedSat = true;
			}
		}

		/// <summary>
		/// Walks the viking to a seat and sits it down
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="chair">The seat</param>
		/// <returns>How it's going - Done for as long as it sits there</returns>
		internal VikingStep AddedSitOn(float dt, Chair chair)
		{
			if (addedSeat == null || addedChair != chair)
			{
				AddedStandUp();
				ZNetView view = chair.GetComponentInParent<ZNetView>();
				if (chair.m_attachPoint == null || view == null || !view.IsValid() || PlayerSits(chair) || !ClaimObject(view))
				{
					return(VikingStep.Failed);
				}
				addedSeat = new IdleSeat(this, chair, view);
				addedChair = chair;
			}
			if (!addedSeat.Keep())
			{
				AddedStandUp();
				return(VikingStep.Failed);
			}
			if (addedSeat.Seated)
			{
				return(VikingStep.Done);
			}
			VikingStep walk = AddedWalked(Go(dt, addedSeat.WalkTo, addedSeat.Reach, false));
			if (walk == VikingStep.Done)
			{
				addedSeat.Sit();
			}
			else if (walk == VikingStep.Failed)
			{
				AddedStandUp();
			}
			return(walk);
		}

		/// <summary>
		/// Gets the viking up from the floor or its seat, and lets go of the seat
		/// </summary>
		internal void AddedStandUp()
		{
			if (addedSat)
			{
				VikingPoses.SetSitting(humanoid, false);
				addedSat = false;
			}
			if (addedSeat != null)
			{
				addedSeat.Leave();
				addedSeat = null;
				addedChair = null;
			}
		}

		/// <summary>
		/// Checks whether the viking sits at its added job, on the floor or a seat
		/// </summary>
		/// <returns>True while it does</returns>
		private bool AddedSitting()
		{
			return(addedSat || (addedSeat != null && addedSeat.Seated));
		}

		/// <summary>
		/// Has the viking hold an item for show, or nothing
		/// </summary>
		/// <param name="item">The item's prefab name, or null for nothing</param>
		internal void AddedHold(string item)
		{
			if (string.IsNullOrEmpty(item))
			{
				HoldHammer(false);
			}
			else if (ItemOf(item) != null)
			{
				HoldProp(item);
			}
		}

		/// <summary>
		/// Swings what the viking holds for show once
		/// </summary>
		internal void AddedSwing()
		{
			VikingPoses.Swing(humanoid, humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => VikingItems.IsProp(item)));
		}

		/// <summary>
		/// Has the viking reach out to use something
		/// </summary>
		internal void AddedInteract()
		{
			VikingPoses.Interact(humanoid);
		}

		/// <summary>
		/// Has the viking do an emote
		/// </summary>
		/// <param name="emote">The emote</param>
		internal void AddedEmote(string emote)
		{
			VikingPoses.Emote(humanoid, emote);
		}

		/// <summary>
		/// Has the viking say a line, a Dvergr too
		/// </summary>
		/// <param name="line">The line</param>
		internal void AddedSay(string line)
		{
			VillageDvergrSpeech.SayLine(humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
		}

		/// <summary>
		/// Finds the nearest chest holding an item that the viking can use and its work takes it to
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The chest, or null when there's none</returns>
		internal Container AddedChestWith(string item)
		{
			return(ChestWithCraft(item, UsableChests().FindAll((Container chest) => CityReaches(chest.transform.position))));
		}

		/// <summary>
		/// Walks the viking to a chest and opens it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="chest">The chest</param>
		/// <returns>How it's going - Done once the viking has it open and can take from it or put in it</returns>
		private VikingStep AddedOpen(float dt, Container chest)
		{
			AddedStandUp();
			if (chest == null || chest.m_nview == null || !chest.m_nview.IsValid() || !Usable(chest))
			{
				addedChest = null;
				return(VikingStep.Failed);
			}
			if (!AtChest(chest))
			{
				addedChest = null;
				GoToChest(dt, chest);
				if (!moveFailed)
				{
					return(VikingStep.Going);
				}
				moveFailed = false;
				Avoid(chest.m_nview, AvoidTime, ChestWalkNotCounted());
				return(VikingStep.Failed);
			}
			if (addedChest != chest)
			{
				Face(chest.transform.position);
				VikingPoses.Interact(humanoid);
				ShowChestOpen(chest);
				addedChest = chest;
				addedChestAt = Time.time + ReachTime;
			}
			ai.StopMoving();
			if (Time.time < addedChestAt)
			{
				return(VikingStep.Going);
			}
			addedChest = null;
			return(VikingStep.Done);
		}

		/// <summary>
		/// Has the viking take an item out of a chest, walking to it first
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">The most it takes</param>
		/// <returns>How it's going</returns>
		internal VikingStep AddedTake(float dt, Container chest, string item, int count)
		{
			VikingStep step = AddedOpen(dt, chest);
			if (step != VikingStep.Done)
			{
				return(step);
			}
			return((TakeCraft(chest, item, count, false, CarryLoot) > 0) ? VikingStep.Done : VikingStep.Failed);
		}

		/// <summary>
		/// Has the viking put an item it carries in a chest, walking to it first
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">The most it puts in</param>
		/// <returns>How it's going</returns>
		internal VikingStep AddedPut(float dt, Container chest, string item, int count)
		{
			if (AddedCarried(item) == 0)
			{
				return(VikingStep.Failed);
			}
			VikingStep step = AddedOpen(dt, chest);
			if (step != VikingStep.Done)
			{
				return(step);
			}
			if (!OpenChest(chest))
			{
				return(VikingStep.Failed);
			}
			int left = count;
			foreach (ItemDrop.ItemData carried in AddedStacks(item))
			{
				int amount = Mathf.Min(Mathf.Min(carried.m_stack, left), CityPlayerHouse.RoomIn(chest, carried));
				if (amount <= 0)
				{
					break;
				}
				ItemDrop.ItemData stored = carried.Clone();
				VikingItems.Keep(stored);
				stored.m_equipped = false;
				stored.m_stack = amount;
				if (!chest.GetInventory().AddItem(stored))
				{
					break;
				}
				humanoid.GetInventory().RemoveItem(carried, amount);
				left -= amount;
			}
			if (left == count)
			{
				return(VikingStep.Failed);
			}
			NoteHaul();
			return(VikingStep.Done);
		}

		/// <summary>
		/// Lists the stacks of an item the viking carries for the village as loot
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The stacks</returns>
		private List<ItemDrop.ItemData> AddedStacks(string item)
		{
			return(humanoid.GetInventory().m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && PrefabNames.Of(carried) == item));
		}

		/// <summary>
		/// Counts how many of an item the viking carries for the village as loot
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal int AddedCarried(string item)
		{
			int count = 0;
			foreach (ItemDrop.ItemData carried in AddedStacks(item))
			{
				count += carried.m_stack;
			}
			return(count);
		}

		/// <summary>
		/// Gives the viking items to carry as loot, which it puts away after
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>How many it had room for</returns>
		internal int AddedCarry(string item, int count)
		{
			return(string.IsNullOrEmpty(item) ? 0 : Carry(ItemOf(item), count, CarryLoot));
		}

		/// <summary>
		/// Uses up items the viking carries as loot
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>False when it doesn't carry that many</returns>
		internal bool AddedUse(string item, int count)
		{
			if (count <= 0 || AddedCarried(item) < count)
			{
				return(false);
			}
			int left = count;
			foreach (ItemDrop.ItemData carried in AddedStacks(item))
			{
				int used = Mathf.Min(left, carried.m_stack);
				humanoid.GetInventory().RemoveItem(carried, used);
				left -= used;
				if (left <= 0)
				{
					break;
				}
			}
			NoteHaul();
			return(true);
		}
	}
}
