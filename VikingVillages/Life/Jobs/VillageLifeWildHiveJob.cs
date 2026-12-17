using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Taking out a wild beehive near home (see WildHiveJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far a PC viking sees a wild beehive from, in meters, how near an archer gets to shoot it, and how near
		/// one without a bow gets to it, along the ground, to hit it
		/// </summary>
		private const float WildHiveSight = 20f;
		private const float WildHiveShootRange = 15f;
		private const float WildHiveStrikeReach = 1.2f;

		/// <summary>
		/// How long a viking goes without hurting a wild beehive before it gives up on it, in seconds
		/// </summary>
		private const float WildHiveGiveUp = 20f;

		/// <summary>
		/// How far from a wild beehive's middle the navmesh under it is looked for, in meters
		/// </summary>
		private const float WildHiveGroundReach = 4f;

		/// <summary>
		/// Finds a wild beehive for a PC viking to take out - the nearest within WildHiveSight it can see, within
		/// LeashRange of its village, that no other viking is after and it hasn't given up on lately
		/// </summary>
		/// <returns>The job, or null when there's none, or the viking is an NPC viking, a traveler or badly hurt</returns>
		private Job FindWildHiveWork()
		{
			if (village == null || job is WildHiveJob || Peaceful() || Wounded() || Traveler.Is(humanoid))
			{
				return(null);
			}
			Vector3 eye = humanoid.m_eye.position;
			WearNTear best = null;
			float bestDistance = WildHiveSight;
			foreach (WearNTear hive in WildHives.Loaded())
			{
				Vector3 middle = WildHives.Middle(hive);
				float distance = Vector3.Distance(middle, eye);
				if (distance > bestDistance || village.DistanceOutside(middle) > LeashRange)
				{
					continue;
				}
				ZDOID id = hive.m_nview.GetZDO().m_uid;
				if (Avoided(id) || ClaimedByOther(id) || !WildHives.InSight(eye, hive))
				{
					continue;
				}
				best = hive;
				bestDistance = distance;
			}
			if (best == null || !ClaimWork(best.m_nview.GetZDO().m_uid))
			{
				return(null);
			}
			UpdateOuting(!village.Contains(best.transform.position));
			return(new WildHiveJob(this, best));
		}

		/// <summary>
		/// Works out why the viking isn't taking out a wild beehive, going through what FindWildHiveWork and the look for
		/// work that calls it check, for the log
		/// </summary>
		/// <param name="hive">The hive</param>
		/// <returns>Why, like "it's out of its sight", or null when it would take it out</returns>
		private string WildHivePassedOver(WearNTear hive)
		{
			if (village == null)
			{
				return("it has no village");
			}
			if (Peaceful())
			{
				return("it's an NPC viking");
			}
			if (Traveler.Is(humanoid))
			{
				return("it's a traveler");
			}
			if (Wounded())
			{
				return("it's badly hurt");
			}
			if (IsNight() || IsDusk())
			{
				return("it's " + (IsNight() ? "night" : "dusk"));
			}
			Vector3 eye = humanoid.m_eye.position;
			Vector3 middle = WildHives.Middle(hive);
			if (Vector3.Distance(middle, eye) > WildHiveSight)
			{
				return("it's more than " + WildHiveSight.ToString("F0") + "m from its eye");
			}
			if (village.DistanceOutside(middle) > LeashRange)
			{
				return("it's more than " + LeashRange.ToString("F0") + "m past the village's edge");
			}
			ZDOID id = hive.m_nview.GetZDO().m_uid;
			if (Avoided(id))
			{
				return("it gave up on it lately");
			}
			if (ClaimedByOther(id))
			{
				return(TestLog.Name(workClaims[id].humanoid) + " is after it");
			}
			if (!WildHives.InSight(eye, hive))
			{
				return("it's out of its sight");
			}
			if (job != null && !(job is ForageJob) && !YieldsToLoot())
			{
				return("it doesn't drop its job for one");
			}
			return(null);
		}

		/// <summary>
		/// Taking out a wild beehive whose bees sting near home, by day - an archer shooting it from within
		/// WildHiveShootRange where it can see it, out of the bees' reach, and a viking without a bow, or out of arrows,
		/// walking under it and hitting it with its weapon. Once it falls, the viking picks up the queen bee it drops
		/// with the rest of what it leaves (see FindKillLoot), which a beehive at home is built with (see FindHiveWork).
		/// It gives up on a hive it can't get to, or hasn't hurt for WildHiveGiveUp seconds, leaving it alone for a while
		/// </summary>
		private class WildHiveJob : Job
		{
			private readonly WearNTear hive;
			private readonly ZDOID id;
			private readonly Vector3 middle;
			private bool bow;
			private Vector3 under;
			private float health;
			private float hurtAt;
			private float nextSwing;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The hive</param>
			public WildHiveJob(VillageLife owner, WearNTear target) : base(owner)
			{
				hive = target;
				id = target.m_nview.GetZDO().m_uid;
				middle = WildHives.Middle(target);
				under = target.transform.position;
			}

			/// <summary>
			/// Draws its bow, or else its weapon, and finds the ground under the hive
			/// </summary>
			public override void Begin()
			{
				bow = (life.viking != null && life.viking.IsArcher());
				life.aimingBow = bow;
				if (life.viking != null)
				{
					life.viking.EquipWeapon();
				}
				health = hive.GetHealthPercentage();
				hurtAt = Time.time;
				if (NavmeshPoints.FindValidPoint(out Vector3 ground, middle, WildHiveGroundReach, Pathfinding.AgentType.Humanoid))
				{
					under = ground;
				}
				TestLog.Count("Wild beehives", (bow ? "set out to shoot" : "set out to strike"));
				Log("sets out to " + (bow ? "shoot" : "strike") + " it, " + Vector3.Distance(life.transform.position, middle).ToString("F1") + "m away");
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Take out wild beehive at " + Coords.Of(middle) + (bow ? " with a bow" : ""));
			}

			/// <summary>
			/// Shoots or strikes the hive until it falls, noting where for picking up what it drops
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the hive is gone, or the viking gives up on it, or it's dusk</returns>
			public override bool Tick(float dt)
			{
				if (hive == null || hive.m_nview == null || !hive.m_nview.IsValid())
				{
					// An unloaded hive keeps its ZDO, and one that fell has none
					if (ZDOMan.instance != null && ZDOMan.instance.GetZDO(id) == null)
					{
						life.killSpot = under;
						life.killAt = Time.time;
						TestLog.Count("Wild beehives", "taken out");
						Log("took it out");
					}
					return(true);
				}
				if (IsNight() || IsDusk())
				{
					return(true);
				}
				// Badly hurt by the stings, it leaves the hive for now and steps out of their reach (see UpdateStings)
				if (life.Wounded())
				{
					Log("leaves it, badly hurt");
					return(true);
				}
				float now = hive.GetHealthPercentage();
				if (now < health)
				{
					health = now;
					hurtAt = Time.time;
				}
				else if (Time.time - hurtAt > WildHiveGiveUp)
				{
					GiveUp("hadn't hurt it for " + WildHiveGiveUp.ToString("F0") + "s");
					return(true);
				}
				// Out of arrows, it puts the bow away and goes in with its weapon
				if (bow && (life.viking == null || !life.viking.IsArcher()))
				{
					bow = false;
					life.aimingBow = false;
					if (life.viking != null)
					{
						life.viking.EquipWeapon();
					}
				}
				return(bow ? Shoot(dt) : Strike(dt));
			}

			/// <summary>
			/// Walks toward the hive until it's within WildHiveShootRange and in sight, then looses an arrow at it every
			/// BirdShotInterval seconds
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it couldn't get there, which ends the job</returns>
			private bool Shoot(float dt)
			{
				Vector3 eye = life.humanoid.m_eye.position;
				if (Vector3.Distance(eye, middle) > WildHiveShootRange || !WildHives.InSight(eye, hive))
				{
					return(Approach(dt, WildHiveStrikeReach));
				}
				life.mover = "shooting at a wild beehive";
				life.ai.StopMoving();
				Vector3 aim = life.BirdAim(middle, Vector3.zero);
				life.ai.LookAt(aim);
				if (Time.time >= nextSwing && life.ReadyToShoot(aim) && life.humanoid.StartAttack(null, false))
				{
					nextSwing = Time.time + BirdShotInterval;
				}
				return(false);
			}

			/// <summary>
			/// Walks under the hive, then hits it with its weapon whenever its last swing is done
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it couldn't get there, which ends the job</returns>
			private bool Strike(float dt)
			{
				if (Utils.DistanceXZ(life.transform.position, middle) > WildHiveStrikeReach * 1.5f)
				{
					return(Approach(dt, WildHiveStrikeReach));
				}
				life.mover = "striking a wild beehive";
				life.ai.StopMoving();
				life.ai.LookAt(middle);
				if (Time.time >= nextSwing && !life.humanoid.InAttack() && life.humanoid.StartAttack(null, false))
				{
					nextSwing = Time.time + SwingGapMin;
				}
				return(false);
			}

			/// <summary>
			/// Walks toward the ground under the hive
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="reach">How near it has to get</param>
			/// <returns>True when it couldn't get there, giving up on the hive</returns>
			private bool Approach(float dt, float reach)
			{
				life.Go(dt, under, reach, true);
				if (life.moveFailed)
				{
					life.moveFailed = false;
					GiveUp("couldn't get to it");
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Leaves the hive alone for a while, noted as out of reach (see Avoid)
			/// </summary>
			/// <param name="why">Why, for the log and the test log's count</param>
			private void GiveUp(string why)
			{
				TestLog.Count("Wild beehives", "gave up - " + why.Replace(WildHiveGiveUp.ToString("F0"), "N"));
				Log("gave up on it - " + why);
				life.Avoid(hive.m_nview);
			}

			/// <summary>
			/// Writes what it does with the hive to the log, in a test run or debug mode
			/// </summary>
			/// <param name="what">What it does</param>
			private void Log(string what)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Wild beehive: " + TestLog.Name(life.humanoid, "F1") + " " + what + " - the hive at " + Coords.Of(middle, "F1"));
				}
			}

			/// <summary>
			/// Checks whether the hive lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(!life.village.Contains(middle));
			}

			/// <summary>
			/// Lowers its bow and lets go of the hive
			/// </summary>
			public override void End()
			{
				life.aimingBow = false;
				life.ReleaseWork(id);
			}
		}
	}
}
