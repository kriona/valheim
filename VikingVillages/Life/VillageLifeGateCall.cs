using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking passing through the gates at night (see CITIES.md's Gates), whatever job takes it there. Outside
	/// the walls heading somewhere inside them, while the gates are open and it's near one, it notes it's passing
	/// through, so they stay open for it (see CityGates.PassingKey), and while the nearest guarded gate is closed, it
	/// goes to stand outside the gate, past the moat, and shouts and waves until the guards open it (see
	/// CityGates.VikingWaved). A Farmer working late, or the gate guard going out with them, inside heading out notes
	/// it's passing through near a gate whether it's open or closed, and waits inside a closed one until the guards open
	/// it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often the viking looks whether it's shut out, how near its spot it calls from, how long after getting
		/// there it first calls and how long before it calls again, in seconds and meters
		/// </summary>
		private const float GateLookInterval = 1f;
		private const float GateCallReach = 1.5f;
		private const float GateFirstCallMin = 1f;
		private const float GateFirstCallMax = 3f;
		private const float GateCallAgain = 20f;

		/// <summary>
		/// How near a closed gate a viking shut in walks before stopping to wait inside it, in meters - near enough that
		/// its walk to where it waits runs along the gate's road (see ShutInFrom)
		/// </summary>
		private const float GateWaitFrom = 20f;

		/// <summary>
		/// When the viking next looks whether it's shut out, whether it was, where it calls from and the gate it calls at,
		/// whether it's got there, when it next calls, and why the guards last didn't open the gates, so that's written
		/// to the log once
		/// </summary>
		private float nextGateLook;
		private bool gateShut;
		private Vector3 gateCallSpot;
		private Vector3 gateCallAt;
		private bool atGateCall;
		private float nextGateCall;
		private string lastGateRefusal;

		/// <summary>
		/// Whether the viking was shut in, heading out at night through a closed gate it may go out by (see ShutInFrom),
		/// where it waits for the gate to open, and whether it's got there
		/// </summary>
		private bool gateShutIn;
		private Vector3 gateWaitSpot;
		private bool atGateWait;

		/// <summary>
		/// Has a city's viking shut out at night call at the gate rather than walk toward a spot inside the walls (see
		/// ShutOutFrom) - walking to where it calls from, then standing there facing the gate, shouting up and waving
		/// every GateCallAgain seconds until the gate opens - or one shut in wait inside the gate rather than walk toward a
		/// spot outside them (see ShutInFrom), noting it's passing through near a gate either way (see
		/// CityGates.PassingKey)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot it's walking to</param>
		/// <returns>True while it's calling or waiting at the gate, rather than walking to the spot</returns>
		private bool CallAtGate(float dt, Vector3 target)
		{
			if (Time.time >= nextGateLook)
			{
				nextGateLook = Time.time + GateLookInterval;
				gateShut = ShutOutFrom(target, out bool comingIn);
				gateShutIn = ShutInFrom(target, out bool goingOut);
				if ((comingIn || goingOut) && ZNet.instance != null)
				{
					nview.GetZDO().Set(CityGates.PassingKey, ZNet.instance.GetTime().Ticks);
				}
			}
			if (gateShutIn)
			{
				return(WaitToGoOut(dt));
			}
			atGateWait = false;
			if (!gateShut)
			{
				atGateCall = false;
				lastGateRefusal = null;
				return(false);
			}
			if (!atGateCall)
			{
				if (!GoStraight(dt, gateCallSpot, GateCallReach, false))
				{
					mover = MoverFor("walking to call at the gate");
					return(true);
				}
				// It calls from where it got to
				moveFailed = false;
				atGateCall = true;
				nextGateCall = Time.time + Random.Range(GateFirstCallMin, GateFirstCallMax);
				Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, and calls at the gate at " + gateCallAt.ToString("F0"));
			}
			mover = MoverFor("calling at the gate");
			ai.StopMoving();
			Face(gateCallAt);
			if (Time.time >= nextGateCall)
			{
				nextGateCall = Time.time + GateCallAgain;
				VikingSpeech.Say(humanoid, LineMemory.ChooseFor(humanoid, CityGates.LetMeIn), VikingSpeech.CallTime, VikingSpeech.CallCull);
				VikingPoses.Emote(humanoid, "wave");
				string why = CityGates.VikingWaved(humanoid);
				TestLog.Count("City", ((why == null) ? "Vikings shut out let in at a gate" : "Vikings shut out calling at a gate unanswered"));
				if (why != null && why != lastGateRefusal)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " calls at the gate at " + gateCallAt.ToString("F0") + ", but " + why);
				}
				lastGateRefusal = why;
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a city's viking is shut out of its city at night, outside a raid - outside the walls, heading for
		/// a spot inside them, with the nearest gate that has guards closed (see CityLateWork.GuardedGates) - and notes
		/// where it calls from (see CityGates.CallPoint)
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="comingIn">Set to whether it's heading in with that gate open, within CityGates.PassReach of one
		/// of the gates, so the gates stay open for it</param>
		/// <returns>True when it is</returns>
		private bool ShutOutFrom(Vector3 target, out bool comingIn)
		{
			comingIn = false;
			if (village == null || !village.IsCity() || !EnvMan.IsNight() || VillageRaids.On(village) || !CityFolk.IsTownsfolk(nview.GetZDO()))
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
			Vector2 there = new Vector2(target.x - anchor.x, target.z - anchor.z);
			if (!CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, transform.position.y - level) || !plan.Walls.Line.Contains(there))
			{
				return(false);
			}
			int gate = CityGateWait.GateFor(plan.Walls.Gates, Mathf.Min(CityLateWork.GuardedGates, plan.Walls.Gates.Length), here);
			if (gate < 0)
			{
				return(false);
			}
			Vector3 at = new Vector3(anchor.x + plan.Walls.Gates[gate].x, level, anchor.z + plan.Walls.Gates[gate].y);
			if (!CityGates.Closed(at))
			{
				comingIn = CityGates.NearGate(plan.Walls.Gates, here);
				return(false);
			}
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gate], plan.MoatTo);
			gateCallSpot = new Vector3(anchor.x + call.x, level, anchor.z + call.y);
			gateCallAt = at;
			return(true);
		}

		/// <summary>
		/// Checks whether a city's viking that may go out at night - a Farmer working late, or the gate guard going out
		/// with one (see EscortJob) - is shut in, outside a raid: inside the walls within GateWaitFrom of the nearest gate
		/// that has guards, heading for a spot outside them, with that gate closed - and notes where it waits (see
		/// CityGateWait.Spot)
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="goingOut">Set to whether it's heading out within CityGates.PassReach of one of the gates, open or
		/// closed, so the gates open or stay open for it</param>
		/// <returns>True when it is</returns>
		private bool ShutInFrom(Vector3 target, out bool goingOut)
		{
			goingOut = false;
			if ((!workingLate && !(job is EscortJob)) || village == null || !village.IsCity() || !EnvMan.IsNight() || VillageRaids.On(village))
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
			Vector2 there = new Vector2(target.x - anchor.x, target.z - anchor.z);
			if (!plan.Walls.Line.Contains(here) || plan.Walls.Line.Contains(there))
			{
				return(false);
			}
			goingOut = CityGates.NearGate(plan.Walls.Gates, here);
			int gate = CityGateWait.GateFor(plan.Walls.Gates, Mathf.Min(CityLateWork.GuardedGates, plan.Walls.Gates.Length), here);
			if (gate < 0)
			{
				return(false);
			}
			Vector3 at = new Vector3(anchor.x + plan.Walls.Gates[gate].x, level, anchor.z + plan.Walls.Gates[gate].y);
			// Farther in, it walks the roads on toward the gate, which open for it meanwhile
			if (Utils.DistanceXZ(transform.position, at) > GateWaitFrom || !CityGates.Closed(at))
			{
				return(false);
			}
			Vector2 wait = CityGateWait.Spot(plan.Walls.Gates[gate], CityWatch.Inward(plan.Walls.Line, plan.Walls.Gates[gate]), nview.GetZDO().m_uid.GetHashCode());
			gateWaitSpot = new Vector3(anchor.x + wait.x, level, anchor.z + wait.y);
			gateCallAt = at;
			return(true);
		}

		/// <summary>
		/// Has a city's viking shut in at night wait inside the gate rather than walk toward a spot outside the walls (see
		/// ShutInFrom) - walking to where it waits, then standing there facing the gate until the guards open it, which
		/// they do for one passing through near a gate (see CityGates.PassingKey)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True, as it's waiting at the gate rather than walking to the spot</returns>
		private bool WaitToGoOut(float dt)
		{
			atGateCall = false;
			lastGateRefusal = null;
			if (!atGateWait)
			{
				if (!GoStraight(dt, gateWaitSpot, GateCallReach, false))
				{
					mover = MoverFor("walking to wait at the gate to go out");
					return(true);
				}
				// It waits where it got to
				moveFailed = false;
				atGateWait = true;
				Plugin.Log.LogInfo("City: " + LogName() + " is shut in at night, and waits at the gate at " + gateCallAt.ToString("F0") + " to go out");
				TestLog.Count("City", "Vikings shut in waiting at a gate to go out");
			}
			mover = MoverFor("waiting at the gate to go out");
			ai.StopMoving();
			Face(gateCallAt);
			return(true);
		}
	}
}
