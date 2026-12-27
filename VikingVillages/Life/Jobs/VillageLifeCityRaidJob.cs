using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC viking keeping its place through a raid (see CityRaid) - holding the gate nearest the raid, or up on
	/// the walls on the raid's side shooting down at it, or against fliers guarding the barracks its NPC vikings hide in
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far past the city's edge an NPC Elsa up on the walls looks for an enemy to cast Icebolt at, in meters
		/// </summary>
		private const float WallCastReach = 50f;

		/// <summary>
		/// How far out past a house's reach toward the city's middle one guarding it from fliers stands, in meters, and
		/// how far either way of straight toward the middle those guarding the barracks spread, in degrees
		/// </summary>
		private const float HouseGuardGap = 2f;
		private const float BarracksGuardSpread = 75f;

		/// <summary>
		/// How often one hiding in the barracks from fliers shuts its open doors, in seconds
		/// </summary>
		private const float ShutDoorsInterval = 2f;

		/// <summary>
		/// How far past its city's edge an enemy brings its Adventurers to the gate guards outside a raid, in meters
		/// </summary>
		private const float CityAttackReach = 30f;

		/// <summary>
		/// How far in from the walls' line a spot up top still counts as on the walls rather than on a building inside
		/// them, in meters
		/// </summary>
		private const float WallsDepth = 6f;

		/// <summary>
		/// The enemy an Adventurer last wrote to the log that it joins the gate guards against, so a stand against the same
		/// enemy, picked again as each one ends, is written once
		/// </summary>
		private ZDOID defendLogged;

		/// <summary>
		/// When the viking's first look for its place up on the walls through a raid found none with the navmesh there
		/// built, in Time.time seconds, or -1 when its last look found one (see CityWallTops.JudgeMissAt)
		/// </summary>
		private float raidWallMissAt = -1f;

		/// <summary>
		/// Checks whether the viking stands up on its city's walls, towers or gates while a point is outside them - so it
		/// keeps to them and shoots, rather than coming down
		/// </summary>
		/// <param name="outside">The point, like where its enemy stands</param>
		/// <returns>True when it does</returns>
		private bool OnCityWalls(Vector3 outside)
		{
			if (!UpOnCityWalls())
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(!CityBuilder.PlanOf(village.Zdo).Walls.Line.Contains(new Vector2(outside.x - anchor.x, outside.z - anchor.z)));
		}

		/// <summary>
		/// Checks whether the viking stands up on its city's walls, towers or gates
		/// </summary>
		/// <returns>True when it does</returns>
		internal bool UpOnCityWalls()
		{
			if (village == null || !village.IsCity())
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			return(CityRaid.OnWalls(plan.Walls.Line, plan.MoatFrom, WallsDepth, here, transform.position.y - level));
		}

		/// <summary>
		/// Checks whether a city viking's schedule leaves it free to join the gate guards against an enemy near the city -
		/// in its work or free time, so one due in bed, getting up or at the tavern keeps to its schedule
		/// </summary>
		/// <param name="activity">What its schedule has it doing (see CityActivity)</param>
		/// <returns>True when it does</returns>
		internal static bool DefendsCityAt(CitySchedule.Activity? activity)
		{
			return(activity == CitySchedule.Activity.Work || activity == CitySchedule.Activity.Free);
		}

		/// <summary>
		/// Finds an Adventurer's place when an enemy that's a threat (see IsThreat) comes near its city outside a raid, in
		/// its work or free time (see DefendsCityAt) - with the gate guards at the gate nearest it. Only one inside the
		/// walls counts as in the city, so one idling out on its farms is left to those clearing the way (see
		/// UpdateClearWay) rather than holding the Adventurers at the gate. Eating comes first: it
		/// eats the day's food it has of its own, and leaves the gate to go to a chest while it's wounded or its foods
		/// are running out, the way FindWork has it eat
		/// </summary>
		/// <returns>The job, or null for any other viking, with no such enemy near, or to eat</returns>
		private Job CityDefendJob()
		{
			if (village == null || !village.IsCity() || Peaceful() || VillageRaids.On(village) || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Adventurer || !DefendsCityAt(CityActivity()))
			{
				return(null);
			}
			Character enemy = NearestEnemy(CityAttackReach, true, true);
			if (enemy == null)
			{
				return(null);
			}
			EatOwnInCity();
			if (Time.time >= eatAgainAt && ((Wounded() && FindFoodChest(false) != null) || (FoodToSpare() && FindFoodChest(true) != null)))
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			int gate = CityRaid.NearestGate(plan.Walls.Gates, new Vector2(enemy.transform.position.x - anchor.x, enemy.transform.position.z - anchor.z));
			if (gate < 0)
			{
				return(null);
			}
			Vector2 spot = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[gate], CityRaid.Shift(nview.GetZDO().m_uid.GetHashCode(), CityRaid.GateSpread));
			BaseAI enemyAI = enemy.GetBaseAI();
			Character target = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			ZDOID enemyId = enemy.GetZDOID();
			if (enemyId != defendLogged)
			{
				defendLogged = enemyId;
				Plugin.Log.LogInfo("City: " + LogName() + " joins the gate guards against " + TestLog.Name(enemy) + ", " + village.DistanceOutside(enemy.transform.position).ToString("F0") + "m past the city's edge, " + ((enemyAI != null && enemyAI.IsAlerted()) ? "alerted" : "not alerted") + ", " + ((target != null) ? "its target " + TestLog.Name(target) : "no target"));
			}
			return(new CityRaidJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), false, "with the gate guards against " + enemy.GetHoverName(), false));
		}

		/// <summary>
		/// Picks what a city's NPC viking does through a raid on its city - running inside the walls from the farms,
		/// hiding in the barracks against fliers and shutting its doors, or in the nearest house once an enemy is inside
		/// the walls or with no barracks, and otherwise carrying on with its work
		/// </summary>
		/// <returns>The job, or null to carry on with its work</returns>
		private Job CityNPCRaidJob()
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(ShelterRaidJob());
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			if (!plan.Walls.Line.Contains(here))
			{
				int gate = CityRaid.NearestGate(plan.Walls.Gates, here);
				if (gate >= 0)
				{
					Vector2 inside = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[gate], CityRaid.Shift(nview.GetZDO().m_uid.GetHashCode(), CityRaid.GateSpread));
					return(new CityRaidJob(this, new Vector3(anchor.x + inside.x, level, anchor.z + inside.y), false, "running inside the walls"));
				}
			}
			bool fliers = VillageRaids.WithFliers(village);
			if (!fliers && !EnemyInsideWalls(plan, anchor))
			{
				return(null);
			}
			// Against fliers they all hide in the barracks, shutting its doors behind them
			if (fliers && CityBarracks(out VillagePaths.House barracks))
			{
				return(HideIn(barracks, "the barracks", true));
			}
			if (village.Houses.Count == 0)
			{
				return(ShelterRaidJob());
			}
			VillagePaths.House nearest = village.Houses[0];
			foreach (VillagePaths.House house in village.Houses)
			{
				if (Utils.DistanceXZ(house.Center, transform.position) < Utils.DistanceXZ(nearest.Center, transform.position))
				{
					nearest = house;
				}
			}
			return(HideIn(nearest, "a house", false));
		}

		/// <summary>
		/// Has a city's NPC viking hide in a building through a raid - half of them, by their ZDOs, upstairs when it has an
		/// upper floor, so they're spread out, and the rest on its ground floor
		/// </summary>
		/// <param name="house">The building</param>
		/// <param name="name">What it is, for the debug hover text, like "a house"</param>
		/// <param name="shut">Whether it shuts the building's outer doors once it's inside (see VikingDoors.CloseOuterDoors)</param>
		/// <returns>The job</returns>
		private Job HideIn(VillagePaths.House house, string name, bool shut)
		{
			VillagePaths.House? shutHouse = (shut ? house : (VillagePaths.House?)null);
			if ((nview.GetZDO().m_uid.GetHashCode() & 1) == 1 && UpstairsSpot(house, out Vector3 upstairs))
			{
				return(new CityRaidJob(this, upstairs, false, "hiding upstairs in " + name, true, shutHouse));
			}
			return(new CityRaidJob(this, FloorSpot(house), false, "hiding in " + name, true, shutHouse));
		}

		/// <summary>
		/// Finds the viking's city's barracks
		/// </summary>
		/// <param name="house">The barracks</param>
		/// <returns>False when the city has none built</returns>
		private bool CityBarracks(out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, CityDesigns.BarracksName))
				{
					house = place.House;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an enemy of the viking is inside its city's walls
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>True when one is</returns>
		private bool EnemyInsideWalls(CityPlan plan, Vector3 anchor)
		{
			return(EnemiesInsideWalls(plan, anchor).Count > 0);
		}

		/// <summary>
		/// Lists where the viking's enemies inside its city's walls stand
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>Where each stands seen from above, in the world</returns>
		private List<Vector2> EnemiesInsideWalls(CityPlan plan, Vector3 anchor)
		{
			List<Vector2> inside = new List<Vector2>();
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || !BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				Vector3 at = other.transform.position;
				if (plan.Walls.Line.Contains(new Vector2(at.x - anchor.x, at.z - anchor.z)))
				{
					inside.Add(new Vector2(at.x, at.z));
				}
			}
			return(inside);
		}

		/// <summary>
		/// Finds a city viking's or guest's place through a raid on its city - for an NPC Elsa, up on the walls to cast at
		/// it. Up there, each takes a spot no other has (see CityWallSpots.TakePost). An archer with no place up on the
		/// walls found holds the gate, only until it looks again after NavmeshRetry while the navmesh there hasn't caught
		/// up with the walls (see CityWallTops.JudgeMissAt)
		/// </summary>
		/// <returns>The job, or null outside a city, when its plan or the raid can't be found, or for an NPC Elsa with no
		/// way up</returns>
		private Job CityRaidPost()
		{
			if (village == null || !village.IsCity() || !VillageRaids.Where(village, out Vector3 raid))
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 toward = new Vector2(raid.x - anchor.x, raid.z - anchor.z);
			int hash = nview.GetZDO().m_uid.GetHashCode();
			bool caster = Peaceful();
			// Once every archer has run out of arrows, the gates open and those who fight go out to the raid
			if (!caster && village.Zdo.GetBool(CityRaid.SallyKey))
			{
				int sallyGate = CityRaid.NearestGate(plan.Walls.Gates, toward);
				if (sallyGate >= 0)
				{
					Vector2 outside = CityRaid.SallyPoint(plan.Walls.Line, plan.Walls.Gates[sallyGate], plan.MoatTo);
					return(new CityRaidJob(this, new Vector3(anchor.x + outside.x, level, anchor.z + outside.y), false, "going out to fight"));
				}
			}
			// Against fliers, the Adventurers, the city's guests and an NPC Elsa stay inside to guard the barracks the NPC
			// vikings hide in - or with no barracks, the houses they hide in
			if ((caster || IsTraveler() || CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Adventurer) && VillageRaids.WithFliers(village))
			{
				if (CityBarracks(out VillagePaths.House barracks))
				{
					return(new CityRaidJob(this, BarracksGuardSpot(barracks, level), false, "guarding the barracks from fliers", true, null, barracks.Center));
				}
				if (village.Houses.Count > 0)
				{
					VillagePaths.House house = village.Houses[(int)((uint)hash % (uint)village.Houses.Count)];
					Vector3 toMiddle = village.Middle - house.Center;
					toMiddle.y = 0f;
					Vector3 guard = house.Center + ((toMiddle.sqrMagnitude > 0.01f) ? toMiddle.normalized : Vector3.forward) * (house.HalfSize + HouseGuardGap);
					guard.y = level;
					return(new CityRaidJob(this, guard, false, "guarding a house from fliers"));
				}
			}
			// With no place up on the walls found while the navmesh there hasn't caught up with them, the gate is held only
			// until it looks again
			float keepFor = -1f;
			if (caster || !CityHoldsGate())
			{
				bool free = CityWallSpots.TakePost(nview, plan, anchor, level, toward, out Vector3 point);
				if (free && StandAt(point, level, out Vector3 top))
				{
					raidWallMissAt = -1f;
					return(new CityRaidJob(this, top, true, "on the walls"));
				}
				TestLog.Count("City", (caster ? "Raid caster kept sheltering" : "Raid archer kept at the gate") + (free ? ", no way up found" : ", every spot on the walls taken"));
				if (free)
				{
					CityWallTops.Miss miss = CityWallTops.JudgeMissAt(new Vector3(point.x, level + CityWallTops.WalkwayRise, point.z), ai.m_pathAgentType, ref raidWallMissAt);
					TestLog.Count("Raid wall places not found, by why", CityWallTops.MissName(miss));
					if (miss != CityWallTops.Miss.Stands)
					{
						keepFor = NavmeshRetry;
					}
				}
			}
			// An NPC Elsa with no way up shelters rather than holding the gate
			if (caster)
			{
				return(null);
			}
			int gate = CityRaid.NearestGate(plan.Walls.Gates, toward);
			if (gate < 0)
			{
				return(null);
			}
			Vector2 spot = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[gate], CityRaid.Shift(hash, CityRaid.GateSpread));
			return(new CityRaidJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), false, "holding the gate", keepFor: keepFor));
		}

		/// <summary>
		/// Picks a spot guarding the barracks from fliers - HouseGuardGap out past its reach, on the side facing the
		/// city's middle, up to BarracksGuardSpread either way of straight toward it, picked at random each time so the
		/// guards spread around it, on the navmesh when there's some near
		/// </summary>
		/// <param name="barracks">The barracks</param>
		/// <param name="level">The city's ground level</param>
		/// <returns>The spot</returns>
		private Vector3 BarracksGuardSpot(VillagePaths.House barracks, float level)
		{
			Vector3 toMiddle = village.Middle - barracks.Center;
			toMiddle.y = 0f;
			Vector3 facing = ((toMiddle.sqrMagnitude > 0.01f) ? toMiddle.normalized : Vector3.forward);
			Vector3 way = Quaternion.Euler(0f, Random.Range(-BarracksGuardSpread, BarracksGuardSpread), 0f) * facing;
			Vector3 spot = barracks.Center + way * (barracks.HalfSize + HouseGuardGap);
			spot.y = level;
			if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, spot, 2f, ai.m_pathAgentType))
			{
				spot = valid;
			}
			return(spot);
		}

		/// <summary>
		/// Finds arrows for a city's viking that has run out of them in a raid - from a chest, the barracks' first (see
		/// FindArrowChest), or else a batch to craft (see FindArrowWork) - giving up its spot on the walls to another while
		/// it's away, and noting on its ZDO that it carries a bow, and whether it found none, for its city's gates (see
		/// CityRaid)
		/// </summary>
		/// <returns>The job, or null when it isn't out of arrows or there are none to take or craft</returns>
		private Job CityRaidArrows()
		{
			if (village == null || !village.IsCity() || Peaceful() || viking == null)
			{
				return(null);
			}
			string ammoType = BowAmmo();
			bool empty = (ammoType != null && !viking.IsArcher());
			Job fill = null;
			if (empty)
			{
				Container quiver = FindArrowChest();
				fill = ((quiver != null) ? new AmmoJob(this, quiver) : FindArrowWork());
				if (fill == null)
				{
					TestLog.Count("City", "Raid archer out of arrows with none to take or craft");
				}
				CityWallSpots.LetGo(nview);
			}
			// A mage shoots without arrows, for as long as its staff isn't broken
			bool mage = viking.IsMage();
			NoteRaidArrows(ammoType != null || mage, (empty && fill == null) || (mage && !viking.IsArcher()));
			return(fill);
		}

		/// <summary>
		/// Notes on the viking's ZDO whether it carries a bow or a mage's staff, and whether it has run out of arrows with
		/// none to take or craft or its staff is broken, writing only what changed
		/// </summary>
		/// <param name="bow">Whether it carries a bow or a mage's staff</param>
		/// <param name="none">Whether it's out of arrows with none to be had, or its staff is broken</param>
		private void NoteRaidArrows(bool bow, bool none)
		{
			ZDO zdo = nview.GetZDO();
			if (zdo == null || !nview.IsOwner())
			{
				return;
			}
			if (zdo.GetBool(CityRaid.BowKey) != bow)
			{
				zdo.Set(CityRaid.BowKey, bow);
			}
			if (zdo.GetBool(CityRaid.NoArrowsKey) != none)
			{
				zdo.Set(CityRaid.NoArrowsKey, none);
			}
		}

		/// <summary>
		/// Checks whether the viking holds the gate through a raid rather than going up on the walls - it has nothing to
		/// shoot with, it's one of the Watch whose role today is at a gate, or it's one of the first GateAdventurers of
		/// its city's Adventurers this client has, by their ZDOs
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CityHoldsGate()
		{
			if (viking == null || !viking.IsArcher())
			{
				return(true);
			}
			ZDO zdo = nview.GetZDO();
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (profession == CityProfessions.Profession.Watch)
			{
				return(CityWatch.RoleOf(village, zdo, out CityWatch.Role role) && role.Kind == CityWatch.Kind.Gate);
			}
			if (profession != CityProfessions.Profession.Adventurer)
			{
				return(false);
			}
			List<ZDOID> adventurers = new List<ZDOID>();
			foreach (VillageLife other in All)
			{
				ZDO theirs = ((other.nview != null && other.nview.IsValid()) ? other.nview.GetZDO() : null);
				if (other.village == village && theirs != null && CityProfessions.Of(theirs) == CityProfessions.Profession.Adventurer)
				{
					adventurers.Add(theirs.m_uid);
				}
			}
			adventurers.Sort((ZDOID a, ZDOID b) => ((a.UserID != b.UserID) ? a.UserID.CompareTo(b.UserID) : a.ID.CompareTo(b.ID)));
			int rank = adventurers.IndexOf(zdo.m_uid);
			return(rank >= 0 && rank < CityRaid.GateAdventurers);
		}

		/// <summary>
		/// Keeping a place through a raid on a city - walking there, up onto the walls for an archer, and standing with
		/// its weapon drawn looking out away from the city's middle, or from the building it guards, picking its place
		/// again every GuardTimeMin to GuardTimeMax, or as long as it was given, as the raid moves, until the raid is over
		/// - and for an NPC viking
		/// hiding in the barracks, shutting its open doors every ShutDoorsInterval once it's there
		/// </summary>
		private class CityRaidJob : Job
		{
			private readonly Vector3 post;
			private readonly bool onWalls;
			private readonly string place;
			private readonly bool raid;
			private readonly VillagePaths.House? shut;
			private readonly Vector3? lookFrom;
			private readonly float keep;
			private float nextEnemyCheck;
			private float until;
			private float nextLook;
			private float nextShut;

			/// <summary>
			/// Gets whether its place is up on the walls
			/// </summary>
			public bool OnWalls => onWalls;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="post">Where it stands</param>
			/// <param name="onWalls">Whether that's up on the walls</param>
			/// <param name="place">What its place is, for the debug hover text</param>
			/// <param name="raid">True through a raid, which it lasts until, false against an enemy near the city outside
			/// one, which it lasts until no enemy that's a threat (see IsThreat) is within CityAttackReach</param>
			/// <param name="shutHouse">The building whose open outer doors it shuts once it's there, or null</param>
			/// <param name="lookOutFrom">Where it looks out away from, or null for the city's middle</param>
			/// <param name="keepFor">How long it keeps the place before picking again, in seconds, or 0 or less for
			/// GuardTimeMin to GuardTimeMax</param>
			public CityRaidJob(VillageLife owner, Vector3 post, bool onWalls, string place, bool raid = true, VillagePaths.House? shutHouse = null, Vector3? lookOutFrom = null, float keepFor = -1f) : base(owner)
			{
				this.raid = raid;
				this.post = post;
				this.onWalls = onWalls;
				this.place = place;
				shut = shutHouse;
				lookFrom = lookOutFrom;
				keep = keepFor;
			}

			/// <summary>
			/// Picks how long it keeps the place before picking again
			/// </summary>
			public override void Begin()
			{
				until = Time.time + ((keep > 0f) ? keep : Random.Range(GuardTimeMin, GuardTimeMax));
			}

			/// <summary>
			/// Describes the job for the debug hover text - where it stands, how far off it is and how long it stays
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				return((raid ? "Raid, " : "Defending, ") + place + " at " + Coords.Of(post) + ", " + Utils.DistanceXZ(life.transform.position, post).ToString("F1") + "m off, " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left");
			}

			/// <summary>
			/// Walks to its place, then stands there looking out
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there long enough, it can't get there, or the raid is over or the enemy gone</returns>
			public override bool Tick(float dt)
			{
				if ((raid && !VillageRaids.On(life.village)) || Time.time >= until)
				{
					return(true);
				}
				if (!raid && Time.time >= nextEnemyCheck)
				{
					nextEnemyCheck = Time.time + 2f;
					if (life.NearestEnemy(CityAttackReach, true, true) == null)
					{
						return(true);
					}
				}
				// An archer up on the walls who runs out of arrows comes down for more (see CityRaidArrows)
				if (onWalls && !life.Peaceful() && life.viking != null && !life.viking.IsArcher())
				{
					return(true);
				}
				bool there = (onWalls ? life.AtWallSpot(post) : (Utils.DistanceXZ(life.transform.position, post) <= 1.5f && Mathf.Abs(life.transform.position.y - post.y) <= ClimbHeight));
				if (!there)
				{
					bool far = Utils.DistanceXZ(life.transform.position, post) > ClimbNear;
					if (onWalls ? life.GoToWallSpot(dt, post, far) : life.GoUp(dt, post, 1f, far))
					{
						return(life.moveFailed);
					}
					return(false);
				}
				life.ai.StopMoving();
				// Holding its place is the job's work, so standing there job after job isn't taken for being stuck
				Worked();
				// Hiding in the barracks, it shuts any door left open, by a player or one going out to fight
				if (shut.HasValue && Time.time >= nextShut)
				{
					nextShut = Time.time + ShutDoorsInterval;
					int closed = VikingDoors.CloseOuterDoors(shut.Value);
					if (closed > 0)
					{
						Plugin.Log.LogInfo("City: " + life.LogName() + " shuts " + closed + " of the barracks' doors against the fliers");
					}
				}
				// An NPC Elsa, who picks no fights, casts Icebolt down at the nearest enemy herself
				if (life.Peaceful() && life.UpdateIceSpells(life.NearestEnemy(WallCastReach)))
				{
					return(false);
				}
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(2f, 4f);
					Vector3 outward = life.transform.position - (lookFrom ?? life.village.Middle);
					outward.y = 0f;
					if (outward.sqrMagnitude > 0.01f)
					{
						life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(-GuardLookSpread, GuardLookSpread), 0f) * outward.normalized);
					}
				}
				return(false);
			}
		}
	}
}
