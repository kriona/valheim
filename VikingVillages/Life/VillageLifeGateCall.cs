using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking passing through the gates at night (see CITIES.md's Gates), whatever job takes it there. Outside
	/// the walls heading somewhere inside them, while the gates are open and it's near one, it notes it's passing
	/// through, so they stay open for it (see CityGates.PassingKey), and while the nearest gate is closed, it
	/// goes to stand outside the gate, past the moat - or beside the drawbridge when it's on the stakes' strip between
	/// the walls and the moat (see CityGates.CallPoint) - and shouts and waves until the guards open it (see
	/// CityGates.VikingWaved). A Farmer working late, or the gate guard going out with them, inside heading out notes
	/// it's passing through near a gate whether it's open or closed, and waits inside a closed one until the guards open
	/// it. While an enemy outside the walls is near a gate, any viking heading out waits inside, open gate or not (see
	/// HeldInside), and one outside with such an enemy on its way in keeps off it rather than walk past it to a shut gate
	/// (see KeptOutBy)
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
		/// How long a viking that gave up its walk to call at a gate, too far from it for the guards to see, leaves that
		/// gate be before calling at it again, in seconds - walking its own way meanwhile, so its job and the stuck checks
		/// see the walk fail rather than it heading back to the same call spot every look (see GateCallHeldOff)
		/// </summary>
		private const float GateCallRetry = 60f;

		/// <summary>
		/// How near a gate counts as the same gate for GateCallHeldOff, in meters
		/// </summary>
		private const float SameGateReach = 1f;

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
		/// Whether the viking was outside the walls at night heading in at its last look, whether an enemy near a gate kept
		/// the gates shut for it then (see CityGates.KeepsGatesShut), the enemy near the gates it watches as it waits
		/// outside, or null with none near it, and the enemy it last noted keeping off, so that's written to the log once
		/// </summary>
		private bool headingIn;
		private bool gatesKeptShut;
		private Character gateEnemy;
		private Character keptOffNoted;

		/// <summary>
		/// The gate the viking last gave up calling at, and until when it leaves that gate be, in Time.time seconds (see
		/// GateCallRetry)
		/// </summary>
		private Vector3 gateCallGivenUp;
		private float gateCallHeldUntil = -1f;

		/// <summary>
		/// Whether the viking was shut in, heading out at night through a closed gate or with an enemy near one (see
		/// ShutInFrom), whether it was the enemy that kept it in, where it waits, and whether it's got there
		/// </summary>
		private bool gateShutIn;
		private bool gateHeldIn;
		private Vector3 gateWaitSpot;
		private bool atGateWait;

		/// <summary>
		/// Has a city's viking shut out at night call at the gate rather than walk toward a spot inside the walls (see
		/// ShutOutFrom) - walking to where it calls from, then standing there facing the gate, or an enemy near it, shouting
		/// up and waving every GateCallAgain seconds until the gate opens, and at once when an enemy stops keeping the gates
		/// shut for it - or keep off an enemy on its way there (see KeepOffEnemy), or one shut in wait inside
		/// the gate rather than walk toward a spot outside them (see ShutInFrom), noting it's passing through near a gate either way (see
		/// CityGates.PassingKey). One whose walk to where it calls from fails too far from the gate for the guards to see
		/// gives up calling there, its walk failing, and leaves that gate be for GateCallRetry
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="gaveUp">Set to true when it gave up its walk to call at the gate, or running from an enemy on its way
		/// in found no way back from it, which leaves moveFailed set</param>
		/// <returns>True while it's calling or waiting at the gate or keeping off an enemy, rather than walking to the spot,
		/// and when it gave up</returns>
		private bool CallAtGate(float dt, Vector3 target, out bool gaveUp)
		{
			gaveUp = false;
			if (Time.time >= nextGateLook)
			{
				nextGateLook = Time.time + GateLookInterval;
				gateShut = (ShutOutFrom(target, out bool comingIn) && !GateCallHeldOff(gateCallAt, gateCallGivenUp, Time.time, gateCallHeldUntil));
				gateShutIn = ShutInFrom(target, out bool goingOut);
				if ((comingIn || goingOut) && ZNet.instance != null)
				{
					nview.GetZDO().Set(CityGates.PassingKey, ZNet.instance.GetTime().Ticks);
				}
				bool keptShut = (headingIn && CityGates.KeepsGatesShut(village, transform.position) != null);
				if (gatesKeptShut && !keptShut)
				{
					nextGateCall = Time.time;
				}
				gatesKeptShut = keptShut;
				gateEnemy = (headingIn ? NearestOf(CityGates.EnemiesByGates(village), (Vector3 at) => Utils.DistanceXZ(at, transform.position) <= CityGates.WayGateReach) : null);
			}
			if (gateShutIn)
			{
				return(WaitToGoOut(dt));
			}
			atGateWait = false;
			Character keptOut = (headingIn ? KeptOutBy() : null);
			if (keptOut != null)
			{
				return(KeepOffEnemy(dt, keptOut, out gaveUp));
			}
			keptOffNoted = null;
			if (!gateShut)
			{
				atGateCall = false;
				lastGateRefusal = null;
				return(false);
			}
			if (!atGateCall)
			{
				if (!GoStraight(dt, gateCallSpot, GateCallReach, OutsideCity()))
				{
					mover = MoverFor("walking to call at the gate");
					return(true);
				}
				float fromGate = Utils.DistanceXZ(transform.position, gateCallAt);
				if (GivesUpCalling(moveFailed, fromGate))
				{
					ai.StopMoving();
					gateShut = false;
					gateCallGivenUp = gateCallAt;
					gateCallHeldUntil = Time.time + GateCallRetry;
					Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, but gives up its walk to call at the gate at " + Coords.Of(gateCallAt) + ", stopping " + fromGate.ToString("F0") + "m from it, too far for the guards to see, so it leaves that gate be for " + GateCallRetry.ToString("F0") + "s");
					TestLog.Count("City", "Vikings shut out giving up their walk to call at a gate");
					gaveUp = true;
					return(true);
				}
				// It calls from where it got to, within sight of the guards
				moveFailed = false;
				atGateCall = true;
				nextGateCall = Time.time + Random.Range(GateFirstCallMin, GateFirstCallMax);
				Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, and calls at the gate at " + Coords.Of(gateCallAt));
			}
			mover = MoverFor("calling at the gate");
			ai.StopMoving();
			Face((gateEnemy != null && !gateEnemy.IsDead()) ? gateEnemy.transform.position : gateCallAt);
			if (Time.time >= nextGateCall)
			{
				nextGateCall = Time.time + GateCallAgain;
				VikingSpeech.Say(humanoid, LineMemory.ChooseFor(humanoid, CityGates.LetMeIn), VikingSpeech.CallTime, VikingSpeech.CallCull);
				VikingPoses.Emote(humanoid, "wave");
				string why = CityGates.VikingWaved(humanoid);
				TestLog.Count("City", ((why == null) ? "Vikings shut out let in at a gate" : "Vikings shut out calling at a gate unanswered"));
				if (why != null && why != lastGateRefusal)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " calls at the gate at " + Coords.Of(gateCallAt) + ", but " + why);
				}
				lastGateRefusal = why;
			}
			return(true);
		}

		/// <summary>
		/// Has a viking outside its city's walls at night keep off an enemy on its way in (see KeptOutBy) - standing where
		/// it is watching the enemy, and backing away from one within HangBackDistance of it, or RangedHangBackDistance
		/// from one that shoots or throws
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="enemy">The enemy</param>
		/// <param name="gaveUp">Set to true when it's running from a fight and finds no way back from the enemy, which leaves
		/// moveFailed set so it turns and fights (see UpdateFlee)</param>
		/// <returns>True, as it's keeping off the enemy rather than walking to the spot</returns>
		private bool KeepOffEnemy(float dt, Character enemy, out bool gaveUp)
		{
			gaveUp = false;
			atGateCall = false;
			if (enemy != keptOffNoted)
			{
				keptOffNoted = enemy;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, and keeps off " + TestLog.Name(enemy) + ", " + Utils.DistanceXZ(enemy.transform.position, transform.position).ToString("F0") + "m from it on its way to the gate");
				}
				TestLog.Count("City", "Vikings shut out keeping off an enemy on their way in");
			}
			Vector3 away = transform.position - enemy.transform.position;
			away.y = 0f;
			if (away.magnitude >= (HasRangedAttack(enemy) ? RangedHangBackDistance : HangBackDistance))
			{
				mover = MoverFor("keeping off an enemy by the gate");
				Face(enemy.transform.position);
				return(true);
			}
			GoStraight(dt, transform.position + ((away.sqrMagnitude < 0.01f) ? -transform.forward : away.normalized) * HangBackStep, 1f, true);
			mover = MoverFor("backing away from an enemy by the gate");
			gaveUp = (moveFailed && fleeing);
			if (!gaveUp)
			{
				moveFailed = false;
			}
			return(true);
		}

		/// <summary>
		/// Checks whether a viking whose walk to call at a gate ended gives up calling there - its walk failed, and where
		/// it stopped is farther from the gate than the guards see a wave from (see CityGates.WaveReach)
		/// </summary>
		/// <param name="walkFailed">Whether its walk failed rather than got there</param>
		/// <param name="fromGate">How far from the gate it stopped, across the ground, in meters</param>
		/// <returns>True when it gives up</returns>
		internal static bool GivesUpCalling(bool walkFailed, float fromGate)
		{
			return(walkFailed && fromGate > CityGates.WaveReach);
		}

		/// <summary>
		/// Checks whether a viking leaves a gate be rather than calling at it, having given up calling there lately (see
		/// GateCallRetry)
		/// </summary>
		/// <param name="gate">The gate it would call at</param>
		/// <param name="givenUp">The gate it last gave up calling at</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <param name="heldUntil">Until when it leaves that gate be, in Time.time seconds</param>
		/// <returns>True when it does</returns>
		internal static bool GateCallHeldOff(Vector3 gate, Vector3 givenUp, float now, float heldUntil)
		{
			return(now < heldUntil && new Vector2(gate.x - givenUp.x, gate.z - givenUp.z).magnitude <= SameGateReach);
		}

		/// <summary>
		/// Checks whether a city's viking is shut out of its city at night, outside a raid - outside the walls, heading for
		/// a spot inside them, with the nearest gate closed - and notes
		/// where it calls from (see CityGates.CallPoint), and whether it's heading in at all (see headingIn)
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="comingIn">Set to whether it's heading in with that gate open, within CityGates.PassReach of one
		/// of the gates, so the gates stay open for it</param>
		/// <returns>True when it is</returns>
		private bool ShutOutFrom(Vector3 target, out bool comingIn)
		{
			comingIn = false;
			headingIn = false;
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
			int gate = CityGateWait.GateFor(plan.Walls.Gates, plan.Walls.Gates.Length, here);
			if (gate < 0)
			{
				return(false);
			}
			headingIn = true;
			Vector3 at = new Vector3(anchor.x + plan.Walls.Gates[gate].x, level, anchor.z + plan.Walls.Gates[gate].y);
			if (!CityGates.Closed(at))
			{
				comingIn = CityGates.NearGate(plan.Walls.Gates, here);
				return(false);
			}
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gate], plan.StakesFrom, plan.MoatFrom, plan.MoatTo, here);
			gateCallSpot = new Vector3(anchor.x + call.x, level, anchor.z + call.y);
			gateCallAt = at;
			return(true);
		}

		/// <summary>
		/// Finds the open ground outside a city's walls for one of its vikings standing outside them (see
		/// CityGates.ShutOut) - the spot past the moat straight out of the nearest gate, where a viking shut out calls
		/// from (see CityGates.CallPoint), on the ground there
		/// </summary>
		/// <param name="ground">Set to the spot</param>
		/// <param name="gateAt">Set to where the gate stands</param>
		/// <returns>False when the viking's village isn't a city or it stands inside the walls</returns>
		private bool OpenGroundOutsideWalls(out Vector3 ground, out Vector3 gateAt)
		{
			ground = Vector3.zero;
			gateAt = Vector3.zero;
			if (village == null || !village.IsCity() || ZoneSystem.instance == null)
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
			if (!CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, transform.position.y - level))
			{
				return(false);
			}
			int gate = CityGateWait.GateFor(plan.Walls.Gates, plan.Walls.Gates.Length, here);
			if (gate < 0)
			{
				return(false);
			}
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gate], plan.MoatTo);
			ground = new Vector3(anchor.x + call.x, level, anchor.z + call.y);
			ground.y = ZoneSystem.instance.GetSolidHeight(ground);
			gateAt = new Vector3(anchor.x + plan.Walls.Gates[gate].x, level, anchor.z + plan.Walls.Gates[gate].y);
			return(true);
		}

		/// <summary>
		/// Checks whether a city's viking is shut in at night, outside a raid - inside the walls within GateWaitFrom of the
		/// nearest gate that has guards, heading for a spot outside them, with an enemy near a gate keeping it in (see
		/// HeldInside), or for one that may go out at night - a Farmer working late, or the gate guard going out with one
		/// (see EscortJob) - with that gate closed - and notes where it waits (see CityGateWait.Spot)
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="goingOut">Set to whether it may go out at night and is heading out within CityGates.PassReach of one
		/// of the gates, open or closed, so the gates open or stay open for it</param>
		/// <returns>True when it is</returns>
		private bool ShutInFrom(Vector3 target, out bool goingOut)
		{
			goingOut = false;
			bool goesOut = (workingLate || job is EscortJob);
			if (village == null || !village.IsCity() || !EnvMan.IsNight() || VillageRaids.On(village) || (!goesOut && !CityFolk.IsTownsfolk(nview.GetZDO())))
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
			// A spot up on the walls or in a tower isn't out past them, even where it juts out past their line
			if (!plan.Walls.Line.Contains(here) || !CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, there, target.y - level))
			{
				return(false);
			}
			gateHeldIn = HeldInside();
			if (!goesOut && !gateHeldIn)
			{
				return(false);
			}
			goingOut = (goesOut && CityGates.NearGate(plan.Walls.Gates, here));
			int gate = CityGateWait.GateFor(plan.Walls.Gates, plan.Walls.Gates.Length, here);
			if (gate < 0)
			{
				return(false);
			}
			Vector3 at = new Vector3(anchor.x + plan.Walls.Gates[gate].x, level, anchor.z + plan.Walls.Gates[gate].y);
			// Farther in, it walks the roads on toward the gate, which open for it meanwhile
			if (Utils.DistanceXZ(transform.position, at) > GateWaitFrom || (!gateHeldIn && !CityGates.Closed(at)))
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
		/// ShutInFrom) - walking to where it waits, then standing there facing the gate until no enemy near a gate keeps it
		/// in and the guards open it, which they do for one passing through near a gate (see CityGates.PassingKey)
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
				Plugin.Log.LogInfo("City: " + LogName() + " is shut in at night, and waits at the gate at " + Coords.Of(gateCallAt) + " to go out" + (gateHeldIn ? ", with " + TestLog.Name(CityGates.EnemyNearestGate(village, out float? _)) + " near a gate" : ""));
				TestLog.Count("City", (gateHeldIn ? "Vikings waiting inside at a gate to go out, an enemy near one" : "Vikings shut in waiting at a gate to go out"));
			}
			mover = MoverFor("waiting at the gate to go out");
			ai.StopMoving();
			Face(gateCallAt);
			return(true);
		}
	}
}
