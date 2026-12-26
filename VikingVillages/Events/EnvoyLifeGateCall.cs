using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// One of a Dvergr envoy, a Dvergr traveler or a wandering trader's Dvergr shut out of a city at night (see
	/// CITIES.md's Gates) - it goes to the gate the city's vikings would pick (see CityGateWait.PickGate), stands where
	/// they call from, and waves and shouts for the guards to let it in, one of its party calling for all of them (see
	/// CityGateParty). It follows the same times and reaches as the city's vikings do (see VillageLife.CallAtGate)
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How long it walks toward where it calls from before giving up on a gate, in seconds - enough to get around to
		/// the city's far side
		/// </summary>
		private const float GateWalkMost = 180f;

		/// <summary>
		/// The game's Dvergr's gesture as they greet someone (see NpcTalk), which they call at a gate with
		/// </summary>
		private const string DvergrGreetTrigger = "Greet";

		/// <summary>
		/// When it next looks at the gates, whether it was outside the walls at night heading in at its last look, the
		/// index of the gate it goes in through, or -1 for none, where that gate and the spot it calls from are, whether
		/// the gate stood open near it, whether an enemy kept it shut, and the enemy on its way there, or null
		/// </summary>
		private float nextGateLook;
		private bool gateHeadingIn;
		private int gateBy = -1;
		private Vector3 gateAt;
		private Vector3 gateCallSpot;
		private bool gateOpenAhead;
		private bool gateKeptShut;
		private Character gateBlocker;

		/// <summary>
		/// Whether it's where it calls from, when it next calls, when it last held the gate open, and since when it has
		/// walked to the gate, waited at it shut and had it open, in Time.time seconds, the last two below 0 when it
		/// hasn't - and why the guards last didn't open it, so that's written to the log once
		/// </summary>
		private bool atGateCall;
		private float nextGateCall;
		private float gateHeldAt = float.NegativeInfinity;
		private float gateWalkSince;
		private float gateCallSince = -1f;
		private float gateOpenSince = -1f;
		private string gateRefusal;

		/// <summary>
		/// How near where it calls from it has to get, in meters (see CityGates.CallReach), and since when it has stepped
		/// out from under the drawbridge, in Time.time seconds, or below 0 when it isn't (see StepClearOfBridge)
		/// </summary>
		private float gateCallReach = VillageLife.GateCallReach;
		private float gateStepSince = -1f;

		/// <summary>
		/// Until when it leaves each gate be after giving up on it, by its index, how many times it has given up on one
		/// lately, and when it last did, in Time.time seconds
		/// </summary>
		private readonly float[] gateLeftUntil = new float[CityLayout.MostGates];
		private int gateGiveUps;
		private float gateGaveUpAt = float.NegativeInfinity;

		/// <summary>
		/// Has it call at a city's gate when it's shut out at night, rather than walk toward a spot inside the walls -
		/// walking to where it calls from, then waving and shouting every VillageLife.GateCallAgain seconds until the gate
		/// opens, or waiting quietly while another of its party does. It stops short of an enemy on its way there, and
		/// leaves a gate that doesn't open for another. Its walk's time doesn't run out meanwhile (see WalkTimeout). One
		/// that's leaving isn't stopped
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="to">The spot it's walking to</param>
		/// <returns>True while it's seeing to the gate, false when it can walk on</returns>
		private bool CallAtCityGate(float dt, Vector3 to)
		{
			if (doing == Doing.Leave || doing == Doing.PartyLeave)
			{
				gateHeadingIn = false;
				return(false);
			}
			if (Time.time >= nextGateLook)
			{
				nextGateLook = Time.time + VillageLife.GateLookInterval;
				LookAtGates(to);
			}
			if (!gateHeadingIn)
			{
				atGateCall = false;
				return(false);
			}
			doingSince = Time.time;
			if (gateBlocker != null && !gateBlocker.IsDead())
			{
				atGateCall = false;
				gateWalkSince = Time.time;
				Face(gateBlocker.transform.position);
				return(true);
			}
			if (gateBy < 0)
			{
				// It has given up on every gate for now, and waits to try one again
				Face(village.Middle);
				return(true);
			}
			if (gateOpenAhead)
			{
				bool danger = (ai.m_targetCreature != null || ai.m_timeSinceHurt < VillageLife.AttackedTime);
				if (gateOpenSince >= 0f && CityGates.WaitsForDeck(atGateCall, Time.time - gateOpenSince, danger))
				{
					Face(gateAt);
					return(true);
				}
				atGateCall = false;
				gateWalkSince = Time.time;
				return(false);
			}
			float fromGate = Utils.DistanceXZ(transform.position, gateAt);
			// A fight may have drawn it off from where it called
			if (atGateCall && fromGate > CityGates.WaveReach)
			{
				atGateCall = false;
				gateWalkSince = Time.time;
			}
			if (!atGateCall && !WalkToGateCall(dt, fromGate))
			{
				return(true);
			}
			if (StepClearOfBridge())
			{
				return(true);
			}
			Face(gateAt);
			if (gateKeptShut || Time.time < nextGateCall)
			{
				return(true);
			}
			if (gateCallSince < 0f)
			{
				gateCallSince = Time.time;
			}
			if (Time.time - gateCallSince >= VillageLife.GateCallMost && gateGiveUps < CityBuilder.PlanOf(village.Zdo).Walls.Gates.Length - 1)
			{
				LeaveGateBe("the guards haven't opened it", "Dvergr guests shut out leaving a gate that didn't open for another");
			}
			else if (CityGateParty.CalledFor(village, character, gateAt))
			{
				nextGateCall = Time.time + CityGateParty.HearAgain;
			}
			else
			{
				WaveAtGate();
			}
			return(true);
		}

		/// <summary>
		/// Checks whether it's outside a city's walls on its way in through a gate, whose drawbridge its path may not cross
		/// yet right after the gate opens - so a walk with no path isn't failed, only tried again, until it gives up on the
		/// gate (see HoldGateOpen)
		/// </summary>
		/// <returns>True when it is</returns>
		private bool GoingInByGate()
		{
			return(gateHeadingIn && gateOpenAhead);
		}

		/// <summary>
		/// Looks at whether it's shut out and which gate it goes in through (see FindGate), whether an enemy keeps that gate
		/// shut or stands on its way there, and keeps the gate open while it's on its way through (see HoldGateOpen)
		/// </summary>
		/// <param name="to">The spot it's walking to</param>
		private void LookAtGates(Vector3 to)
		{
			int gateWas = gateBy;
			bool shutWas = gateKeptShut;
			gateBy = -1;
			gateOpenAhead = false;
			gateKeptShut = false;
			gateBlocker = null;
			gateHeadingIn = FindGate(to, gateWas);
			if (gateBy != gateWas)
			{
				atGateCall = false;
				nextGateCall = 0f;
				gateWalkSince = Time.time;
				gateCallSince = -1f;
				gateOpenSince = -1f;
				gateRefusal = null;
			}
			if (!gateHeadingIn && Time.time - gateGaveUpAt >= VillageLife.GateCallRetryMost)
			{
				gateGiveUps = 0;
			}
			if (gateBy < 0)
			{
				return;
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			gateKeptShut = (CityGates.KeepsGateShut(village, plan, gateBy, transform.position, true) != null);
			if (gateKeptShut)
			{
				gateCallSince = -1f;
				gateBlocker = OnWayToGate();
			}
			else if (shutWas && atGateCall)
			{
				nextGateCall = Time.time;
			}
			if (gateOpenAhead && !gateKeptShut)
			{
				HoldGateOpen();
			}
			else
			{
				gateOpenSince = -1f;
			}
		}

		/// <summary>
		/// Checks whether it's outside a city's walls at night, outside a raid, heading for a spot inside them, and picks
		/// the gate it goes in through, noting where it is and where it calls from there (see CityGates.CallPoint), and
		/// whether it stands open near it
		/// </summary>
		/// <param name="to">The spot it's walking to</param>
		/// <param name="was">The index of the gate it was going in through, or -1</param>
		/// <returns>True when it is, even with no gate it hasn't given up on</returns>
		private bool FindGate(Vector3 to, int was)
		{
			if (village == null || !village.IsCity() || !EnvMan.IsNight() || VillageRaids.On(village))
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || plan.Walls.Gates.Length == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			Vector2 there = new Vector2(to.x - anchor.x, to.z - anchor.z);
			if (!CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, transform.position.y - level) || !plan.Walls.Line.Contains(there))
			{
				return(false);
			}
			gateBy = CityGateWait.PickGate(plan.Walls.Gates, here, CityGates.Guarded(village, plan), (int gate) => Time.time < gateLeftUntil[gate], was);
			if (gateBy < 0)
			{
				return(true);
			}
			gateAt = CityGates.GateAt(village, plan, gateBy);
			gateOpenAhead = (!CityGates.Closed(gateAt) && Utils.DistanceXZ(transform.position, gateAt) <= CityGates.WaveReach);
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gateBy], plan.StakesFrom, plan.MoatFrom, plan.MoatTo, here);
			gateCallSpot = new Vector3(anchor.x + call.x, level, anchor.z + call.y);
			gateCallReach = CityGates.CallReach(plan.Walls.Line, plan.MoatFrom, here);
			return(true);
		}

		/// <summary>
		/// Has one about to call at a shut gate step out from where its drawbridge comes down, where it would hold the
		/// gate shut (see CityGates.HeldBy), directly toward where it calls from - giving up on the gate after
		/// CityGates.StepClearMost seconds of it
		/// </summary>
		/// <returns>True while it steps out, or when it gave up</returns>
		private bool StepClearOfBridge()
		{
			if (!CityGates.UnderLanding(village, gateBy, character))
			{
				if (gateStepSince >= 0f)
				{
					gateStepSince = -1f;
					ai.StopMoving();
				}
				return(false);
			}
			if (gateStepSince < 0f)
			{
				gateStepSince = Time.time;
				TestLog.Count("City", "Dvergr guests shut out stepping out from under a drawbridge");
			}
			if (Time.time - gateStepSince >= CityGates.StepClearMost)
			{
				gateStepSince = -1f;
				ai.StopMoving();
				LeaveGateBe("it can't get out from under the drawbridge", "Dvergr guests shut out giving up on a gate under its drawbridge");
				return(true);
			}
			ai.MoveTowards(gateCallSpot - transform.position, false);
			return(true);
		}

		/// <summary>
		/// Finds the enemy nearest it on its way to where it calls from (see VillageLife.BlocksWayIn)
		/// </summary>
		/// <returns>The enemy, or null when there's none</returns>
		private Character OnWayToGate()
		{
			Vector2 here = new Vector2(transform.position.x, transform.position.z);
			Vector2 call = new Vector2(gateCallSpot.x, gateCallSpot.z);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character enemy in CityGates.EnemiesByGates(village))
			{
				if (enemy == null || enemy.IsDead())
				{
					continue;
				}
				Vector2 stands = new Vector2(enemy.transform.position.x, enemy.transform.position.z);
				float distance = Vector2.Distance(stands, here);
				if (distance < nearestDistance && VillageLife.BlocksWayIn(here, call, stands))
				{
					nearest = enemy;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Walks it to where it calls from. One that can't get there calls from where it stopped when the guards can see
		/// it, and otherwise gives up on the gate
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="fromGate">How far it is from the gate, in meters</param>
		/// <returns>True once it's where it calls from</returns>
		private bool WalkToGateCall(float dt, float fromGate)
		{
			if (Utils.DistanceXZ(transform.position, gateCallSpot) > gateCallReach)
			{
				bool late = (Time.time - gateWalkSince >= GateWalkMost);
				if (!ai.MoveTo(dt, gateCallSpot, gateCallReach, false) && !late)
				{
					return(false);
				}
				bool failed = (late || Utils.DistanceXZ(transform.position, gateCallSpot) > gateCallReach + 1f);
				if (VillageLife.GivesUpCalling(failed, fromGate))
				{
					ai.StopMoving();
					LeaveGateBe("its walk to call there stopped " + fromGate.ToString("F0") + "m from it, too far for the guards to see", "Dvergr guests shut out giving up their walk to call at a gate");
					return(false);
				}
			}
			atGateCall = true;
			gateStepSince = -1f;
			nextGateCall = Mathf.Max(nextGateCall, Time.time + CityGateParty.FirstCallAfter(CityGateParty.CallsAhead(village, character, gateAt), Random.value));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + TestLog.Name(character) + " is shut out at night, and waits at the gate at " + Coords.Of(gateAt) + " to be let in");
			}
			return(true);
		}

		/// <summary>
		/// Has it wave at the closed gate and shout to the guards to let it in, for them to open it (see
		/// CityGates.VikingWaved)
		/// </summary>
		private void WaveAtGate()
		{
			nextGateCall = Time.time + VillageLife.GateCallAgain;
			gateHeldAt = Time.time;
			string line = EnvoySpeech.Pick(Own(EnvoySpeech.GateCalls(Role() == Envoy.VikingRole, IsAmbassador())), WithJarl(EnvoySpeech.Values("", VillageNames.Get(village), "", "", FromAshlands())));
			if (line != null)
			{
				VikingSpeech.Say(character, line, VikingSpeech.CallTime, VikingSpeech.CallCull);
			}
			Wave();
			CityGateParty.NoteCall(character);
			string why = CityGates.VikingWaved(village, gateBy, character, false);
			TestLog.Count("City", "Dvergr guests shut out" + ((why == null) ? " let in at a gate" : " calling at a gate unanswered"));
			if (why != null && why != gateRefusal && (TestLog.On || Player.m_debugMode))
			{
				Plugin.Log.LogInfo("City: " + TestLog.Name(character) + " calls at the gate at " + Coords.Of(gateAt) + ", but " + why);
			}
			gateRefusal = why;
		}

		/// <summary>
		/// Waves the way it can - a Dvergr viking with the player's wave, a trader with their model's greeting, and any
		/// other of the game's Dvergr with the gesture they greet players with
		/// </summary>
		private void Wave()
		{
			if (character is LivingVikingBody)
			{
				VikingPoses.Emote(character, "wave");
			}
			else if (IsPartyTrader())
			{
				DvergrTraderLook.Gesture(character, DvergrTraderLook.GreetGesture);
			}
			else if (character.m_zanim != null)
			{
				character.m_zanim.SetTrigger(DvergrGreetTrigger);
			}
		}

		/// <summary>
		/// Keeps the open gate it's on its way through open every VillageLife.GateHoldAgain seconds - waving, or without a
		/// wave while another of its party waves for them all - and gives up on the gate once it has stood open
		/// VillageLife.GateThroughMost without it getting through
		/// </summary>
		private void HoldGateOpen()
		{
			gateCallSince = -1f;
			if (gateOpenSince < 0f)
			{
				gateOpenSince = Time.time;
			}
			if (Time.time - gateOpenSince >= VillageLife.GateThroughMost)
			{
				LeaveGateBe("it hasn't got through it in " + VillageLife.GateThroughMost.ToString("F0") + "s", "Dvergr guests giving up on an open gate they didn't get through at night");
				CityGates.LetGo(village, character);
				return;
			}
			if (Time.time - gateHeldAt < VillageLife.GateHoldAgain)
			{
				return;
			}
			gateHeldAt = Time.time;
			if (CityGateParty.CalledFor(village, character, gateAt))
			{
				CityGates.Open(village, gateBy, character, false);
				return;
			}
			Wave();
			CityGateParty.NoteCall(character);
			CityGates.VikingWaved(village, gateBy, character, false);
		}

		/// <summary>
		/// Has it give up on the gate it's by, leaving it be for a while (see VillageLife.GateRetryAfter) and picking
		/// another at once
		/// </summary>
		/// <param name="why">Why, for the log</param>
		/// <param name="count">What it's counted as in the log</param>
		private void LeaveGateBe(string why, string count)
		{
			gateGiveUps++;
			gateGaveUpAt = Time.time;
			float wait = VillageLife.GateRetryAfter(gateGiveUps);
			gateLeftUntil[gateBy] = Time.time + wait;
			gateOpenAhead = false;
			atGateCall = false;
			nextGateLook = 0f;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + TestLog.Name(character) + ", heading in at night, gives up on the gate at " + Coords.Of(gateAt) + " for " + wait.ToString("F0") + "s - " + why);
			}
			TestLog.Count("City", count);
		}
	}
}
