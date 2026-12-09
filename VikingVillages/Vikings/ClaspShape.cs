using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The timing and shape of a handshake (see HandshakePose) - two people clasping each other's forearms, each hand
	/// taking hold of the other's forearm in front of the elbow, shaking them up and down a little and letting go. The
	/// forearms lie along the line between the two elbows, which come up level where they can: the one with the longer
	/// forearm takes hold just in front of the other's elbow, and the other reaches along it as far as its own forearm
	/// goes
	/// </summary>
	internal static class ClaspShape
	{
		/// <summary>
		/// How long a handshake lasts, in seconds
		/// </summary>
		public const float Duration = 3f;

		/// <summary>
		/// Seconds the arms take to reach in at the start and to let go at the end
		/// </summary>
		internal const float ReachIn = 0.6f;
		internal const float LetGo = 0.6f;

		/// <summary>
		/// Seconds into the handshake the shaking starts, how many times the hands go up and down, and how long each
		/// time takes, in seconds
		/// </summary>
		internal const float ShakeStart = 0.75f;
		internal const int Pumps = 3;
		internal const float PumpTime = 0.42f;

		/// <summary>
		/// The least and most an upper arm swings forward from hanging straight down, in degrees - up to level with the
		/// shoulder
		/// </summary>
		internal const float LowestRaise = 15f;
		internal const float HighestRaise = 90f;

		/// <summary>
		/// The least the two elbows stand apart along the ground, as a share of the span between them, so two of very
		/// different heights clasp across the gap rather than one above the other
		/// </summary>
		internal const float LeastLevelGap = 0.35f;

		/// <summary>
		/// How many times the elbows' height is halved toward the clasp's
		/// </summary>
		private const int Steps = 24;

		/// <summary>
		/// Picks which hand a handshake is with - the one both have free when only one is, or else either at random
		/// </summary>
		/// <param name="rightFree">Whether both have their right hand free</param>
		/// <param name="leftFree">Whether both have their left hand free</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>True for the right hand, false for the left</returns>
		internal static bool PicksRight(bool rightFree, bool leftFree, float roll)
		{
			return((rightFree != leftFree) ? rightFree : roll < 0.5f);
		}

		/// <summary>
		/// Works out how much of the handshake is shown at a moment in it - easing in as the arms reach in and out as
		/// they let go
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>From 0 to 1</returns>
		internal static float Weight(float time)
		{
			return(YawnPose.Ease(time, 0f, ReachIn, Duration - LetGo, Duration));
		}

		/// <summary>
		/// Works out how far up or down the clasped hands are shaken at a moment in the handshake - Pumps times up and
		/// down, growing and fading smoothly
		/// </summary>
		/// <param name="time">Seconds since it started</param>
		/// <returns>From -1 for all the way down to 1 for all the way up, 0 while not shaking</returns>
		internal static float Pump(float time)
		{
			float pumped = (time - ShakeStart) / PumpTime;
			if (pumped <= 0f || pumped >= Pumps)
			{
				return(0f);
			}
			return(Mathf.Sin(2f * Mathf.PI * pumped) * Mathf.Sin(Mathf.PI * pumped / Pumps));
		}

		/// <summary>
		/// Works out where the two elbows and wrists go for the clasp - the elbows in the upright plane through the two
		/// shoulders, the upper arms swung forward to bring them a span apart, level where both can reach the same
		/// height, and the wrists along the line between them: the longer forearm's just in front of the other's elbow,
		/// the shorter's as far along as it reaches. Two too far apart reach as high as the arms go, and two too close
		/// let them hang as low
		/// </summary>
		/// <param name="shoulderA">Where the first one's upper arm starts</param>
		/// <param name="shoulderB">Where the other's upper arm starts</param>
		/// <param name="upperA">How long the first one's upper arm is</param>
		/// <param name="upperB">How long the other's upper arm is</param>
		/// <param name="lowerA">How long the first one's forearm is, to the wrist</param>
		/// <param name="lowerB">How long the other's forearm is, to the wrist</param>
		/// <param name="grip">How far in front of the other's elbow the longer forearm's wrist stops</param>
		/// <param name="elbowA">Set to where the first one's elbow goes</param>
		/// <param name="elbowB">Set to where the other's elbow goes</param>
		/// <param name="wristA">Set to where the first one's wrist goes</param>
		/// <param name="wristB">Set to where the other's wrist goes</param>
		internal static void Solve(Vector3 shoulderA, Vector3 shoulderB, float upperA, float upperB, float lowerA, float lowerB, float grip, out Vector3 elbowA, out Vector3 elbowB, out Vector3 wristA, out Vector3 wristB)
		{
			Vector3 across = shoulderB - shoulderA;
			across.y = 0f;
			float apart = across.magnitude;
			Vector3 toward = ((apart > 1e-4f) ? across / apart : Vector3.forward);
			float span = Mathf.Max(lowerA, lowerB) + grip;
			float lowCos = Mathf.Cos(LowestRaise * Mathf.Deg2Rad);
			float highCos = Mathf.Cos(HighestRaise * Mathf.Deg2Rad);
			float low = Mathf.Min(shoulderA.y - upperA * lowCos, shoulderB.y - upperB * lowCos);
			float high = Mathf.Max(shoulderA.y - upperA * highCos, shoulderB.y - upperB * highCos);
			float height;
			if (Shortfall(shoulderA, shoulderB, upperA, upperB, apart, span, high) >= 0f)
			{
				height = high;
			}
			else if (Shortfall(shoulderA, shoulderB, upperA, upperB, apart, span, low) <= 0f)
			{
				height = low;
			}
			else
			{
				// The shortfall only shrinks as the elbows rise, which swings them forward toward each other
				float below = low;
				float above = high;
				for (int i = 0; i < Steps; i++)
				{
					float middle = (below + above) * 0.5f;
					if (Shortfall(shoulderA, shoulderB, upperA, upperB, apart, span, middle) > 0f)
					{
						below = middle;
					}
					else
					{
						above = middle;
					}
				}
				height = (below + above) * 0.5f;
			}
			elbowA = Elbow(shoulderA, upperA, toward, height);
			elbowB = Elbow(shoulderB, upperB, -toward, height);
			Vector3 line = elbowB - elbowA;
			float length = line.magnitude;
			Vector3 along = ((length > 1e-4f) ? line / length : toward);
			float reach = Mathf.Max(0f, length - grip);
			if (lowerA >= lowerB)
			{
				wristA = elbowB - along * grip;
				wristB = elbowB - along * Mathf.Min(lowerB, reach);
			}
			else
			{
				wristB = elbowA + along * grip;
				wristA = elbowA + along * Mathf.Min(lowerA, reach);
			}
		}

		/// <summary>
		/// Works out how much farther apart along the ground two elbows trying for a height stand than the clasp needs -
		/// the span between them less what their difference in height takes up, but no less than LeastLevelGap of it
		/// </summary>
		/// <param name="shoulderA">Where the first one's upper arm starts</param>
		/// <param name="shoulderB">Where the other's upper arm starts</param>
		/// <param name="upperA">How long the first one's upper arm is</param>
		/// <param name="upperB">How long the other's upper arm is</param>
		/// <param name="apart">How far apart the shoulders stand along the ground</param>
		/// <param name="span">How far apart the elbows should be</param>
		/// <param name="height">The height the elbows try for</param>
		/// <returns>How much too far apart they are, below 0 when too near</returns>
		private static float Shortfall(Vector3 shoulderA, Vector3 shoulderB, float upperA, float upperB, float apart, float span, float height)
		{
			float raiseA = Raise(shoulderA.y, upperA, height);
			float raiseB = Raise(shoulderB.y, upperB, height);
			float level = apart - upperA * Mathf.Sin(raiseA) - upperB * Mathf.Sin(raiseB);
			float rise = (shoulderB.y - upperB * Mathf.Cos(raiseB)) - (shoulderA.y - upperA * Mathf.Cos(raiseA));
			float needed = Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, span * span - rise * rise)), span * LeastLevelGap);
			return(level - needed);
		}

		/// <summary>
		/// Works out how far an upper arm swings forward from hanging straight down to bring its elbow to a height,
		/// between LowestRaise and HighestRaise
		/// </summary>
		/// <param name="shoulder">How high the shoulder is</param>
		/// <param name="upper">How long the upper arm is</param>
		/// <param name="height">The height</param>
		/// <returns>The swing, in radians</returns>
		private static float Raise(float shoulder, float upper, float height)
		{
			float drop = ((upper > 1e-4f) ? (shoulder - height) / upper : 1f);
			return(Mathf.Acos(Mathf.Clamp(drop, Mathf.Cos(HighestRaise * Mathf.Deg2Rad), Mathf.Cos(LowestRaise * Mathf.Deg2Rad))));
		}

		/// <summary>
		/// Works out where an elbow goes with the upper arm swung forward toward a height
		/// </summary>
		/// <param name="shoulder">Where the upper arm starts</param>
		/// <param name="upper">How long it is</param>
		/// <param name="forward">The way it swings, along the ground</param>
		/// <param name="height">The height the elbow tries for</param>
		/// <returns>Where the elbow goes</returns>
		private static Vector3 Elbow(Vector3 shoulder, float upper, Vector3 forward, float height)
		{
			float raise = Raise(shoulder.y, upper, height);
			return(shoulder + forward * (upper * Mathf.Sin(raise)) - Vector3.up * (upper * Mathf.Cos(raise)));
		}
	}
}
