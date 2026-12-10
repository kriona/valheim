using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking outside the walls at night heading somewhere inside them (see CITIES.md's Gates) - while the
	/// gates are open and it's near one, it notes it's coming in, so they stay open for it (see CityGates.ComingInKey),
	/// and while the nearest guarded gate is closed, it goes to stand outside the gate, past the moat, and shouts and
	/// waves until the guards open it (see CityGates.VikingWaved), whatever job took it there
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
		/// Has a city's viking shut out at night call at the gate rather than walk toward a spot inside the walls (see
		/// ShutOutFrom) - walking to where it calls from, then standing there facing the gate, shouting up and waving
		/// every GateCallAgain seconds until the gate opens
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot it's walking to</param>
		/// <returns>True while it's calling at the gate, rather than walking to the spot</returns>
		private bool CallAtGate(float dt, Vector3 target)
		{
			if (Time.time >= nextGateLook)
			{
				nextGateLook = Time.time + GateLookInterval;
				gateShut = ShutOutFrom(target, out bool comingIn);
				if (comingIn && ZNet.instance != null)
				{
					nview.GetZDO().Set(CityGates.ComingInKey, ZNet.instance.GetTime().Ticks);
				}
			}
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
		/// <param name="comingIn">Set to whether it's heading in with that gate open, within CityGates.ComingReach of
		/// one of the gates, so the gates stay open for it</param>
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
	}
}
