using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Who a seated viking sits by and talks with - picking a seat across a table from someone already seated, or else
	/// beside them, talking only with someone in front of it or right beside it, and turning its chest and head toward
	/// the one it talks with (see VikingPoses)
	/// </summary>
	internal static class SeatTalk
	{
		/// <summary>
		/// How far off a seated viking's facing someone it talks with can be in front of it, in degrees, and how far away,
		/// in meters
		/// </summary>
		internal const float FrontAngle = 55f;
		internal const float FrontReach = 3.5f;

		/// <summary>
		/// How near someone beside a seated viking is for them to talk, in meters, and how far off its facing they can
		/// be, in degrees, which leaves out anyone behind it
		/// </summary>
		internal const float BesideReach = 1.5f;
		internal const float BesideAngle = 120f;

		/// <summary>
		/// How far off each other's facing two seats across a table from each other are, in degrees, and how far apart,
		/// in meters
		/// </summary>
		internal const float AcrossAngle = 35f;
		internal const float AcrossReach = 3f;

		/// <summary>
		/// How far apart two seats side by side are, in meters, how far the other is off a seat's facing to be beside it,
		/// in degrees, and how alike the two seats' facings are, as the cosine of the angle between them
		/// </summary>
		internal const float SideReach = 1.3f;
		internal const float SideAngle = 45f;
		internal const float SideFacing = 0.7f;

		/// <summary>
		/// How much of a turn toward the one it talks with is the chest's, the most the chest turns and the most the head
		/// turns on top of it, in degrees, and the most it turns in all
		/// </summary>
		internal const float ChestShare = 0.45f;
		internal const float ChestMax = 30f;
		internal const float HeadMax = 55f;
		internal const float TurnMax = 110f;

		/// <summary>
		/// Works out how far a viking turns to face a spot, level
		/// </summary>
		/// <param name="at">Where the viking is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="other">The spot</param>
		/// <returns>Degrees to the right, or to the left when negative, from -180 to 180</returns>
		internal static float Bearing(Vector3 at, Vector3 forward, Vector3 other)
		{
			Vector3 to = Flat(other - at);
			Vector3 ahead = Flat(forward);
			if (to.sqrMagnitude < 1e-6f || ahead.sqrMagnitude < 1e-6f)
			{
				return(0f);
			}
			ahead = ahead.normalized;
			Vector3 right = Vector3.Cross(Vector3.up, ahead);
			return(Mathf.Atan2(Vector3.Dot(to, right), Vector3.Dot(to, ahead)) * Mathf.Rad2Deg);
		}

		/// <summary>
		/// Works out how far a seated viking turns toward the one it talks with - all the way to them, up to TurnMax
		/// </summary>
		/// <param name="at">Where the viking sits</param>
		/// <param name="forward">Which way its seat faces</param>
		/// <param name="other">Where the other is</param>
		/// <returns>Degrees to the right, or to the left when negative</returns>
		internal static float TurnTo(Vector3 at, Vector3 forward, Vector3 other)
		{
			return(Mathf.Clamp(Bearing(at, forward, other), -TurnMax, TurnMax));
		}

		/// <summary>
		/// Shares a turn between the chest and the head, the chest taking ChestShare of it up to ChestMax and the head the
		/// rest up to HeadMax
		/// </summary>
		/// <param name="turn">Degrees to the right in all</param>
		/// <param name="chest">Set to the chest's degrees</param>
		/// <param name="head">Set to the head's degrees, on top of the chest's</param>
		internal static void SplitTurn(float turn, out float chest, out float head)
		{
			chest = Mathf.Clamp(turn * ChestShare, -ChestMax, ChestMax);
			head = Mathf.Clamp(turn - chest, -HeadMax, HeadMax);
		}

		/// <summary>
		/// Checks whether a seated viking can talk with someone - in front of it, across a table or a little to the side,
		/// or right beside it, but not behind it
		/// </summary>
		/// <param name="at">Where the viking sits</param>
		/// <param name="forward">Which way its seat faces</param>
		/// <param name="other">Where the other is</param>
		/// <returns>True when it can</returns>
		internal static bool CanTalkTo(Vector3 at, Vector3 forward, Vector3 other)
		{
			float distance = Flat(other - at).magnitude;
			float off = Mathf.Abs(Bearing(at, forward, other));
			return((distance <= FrontReach && off <= FrontAngle) || (distance <= BesideReach && off <= BesideAngle));
		}

		/// <summary>
		/// Checks whether two seats face each other across a table
		/// </summary>
		/// <param name="at">Where one seat is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="otherAt">Where the other is</param>
		/// <param name="otherForward">Which way it faces</param>
		/// <returns>True when they do</returns>
		internal static bool Across(Vector3 at, Vector3 forward, Vector3 otherAt, Vector3 otherForward)
		{
			if (Flat(otherAt - at).magnitude > AcrossReach)
			{
				return(false);
			}
			return(Mathf.Abs(Bearing(at, forward, otherAt)) <= AcrossAngle && Mathf.Abs(Bearing(otherAt, otherForward, at)) <= AcrossAngle);
		}

		/// <summary>
		/// Checks whether two seats are side by side, facing the same way
		/// </summary>
		/// <param name="at">Where one seat is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="otherAt">Where the other is</param>
		/// <param name="otherForward">Which way it faces</param>
		/// <returns>True when they are</returns>
		internal static bool Beside(Vector3 at, Vector3 forward, Vector3 otherAt, Vector3 otherForward)
		{
			if (Flat(otherAt - at).magnitude > SideReach)
			{
				return(false);
			}
			Vector3 ahead = Flat(forward);
			Vector3 otherAhead = Flat(otherForward);
			if (ahead.sqrMagnitude < 1e-6f || otherAhead.sqrMagnitude < 1e-6f || Vector3.Dot(ahead.normalized, otherAhead.normalized) < SideFacing)
			{
				return(false);
			}
			return(Mathf.Abs(Bearing(at, forward, otherAt)) >= SideAngle);
		}

		/// <summary>
		/// Scores a free seat by those already seated - 2 for one across the table from it and 1 for one beside it, so a
		/// viking sits facing someone first, then next to someone, then anywhere
		/// </summary>
		/// <param name="at">Where the seat is</param>
		/// <param name="forward">Which way it faces</param>
		/// <param name="taken">Where the seats others hold are</param>
		/// <param name="takenForward">Which way each faces</param>
		/// <returns>The score, from 0 to 3</returns>
		internal static int Score(Vector3 at, Vector3 forward, IList<Vector3> taken, IList<Vector3> takenForward)
		{
			bool across = false;
			bool beside = false;
			for (int i = 0; i < taken.Count; i++)
			{
				across = (across || Across(at, forward, taken[i], takenForward[i]));
				beside = (beside || Beside(at, forward, taken[i], takenForward[i]));
			}
			return((across ? 2 : 0) + (beside ? 1 : 0));
		}

		/// <summary>
		/// Gets a direction or offset with its height taken out
		/// </summary>
		/// <param name="v">The direction</param>
		/// <returns>It, level</returns>
		private static Vector3 Flat(Vector3 v)
		{
			return(new Vector3(v.x, 0f, v.z));
		}
	}
}
