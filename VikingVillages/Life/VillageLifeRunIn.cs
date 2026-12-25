using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking caught outside the walls at night, outside a raid, running in from danger - a PC viking from a
	/// fight (see UpdateFlee) and an NPC viking before it shelters in a house (see MoveToShelter). It runs for the gate it
	/// goes in through (see CallAtGate), backs off from an enemy it can't get past, and tries again, fighting only once
	/// it's caught (see Caught)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a viking running in backs off from an enemy before it tries for the gates again - after its way in
		/// failed or it was held up, and after an enemy came for it as it called at a shut gate - and how long it leaves a
		/// gate it found no way in through be, in seconds
		/// </summary>
		private const float WayInRetry = 5f;
		private const float GateBackOff = 3f;
		private const float RunInGateRetry = 20f;

		/// <summary>
		/// How long a viking running in stands still with an enemy near before it backs off from it, in seconds, and how
		/// far it has to get to count as moving, in meters
		/// </summary>
		private const float RunInStill = 4f;
		private const float RunInMove = 1f;

		/// <summary>
		/// How near an enemy that isn't after the viking comes before the viking backs off from calling at a shut gate, in
		/// meters
		/// </summary>
		internal const float GateStandOff = 10f;

		/// <summary>
		/// Whether the viking is running in from outside the walls at night, until when it backs off from an enemy first, and
		/// where it last got to, since when it has stood there and when that was last checked, in Time.time seconds
		/// </summary>
		private bool runningIn;
		private float backOffUntil;
		private Vector3 runInFrom;
		private float runInSince;
		private float runInCheckedAt = float.NegativeInfinity;

		/// <summary>
		/// The path looked for to say in the log how far a viking could get toward a gate, kept between its uses
		/// </summary>
		private static readonly List<Vector3> gateWalkPath = new List<Vector3>();

		/// <summary>
		/// Checks whether the viking is running from danger - from a fight, or an NPC viking to shelter
		/// </summary>
		/// <returns>True when it is</returns>
		private bool RunsFromDanger()
		{
			return(fleeing || (sheltering && Peaceful()));
		}

		/// <summary>
		/// Checks whether an enemy is after the viking
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it is</returns>
		private bool IsAfterIt(Character enemy)
		{
			BaseAI enemyAI = enemy.GetBaseAI();
			return(enemyAI != null && enemyAI.GetTargetCreature() == humanoid);
		}

		/// <summary>
		/// Finds the enemy nearest the viking of the one its AI is after and another it knows of
		/// </summary>
		/// <param name="other">The other enemy, or null</param>
		/// <returns>The enemy, or null when there's neither</returns>
		private Character NearestDanger(Character other)
		{
			Character nearest = ((other != null && !other.IsDead()) ? other : null);
			Character target = ai.m_targetCreature;
			if (Threatens(target) && (nearest == null || Utils.DistanceXZ(target.transform.position, transform.position) < Utils.DistanceXZ(nearest.transform.position, transform.position)))
			{
				nearest = target;
			}
			return(nearest);
		}

		/// <summary>
		/// Works out whether a viking outside the walls at night moves away from an enemy - any that's after it, however far
		/// off, and otherwise one nearer than it keeps
		/// </summary>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <param name="runs">Whether the viking is running from danger, or is an NPC viking</param>
		/// <returns>True when it does</returns>
		internal static bool MovesAway(float distance, bool afterIt, bool shoots, bool runs)
		{
			return(afterIt || distance < ((shoots || runs) ? RangedHangBackDistance : HangBackDistance));
		}

		/// <summary>
		/// Works out whether a viking running from danger leaves its place at a shut gate for an enemy coming near - within
		/// RangedHangBackDistance when the enemy is after it or shoots, and otherwise within GateStandOff
		/// </summary>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <returns>True when it does</returns>
		internal static bool LeavesGateCall(float distance, bool afterIt, bool shoots)
		{
			return(distance < ((afterIt || shoots) ? RangedHangBackDistance : GateStandOff));
		}

		/// <summary>
		/// Checks whether the viking, calling at a shut gate as it runs from danger, backs off from an enemy coming near (see
		/// LeavesGateCall)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool DrivenFromGate()
		{
			if (!RunsFromDanger())
			{
				return(false);
			}
			Character enemy = NearestDanger(gateEnemy);
			return(enemy != null && LeavesGateCall(Utils.DistanceXZ(enemy.transform.position, transform.position), IsAfterIt(enemy), HasRangedAttack(enemy)));
		}

		/// <summary>
		/// Runs the viking in from outside its city's walls at night - for the gate it goes in through, waving and calling at
		/// it while it's shut (see CallAtGate), and on in through it once it's open. With no way in, or held up with an enemy
		/// near, it backs off from the enemy for WayInRetry seconds and then tries again. A walk that failed is left in
		/// moveFailed, so one with an enemy close counts as caught (see Caught)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="enemy">The enemy it runs from, or null when it was only hurt</param>
		private void RunForGates(float dt, Character enemy)
		{
			moveFailed = false;
			if (Time.time < backOffUntil)
			{
				Character danger = NearestDanger((gateEnemy != null) ? gateEnemy : enemy);
				if (danger != null)
				{
					KeepOffEnemy(dt, danger);
					return;
				}
			}
			bool calling = CallAtGate(dt, village.RallyPoint(), out bool gaveUp);
			NoteRunningIn(enemy);
			if (!calling)
			{
				Go(dt, village.RallyPoint(), 2f, true);
				if (moveFailed)
				{
					string why = "its walk in failed" + GateWalkNote(village.RallyPoint());
					if (gateBy >= 0)
					{
						LeaveGateBe(why, "Vikings running in at night whose walk in through a gate failed");
						nextGateLook = 0f;
					}
					else
					{
						if (TestLog.On || Player.m_debugMode)
						{
							Plugin.Log.LogInfo("City: " + LogName() + ", running in at night with no gate left to try, finds no way in - " + why);
						}
						TestLog.Count("City", "Vikings running in at night finding no way in with no gate left to try");
					}
				}
			}
			if (gaveUp || (!calling && moveFailed))
			{
				backOffUntil = Time.time + WayInRetry;
				return;
			}
			// Calling at the gate or keeping off an enemy, it isn't held up
			if (atGateCall || keptOffNoted != null || !HeldUpNear(NearestDanger(enemy)))
			{
				return;
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Vector3 toward = (calling ? gateCallSpot : village.RallyPoint());
				Plugin.Log.LogInfo("City: " + LogName() + ", running in at night, is held up with an enemy near, and backs off from it" + GateWalkNote(toward));
			}
			TestLog.Count("City", "Vikings running in at night held up with an enemy near");
			backOffUntil = Time.time + WayInRetry;
			moveFailed = true;
		}

		/// <summary>
		/// Checks whether the viking running in has stood still for RunInStill seconds with an enemy within
		/// RangedHangBackDistance, starting the count over once it moves or hasn't been checked for a second
		/// </summary>
		/// <param name="enemy">The enemy, or null</param>
		/// <returns>True when it has</returns>
		private bool HeldUpNear(Character enemy)
		{
			bool near = (enemy != null && Utils.DistanceXZ(enemy.transform.position, transform.position) < RangedHangBackDistance);
			if (!near || Time.time - runInCheckedAt > 1f || Utils.DistanceXZ(transform.position, runInFrom) >= RunInMove)
			{
				runInFrom = transform.position;
				runInSince = Time.time;
			}
			runInCheckedAt = Time.time;
			if (Time.time - runInSince < RunInStill)
			{
				return(false);
			}
			runInSince = Time.time;
			return(true);
		}

		/// <summary>
		/// Notes that the viking is running in from outside the walls at night, once a run - starting to measure whether it
		/// gets away from its enemy (see Caught), and writing to the log which gate it runs for and what from
		/// </summary>
		/// <param name="enemy">The enemy it runs from, or null when it was only hurt</param>
		private void NoteRunningIn(Character enemy)
		{
			if (runningIn)
			{
				return;
			}
			runningIn = true;
			escapeSince = Time.time;
			escapeFrom = ((enemy != null) ? Vector3.Distance(enemy.transform.position, transform.position) : 0f);
			if (TestLog.On || Player.m_debugMode)
			{
				string where = ((gateBy >= 0) ? "runs for the gate at " + Coords.Of(gateCallAt) + ", " + Utils.DistanceXZ(transform.position, gateCallAt).ToString("F0") + "m off" : "runs in, with no gate to go to");
				string from = ((enemy != null) ? TestLog.Name(enemy) + ", " + Utils.DistanceXZ(transform.position, enemy.transform.position).ToString("F0") + "m from it" : "what hurt it");
				Plugin.Log.LogInfo("City: " + LogName() + ", outside the walls at night, " + where + ", from " + from);
			}
			TestLog.Count("City", (Peaceful() ? "NPC" : "PC") + " Vikings outside the walls at night running for a gate");
		}

		/// <summary>
		/// Has an NPC viking in danger outside its city's walls at night run in before it shelters - for the gates (see
		/// RunForGates), and on until it's clear of the gateway (see RanInFarEnough), where it lets go of the gate held open
		/// for it (see CityGates.LetGo) and picks a house to shelter in (see BeginShelter)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="enemy">The enemy it runs from, or null when it was only hurt</param>
		/// <returns>True while it's still running in</returns>
		private bool RunInToShelter(float dt, Character enemy)
		{
			if (ShutOutAtNight())
			{
				RunForGates(dt, enemy);
				return(true);
			}
			if (!runningIn)
			{
				return(false);
			}
			moveFailed = false;
			if (!RanInFarEnough())
			{
				Go(dt, village.RallyPoint(), 2f, true);
				if (!moveFailed)
				{
					return(true);
				}
				moveFailed = false;
			}
			runningIn = false;
			if (CityNight())
			{
				CityGates.LetGo(village, humanoid);
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("City: " + LogName() + " got in through the gates from danger outside the walls at night, and shelters");
				}
				TestLog.Count("City", "NPC Vikings running in from danger outside the walls at night");
			}
			BeginShelter(enemy);
			return(false);
		}

		/// <summary>
		/// Describes for the log why the viking's walk toward a gate failed - where it stopped, whether the gate stood open,
		/// what was left of its path and whether the game's last search found one, how far a path worked out from where it
		/// stands gets, and what's in front of it (see InFrontNote)
		/// </summary>
		/// <param name="target">Where it was walking</param>
		/// <returns>The words, or nothing while neither the test log nor debug mode is on</returns>
		private string GateWalkNote(Vector3 target)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return("");
			}
			string gate = ((gateBy >= 0) ? ", the gate at " + Coords.Of(gateCallAt) + " " + (CityGates.Closed(gateCallAt) ? "shut" : "open") + " and " + Utils.DistanceXZ(transform.position, gateCallAt).ToString("F1") + "m off" : "");
			int corners = ((ai.m_path != null) ? ai.m_path.Count : 0);
			string left = ((corners > 0) ? corners + " corners of its path left, the last at " + Coords.Of(ai.m_path[corners - 1], "F1") : "no corners of its path left");
			string fresh = "no path from where it stands";
			if (Pathfinding.instance != null && Pathfinding.instance.GetPath(transform.position, target, gateWalkPath, ai.m_pathAgentType) && gateWalkPath.Count > 0)
			{
				Vector3 end = gateWalkPath[gateWalkPath.Count - 1];
				fresh = "a path from where it stands ending at " + Coords.Of(end, "F1") + ", " + Utils.DistanceXZ(end, target).ToString("F1") + "m short of there";
			}
			return(" - it stopped at " + Coords.Of(transform.position, "F1") + " on its way to " + Coords.Of(target, "F1") + gate + ", with " + left + ", the game AI's last search " + (ai.FoundPath() ? "found a path" : "found no path") + ", and " + fresh + InFrontNote(target));
		}
	}
}
