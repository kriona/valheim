using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The village's own steps toward its goal (see VillageLifeGoal) - smelting ore into bars, burning wood into coal and
	/// crafting what the goal's gear is made from, like bronze - and keeping the fuel up in a smelter that's still
	/// working through the ore it was given
	/// </summary>
	/// <remarks>
	/// A viking smelts the way a player does - taking the ore and fuel from the village's chests, walking to the smelter
	/// and putting the fuel in, then the ore, a piece at a time. The smelter drops its bars beside it as it works, and
	/// the vikings pick them up and put them away like any loot. One viking smelts at each smelter, which it claims
	/// </remarks>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between a viking's looks at the next step toward its village's goal, and how long the step worked out
		/// for a village is kept before it's worked out again
		/// </summary>
		private const float GoalWorkInterval = 15f;
		private const float GoalStepKeep = 15f;

		/// <summary>
		/// How near a smelter's switch the viking walks to put things in, using the smelter as soon as it reaches it on
		/// the way (see WalkToReach), in meters, and the seconds between each piece it puts in
		/// </summary>
		private const float SmelterReach = 2f;
		private const float FeedInterval = 0.6f;

		/// <summary>
		/// The wood a kiln is never given from the village's chests, so there's always some for the fire and repairs
		/// </summary>
		private const int KilnWoodReserve = 20;

		/// <summary>
		/// When the viking next looks at the next step toward its village's goal, in Time.time seconds
		/// </summary>
		private float nextGoalWork;

		/// <summary>
		/// The step toward each village's goal last worked out on this client, by the village's ZDO, with when it was
		/// worked out, in Time.time seconds
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<float, PlanStep>> goalSteps = new Dictionary<ZDOID, KeyValuePair<float, PlanStep>>();

		/// <summary>
		/// Gets the next step toward a village's goal, worked out at most every GoalStepKeep seconds
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The step, or null when it has no goal</returns>
		internal static PlanStep CurrentGoalStep(Village village)
		{
			ZDOID id = village.Zdo.m_uid;
			if (goalSteps.TryGetValue(id, out KeyValuePair<float, PlanStep> kept) && Time.time - kept.Key < GoalStepKeep)
			{
				return(kept.Value);
			}
			PlanStep step = GoalStep(village);
			goalSteps[id] = new KeyValuePair<float, PlanStep>(Time.time, step);
			return(step);
		}

		/// <summary>
		/// Forgets the step worked out toward a village's goal, so it's worked out afresh once something has changed it
		/// </summary>
		/// <param name="village">The village</param>
		private static void ForgetGoalStep(Village village)
		{
			if (village != null && village.Zdo != null)
			{
				goalSteps.Remove(village.Zdo.m_uid);
			}
		}

		/// <summary>
		/// Finds work toward the village's goal - fuel for a smelter that has run short while it still has ore to work
		/// through, then the goal's next step when it's one the village does at home: smelting at a smelter or kiln,
		/// crafting an item and putting it away, or foraging for flint or stone (see ForageMaterials) or for the embers
		/// drawn to the village's Eternal Pyre
		/// </summary>
		/// <returns>The job, or null when there's nothing to do toward it here</returns>
		private Job FindGoalWork()
		{
			if (viking == null || Time.time < nextGoalWork)
			{
				return(null);
			}
			nextGoalWork = Time.time + GoalWorkInterval;
			Job fuel = FindSmelterFuelWork();
			if (fuel != null)
			{
				return(fuel);
			}
			PlanStep step = CurrentGoalStep(village);
			if (step == null || step.Source == null)
			{
				return(null);
			}
			if (step.Kind == StepKind.Smelt)
			{
				return(FindSmeltWork(step.Source, step.Amount));
			}
			if (step.Kind == StepKind.Craft && !OtherDoing(ArmingKey))
			{
				ItemDrop.ItemData item = ItemOf(step.Item);
				string name = ((item != null) ? Localization.instance.Localize(item.m_shared.m_name) : step.Item);
				return(CraftWeaponWork(step.Item, "Crafting " + name + " for the village", true));
			}
			// Flint and stone the goal needs are foraged for, picking only them, rather than left to what's picked along
			// with food, and so are the embers drawn to the village's Eternal Pyre
			if (step.Kind == StepKind.Gather && (ForageMaterials.Contains(step.Item) || step.Item == ResourceBook.Embers) && !Wounded() && !OtherDoing(ForagingKey) && FindForage(step.Item, out Vector3 _) != null)
			{
				return(new ForageJob(this, step.Item));
			}
			return(null);
		}

		/// <summary>
		/// Works out what to put in a smelter - as much of the ore wanted as it has room for, and the fuel to smelt that
		/// and what it holds already, as much of it as it has room for
		/// </summary>
		/// <param name="wanted">How much ore is wanted smelted</param>
		/// <param name="queued">How much ore it holds already</param>
		/// <param name="maxOre">The most ore it holds</param>
		/// <param name="fuel">The fuel it holds</param>
		/// <param name="maxFuel">The most fuel it holds, 0 for one that burns none</param>
		/// <param name="fuelPer">The fuel each piece of ore takes</param>
		/// <param name="ore">Set to how much ore to put in</param>
		/// <param name="fuelAdd">Set to how much fuel to put in</param>
		internal static void SmeltLoad(int wanted, int queued, int maxOre, float fuel, int maxFuel, int fuelPer, out int ore, out int fuelAdd)
		{
			ore = Mathf.Clamp(wanted, 0, Mathf.Max(0, maxOre - queued));
			fuelAdd = 0;
			if (maxFuel <= 0 || fuelPer <= 0)
			{
				return;
			}
			int needed = Mathf.CeilToInt((queued + ore) * fuelPer - fuel - 0.001f);
			fuelAdd = Mathf.Clamp(needed, 0, Mathf.Max(0, Mathf.FloorToInt(maxFuel - fuel)));
		}

		/// <summary>
		/// Works out how many pieces of ore or fuel a viking puts in a smelter each time it reaches in (see
		/// QuickFill.PerReach) - only whole pieces it has room for, so 19.5 of 20 fuel leaves room for none, as it does for
		/// a player
		/// </summary>
		/// <param name="left">How many of its load it still has to put in</param>
		/// <param name="carried">How many it carries</param>
		/// <param name="room">How much more the smelter holds, which may be less than 0</param>
		/// <param name="quickFill">Whether Quick Fill is installed</param>
		/// <returns>How many, or 0 when it has none to put in or none fits</returns>
		internal static int SmelterReachCount(int left, int carried, float room, bool quickFill)
		{
			return(QuickFill.PerReach(carried, Mathf.Min(left, Mathf.FloorToInt(room)), quickFill));
		}

		/// <summary>
		/// Finds a smelter of the village's that still has ore to work through but too little fuel for it, when the
		/// village's chests hold the fuel - for the viking to top it up
		/// </summary>
		/// <returns>The job, or null when none needs fuel the village has</returns>
		private Job FindSmelterFuelWork()
		{
			List<Container> chests = UsableChests();
			foreach (Smelter smelter in VillageSmelters(null))
			{
				int queued = smelter.GetQueueSize();
				if (queued <= 0 || smelter.m_fuelItem == null || smelter.m_maxFuel <= 0)
				{
					continue;
				}
				SmeltLoad(0, queued, smelter.m_maxOre, smelter.GetFuel(), smelter.m_maxFuel, smelter.m_fuelPerProduct, out int _, out int fuelAdd);
				string fuel = smelter.m_fuelItem.gameObject.name;
				fuelAdd = Mathf.Min(fuelAdd, CraftStock(fuel, chests));
				if (fuelAdd > 0 && ClaimObject(smelter.m_nview))
				{
					return(new SmeltJob(this, smelter, null, 0, fuel, fuelAdd));
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds the smelting the village's goal needs - at the nearest of the village's smelters of the kind, as much of
		/// the ore as the chests hold and it has room for, with the fuel for it, keeping KilnWoodReserve wood back from a
		/// kiln
		/// </summary>
		/// <param name="source">The smelt</param>
		/// <param name="wanted">How much is wanted smelted</param>
		/// <returns>The job, or null when the village has no such smelter free to use, or nothing to put in it</returns>
		private Job FindSmeltWork(ResourceSource source, int wanted)
		{
			List<Smelter> smelters = VillageSmelters(source.Station);
			smelters.Sort((Smelter a, Smelter b) => Vector3.Distance(a.transform.position, transform.position).CompareTo(Vector3.Distance(b.transform.position, transform.position)));
			List<Container> chests = UsableChests();
			foreach (Smelter smelter in smelters)
			{
				bool fueled = (smelter.m_fuelItem != null && smelter.m_maxFuel > 0);
				SmeltLoad(wanted, smelter.GetQueueSize(), smelter.m_maxOre, smelter.GetFuel(), (fueled ? smelter.m_maxFuel : 0), smelter.m_fuelPerProduct, out int ore, out int fuelAdd);
				int stock = CraftStock(source.From, chests);
				if (WoodItems.Contains(source.From))
				{
					stock = Mathf.Min(stock, VillageWood() - KilnWoodReserve);
				}
				ore = Mathf.Min(ore, stock);
				string fuel = (fueled ? smelter.m_fuelItem.gameObject.name : null);
				fuelAdd = ((fuel != null) ? Mathf.Min(fuelAdd, CraftStock(fuel, chests)) : 0);
				if (ore <= 0 || !ClaimObject(smelter.m_nview))
				{
					continue;
				}
				return(new SmeltJob(this, smelter, source.From, ore, fuel, fuelAdd));
			}
			return(null);
		}

		/// <summary>
		/// Lists the village's smelters a viking can use - of a kind, or of every kind - leaving out those that won't work
		/// now, for want of a roof or with their smoke blocked, and a refinery that's running, which is left until it stops
		/// so what it made can be collected before it's filled again
		/// </summary>
		/// <param name="prefab">The smelter's prefab name, or null for every kind</param>
		/// <returns>The smelters</returns>
		private List<Smelter> VillageSmelters(string prefab)
		{
			List<Smelter> smelters = new List<Smelter>();
			int hash = ((prefab != null) ? prefab.GetStableHashCode() : 0);
			foreach (Smelter smelter in LoadedObjects.Smelters.Loaded())
			{
				if ((prefab != null && smelter.GetComponent<ZNetView>().GetZDO().GetPrefab() != hash) || !village.OwnsPiece(smelter.transform.position))
				{
					continue;
				}
				if (!smelter.m_nview.IsValid() || (smelter.m_requiresRoof && !smelter.m_haveRoof) || smelter.m_blockedSmoke || Warded(smelter.transform.position) || RefineryRooms.Running(smelter.transform.position))
				{
					continue;
				}
				smelters.Add(smelter);
			}
			return(smelters);
		}

		/// <summary>
		/// Uses up one of an item the viking carries for crafting
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <returns>True when it carried one</returns>
		private bool UseOneCraft(string name)
		{
			Inventory inventory = humanoid.GetInventory();
			ItemDrop.ItemData item = inventory.m_inventory.Find((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryCraft) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == name);
			if (item == null)
			{
				return(false);
			}
			inventory.RemoveItem(item, 1);
			return(true);
		}

		/// <summary>
		/// Puts ore in a smelter, windmill or the like - on the game that runs it, all but the last piece go into its queue
		/// at once, and the last goes in the way a player's does (see Smelter.RPC_AddOre), so its sound, puff and log line,
		/// which cost far more than queueing, come once for the whole load. Sent to another game, or for an item the
		/// station would turn away, each piece goes in by itself
		/// </summary>
		/// <param name="smelter">The station</param>
		/// <param name="ore">The ore's prefab name</param>
		/// <param name="count">How many pieces</param>
		private static void PutInOre(Smelter smelter, string ore, int count)
		{
			int sent = count;
			if (count > 1 && smelter.m_nview.IsOwner() && smelter.IsItemAllowed(ore))
			{
				for (int i = 1; i < count; i++)
				{
					smelter.QueueOre(ore, false);
				}
				sent = 1;
			}
			for (int i = 0; i < sent; i++)
			{
				smelter.m_nview.InvokeRPC("RPC_AddOre", ore, false);
			}
		}

		/// <summary>
		/// Puts fuel in a smelter, all but the last piece at once on the game that runs it, the way PutInOre puts in ore
		/// </summary>
		/// <param name="smelter">The smelter</param>
		/// <param name="count">How many pieces</param>
		private static void PutInFuel(Smelter smelter, int count)
		{
			int sent = count;
			if (count > 1 && smelter.m_nview.IsOwner())
			{
				smelter.SetFuel(smelter.GetFuel() + count - 1);
				sent = 1;
			}
			for (int i = 0; i < sent; i++)
			{
				smelter.m_nview.InvokeRPC("RPC_AddFuel");
			}
		}

		/// <summary>
		/// How far from a station's output point what it made may lie for the viking taking it out to pick it up, in
		/// meters, how long it waits for what it emptied out to show up, and how long it keeps at picking it up, in seconds
		/// </summary>
		private const float MadePickRadius = 4f;
		private const float MadeDropWait = 3f;
		private const float MadePickTime = 20f;

		/// <summary>
		/// Gets where a station drops what it made - its output point, or the station itself when it has none
		/// </summary>
		/// <param name="smelter">The station</param>
		/// <returns>The spot</returns>
		private static Vector3 MadeOutput(Smelter smelter)
		{
			return((smelter.m_outputPoint != null) ? smelter.m_outputPoint.position : smelter.transform.position);
		}

		/// <summary>
		/// Smelting by day - taking the ore and fuel from the village's chests, walking to the smelter, which it has
		/// claimed, and putting the fuel in, then the ore, a piece at a time, the way a player does. It smelts with what
		/// it could get when the chests run out or it can carry no more, and what it doesn't put in goes back in a chest.
		/// A viking taking out what the station makes - a city's Baker at a windmill - then empties out what it holds
		/// made with its empty switch and picks up what lies at its output, carrying it as loot for the chests. Grinding
		/// and spinning go the same way, as a MillJob, which may go on to another station once it's done at one (see
		/// NextStation)
		/// </summary>
		private class SmeltJob : Job
		{
			protected Smelter smelter;
			protected readonly string ore;
			private readonly int oreCount;
			private readonly string fuel;
			private readonly int fuelCount;
			protected readonly string made;
			private Container chest;
			private bool fetching = true;

			/// <summary>
			/// Whether it takes what no chest holds from another viking of the village who carries it, and the hand-over it's
			/// on, or null (see HandOver)
			/// </summary>
			private readonly bool fromGivers;
			private HandOver giving;
			protected int oreAdded;
			private int fuelAdded;
			private bool emptied;

			/// <summary>
			/// Whether the viking has put ore in the station it's at, and whether it has filled it up since
			/// </summary>
			private bool fedOre;
			private bool filled;

			/// <summary>
			/// Whether the station had no room for anything the viking brought, before it put any in
			/// </summary>
			private bool foundFull;

			/// <summary>
			/// Whether the viking couldn't get to the station it was last done at
			/// </summary>
			private bool unreached;
			private float pickUntil = -1f;
			private float actAt = -1f;
			private float feedAt;
			private float nextRenew;

			/// <summary>
			/// Makes the job, with the smelter already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The smelter</param>
			/// <param name="orePrefab">The ore it puts in, or null for fuel only</param>
			/// <param name="ores">How much ore</param>
			/// <param name="fuelPrefab">The fuel it puts in, or null for a smelter that burns none</param>
			/// <param name="fuels">How much fuel</param>
			/// <param name="madePrefab">What the station makes, for a viking that takes it out afterwards, or null</param>
			/// <param name="givers">True to take what no chest holds from another viking who carries it, as for a
			/// windmill's barley</param>
			public SmeltJob(VillageLife owner, Smelter target, string orePrefab, int ores, string fuelPrefab, int fuels, string madePrefab = null, bool givers = false) : base(owner)
			{
				smelter = target;
				ore = orePrefab;
				oreCount = ((orePrefab != null) ? ores : 0);
				fuel = fuelPrefab;
				fuelCount = ((fuelPrefab != null) ? fuels : 0);
				made = madePrefab;
				fromGivers = givers;
			}

			/// <summary>
			/// Sets when the viking next renews its claim on the smelter
			/// </summary>
			public override void Begin()
			{
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it smelts, and how much it has put in, or what it takes out</returns>
			public override string Describe()
			{
				string at = ((smelter != null) ? Utils.GetPrefabName(smelter.gameObject) : "a smelter no longer loaded");
				if (pickUntil >= 0f || (made != null && oreAdded >= oreCount))
				{
					return("Taking " + made + " out of " + at);
				}
				string what = ((ore != null) ? oreAdded + "/" + oreCount + " " + ore : fuelAdded + "/" + fuelCount + " " + fuel);
				string doing = ((this is MillJob) ? (Spins() ? "Spinning " : "Grinding ") : "Smelting ");
				return(doing + what + " at " + at);
			}

			/// <summary>
			/// Checks whether the station is a spinning wheel
			/// </summary>
			/// <returns>True when it is</returns>
			private bool Spins()
			{
				return(smelter != null && Utils.GetPrefabName(smelter.gameObject) == SpinningWheelPrefab);
			}

			/// <summary>
			/// Names what the viking puts in the station, for the totals' work done
			/// </summary>
			/// <returns>Like "ore put in smelters" or "barley put in windmills"</returns>
			private string PutInName()
			{
				if (!(this is MillJob))
				{
					return("ore put in smelters");
				}
				return((Spins() ? "flax put in spinning wheels" : "barley put in windmills"));
			}

			/// <summary>
			/// Works at the smelter (see TickStation), then goes on to the next station when there's one (see NextStation)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done at its last station</returns>
			public override bool Tick(float dt)
			{
				unreached = false;
				if (!TickStation(dt))
				{
					return(false);
				}
				NoteFull();
				return(!NextStation(unreached));
			}

			/// <summary>
			/// Counts a station the viking is done at that it found full, for the test log - one it takes out what it makes
			/// from apart, since it goes to those for that whether they're full or not
			/// </summary>
			private void NoteFull()
			{
				if (foundFull && smelter != null)
				{
					TestLog.Count("Stations found full", Utils.GetPrefabName(smelter.gameObject) + ((made != null) ? ", emptied" : ""));
				}
			}

			/// <summary>
			/// Has the viking go on to another station once it's done at one (see GoOnTo) - never for a job with only the one
			/// </summary>
			/// <param name="couldNotReach">Whether it couldn't get to the one it's done at</param>
			/// <returns>True when it goes on</returns>
			protected virtual bool NextStation(bool couldNotReach)
			{
				return(false);
			}

			/// <summary>
			/// Turns the job to another station the viking has claimed, letting go of the one it was at
			/// </summary>
			/// <param name="next">The station</param>
			protected void GoOnTo(Smelter next)
			{
				if (smelter != null && smelter.m_nview != null)
				{
					life.ReleaseObject(smelter.m_nview);
				}
				smelter = next;
				emptied = false;
				fedOre = false;
				filled = false;
				foundFull = false;
				pickUntil = -1f;
				life.moveFailed = false;
				nextRenew = Time.time + ClaimRenew;
			}

			/// <summary>
			/// Notes whether the viking's walk to the station failed, for NextStation
			/// </summary>
			/// <returns>True when it did</returns>
			private bool WalkFailed()
			{
				unreached = life.moveFailed;
				return(unreached);
			}

			/// <summary>
			/// Fetches the ore and fuel, then walks to the smelter and puts them in, then for a viking taking out what it
			/// makes, empties it out and picks that up (see EmptyOut and PickUpMade)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has put in all it carries that the station has room for and taken out what it was to, or
			/// can't get to the smelter, or it's dusk</returns>
			private bool TickStation(float dt)
			{
				if (IsNight() || IsDusk() || smelter == null || smelter.m_nview == null || !smelter.m_nview.IsValid())
				{
					return(true);
				}
				if (Time.time >= nextRenew)
				{
					nextRenew = Time.time + ClaimRenew;
					life.ClaimObject(smelter.m_nview);
				}
				if (fetching)
				{
					if (Short(out string name, out int needed))
					{
						return(Fetch(dt, name, needed));
					}
					fetching = false;
				}
				// With Quick Fill, all of it goes in in one reach, as a player fills a station (see QuickFill)
				bool quickFill = QuickFill.Installed();
				int fuelCarried = ((fuel != null) ? life.CarriedCraft(fuel) : 0);
				int oreCarried = ((ore != null) ? life.CarriedCraft(ore) : 0);
				float oreRoom = smelter.m_maxOre - smelter.GetQueueSize();
				int fuelAdding = SmelterReachCount(fuelCount - fuelAdded, fuelCarried, smelter.m_maxFuel - smelter.GetFuel(), quickFill);
				int oreAdding = SmelterReachCount(oreCount - oreAdded, oreCarried, oreRoom, quickFill);
				// What a station has no room for is kept for the next one, or goes back to a chest - even when the station
				// makes room again as it uses up a piece, once the viking has filled it or emptied it out
				filled = (filled || (fedOre && oreRoom <= 0f));
				if (filled || emptied)
				{
					oreAdding = 0;
				}
				if (!emptied)
				{
					bool brought = ((fuelAdded < fuelCount && fuelCarried > 0) || (oreAdded < oreCount && oreCarried > 0));
					foundFull = (brought && !fedOre && fuelAdded == 0 && fuelAdding == 0 && oreAdding == 0);
				}
				if (fuelAdding == 0 && oreAdding == 0)
				{
					if (made == null)
					{
						return(true);
					}
					return(emptied ? PickUpMade(dt) : EmptyOut(dt));
				}
				Vector3 spot = ((smelter.m_addOreSwitch != null) ? smelter.m_addOreSwitch.transform.position : smelter.transform.position);
				if (!life.WalkToReach(dt, smelter.gameObject, spot, SmelterReach))
				{
					return(WalkFailed());
				}
				life.Face(spot);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				VikingPoses.Interact(life.humanoid);
				// Fuel goes in first, so the ore starts smelting as soon as it's in, each in a reach through its own opening
				if (fuelAdding > 0)
				{
					if (life.UseCarriedCraft(fuel, fuelAdding))
					{
						PutInFuel(smelter, fuelAdding);
						fuelAdded += fuelAdding;
						TestLog.Count("Work done", "fuel put in smelters", fuelAdding);
					}
				}
				else if (life.UseCarriedCraft(ore, oreAdding))
				{
					PutInOre(smelter, ore, oreAdding);
					fedOre = true;
					oreAdded += oreAdding;
					TestLog.Count("Work done", PutInName(), oreAdding);
				}
				return(false);
			}

			/// <summary>
			/// Walks to the station's empty switch and uses it, the way a player does, to have it drop what it holds made at
			/// its output - when it has a switch and holds any. With none held but some lying at its output, it walks over to
			/// the station first, so the time it keeps at picking it up starts there
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it can't get to the switch or the station</returns>
			private bool EmptyOut(float dt)
			{
				if (smelter.m_emptyOreSwitch == null || smelter.GetProcessedQueueSize() <= 0)
				{
					if (NearestMade() != null && !life.WalkToReach(dt, smelter.gameObject, MadeOutput(smelter), SmelterReach))
					{
						return(WalkFailed());
					}
					emptied = true;
					pickUntil = Time.time;
					return(false);
				}
				Vector3 spot = smelter.m_emptyOreSwitch.transform.position;
				if (!life.WalkToReach(dt, smelter.gameObject, spot, SmelterReach))
				{
					return(WalkFailed());
				}
				life.Face(spot);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				VikingPoses.Interact(life.humanoid);
				smelter.m_nview.InvokeRPC("RPC_EmptyProcessed");
				emptied = true;
				pickUntil = Time.time + MadeDropWait;
				return(false);
			}

			/// <summary>
			/// Picks up what the station made lying at its output, one item after another, carrying it as loot for the
			/// chests - waiting MadeDropWait for what it emptied out to show up, and giving up MadePickTime after that
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once there's none left to pick up, or it has kept at it long enough</returns>
			private bool PickUpMade(float dt)
			{
				ZNetView drop = NearestMade();
				if (drop == null)
				{
					return(Time.time >= pickUntil);
				}
				if (Time.time >= pickUntil + MadePickTime)
				{
					return(true);
				}
				Vector3 at = drop.transform.position;
				if (Utils.DistanceXZ(at, life.transform.position) > PickReach)
				{
					life.Go(dt, at, PickReach, false);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(drop);
					}
					return(false);
				}
				life.Face(at);
				if (Time.time < feedAt)
				{
					return(false);
				}
				feedAt = Time.time + FeedInterval;
				if (!OwnItem(drop))
				{
					RequestItem(drop);
					return(false);
				}
				VikingPoses.Interact(life.humanoid);
				// Left lying when the chests have no room for it or the viking can carry no more
				if (!life.PickUpDrop(drop, "Looted", true, life.PutsAnywhere()))
				{
					life.Avoid(drop);
				}
				return(false);
			}

			/// <summary>
			/// Finds the nearest of what the station made lying within MadePickRadius of its output, leaving out what the
			/// viking is leaving alone and what another viking has claimed to pick up
			/// </summary>
			/// <returns>The item, or null when there's none</returns>
			private ZNetView NearestMade()
			{
				Vector3 output = MadeOutput(smelter);
				ZNetView nearest = null;
				float nearestDistance = MadePickRadius;
				foreach (ItemDrop drop in LoadedDrops())
				{
					ZNetView view = ((drop != null) ? drop.m_nview : null);
					if (view == null || !view.IsValid())
					{
						continue;
					}
					float distance = Vector3.Distance(view.transform.position, output);
					if (distance > nearestDistance || drop.m_itemData == null || drop.m_itemData.m_dropPrefab == null || drop.m_itemData.m_dropPrefab.name != made || !IsKillDrop(view))
					{
						continue;
					}
					ZDOID id = view.GetZDO().m_uid;
					if (life.Avoided(id) || life.HeldByOther(id))
					{
						continue;
					}
					nearest = view;
					nearestDistance = distance;
				}
				return(nearest);
			}

			/// <summary>
			/// Counts how many of an item bound for the station the village's other vikings would still count as spare (see
			/// MillPending)
			/// </summary>
			/// <param name="item">The item's prefab name</param>
			/// <param name="carriedCounts">Whether what the viking carries is counted as the village's (see
			/// CarriedByOthers)</param>
			/// <returns>How many, or 0 when it doesn't put that item in</returns>
			public int Pending(string item, bool carriedCounts)
			{
				if (ore == null || ore != item)
				{
					return(0);
				}
				return(MillPending(oreCount, oreAdded, life.CarriedCraft(ore), fetching, carriedCounts));
			}

			/// <summary>
			/// Finds what the viking is still short of to put in - the fuel, then the ore
			/// </summary>
			/// <param name="name">Set to the item's prefab name</param>
			/// <param name="needed">Set to how many more it needs</param>
			/// <returns>True when it's short of one</returns>
			private bool Short(out string name, out int needed)
			{
				name = null;
				needed = 0;
				if (fuel != null && life.CarriedCraft(fuel) < fuelCount)
				{
					name = fuel;
					needed = fuelCount - life.CarriedCraft(fuel);
				}
				else if (ore != null && life.CarriedCraft(ore) < oreCount)
				{
					name = ore;
					needed = oreCount - life.CarriedCraft(ore);
				}
				return(name != null);
			}

			/// <summary>
			/// Finds the chest the viking takes something it puts in from - the nearest holding it
			/// </summary>
			/// <param name="name">The item's prefab name</param>
			/// <returns>The chest, or null when none holds any</returns>
			protected virtual Container SourceChest(string name)
			{
				return(life.ChestWithCraft(name));
			}

			/// <summary>
			/// Works out how many of something it puts in the viking may take as it takes it - all it needs
			/// </summary>
			/// <param name="name">The item's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>How many</returns>
			protected virtual int MayTake(string name, int needed)
			{
				return(needed);
			}

			/// <summary>
			/// Walks to the chest it takes an item from (see SourceChest) and takes what it needs of it, as far as it may (see
			/// MayTake) - with no chest holding it, taking it from another viking of the village who carries it when it does
			/// (see fromGivers), and smelting with what it has once neither holds any more, or it can carry no more
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="name">The item's prefab name</param>
			/// <param name="needed">How many more it needs</param>
			/// <returns>Always false, as the job goes on to the smelter afterwards</returns>
			private bool Fetch(float dt, string name, int needed)
			{
				if (giving != null)
				{
					if (giving.Tick(dt))
					{
						giving = null;
					}
					return(false);
				}
				if (chest == null || !life.Usable(chest))
				{
					chest = SourceChest(name);
					actAt = -1f;
					if (chest == null)
					{
						giving = (fromGivers ? HandOver.Start(life, name, MayTake(name, needed), CarryCraft) : null);
						if (giving == null)
						{
							fetching = false;
						}
						return(false);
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
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				// Taking nothing means it can carry or may take no more, so it smelts what it has
				if (life.TakeCraft(chest, name, MayTake(name, needed)) <= 0)
				{
					fetching = false;
				}
				chest = null;
				return(false);
			}

			/// <summary>
			/// Lets go of the smelter, carries what it didn't put in back to a chest and has the village's goal worked out
			/// afresh
			/// </summary>
			public override void End()
			{
				if (smelter != null && smelter.m_nview != null)
				{
					life.ReleaseObject(smelter.m_nview);
				}
				if (giving != null)
				{
					giving.End();
				}
				life.ReturnCraft();
				ForgetGoalStep(life.village);
			}
		}
	}
}
