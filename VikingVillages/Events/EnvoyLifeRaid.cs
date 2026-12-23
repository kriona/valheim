using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy through a raid (see CITIES.md's Raids and Dvergr Envoy) - in a village going after the
	/// raiders with its vikings, and in a city taking a place as the city's own do, up on the walls, holding the gate for
	/// a support mage, or against fliers clustered together in the plaza
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// The least and most it keeps a place through a raid before picking again as the raid moves, in seconds
		/// </summary>
		private const float RaidPostMin = 20f;
		private const float RaidPostMax = 40f;

		/// <summary>
		/// How long it holds the gate when no place up on the walls was found while the navmesh there hasn't caught up
		/// with them, before picking again (see CityWallTops.JudgeMissAt), in seconds
		/// </summary>
		private const float RaidPostRetry = 5f;

		/// <summary>
		/// How near its place it has to be, and how far from the plaza's fire the envoy clusters against fliers, in
		/// meters, and how far either way of straight out it looks about, in degrees
		/// </summary>
		private const float RaidPostReach = 1.5f;
		private const float RaidPlazaRadius = 4f;
		private const float RaidLookSpread = 60f;

		/// <summary>
		/// How near its spot up on the walls it walks, and how near it counts as there, in meters - nearer than its other
		/// places, so it doesn't stop on the walkway's inner side, where the others pass (see CityWallSpots)
		/// </summary>
		private const float RaidWallReach = 0.6f;
		private const float RaidWallKeep = 0.75f;

		/// <summary>
		/// The support mage's prefab, which holds the gate rather than going up on the walls
		/// </summary>
		private const string SupportMagePrefab = "DvergerMageSupport";

		/// <summary>
		/// Its place through a raid, whether it's up on the walls, what it is for the log, and until when it keeps it
		/// </summary>
		private Vector3 raidPost;
		private bool raidOnWalls;
		private string raidPlace = "";
		private float raidPostUntil;
		private float nextRaidLook;

		/// <summary>
		/// When its first look for a place up on the walls found none with the navmesh there built, in Time.time seconds,
		/// or -1 when its last look found one (see CityWallTops.JudgeMissAt)
		/// </summary>
		private float raidWallMissAt = -1f;

		/// <summary>
		/// How often it looks for a raider to go after through a raid on a village, in seconds, and how far past the
		/// village's edge it goes after one, in meters - as far as the village's vikings answer a call for help through a
		/// raid
		/// </summary>
		private const float RaidHuntInterval = 2f;
		private const float RaidHuntReach = 20f;

		/// <summary>
		/// When it next looks for a raider to go after, in Time.time seconds
		/// </summary>
		private float nextRaidHunt;

		/// <summary>
		/// Sends it after the raider nearest it through a raid on a village it has come to the middle of, when it has
		/// nothing to fight - any enemy of its anywhere in the village or within RaidHuntReach past its edge - so it helps
		/// the village's vikings fight the raid rather than waiting at its spot for the raid to come to it. Through a raid
		/// on a city it keeps its place instead (see PickRaidPost)
		/// </summary>
		/// <returns>True when it went after one</returns>
		private bool HuntRaid()
		{
			if (village == null || village.IsCity() || Time.time < nextRaidHunt || !VillageRaids.On(village))
			{
				return(false);
			}
			nextRaidHunt = Time.time + RaidHuntInterval;
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character enemy in village.FindEnemies(RaidHuntReach))
			{
				if (enemy == null || enemy == character || enemy.IsDead() || enemy.IsPlayer() || !BaseAI.IsEnemy(character, enemy))
				{
					continue;
				}
				float distance = Vector3.Distance(enemy.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = enemy;
					nearestDistance = distance;
				}
			}
			if (nearest == null)
			{
				return(false);
			}
			ai.m_targetCreature = nearest;
			ai.m_lastKnownTargetPos = nearest.transform.position;
			ai.m_beenAtLastPos = false;
			ai.m_targetStatic = null;
			ai.SetAlerted(true);
			Plugin.Log.LogInfo(LogName() + " goes after " + TestLog.Name(nearest) + " in the raid on " + VillageNames.Get(village) + ", " + nearestDistance.ToString("F0") + "m away");
			return(true);
		}

		/// <summary>
		/// Sends it back to its spot through a raid while it has no raider to go after, to stand there only a short while
		/// at a time, so it's soon off once the raid is over when it's time to leave
		/// </summary>
		private void KeepSpotInRaid()
		{
			until = -1f;
			spotFor = Random.Range(IdleTimeMin, IdleTimeMax);
			SetDoing(Doing.Spot);
		}

		/// <summary>
		/// Finds the envoy a character is one of, on this client
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>Its life, or null when it isn't one of an envoy this client has</returns>
		public static EnvoyLife Of(Character character)
		{
			foreach (EnvoyLife life in All)
			{
				if (life != null && life.character == character)
				{
					return(life);
				}
			}
			return(null);
		}

		/// <summary>
		/// Picks its place through a raid on its city (see CityRaid.PlaceOfEnvoy) - clustered with the rest of the envoy
		/// against fliers, on a ring RaidPlazaRadius around the plaza's fire, each at its own place on it by its place in
		/// the envoy, holding the gate nearest the raid for a support mage, and up on the walls on the raid's side for the
		/// rest, each at a spot no other has (see CityWallSpots.TakePost), or holding the gate with no way up found - only
		/// for RaidPostRetry while the navmesh there hasn't caught up with the walls (see CityWallTops.JudgeMissAt)
		/// </summary>
		/// <returns>False when the city's plan or the raid can't be found</returns>
		private bool PickRaidPost()
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || !VillageRaids.Where(village, out Vector3 raid))
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 toward = new Vector2(raid.x - anchor.x, raid.z - anchor.z);
			int hash = nview.GetZDO().m_uid.GetHashCode();
			bool support = (Utils.GetPrefabName(gameObject) == SupportMagePrefab);
			CityRaid.EnvoyPlace place = CityRaid.PlaceOfEnvoy(support, VillageRaids.WithFliers(village));
			raidPostUntil = Time.time + Random.Range(RaidPostMin, RaidPostMax);
			raidOnWalls = false;
			if (place != CityRaid.EnvoyPlace.Walls)
			{
				CityWallSpots.LetGo(nview);
			}
			if (place == CityRaid.EnvoyPlace.Plaza)
			{
				Fireplace fire = village.Fire();
				Vector3 center = ((fire != null) ? fire.transform.position : new Vector3(anchor.x, level, anchor.z));
				ZDO zdo = nview.GetZDO();
				raidPost = Envoy.RingSpot(center, zdo.GetVec3(Envoy.FromKey, transform.position), zdo.GetInt(Envoy.IndexKey, 0), Envoy.CityRoles(Envoy.Vikings).Count, RaidPlazaRadius);
				raidPost.y = level;
				raidPlace = "clustered in the plaza against fliers";
				return(true);
			}
			if (place == CityRaid.EnvoyPlace.Walls)
			{
				bool free = CityWallSpots.TakePost(nview, plan, anchor, level, toward, out Vector3 point);
				if (free && CityWallTops.Find(point, level, ai.m_pathAgentType, out Vector3 top))
				{
					raidWallMissAt = -1f;
					raidPost = top;
					raidOnWalls = true;
					raidPlace = "on the walls";
					return(true);
				}
				TestLog.Count("City", "Raid envoy kept at the gate" + (free ? ", no way up found" : ", every spot on the walls taken"));
				if (free)
				{
					CityWallTops.Miss miss = CityWallTops.JudgeMissAt(new Vector3(point.x, level + CityWallTops.WalkwayRise, point.z), ai.m_pathAgentType, ref raidWallMissAt);
					TestLog.Count("Raid wall places not found, by why", CityWallTops.MissName(miss));
					if (miss != CityWallTops.Miss.Stands)
					{
						raidPostUntil = Time.time + RaidPostRetry;
					}
					// Holding the gate, it leaves the spot to another
					CityWallSpots.LetGo(nview);
				}
			}
			int gate = CityRaid.NearestGate(plan.Walls.Gates, toward);
			if (gate < 0)
			{
				return(false);
			}
			Vector2 spot = CityRaid.GatePoint(plan.Walls.Line, plan.Walls.Gates[gate], CityRaid.Shift(hash, CityRaid.GateSpread));
			raidPost = new Vector3(anchor.x + spot.x, level, anchor.z + spot.y);
			raidPlace = "holding the gate";
			return(true);
		}

		/// <summary>
		/// Walks to its place through a raid, then stands there looking out away from the city's middle, until the raid
		/// is over or it's time to pick its place again - fighting whatever comes near, as the game's AI does
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunRaid(float dt)
		{
			bool on = VillageRaids.On(village);
			if (!on || Time.time >= raidPostUntil)
			{
				if (!on)
				{
					CityWallSpots.LetGo(nview);
				}
				SetDoing(Doing.Choose);
				return;
			}
			bool there = (Utils.DistanceXZ(transform.position, raidPost) <= (raidOnWalls ? RaidWallKeep : RaidPostReach) && Mathf.Abs(transform.position.y - raidPost.y) <= 2f);
			if (!there && !walkFailed)
			{
				if (Walk(dt, raidPost, (raidOnWalls ? RaidWallReach : RaidPostReach)) && walkFailed)
				{
					Plugin.Log.LogInfo(LogName() + " can't get to its place " + raidPlace + " in " + VillageNames.Get(village) + "'s raid");
				}
				return;
			}
			ai.StopMoving();
			if (Time.time < nextRaidLook)
			{
				return;
			}
			nextRaidLook = Time.time + Random.Range(2f, 4f);
			Vector3 outward = transform.position - village.Middle;
			outward.y = 0f;
			if (outward.sqrMagnitude > 0.01f)
			{
				ai.LookTowards(Quaternion.Euler(0f, Random.Range(-RaidLookSpread, RaidLookSpread), 0f) * outward.normalized);
			}
		}
	}
}
