using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC viking keeping its place through a raid (see CityRaid) - holding the gate nearest the raid, or up on
	/// the walls on the raid's side shooting down at it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far past the city's edge an NPC Elsa up on the walls looks for an enemy to cast Icebolt at, in meters
		/// </summary>
		private const float WallCastReach = 50f;

		/// <summary>
		/// How far out past a house's reach toward the city's middle one guarding it from fliers stands, in meters
		/// </summary>
		private const float HouseGuardGap = 2f;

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
		/// Checks whether the viking stands up on its city's walls, towers or gates while a point is outside them - so it
		/// keeps to them and shoots, rather than coming down
		/// </summary>
		/// <param name="outside">The point, like where its enemy stands</param>
		/// <returns>True when it does</returns>
		private bool OnCityWalls(Vector3 outside)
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
			Vector2 there = new Vector2(outside.x - anchor.x, outside.z - anchor.z);
			return(CityRaid.OnWalls(plan.Walls.Line, plan.MoatFrom, WallsDepth, here, transform.position.y - level) && !plan.Walls.Line.Contains(there));
		}

		/// <summary>
		/// Finds an Adventurer's place when an enemy comes near its city outside a raid - with the gate guards at the gate
		/// nearest it
		/// </summary>
		/// <returns>The job, or null for any other viking, or with no enemy near</returns>
		private Job CityDefendJob()
		{
			if (village == null || !village.IsCity() || Peaceful() || VillageRaids.On(village) || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Adventurer)
			{
				return(null);
			}
			Character enemy = NearestEnemy(CityAttackReach);
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (enemy == null || plan == null)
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
			Plugin.Log.LogInfo("City: " + LogName() + " joins the gate guards against " + TestLog.Name(enemy) + ", " + village.DistanceOutside(enemy.transform.position).ToString("F0") + "m past the city's edge, " + ((enemyAI != null && enemyAI.IsAlerted()) ? "alerted" : "not alerted") + ", " + ((target != null) ? "its target " + TestLog.Name(target) : "no target"));
			return(new CityRaidJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), false, "with the gate guards against " + enemy.GetHoverName(), false));
		}

		/// <summary>
		/// Picks what a city's NPC viking does through a raid on its city - running inside the walls from the farms,
		/// hiding in the nearest house against fliers or once an enemy is inside the walls, and otherwise carrying on
		/// with its work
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
			if (!VillageRaids.WithFliers(village) && !EnemyInsideWalls(plan, anchor))
			{
				return(null);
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
			// Half of them, by their ZDOs, hide upstairs when the house has an upper floor, so they're spread out
			if ((nview.GetZDO().m_uid.GetHashCode() & 1) == 1 && UpstairsSpot(nearest, out Vector3 upstairs))
			{
				return(new CityRaidJob(this, upstairs, false, "hiding upstairs in a house"));
			}
			return(new CityRaidJob(this, FloorSpot(nearest), false, "hiding in a house"));
		}

		/// <summary>
		/// Checks whether an enemy of the viking is inside its city's walls
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <returns>True when one is</returns>
		private bool EnemyInsideWalls(CityPlan plan, Vector3 anchor)
		{
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other == null || other.IsDead() || !BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				Vector3 at = other.transform.position;
				if (plan.Walls.Line.Contains(new Vector2(at.x - anchor.x, at.z - anchor.z)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds a city viking's or guest's place through a raid on its city - for an NPC Elsa, up on the walls to cast at
		/// it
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
			// Against fliers, the Adventurers, the city's guests and an NPC Elsa stay inside to guard the houses the NPC
			// vikings hide in
			if ((caster || IsTraveler() || CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Adventurer) && village.Houses.Count > 0 && VillageRaids.WithFliers(village))
			{
				VillagePaths.House house = village.Houses[(int)((uint)hash % (uint)village.Houses.Count)];
				Vector3 toMiddle = village.Middle - house.Center;
				toMiddle.y = 0f;
				Vector3 guard = house.Center + ((toMiddle.sqrMagnitude > 0.01f) ? toMiddle.normalized : Vector3.forward) * (house.HalfSize + HouseGuardGap);
				guard.y = level;
				return(new CityRaidJob(this, guard, false, "guarding a house from fliers"));
			}
			if (caster || !CityHoldsGate())
			{
				Vector2 point = CityRaid.WallPoint(plan.Walls.Line, toward, CityRaid.Shift(hash, CityRaid.WallSpread));
				if (CityWallTops.Find(new Vector3(anchor.x + point.x, level, anchor.z + point.y), level, ai.m_pathAgentType, out Vector3 top))
				{
					return(new CityRaidJob(this, top, true, "on the walls"));
				}
				TestLog.Count("City", (caster ? "Raid caster kept sheltering" : "Raid archer kept at the gate") + ", no way up found");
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
			return(new CityRaidJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), false, "holding the gate"));
		}

		/// <summary>
		/// Finds arrows for a city's viking that has run out of them in a raid - the best it can take from a chest, the
		/// barracks' included, then practice arrows (see FindArrowChest), or else a batch to craft (see FindArrowWork) -
		/// noting on its ZDO that it carries a bow, and whether it found none, for its city's gates (see CityRaid)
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
			}
			NoteRaidArrows(ammoType != null, empty && fill == null);
			return(fill);
		}

		/// <summary>
		/// Notes on the viking's ZDO whether it carries a bow, and whether it has run out of arrows with none to take or
		/// craft, writing only what changed
		/// </summary>
		/// <param name="bow">Whether it carries a bow</param>
		/// <param name="none">Whether it's out of arrows with none to be had</param>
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
		/// its weapon drawn looking out away from the city's middle, picking its place again every GuardTimeMin to
		/// GuardTimeMax, as the raid moves, until the raid is over
		/// </summary>
		private class CityRaidJob : Job
		{
			private readonly Vector3 post;
			private readonly bool onWalls;
			private readonly string place;
			private readonly bool raid;
			private float nextEnemyCheck;
			private float until;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="post">Where it stands</param>
			/// <param name="onWalls">Whether that's up on the walls</param>
			/// <param name="place">What its place is, for the debug hover text</param>
			/// <param name="raid">True through a raid, which it lasts until, false against an enemy near the city outside
			/// one, which it lasts until no enemy is within CityAttackReach</param>
			public CityRaidJob(VillageLife owner, Vector3 post, bool onWalls, string place, bool raid = true) : base(owner)
			{
				this.raid = raid;
				this.post = post;
				this.onWalls = onWalls;
				this.place = place;
			}

			/// <summary>
			/// Picks how long it keeps the place before picking again
			/// </summary>
			public override void Begin()
			{
				until = Time.time + Random.Range(GuardTimeMin, GuardTimeMax);
			}

			/// <summary>
			/// Describes the job for the debug hover text - where it stands, how far off it is and how long it stays
			/// </summary>
			/// <returns>The description</returns>
			public override string Describe()
			{
				return((raid ? "Raid, " : "Defending, ") + place + " at " + post.ToString("F0") + ", " + Utils.DistanceXZ(life.transform.position, post).ToString("F1") + "m off, " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left");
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
					if (life.NearestEnemy(CityAttackReach) == null)
					{
						return(true);
					}
				}
				// An archer up on the walls who runs out of arrows comes down for more (see CityRaidArrows)
				if (onWalls && !life.Peaceful() && life.viking != null && !life.viking.IsArcher())
				{
					return(true);
				}
				bool there = (Utils.DistanceXZ(life.transform.position, post) <= 1.5f && Mathf.Abs(life.transform.position.y - post.y) <= ClimbHeight);
				if (!there)
				{
					bool far = Utils.DistanceXZ(life.transform.position, post) > ClimbNear;
					if (life.GoUp(dt, post, 1f, far))
					{
						return(life.moveFailed);
					}
					return(false);
				}
				life.ai.StopMoving();
				// Holding its place is the job's work, so standing there job after job isn't taken for being stuck
				Worked();
				// An NPC Elsa, who picks no fights, casts Icebolt down at the nearest enemy herself
				if (life.Peaceful() && life.UpdateIceSpells(life.NearestEnemy(WallCastReach)))
				{
					return(false);
				}
				if (Time.time >= nextLook)
				{
					nextLook = Time.time + Random.Range(2f, 4f);
					Vector3 outward = life.transform.position - life.village.Middle;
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
