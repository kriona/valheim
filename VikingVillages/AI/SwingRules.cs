using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for when a living viking may start its next attack, and which ways it tries a swing to land it on an
	/// enemy's weak spot - worked out apart from the game so they can be tested
	/// </summary>
	internal static class SwingRules
	{
		/// <summary>
		/// The longest a viking waits for the animation of an attack it has started before it may start another, in
		/// seconds - a little longer than the longest move from one pose to another that holds an attack's animation up,
		/// into the water at 0.54 seconds. Lowering a shield takes 0.25
		/// </summary>
		internal const float AnimationWaitMost = 0.6f;

		/// <summary>
		/// Checks whether an attack a viking has started still waits for its animation to begin. The game counts a viking
		/// as attacking only once the animation has begun (see Humanoid.InAttack), so until then it would let another
		/// attack take the first one's place
		/// </summary>
		/// <param name="done">Whether the attack is over</param>
		/// <param name="begun">Whether its animation has begun</param>
		/// <param name="since">How long ago it started, in seconds</param>
		/// <returns>True while it waits, for AnimationWaitMost seconds at most</returns>
		internal static bool AwaitsAnimation(bool done, bool begun, float since)
		{
			return(!done && !begun && since < AnimationWaitMost);
		}

		/// <summary>
		/// How far to either side a viking turns a swing to land it on a weak spot, and how far apart the ways it tries
		/// are, in degrees
		/// </summary>
		internal const float WeakSpotTurnMost = 30f;
		internal const float WeakSpotTurnStep = 10f;

		/// <summary>
		/// Lists the ways a viking tries a swing to land it on an enemy's weak spot, those turned least first - raised or
		/// lowered toward the spot as far as the weapon swings, and turned up to WeakSpotTurnMost to either side, since a
		/// swing counts the first part of the enemy it meets along its arc
		/// </summary>
		/// <param name="facing">The way the viking faces</param>
		/// <param name="toSpot">The way from where the swing starts to the weak spot</param>
		/// <param name="tiltMost">How far up or down the weapon swings, in degrees (see Attack.m_maxYAngle)</param>
		/// <returns>The directions, of unit length - none when it faces no way across the ground</returns>
		internal static List<Vector3> WeakSpotTries(Vector3 facing, Vector3 toSpot, float tiltMost)
		{
			List<Vector3> tries = new List<Vector3>();
			facing.y = 0f;
			if (facing.sqrMagnitude < 0.0001f)
			{
				return(tries);
			}
			facing = facing.normalized;
			float across = Mathf.Sqrt(toSpot.x * toSpot.x + toSpot.z * toSpot.z);
			float tilt = Mathf.Clamp(Mathf.Atan2(toSpot.y, across) * Mathf.Rad2Deg, -tiltMost, tiltMost) * Mathf.Deg2Rad;
			Vector3 aim = facing * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt);
			tries.Add(aim);
			for (float turn = WeakSpotTurnStep; turn <= WeakSpotTurnMost; turn += WeakSpotTurnStep)
			{
				tries.Add(ShotRules.Turn(aim, Vector3.up, turn));
				tries.Add(ShotRules.Turn(aim, Vector3.up, -turn));
			}
			return(tries);
		}
	}
}
