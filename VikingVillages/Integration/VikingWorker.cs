using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A Viking at a job another mod added, and what the mod can have them do (see VikingJob). A new one is made each time
	/// the Viking looks for the job, and it does nothing more once the work has ended
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so they're kept the way VikingApi's are
	/// </remarks>
	public sealed class VikingWorker
	{
		/// <summary>
		/// How far the viking has got with its job
		/// </summary>
		internal enum Stage
		{
			Looking,
			Working,
			Ending,
			Ended
		}

		/// <summary>
		/// The viking's life, which does what the mod asks
		/// </summary>
		private readonly VillageLife life;

		/// <summary>
		/// The job's ID, which what's claimed by name is claimed for
		/// </summary>
		private readonly string jobId;

		/// <summary>
		/// Seconds since the AI's last update, for the step being done
		/// </summary>
		private float delta;

		/// <summary>
		/// When the work started, in Time.time seconds
		/// </summary>
		private float startedAt;

		/// <summary>
		/// How far the viking has got, which decides what the mod can have it do
		/// </summary>
		internal Stage At { get; private set; } = Stage.Looking;

		/// <summary>
		/// Whether the viking walked in the step being done, or it stands still otherwise
		/// </summary>
		internal bool Walked { get; private set; }

		/// <summary>
		/// Notes a viking looking for a job
		/// </summary>
		/// <param name="owner">The viking's life</param>
		/// <param name="viking">The viking</param>
		/// <param name="village">Its village</param>
		/// <param name="id">The job's ID</param>
		internal VikingWorker(VillageLife owner, Character viking, VikingVillage village, string id)
		{
			life = owner;
			jobId = id;
			Viking = viking;
			Village = village;
		}

		/// <summary>
		/// Starts the work
		/// </summary>
		/// <param name="now">The time, in Time.time seconds</param>
		internal void Start(float now)
		{
			At = Stage.Working;
			startedAt = now;
		}

		/// <summary>
		/// Starts a step of the work
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		internal void Step(float dt)
		{
			delta = dt;
			Walked = false;
		}

		/// <summary>
		/// Moves on as the work ends, and once it has
		/// </summary>
		/// <param name="ended">False while the mod is told of it, true once it has been</param>
		internal void End(bool ended)
		{
			At = (ended ? Stage.Ended : Stage.Ending);
		}

		/// <summary>
		/// The Viking
		/// </summary>
		public Character Viking { get; }

		/// <summary>
		/// The village they live in
		/// </summary>
		public VikingVillage Village { get; }

		/// <summary>
		/// Anything your mod wants to keep about the work, like what it's on and how far along it is. It starts out null
		/// and goes when the work ends
		/// </summary>
		public object Data { get; set; }

		/// <summary>
		/// How many seconds they've been at it, or 0 while they look for it
		/// </summary>
		public float WorkedFor
		{
			get
			{
				return((At == Stage.Looking) ? 0f : Time.time - startedAt);
			}
		}

		/// <summary>
		/// Checks whether they'd work at a spot - one their work takes them to, with no enemy near and no player's ward
		/// around it. Ask it as you look for work
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when they would</returns>
		public bool WorksAt(Vector3 spot)
		{
			return(At != Stage.Ended && life.AddedWorksAt(spot));
		}

		/// <summary>
		/// Claims something to work on, so no other Viking takes it. It's let go of as the work ends
		/// </summary>
		/// <param name="thing">The object, which has to be a networked one, like a piece</param>
		/// <returns>False when another Viking has it</returns>
		public bool Claim(GameObject thing)
		{
			ZNetView view = ((Busy() && thing != null) ? thing.GetComponentInParent<ZNetView>() : null);
			return(view != null && view.IsValid() && life.AddedClaim(view.GetZDO().m_uid));
		}

		/// <summary>
		/// Claims something to work on by a name you give it, so no other Viking at this job takes it. It's let go of as the
		/// work ends
		/// </summary>
		/// <param name="name">The name, like "bell"</param>
		/// <returns>False when another Viking has it</returns>
		public bool Claim(string name)
		{
			return(Busy() && !string.IsNullOrEmpty(name) && life.AddedClaim(jobId + ":" + name));
		}

		/// <summary>
		/// Walks them to a spot. Call it each step until they're there
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="within">How near it they get, in meters</param>
		/// <param name="run">Whether they run</param>
		/// <returns>Done once they're there, or Failed when they can't get there</returns>
		public VikingStep WalkTo(Vector3 spot, float within = 1f, bool run = false)
		{
			return(Walk() ? life.AddedWalk(delta, spot, within, run) : VikingStep.Failed);
		}

		/// <summary>
		/// Walks them up to an object, until they can reach it to use it. Call it each step until they're there
		/// </summary>
		/// <param name="thing">The object</param>
		/// <returns>Done once they reach it, or Failed when they can't or it's gone</returns>
		public VikingStep WalkTo(GameObject thing)
		{
			return((thing != null && Walk()) ? life.AddedReach(delta, thing) : VikingStep.Failed);
		}

		/// <summary>
		/// Turns them to face a spot
		/// </summary>
		/// <param name="spot">The spot</param>
		public void Face(Vector3 spot)
		{
			if (At == Stage.Working)
			{
				life.AddedFace(spot);
			}
		}

		/// <summary>
		/// Sits them down on the floor where they are, until they walk or stand up
		/// </summary>
		public void Sit()
		{
			if (At == Stage.Working)
			{
				life.AddedSit();
			}
		}

		/// <summary>
		/// Walks them to a chair, bench or other seat and sits them down on it, until they walk or stand up. Call it each
		/// step for as long as they sit
		/// </summary>
		/// <param name="seat">The seat</param>
		/// <returns>Done while they sit on it, or Failed when it's taken or they can't get there</returns>
		public VikingStep SitOn(Chair seat)
		{
			if (seat == null || At != Stage.Working)
			{
				return(VikingStep.Failed);
			}
			VikingStep step = life.AddedSitOn(delta, seat);
			Walked = (step == VikingStep.Going);
			return(step);
		}

		/// <summary>
		/// Gets them up when they sit
		/// </summary>
		public void StandUp()
		{
			if (At == Stage.Working)
			{
				life.AddedStandUp();
			}
		}

		/// <summary>
		/// Gives them a tool or other item to hold while they work, which isn't taken from anywhere and is gone once the work
		/// ends
		/// </summary>
		/// <param name="item">The item's prefab name, like "Hammer", or null for nothing</param>
		public void Hold(string item)
		{
			if (At == Stage.Working)
			{
				life.AddedHold(item);
			}
		}

		/// <summary>
		/// Swings what they hold once
		/// </summary>
		public void Swing()
		{
			if (At == Stage.Working)
			{
				life.AddedSwing();
			}
		}

		/// <summary>
		/// Has them reach out, the way they do to pick something up or use it
		/// </summary>
		public void Interact()
		{
			if (At == Stage.Working)
			{
				life.AddedInteract();
			}
		}

		/// <summary>
		/// Has them do one of the player's emotes
		/// </summary>
		/// <param name="emote">The emote, like "cheer"</param>
		public void Emote(string emote)
		{
			if (At == Stage.Working)
			{
				life.AddedEmote(emote);
			}
		}

		/// <summary>
		/// Has them say something, which every player near sees over their head
		/// </summary>
		/// <param name="line">The line</param>
		public void Say(string line)
		{
			if (At == Stage.Working || At == Stage.Ending)
			{
				life.AddedSay(line);
			}
		}

		/// <summary>
		/// Finds the nearest of the village's chests holding an item, that they can use
		/// </summary>
		/// <param name="item">The item's prefab name, like "Wood"</param>
		/// <returns>The chest, or null when there's none</returns>
		public Container FindChestWith(string item)
		{
			return((Busy() && !string.IsNullOrEmpty(item)) ? life.AddedChestWith(item) : null);
		}

		/// <summary>
		/// Walks them to one of the village's chests, opens it and takes an item out for them to carry. Call it each step
		/// until it's done
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">The most they take</param>
		/// <returns>Done once they've taken any, or Failed when they can't get there, can't use the chest or it has
		/// none</returns>
		public VikingStep TakeFrom(Container chest, string item, int count)
		{
			return((count > 0 && !string.IsNullOrEmpty(item) && Walk()) ? life.AddedTake(delta, chest, item, count) : VikingStep.Failed);
		}

		/// <summary>
		/// Walks them to one of the village's chests, opens it and puts an item they carry in it. Call it each step until
		/// it's done
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">The most they put in</param>
		/// <returns>Done once they've put any in, or Failed when they can't get there, can't use the chest, it's full or they
		/// carry none</returns>
		public VikingStep PutIn(Container chest, string item, int count)
		{
			return((count > 0 && !string.IsNullOrEmpty(item) && Walk()) ? life.AddedPut(delta, chest, item, count) : VikingStep.Failed);
		}

		/// <summary>
		/// Counts how many of an item they carry for the village. What they have of their own isn't counted
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		public int Carried(string item)
		{
			return((At == Stage.Ended) ? 0 : life.AddedCarried(item));
		}

		/// <summary>
		/// Gives them items to carry for the village, like what they've made. They put them in the chests after the work,
		/// unless you use them up or put them in one first
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>How many they had room for</returns>
		public int Carry(string item, int count)
		{
			return((At == Stage.Working || At == Stage.Ending) ? life.AddedCarry(item, count) : 0);
		}

		/// <summary>
		/// Uses up items they carry for the village
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="count">How many</param>
		/// <returns>False when they don't carry that many, and none are used</returns>
		public bool Use(string item, int count)
		{
			return((At == Stage.Working || At == Stage.Ending) && life.AddedUse(item, count));
		}

		/// <summary>
		/// Checks whether the viking is still looking for the work or at it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Busy()
		{
			return(At == Stage.Looking || At == Stage.Working);
		}

		/// <summary>
		/// Notes that the viking walks in this step, when it's at the work
		/// </summary>
		/// <returns>True when it may</returns>
		private bool Walk()
		{
			if (At != Stage.Working)
			{
				return(false);
			}
			Walked = true;
			return(true);
		}
	}

	/// <summary>
	/// How something a Viking takes a while to do is going (see VikingWorker)
	/// </summary>
	/// <remarks>
	/// Other mods are built against the numbers, so a new one goes at the end with the next one
	/// </remarks>
	public enum VikingStep
	{
		/// <summary>
		/// They're still at it, so ask again next step
		/// </summary>
		Going = 0,

		/// <summary>
		/// It's done
		/// </summary>
		Done = 1,

		/// <summary>
		/// They can't do it
		/// </summary>
		Failed = 2
	}
}
