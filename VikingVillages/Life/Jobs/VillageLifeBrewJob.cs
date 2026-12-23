using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Brewer keeping the Brewery's fermenters on their 2-day rotation (see CityBrewing and BrewJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a fermenter the Brewer walks to use it, using it as soon as it reaches it on the way (see
		/// WalkToReach), in meters, how far from its spout the meads it taps are
		/// picked up, and how long it waits for them, in seconds
		/// </summary>
		private const float FermenterReach = 1.5f;
		private const float TapPickReach = 2.5f;
		private const float TapWaitMax = 8f;

		/// <summary>
		/// Finds work at the Brewery's fermenters for a city's Brewer - tapping one whose mead is ready, or setting an
		/// empty one on a day it's set on (see CityBrewing.SetsOn) with the mead base, of those a chest holds, whose mead
		/// has the most room left in its chest, counting what's already fermenting. With every such mead's chest full once
		/// that's counted, nothing is set
		/// </summary>
		/// <returns>The job, or null when there's nothing to tap or set</returns>
		private Job FindBrewWork()
		{
			if (village == null || !village.IsCity() || EnvMan.instance == null)
			{
				return(null);
			}
			List<Fermenter> fermenters = CityBrewing.Fermenters(village);
			Fermenter ready = Nearest(fermenters.FindAll((Fermenter fermenter) => CityBrewing.Ready(fermenter) && !Avoided(fermenter.m_nview.GetZDO().m_uid) && !HeldByOther(fermenter.m_nview.GetZDO().m_uid)));
			if (ready != null && ClaimWork(ready.m_nview.GetZDO().m_uid))
			{
				return(new BrewJob(this, ready, null, null));
			}
			int day = EnvMan.instance.GetDay();
			Fermenter empty = Nearest(fermenters.FindAll((Fermenter fermenter) => fermenter.GetContent() == 0 && CityBrewing.SetsOn(fermenter.m_nview.GetZDO().GetInt(CityBrewing.DaysKey), day) && !Avoided(fermenter.m_nview.GetZDO().m_uid) && !HeldByOther(fermenter.m_nview.GetZDO().m_uid)));
			if (empty == null)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			int[] room = MeadRoom(fermenters, chests, out int[] fermenting, out int[] _);
			int brew = CityBrewing.BrewNext(room, fermenting, BasesHeld(chests));
			if (brew < 0)
			{
				return(null);
			}
			string mead = CityBrewing.Bases[brew];
			Container store = Nearest(chests.FindAll((Container chest) => CityChests.Held(chest, mead) > 0 && !Avoided(chest.m_nview.GetZDO().m_uid)));
			if (store == null || !ClaimWork(empty.m_nview.GetZDO().m_uid))
			{
				return(null);
			}
			return(new BrewJob(this, empty, store, mead));
		}

		/// <summary>
		/// Whether a chest holds each mead base, in the order of CityBrewing.Bases, filled by BasesHeld - kept and reused,
		/// as the Brewer looks for work at the fermenters often
		/// </summary>
		private static readonly bool[] basesHeld = new bool[CityBrewing.Bases.Length];

		/// <summary>
		/// Works out which mead bases a chest the viking may take from holds, leaving out the chests it's avoiding
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>Whether a chest holds each, in the order of CityBrewing.Bases - a shared buffer, read before the next
		/// call</returns>
		private bool[] BasesHeld(List<Container> chests)
		{
			for (int i = 0; i < basesHeld.Length; i++)
			{
				basesHeld[i] = false;
				foreach (Container chest in chests)
				{
					if (CityChests.Held(chest, CityBrewing.Bases[i]) > 0 && !Avoided(chest.m_nview.GetZDO().m_uid))
					{
						basesHeld[i] = true;
						break;
					}
				}
			}
			return(basesHeld);
		}

		/// <summary>
		/// Works out how many more of each mead its chest takes (see CityDeliveries.Sources), how many of each the
		/// Brewery's fermenters are making, and how many a mead base makes, in the order of CityBrewing.Meads
		/// </summary>
		/// <param name="fermenters">The Brewery's fermenters</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="fermenting">Set to how many of each are fermenting</param>
		/// <param name="perBase">Set to how many meads each base makes, 0 with no fermenter loaded</param>
		/// <returns>How many more of each its chest takes</returns>
		private int[] MeadRoom(List<Fermenter> fermenters, List<Container> chests, out int[] fermenting, out int[] perBase)
		{
			int[] room = new int[CityBrewing.Meads.Length];
			fermenting = new int[CityBrewing.Meads.Length];
			perBase = new int[CityBrewing.Meads.Length];
			for (int i = 0; i < CityBrewing.Meads.Length; i++)
			{
				room[i] = SourceRoom(CityBrewing.Meads[i], chests);
				perBase[i] = ((fermenters.Count > 0) ? CityBrewing.Makes(fermenters[0], CityBrewing.Bases[i]) : 0);
			}
			foreach (Fermenter fermenter in fermenters)
			{
				int making = CityBrewing.Making(fermenter);
				if (making >= 0)
				{
					fermenting[making] += CityBrewing.Makes(fermenter, CityBrewing.Bases[making]);
				}
			}
			return(room);
		}

		/// <summary>
		/// How often the Brewer looks for a mead base to make, in seconds, since it plans each recipe from the chests
		/// </summary>
		private const float MeadBaseCheckInterval = 15f;

		/// <summary>
		/// When the viking next looks for a mead base to make, by Time.time
		/// </summary>
		private float nextMeadBaseCheck;

		/// <summary>
		/// Finds a mead base for a city's Brewer to make at its station, the way a meal is made (see MealJob) - one the
		/// chests hold fewer than CityBrewing.BasesKept of, whose mead has room left for it (see CityBrewing.BaseWanted),
		/// healing and stamina in turn as each is wanted, from what the city's chests hold past what the Brewer leaves
		/// for the Baker and the households (see BrewerLeaves)
		/// </summary>
		/// <returns>The job, or null when no base is wanted, the city is short of what one takes, or its station is in
		/// use</returns>
		private Job FindMeadBaseWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextMeadBaseCheck || IsNight() || IsDusk())
			{
				return(null);
			}
			nextMeadBaseCheck = Time.time + MeadBaseCheckInterval;
			List<Fermenter> fermenters = CityBrewing.Fermenters(village);
			if (fermenters.Count == 0)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			int[] room = MeadRoom(fermenters, chests, out int[] fermenting, out int[] perBase);
			for (int i = 0; i < CityBrewing.Bases.Length; i++)
			{
				string meadBase = CityBrewing.Bases[i];
				int roomLeft = ((room[i] == int.MaxValue) ? int.MaxValue : room[i] - fermenting[i]);
				if (!CityBrewing.BaseWanted(Stored(meadBase, chests), roomLeft, Mathf.Max(1, perBase[i])))
				{
					continue;
				}
				ArrowPlan plan = PlanCraft(meadBase, out string missing);
				if (plan == null)
				{
					if (missing != null)
					{
						TestLog.Count("Mead bases not made, by what they lacked", meadBase + " (no " + missing + ")");
					}
					continue;
				}
				plan.Leaves = BrewerLeaves(plan);
				string leftToOthers = ShortOfSpare(plan, chests);
				if (leftToOthers != null)
				{
					TestLog.Count("Mead bases not made, by what they lacked", meadBase + " (no " + leftToOthers + " past what the Baker and the households keep)");
					continue;
				}
				if (plan.Station != null && plan.Wood <= 0 && ClaimObject(plan.Station.GetComponent<ZNetView>()))
				{
					return(new MealJob(this, plan, 1, null, CityBrewing.Meads[i]));
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out how many of each ingredient of a mead base the Brewer leaves in the chest the city delivers it from,
		/// for those it delivers, the cloudberries - what a day of the Baker's foods takes of it (see DayBaking), and
		/// never fewer than the deliveries keep back there (see CityDeliveries.KeptBack)
		/// </summary>
		/// <param name="plan">The mead base</param>
		/// <returns>How many it leaves, by the ingredient's prefab name</returns>
		private Dictionary<string, int> BrewerLeaves(ArrowPlan plan)
		{
			Dictionary<string, int> leaves = new Dictionary<string, int>();
			CityLedger ledger = CityLedger.Of(village);
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				if (CityDeliveries.Sources.ContainsKey(other.Key))
				{
					leaves[other.Key] = Mathf.Max(CityDeliveries.KeptBack(ledger, other.Key), DayBaking(other.Key));
				}
			}
			return(leaves);
		}

		/// <summary>
		/// Finds an ingredient of a mead base the city's chests can't spare enough of (see SpareIn), counting what the
		/// viking carries for crafting
		/// </summary>
		/// <param name="plan">The mead base, with what it leaves worked out</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The ingredient's prefab name, or null when they can spare enough of each</returns>
		private string ShortOfSpare(ArrowPlan plan, List<Container> chests)
		{
			foreach (KeyValuePair<string, int> other in plan.Others)
			{
				if (!plan.Leaves.ContainsKey(other.Key))
				{
					continue;
				}
				int spare = CarriedCraft(other.Key);
				foreach (Container chest in chests)
				{
					spare += SpareIn(chest, other.Key, plan);
				}
				if (spare < other.Value)
				{
					return(other.Key);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a city's chests hold anything that protects from freezing (see CityWarmth.Protects), like a lox
		/// cape - a mead base doesn't, though its mead would
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>True when they do</returns>
		internal static bool CityKeepsWarm(List<Container> chests)
		{
			foreach (Container chest in chests)
			{
				Inventory inventory = chest.GetInventory();
				if (inventory != null && inventory.GetAllItems().Exists(CityWarmth.Protects))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the nearest of some fermenters to the viking
		/// </summary>
		/// <param name="fermenters">The fermenters</param>
		/// <returns>The nearest, or null when there are none</returns>
		private Fermenter Nearest(List<Fermenter> fermenters)
		{
			Fermenter nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Fermenter fermenter in fermenters)
			{
				float distance = Vector3.Distance(fermenter.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = fermenter;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// A city's Brewer at one of the Brewery's fermenters - tapping it the way a player does, then picking up the meads
		/// that pour out and putting them in the chest they're delivered from (see CityDeliveries.Sources), or taking a
		/// mead base from a chest and setting the fermenter fermenting it
		/// </summary>
		private class BrewJob : Job
		{
			private readonly Fermenter fermenter;
			private readonly Container store;
			private readonly string mead;

			/// <summary>
			/// Which of CityBrewing.Meads it taps or sets the fermenter for, or -1 for none of them
			/// </summary>
			private readonly int brewing;
			private bool taken;
			private bool tapped;
			private bool collected;
			private float actAt = -1f;
			private float waitUntil;
			private string doing = "walking to a fermenter";

			/// <summary>
			/// Makes the job, with the fermenter already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="barrel">The fermenter</param>
			/// <param name="baseChest">The chest holding the mead base to set it with, or null to tap it</param>
			/// <param name="meadBase">The mead base's prefab name, or null to tap it</param>
			public BrewJob(VillageLife owner, Fermenter barrel, Container baseChest, string meadBase) : base(owner)
			{
				fermenter = barrel;
				store = baseChest;
				mead = meadBase;
				brewing = ((meadBase != null) ? System.Array.IndexOf(CityBrewing.Bases, meadBase) : CityBrewing.Making(barrel));
			}

			/// <summary>
			/// Lists the city's Make order for the mead it taps or sets the fermenter for
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				if (brewing >= 0)
				{
					orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Make, Item = CityBrewing.Meads[brewing] });
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return(((mead == null) ? "Brew, tapping a fermenter" : "Brew, setting a fermenter with " + mead) + ", " + doing);
			}

			/// <summary>
			/// Taps or sets the fermenter - leaving one it can't get to alone for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or it can't go on</returns>
			public override bool Tick(float dt)
			{
				if (fermenter == null || fermenter.m_nview == null || !fermenter.m_nview.IsValid())
				{
					return(true);
				}
				if (mead != null && !taken)
				{
					return(TakeBase(dt));
				}
				if (tapped)
				{
					return(Collect(dt));
				}
				if (!life.WalkToReach(dt, fermenter.gameObject, fermenter.transform.position, FermenterReach))
				{
					return(life.moveFailed ? GiveUp(fermenter.m_nview) : false);
				}
				if (actAt < 0f)
				{
					life.ai.StopMoving();
					life.Face(fermenter.transform.position);
					VikingPoses.Interact(life.humanoid);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				Worked();
				if (mead == null)
				{
					if (!CityBrewing.Ready(fermenter))
					{
						return(true);
					}
					int making = CityBrewing.Making(fermenter);
					if (making >= 0)
					{
						CityOrderLog.Done(life.village, CityWorkOrders.Kind.Make, CityBrewing.Meads[making], CityBrewing.Makes(fermenter, CityBrewing.Bases[making]));
					}
					fermenter.m_nview.InvokeRPC("RPC_Tap");
					TestLog.Count("Fermenters tapped", ((fermenter.m_nview.GetZDO().GetInt(CityBrewing.DaysKey) > 0) ? CityBrewing.BreweryName : "Tavern"));
					tapped = true;
					waitUntil = Time.time + fermenter.m_tapDelay + DropSettle + TapWaitMax;
					doing = "picking up the meads";
					return(false);
				}
				ItemDrop.ItemData carried = life.humanoid.GetInventory().m_inventory.Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && item.m_dropPrefab.name == mead);
				if (carried != null && fermenter.GetContent() == 0 && fermenter.AddItem(life.humanoid, carried))
				{
					Plugin.Log.LogInfo("City: " + life.LogName() + " set a fermenter fermenting " + mead + " on day " + EnvMan.instance.GetDay());
					TestLog.Count("Fermenters set", mead);
				}
				return(true);
			}

			/// <summary>
			/// Walks to the chest holding the mead base and takes one
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it can't go on</returns>
			private bool TakeBase(float dt)
			{
				if (store == null || !life.Usable(store))
				{
					return(true);
				}
				doing = "fetching a mead base";
				if (!life.AtChest(store))
				{
					life.GoToChest(dt, store);
					return(life.moveFailed ? GiveUp(store.m_nview) : false);
				}
				if (actAt < 0f)
				{
					life.Face(store.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(store);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				taken = true;
				doing = "walking to a fermenter";
				return(life.TakeAsLoot(store, mead, 1) <= 0);
			}

			/// <summary>
			/// Picks up the meads the tapped fermenter poured out, then puts them in their chest
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they're put away, or there's nowhere to put them</returns>
			private bool Collect(float dt)
			{
				if (!collected)
				{
					Vector3 spout = ((fermenter.m_outputPoint != null) ? fermenter.m_outputPoint.position : fermenter.transform.position);
					bool waiting = false;
					foreach (ItemDrop drop in ItemDrop.s_instances.ToArray())
					{
						if (drop == null || drop.m_nview == null || !drop.m_nview.IsValid() || System.Array.IndexOf(CityBrewing.Meads, Utils.GetPrefabName(drop.gameObject)) < 0 || Vector3.Distance(drop.transform.position, spout) > TapPickReach)
						{
							continue;
						}
						if (!life.PickUpLoot(drop.m_nview))
						{
							waiting = true;
						}
					}
					if (waiting && Time.time < waitUntil)
					{
						return(false);
					}
					collected = true;
				}
				ItemDrop.ItemData meads = life.humanoid.GetInventory().m_inventory.Find((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && System.Array.IndexOf(CityBrewing.Meads, item.m_dropPrefab.name) >= 0);
				if (meads == null)
				{
					return(true);
				}
				Container chest = ((CityDeliveries.Sources.TryGetValue(meads.m_dropPrefab.name, out string role)) ? life.UsableChests().Find((Container found) => CityChests.RoleNameOf(found) == role) : null);
				if (chest == null || !life.Usable(chest))
				{
					return(true);
				}
				doing = "putting the meads away";
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					return(life.moveFailed ? GiveUp(chest.m_nview) : false);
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
				foreach (ItemDrop.ItemData loot in life.humanoid.GetInventory().m_inventory.FindAll((ItemDrop.ItemData item) => IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && System.Array.IndexOf(CityBrewing.Meads, item.m_dropPrefab.name) >= 0))
				{
					life.PutLoot(chest, loot);
				}
				return(true);
			}

			/// <summary>
			/// Leaves something it couldn't get to alone for a while
			/// </summary>
			/// <param name="view">What it couldn't get to</param>
			/// <returns>True, ending the job</returns>
			private bool GiveUp(ZNetView view)
			{
				life.moveFailed = false;
				life.Avoid(view);
				return(true);
			}
		}
	}
}
