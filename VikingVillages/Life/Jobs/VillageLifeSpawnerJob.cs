using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Taking out a spawner of monsters near home, like a greydwarf nest or a body pile (see SpawnerJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near an archer gets to a spawner to shoot it, and how near its edge, across the ground, one without a bow
		/// gets to hit it, in meters
		/// </summary>
		private const float SpawnerShootRange = 15f;
		private const float SpawnerStrikeReach = 1.2f;

		/// <summary>
		/// How long a viking goes without hurting a spawner before it gives up on it, in seconds
		/// </summary>
		private const float SpawnerGiveUp = 20f;

		/// <summary>
		/// How far from a spawner's foot the navmesh beside it is looked for, in meters
		/// </summary>
		private const float SpawnerGroundReach = 4f;

		/// <summary>
		/// Finds a spawner of monsters for a PC viking to take out - the nearest it can see within its view range, within
		/// LeashRange of its village, that it hasn't given up on lately (see HostileSpawners)
		/// </summary>
		/// <returns>The job, or null when there's none, or the viking is an NPC viking, a traveler, badly hurt or sees
		/// nothing, like asleep</returns>
		private Job FindSpawnerWork()
		{
			if (village == null || job is SpawnerJob || Peaceful() || Wounded() || Traveler.Is(humanoid) || ai.m_viewRange <= 0f)
			{
				return(null);
			}
			Vector3 eye = humanoid.m_eye.position;
			Destructible best = null;
			float bestDistance = ai.m_viewRange;
			foreach (Destructible spawner in HostileSpawners.Loaded())
			{
				Vector3 middle = HostileSpawners.Body(spawner).center;
				float distance = Vector3.Distance(middle, eye);
				if (distance > bestDistance || village.DistanceOutside(middle) > LeashRange)
				{
					continue;
				}
				if (Avoided(spawner.m_nview.GetZDO().m_uid) || !HostileSpawners.InSight(eye, spawner))
				{
					continue;
				}
				best = spawner;
				bestDistance = distance;
			}
			if (best == null)
			{
				return(null);
			}
			UpdateOuting(!village.Contains(best.transform.position));
			return(new SpawnerJob(this, best));
		}

		/// <summary>
		/// Taking out a spawner of monsters near home, alerted as for an enemy - an archer shooting it from within
		/// SpawnerShootRange where it can see it, and a viking without a bow, or out of arrows, walking up to it and
		/// hitting it with its weapon, while it fights what the spawner sends at it as it would any enemy. Once it falls,
		/// the viking picks up what it leaves (see FindKillLoot). It gives up on a spawner it can't get to, or hasn't hurt
		/// for SpawnerGiveUp seconds, leaving it alone for a while
		/// </summary>
		private class SpawnerJob : Job
		{
			private readonly Destructible spawner;
			private readonly ZDOID id;
			private readonly Bounds body;

			/// <summary>
			/// The spawner's prefab name, noted at the start since the job is still described once the spawner is gone
			/// </summary>
			private readonly string spawnerName;
			private bool bow;
			private Vector3 beside;
			private float health;
			private float hurtAt;
			private float nextSwing;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="target">The spawner</param>
			public SpawnerJob(VillageLife owner, Destructible target) : base(owner)
			{
				spawner = target;
				id = target.m_nview.GetZDO().m_uid;
				body = HostileSpawners.Body(target);
				spawnerName = Utils.GetPrefabName(target.gameObject);
				beside = target.transform.position;
			}

			/// <summary>
			/// Is alerted, draws its bow, or else its weapon, and finds the ground beside the spawner
			/// </summary>
			public override void Begin()
			{
				life.ai.SetAlerted(true);
				bow = (life.viking != null && life.viking.IsArcher());
				life.aimingBow = bow;
				if (life.viking != null)
				{
					life.viking.EquipWeapon();
				}
				health = HostileSpawners.Health(spawner);
				hurtAt = Time.time;
				if (NavmeshPoints.FindValidPoint(out Vector3 ground, spawner.transform.position, SpawnerGroundReach, Pathfinding.AgentType.Humanoid))
				{
					beside = ground;
				}
				TestLog.Count("Spawners", (bow ? "set out to shoot" : "set out to strike"));
				Log("sets out to " + (bow ? "shoot" : "strike") + " it, " + Vector3.Distance(life.transform.position, body.center).ToString("F1") + "m away");
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return("Take out " + spawnerName + " at " + Coords.Of(body.center) + (bow ? " with a bow" : ""));
			}

			/// <summary>
			/// Shoots or strikes the spawner until it falls, noting where for picking up what it drops
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the spawner is gone, or the viking gives up on it</returns>
			public override bool Tick(float dt)
			{
				if (spawner == null || spawner.m_nview == null || !spawner.m_nview.IsValid())
				{
					// An unloaded spawner keeps its ZDO, and one that fell has none
					if (ZDOMan.instance != null && ZDOMan.instance.GetZDO(id) == null)
					{
						life.killSpot = beside;
						life.killAt = Time.time;
						TestLog.Count("Spawners", "taken out");
						Log("took it out");
					}
					return(true);
				}
				if (life.Wounded())
				{
					Log("leaves it, badly hurt");
					return(true);
				}
				if (!life.ai.IsAlerted())
				{
					life.ai.SetAlerted(true);
				}
				float now = HostileSpawners.Health(spawner);
				if (now < health)
				{
					health = now;
					hurtAt = Time.time;
				}
				else if (Time.time - hurtAt > SpawnerGiveUp)
				{
					GiveUp("hadn't hurt it for " + SpawnerGiveUp.ToString("F0") + "s");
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
			/// Walks toward the spawner until it's within SpawnerShootRange and in sight, then looses an arrow at it every
			/// BirdShotInterval seconds
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it couldn't get there, which ends the job</returns>
			private bool Shoot(float dt)
			{
				Vector3 eye = life.humanoid.m_eye.position;
				if (Vector3.Distance(eye, body.center) > SpawnerShootRange || !HostileSpawners.InSight(eye, spawner))
				{
					return(Approach(dt));
				}
				life.mover = "shooting at a spawner";
				life.ai.StopMoving();
				Vector3 aim = life.BirdAim(body.center, Vector3.zero);
				life.ai.LookAt(aim);
				if (Time.time >= nextSwing && life.ReadyToShoot(aim) && life.humanoid.StartAttack(null, false))
				{
					nextSwing = Time.time + BirdShotInterval;
				}
				return(false);
			}

			/// <summary>
			/// Walks up to the spawner, then hits it with its weapon whenever its last swing is done
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it couldn't get there, which ends the job</returns>
			private bool Strike(float dt)
			{
				Vector3 position = life.transform.position;
				if (Utils.DistanceXZ(position, body.ClosestPoint(position)) > SpawnerStrikeReach * 1.5f)
				{
					return(Approach(dt));
				}
				life.mover = "striking a spawner";
				life.ai.StopMoving();
				life.ai.LookAt(body.center);
				if (Time.time >= nextSwing && !life.humanoid.InAttack() && life.humanoid.StartAttack(null, false))
				{
					nextSwing = Time.time + SwingGapMin;
				}
				return(false);
			}

			/// <summary>
			/// Runs toward the ground beside the spawner
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True when it couldn't get there, giving up on the spawner</returns>
			private bool Approach(float dt)
			{
				life.Go(dt, beside, SpawnerStrikeReach, true);
				if (life.moveFailed)
				{
					life.moveFailed = false;
					GiveUp("couldn't get to it");
					return(true);
				}
				return(false);
			}

			/// <summary>
			/// Leaves the spawner alone for a while, noted as out of reach (see Avoid)
			/// </summary>
			/// <param name="why">Why, for the log and the test log's count</param>
			private void GiveUp(string why)
			{
				TestLog.Count("Spawners", "gave up - " + why.Replace(SpawnerGiveUp.ToString("F0"), "N"));
				Log("gave up on it - " + why);
				life.Avoid(spawner.m_nview);
			}

			/// <summary>
			/// Writes what it does with the spawner to the log, in a test run or debug mode
			/// </summary>
			/// <param name="what">What it does</param>
			private void Log(string what)
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Spawner: " + TestLog.Name(life.humanoid, "F1") + " " + what + " - the " + spawnerName + " at " + Coords.Of(body.center, "F1"));
				}
			}

			/// <summary>
			/// Checks whether the spawner lies outside the village
			/// </summary>
			/// <returns>True when it does</returns>
			public override bool Outing()
			{
				return(!life.village.Contains(body.center));
			}

			/// <summary>
			/// Lowers its bow
			/// </summary>
			public override void End()
			{
				life.aimingBow = false;
			}
		}
	}
}
