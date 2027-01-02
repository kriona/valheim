using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's first Farmer and Farm Guard working its farm in the Meadows (see CityOutpost) - going there through the
	/// portal in the morning, working only its fields out of its own chest while they're there, and bringing the harvest
	/// home before the tavern. A city viking only looks at the fields and chests on its own side of the portal
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a viking waits before it looks again for a reason to go to the farm, after finding none and after
		/// coming home from it, in seconds
		/// </summary>
		private const float OutpostCheckInterval = 10f;
		private const float OutpostTripPause = 120f;

		/// <summary>
		/// How long a Farm Guard with nothing to plant at the farm guards the Farmer there before it looks for work again,
		/// in seconds, and how far from the Farmer it lets itself get, in meters
		/// </summary>
		private const float OutpostGuardTime = 10f;
		private const float OutpostGuardReach = 6f;

		/// <summary>
		/// When the viking next looks for a reason to go to the farm
		/// </summary>
		private float nextOutpostTrip;

		/// <summary>
		/// Whether the viking looks at the farm's fields and chests from the city, as if it were there (see
		/// OutpostWorkWaits)
		/// </summary>
		private bool lookAcross;

		/// <summary>
		/// Where the city's farm stands and whether the viking is there, and the frame they were found on
		/// </summary>
		private Vector3 outpostSite;
		private bool outpostHere;
		private int outpostFrame = -1;

		/// <summary>
		/// When a viking with no village loaded next looks whether it's at its city's farm
		/// </summary>
		private float nextCityAtFarm;

		/// <summary>
		/// Finds the viking's city while the city isn't loaded and the viking is at its farm (see CityOutpostAnchor) -
		/// looking every WorkCheckInterval seconds until it has found it
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The city, or null</returns>
		private Village CityAtFarm(ZDO zdo)
		{
			if (village == null && Time.time < nextCityAtFarm)
			{
				return(null);
			}
			nextCityAtFarm = Time.time + WorkCheckInterval;
			return(CityOutpostAnchor.CityOf(zdo));
		}

		/// <summary>
		/// Finds where the viking's city's farm stands and whether the viking is there, once a frame
		/// </summary>
		private void FindOutpost()
		{
			if (outpostFrame == Time.frameCount)
			{
				return;
			}
			outpostFrame = Time.frameCount;
			outpostSite = ((village != null && village.IsCity()) ? CityOutpost.SiteOf(village.Zdo) : Vector3.zero);
			outpostHere = CityOutpost.IsAt(outpostSite, transform.position);
		}

		/// <summary>
		/// Checks whether the viking is at its city's farm in the Meadows
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AtOutpost()
		{
			FindOutpost();
			return(outpostHere);
		}

		/// <summary>
		/// Checks whether a point is on the other side of the portal from where the viking works - at the farm for one in
		/// the city, and anywhere else for one at the farm or looking at it (see lookAcross)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private bool AcrossPortal(Vector3 point)
		{
			FindOutpost();
			return(outpostSite != Vector3.zero && CityOutpost.IsAt(outpostSite, point) != (lookAcross || outpostHere));
		}

		/// <summary>
		/// Gets the open ground the viking runs to and is freed onto - by the farm's portal while it's at the farm, and
		/// otherwise its village's rally point
		/// </summary>
		/// <returns>The spot</returns>
		private Vector3 OpenGround()
		{
			if (!AtOutpost())
			{
				return(village.RallyPoint());
			}
			TeleportWorld portal = CityOutpostBuilder.Portal(village.Zdo, true);
			return((portal != null) ? CityHub.FrontOf(portal) : outpostSite);
		}

		/// <summary>
		/// Works out how far a point is past the edge of the ground the viking defends - the farm's while it's there, and
		/// otherwise its village's
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>How far, in meters, 0 or less on that ground</returns>
		private float PastHomeGround(Vector3 point)
		{
			return(AtOutpost() ? Utils.DistanceXZ(point, outpostSite) - CityOutpost.Reach / 2f : village.DistanceOutside(point));
		}

		/// <summary>
		/// Checks whether a point is on the ground the viking defends (see PastHomeGround) - the farm's while it's there, and
		/// otherwise its village's
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private bool OnHomeGround(Vector3 point)
		{
			return(AtOutpost() ? PastHomeGround(point) <= 0f : village.Contains(point));
		}

		/// <summary>
		/// Gets the chests on the viking's side of the portal (see AcrossPortal) - the farm's while it's there or looking
		/// at it, and otherwise its village's (see FrameVillageChests)
		/// </summary>
		/// <returns>The chests, a list that isn't to be changed</returns>
		private List<Container> SideChests()
		{
			if (!lookAcross && !AtOutpost())
			{
				return(FrameVillageChests(village));
			}
			FindOutpost();
			return(LoadedChests().FindAll(IsSideChest));
		}

		/// <summary>
		/// Checks whether a chest is one the viking may use on its side of the portal (see SideChests)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>True when it is</returns>
		private bool IsSideChest(Container chest)
		{
			if (!lookAcross && !AtOutpost())
			{
				return(IsVillageChest(village, chest));
			}
			return(FitsVillageChest(chest) && !VillageChestUse.KeptOut(chest) && CityOutpost.IsAt(outpostSite, chest.transform.position));
		}

		/// <summary>
		/// Gets the chests that have to take what the viking harvests - its city's for one at the farm or looking at it,
		/// which brings the harvest home, and otherwise those it may use
		/// </summary>
		/// <returns>The chests, or null when the city isn't loaded, so what room it has isn't known</returns>
		private List<Container> HarvestChests()
		{
			if (AtOutpost() && !village.IsLoaded())
			{
				return(null);
			}
			return((lookAcross || AtOutpost()) ? VillageChests(village) : UsableChests());
		}

		/// <summary>
		/// Looks at something on the city's side of the portal while the viking looks at the farm from the city (see
		/// lookAcross)
		/// </summary>
		/// <param name="check">What it looks at</param>
		/// <returns>What it finds, or false when it isn't looking at the farm</returns>
		private bool CityHas(System.Func<bool> check)
		{
			if (!lookAcross)
			{
				return(false);
			}
			lookAcross = false;
			try
			{
				return(check());
			}
			finally
			{
				lookAcross = true;
			}
		}

		/// <summary>
		/// Checks whether the farm has something for the viking to harvest or plant, looking from the city - with the
		/// tools and seeds it can take along from the city counted too
		/// </summary>
		/// <returns>True when it has</returns>
		private bool OutpostWorkWaits()
		{
			lookAcross = true;
			try
			{
				return(FarmWorkHere(out string _));
			}
			finally
			{
				lookAcross = false;
			}
		}

		/// <summary>
		/// Finds the Farmer working at the farm
		/// </summary>
		/// <returns>The Farmer, or null when none is there</returns>
		private Character OutpostFarmer()
		{
			FindOutpost();
			return(village.Vikings().Find((Character other) => other != null && other != humanoid && !other.IsDead() && other.m_nview != null && other.m_nview.IsValid() && CityOutpost.IsAt(outpostSite, other.transform.position) && CityProfessions.Of(other.m_nview.GetZDO()) == CityProfessions.Profession.Farmer));
		}

		/// <summary>
		/// Checks whether the viking is the one of its profession that works the farm - the city's first Farmer or its
		/// first Farm Guard
		/// </summary>
		/// <param name="farmer">Set to whether it's the Farmer</param>
		/// <returns>True when it is</returns>
		private bool WorksOutpost(out bool farmer)
		{
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			farmer = (profession == CityProfessions.Profession.Farmer);
			if (farmer)
			{
				return(ProfessionRank(profession) == 0);
			}
			return(profession == CityProfessions.Profession.FarmGuard && FarmGuardRank() == 0);
		}

		/// <summary>
		/// Finds a trip through the portal to the city's farm - for the Farmer and the Farm Guard who work it, in their work
		/// time up to CityOutpost.LastTripHour, while it has work for them or the Farm Guard has the Farmer there to guard.
		/// What they carry for the city's chests is put away first
		/// </summary>
		/// <returns>The job, or null when it doesn't go</returns>
		private Job FindOutpostTrip()
		{
			if (Time.time < nextOutpostTrip || village == null || !village.IsCity() || IsTraveler() || workingLate || EnvMan.instance == null || CityOutpost.StageOf(village.Zdo) != CityOutpost.Stage.Built)
			{
				return(null);
			}
			nextOutpostTrip = Time.time + OutpostCheckInterval;
			if (!CityOutpost.SetsOut(EnvMan.instance.GetDayFraction() * 24f) || CityActivity() != CitySchedule.Activity.Work || CarriedLoot() != null || VillageRaids.On(village) || !WorksOutpost(out bool farmer))
			{
				return(null);
			}
			if (CityOutpostBuilder.Portal(village.Zdo, false) == null || CityOutpostBuilder.Portal(village.Zdo, true) == null)
			{
				return(null);
			}
			return((OutpostWorkWaits() || (!farmer && OutpostFarmer() != null)) ? new OutpostTripJob(this, true) : null);
		}

		/// <summary>
		/// Checks whether the viking's day at the farm is over (see CityOutpost.DayOver) - or its work time is
		/// </summary>
		/// <returns>True when it goes home</returns>
		private bool OutpostDayOver()
		{
			return(EnvMan.instance == null || CityOutpost.DayOver(EnvMan.instance.GetDayFraction() * 24f) || CityActivity() != CitySchedule.Activity.Work);
		}

		/// <summary>
		/// How near where the farm's portal stood what it dropped is picked up, in meters
		/// </summary>
		private const float SparesReach = 5f;

		/// <summary>
		/// Checks whether the farm's portal is gone and is being built back, or the viking can build it back out of the
		/// farm's chest (see CityOutpostBuilder.Spares)
		/// </summary>
		/// <param name="record">Set to the portal</param>
		/// <returns>True when it is or can</returns>
		private bool PortalWorkWaits(out PieceRecord record)
		{
			if (!CityOutpostBuilder.PortalGone(village.Zdo, out record))
			{
				return(false);
			}
			return(HeldByOther(RecordKey(record)) || (HasHammer() && !Warded(record.Position) && !AvoidsWorkAt(record.Position) && !RebuildGivenUp(record) && HasBuildNeeds(CityOutpostBuilder.PortalNeeds(record), new List<KeyValuePair<string, int>>())));
		}

		/// <summary>
		/// Picks up what the farm's portal dropped as it broke, lying where it stood, to go back in the farm's chest as
		/// spares
		/// </summary>
		/// <param name="at">Where the portal stood</param>
		private void PickUpSpares(Vector3 at)
		{
			List<KeyValuePair<string, int>> spares = CityOutpostBuilder.Spares();
			foreach (ItemDrop drop in ItemDrop.s_instances.ToArray())
			{
				if (drop == null || drop.m_nview == null || !drop.m_nview.IsValid() || drop.m_itemData.m_dropPrefab == null || Utils.DistanceXZ(drop.transform.position, at) > SparesReach)
				{
					continue;
				}
				string name = PrefabNames.Of(drop.m_itemData.m_dropPrefab);
				if (!spares.Exists((KeyValuePair<string, int> spare) => spare.Key == name) || !OwnItem(drop.m_nview))
				{
					continue;
				}
				ItemDrop.ItemData item = TakingOf(drop.m_nview, null);
				int taken = ((item != null) ? Carry(item, item.m_stack, CarryLoot) : 0);
				if (taken > 0)
				{
					TakeLying(drop.m_nview, item, taken);
				}
			}
		}

		/// <summary>
		/// Picks what the viking does at the farm - building its portal back when that's gone, its fields while they have
		/// work for it, a Farm Guard guarding the Farmer while they work, and otherwise going home, once the portal another
		/// viking builds back stands
		/// </summary>
		/// <returns>The job</returns>
		private Job FindOutpostWork()
		{
			bool portalWaits = PortalWorkWaits(out PieceRecord portal);
			if (portalWaits && !HeldByOther(RecordKey(portal)) && ClaimWork(RecordKey(portal)))
			{
				return(new RebuildJob(this, portal, false));
			}
			if (!OutpostDayOver())
			{
				EatOwnInCity();
				if (WorksOutpost(out bool farmer) && FarmWorkHere(out string _))
				{
					return(new FarmJob(this));
				}
				Character guarded = (farmer ? null : OutpostFarmer());
				if (guarded != null)
				{
					return(new OutpostGuardJob(this, guarded));
				}
			}
			return(portalWaits ? (Job)new IdleJob(this, WorkCheckInterval) : new OutpostTripJob(this, false));
		}

		/// <summary>
		/// Runs the viking's life while it's at the city's farm - nothing but the farm's work (see FindOutpostWork), dropped
		/// for the way home once its day there is over
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True, as its life handled the update</returns>
		private bool LiveAtOutpost(float dt)
		{
			if (job != null && !(job is OutpostTripJob || job is FarmJob || job is OutpostGuardJob || job is RebuildJob || job is IdleJob))
			{
				Interrupt("being at the city's farm");
			}
			if (job != null && !(job is OutpostTripJob || job is RebuildJob || job is IdleJob) && Time.time >= nextWorkCheck)
			{
				nextWorkCheck = Time.time + WorkCheckInterval;
				if (OutpostDayOver())
				{
					StopJobFor("its day at the farm being over");
				}
			}
			if (job == null)
			{
				job = FindOutpostWork();
				job.Begin();
			}
			return(CarryOnJob(dt));
		}

		/// <summary>
		/// Moves the viking through the portal to a spot on the other side, letting go of the way it was walking
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="facing">Which way it faces there</param>
		private void CrossPortal(Vector3 spot, Quaternion facing)
		{
			CityStartSpots.Move(nview.GetZDO(), spot);
			transform.rotation = facing;
			humanoid.m_body.rotation = facing;
			humanoid.m_body.linearVelocity = Vector3.zero;
			ai.StopMoving();
			ResetStuck();
			roadRoute = null;
			returning = false;
			cityReturning = false;
			moveFailed = false;
			outpostFrame = -1;
		}

		/// <summary>
		/// Going through the portal between the city and its farm. On the way out it takes along the cultivator, and for the
		/// Farmer the scythe, that it and the farm's chest lack, and the seeds the chest is short of. On the way home it
		/// leaves its tools and up to CityOutpost.SeedsKept of each crop's seeds in the farm's chest, and brings the city
		/// the rest. The farm has no station to repair at, so it repairs its worn tools in the city, before it goes and once
		/// it's home
		/// </summary>
		private class OutpostTripJob : Job
		{
			/// <summary>
			/// Whether it goes to the farm, rather than home
			/// </summary>
			private readonly bool going;

			/// <summary>
			/// The seeds and the portal's spares it takes along from the city's chests, by prefab name, with how many, the
			/// chest it takes the next of them from, the tools it still has to get, and its run to get the next
			/// </summary>
			private readonly List<KeyValuePair<string, int>> brings = new List<KeyValuePair<string, int>>();
			private Container chest;
			private readonly List<string> tools = new List<string>();
			private ItemRun toolRun;

			/// <summary>
			/// Repairing its worn tools, and whether it's done with that
			/// </summary>
			private readonly ToolRepair repair;
			private bool repaired;

			/// <summary>
			/// Whether it's done at the chests, whether it's through the portal, and when it reaches into the chest it's at, in
			/// Time.time seconds, or -1
			/// </summary>
			private bool packed;
			private bool crossed;
			private float actAt = -1f;

			/// <summary>
			/// When it first found no way home through a portal, in Time.time seconds, or -1, and how long it waits for one
			/// before it goes without, in seconds
			/// </summary>
			private float lostSince = -1f;
			private const float JoinWait = 30f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="toFarm">True to go to the farm, false to go home</param>
			public OutpostTripJob(VillageLife owner, bool toFarm) : base(owner)
			{
				going = toFarm;
				repair = new ToolRepair(owner);
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Where it goes</returns>
			public override string Describe()
			{
				return(going ? "Go to the city's farm" : "Go home from the city's farm");
			}

			/// <summary>
			/// Works out what it takes along to the farm, or finds the farm's chest to leave things in
			/// </summary>
			public override void Begin()
			{
				if (going)
				{
					PlanBrings();
				}
				else
				{
					chest = life.Nearest(life.UsableChests());
				}
			}

			/// <summary>
			/// Works out what it takes along that the farm's chest lacks - seeds, the spares its portal is built back with, and
			/// the tools it has none of either
			/// </summary>
			private void PlanBrings()
			{
				HashSet<string> seeds = CityOutpostBuilder.Seeds();
				List<KeyValuePair<string, int>> spares = CityOutpostBuilder.Spares();
				Dictionary<string, int> held = new Dictionary<string, int>();
				tools.Add(CultivatorPrefab);
				if (life.WorksOutpost(out bool farmer) && farmer)
				{
					tools.Add(ScythePrefab);
				}
				life.lookAcross = true;
				try
				{
					tools.RemoveAll((string tool) => life.ChestFieldTools(tool).Exists(UnbrokenTool));
					foreach (string seed in seeds)
					{
						held[seed] = Stored(seed, life.UsableChests());
					}
					foreach (KeyValuePair<string, int> spare in spares)
					{
						held[spare.Key] = Stored(spare.Key, life.UsableChests());
					}
				}
				finally
				{
					life.lookAcross = false;
				}
				foreach (string seed in seeds)
				{
					int bring = CityOutpost.SeedsToBring(held[seed]) - life.CarriedCraft(seed);
					if (bring > 0)
					{
						brings.Add(new KeyValuePair<string, int>(seed, bring));
					}
				}
				foreach (KeyValuePair<string, int> spare in spares)
				{
					int bring = spare.Value - held[spare.Key] - life.CarriedCraft(spare.Key);
					if (bring > 0)
					{
						brings.Add(new KeyValuePair<string, int>(spare.Key, bring));
					}
				}
				tools.RemoveAll((string tool) => life.OwnTool(tool) != null || life.ReclaimCarriedTool(tool) != null);
			}

			/// <summary>
			/// Gets what it takes along or leaves what stays, then walks to the portal and goes through it, repairing its worn
			/// tools in the city
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's on the other side with that done, or when it can't get to the farm</returns>
			public override bool Tick(float dt)
			{
				if ((going || crossed) && !repaired)
				{
					repaired = Repair(dt);
					return(crossed && repaired);
				}
				if (toolRun != null || tools.Count > 0)
				{
					FetchTool(dt);
					return(false);
				}
				if (!packed)
				{
					packed = (going ? Bring(dt) : Leave(dt));
					return(false);
				}
				return(Cross(dt));
			}

			/// <summary>
			/// Ends the trip, with what it took along for the farm going back to the chests when it didn't get there
			/// </summary>
			public override void End()
			{
				repair.Release();
				if (toolRun != null)
				{
					toolRun.Release();
				}
				if (going && !crossed)
				{
					life.ReturnCraft();
				}
			}

			/// <summary>
			/// Repairs the next of its cultivators and scythes that's worn
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once none is left worn, or it can't repair it</returns>
			private bool Repair(float dt)
			{
				ItemDrop.ItemData worn = life.humanoid.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => IsFarmTool(item) && !VikingItems.IsProp(item) && RepairsBeforeSwing(item));
				if (worn == null)
				{
					return(true);
				}
				repair.Tick(dt, worn, out bool gaveUp);
				life.moveFailed = false;
				return(gaveUp);
			}

			/// <summary>
			/// Gets the next tool it takes along from the city's chests, going without one none of them holds unbroken
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			private void FetchTool(float dt)
			{
				if (toolRun == null)
				{
					string tool = tools[0];
					tools.RemoveAt(0);
					System.Predicate<ItemDrop.ItemData> wanted = (ItemDrop.ItemData item) => IsFieldTool(item, tool) && UnbrokenTool(item);
					Container store = life.FreeChestWith(wanted, tool);
					toolRun = ((store != null) ? new ItemRun(life, store, wanted, tool, null, false) : null);
					return;
				}
				if (toolRun.Tick(dt, out ItemDrop.ItemData _))
				{
					toolRun.Release();
					toolRun = null;
				}
			}

			/// <summary>
			/// Takes the seeds and spares the farm is short of from the city's chests, one kind at a time
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has what the chests hold of them</returns>
			private bool Bring(float dt)
			{
				if (brings.Count == 0)
				{
					return(true);
				}
				KeyValuePair<string, int> next = brings[0];
				if (chest == null)
				{
					chest = life.ChestWithCraft(next.Key);
				}
				if (chest == null)
				{
					brings.RemoveAt(0);
					return(false);
				}
				if (!Reach(dt))
				{
					return(false);
				}
				if (chest != null)
				{
					life.TakeCraft(chest, next.Key, next.Value);
				}
				chest = null;
				brings.RemoveAt(0);
				return(false);
			}

			/// <summary>
			/// Leaves its tools and the seeds and spares the farm keeps in the farm's chest
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has, or there's no chest it can leave them in</returns>
			private bool Leave(float dt)
			{
				if (chest == null)
				{
					return(true);
				}
				if (!Reach(dt))
				{
					return(false);
				}
				if (chest == null || !life.OpenChest(chest))
				{
					return(true);
				}
				HashSet<string> seeds = CityOutpostBuilder.Seeds();
				Inventory pack = life.humanoid.GetInventory();
				foreach (ItemDrop.ItemData item in new List<ItemDrop.ItemData>(pack.GetAllItems()))
				{
					if (item.m_dropPrefab == null)
					{
						continue;
					}
					string name = PrefabNames.Of(item.m_dropPrefab);
					if (IsFarmTool(item))
					{
						// A worn one goes home to be repaired
						if (!VikingItems.IsProp(item) && !RepairsBeforeSwing(item))
						{
							life.humanoid.UnequipItem(item, false);
							Store(pack, item, 1);
						}
					}
					else if (seeds.Contains(name) && VikingItems.IsCarried(item))
					{
						Store(pack, item, CityOutpost.SeedsToLeave(CityChests.Held(chest, name), item.m_stack));
					}
					else if (VikingItems.IsCarried(item))
					{
						int kept = CityOutpostBuilder.Spares().Find((KeyValuePair<string, int> spare) => spare.Key == name).Value;
						Store(pack, item, CityOutpost.ToLeave(kept, CityChests.Held(chest, name), item.m_stack));
					}
				}
				chest.m_closeEffects.Create(chest.transform.position, chest.transform.rotation);
				return(true);
			}

			/// <summary>
			/// Moves some of an item from its pack to the chest, as the chest's own
			/// </summary>
			/// <param name="pack">Its pack</param>
			/// <param name="item">The item</param>
			/// <param name="amount">How many</param>
			private void Store(Inventory pack, ItemDrop.ItemData item, int amount)
			{
				if (amount <= 0)
				{
					return;
				}
				ItemDrop.ItemData stored = item.Clone();
				stored.m_customData.Remove(VikingItems.CarryKey);
				stored.m_equipped = false;
				stored.m_stack = amount;
				Inventory store = chest.GetInventory();
				if (store.CanAddItem(stored, amount) && store.AddItem(stored))
				{
					pack.RemoveItem(item, amount);
				}
			}

			/// <summary>
			/// Walks to the chest and opens it, letting go of one it can't get to
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has opened it, or has let go of it</returns>
			private bool Reach(float dt)
			{
				if (!life.Usable(chest))
				{
					chest = null;
					return(true);
				}
				if (!life.AtChest(chest))
				{
					actAt = -1f;
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						chest = null;
						return(true);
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
				return(true);
			}

			/// <summary>
			/// Walks to the portal on this side and comes out of the one on the other. One with no way through a portal home
			/// turns up at the city's rally point, so a portal taken down never leaves anyone behind - once the city is
			/// loaded, when it isn't. Through a portal into a city that isn't loaded, it's there with what it carries once the
			/// city loads
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's at the farm, or when it can't get there - coming home, it goes on to its repairs</returns>
			private bool Cross(float dt)
			{
				ZDO anchor = life.village.Zdo;
				TeleportWorld near = CityOutpostBuilder.Portal(anchor, !going);
				TeleportWorld far = CityOutpostBuilder.Portal(anchor, going);
				bool away = (!going && !life.village.IsLoaded());
				ZDO awayPortal = ((away && near != null && near.TargetFound()) ? ZDOMan.instance.GetZDO(near.m_nview.GetZDO().GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal)) : null);
				bool lost = (near == null || (far == null && awayPortal == null));
				if (!lost)
				{
					if (!life.Go(dt, CityHub.FrontOf(near), 1f, false))
					{
						return(false);
					}
					lost = life.moveFailed;
					life.moveFailed = false;
				}
				// A portal gone at the farm is built back first (see FindOutpostWork), and one just built back takes the game a
				// few seconds to join
				if (lost && !going)
				{
					if (life.PortalWorkWaits(out PieceRecord _))
					{
						return(true);
					}
					lostSince = ((lostSince < 0f) ? Time.time : lostSince);
					if (Time.time - lostSince < JoinWait)
					{
						life.ai.StopMoving();
						return(false);
					}
				}
				if (lost && going)
				{
					life.nextOutpostTrip = Time.time + OutpostTripPause;
					return(true);
				}
				if (!lost && far == null)
				{
					CrossAway(awayPortal);
					return(true);
				}
				Vector3 spot = ((lost && away) ? Vector3.zero : (lost ? life.village.RallyPoint() : CityHub.FrontOf(far)));
				if ((lost && away) || !VillageRespawn.ZoneSettled(spot))
				{
					life.ai.StopMoving();
					return(false);
				}
				life.CrossPortal(spot, (lost ? life.transform.rotation : far.transform.rotation));
				crossed = true;
				if (!going)
				{
					life.nextOutpostTrip = Time.time + OutpostTripPause;
				}
				Plugin.Log.LogInfo("City farm: " + life.LogName() + (going ? " goes to the farm" : " comes home from the farm") + (lost ? " with no portal to take, so it turns up at the city's rally point" : ""));
				return(going);
			}

			/// <summary>
			/// Comes out of a portal where nothing is loaded, a meter above its foot the way a player does (see
			/// TeleportWorld.Teleport). The game unloads the viking on its next look at what's near, and it's held still until
			/// then so it doesn't fall with no ground under it
			/// </summary>
			/// <param name="portal">The portal's ZDO</param>
			private void CrossAway(ZDO portal)
			{
				Quaternion facing = portal.GetRotation();
				Vector3 spot = portal.GetPosition() + facing * Vector3.forward * CityHub.FrontReach + Vector3.up;
				life.CrossPortal(spot, facing);
				life.nview.GetZDO().SetRotation(facing);
				if (!ZoneSystem.instance.IsZoneLoaded(spot))
				{
					life.humanoid.m_body.isKinematic = true;
				}
				crossed = true;
				life.nextOutpostTrip = Time.time + OutpostTripPause;
				Plugin.Log.LogInfo("City farm: " + life.LogName() + " goes home from the farm to the city at " + Coords.Of(life.village.Farm) + ", which isn't loaded");
			}
		}

		/// <summary>
		/// A Farm Guard with nothing to plant keeping near the Farmer working at the city's farm, looking out for enemies
		/// </summary>
		private class OutpostGuardJob : Job
		{
			private readonly Character farmer;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="guarded">The Farmer</param>
			public OutpostGuardJob(VillageLife owner, Character guarded) : base(owner)
			{
				farmer = guarded;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name</returns>
			public override string Describe()
			{
				return("Guard the Farmer at the city's farm");
			}

			/// <summary>
			/// Checks that it walks to a spot that moves with the Farmer (see CheckStuck)
			/// </summary>
			/// <returns>True</returns>
			public override bool FollowsMovingSpot()
			{
				return(true);
			}

			/// <summary>
			/// Keeps within OutpostGuardReach of the Farmer and looks around
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True after OutpostGuardTime, or once the Farmer has left</returns>
			public override bool Tick(float dt)
			{
				if (farmer == null || farmer.IsDead() || Time.time - StartedAt >= OutpostGuardTime || !CityOutpost.IsAt(life.outpostSite, farmer.transform.position))
				{
					return(true);
				}
				if (Utils.DistanceXZ(life.transform.position, farmer.transform.position) > OutpostGuardReach)
				{
					life.Go(dt, farmer.transform.position, OutpostGuardReach / 2f, false);
					return(life.moveFailed);
				}
				life.ai.StopMoving();
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(3f, 6f);
					life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward);
				}
				return(false);
			}
		}
	}
}
