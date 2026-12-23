using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmer or Weaver waiting at a gate for it to open in the morning (see CityGateWait and GateWaitJob), and
	/// a Farmer waiting at one for an enemy near the city to go (see FindFarmGateWait)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near its spot a viking waits, how near a gate guard has to be to chat with, how long after it gets there it
		/// first looks for one and how often after that, and how long a guard who answered one viking waits before
		/// answering another, in meters and seconds
		/// </summary>
		private const float GateWaitReach = 1f;
		private const float GateChatReach = 15f;
		private const float GateChatDelayMin = 1f;
		private const float GateChatDelayMax = 4f;
		private const float GateChatRetry = 3f;
		private const float GateGuardRest = 15f;

		/// <summary>
		/// How long after the viking waiting speaks the guard answers, in seconds
		/// </summary>
		private const float GateAnswerDelay = 3f;

		/// <summary>
		/// When each gate guard last answered a viking waiting, in Time.time seconds, by its ZDO
		/// </summary>
		private static readonly Dictionary<ZDOID, float> gateGuardAnsweredAt = new Dictionary<ZDOID, float>();

		/// <summary>
		/// Finds a city Farmer's wait at a gate, or the Weaver's on a day the flax is ready to harvest (see
		/// TendsFlaxOnly), once its wake-up jobs are done and it's time to set out to reach the gate by 5:55 (see
		/// CityGateWait.LeaveHour) - a Farmer at its own gate of those with a farm outside, taking turns over them (see
		/// CityGateWait.FarmerGate), at its own place there (see CityGateWait.FarmerPlace), and the Weaver at the nearest
		/// of them
		/// </summary>
		/// <returns>The job, or null for any other viking, before it's time, or in a city with no plan</returns>
		private Job FindGateWaitWork()
		{
			if (village == null || !village.IsCity() || IsTraveler() || CityActivity() != CitySchedule.Activity.WakeUp || EnvMan.instance == null)
			{
				return(null);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (!CityGateWait.Waits(profession, true))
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
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			int farms = Mathf.Min(plan.Farms.Count, plan.Walls.Gates.Length);
			bool farmer = (profession == CityProfessions.Profession.Farmer);
			int rank = (farmer ? FarmerRank() : -1);
			int gate = (farmer ? CityGateWait.FarmerGate(rank, farms) : CityGateWait.GateFor(plan.Walls.Gates, farms, here));
			if (gate < 0)
			{
				return(null);
			}
			Vector2 at = plan.Walls.Gates[gate];
			Vector2 point = CityGateWait.Spot(at, CityWatch.Inward(plan.Walls.Line, at), (farmer ? CityGateWait.FarmerPlace(rank, farms) : nview.GetZDO().m_uid.GetHashCode()));
			Vector3 spot = new Vector3(anchor.x + point.x, level, anchor.z + point.y);
			float leave = CityGateWait.LeaveHour(Utils.DistanceXZ(transform.position, spot), humanoid.m_walkSpeed, EnvMan.instance.m_dayLengthSec);
			if (!CityGateWait.Due(EnvMan.instance.GetDayFraction() * 24f, leave))
			{
				return(null);
			}
			// Looked at only once it's time, since it looks through every crop in the fields
			bool flaxReady = (profession == CityProfessions.Profession.Weaver && FindHarvest(LookAtFields(village)) != null);
			if (!CityGateWait.Waits(profession, flaxReady))
			{
				return(null);
			}
			return(new GateWaitJob(this, spot, new Vector3(anchor.x + at.x, level, anchor.z + at.y), gate));
		}

		/// <summary>
		/// Finds the viking's place among its city's Farmers loaded here (see ProfessionRank)
		/// </summary>
		/// <returns>Its place, from 0, or -1 when it isn't among them</returns>
		private int FarmerRank()
		{
			return(ProfessionRank(CityProfessions.Profession.Farmer));
		}

		/// <summary>
		/// Finds the viking's place among its city's vikings of a profession loaded here, in the order of their ZDOs, so
		/// every client puts them in the same order
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Its place, from 0, or -1 when it isn't among them</returns>
		private int ProfessionRank(CityProfessions.Profession profession)
		{
			List<Character> others = village.Vikings().FindAll((Character other) => other != null && other.m_nview != null && other.m_nview.IsValid() && !other.IsDead() && CityProfessions.Of(other.m_nview.GetZDO()) == profession);
			others.Sort(CompareByZDO);
			return(others.IndexOf(humanoid));
		}

		/// <summary>
		/// How often a Farmer waiting at a gate for an enemy near the city to go looks whether it's safe outside, in
		/// seconds
		/// </summary>
		private const float SafeCheckInterval = 2f;

		/// <summary>
		/// Finds a city Farmer's wait inside a gate while an enemy is near its farm - inside the walls, with work left in
		/// the fields, and an enemy within CityAttackReach of its own farm, the one outside the gate it waits at in the
		/// morning (see CityGateWait.FarmerGate), or of that gate (see NearestFarmEnemy), so it goes back out only once
		/// it's safe - at that gate. Working late at night, an enemy near any of the city's farms or gates keeps it in
		/// </summary>
		/// <returns>The job, or null for any other viking, outside the walls, with no work left in the fields or no
		/// enemy near</returns>
		private Job FindFarmGateWait()
		{
			if (village == null || !village.IsCity() || IsTraveler() || CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Farmer || ((IsNight() || IsDusk()) && !workingLate))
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
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			if (!plan.Walls.Line.Contains(here))
			{
				return(null);
			}
			int farms = Mathf.Min(plan.Farms.Count, plan.Walls.Gates.Length);
			int rank = FarmerRank();
			int gate = CityGateWait.FarmerGate(rank, farms);
			if (gate < 0)
			{
				return(null);
			}
			// The enemy is looked for first, since the fields' work looks through every crop in them
			Character enemy = NearestFarmEnemy(plan, gate);
			if (enemy == null || !FarmWorkHere(out string _))
			{
				return(null);
			}
			Vector2 at = plan.Walls.Gates[gate];
			Vector2 point = CityGateWait.Spot(at, CityWatch.Inward(plan.Walls.Line, at), CityGateWait.FarmerPlace(rank, farms));
			return(new GateWaitJob(this, new Vector3(anchor.x + point.x, level, anchor.z + point.y), new Vector3(anchor.x + at.x, level, anchor.z + at.y), gate, enemy));
		}

		/// <summary>
		/// Finds the nearest enemy the viking would fight (see WouldFight) within CityAttackReach of the farm outside one
		/// of its city's gates - of its ground, the path out to it or the gate itself (see CityGateWait.NearFarm). At
		/// night, outside a raid, when the viking leaves enemies outside the walls alone and the gates all open together,
		/// it's the nearest that would hold the city back (see Village.FindHoldingEnemies) that near any gate or farm
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="gate">The gate's index, one with a farm outside</param>
		/// <returns>The enemy, or null</returns>
		private Character NearestFarmEnemy(CityPlan plan, int gate)
		{
			if (gate < 0 || gate >= plan.Farms.Count || gate >= plan.Walls.Gates.Length)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			if (CityNight())
			{
				List<Character> enemies = village.FindHoldingEnemies((Vector3 spot) => CityGateWait.NearAnyFarm(plan.Farms, plan.Walls.Gates, new Vector2(spot.x - anchor.x, spot.z - anchor.z), CityAttackReach));
				return(NearestOf(enemies.FindAll((Character enemy) => !RunByNobody(enemy)), (Vector3 spot) => true));
			}
			CityFarms.Farm farm = plan.Farms[gate];
			Vector2 at = plan.Walls.Gates[gate];
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character == null || character == humanoid)
				{
					continue;
				}
				Vector3 position = character.transform.position;
				if (!CityGateWait.NearFarm(farm, at, new Vector2(position.x - anchor.x, position.z - anchor.z), CityAttackReach) || !WouldFight(character, false))
				{
					continue;
				}
				float distance = Vector3.Distance(position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = character;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Finds a guard of a gate on watch near the viking that's free to chat - one that hasn't answered another viking
		/// waiting in the last GateGuardRest seconds
		/// </summary>
		/// <param name="gate">The gate's index</param>
		/// <returns>The guard, or null</returns>
		private Character FreeGateGuard(int gate)
		{
			foreach (Character character in Character.GetAllCharacters())
			{
				ZNetView view = character.m_nview;
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || character.IsDead() || CityProfessions.Of(zdo) != CityProfessions.Profession.Watch || Vector3.Distance(character.transform.position, transform.position) > GateChatReach)
				{
					continue;
				}
				if (!CityWatch.RoleOf(village, zdo, out CityWatch.Role role) || role.Kind != CityWatch.Kind.Gate || role.Index / 2 != gate)
				{
					continue;
				}
				if (!CitySchedule.Now(zdo, out CitySchedule.Activity activity) || activity != CitySchedule.Activity.Work)
				{
					continue;
				}
				if (gateGuardAnsweredAt.TryGetValue(zdo.m_uid, out float answered) && Time.time - answered < GateGuardRest)
				{
					continue;
				}
				return(character);
			}
			return(null);
		}

		/// <summary>
		/// Has the viking chat with a gate guard - saying a line about starting the day or the city's food stores, or the
		/// Weaver about the flax, and the guard answering in kind a moment later
		/// </summary>
		/// <param name="guard">The guard</param>
		private void ChatAtGate(Character guard)
		{
			gateGuardAnsweredAt[guard.m_nview.GetZDO().m_uid] = Time.time;
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			bool food = (CityGateWait.TalksFood(profession) && Random.value < GateWaitSpeech.FoodChance);
			if (!CityFood.LastCount(village, out CityFood.Level level, out CityFood.Count _))
			{
				level = CityFood.Level.Enough;
			}
			string guardName = VikingNames.Get(guard);
			string waiterName = VikingNames.Get(humanoid);
			bool weaver = (profession == CityProfessions.Profession.Weaver);
			VikingSpeech.Say(humanoid, GateWaitSpeech.Fill(LineMemory.ChooseFor(humanoid, GateWaitSpeech.WaiterLines(weaver, food, level)), guardName), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			Later(GateAnswerDelay, () =>
			{
				if (guard != null && !guard.IsDead())
				{
					VikingSpeech.Say(guard, GateWaitSpeech.Fill(LineMemory.ChooseFor(guard, GateWaitSpeech.GuardLines(food, level)), waiterName), VikingSpeech.TalkTime, VikingSpeech.TalkCull);
				}
			});
			Plugin.Log.LogInfo("City: " + LogName() + " chats with " + TestLog.Name(guard, "F1") + " at the gate about " + (food ? "the food stores, " + CityFood.Describe(level) : "starting the day"));
			TestLog.Count("City", (weaver ? "Weaver" : "Farmer") + " chatted with a gate guard");
		}

		/// <summary>
		/// A city's Farmer or Weaver waiting at a gate for it to open - walking to its spot inside the gate, then standing
		/// there facing out until its work starts, chatting once with a guard of the gate when one is near and free - or
		/// a Farmer waiting there for an enemy near the city to go (see FindFarmGateWait), without chatting
		/// </summary>
		private class GateWaitJob : Job
		{
			private readonly Vector3 spot;
			private readonly Vector3 gateAt;
			private readonly int gate;
			private readonly bool untilSafe;
			private bool arrived;
			private bool chatted;
			private float chatAt;
			private float nextSafeCheck;
			private Character guard;
			private Character heldBy;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="waitAt">Where it waits</param>
			/// <param name="gateSpot">Where the gate stands</param>
			/// <param name="gateIndex">The gate's index</param>
			/// <param name="enemy">The enemy near its farm it waits to go, or null to wait for the gate to open</param>
			public GateWaitJob(VillageLife owner, Vector3 waitAt, Vector3 gateSpot, int gateIndex, Character enemy = null) : base(owner)
			{
				spot = waitAt;
				gateAt = gateSpot;
				gate = gateIndex;
				untilSafe = (enemy != null);
				chatted = untilSafe;
				heldBy = enemy;
			}

			/// <summary>
			/// The enemy near its farm the viking waits to go, as its last look found it - or null when it waits for the
			/// gate to open, or that enemy has died
			/// </summary>
			public Character HeldBy
			{
				get
				{
					return((untilSafe && heldBy != null && !heldBy.IsDead()) ? heldBy : null);
				}
			}

			/// <summary>
			/// Whether it waits for the gate to open in the morning, rather than for an enemy near the city to go
			/// </summary>
			public bool ForOpening
			{
				get
				{
					return(!untilSafe);
				}
			}

			/// <summary>
			/// Writes where it goes to the log, with the enemy it waits to go
			/// </summary>
			public override void Begin()
			{
				string enemy = ((heldBy != null) ? " - " + TestLog.Name(heldBy) + ", " + life.village.DistanceOutside(heldBy.transform.position).ToString("F0") + "m past the city's edge" : "");
				Plugin.Log.LogInfo("City: " + life.LogName() + " sets out for gate " + gate + " at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2") + (untilSafe ? ", to wait for it to be safe outside" + enemy : ", to wait for it to open"));
				if (untilSafe)
				{
					TestLog.Count("City", "Farmer waited at a gate for an enemy to go");
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>What it's doing</returns>
			public override string Describe()
			{
				return((untilSafe ? "Wait at the gate until it's safe outside" : "Wait at the gate for it to open") + (arrived ? "" : ", on the way"));
			}

			/// <summary>
			/// Walks to its spot, then waits there facing the gate, or the guard it chats with, until its work starts - or
			/// until no enemy keeps it in (see NearestFarmEnemy), or its work time is over, when it
			/// waits for it to be safe outside
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once its schedule has it doing something else, or it's safe outside</returns>
			public override bool Tick(float dt)
			{
				if (untilSafe)
				{
					if ((IsNight() || IsDusk()) && !life.workingLate)
					{
						return(true);
					}
					if (Time.time >= nextSafeCheck)
					{
						nextSafeCheck = Time.time + SafeCheckInterval;
						CityPlan plan = CityBuilder.PlanOf(life.village.Zdo);
						heldBy = ((plan != null) ? life.NearestFarmEnemy(plan, gate) : null);
						if (heldBy == null)
						{
							Plugin.Log.LogInfo("City: " + life.LogName() + " goes back out through gate " + gate + ", safe outside");
							return(true);
						}
					}
				}
				else if (life.CityActivity() != CitySchedule.Activity.WakeUp)
				{
					return(true);
				}
				if (!arrived)
				{
					if (Utils.DistanceXZ(life.transform.position, spot) > GateWaitReach)
					{
						life.Go(dt, spot, GateWaitReach * 0.8f, false);
						if (!life.moveFailed)
						{
							return(false);
						}
						// It waits where it got to
						life.moveFailed = false;
					}
					arrived = true;
					chatAt = Time.time + Random.Range(GateChatDelayMin, GateChatDelayMax);
					Plugin.Log.LogInfo("City: " + life.LogName() + " waits at gate " + gate + " from " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2"));
				}
				life.ai.StopMoving();
				if (!chatted && Time.time >= chatAt)
				{
					guard = life.FreeGateGuard(gate);
					if (guard != null)
					{
						chatted = true;
						life.ChatAtGate(guard);
					}
					else
					{
						chatAt = Time.time + GateChatRetry;
					}
				}
				life.Face((guard != null && !guard.IsDead()) ? guard.transform.position : gateAt);
				return(false);
			}
		}
	}
}
