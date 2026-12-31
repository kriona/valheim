using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's gate guard opening or closing its gate (see CityGates.NeedsWorking) - it walks to just inside it and
	/// reaches out to it, and every piece of it moves together, or of all the gates while they move together (see
	/// CityGates.Together)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near its spot inside the gate the guard has to get, how far off it runs there, how long after it reaches
		/// out the gates move, how long it waits before trying again while they're held, and how long it keeps at the
		/// job before giving up, in meters and seconds
		/// </summary>
		private const float GateWorkReach = 1f;
		private const float GateWorkRunFrom = 8f;
		private const float GateWorkDelay = 0.4f;
		private const float GateWorkRetry = 1f;
		private const float GateWorkTimeout = 60f;

		/// <summary>
		/// How long a guard held up on its way to its spot inside the gate waits before working the gates from where it
		/// stands, and how near the spot, how far in past the gate's line and how near the city's ground it has to be to
		/// reach them from there, in seconds and meters (see WorksGatesFrom)
		/// </summary>
		private const float GateWorkHeldFor = 3f;
		private const float GateWorkNear = 3f;
		private const float GateWorkInside = 0.5f;
		private const float GateWorkRise = 1f;

		/// <summary>
		/// Finds a city's gate waiting for this viking to open or close it - one of the Watch on watch at a gate's place,
		/// the one on the ground at once and the one on the wall once it has waited a while. While each gate's guards see to
		/// their own, the one on the wall does at once with the one on the ground away (see GroundGuardAway), and one of
		/// another gate neither of its own has seen to for longer comes after its own (see CityGates.WorksGates)
		/// </summary>
		/// <param name="groundOnly">True to find it only for the guard of a gate's place on the ground</param>
		/// <returns>The job, or null when there's none for it, always in a harbor, whose Gate has nothing to close</returns>
		private GateWorkJob FindGateWork(bool groundOnly = false)
		{
			if (village == null || !village.IsCity() || CityKind.IsHarbor(village) || CityActivity() != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role) || role.Kind != CityWatch.Kind.Gate || (groundOnly && role.Index % 2 != 0))
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			int gate = role.Index / 2;
			if (plan == null || gate >= plan.Walls.Gates.Length)
			{
				return(null);
			}
			bool together = CityGates.Together(village);
			// Out past the walls with a Farmer working late, it leaves the gates to the guards inside
			if (!together && !CityBounds.Inside(village, transform.position))
			{
				return(null);
			}
			int worked = -1;
			bool open = false;
			for (int i = 0; i < plan.Walls.Gates.Length && worked < 0; i++)
			{
				// Its own gate first, and with the gates all moving together, only that one, which stands for them all
				int looked = (gate + i) % plan.Walls.Gates.Length;
				if (together && looked != gate)
				{
					break;
				}
				if (CityGates.NeedsWorking(village, looked, out open, out double waited) && CityGates.WorksGates(looked == gate, role.Index % 2, waited, (looked == gate && !together && role.Index % 2 != 0 && GroundGuardAway(plan, gate))))
				{
					worked = looked;
				}
			}
			if (worked < 0)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 at = plan.Walls.Gates[gate];
			Vector2 spot = CityWatch.GatePoint(plan.Walls.Line, at, role.Index % 2, CityWatch.GateWorkIn);
			return(new GateWorkJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), new Vector3(anchor.x + at.x, level, anchor.z + at.y), CityWatch.Inward(plan.Walls.Line, at), open, worked));
		}

		/// <summary>
		/// Checks whether the guard on the ground at a gate is away from it, so the one on the wall sees to the gate at once
		/// - out with a Farmer working late or about to go, or none on watch in that place within CityGates.GuardReach of
		/// the gate inside the walls
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>True when it is</returns>
		private bool GroundGuardAway(CityPlan plan, int gate)
		{
			Vector3 gateAt = CityGates.GateAt(village, plan, gate);
			foreach (Character other in village.Vikings())
			{
				ZDO zdo = ((other != null && other.m_nview != null && other.m_nview.IsValid()) ? other.m_nview.GetZDO() : null);
				if (zdo == null || other.IsDead() || CityProfessions.Of(zdo) != CityProfessions.Profession.Watch || Utils.DistanceXZ(other.transform.position, gateAt) > CityGates.GuardReach || !CityBounds.Inside(village, other.transform.position))
				{
					continue;
				}
				if (!CitySchedule.Now(zdo, out CitySchedule.Activity activity) || activity != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, zdo, out CityWatch.Role role) || role.Kind != CityWatch.Kind.Gate || role.Index != gate * 2)
				{
					continue;
				}
				VillageLife life = other.GetComponent<VillageLife>();
				return(life != null && life.job is EscortJob);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a guard held up on its way to its spot inside the gate can work the gates from where it stands -
		/// within GateWorkNear of the spot, at least GateWorkInside in past the gate's line, so it stands inside the
		/// gate rather than in the gateway outside it, and within GateWorkRise of the city's ground, not up on the walls
		/// </summary>
		/// <param name="here">Where the guard stands</param>
		/// <param name="spot">Its spot inside the gate</param>
		/// <param name="gate">The gate's opening, at the city's ground</param>
		/// <param name="inward">The way into the city from the gate</param>
		/// <returns>True when it can</returns>
		internal static bool WorksGatesFrom(Vector3 here, Vector3 spot, Vector3 gate, Vector2 inward)
		{
			Vector2 fromSpot = new Vector2(here.x - spot.x, here.z - spot.z);
			Vector2 fromGate = new Vector2(here.x - gate.x, here.z - gate.z);
			return(fromSpot.magnitude <= GateWorkNear && Vector2.Dot(fromGate, inward) >= GateWorkInside && Mathf.Abs(here.y - gate.y) <= GateWorkRise);
		}

		/// <summary>
		/// How often a gate guard in a fight looks for the gates waiting for it, and how long one up on the walls whose way
		/// down to them failed waits before it looks again, in seconds
		/// </summary>
		private const float FightGateWorkInterval = 1f;
		private const float FightGateWorkRest = 10f;

		/// <summary>
		/// The gates the gate guard is opening or closing in a fight (see UpdateFightGateWork), whether it broke off
		/// shooting from up on the walls for it, and when it next looks for them waiting, in Time.time seconds
		/// </summary>
		private GateWorkJob fightGateWork;
		private bool fightGateWorkOffWalls;
		private float nextFightGateWork;

		/// <summary>
		/// Has a city's gate guard open or close the gates waiting for it (see FindGateWork) in a fight, so gates opened at
		/// night don't stand open through it - the one on the ground at its gate while it keeps clear of a tough monster or
		/// takes cover from it (see WorksGatesInFight), and the one up on the wall while it shoots an enemy outside the
		/// walls at night (see NightWallGuard), coming down for it and leaving the enemy to the others up there
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy it fights</param>
		/// <returns>True while it works the gates, so the rest of its fighting is skipped</returns>
		private bool UpdateFightGateWork(float dt, Character target)
		{
			if (fightGateWork == null)
			{
				if (Time.time < nextFightGateWork)
				{
					return(false);
				}
				nextFightGateWork = Time.time + FightGateWorkInterval;
			}
			if (target == null || target.IsDead())
			{
				fightGateWork = null;
				return(false);
			}
			if (fightGateWork == null)
			{
				fightGateWorkOffWalls = (!VillageRaids.On(village) && ShootsFromWalls(target));
			}
			GateWorkJob work = (fightGateWork ?? FindGateWork(!fightGateWorkOffWalls));
			if (work == null)
			{
				return(false);
			}
			if (fightGateWorkOffWalls && OutsideWallsAtNight(target.transform.position))
			{
				return(WorksGateOffWalls(dt, target, work));
			}
			BaseAI theirs = target.GetBaseAI();
			bool afterIt = (theirs != null && theirs.GetTargetCreature() == humanoid);
			float toSpot = Utils.DistanceXZ(target.transform.position, work.Spot);
			bool keepsClear = Kites(target);
			bool caught = (takingCover && Time.time < corneredUntil);
			if (!WorksGatesInFight(keepsClear, chargingAt == target, holdingOff, caught, afterIt, toSpot, MonsterThreat.Reach(target) + SupportKeep))
			{
				fightGateWork = null;
				return(false);
			}
			if (fightGateWork == null)
			{
				fightGateWork = work;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " " + (takingCover ? "takes cover from " : "keeps clear of ") + TestLog.Name(target) + " at " + Coords.Of(target.transform.position) + ", " + toSpot.ToString("F0") + "m from its spot at " + Coords.Of(work.Spot, "F1") + ", so it goes to " + (work.Opens ? "open" : "close") + " the gates first");
				}
				TestLog.Count("City", "Gate guards working the gates in a fight");
			}
			mover = "working the gates in a fight";
			if (fightGateWork.Tick(dt))
			{
				fightGateWork = null;
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Has a gate guard shooting from up on the walls at night break off, give up its spot there and go down to open or
		/// close the gates waiting for it (see UpdateFightGateWork)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy it was shooting</param>
		/// <param name="work">The gates' work</param>
		/// <returns>True while it works the gates, so the rest of its fighting is skipped</returns>
		private bool WorksGateOffWalls(float dt, Character target, GateWorkJob work)
		{
			if (fightGateWork == null)
			{
				fightGateWork = work;
				CityWallSpots.LetGo(nview);
				ResetStuck();
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " breaks off shooting " + TestLog.Name(target) + " from the walls to " + (work.Opens ? "open" : "close") + " the gates, going down to " + Coords.Of(work.Spot, "F1"));
				}
				TestLog.Count("City", "Night guards breaking off shooting from the walls to work the gates");
			}
			mover = "working the gates in a fight";
			moveFailed = false;
			if (!fightGateWork.Tick(dt))
			{
				return(true);
			}
			if (moveFailed)
			{
				nextFightGateWork = Time.time + FightGateWorkRest;
				moveFailed = false;
			}
			fightGateWork = null;
			return(false);
		}

		/// <summary>
		/// Checks whether a gate guard works the gates waiting for it in a fight - while it keeps clear of a tough monster
		/// or takes cover from it, but not while it charges the monster, holds it off behind its shield, is caught by it or
		/// is the one it's after, nor with the monster as near the spot it works the gates from as the vikings keeping
		/// clear stand from it
		/// </summary>
		/// <param name="keepsClear">Whether it keeps clear of the monster (see Kites)</param>
		/// <param name="charging">Whether it charges the monster with its fellows</param>
		/// <param name="holdingOff">Whether it holds the monster off behind its shield</param>
		/// <param name="caught">Whether the monster caught it taking cover, so it fights back</param>
		/// <param name="afterIt">Whether the monster is after it</param>
		/// <param name="toSpot">How far the monster is from the spot it works the gates from, in meters</param>
		/// <param name="clearance">How far from the monster the vikings keeping clear of it stand, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool WorksGatesInFight(bool keepsClear, bool charging, bool holdingOff, bool caught, bool afterIt, float toSpot, float clearance)
		{
			return(keepsClear && !charging && !holdingOff && !caught && !afterIt && toSpot > clearance);
		}

		/// <summary>
		/// Opening or closing the city's gates
		/// </summary>
		private class GateWorkJob : Job
		{
			private readonly Vector3 spot;
			private readonly Vector3 gate;
			private readonly Vector2 inward;
			private readonly int worked;
			private bool open;
			private float workAt = -1f;
			private float nextTry;
			private bool reached;
			private bool spoke;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="spot">Where it stands to work the gate, just inside it</param>
			/// <param name="gate">The gate's opening</param>
			/// <param name="inward">The way into the city from the gate</param>
			/// <param name="open">True to open the gate</param>
			/// <param name="worked">The index of the gate it opens or closes, its own or another that no guard has seen to</param>
			public GateWorkJob(VillageLife owner, Vector3 spot, Vector3 gate, Vector2 inward, bool open, int worked) : base(owner)
			{
				this.worked = worked;
				this.spot = spot;
				this.gate = gate;
				this.inward = inward;
				this.open = open;
			}

			/// <summary>
			/// Where the guard stands to work the gate, just inside it
			/// </summary>
			public Vector3 Spot
			{
				get
				{
					return(spot);
				}
			}

			/// <summary>
			/// Whether the guard opens the gates, or closes them
			/// </summary>
			public bool Opens
			{
				get
				{
					return(open);
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Whether it opens or closes the gates, and whether it's there yet</returns>
			public override string Describe()
			{
				return("Watch, " + (open ? "opening" : "closing") + " the gates" + (reached ? "" : ", on the way"));
			}

			/// <summary>
			/// Walks to its spot inside the gate, running from afar, then faces it and reaches out, shouting that the
			/// gates are opening or closing (see CityGates.WorkLines), the gates moving a moment later - waiting there
			/// while someone in the way holds them (see CityGates.HeldBy), and reaching out again once
			/// they're clear. Held up on the way for GateWorkHeldFor near enough the spot to reach the gates, like by a
			/// crowd at the gate, it works them from where it stands (see WorksGatesFrom)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the gates are as they should be, its watch is over, it can't get there or it has given
			/// up</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Work || Time.time - StartedAt >= GateWorkTimeout || !CityGates.NeedsWorking(life.village, worked, out bool wanted, out _))
				{
					return(true);
				}
				if (wanted != open)
				{
					open = wanted;
					workAt = -1f;
				}
				if (!reached)
				{
					bool far = Utils.DistanceXZ(life.transform.position, spot) > GateWorkRunFrom;
					bool arrived = life.Go(dt, spot, GateWorkReach, far);
					bool heldUp = (arrived ? life.moveFailed : Time.time - life.stuckSince >= GateWorkHeldFor);
					if (heldUp && WorksGatesFrom(life.transform.position, spot, gate, inward))
					{
						life.ai.StopMoving();
						life.moveFailed = false;
						TestLog.Count("City", "Gate guards working the gates from where they're held up");
						if (TestLog.On || Player.m_debugMode)
						{
							Plugin.Log.LogInfo("City: " + TestLog.Name(life.humanoid, "F1") + " is held up on its way to its spot at " + Coords.Of(spot, "F1") + " to " + (open ? "open" : "close") + " the gates, " + Utils.DistanceXZ(life.transform.position, spot).ToString("F1") + "m from it, so it works them from where it stands");
						}
					}
					else if (!arrived)
					{
						return(false);
					}
					else if (life.moveFailed)
					{
						return(true);
					}
					reached = true;
				}
				life.Face(gate);
				Worked();
				if (Time.time < nextTry)
				{
					return(false);
				}
				if (workAt < 0f)
				{
					if (CityGates.HeldBy(life.village, worked, open, life.humanoid) != null)
					{
						nextTry = Time.time + GateWorkRetry;
						return(false);
					}
					VikingPoses.Interact(life.humanoid);
					if (!spoke)
					{
						spoke = true;
						string[] lines = CityGates.WorkLines(open, VillageRaids.On(life.village), EnvMan.IsNight(), life.village.Zdo.GetBool(CityRaid.SallyKey));
						VikingSpeech.Say(life.humanoid, LineMemory.ChooseFor(life.humanoid, lines), VikingSpeech.CallTime, VikingSpeech.CallCull);
					}
					workAt = Time.time + GateWorkDelay;
					return(false);
				}
				if (Time.time < workAt)
				{
					return(false);
				}
				workAt = -1f;
				if (CityGates.Work(life.village, worked, open, life.humanoid) == null)
				{
					return(true);
				}
				nextTry = Time.time + GateWorkRetry;
				return(false);
			}
		}
	}
}
