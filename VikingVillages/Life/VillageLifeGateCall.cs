using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking passing through a gate at night (see CITIES.md's Gates), whatever job takes it there. Outside the
	/// walls heading somewhere inside them, it goes to the nearest gate with guards (see GateToEnter), and while that's
	/// closed, stands outside it, past the moat - or beside the drawbridge when it's on the stakes' strip between the
	/// walls and the moat (see CityGates.CallPoint) - and shouts and waves until the guards open it (see
	/// CityGates.VikingWaved). A Farmer working late, or the gate guard going out with them, inside heading out waves
	/// from inside a closed gate the same way. One finding the gate open waves too as it goes through, so it's held open
	/// for them (see HoldGateOpen). While an enemy outside the walls is near a gate, any viking heading out through it
	/// waits inside, open gate or not (see HeldInside), and one outside goes to a gate no such enemy keeps shut, or with
	/// one keeping them all shut on its way in, keeps off it rather than walk past it to a shut gate (see KeptOutBy)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often the viking looks whether it's shut out, how near its spot it calls from, how long after getting
		/// there it first calls and how long before it calls again, in seconds and meters
		/// </summary>
		internal const float GateLookInterval = 1f;
		internal const float GateCallReach = 1.5f;
		internal const float GateFirstCallMin = 1f;
		internal const float GateFirstCallMax = 3f;
		internal const float GateCallAgain = 20f;

		/// <summary>
		/// How near a closed gate a viking shut in walks before stopping to wait inside it, in meters - near enough that
		/// its walk to where it waits runs along the gate's road (see ShutInFrom)
		/// </summary>
		private const float GateWaitFrom = 20f;

		/// <summary>
		/// How long a viking that gave up on a gate - its walk to call there failed too far from it for the guards to see,
		/// they didn't open it, or it didn't get through it - leaves that gate be before trying it again, in seconds, and
		/// the longest it does after giving up time after time (see GateRetryAfter). It goes to another gate meanwhile, or
		/// with none left walks its own way, so its job and the stuck checks see the walk fail
		/// </summary>
		private const float GateCallRetry = 60f;
		internal const float GateCallRetryMost = 240f;

		/// <summary>
		/// How long after its first wave with the gate still shut a viking gives up on it for another, how long it's held
		/// open for one that doesn't get through before it gives up on it, and how often one on its way through an open
		/// gate waves so it stays open, in seconds
		/// </summary>
		internal const float GateCallMost = 90f;
		internal const float GateThroughMost = 60f;
		internal const float GateHoldAgain = 10f;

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
		/// How near where it calls from the viking has to get, in meters (see CityGates.CallReach), and since when it has
		/// stepped out from under the drawbridge, in Time.time seconds, or below 0 when it isn't (see StepClearOfBridge)
		/// </summary>
		private float gateCallReach = GateCallReach;
		private float gateStepSince = -1f;

		/// <summary>
		/// The index of the gate whose drawbridge the viking keeps clear of without calling there, or -1 for none, the
		/// spot it steps toward, when it next looks for one, until when it waits, and when the gate opened, in Time.time
		/// seconds, the last below 0 until it has (see UpdateClearOfBridge)
		/// </summary>
		private int bridgeGate = -1;
		private Vector3 bridgeClearSpot;
		private float nextBridgeLook;
		private float bridgeWaitUntil;
		private float bridgeOpenedAt = -1f;

		/// <summary>
		/// Whether the viking was outside the walls at night heading in at its last look, or inside heading out through a
		/// gate it's near, whether an enemy near the gate kept it shut for it then (see CityGates.KeepsGateShut), the enemy
		/// near the gates it watches as it waits outside, or null with none near it, and the enemy it last noted keeping
		/// off, so that's written to the log once
		/// </summary>
		private bool headingIn;
		private bool headingOut;
		private bool gateKeptShut;
		private Character gateEnemy;
		private Character keptOffNoted;

		/// <summary>
		/// The index of the gate the viking goes in through (see GateToEnter), or -1 for none, and of the one it's by on
		/// its way in or out
		/// </summary>
		private int gateIn = -1;
		private int gateBy = -1;

		/// <summary>
		/// When the viking last looked which gate to go in through and until when it keeps to the one it picked, in Time.time
		/// seconds, and how long it does, in seconds, so it doesn't run back and forth between two as the enemies near them
		/// move (see GateToEnter)
		/// </summary>
		private float gatePickedAt = float.NegativeInfinity;
		private float gatePickedUntil;
		private const float GatePickHold = 10f;

		/// <summary>
		/// Whether the gate the viking is by stood open near it at its last look
		/// </summary>
		private bool gateOpenAhead;

		/// <summary>
		/// When the viking last waved at a gate, since when it has waved at a shut one, and since when the one it's by has
		/// stood open for it, in Time.time seconds, the last two below 0 when they haven't
		/// </summary>
		private float gateWavedAt = float.NegativeInfinity;
		private float gateCallSince = -1f;
		private float gateOpenSince = -1f;

		/// <summary>
		/// Until when the viking leaves each gate be after giving up on it, by its index, in Time.time seconds, and how many
		/// times it has given up on one lately and when it last did (see LeaveGateBe) - counted from 0 again once it's been
		/// GateCallRetryMost since, when it isn't on its way in or out
		/// </summary>
		private readonly float[] gateLeftUntil = new float[CityLayout.MostGates];
		private int gateGiveUps;
		private float gateGaveUpAt = float.NegativeInfinity;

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
		/// up and waving every GateCallAgain seconds until the gate opens, and at once when an enemy stops keeping it shut
		/// for it - or keep off an enemy on its way there (see KeepOffEnemy), or one shut in wait and wave inside the gate
		/// rather than walk toward a spot outside them (see ShutInFrom). One running from danger waves as it runs, as soon
		/// as the guards can see it, and leaves its place at the gate for GateBackOff seconds when an enemy comes near (see
		/// DrivenFromGate). One whose walk to where it calls from fails too far from the gate for the guards to
		/// see gives up on that gate, its walk failing, and one the guards don't open it for goes to another (see
		/// LeaveGateBe)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot it's walking to</param>
		/// <param name="gaveUp">Set to true when it gave up its walk to call at the gate, which leaves moveFailed set</param>
		/// <returns>True while it's calling or waiting at the gate or keeping off an enemy, rather than walking to the spot,
		/// and when it gave up</returns>
		private bool CallAtGate(float dt, Vector3 target, out bool gaveUp)
		{
			gaveUp = false;
			if (Time.time >= nextGateLook)
			{
				nextGateLook = Time.time + GateLookInterval;
				int gateWas = gateBy;
				gateOpenAhead = false;
				gateBy = -1;
				gateShut = ShutOutFrom(target);
				gateShutIn = ShutInFrom(target);
				if (gateBy != gateWas)
				{
					atGateCall = false;
					atGateWait = false;
					nextGateCall = 0f;
					gateCallSince = -1f;
					gateOpenSince = -1f;
				}
				if (!headingIn && !headingOut && Time.time - gateGaveUpAt >= GateCallRetryMost)
				{
					gateGiveUps = 0;
				}
				bool keptShut = (gateBy >= 0 && CityGates.KeepsGateShut(village, CityBuilder.PlanOf(village.Zdo), gateBy, transform.position, headingIn) != null);
				if (gateKeptShut && !keptShut && lastGateRefusal != null)
				{
					nextGateCall = Time.time;
				}
				gateKeptShut = keptShut;
				if (keptShut)
				{
					gateCallSince = -1f;
				}
				if (gateOpenAhead && !keptShut)
				{
					HoldGateOpen();
				}
				else
				{
					gateOpenSince = -1f;
				}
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
				KeepOffEnemy(dt, keptOut);
				return(true);
			}
			keptOffNoted = null;
			if (!gateShut)
			{
				bool danger = (RunsFromDanger() || ai.m_targetCreature != null || ai.m_timeSinceHurt < AttackedTime);
				if (gateOpenAhead && gateOpenSince >= 0f && CityGates.WaitsForDeck(atGateCall, Time.time - gateOpenSince, danger))
				{
					mover = MoverFor("waiting for the drawbridge to come down");
					ai.StopMoving();
					Face(gateCallAt);
					return(true);
				}
				atGateCall = false;
				lastGateRefusal = null;
				return(false);
			}
			if (!atGateCall)
			{
				if (!GoStraight(dt, gateCallSpot, gateCallReach, RunsFromDanger() || OutsideCity()))
				{
					mover = MoverFor("walking to call at the gate");
					if (RunsFromDanger() && Time.time >= nextGateCall && Utils.DistanceXZ(transform.position, gateCallAt) <= CityGates.WaveReach)
					{
						WaveAtGate();
					}
					return(true);
				}
				float fromGate = Utils.DistanceXZ(transform.position, gateCallAt);
				if (GivesUpCalling(moveFailed, fromGate))
				{
					ai.StopMoving();
					gateShut = false;
					LeaveGateBe("its walk to call there stopped " + fromGate.ToString("F0") + "m from it, too far for the guards to see" + GateWalkNote(gateCallSpot), "Vikings shut out giving up their walk to call at a gate");
					gaveUp = true;
					return(true);
				}
				// It calls from where it got to, within sight of the guards, once it's clear of the drawbridge
				moveFailed = false;
				atGateCall = true;
				gateStepSince = -1f;
				if (Time.time >= nextGateCall)
				{
					nextGateCall = Time.time + CityGateParty.FirstCallAfter(CityGateParty.CallsAhead(village, humanoid, gateCallAt), Random.value);
				}
				Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, and calls at the gate at " + Coords.Of(gateCallAt));
			}
			if (DrivenFromGate())
			{
				atGateCall = false;
				backOffUntil = Time.time + GateBackOff;
				if (Time.time >= nextGateCall)
				{
					WaveAtGate();
				}
				TestLog.Count("City", "Vikings running from danger at night driven from a shut gate by an enemy");
				return(true);
			}
			if (StepClearOfBridge())
			{
				return(true);
			}
			mover = MoverFor("calling at the gate");
			ai.StopMoving();
			Face((gateEnemy != null && !gateEnemy.IsDead()) ? gateEnemy.transform.position : gateCallAt);
			if (Time.time >= nextGateCall)
			{
				if (gateCallSince >= 0f && Time.time - gateCallSince >= GateCallMost && gateGiveUps < CityBuilder.PlanOf(village.Zdo).Walls.Gates.Length - 1)
				{
					LeaveGateBe("the guards haven't opened it", "Vikings shut out leaving a gate that didn't open for another");
					nextGateLook = 0f;
					return(true);
				}
				if (CityGateParty.CalledFor(village, humanoid, gateCallAt))
				{
					// The other of its trader's party calls for them both
					nextGateCall = Time.time + CityGateParty.HearAgain;
					if (gateCallSince < 0f)
					{
						gateCallSince = Time.time;
					}
					return(true);
				}
				WaveAtGate();
			}
			return(true);
		}

		/// <summary>
		/// Has the viking wave at the closed gate it's by and shout to the guards to let it in, or out, for them to open it
		/// (see CityGates.VikingWaved)
		/// </summary>
		private void WaveAtGate()
		{
			CityGateParty.NoteCall(humanoid);
			nextGateCall = Time.time + GateCallAgain;
			gateWavedAt = Time.time;
			if (gateCallSince < 0f)
			{
				gateCallSince = Time.time;
			}
			VikingSpeech.Say(humanoid, LineMemory.ChooseFor(humanoid, (headingOut ? CityGates.LetMeOut : CityGates.LetMeIn)), VikingSpeech.CallTime, VikingSpeech.CallCull);
			VikingPoses.Emote(humanoid, "wave");
			string why = CityGates.VikingWaved(village, gateBy, humanoid, headingOut);
			string shut = (headingOut ? "Vikings shut in" : "Vikings shut out");
			TestLog.Count("City", shut + ((why == null) ? (headingOut ? " let out at a gate" : " let in at a gate") : " calling at a gate unanswered"));
			if (why != null && why != lastGateRefusal)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " calls at the gate at " + Coords.Of(gateCallAt) + (headingOut ? " to go out" : "") + ", but " + why);
			}
			lastGateRefusal = why;
		}

		/// <summary>
		/// Has the viking on its way through an open gate wave every GateHoldAgain seconds, so the gate is held open until
		/// it's through - giving up on the gate once it has stood open GateThroughMost without the viking getting through
		/// </summary>
		private void HoldGateOpen()
		{
			gateCallSince = -1f;
			if (gateOpenSince < 0f)
			{
				gateOpenSince = Time.time;
			}
			if (Time.time - gateOpenSince >= GateThroughMost)
			{
				LeaveGateBe("it hasn't got through it in " + GateThroughMost.ToString("F0") + "s", "Vikings giving up on an open gate they didn't get through at night");
				CityGates.LetGo(village, humanoid);
				return;
			}
			if (Time.time - gateWavedAt >= GateHoldAgain)
			{
				gateWavedAt = Time.time;
				if (!headingOut && CityGateParty.CalledFor(village, humanoid, gateCallAt))
				{
					// The other of its trader's party waves for them both
					CityGates.Open(village, gateBy, humanoid, false);
					return;
				}
				CityGateParty.NoteCall(humanoid);
				VikingPoses.Emote(humanoid, "wave");
				CityGates.VikingWaved(village, gateBy, humanoid, headingOut);
			}
		}

		/// <summary>
		/// Has the viking give up on the gate it's by, leaving it be for a while (see GateRetryAfter), or for
		/// RunInGateRetry seconds while it's running from danger
		/// </summary>
		/// <param name="why">Why, for the log</param>
		/// <param name="count">What it's counted as in the log</param>
		private void LeaveGateBe(string why, string count)
		{
			float wait = RunInGateRetry;
			if (!RunsFromDanger())
			{
				gateGiveUps++;
				gateGaveUpAt = Time.time;
				wait = GateRetryAfter(gateGiveUps);
			}
			if (gateBy >= 0)
			{
				gateLeftUntil[gateBy] = Time.time + wait;
			}
			gateCallSince = -1f;
			gateOpenSince = -1f;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + LogName() + ", heading " + (headingOut ? "out" : "in") + " at night, gives up on the gate at " + Coords.Of(gateCallAt) + " for " + wait.ToString("F0") + "s - " + why);
			}
			TestLog.Count("City", count);
		}

		/// <summary>
		/// Works out how long a viking leaves a gate it gave up on be - GateCallRetry, and twice as long each time more it
		/// gives up, up to GateCallRetryMost, so a gate doesn't open and close over and over for one
		/// that doesn't get through
		/// </summary>
		/// <param name="giveUps">How many times it has given up, this one included</param>
		/// <returns>How long, in seconds</returns>
		internal static float GateRetryAfter(int giveUps)
		{
			return(Mathf.Min(GateCallRetry * Mathf.Pow(2f, Mathf.Max(0, giveUps - 1)), GateCallRetryMost));
		}

		/// <summary>
		/// Picks the gate the viking goes in through at night, passing over one an enemy keeps shut for it while there's
		/// another (see CityGateWait.PickGate and CityGates.KeepsGateShut) - noting it so it keeps to it, for GatePickHold
		/// seconds at least unless it gives up on it
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="here">Where it stands, in the city's coordinates</param>
		/// <returns>The gate's index, or -1 while it leaves them all be</returns>
		private int GateToEnter(CityPlan plan, Vector2 here)
		{
			Vector2[] gates = plan.Walls.Gates;
			bool goingThere = (Time.time - gatePickedAt <= GatePickHold);
			gatePickedAt = Time.time;
			if (gateIn >= 0 && gateIn < gates.Length && Time.time < gatePickedUntil && !GateLeftBe(gateIn))
			{
				return(gateIn);
			}
			bool[] keptShut = new bool[gates.Length];
			for (int i = 0; i < gates.Length; i++)
			{
				keptShut[i] = (CityGates.KeepsGateShut(village, plan, i, transform.position, true) != null);
			}
			int was = gateIn;
			gateIn = CityGateWait.PickGate(gates, here, CityGates.Guarded(village, plan), GateLeftBe, was, keptShut);
			if (gateIn == was)
			{
				return(gateIn);
			}
			gatePickedUntil = Time.time + GatePickHold;
			// Only a gate it was going to a moment ago is one it turns from
			if (goingThere && gateIn >= 0 && was >= 0 && was < gates.Length && keptShut[was] && !GateLeftBe(was))
			{
				if (TestLog.On || Player.m_debugMode)
				{
					Character by = CityGates.KeepsGateShut(village, plan, was, transform.position, true);
					Plugin.Log.LogInfo("City: " + LogName() + ", heading in at night, turns from the gate at " + Coords.Of(CityGates.GateAt(village, plan, was)) + ", kept shut by " + TestLog.Name(by) + ", to the one at " + Coords.Of(CityGates.GateAt(village, plan, gateIn)));
				}
				TestLog.Count("City", "Vikings heading in at night turning from a gate an enemy keeps shut to another");
			}
			return(gateIn);
		}

		/// <summary>
		/// Checks whether the viking leaves a gate be, having given up on it lately (see LeaveGateBe)
		/// </summary>
		/// <param name="gate">The gate's index</param>
		/// <returns>True when it does</returns>
		private bool GateLeftBe(int gate)
		{
			return(Time.time < gateLeftUntil[gate]);
		}

		/// <summary>
		/// Has a viking outside its city's walls at night keep off an enemy on its way in (see KeptOutBy), or the one its AI
		/// is after when that's nearer - moving away from one that's after it or too near (see MovesAway), turning aside
		/// where the way back is blocked (see BackAway), and otherwise standing where it is watching the enemy. One running
		/// from danger with every way back blocked has moveFailed left set, so it counts as caught once the enemy is close
		/// (see Caught)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="enemy">The enemy</param>
		private void KeepOffEnemy(float dt, Character enemy)
		{
			atGateCall = false;
			if (enemy != keptOffNoted)
			{
				keptOffNoted = enemy;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " is shut out at night, and keeps off " + TestLog.Name(enemy) + ", " + Utils.DistanceXZ(enemy.transform.position, transform.position).ToString("F0") + "m from it on its way in");
				}
				TestLog.Count("City", "Vikings shut out keeping off an enemy on their way in");
			}
			Character danger = NearestDanger(enemy);
			if (danger == null)
			{
				ai.StopMoving();
				return;
			}
			bool runs = RunsFromDanger();
			float distance = Utils.DistanceXZ(danger.transform.position, transform.position);
			if (MovesAway(distance, IsAfterIt(danger), HasRangedAttack(danger), runs || Peaceful()))
			{
				if (BackAway(dt, danger))
				{
					mover = MoverFor("backing away from an enemy outside the walls");
					return;
				}
				moveFailed = runs;
			}
			mover = MoverFor("keeping off an enemy outside the walls");
			ai.StopMoving();
			Face(danger.transform.position);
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
		/// Checks whether a city's viking, or a traveler or trader visiting it, is shut out of the city at night, outside a
		/// raid - outside the walls, heading for a spot inside them, with the gate it goes in through (see GateToEnter)
		/// closed, or too far off for the guards to see it wave - and notes where it calls from (see
		/// CityGates.CallPoint), whether it's heading in at all (see headingIn), and whether that gate stands open near it
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <returns>True when it is</returns>
		private bool ShutOutFrom(Vector3 target)
		{
			headingIn = false;
			if (village == null || !village.IsCity() || !EnvMan.IsNight() || VillageRaids.On(village) || !(CityFolk.IsTownsfolk(nview.GetZDO()) || IsTraveler()))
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
			headingIn = true;
			int gate = GateToEnter(plan, here);
			if (gate < 0)
			{
				return(false);
			}
			gateBy = gate;
			gateCallAt = CityGates.GateAt(village, plan, gate);
			// An open gate farther off may close before it gets there, and isn't always the one its own way leads to
			if (!CityGates.Closed(gateCallAt) && Utils.DistanceXZ(transform.position, gateCallAt) <= CityGates.WaveReach)
			{
				gateOpenAhead = true;
				return(false);
			}
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gate], plan.StakesFrom, plan.MoatFrom, plan.MoatTo, here);
			gateCallSpot = new Vector3(anchor.x + call.x, level, anchor.z + call.y);
			gateCallReach = CityGates.CallReach(plan.Walls.Line, plan.MoatFrom, here);
			return(true);
		}

		/// <summary>
		/// Has a viking about to call at a shut gate step out from where its drawbridge comes down, where it would hold
		/// the gate shut (see CityGates.HeldBy) - like one whose walk stopped short of where it calls from - directly
		/// toward that spot, giving up on the gate after CityGates.StepClearMost seconds of it
		/// </summary>
		/// <returns>True while it steps out, or when it gave up</returns>
		private bool StepClearOfBridge()
		{
			bool stepping = StepFromBridge(gateBy, gateCallSpot, out bool gaveUp);
			if (gaveUp)
			{
				LeaveGateBe("it can't get out from under the drawbridge", "Vikings shut out giving up on a gate under its drawbridge");
				nextGateLook = 0f;
			}
			return(stepping || gaveUp);
		}

		/// <summary>
		/// Steps the viking out from where a shut gate's drawbridge comes down, directly toward a spot clear of it, for
		/// CityGates.StepClearMost seconds at most
		/// </summary>
		/// <param name="gate">The gate's index</param>
		/// <param name="spot">The spot</param>
		/// <param name="gaveUp">Set to true when it still isn't clear after that long</param>
		/// <returns>True while it steps out</returns>
		private bool StepFromBridge(int gate, Vector3 spot, out bool gaveUp)
		{
			gaveUp = false;
			if (!CityGates.UnderLanding(village, gate, humanoid))
			{
				gateStepSince = -1f;
				return(false);
			}
			if (gateStepSince < 0f)
			{
				gateStepSince = Time.time;
				TestLog.Count("City", "Vikings shut out stepping out from under a drawbridge");
			}
			if (Time.time - gateStepSince >= CityGates.StepClearMost)
			{
				gateStepSince = -1f;
				ai.StopMoving();
				gaveUp = true;
				return(false);
			}
			mover = MoverFor("stepping out from under the drawbridge");
			ai.MoveTowards(spot - transform.position, false);
			return(true);
		}

		/// <summary>
		/// Has a city's viking standing where a gate's drawbridge comes down, without calling there, step clear of it once
		/// that gate should open - like one running in through a raid, or walking home at night, whose path ends at the
		/// shut gate - and wait there until the gate has opened and its deck is down, so it doesn't hold the gate shut
		/// (see CityGates.HeldBy) or walk back under it. Until the gate should open it's left where it is, and one in a
		/// fight or with danger near is never stopped (see StandsClear)
		/// </summary>
		/// <returns>True while it steps clear or waits, so nothing else is done</returns>
		private bool UpdateClearOfBridge()
		{
			if (bridgeGate < 0 && Time.time < nextBridgeLook)
			{
				return(false);
			}
			if (village == null || !village.IsCity() || Shaking() || !StandsClear())
			{
				bridgeGate = -1;
				nextBridgeLook = Time.time + GateLookInterval;
				return(false);
			}
			if (Time.time >= nextBridgeLook)
			{
				nextBridgeLook = Time.time + GateLookInterval;
				LookAtBridge();
			}
			if (bridgeGate < 0)
			{
				return(false);
			}
			bool stepping = StepFromBridge(bridgeGate, bridgeClearSpot, out bool gaveUp);
			if (gaveUp || Time.time >= bridgeWaitUntil)
			{
				if (bridgeOpenedAt < 0f)
				{
					nextBridgeLook = Time.time + CityGates.BridgeWaitAgain;
				}
				bridgeGate = -1;
				return(false);
			}
			ResetStuck();
			if (!stepping)
			{
				mover = MoverFor("waiting clear of the drawbridge");
				ai.StopMoving();
				Face(CityGates.GateAt(village, CityBuilder.PlanOf(village.Zdo), bridgeGate));
			}
			return(true);
		}

		/// <summary>
		/// Looks for a gate about to open over the viking (see CityGates.OpeningOver), noting where it steps clear to, and
		/// while it waits for one, notes when that gate has opened, or no longer should
		/// </summary>
		private void LookAtBridge()
		{
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (bridgeGate >= 0)
			{
				if (bridgeOpenedAt < 0f && !CityGates.WaitsToOpen(village, plan, bridgeGate))
				{
					bridgeOpenedAt = Time.time;
					bridgeWaitUntil = Time.time + CityGates.BridgeFall;
				}
				return;
			}
			bridgeGate = CityGates.OpeningOver(village, humanoid);
			if (bridgeGate < 0)
			{
				return;
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			Vector2 clear = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[bridgeGate], plan.StakesFrom, plan.MoatFrom, plan.MoatTo, here);
			bridgeClearSpot = new Vector3(anchor.x + clear.x, transform.position.y, anchor.z + clear.y);
			bridgeWaitUntil = Time.time + CityGates.BridgeWaitMost;
			bridgeOpenedAt = -1f;
			gateStepSince = -1f;
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("City: " + TestLog.Name(humanoid, "F1") + " steps clear of the drawbridge about to come down at the gate at " + Coords.Of(CityGates.GateAt(village, plan, bridgeGate)));
			}
		}

		/// <summary>
		/// Checks whether the viking is out of danger enough to step clear of a drawbridge and wait for it to come down
		/// </summary>
		/// <returns>True when it can</returns>
		private bool StandsClear()
		{
			Character enemy = ai.m_targetCreature;
			float? distance = ((enemy != null) ? (float?)Utils.DistanceXZ(enemy.transform.position, transform.position) : null);
			return(StandsClear(distance, enemy != null && IsAfterIt(enemy), ai.m_timeSinceHurt < AttackedTime, RunsFromDanger()));
		}

		/// <summary>
		/// Works out whether a viking can step clear of a drawbridge and wait for it to come down - never one hurt lately,
		/// or with an enemy it would fight, and one running from an enemy only while that's far off and not after it
		/// </summary>
		/// <param name="enemy">How far its enemy is, in meters, or null with none</param>
		/// <param name="afterIt">Whether the enemy is after it</param>
		/// <param name="hurt">Whether it was hurt lately</param>
		/// <param name="runs">Whether it's running from danger</param>
		/// <returns>True when it can</returns>
		internal static bool StandsClear(float? enemy, bool afterIt, bool hurt, bool runs)
		{
			if (hurt)
			{
				return(false);
			}
			return(!enemy.HasValue || (runs && !afterIt && enemy.Value >= CityGates.WayClear));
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
		/// nearest gate, heading for a spot outside them, with an enemy near that gate keeping it in (see HeldInside), or
		/// for one that may go out at night - a Farmer working late, or the gate guard going out with one (see EscortJob) -
		/// with that gate closed - and notes where it waits (see CityGateWait.Spot), whether it's heading out through it
		/// (see headingOut), and whether the gate stands open near it
		/// </summary>
		/// <param name="target">The spot it's walking to</param>
		/// <returns>True when it is</returns>
		private bool ShutInFrom(Vector3 target)
		{
			headingOut = false;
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
			int gate = CityGateWait.GateFor(plan.Walls.Gates, plan.Walls.Gates.Length, here);
			if (gate < 0)
			{
				return(false);
			}
			Vector3 at = CityGates.GateAt(village, plan, gate);
			// Farther in, it walks the roads on toward the gate
			if (Utils.DistanceXZ(transform.position, at) > GateWaitFrom)
			{
				return(false);
			}
			gateHeldIn = HeldInside(plan, gate);
			if (!goesOut && !gateHeldIn)
			{
				return(false);
			}
			headingOut = goesOut;
			gateBy = gate;
			gateCallAt = at;
			if (!gateHeldIn && GateLeftBe(gate))
			{
				return(false);
			}
			if (!gateHeldIn && !CityGates.Closed(at))
			{
				gateOpenAhead = true;
				return(false);
			}
			Vector2 wait = CityGateWait.Spot(plan.Walls.Gates[gate], CityWatch.Inward(plan.Walls.Line, plan.Walls.Gates[gate]), nview.GetZDO().m_uid.GetHashCode());
			gateWaitSpot = new Vector3(anchor.x + wait.x, level, anchor.z + wait.y);
			return(true);
		}

		/// <summary>
		/// Has a city's viking shut in at night wait inside the gate rather than walk toward a spot outside the walls (see
		/// ShutInFrom) - walking to where it waits, then standing there facing the gate until no enemy near it keeps it in,
		/// waving and calling every GateCallAgain seconds for the guards to open it when it may go out at night
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True, as it's waiting at the gate rather than walking to the spot</returns>
		private bool WaitToGoOut(float dt)
		{
			atGateCall = false;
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
				if (Time.time >= nextGateCall)
				{
					nextGateCall = Time.time + Random.Range(GateFirstCallMin, GateFirstCallMax);
				}
				Plugin.Log.LogInfo("City: " + LogName() + " is shut in at night, and waits at the gate at " + Coords.Of(gateCallAt) + " to go out" + (gateHeldIn ? ", with " + TestLog.Name(CityGates.EnemyNearGate(village, CityBuilder.PlanOf(village.Zdo), gateBy, out float? _)) + " near it" : ""));
				TestLog.Count("City", (gateHeldIn ? "Vikings waiting inside at a gate to go out, an enemy near one" : "Vikings shut in waiting at a gate to go out"));
			}
			mover = MoverFor("waiting at the gate to go out");
			ai.StopMoving();
			Face(gateCallAt);
			if (headingOut && !gateHeldIn && !gateKeptShut && Time.time >= nextGateCall)
			{
				WaveAtGate();
			}
			return(true);
		}
	}
}
