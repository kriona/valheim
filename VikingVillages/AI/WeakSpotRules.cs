using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for how a living viking moves around an enemy to get at its weak spot without giving up swings or shots
	/// for it - worked out apart from the game so they can be tested
	/// </summary>
	internal static class WeakSpotRules
	{
		/// <summary>
		/// The longest a viking walks around an enemy for its weak spot before it fights on from where it is, hand to hand
		/// and with a bow or a staff, and how long it then waits before it walks around one again, in seconds
		/// </summary>
		internal const float SwingWalkMost = 3f;
		internal const float ShotWalkMost = 8f;
		internal const float WalkRest = 10f;

		/// <summary>
		/// How near an enemy a viking fighting hand to hand starts around it, past its swing's reach, and how far past that
		/// reach it keeps on the way around, in meters
		/// </summary>
		internal const float SwingWalkNear = 8f;
		internal const float SwingWalkClear = 1f;

		/// <summary>
		/// How far to either side of a weak spot counts as being on its side of the enemy, and how far around the enemy a
		/// viking heads at a time, in degrees
		/// </summary>
		internal const float SideAngle = 50f;
		internal const float CircleStep = 45f;

		/// <summary>
		/// How far apart the spots an archer tries for a shot at a weak spot are, and the farthest one it walks to, in
		/// meters
		/// </summary>
		internal const float ShotSpotStep = 2.5f;
		internal const float ShotSpotFarthest = 10f;

		/// <summary>
		/// How long before its next shot is ready an archer stops walking, to turn back to the enemy in time, in seconds
		/// </summary>
		internal const float TurnBackTime = 0.75f;

		/// <summary>
		/// Measures how far around an enemy a viking is from the side its weak spot is on
		/// </summary>
		/// <param name="side">The way from the enemy's middle to its weak spot</param>
		/// <param name="to">The way from the enemy's middle to the viking</param>
		/// <returns>The angle across the ground, in degrees, below 0 to the left of the side seen from above</returns>
		internal static float Around(Vector3 side, Vector3 to)
		{
			side.y = 0f;
			to.y = 0f;
			if (side.sqrMagnitude < 0.0001f || to.sqrMagnitude < 0.0001f)
			{
				return(0f);
			}
			return(Vector3.SignedAngle(side, to, Vector3.up));
		}

		/// <summary>
		/// Works out where a viking circling an enemy heads next - up to CircleStep further around it toward the side its
		/// weak spot is on, the shorter way
		/// </summary>
		/// <param name="middle">Where the enemy stands</param>
		/// <param name="side">The way from the enemy's middle to its weak spot</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="radius">How far out it circles, in meters</param>
		/// <returns>The spot, at the enemy's height</returns>
		internal static Vector3 CircleSpot(Vector3 middle, Vector3 side, Vector3 from, float radius)
		{
			side.y = 0f;
			float around = Around(side, from - middle);
			float left = Mathf.Sign(around) * Mathf.Max(0f, Mathf.Abs(around) - CircleStep);
			return(middle + ShotRules.Turn(side.normalized, Vector3.up, left) * radius);
		}

		/// <summary>
		/// Checks whether a swing goes high enough to land on a weak spot from beside the enemy
		/// </summary>
		/// <param name="rise">How far the bottom of the weak spot is above the highest the swing starts, in meters</param>
		/// <param name="range">How far the swing reaches, in meters</param>
		/// <param name="width">How wide it is, in meters</param>
		/// <param name="tiltMost">How far up the weapon swings, in degrees (see Attack.m_maxYAngle)</param>
		/// <param name="arcUp">How far up its arc goes past that, in degrees - half the arc of an overhead swing, or 0 for
		/// one that goes across</param>
		/// <returns>True when it does</returns>
		internal static bool ReachesUp(float rise, float range, float width, float tiltMost, float arcUp)
		{
			float up = Mathf.Clamp(tiltMost + arcUp, 0f, 90f) * Mathf.Deg2Rad;
			return(rise <= range * Mathf.Sin(up) + width);
		}

		/// <summary>
		/// Checks whether an archer has time to walk before its next shot is ready, and to turn back to the enemy for it
		/// </summary>
		/// <param name="since">How long ago its last shot was, in seconds</param>
		/// <param name="interval">How long it waits from one shot to the next, in seconds</param>
		/// <returns>True when it has</returns>
		internal static bool TimeToWalk(float since, float interval)
		{
			return(interval - since > TurnBackTime);
		}

		/// <summary>
		/// Lists the spots an archer tries for a shot at a weak spot - as far from the enemy as it stands, ShotSpotStep apart
		/// to either side, nearest first, no farther around than ShotSpotFarthest or the far side of the enemy
		/// </summary>
		/// <param name="from">Where the archer stands</param>
		/// <param name="target">Where the enemy stands</param>
		/// <returns>The spots, at the archer's height</returns>
		internal static List<Vector3> ShotSpots(Vector3 from, Vector3 target)
		{
			List<Vector3> spots = new List<Vector3>();
			Vector3 away = from - target;
			away.y = 0f;
			float distance = away.magnitude;
			if (distance < 0.5f)
			{
				return(spots);
			}
			for (float walk = ShotSpotStep; walk <= ShotSpotFarthest; walk += ShotSpotStep)
			{
				float turn = walk / distance * Mathf.Rad2Deg;
				if (turn > 180f)
				{
					break;
				}
				foreach (float way in new float[] { turn, -turn })
				{
					Vector3 spot = target + ShotRules.Turn(away, Vector3.up, way);
					spot.y = from.y;
					spots.Add(spot);
				}
			}
			return(spots);
		}
	}
}
