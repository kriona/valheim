using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy through a raid, and when it fights in a city (see CITIES.md's Raids and Dvergr Envoy) - in a
	/// village going after the raiders with its vikings, and in a city taking a place as the city's own do, up on the
	/// walls, holding the gate for a support mage, or guarding a house against fliers, and in a city only joining a fight
	/// in a raid or once the city calls for more to fight
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// The least and most it keeps a place through a raid before picking again as the raid moves, in seconds
		/// </summary>
		private const float RaidPostMin = 20f;
		private const float RaidPostMax = 40f;

		/// <summary>
		/// How near its place it has to be, how far out from a house toward the city's middle it guards it, in meters,
		/// and how far either way of straight out it looks about, in degrees
		/// </summary>
		private const float RaidPostReach = 1.5f;
		private const float RaidHouseGap = 2f;
		private const float RaidLookSpread = 60f;

		/// <summary>
		/// How long after a city calls for more to fight its envoy may fight, in seconds - the call comes again as often
		/// while too few are fighting (see CityAlarm.CallInterval)
		/// </summary>
		private const float CallUpFight = CityAlarm.CallInterval;

		/// <summary>
		/// The support mage's prefab, which holds the gate rather than going up on the walls
		/// </summary>
		private const string SupportMagePrefab = "DvergerMageSupport";

		/// <summary>
		/// Its place through a raid, whether it's up on the walls, what it is for the log, and until when it keeps it
		/// </summary>
		private Vector3 raidPost;
		private string raidPlace = "";
		private float raidPostUntil;
		private float nextRaidLook;

		/// <summary>
		/// Until when it may fight in a city, after the city called for more to fight
		/// </summary>
		private float calledUpUntil;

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
		/// Notes a city's call for more to fight, when it's in that city
		/// </summary>
		/// <param name="farm">The city's farm</param>
		public void OnCallUp(Vector3 farm)
		{
			if (village == null || !village.IsCity() || Utils.DistanceXZ(village.Farm, farm) > 1f)
			{
				return;
			}
			calledUpUntil = Time.time + CallUpFight;
			Plugin.Log.LogInfo(LogName() + " answers " + VillageNames.Get(village) + "'s call for more to fight");
		}

		/// <summary>
		/// Checks whether it may fight now - always in a village, and in a city only through a raid or for a while after
		/// the city called for more to fight (see OnCallUp) - a mage keeping with the Jarl, with its escort here, only
		/// through a raid or while its escort fights (see EscortMayFight)
		/// </summary>
		/// <returns>True when it may</returns>
		public bool MayFight()
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			if (EscortMayFight(out bool fights))
			{
				return(fights);
			}
			return(Time.time < calledUpUntil || VillageRaids.On(village));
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
		/// Picks its place through a raid on its city (see CityRaid.PlaceOfEnvoy) - guarding a house of the city's,
		/// picked by its ZDO, 2 meters out from it toward the city's middle against fliers, holding the gate nearest the
		/// raid for a support mage, and up on the walls on the raid's side for the rest, or holding the gate with no way up
		/// found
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
			CityRaid.EnvoyPlace place = CityRaid.PlaceOfEnvoy(support, VillageRaids.WithFliers(village) && village.Houses.Count > 0);
			raidPostUntil = Time.time + Random.Range(RaidPostMin, RaidPostMax);
			if (place == CityRaid.EnvoyPlace.House)
			{
				VillagePaths.House house = village.Houses[(int)((uint)hash % (uint)village.Houses.Count)];
				Vector3 toMiddle = village.Middle - house.Center;
				toMiddle.y = 0f;
				raidPost = house.Center + ((toMiddle.sqrMagnitude > 0.01f) ? toMiddle.normalized : Vector3.forward) * (house.HalfSize + RaidHouseGap);
				raidPost.y = level;
				raidPlace = "guarding a house from fliers";
				return(true);
			}
			if (place == CityRaid.EnvoyPlace.Walls)
			{
				Vector2 point = CityRaid.WallPoint(plan.Walls.Line, toward, CityRaid.Shift(hash, CityRaid.WallSpread));
				if (CityWallTops.Find(new Vector3(anchor.x + point.x, level, anchor.z + point.y), level, ai.m_pathAgentType, out Vector3 top))
				{
					raidPost = top;
					raidPlace = "on the walls";
					return(true);
				}
				TestLog.Count("City", "Raid envoy kept at the gate, no way up found");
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
			if (!VillageRaids.On(village) || Time.time >= raidPostUntil)
			{
				SetDoing(Doing.Choose);
				return;
			}
			bool there = (Utils.DistanceXZ(transform.position, raidPost) <= RaidPostReach && Mathf.Abs(transform.position.y - raidPost.y) <= 2f);
			if (!there && !walkFailed)
			{
				if (Walk(dt, raidPost, RaidPostReach) && walkFailed)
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
