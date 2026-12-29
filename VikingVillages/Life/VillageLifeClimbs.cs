using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Climbing after an enemy that only a ladder leads to, like a Fuling up in its camp's tower - the game's AI takes a
	/// viking standing under it for one that has reached it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near an enemy, seen from above, a viking fighting hand to hand climbs to before its AI walks it the rest of
		/// the way, in meters
		/// </summary>
		private const float ClimbAfterReach = 1f;

		/// <summary>
		/// How long a viking leaves off climbing after an enemy once its climb got nowhere, in seconds
		/// </summary>
		private const float ClimbAfterWait = 10f;

		/// <summary>
		/// The enemy the viking last climbed after and when, in Time.time seconds, and the one it gave up climbing after
		/// and until when
		/// </summary>
		private Character climbsAfter;
		private float climbedAfterAt = float.NegativeInfinity;
		private Character climbGivenUp;
		private float climbGivenUpUntil;

		/// <summary>
		/// Has a viking fighting hand to hand climb after an enemy only a ladder leads to (see ClimbAfter), until it can
		/// swing at it
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True while it climbs, so the AI's own update is skipped</returns>
		private bool UpdateClimbAfter(float dt, Character target)
		{
			if (target == null || target.IsDead() || viking == null || humanoid.InAttack() || VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				return(false);
			}
			float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
			if (distance < viking.SwingReach() && ai.CanSeeTarget(target))
			{
				return(false);
			}
			return(ClimbAfter(dt, target, ClimbAfterReach));
		}

		/// <summary>
		/// Climbs after an enemy only a ladder leads to (see ClimbsAfter), once the viking is near the foot of the way up
		/// (see ClimbsUp), and on to the enemy's floor. A climb that gets nowhere is left for ClimbAfterWait seconds
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <param name="reach">How near the enemy it has to get, seen from above, in meters</param>
		/// <returns>True while it climbs</returns>
		private bool ClimbAfter(float dt, Character target, float reach)
		{
			Vector3 spot = target.transform.position;
			if ((!ClimbsAfter(target) && !ClimbingAfter(target)) || !ClimbsUp(spot, reach, ArriveBelow))
			{
				// The path its AI holds from before the climb leads back to where it climbed from
				if (PathFromBeforeClimb(ai.m_lastFindPathTime, climbedAt, Time.time))
				{
					ai.m_lastFindPathTime = float.NegativeInfinity;
				}
				return(false);
			}
			if (!ClimbingAfter(target))
			{
				TestLog.Count("Climbs after enemies", target.GetHoverName());
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Climb: " + LogName() + " climbs after " + TestLog.Name(target, "F1") + " from " + Coords.Of(transform.position, "F1"));
				}
			}
			climbsAfter = target;
			climbedAfterAt = Time.time;
			GoUp(dt, spot, reach, true);
			if (!moveFailed)
			{
				return(true);
			}
			moveFailed = false;
			climbsAfter = null;
			climbGivenUp = target;
			climbGivenUpUntil = Time.time + ClimbAfterWait;
			TestLog.Count("Climbs after enemies", "given up, " + upEnd);
			return(false);
		}

		/// <summary>
		/// Checks whether the viking would climb after an enemy - one only a ladder leads to (see UpALadder) that it hasn't
		/// just given up climbing after
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it would</returns>
		private bool ClimbsAfter(Character target)
		{
			return(UpALadder(target) && !(target == climbGivenUp && Time.time < climbGivenUpUntil));
		}

		/// <summary>
		/// Checks whether the viking is on its way up or down to an enemy (see ClimbAfter), within ClimbKeepTime of its last
		/// step there
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it is</returns>
		private bool ClimbingAfter(Character target)
		{
			return(target != null && target == climbsAfter && Time.time - climbedAfterAt < ClimbKeepTime);
		}
	}
}
