using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's gate guard opening or closing the gates (see CityGates.NeedsWorking) - it walks to just inside its own
	/// gate and reaches out to it, and every piece of all the gates moves together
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
		/// Finds a city's gates waiting for this viking to open or close them - one of the Watch on watch at a gate's
		/// place, the one on the ground at once and the one on the wall once they've waited a while (see
		/// CityGates.WorksGates)
		/// </summary>
		/// <returns>The job, or null when there's none for it</returns>
		private Job FindGateWork()
		{
			if (village == null || !village.IsCity() || CityActivity() != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role) || role.Kind != CityWatch.Kind.Gate)
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			int gate = role.Index / 2;
			if (plan == null || gate >= plan.Walls.Gates.Length || !CityGates.NeedsWorking(village, out bool open, out double waited) || !CityGates.WorksGates(role.Index % 2, waited))
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 at = plan.Walls.Gates[gate];
			Vector2 spot = CityWatch.GatePoint(plan.Walls.Line, at, role.Index % 2, CityWatch.GateWorkIn);
			return(new GateWorkJob(this, new Vector3(anchor.x + spot.x, level, anchor.z + spot.y), new Vector3(anchor.x + at.x, level, anchor.z + at.y), CityWatch.Inward(plan.Walls.Line, at), open));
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
		/// Opening or closing the city's gates
		/// </summary>
		private class GateWorkJob : Job
		{
			private readonly Vector3 spot;
			private readonly Vector3 gate;
			private readonly Vector2 inward;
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
			/// <param name="open">True to open the gates</param>
			public GateWorkJob(VillageLife owner, Vector3 spot, Vector3 gate, Vector2 inward, bool open) : base(owner)
			{
				this.spot = spot;
				this.gate = gate;
				this.inward = inward;
				this.open = open;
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
			/// while someone on or under a drawbridge holds them (see CityGates.HeldBy), and reaching out again once
			/// they're clear. Held up on the way for GateWorkHeldFor near enough the spot to reach the gates, like by a
			/// crowd at the gate, it works them from where it stands (see WorksGatesFrom)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once the gates are as they should be, its watch is over, it can't get there or it has given
			/// up</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Work || Time.time - StartedAt >= GateWorkTimeout || !CityGates.NeedsWorking(life.village, out bool wanted, out _))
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
					if (CityGates.HeldBy(life.village, open) != null)
					{
						nextTry = Time.time + GateWorkRetry;
						return(false);
					}
					VikingPoses.Interact(life.humanoid);
					if (!spoke)
					{
						spoke = true;
						string[] lines = CityGates.WorkLines(open, VillageRaids.On(life.village), EnvMan.IsNight());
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
				if (CityGates.Work(life.village, open, life.humanoid) == null)
				{
					return(true);
				}
				nextTry = Time.time + GateWorkRetry;
				return(false);
			}
		}
	}
}
