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
		/// Finds a city viking's place through a raid on its city - for an NPC Elsa, up on the walls to cast at it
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
					return(new CityRaidJob(this, new Vector3(anchor.x + outside.x, level, anchor.z + outside.y), false));
				}
			}
			if (caster || !CityHoldsGate())
			{
				Vector2 point = CityRaid.WallPoint(plan.Walls.Line, toward, CityRaid.Shift(hash, CityRaid.WallSpread));
				if (CityWallTops.Find(new Vector3(anchor.x + point.x, level, anchor.z + point.y), level, ai.m_pathAgentType, out Vector3 top))
				{
					return(new CityRaidJob(this, top, true));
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
			return(new CityRaidJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), false));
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
			private float until;
			private float nextLook;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="post">Where it stands</param>
			/// <param name="onWalls">Whether that's up on the walls</param>
			public CityRaidJob(VillageLife owner, Vector3 post, bool onWalls) : base(owner)
			{
				this.post = post;
				this.onWalls = onWalls;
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
				return("Raid, " + (onWalls ? "on the walls" : "holding the gate") + " at " + post.ToString("F0") + ", " + Utils.DistanceXZ(life.transform.position, post).ToString("F1") + "m off, " + Mathf.Max(0f, until - Time.time).ToString("F0") + "s left");
			}

			/// <summary>
			/// Walks to its place, then stands there looking out
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it has stood there long enough, it can't get there, or the raid is over</returns>
			public override bool Tick(float dt)
			{
				if (!VillageRaids.On(life.village) || Time.time >= until)
				{
					return(true);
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
