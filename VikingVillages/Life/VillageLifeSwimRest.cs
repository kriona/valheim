using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The part of a viking's life that gets it across water without drowning - resting on the bank until it has the
	/// stamina for the swim ahead, which running there may have used up, turning down one too far for it, knowing in the
	/// water whether what it has left gets it across, and making for the nearest ground when it doesn't
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a swim has to start for the viking to rest before it, how high above the water it can stand and still
		/// look for one, and how far apart its way is looked at, in meters
		/// </summary>
		private const float BankReach = 6f;
		private const float BankHeight = 5f;
		private const float SwimLookStep = 2f;

		/// <summary>
		/// How far above the water its way can go and still be a swim rather than a bridge or dock over it, in meters, and
		/// how much shallower than its swim depth the game has it swimming (see Character.InLiquidSwimDepth)
		/// </summary>
		private const float SwimSurface = 0.2f;
		private const float SwimDepthMargin = 0.4f;

		/// <summary>
		/// How many points of its road past the one it's walking to the viking looks along for the end of a swim
		/// </summary>
		private const int SwimRoadPoints = 4;

		/// <summary>
		/// Seconds between looks for a swim ahead, the longest it rests before one, and how long after it sets off again
		/// before it looks for another
		/// </summary>
		private const float BankLookInterval = 0.5f;
		private const float BankRestMost = 40f;
		private const float BankSetOffTime = 10f;

		/// <summary>
		/// When the viking next looks for a swim ahead, until when it rests on the bank at the most, or below 0 while it
		/// isn't resting, both in Time.time seconds, and the stamina the swim it rests for takes
		/// </summary>
		private float nextBankLook;
		private float bankRestUntil = -1f;
		private float bankSwimCost;

		/// <summary>
		/// How near the end of its path has to be to where it's walking for the viking to turn down a swim on it, in
		/// meters, since right after it turns to somewhere new its path is still the one to where it was going before
		/// </summary>
		private const float SwimPathEnd = 4f;

		/// <summary>
		/// Why turning down a swim says nothing about the thing across it, for the log and the totals (see Avoid), and the
		/// frame the viking last gave up a walk at one in
		/// </summary>
		private const string SwimNotCounted = "a swim too far for the viking";
		private int swimRefusedFrame = -1;

		/// <summary>
		/// How long the viking leaves something alone when the swim to it is too far (see PassesOverForSwim), in seconds -
		/// longer than AvoidTime, since the swim stays as far until the viking sets off from elsewhere or eats for more
		/// stamina, and each look at it searches for a path
		/// </summary>
		private const float SwimAvoidTime = 300f;

		/// <summary>
		/// Whether the viking set out on a swim to ground across the water that its full stamina doesn't cover, since it's
		/// the only way home, and where to - while it has stamina left, it only makes for ground nearer there as it tires,
		/// so it doesn't turn back over and over (see OnlyOnward)
		/// </summary>
		private bool swimsAnyway;
		private Vector3 swimsAnywayTo;

		/// <summary>
		/// In how many sectors around it a viking in the water measures the way to the nearest ground, each taking a path
		/// search (see SpotsAround)
		/// </summary>
		private const int GroundSectors = 8;

		/// <summary>
		/// How far a viking tiring in a swim looks for ground it can stand on, in meters, seconds between checks whether
		/// it's tiring, and at least between looks for ground, and seconds between lines about finding none
		/// </summary>
		private const float TiredSearch = 32f;
		private const float TiredCheckInterval = 1f;
		private const float TiredRetryTime = 3f;
		private const float TiredLogInterval = 20f;

		/// <summary>
		/// Whether the viking is making for the nearest ground as it tires in a swim, where that is, when it next checks,
		/// when it next logs finding none, and until when it rests ashore at the most, or below 0 while it doesn't, in
		/// Time.time seconds
		/// </summary>
		private bool tiredSwim;
		private Vector3 tiredGround;
		private float nextTiredCheck;
		private float nextTiredLog;
		private float ashoreRestUntil = -1f;

		/// <summary>
		/// The ship the viking makes for as it tires in a swim, when that's nearer than any ground, with tiredGround on the
		/// water by its ladder, or null - and how far that ladder can drift before the viking turns to where it is now, in
		/// meters
		/// </summary>
		private Ship tiredShip;
		private const float LadderDrift = 1f;

		/// <summary>
		/// The ground the viking couldn't get to on the swim for ground it's on, like when a dock's pile holds it up, how
		/// near it other ground is left out too, in meters, and how much of it there can be before it gives up the swim
		/// </summary>
		private readonly List<Vector3> tiredFailed = new List<Vector3>();
		private const float TiredFailedReach = 8f;
		private const int TiredFailedMost = 3;

		/// <summary>
		/// How much shallower than the viking can stand in the water has to be for the waves not to lift it, in meters, how
		/// long it tries to stand up at the ground it swam for, in seconds, and how near that ground it stops moving, in
		/// meters
		/// </summary>
		private const float WaveRoom = 1f;
		private const float TiredStandTime = 3f;
		private const float TiredStandReach = 0.1f;

		/// <summary>
		/// Until when the viking tries to stand up at the ground it swam for, in Time.time seconds, or below 0 while it
		/// isn't there yet
		/// </summary>
		private float tiredStandUntil = -1f;

		/// <summary>
		/// Ends the viking's swim for ground, forgetting the ground it couldn't get to
		/// </summary>
		private void EndTiredSwim()
		{
			tiredSwim = false;
			tiredShip = null;
			tiredStandUntil = -1f;
			tiredFailed.Clear();
		}

		/// <summary>
		/// Ends the viking's rest on the bank, starting the check for standing about in water over, so the time it rested
		/// in the shallows doesn't count (see UpdateOutOfWater)
		/// </summary>
		private void EndBankRest()
		{
			if (bankRestUntil >= 0f)
			{
				bankRestUntil = -1f;
				wasInWater = false;
			}
		}

		/// <summary>
		/// Has the viking rest on the bank before a swim on its way until it has the stamina for it (see
		/// StaminaRules.RestsBeforeSwim), for BankRestMost seconds at the most - but not with danger near or on fire. On a
		/// job that takes it out of the village, or to repair a piece, it gives up the walk at a swim its full stamina
		/// doesn't cover (see TurnsDownSwim), and on any other walk, like the way home, it swims it all the same once it's
		/// rested
		/// </summary>
		/// <param name="target">Where it's walking to</param>
		/// <param name="gaveUp">Whether it gave up the walk, with moveFailed set</param>
		/// <returns>True while it rests, or when it gave up</returns>
		private bool RestBeforeSwim(Vector3 target, out bool gaveUp)
		{
			gaveUp = false;
			if (body == null || viking == null || !body.TiresSwimming() || humanoid.IsSwimming() || !viking.NoDangerNear() || humanoid.IsEncumbered() || humanoid.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning))
			{
				EndBankRest();
				// The points of its road can lie in the middle of a lake, so the swim goes on past each to the next
				if (swimsAnyway && road == Road.Travelling && roadLeg < travelRoad.Count && target == travelRoad.Points[roadLeg])
				{
					swimsAnywayTo = target;
				}
				// It's still on that swim while it makes for somewhere nearer its end than it is, or for ground as it tires
				swimsAnyway = (swimsAnyway && humanoid.IsSwimming() && (tiredSwim || Utils.DistanceXZ(target, swimsAnywayTo) < Utils.DistanceXZ(transform.position, swimsAnywayTo)));
				return(false);
			}
			if (bankRestUntil < 0f)
			{
				if (Time.time < nextBankLook)
				{
					return(false);
				}
				nextBankLook = Time.time + BankLookInterval;
				swimsAnyway = false;
				if (ZoneSystem.instance == null || transform.position.y > ZoneSystem.instance.m_waterLevel + BankHeight)
				{
					return(false);
				}
				float meters = SwimAhead(target);
				if (meters <= 0f)
				{
					return(false);
				}
				bankSwimCost = StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed);
				if (StaminaRules.SwimTooFar(bankSwimCost, body.MaxStamina()))
				{
					if (TurnsDownSwim(target))
					{
						ai.StopMoving();
						moveFailed = true;
						gaveUp = true;
						swimRefusedFrame = Time.frameCount;
						NoteSwimTurnedDown("gives up its walk to " + Coords.Of(target), meters, bankSwimCost);
						return(true);
					}
					swimsAnyway = (road == Road.Travelling || !HasToSwim(new Vector3(target.x, ZoneSystem.instance.m_waterLevel, target.z)));
					swimsAnywayTo = target;
				}
				if (!StaminaRules.RestsBeforeSwim(body.Stamina(), body.MaxStamina(), bankSwimCost))
				{
					return(false);
				}
				bankRestUntil = Time.time + BankRestMost;
				TestLog.Count("Travel", "rests on the bank before a swim");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Swim: " + LogName() + " rests on the bank at " + Coords.Of(transform.position) + " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina, before a swim of " + meters.ToString("F0") + "m that takes " + bankSwimCost.ToString("F0"));
				}
			}
			if (Time.time >= bankRestUntil || !StaminaRules.RestsBeforeSwim(body.Stamina(), body.MaxStamina(), bankSwimCost))
			{
				EndBankRest();
				nextBankLook = Time.time + BankSetOffTime;
				return(false);
			}
			mover = "resting before a swim";
			ai.StopMoving();
			ResetStuck();
			return(true);
		}

		/// <summary>
		/// Checks whether the viking turns down a swim too far for it on its way somewhere - on a job that takes it out of
		/// the village, to somewhere out there, and never on its way back into the village or along a road to another - or
		/// to a piece to repair, wherever it stands
		/// </summary>
		/// <param name="target">Where it's walking to</param>
		/// <returns>True when it does</returns>
		private bool TurnsDownSwim(Vector3 target)
		{
			if (!tickingJob || job == null || village == null || road != Road.None || (!(job is RepairJob) && (!job.Outing() || village.Contains(target))))
			{
				return(false);
			}
			return(Utils.DistanceXZ(ai.m_path[ai.m_path.Count - 1], target) <= SwimPathEnd);
		}

		/// <summary>
		/// Notes that the viking turned down a swim too far for it, in the log and the totals
		/// </summary>
		/// <param name="does">What it does about it, for the log</param>
		/// <param name="meters">How far it would have to be able to swim, in meters</param>
		/// <param name="cost">The stamina that takes</param>
		private void NoteSwimTurnedDown(string does, float meters, float cost)
		{
			TestLog.Count("Travel", "turned down a swim too far");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Swim: " + LogName() + " at " + Coords.Of(transform.position) + " " + does + " - it would swim " + meters.ToString("F0") + "m, taking " + cost.ToString("F0") + " stamina of the " + body.MaxStamina().ToString("F0") + " it can have");
			}
		}

		/// <summary>
		/// Has the viking leave something alone for SwimAvoidTime when getting to it takes a swim too far for it (see
		/// StaminaRules.LongestSwim) - out and back for something out in the water. The path there is only searched for
		/// when there's deep water straight between them, and a swim on a way around that is caught at the bank (see
		/// RestBeforeSwim)
		/// </summary>
		/// <param name="view">The thing, which it has a whole way to</param>
		/// <param name="stand">Where it stands to reach it</param>
		/// <returns>True when it leaves it alone</returns>
		private bool PassesOverForSwim(ZNetView view, Vector3 stand)
		{
			if (body == null || !body.TiresSwimming() || ZoneSystem.instance == null || Pathfinding.instance == null)
			{
				return(false);
			}
			if (SwimStraight(transform.position, stand) <= 0f || !SwimOnWay(transform.position, stand, out float meters))
			{
				return(false);
			}
			float cost = StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed);
			if (!StaminaRules.SwimTooFar(cost, body.MaxStamina()))
			{
				return(false);
			}
			NoteSwimTurnedDown("passes over " + Utils.GetPrefabName(view.gameObject) + " at " + Coords.Of(view.transform.position), meters, cost);
			Avoid(view, SwimAvoidTime, SwimNotCounted);
			return(true);
		}

		/// <summary>
		/// Measures the longest swim straight between two spots (see StaminaRules.LongestSwim), which takes no path search
		/// </summary>
		/// <param name="from">The first spot</param>
		/// <param name="to">The second spot</param>
		/// <returns>How far the viking would have to be able to swim, in meters, or 0 with no deep water between them</returns>
		private float SwimStraight(Vector3 from, Vector3 to)
		{
			from.y = ZoneSystem.instance.m_waterLevel;
			to.y = from.y;
			return(StaminaRules.LongestSwim(new List<Vector3> { from, to }, SwimLookStep, HasToSwim));
		}

		/// <summary>
		/// Measures the longest swim on the path the viking would walk between two spots (see StaminaRules.LongestSwim),
		/// which takes a path search
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it leads</param>
		/// <param name="meters">How far the viking has to be able to swim, in meters, or 0 when it walks all the way</param>
		/// <returns>False when there's no whole path</returns>
		private bool SwimOnWay(Vector3 from, Vector3 to, out float meters)
		{
			meters = 0f;
			List<Vector3> way = new List<Vector3>();
			if (!Pathfinding.instance.GetPath(from, to, way, Pathfinding.AgentType.Humanoid, true, false, true))
			{
				return(false);
			}
			meters = StaminaRules.LongestSwim(way, SwimLookStep, HasToSwim);
			return(true);
		}

		/// <summary>
		/// Gets the viking out of a swim it's too tired for, whatever it's doing or running from - with less than
		/// WaterTiredShare of its stamina left and that not enough to get across (see SwimsAcross), it drops what it's
		/// doing and swims for the ground it can stand on with the shortest swim to it, in the shallows or on the shore
		/// (see FindStandingGround), or for a ship's ladder when that's a shorter swim, climbing aboard to rest (see
		/// ClimbToRest). Once it can stand, it wades on until the waves can't lift it (see StaminaRules.NextTiredStep). When
		/// it can't get there or can't stand up there, it makes for other ground or another ship at once, until
		/// TiredFailedMost have failed. Ashore, it drops what holds it back (see ShedsLoad) and rests (see RestAshore)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it swims for ground or rests there, so the AI's own update is skipped</returns>
		private bool UpdateTiredSwim(float dt)
		{
			if (attachPoint != null || body == null || !body.TiresSwimming())
			{
				EndTiredSwim();
				if (ashoreRestUntil >= 0f && attachPoint != null && body != null)
				{
					NoteRestEnded("seated or in bed");
				}
				ashoreRestUntil = -1f;
				return(false);
			}
			if (ashoreRestUntil >= 0f)
			{
				return(RestAshore());
			}
			if (!tiredSwim)
			{
				if (!humanoid.IsSwimming() || Time.time < nextTiredCheck)
				{
					return(false);
				}
				nextTiredCheck = Time.time + TiredCheckInterval;
				if (body.Stamina() >= body.MaxStamina() * WaterTiredShare || SwimsAcross())
				{
					return(false);
				}
				nextTiredCheck = Time.time + TiredRetryTime;
				if (!PickTiredGround())
				{
					return(false);
				}
				if (job is LootJob looting)
				{
					looting.LeaveGraveTiring();
				}
				Interrupt("tiring in the water");
				tiredSwim = true;
				ResetStuck();
			}
			// Unity's null check also finds a ship that was destroyed, while the reference is only null with no ship picked
			if (!ReferenceEquals(tiredShip, null))
			{
				if (tiredShip == null || UnderWay(tiredShip))
				{
					nextTiredCheck = Time.time + TiredRetryTime;
					if (!PickTiredGround())
					{
						EndTiredSwim();
						return(false);
					}
					ResetStuck();
				}
				else if (AtLadder(tiredShip))
				{
					ClimbToRest(tiredShip);
					return(true);
				}
				else
				{
					Vector3 ladder = ByLadder(tiredShip);
					if (Utils.DistanceXZ(ladder, tiredGround) > LadderDrift)
					{
						tiredGround = ladder;
					}
				}
			}
			bool standing = !humanoid.IsSwimming();
			if (standing && (tiredShip != null || TiredStep(true, false) == StaminaRules.TiredStep.Rest))
			{
				return(BeginRestAshore());
			}
			mover = (standing ? "wading ashore, tired" : ((tiredShip != null) ? "swimming for a boat, tired" : "swimming for ground, tired"));
			if (!Go(dt, tiredGround, 0.5f, false))
			{
				return(true);
			}
			if (moveFailed)
			{
				moveFailed = false;
				if (standing)
				{
					return(BeginRestAshore());
				}
				TestLog.Count("Troubles", "couldn't get to the ground it swam for tiring");
				if (TriesOtherGround())
				{
					return(true);
				}
				NoteTiredSwimEnded("gave up on getting to ground, with no rest");
				EndTiredSwim();
				return(false);
			}
			if (tiredShip != null)
			{
				ClimbToRest(tiredShip);
				return(true);
			}
			if (tiredStandUntil < 0f)
			{
				tiredStandUntil = Time.time + TiredStandTime;
			}
			StaminaRules.TiredStep next = TiredStep(standing, true);
			if (next == StaminaRules.TiredStep.Rest)
			{
				return(BeginRestAshore());
			}
			if (next == StaminaRules.TiredStep.CantStand)
			{
				NoteTiredSwimEnded("couldn't stand there, with no rest");
				if (TriesOtherGround())
				{
					return(true);
				}
				EndTiredSwim();
				return(false);
			}
			// A walk counts as there up to ArriveReach off, which can be short of where the viking can stand
			if (Utils.DistanceXZ(transform.position, tiredGround) > TiredStandReach)
			{
				Vector3 toward = tiredGround - transform.position;
				toward.y = 0f;
				ai.MoveTowards(toward, false);
			}
			return(true);
		}

		/// <summary>
		/// Works out what the viking does next on its swim for ground (see StaminaRules.NextTiredStep)
		/// </summary>
		/// <param name="standing">Whether it stands rather than swims</param>
		/// <param name="arrived">Whether it's at the ground it swam for, seen from above</param>
		/// <returns>What it does</returns>
		private StaminaRules.TiredStep TiredStep(bool standing, bool arrived)
		{
			float water = ZoneSystem.instance.m_waterLevel;
			bool clearOfWaves = (water - transform.position.y <= humanoid.m_swimDepth - SwimDepthMargin - WaveRoom);
			bool deck = (tiredGround.y > water + SwimSurface && HasToSwim(new Vector3(tiredGround.x, water, tiredGround.z)));
			return(StaminaRules.NextTiredStep(standing, clearOfWaves, AttackedOrBurning(), arrived, deck, tiredStandUntil >= 0f && Time.time >= tiredStandUntil));
		}

		/// <summary>
		/// Leaves out the ground the viking couldn't get to or stand up at, and has it make for other ground or a ship,
		/// until TiredFailedMost have failed
		/// </summary>
		/// <returns>False when it gives up, or there's no other</returns>
		private bool TriesOtherGround()
		{
			nextTiredCheck = Time.time + TiredRetryTime;
			tiredFailed.Add(tiredGround);
			if (tiredFailed.Count >= TiredFailedMost || !PickTiredGround())
			{
				return(false);
			}
			ResetStuck();
			return(true);
		}

		/// <summary>
		/// Ends the viking's swim for ground where it stands and has it rest there, dropping what holds it back first
		/// </summary>
		/// <returns>True while it rests</returns>
		private bool BeginRestAshore()
		{
			NoteTiredSwimEnded("stood up and begins resting");
			EndTiredSwim();
			moveFailed = false;
			nextBankLook = 0f;
			if (ShedsLoad())
			{
				ShedLoad("a swim");
			}
			ashoreRestUntil = Time.time + BankRestMost;
			return(RestAshore());
		}

		/// <summary>
		/// Checks whether an enemy is after the viking, it was hurt in the last AttackedTime seconds or it's on fire, when
		/// it doesn't rest ashore
		/// </summary>
		/// <returns>True when any of them holds</returns>
		private bool AttackedOrBurning()
		{
			return(ai.m_targetCreature != null || ai.m_timeSinceHurt < AttackedTime || humanoid.GetSEMan().HaveStatusEffect(SEMan.s_statusEffectBurning));
		}

		/// <summary>
		/// Gets the spot on the water by a ship's ladder nearest the viking
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>The spot</returns>
		private Vector3 ByLadder(Ship ship)
		{
			Vector3 ladder = VikingBoat.LadderOf(ship, transform.position);
			ladder.y = ZoneSystem.instance.m_waterLevel;
			return(ladder);
		}

		/// <summary>
		/// Checks whether the viking is near enough to a ship's ladder to climb it, or stands on the ship already
		/// </summary>
		/// <param name="ship">The ship</param>
		/// <returns>True when it is</returns>
		private bool AtLadder(Ship ship)
		{
			return(humanoid.GetStandingOnShip() == ship || Vector3.Distance(VikingBoat.LadderOf(ship, transform.position), transform.position) < ClimbReach);
		}

		/// <summary>
		/// Climbs onto the ship the viking swam to as it tired, to rest on its deck (see RidePassenger), dropping what
		/// holds it back, since no stamina comes back while it's held back by its load
		/// </summary>
		/// <param name="ship">The ship</param>
		private void ClimbToRest(Ship ship)
		{
			EndTiredSwim();
			moveFailed = false;
			nextBankLook = 0f;
			BoardAsPassenger(nview.GetZDO(), ship, true);
			if (ShedsLoad())
			{
				ShedLoad("a swim");
			}
		}

		/// <summary>
		/// Picks the ground or ship the viking makes for as it tires (see FindStandingGround), noting it in the log and the
		/// totals, or that there's none
		/// </summary>
		/// <returns>False when there's none</returns>
		private bool PickTiredGround()
		{
			if (!FindStandingGround(out tiredGround, out float meters, out tiredShip))
			{
				NoteNoGround();
				return(false);
			}
			tiredStandUntil = -1f;
			TestLog.Count("Troubles", ((tiredShip != null) ? "swam for a boat tiring" : "swam for ground tiring"));
			if (TestLog.On || Player.m_debugMode)
			{
				string what = ((tiredShip != null) ? "the " + Utils.GetPrefabName(tiredShip.gameObject) : "ground");
				string failed = ((tiredFailed.Count > 0) ? ", after it couldn't get to or stand at " + Coords.Of(tiredFailed[tiredFailed.Count - 1]) + "," : "");
				Plugin.Log.LogInfo("Swim: " + LogName() + " tires at " + Coords.Of(transform.position) + " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina" + SwimLeftNote() + ", so it swims for " + what + failed + " at " + Coords.Of(tiredGround) + ", " + Utils.DistanceXZ(transform.position, tiredGround).ToString("F0") + "m off, " + ((meters >= 0f) ? "a swim of " + meters.ToString("F0") + "m" : "with no whole path to it") + " - " + LogDoing());
			}
			return(true);
		}

		/// <summary>
		/// Rests the viking where it came ashore from a swim it tired in, until it has all its stamina back or
		/// BankRestMost seconds are up - not with an enemy after it, hurt in the last AttackedTime seconds, on fire, or
		/// still held back by its load, when no stamina comes back
		/// </summary>
		/// <returns>True while it rests</returns>
		private bool RestAshore()
		{
			bool attacked = AttackedOrBurning();
			if (attacked || Time.time >= ashoreRestUntil || body.Stamina() >= body.MaxStamina() || humanoid.IsSwimming() || humanoid.IsEncumbered())
			{
				NoteRestEnded(attacked ? "attacked" : (humanoid.IsSwimming() ? "swimming" : (humanoid.IsEncumbered() ? "overloaded" : ((body.Stamina() >= body.MaxStamina()) ? "full stamina" : "time up"))));
				ashoreRestUntil = -1f;
				wasInWater = false;
				return(false);
			}
			mover = "resting after a swim";
			ai.StopMoving();
			ResetStuck();
			return(true);
		}

		/// <summary>
		/// Notes in the log and the totals how the viking's swim for ground as it tired ended, with how long ago it was
		/// last in water deep enough to swim in, since it counts as swimming for half a second after (see
		/// Character.IsSwimming)
		/// </summary>
		/// <param name="how">How it ended</param>
		private void NoteTiredSwimEnded(string how)
		{
			TestLog.Count("Swims for ground ended, by how", how);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Swim: " + LogName() + " ends its swim for ground at " + Coords.Of(transform.position, "F1") + " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina - " + how + ", last in deep water " + humanoid.m_swimTimer.ToString("F2") + "s ago - " + LogDoing());
			}
		}

		/// <summary>
		/// Notes in the log and the totals why the viking's rest ashore ended (see RestAshore), and how long it rested -
		/// called before ashoreRestUntil is cleared
		/// </summary>
		/// <param name="why">Why it ended</param>
		private void NoteRestEnded(string why)
		{
			TestLog.Count("Rests ashore after tiring ended, by why", why);
			if (TestLog.On || Player.m_debugMode)
			{
				float rested = BankRestMost - (ashoreRestUntil - Time.time);
				Plugin.Log.LogInfo("Swim: " + LogName() + " ends its rest ashore at " + Coords.Of(transform.position, "F1") + " after " + rested.ToString("F1") + "s with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina - " + why + " - " + LogDoing());
			}
		}

		/// <summary>
		/// Notes that the viking found no ground to stand on as it tired in a swim, at most every TiredLogInterval
		/// seconds
		/// </summary>
		private void NoteNoGround()
		{
			if (Time.time < nextTiredLog)
			{
				return;
			}
			nextTiredLog = Time.time + TiredLogInterval;
			TestLog.Count("Troubles", "found no ground to stand on tiring in a swim");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Swim: " + LogName() + " tires at " + Coords.Of(transform.position) + " with " + body.Stamina().ToString("F0") + " of " + body.MaxStamina().ToString("F0") + " stamina" + SwimLeftNote() + ", and finds no ground to stand on within " + TiredSearch.ToString("F0") + "m" + (OnlyOnward() ? " nearer where it's going" : "") + ((tiredFailed.Count > 0) ? " but by the ground at " + Coords.Of(tiredFailed[tiredFailed.Count - 1]) + ", which it couldn't get to or stand at" : "") + ", so it swims on - " + LogDoing());
			}
		}

		/// <summary>
		/// Checks whether the viking only makes for ground nearer where it's going as it tires - on a swim it set out on
		/// though its full stamina doesn't cover it, while it has any left. With none it's drowning, so any ground will do
		/// </summary>
		/// <returns>True when it does</returns>
		private bool OnlyOnward()
		{
			return(swimsAnyway && body.Stamina() > 0f);
		}

		/// <summary>
		/// Finds the ground within TiredSearch of the viking with the shortest swim to it, going by the way there, since a
		/// dock can stand between it and the nearest - dry or under water shallow enough that the waves don't lift it, or
		/// deeper ground it can stand on when it has no way to that or not the stamina (see StaminaRules.SettlesForDeeper),
		/// outside the pens, away from ground it couldn't get to or stand at (see tiredFailed), and only nearer where it's
		/// going on a swim it doesn't turn back on (see OnlyOnward) - or the deck of a dock within TiredSearch, up the
		/// stairs at its end, or the ship within TiredSearch, not under way, whose ladder is a shorter swim. Measures
		/// the swim to one spot a sector at the most for each depth looked for (see SpotsAround), and to each ship
		/// </summary>
		/// <param name="ground">The spot found, on the water by its ladder for a ship</param>
		/// <param name="meters">How long the swim there is, in meters, or below 0 when it's the nearest with no whole path</param>
		/// <param name="ship">The ship found, or null when it's ground</param>
		/// <returns>False when there's none</returns>
		private bool FindStandingGround(out Vector3 ground, out float meters, out Ship ship)
		{
			ground = Vector3.zero;
			meters = -1f;
			ship = null;
			if (Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			bool onward = OnlyOnward();
			float toGo = Utils.DistanceXZ(transform.position, swimsAnywayTo);
			float room = WaveRoom;
			SpotCheck standable = (Vector3 point, out Vector3 valid) =>
			{
				valid = Vector3.zero;
				if (onward && Utils.DistanceXZ(point, swimsAnywayTo) >= toGo)
				{
					return(false);
				}
				// The navmesh lies on the water's surface over the shallows
				point.y = water;
				if (!ZoneSystem.instance.GetGroundHeight(point, out float height) || TooDeep(point, room))
				{
					return(false);
				}
				point.y = Mathf.Max(water, height);
				if (!NavmeshPoints.FindValidPoint(out valid, point, WaterExitStep / 2f, Pathfinding.AgentType.Humanoid) || TooDeep(valid, room) || Village.FencedIn(valid))
				{
					return(false);
				}
				Vector3 spot = valid;
				return(!tiredFailed.Exists((Vector3 failed) => Utils.DistanceXZ(failed, spot) < TiredFailedReach));
			};
			List<Vector3> spots = SpotsAround(TiredSearch, standable, out List<float> straight);
			int best = StaminaRules.ShortestSwim(straight, (int i) => SwimTo(spots[i], onward, toGo, out _), out float shortest);
			if (best >= 0)
			{
				ground = spots[best];
				meters = shortest;
			}
			bool covered = (meters >= 0f && body.Stamina() >= StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed));
			if (!covered)
			{
				room = 0f;
				List<Vector3> deeper = SpotsAround(TiredSearch, standable, out List<float> deeperStraight);
				int bestDeeper = StaminaRules.ShortestSwim(deeperStraight, (int i) => SwimTo(deeper[i], onward, toGo, out _), out float shortestDeeper);
				if (StaminaRules.SettlesForDeeper(meters, ((bestDeeper >= 0) ? shortestDeeper : -1f), covered, SwimLookStep))
				{
					ground = deeper[bestDeeper];
					meters = shortestDeeper;
				}
				if (spots.Count == 0)
				{
					spots = deeper;
				}
			}
			if (VillageDocks.FindClimbOut(transform.position, TiredSearch, out Vector3 deck) && (meters < 0f || Utils.DistanceXZ(transform.position, deck) < meters) && (!onward || Utils.DistanceXZ(deck, swimsAnywayTo) < toGo) && !tiredFailed.Exists((Vector3 failed) => Utils.DistanceXZ(failed, deck) < TiredFailedReach))
			{
				float climb = SwimTo(deck, onward, toGo, out Vector3? start);
				NoteDeckWeighed(deck, climb, start);
				if (climb >= 0f && (meters < 0f || climb < meters))
				{
					ground = deck;
					meters = climb;
				}
			}
			foreach (Ship other in VikingBoat.Ships())
			{
				ZNetView view = other.GetComponent<ZNetView>();
				if (view == null || !view.IsValid() || UnderWay(other))
				{
					continue;
				}
				Vector3 ladder = ByLadder(other);
				float away = Utils.DistanceXZ(transform.position, ladder);
				if (away > TiredSearch || (meters >= 0f && away >= meters) || (onward && Utils.DistanceXZ(ladder, swimsAnywayTo) >= toGo) || tiredFailed.Exists((Vector3 failed) => Utils.DistanceXZ(failed, ladder) < TiredFailedReach))
				{
					continue;
				}
				// Right by the ladder already, there may be no path to it
				float swim = ((away < ClimbReach) ? away : SwimTo(ladder, onward, toGo, out _));
				if (swim >= 0f && (meters < 0f || swim < meters))
				{
					ground = ladder;
					meters = swim;
					ship = other;
				}
			}
			if (meters >= 0f)
			{
				return(true);
			}
			if (onward || spots.Count == 0)
			{
				return(false);
			}
			ground = spots[0];
			return(true);
		}

		/// <summary>
		/// Notes in the log and the totals what the viking made of climbing out by a dock's stairs as it tires - how long
		/// the swim is or that there's no way up, where its path starts and how many of the dock's water stairs stand
		/// </summary>
		/// <param name="deck">Where the stairs come out on the deck (see VillageDocks.ClimbOut)</param>
		/// <param name="meters">How long the swim there is, in meters, or below 0 with no way up</param>
		/// <param name="start">Where its path there starts, or null when there's no whole path</param>
		private void NoteDeckWeighed(Vector3 deck, float meters, Vector3? start)
		{
			TestLog.Count("Docks' stairs weighed by tired swimmers", ((meters >= 0f) ? "a way up" : (start.HasValue ? "no way up from where its path starts" : "no whole path")));
			if (TestLog.On || Player.m_debugMode)
			{
				VillageDocks.CountWaterStairs(deck, out int standing, out int built);
				Plugin.Log.LogInfo("Swim: " + LogName() + " at " + Coords.Of(transform.position, "F1") + " weighs the stairs to the dock at " + Coords.Of(deck, "F1") + " - " + ((meters >= 0f) ? "a swim of " + meters.ToString("F0") + "m" : "no way up") + ", " + (start.HasValue ? "its path starting at " + Coords.Of(start.Value, "F1") : "with no whole path there") + ", " + standing + " of its " + built + " stairs into the water standing");
			}
		}

		/// <summary>
		/// Checks whether the viking can make for a point around it
		/// </summary>
		/// <param name="point">The point, at the viking's own height</param>
		/// <param name="valid">The spot on the navmesh there that it would make for</param>
		/// <returns>True when it can</returns>
		private delegate bool SpotCheck(Vector3 point, out Vector3 valid);

		/// <summary>
		/// Finds the nearest spot in each of GroundSectors sectors around the viking that passes a check, in rings
		/// WaterExitStep apart, so few enough are left to search a path to each
		/// </summary>
		/// <param name="search">How far it looks, in meters</param>
		/// <param name="check">Checks a point</param>
		/// <param name="straight">How far each spot is in a straight line, in meters</param>
		/// <returns>The spots, nearest first</returns>
		private List<Vector3> SpotsAround(float search, SpotCheck check, out List<float> straight)
		{
			List<Vector3> spots = new List<Vector3>();
			straight = new List<float>();
			bool[] found = new bool[GroundSectors];
			for (float distance = WaterExitStep; distance <= search; distance += WaterExitStep)
			{
				for (int i = 0; i < WaterExitDirections; i++)
				{
					int sector = i * GroundSectors / WaterExitDirections;
					if (!found[sector] && check(transform.position + Quaternion.Euler(0f, i * 360f / WaterExitDirections, 0f) * Vector3.forward * distance, out Vector3 valid))
					{
						found[sector] = true;
						spots.Add(valid);
						straight.Add(distance);
					}
				}
			}
			return(spots);
		}

		/// <summary>
		/// Measures the swim to a spot along the path there, up to the first ground on it the viking can stand on. A path
		/// that starts on a deck out of its reach (see StartsOnDeckOutOfReach) is no way up onto a deck, and to anywhere
		/// else the viking swims along under it, so it's measured by the ground alone
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="onward">Whether that ground has to be nearer where it's going (see OnlyOnward)</param>
		/// <param name="toGo">How far it is from where it's going, in meters</param>
		/// <param name="start">Set to where the path starts, or null when there's no whole path</param>
		/// <returns>How long the swim is, in meters, or below 0 when there's no whole path, it leads back ashore first or
		/// the viking can't get onto the deck it starts on</returns>
		private float SwimTo(Vector3 spot, bool onward, float toGo, out Vector3? start)
		{
			start = null;
			List<Vector3> path = new List<Vector3>();
			if (!Pathfinding.instance.GetPath(transform.position, spot, path, Pathfinding.AgentType.Humanoid, true, false, true))
			{
				return(-1f);
			}
			if (path.Count > 0)
			{
				start = path[0];
			}
			System.Func<Vector3, bool> deep = HasToSwim;
			if (StartsOnDeckOutOfReach(path))
			{
				if (LiesOnDeck(spot))
				{
					return(-1f);
				}
				float water = ZoneSystem.instance.m_waterLevel;
				deep = (Vector3 at) => HasToSwim(new Vector3(at.x, water, at.z));
			}
			List<Vector3> way = new List<Vector3> { transform.position };
			way.AddRange(path);
			float meters = StaminaRules.SwimAhead(way, SwimLookStep, BankReach, deep, out _);
			if (onward)
			{
				// Counting ground no nearer as water makes the swim longer when the path comes ashore there first
				float past = StaminaRules.SwimAhead(way, SwimLookStep, BankReach, (Vector3 at) => deep(at) || Utils.DistanceXZ(at, swimsAnywayTo) >= toGo, out _);
				if (past > meters + 0.01f)
				{
					return(-1f);
				}
			}
			return(meters);
		}

		/// <summary>
		/// Checks whether the viking, swimming somewhere, has the stamina left to get across. About to wade ashore (see
		/// WadesAshore), it needs enough for BankReach meters all the same, so one held up short of the ground still makes
		/// for other ground before it drowns
		/// </summary>
		/// <returns>True when it does, false when it doesn't or isn't on its way anywhere</returns>
		private bool SwimsAcross()
		{
			if (humanoid.m_moveDir.magnitude < 0.1f)
			{
				return(false);
			}
			float meters = SwimLeft();
			if (meters <= 0f)
			{
				if (!WadesAshore())
				{
					return(false);
				}
				meters = BankReach;
			}
			return(body.Stamina() >= StaminaRules.SwimCost(meters, body.SwimDrain(), humanoid.m_swimSpeed));
		}

		/// <summary>
		/// Measures the swim left on the viking's way wherever it's going (see SwimAhead)
		/// </summary>
		/// <returns>How far it has to be able to swim, in meters, or 0 when its way starts with no swim or it has none
		/// </returns>
		private float SwimLeft()
		{
			return(SwimAhead((road == Road.Travelling && roadLeg < travelRoad.Count) ? travelRoad.Points[roadLeg] : transform.position));
		}

		/// <summary>
		/// Checks whether the viking's path comes ashore within SwimLookStep of it, onto ground it can stand on (see
		/// StaminaRules.ComesAshore) - going by the ground alone, since a path up onto a dock or a bridge climbs out of
		/// the water over ground too deep to stand on
		/// </summary>
		/// <returns>True when it does, false with no path</returns>
		private bool WadesAshore()
		{
			if (ai.m_path == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			List<Vector3> way = new List<Vector3> { transform.position };
			way.AddRange(ai.m_path);
			return(StaminaRules.ComesAshore(way, SwimLookStep, BankReach, (Vector3 at) => HasToSwim(new Vector3(at.x, water, at.z))));
		}

		/// <summary>
		/// Describes the swim left on the viking's way as it tires, for the log
		/// </summary>
		/// <returns>The description, starting with a comma</returns>
		private string SwimLeftNote()
		{
			if (ai.m_path == null || ai.m_path.Count == 0)
			{
				return(", with no path to measure the swim ahead on");
			}
			return(", " + SwimLeft().ToString("F1") + "m to swim ahead on its path" + (WadesAshore() ? ", which comes ashore" : "") + ((humanoid.m_moveDir.magnitude < 0.1f) ? ", standing still" : ""));
		}

		/// <summary>
		/// Measures the swim the viking's way starts with, within BankReach of it - along the path it's walking, and on
		/// along its road when that's where the path leads, since a point of its road can lie in the middle of a lake. Off
		/// a road, a path that ends out in the water counts out and back (see StaminaRules.SwimToCover)
		/// </summary>
		/// <param name="target">Where it's walking to</param>
		/// <returns>How far it has to be able to swim, in meters, or 0 when there's no swim</returns>
		private float SwimAhead(Vector3 target)
		{
			if (ai.m_path == null || ai.m_path.Count == 0 || ZoneSystem.instance == null)
			{
				return(0f);
			}
			List<Vector3> way = new List<Vector3> { transform.position };
			way.AddRange(ai.m_path);
			if (road == Road.Travelling && roadLeg < travelRoad.Count && target == travelRoad.Points[roadLeg])
			{
				for (int i = roadLeg + 1; i < travelRoad.Count && i <= roadLeg + SwimRoadPoints && travelRoad.LegTo(i) == TravelLeg.Foot; i++)
				{
					Vector3 point = travelRoad.Points[i];
					point.y = ZoneSystem.instance.m_waterLevel;
					way.Add(point);
				}
			}
			float meters = StaminaRules.SwimAhead(way, SwimLookStep, BankReach, HasToSwim, out bool endsInWater);
			return(StaminaRules.SwimToCover(meters, endsInWater && road != Road.Travelling));
		}

		/// <summary>
		/// Checks whether the viking has to swim at a spot on its way - over ground too deep to wade, with the way down at
		/// the water - by the world's plan where the ground isn't loaded
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>True when it has to</returns>
		private bool HasToSwim(Vector3 spot)
		{
			return(TooDeep(spot, 0f));
		}

		/// <summary>
		/// Checks whether the water at a spot is too deep to stand in with some room left for waves, going by the ground
		/// and the way down at the water (see HasToSwim)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="room">How much shallower than the viking can stand in it has to be, in meters</param>
		/// <returns>True when it is</returns>
		private bool TooDeep(Vector3 spot, float room)
		{
			float water = ZoneSystem.instance.m_waterLevel;
			if (spot.y > water + SwimSurface)
			{
				return(false);
			}
			if (!ZoneSystem.instance.GetGroundHeight(spot, out float ground))
			{
				if (WorldGenerator.instance == null)
				{
					return(false);
				}
				ground = WorldGenerator.instance.GetHeight(spot.x, spot.z);
			}
			return(water - ground > humanoid.m_swimDepth - SwimDepthMargin - room);
		}
	}
}
