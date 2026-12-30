using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's shopkeepers minding their shops, and its Tavernkeepers their taverns (see MindShopJob and CITIES.md's
	/// Free Time)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a shopkeeper minds its shop before it picks its next job, in seconds
		/// </summary>
		private const float MindShopTimeMin = 60f;
		private const float MindShopTimeMax = 120f;

		/// <summary>
		/// How far the navmesh can lie from a kept spot in a shop before the spot counts as off it and is picked again,
		/// in meters (see ShopSpotLost)
		/// </summary>
		private const float ShopSpotDrift = 0.5f;

		/// <summary>
		/// The viking's own spot in its shop, which it stands at each time it minds it, and the middle of the shop it's in
		/// </summary>
		private Vector3 shopSpot;
		private Vector3 shopSpotIn;

		/// <summary>
		/// Whether the viking's spot in its shop is indoors, when it was picked, and for the log, how it was picked
		/// </summary>
		private bool shopSpotIndoors;
		private float shopSpotPicked;
		private string shopSpotHow = "";

		/// <summary>
		/// Which way the viking faces at its spot in its shop, in degrees about the vertical - the way the sign marking it
		/// faces (see CityPlan.IdleSign) - or NaN for a spot on its floor no sign marks
		/// </summary>
		private float shopSpotYaw = float.NaN;

		/// <summary>
		/// Until when the viking keeps its spot in its shop, one a sign marks, before it moves on to another, in Time.time
		/// seconds (see CityMarks.MovesOn)
		/// </summary>
		private float shopSpotUntil;

		/// <summary>
		/// The spot a sign marks in its shop that the viking last couldn't get to, and when, which it passes over for
		/// IdleMissWait seconds
		/// </summary>
		private Vector3 idleMissed;
		private float idleMissedAt = float.NegativeInfinity;

		/// <summary>
		/// How long a viking passes over a spot a sign marks in its shop after it couldn't get to it, in seconds
		/// </summary>
		private const float IdleMissWait = 300f;

		/// <summary>
		/// How far from a spot a sign marks in a shop the navmesh is looked for, in meters
		/// </summary>
		private const float IdleNavmeshReach = 1f;

		/// <summary>
		/// How far either side of the way a sign marking its spot faces a viking minding its shop looks, in degrees
		/// </summary>
		internal const float IdleLookSpread = 60f;

		/// <summary>
		/// How long a Smith minding the Smithy works at its forge for show, how long they wait between turns at it, how
		/// long they wait to look again when they can't start one, and how long after finding no way to it, in seconds
		/// </summary>
		private const float ForgeTurnMin = 20f;
		private const float ForgeTurnMax = 40f;
		private const float ForgeWaitMin = 60f;
		private const float ForgeWaitMax = 180f;
		private const float ForgeRetry = 15f;
		private const float ForgeMissWait = 300f;

		/// <summary>
		/// How often a Smith on a turn at the forge looks at whether to stop, and how long the job can go without a tick,
		/// as they turn to a player say, before the turn ends, in seconds
		/// </summary>
		private const float ForgeCheckInterval = 0.5f;
		private const float ForgeTickLapse = 0.5f;

		/// <summary>
		/// When a Smith next takes a turn at the Smithy's forge, in Time.time seconds, or below 0 before it's picked
		/// </summary>
		private float nextForgeTurn = -1f;

		/// <summary>
		/// Works out whether a Smith's turn at the forge is over, or can't start, and why
		/// </summary>
		/// <param name="atWork">Whether it's still their time to mind the shop</param>
		/// <param name="others">Whether anyone else is at the forge or on their way to it</param>
		/// <param name="left">How much of the turn is left, in seconds</param>
		/// <returns>Why, for the log, or null while the turn goes on</returns>
		internal static string ForgeTurnOver(bool atWork, bool others, float left)
		{
			if (!atWork)
			{
				return("work time is over");
			}
			if (others)
			{
				return("someone came to the forge");
			}
			return((left <= 0f) ? "the turn was up" : null);
		}

		/// <summary>
		/// Works out whether a Smith can't work at a forge for show now, and why (see ForgeTurnOver)
		/// </summary>
		/// <param name="forge">The forge</param>
		/// <param name="left">How much of the turn is left, in seconds</param>
		/// <returns>Why, or null when they can</returns>
		private string ForgeTurnOver(CraftingStation forge, float left)
		{
			FindOthersAtStation(forge);
			return(ForgeTurnOver(CityActivity() == CitySchedule.Activity.Work && !IsNight(), stationOthers.Count > 0, left));
		}

		/// <summary>
		/// Finds a city viking's shop to mind, when its schedule has it there - a Tavernkeeper's tavern all through its
		/// work, unless there's a crowd to play music or wait for (see FindMusicWork) or a Tankard or the Horn of
		/// Celebration to craft (see FindCityCraftWork), a shopkeeper's shop in its work time, but not at night, when
		/// there's no work for it (see FindWork) - only ever in the building of its own profession. One of a profession
		/// another mod added minds the building it works in (see FindAddedShopWork)
		/// </summary>
		/// <returns>The job - work found in a shopkeeper's work time, a Tavernkeeper's music or crafting, or minding the
		/// shop - or null when it doesn't mind one now</returns>
		private Job FindShopWork()
		{
			if (AddedProfessions.IsAdded(CityProfessions.Of(nview.GetZDO())))
			{
				return(FindAddedShopWork());
			}
			long start = PerfLog.Start();
			VillagePaths.House house = default(VillagePaths.House);
			bool housed = (CityActivity() == CitySchedule.Activity.Work && Home(out house));
			start = PerfLog.Next(PerfLog.FindGroup, "shop: its home", start);
			if (!housed)
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			bool tavernkeeper = (profession == CityProfessions.Profession.Tavernkeeper);
			bool keepsShop = ((tavernkeeper || CityProfessions.KeepsShop(profession)) && CityHomes.IsOwnBuilding(village, house, profession));
			start = PerfLog.Next(PerfLog.FindGroup, "shop: whether it's its own", start);
			if (!keepsShop)
			{
				return(null);
			}
			if (tavernkeeper)
			{
				Job music = FindMusicWork(house);
				start = PerfLog.Next(PerfLog.FindGroup, "shop: tavern music", start);
				if (music != null)
				{
					return(music);
				}
				Job craft = FindCityCraftWork();
				PerfLog.End(PerfLog.FindGroup, "city crafts", start);
				return(craft ?? new MindShopJob(this, house, true));
			}
			if (IsNight())
			{
				return(null);
			}
			return(FindWork() ?? new MindShopJob(this, house, false));
		}

		/// <summary>
		/// Finds what a city viking of a profession another mod added does in its work time while the building it works in
		/// stands - its work, then a job a mod added for when it's idle, and otherwise minding the building
		/// </summary>
		/// <returns>The job, or null when it's not at work or has no building, and goes about its day as any other</returns>
		private Job FindAddedShopWork()
		{
			string building = AddedProfessions.All.Of(CityProfessions.Of(nview.GetZDO()))?.Building;
			if (building == null || IsNight() || CityActivity() != CitySchedule.Activity.Work || !CityHomes.Find(village, building, out CityHomes.Place place))
			{
				return(null);
			}
			Vector3 middle = place.House.Center;
			if (!VillageRecords.StandingCore(village).Exists((VillagePaths.House standing) => Utils.DistanceXZ(standing.Center, middle) <= CityHomes.Match))
			{
				return(null);
			}
			return(FindWork() ?? FindAddedWork(VikingJobTime.WhenIdle) ?? new MindShopJob(this, place.House, false, building.Replace('_', ' ')));
		}

		/// <summary>
		/// Picks the viking's own spot in its shop - one of the spots signs mark in it that's free, at random (see
		/// FreeIdleSpots), or else a spot on its floor (see FloorSpot) - kept for each time it minds it, and picked again
		/// in another shop, once someone else stands on it, once it's off the navmesh, after the viking gave up on its way
		/// there, for a spot on the floor once one a sign marks is free, or for one a sign marks once it has kept it long
		/// enough and another is free (see RepickShopSpot)
		/// </summary>
		/// <param name="shop">The shop</param>
		/// <returns>The spot</returns>
		private Vector3 ShopSpot(VillagePaths.House shop)
		{
			List<Vector3> others = new List<Vector3>();
			foreach (VillageLife other in All)
			{
				if (other != this && other != null && other.active && other.job is MindShopJob)
				{
					others.Add(other.shopSpot);
				}
			}
			bool taken = others.Exists((Vector3 other) => Utils.DistanceXZ(other, shopSpot) < GatherClearance);
			List<CityMarks.Spot> idle = FreeIdleSpots(shop, others);
			bool unpicked = (shopSpotIn == Vector3.zero || Utils.DistanceXZ(shopSpotIn, shop.Center) > CityHomes.Match);
			bool idleWaits = (float.IsNaN(shopSpotYaw) && idle.Count > 0);
			List<CityMarks.Spot> elsewhere = CityMarks.Elsewhere(idle, shopSpot, GatherClearance);
			bool movesOn = (!unpicked && !float.IsNaN(shopSpotYaw) && CityMarks.MovesOn(elsewhere.Count, shopSpotUntil, Time.time));
			if (movesOn)
			{
				idle = elsewhere;
			}
			if (RepickShopSpot(taken, unpicked, (!unpicked && ShopSpotLost(shopSpot)), idleWaits, movesOn))
			{
				if (idle.Count > 0)
				{
					CityMarks.Spot pick = idle[Random.Range(0, idle.Count)];
					shopSpot = pick.Position;
					shopSpotYaw = pick.Yaw;
					shopSpotUntil = CityMarks.KeepUntil();
					shopSpotIndoors = true;
					shopSpotHow = "at one of the " + idle.Count + " free spots its signs mark";
				}
				else
				{
					FloorSpotMisses misses = ((TestLog.On || Player.m_debugMode) ? new FloorSpotMisses() : null);
					shopSpot = FloorSpot(shop, out shopSpotIndoors, misses);
					shopSpotYaw = float.NaN;
					shopSpotHow = ((misses != null) ? misses.Describe() : "");
				}
				shopSpotIn = shop.Center;
				shopSpotPicked = Time.time;
			}
			return(shopSpot);
		}

		/// <summary>
		/// Lists the spots signs mark in a shop to stand idle at (see CityMarks.IdleIn) that the viking can take - no other
		/// viking minding it keeps one within GatherClearance, it isn't the one the viking lately couldn't get to (see
		/// IdleMissWait), and it's on the navmesh, each moved onto the navmesh
		/// </summary>
		/// <param name="shop">The shop</param>
		/// <param name="others">The spots the other vikings minding their shops keep</param>
		/// <returns>The spots</returns>
		private List<CityMarks.Spot> FreeIdleSpots(VillagePaths.House shop, List<Vector3> others)
		{
			List<CityMarks.Spot> marked = CityMarks.IdleIn(village, shop);
			if (marked.Count == 0)
			{
				return(marked);
			}
			List<Vector3> avoid = new List<Vector3>();
			if (Time.time - idleMissedAt < IdleMissWait)
			{
				avoid.Add(idleMissed);
			}
			List<CityMarks.Spot> free = new List<CityMarks.Spot>();
			foreach (CityMarks.Spot spot in CityMarks.Free(marked, others, avoid, GatherClearance))
			{
				CityMarks.Spot onNavmesh = spot;
				if (Pathfinding.instance != null)
				{
					if (!NavmeshPoints.FindValidPoint(out Vector3 valid, spot.Position, IdleNavmeshReach, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					onNavmesh.Position = valid;
				}
				free.Add(onNavmesh);
			}
			return(free);
		}

		/// <summary>
		/// Works out whether a viking picks its spot in its shop again - when another viking minding it stands on it, when
		/// it has none in this shop (never picked, picked in another shop, or let go after it gave up on its way there),
		/// when the navmesh it was picked on has since been built again without it, when it stands on the floor while a
		/// spot a sign marks is free, or when it moves on to another spot a sign marks
		/// </summary>
		/// <param name="taken">Whether another viking minding it stands within GatherClearance of it</param>
		/// <param name="unpicked">Whether it has no spot in this shop</param>
		/// <param name="lost">Whether its spot is off the navmesh (see ShopSpotLost)</param>
		/// <param name="idleWaits">Whether its spot is on the floor, no sign marking it, while one a sign marks is free</param>
		/// <param name="movesOn">Whether it has kept a spot a sign marks long enough and another is free (see
		/// CityMarks.MovesOn)</param>
		/// <returns>True when it picks again</returns>
		internal static bool RepickShopSpot(bool taken, bool unpicked, bool lost, bool idleWaits, bool movesOn)
		{
			return(taken || unpicked || lost || idleWaits || movesOn);
		}

		/// <summary>
		/// Works out which way a viking minding its shop looks next - up to IdleLookSpread either side of the way the sign
		/// marking its spot faces, or anywhere on a spot no sign marks
		/// </summary>
		/// <param name="facing">The way the sign faces, in degrees about the vertical, or NaN for no sign</param>
		/// <param name="spread">How far to the side, from -1 to 1</param>
		/// <param name="anywhere">A random direction, for a spot no sign marks</param>
		/// <returns>The direction, level</returns>
		internal static Vector3 MindShopLook(float facing, float spread, Vector2 anywhere)
		{
			if (float.IsNaN(facing))
			{
				Vector2 look = ((anywhere.sqrMagnitude > 0.0001f) ? anywhere.normalized : Vector2.up);
				return(new Vector3(look.x, 0f, look.y));
			}
			float yaw = (facing + spread * IdleLookSpread) * Mathf.Deg2Rad;
			return(new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)));
		}

		/// <summary>
		/// Checks whether a kept spot in a shop is off the navmesh - none within ShopSpotDrift of it - like a spot picked
		/// from a tile built before the shop's floor and walls stood on it
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it is, false when it's on it or there's no navmesh to check against</returns>
		private static bool ShopSpotLost(Vector3 spot)
		{
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			return(!NavmeshPoints.FindValidPoint(out Vector3 valid, spot, ShopSpotDrift, Pathfinding.AgentType.Humanoid) || Vector3.Distance(valid, spot) > ShopSpotDrift);
		}

		/// <summary>
		/// Minding the viking's shop or tavern - walking to its own spot on the floor and standing there, looking around
		/// now and then, for MindShopTimeMin to MindShopTimeMax seconds, or sitting on a free seat near a spot a sign
		/// marks (see FindIdleSeat) until it's time to move on from the spot. Now and then a Smith works at the Smithy's
		/// forge for show, making, using and wearing down nothing, and gives it up to anyone who comes for it
		/// </summary>
		private class MindShopJob : Job
		{
			private readonly VillagePaths.House shop;
			private readonly bool tavern;
			private readonly string called;

			/// <summary>
			/// Gets whether it's a Tavernkeeper minding its tavern, rather than a shopkeeper its shop
			/// </summary>
			public bool Tavern => tavern;

			/// <summary>
			/// Gets the shop or tavern it minds
			/// </summary>
			public VillagePaths.House Shop => shop;

			private Vector3 spot;
			private float facing = float.NaN;
			private bool there;
			private float until = -1f;
			private float nextLook;

			/// <summary>
			/// The seat near its spot it sits on or is on its way to, or null when it stands
			/// </summary>
			private IdleSeat seat;

			/// <summary>
			/// Gets whether a Smith is on a turn at the forge, walking to it or working at it
			/// </summary>
			public bool ForgeTurn { get; private set; }

			/// <summary>
			/// The forge of the turn, whether the Smith has started working at it and until when, when they next look at
			/// whether to stop, when the turn last had a tick, and whether it's over, which ends the job
			/// </summary>
			private CraftingStation forge;
			private bool forging;
			private float forgeUntil;
			private float nextForgeCheck;
			private float forgeTickedAt;
			private bool forgeOver;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="shop">Its shop or tavern</param>
			/// <param name="tavern">True for a Tavernkeeper's tavern</param>
			/// <param name="called">What the building is called, for one a profession another mod added works in</param>
			public MindShopJob(VillageLife owner, VillagePaths.House shop, bool tavern, string called = "Shop") : base(owner)
			{
				this.shop = shop;
				this.tavern = tavern;
				this.called = (tavern ? "Tavern" : called);
			}

			/// <summary>
			/// Picks the viking's spot in its shop, which way it faces there, and the seat it takes near a spot a sign marks
			/// </summary>
			public override void Begin()
			{
				spot = life.ShopSpot(shop);
				facing = life.shopSpotYaw;
				seat = (float.IsNaN(facing) ? null : life.FindIdleSeat(spot));
			}

			/// <summary>
			/// Gets up and lets go of its seat, and stops working at the forge
			/// </summary>
			public override void End()
			{
				LeaveSeat();
				EndForgeTurn(life.stoppingFor ?? "the job ended");
			}

			/// <summary>
			/// Starts a Smith's turn at the Smithy's forge when one is due, getting up from their seat - not while anyone
			/// else is at the forge or on their way to it
			/// </summary>
			/// <returns>True when it started</returns>
			private bool StartForgeTurn()
			{
				if (tavern || CityProfessions.Of(life.nview.GetZDO()) != CityProfessions.Profession.Smith)
				{
					return(false);
				}
				if (life.nextForgeTurn < 0f)
				{
					life.nextForgeTurn = Time.time + Random.Range(ForgeWaitMin, ForgeWaitMax);
				}
				if (Time.time < life.nextForgeTurn)
				{
					return(false);
				}
				life.nextForgeTurn = Time.time + ForgeRetry;
				forge = life.FindStation(ForgeHash, shop);
				if (forge == null || life.ForgeTurnOver(forge, ForgeTurnMax) != null)
				{
					return(false);
				}
				LeaveSeat();
				ForgeTurn = true;
				forgeTickedAt = Time.time;
				return(true);
			}

			/// <summary>
			/// Walks to the forge and works at it until the turn is over (see ForgeTurnOver)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the turn is over</returns>
			private bool TickForge(float dt)
			{
				forgeTickedAt = Time.time;
				if (forge == null)
				{
					EndForgeTurn("the forge is gone");
					return(true);
				}
				if (Time.time >= nextForgeCheck)
				{
					nextForgeCheck = Time.time + ForgeCheckInterval;
					string why = life.ForgeTurnOver(forge, (forging ? forgeUntil - Time.time : ForgeTurnMax));
					if (why != null)
					{
						EndForgeTurn(why);
						return(true);
					}
				}
				if (!forging)
				{
					// The walk isn't GoToStation's, which would have the forge left alone by those with real work there after a
					// failed one
					if (!life.AtStation(forge))
					{
						StandLook look = life.FindStand(forge.m_nview, forge.gameObject, StandKind.Station, forge.transform.position, ArriveReach);
						if (look != null && (!life.Go(dt, look.Spot, ArriveReach, false) || (!life.moveFailed && life.StepOnTo(forge.gameObject, look.Spot))))
						{
							return(false);
						}
						life.moveFailed = false;
						if (look == null || !life.AtStation(forge))
						{
							EndForgeTurn("no way to the forge");
							life.nextForgeTurn = Time.time + ForgeMissWait;
							return(true);
						}
					}
					forging = true;
					forgeUntil = Time.time + Random.Range(ForgeTurnMin, ForgeTurnMax);
					life.SetCrafting(Mathf.Max(1, forge.m_useAnimation));
					// The forge's crafting sound lasts 2 seconds, and the animation plays a hammer blow every swing until it ends
					VillageSignals.SendEffect(VillageSignals.CraftEffect, forge.m_nview.GetZDO().m_uid);
				}
				life.ai.StopMoving();
				life.Face(forge.transform.position);
				Worked();
				return(false);
			}

			/// <summary>
			/// Ends the turn at the forge when the job has had no tick for ForgeTickLapse seconds, so a Smith turning to a
			/// player or anything else that holds the job up doesn't go on hammering
			/// </summary>
			public void CheckForgeTurn()
			{
				if (ForgeTurn && forging && Time.time - forgeTickedAt > ForgeTickLapse)
				{
					EndForgeTurn("something else came first");
				}
			}

			/// <summary>
			/// Ends the turn at the forge, if there's one, stopping the work and picking when the next one comes
			/// </summary>
			/// <param name="why">Why, for the log</param>
			private void EndForgeTurn(string why)
			{
				if (!ForgeTurn)
				{
					return;
				}
				ForgeTurn = false;
				forgeOver = true;
				if (forging)
				{
					life.SetCrafting(0);
				}
				life.nextForgeTurn = Time.time + Random.Range(ForgeWaitMin, ForgeWaitMax);
				TestLog.Count("Smiths' turns at the forge for show, by why they ended", why);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Forge turn: " + TestLog.Name(life.humanoid, "F1") + (forging ? " stops working at the forge for show - " : " doesn't get to work at the forge for show - ") + why);
				}
			}

			/// <summary>
			/// Checks whether it sits on a seat near its spot
			/// </summary>
			/// <returns>True while it does</returns>
			public override bool Sitting()
			{
				return(seat != null && seat.Seated);
			}

			/// <summary>
			/// Lets go of its seat when it has one, getting up first when it sits on it
			/// </summary>
			private void LeaveSeat()
			{
				if (seat != null)
				{
					seat.Leave();
					seat = null;
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, and whether it's on the way, sitting or at the forge</returns>
			public override string Describe()
			{
				if (ForgeTurn)
				{
					return("Mind the Shop" + (forging ? ", working at the forge for show" : ", on the way to the forge"));
				}
				return("Mind the " + called + (there ? (Sitting() ? ", sitting" : "") : ", on the way"));
			}

			/// <summary>
			/// Walks to its spot, then stands there, turning to look somewhere else every few seconds - or walks to the seat
			/// near it and sits there, standing at the spot instead when it finds no way to the seat or someone takes it first
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood or sat there long enough, when its seat is broken, or when it finds no way to
			/// its spot, or once a Smith's turn at the forge is over</returns>
			public override bool Tick(float dt)
			{
				if (forgeOver)
				{
					return(true);
				}
				if (ForgeTurn)
				{
					return(TickForge(dt));
				}
				if (!there)
				{
					if (seat != null && !seat.Keep())
					{
						LeaveSeat();
					}
					Vector3 target = ((seat != null) ? seat.WalkTo : spot);
					if (!life.Go(dt, target, ((seat != null) ? seat.Reach : 0.75f), false))
					{
						return(false);
					}
					if (life.moveFailed && seat != null)
					{
						life.moveFailed = false;
						seat.NoteMissed();
						LeaveSeat();
						return(false);
					}
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.LogShopMiss(shop, spot, true);
						// A spot it couldn't get to is let go, so the next time it minds the shop it picks another
						life.shopSpotIn = Vector3.zero;
						if (!float.IsNaN(facing))
						{
							life.idleMissed = spot;
							life.idleMissedAt = Time.time;
						}
						return(true);
					}
					there = true;
					life.LogShopMiss(shop, target, false);
					until = Time.time + Random.Range(MindShopTimeMin, MindShopTimeMax);
					if (seat != null)
					{
						seat.Sit();
						// It sits until it's due to move on from the spot, rather than getting up only to sit back down
						until = Mathf.Max(CityMarks.KeepUntil(), life.shopSpotUntil);
					}
				}
				if (StartForgeTurn())
				{
					return(false);
				}
				life.ai.StopMoving();
				// Standing at its spot is the job's work, so a Tavernkeeper minding its tavern job after job isn't taken for
				// being stuck
				Worked();
				if (seat != null)
				{
					// A seat faces the way it was built
					return(!seat.Keep() || Time.time >= until);
				}
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(3f, 6f);
					life.ai.LookTowards(MindShopLook(facing, Random.Range(-1f, 1f), Random.insideUnitCircle));
				}
				return(Time.time >= until);
			}
		}
	}
}
