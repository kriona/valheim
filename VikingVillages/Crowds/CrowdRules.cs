using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for how close the people of a village - its PC, NPC and Dvergr Vikings, the dvergr and the players - come
	/// to each other while they squeeze past one another (see CrowdPassing): when one squeezes, how small the core of its
	/// body is that no one comes into, and how they're eased apart again
	/// </summary>
	internal static class CrowdRules
	{
		/// <summary>
		/// The share of a body's radius its core takes up
		/// </summary>
		internal const float CoreShare = 0.5f;

		/// <summary>
		/// How far around someone the others are counted, in meters, and how many others within that make it crowded
		/// </summary>
		internal const float CrowdRange = 2.5f;
		internal const int CrowdCount = 3;

		/// <summary>
		/// How long someone trying to walk has to move less than StuckMove to be stuck, in seconds and meters, and how
		/// long it squeezes after being stuck on someone, in seconds
		/// </summary>
		internal const float StuckTime = 0.6f;
		internal const float StuckMove = 0.15f;
		internal const float SqueezeHold = 3f;

		/// <summary>
		/// How far apart two bodies' edges can be and still touch, in meters, and the cosine of the widest angle from the
		/// way someone walks that another touching them is in their way at
		/// </summary>
		internal const float TouchGap = 0.2f;
		internal const float AheadCosine = 0.3f;

		/// <summary>
		/// The share of the way out of another's core someone is moved each physics step, and the fastest they're moved
		/// out of cores and eased apart, in meters a second
		/// </summary>
		internal const float CoreGain = 0.5f;
		internal const float MaxPush = 3f;

		/// <summary>
		/// How fast two bodies inside each other's full width, but out of each other's cores, are eased apart at most,
		/// in meters a second
		/// </summary>
		internal const float EaseSpeed = 0.8f;

		/// <summary>
		/// Works out a body's core radius
		/// </summary>
		/// <param name="radius">The body's radius</param>
		/// <returns>The core's radius</returns>
		internal static float Core(float radius)
		{
			return(radius * CoreShare);
		}

		/// <summary>
		/// Checks whether someone is crowded, from how many others are within CrowdRange of them
		/// </summary>
		/// <param name="others">How many others are</param>
		/// <returns>True when they're crowded</returns>
		internal static bool Crowded(int others)
		{
			return(others >= CrowdCount);
		}

		/// <summary>
		/// Checks whether someone trying to walk is stuck - having moved less than StuckMove over StuckTime
		/// </summary>
		/// <param name="moved">How far they moved, level, in meters</param>
		/// <param name="walking">Whether they're trying to walk</param>
		/// <returns>True when they're stuck</returns>
		internal static bool Stuck(float moved, bool walking)
		{
			return(walking && moved < StuckMove);
		}

		/// <summary>
		/// Checks whether another body is in someone's way - touching them, in the way they walk
		/// </summary>
		/// <param name="toOther">From them to the other, level</param>
		/// <param name="heading">The way they walk, level</param>
		/// <param name="bodySum">Their two radii, added up</param>
		/// <returns>True when it is</returns>
		internal static bool InTheWay(Vector3 toOther, Vector3 heading, float bodySum)
		{
			float distance = toOther.magnitude;
			if (distance > bodySum + TouchGap || heading.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			return(distance < 0.0001f || Vector3.Dot(toOther / distance, heading.normalized) >= AheadCosine);
		}

		/// <summary>
		/// Works out how fast someone inside another's core is moved out of it, away from them, this physics step
		/// </summary>
		/// <param name="offset">From the other to them, level</param>
		/// <param name="coreSum">Their two cores' radii, added up</param>
		/// <param name="share">Their share of the way out - a half when both are moved, all of it when only they are</param>
		/// <param name="dt">The physics step, in seconds</param>
		/// <returns>The speed to add, nothing when they're out of the core</returns>
		internal static Vector3 CorePush(Vector3 offset, float coreSum, float share, float dt)
		{
			float distance = offset.magnitude;
			if (distance >= coreSum || dt <= 0f)
			{
				return(Vector3.zero);
			}
			Vector3 away = ((distance > 0.0001f) ? offset / distance : Vector3.right);
			return(away * Mathf.Min(MaxPush, (coreSum - distance) * CoreGain * share / dt));
		}

		/// <summary>
		/// Works out how fast someone inside another's full width is eased apart from them - faster the deeper in, up to
		/// EaseSpeed at the edge of their cores - so the two drift back to the room they'd keep with no one squeezing
		/// </summary>
		/// <param name="offset">From the other to them, level</param>
		/// <param name="bodySum">Their two radii, added up</param>
		/// <param name="coreSum">Their two cores' radii, added up</param>
		/// <param name="share">Their share of the easing - a half when both are eased, all of it when only they are</param>
		/// <returns>The speed to add, nothing when they're apart</returns>
		internal static Vector3 Ease(Vector3 offset, float bodySum, float coreSum, float share)
		{
			float distance = offset.magnitude;
			if (distance >= bodySum || bodySum <= coreSum)
			{
				return(Vector3.zero);
			}
			Vector3 away = ((distance > 0.0001f) ? offset / distance : Vector3.right);
			float depth = Mathf.Clamp01((bodySum - distance) / (bodySum - coreSum));
			return(away * (EaseSpeed * depth * share));
		}

		/// <summary>
		/// Checks whether two bodies that pass through each other are far enough apart to bump into each other again,
		/// without one being thrown out of the other
		/// </summary>
		/// <param name="distance">How far apart they are, level</param>
		/// <param name="bodySum">Their two radii, added up</param>
		/// <returns>True when they are</returns>
		internal static bool ApartEnough(float distance, float bodySum)
		{
			return(distance >= bodySum - 0.05f);
		}
	}
}
