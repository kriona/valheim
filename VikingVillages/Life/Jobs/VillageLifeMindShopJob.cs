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
		/// Finds a city viking's shop to mind, when its schedule has it there - a Tavernkeeper's tavern all through its
		/// work, unless there's a Tankard or the Horn of Celebration to craft (see FindCityCraftWork), a shopkeeper's shop
		/// in its work time when there's no work for it (see FindWork) - the Baker, Brewer and Chef only while their city
		/// prepares for a celebration, their work time otherwise being free time (see CitySchedule.MindsShopAtWork) -
		/// only ever in the building of its own profession
		/// </summary>
		/// <returns>The job - work found in a shopkeeper's work time, or minding the shop - or null when it doesn't mind
		/// one now</returns>
		private Job FindShopWork()
		{
			CitySchedule.Activity? city = CityActivity();
			if (city != CitySchedule.Activity.Work || !Home(out VillagePaths.House house))
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			bool tavernkeeper = (profession == CityProfessions.Profession.Tavernkeeper);
			if ((!tavernkeeper && !CityProfessions.KeepsShop(profession)) || !CityHomes.IsOwnBuilding(village, house, profession))
			{
				return(null);
			}
			if (tavernkeeper)
			{
				return(FindCityCraftWork() ?? new MindShopJob(this, house, true));
			}
			if (IsNight() || !CitySchedule.MindsShopAtWork(profession, CityCelebration.Preparing(village)))
			{
				return(null);
			}
			return(FindWork() ?? new MindShopJob(this, house, false));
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
		/// marks (see FindIdleSeat) until it's time to move on from the spot
		/// </summary>
		private class MindShopJob : Job
		{
			private readonly VillagePaths.House shop;
			private readonly bool tavern;

			/// <summary>
			/// Gets whether it's a Tavernkeeper minding its tavern, rather than a shopkeeper its shop
			/// </summary>
			public bool Tavern => tavern;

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
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="shop">Its shop or tavern</param>
			/// <param name="tavern">True for a Tavernkeeper's tavern</param>
			public MindShopJob(VillageLife owner, VillagePaths.House shop, bool tavern) : base(owner)
			{
				this.shop = shop;
				this.tavern = tavern;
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
			/// Gets up and lets go of its seat
			/// </summary>
			public override void End()
			{
				LeaveSeat();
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
			/// <returns>Its name, and whether it's on the way or sitting</returns>
			public override string Describe()
			{
				return((tavern ? "Mind the Tavern" : "Mind the Shop") + (there ? (Sitting() ? ", sitting" : "") : ", on the way"));
			}

			/// <summary>
			/// Walks to its spot, then stands there, turning to look somewhere else every few seconds - or walks to the seat
			/// near it and sits there, standing at the spot instead when it finds no way to the seat or someone takes it first
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood or sat there long enough, when its seat is broken, or when it finds no way to
			/// its spot</returns>
			public override bool Tick(float dt)
			{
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
