using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a viking's dodges, worked out apart from the game so they can be tested
	/// </summary>
	internal static class DodgeRules
	{
		/// <summary>
		/// How far a roll carries a viking, in meters - its animation's 3.2 at the pace the game moves a rolling body
		/// </summary>
		internal const float RollLength = 3.5f;

		/// <summary>
		/// The ways a viking tries to roll from an enemy, in degrees from the way to it, best first - fighting hand to
		/// hand, to the side or past it, so it can strike back, and keeping away, off from it
		/// </summary>
		private static readonly float[] CloseTurns = { 90f, -90f, 50f, -50f, 135f, -135f, 180f };
		private static readonly float[] AwayTurns = { 180f, 140f, -140f, 100f, -100f };

		/// <summary>
		/// Lists the ways a viking tries to roll from an enemy, best first
		/// </summary>
		/// <param name="toward">The way from the viking to the enemy</param>
		/// <param name="away">Whether it wants to get away from the enemy rather than strike back</param>
		/// <param name="leftFirst">Whether it tries each turn to the left before the one to the right</param>
		/// <returns>The headings, flat on the ground and of length 1, or none when the enemy is right on it</returns>
		internal static Vector3[] Ways(Vector3 toward, bool away, bool leftFirst)
		{
			toward.y = 0f;
			if (toward.sqrMagnitude < 0.0001f)
			{
				return(new Vector3[0]);
			}
			toward.Normalize();
			float[] turns = (away ? AwayTurns : CloseTurns);
			Vector3[] ways = new Vector3[turns.Length];
			for (int i = 0; i < turns.Length; i++)
			{
				ways[i] = Ledges.Turn(toward, (leftFirst ? -turns[i] : turns[i]));
			}
			return(ways);
		}

		/// <summary>
		/// Checks whether something stands in the way of a roll, seen from above
		/// </summary>
		/// <param name="from">Where the roll starts</param>
		/// <param name="heading">The way it goes, flat on the ground and of length 1</param>
		/// <param name="length">How far it goes, in meters</param>
		/// <param name="other">Where the other stands</param>
		/// <param name="reach">How near the two can come, middle to middle, in meters</param>
		/// <returns>True when it does - one behind the start or beside it doesn't</returns>
		internal static bool InWay(Vector3 from, Vector3 heading, float length, Vector3 other, float reach)
		{
			Vector3 toward = other - from;
			toward.y = 0f;
			float along = Vector3.Dot(toward, heading);
			if (along <= 0f)
			{
				return(false);
			}
			Vector3 nearest = heading * Mathf.Min(along, length);
			return((toward - nearest).magnitude < reach);
		}

		/// <summary>
		/// Checks whether the ground a roll ends on is too far above or below where it starts
		/// </summary>
		/// <param name="rise">How far above the start it is, in meters, negative for below</param>
		/// <param name="onPiece">Whether the viking stands on something built, where a rise means stairs or a roof</param>
		/// <returns>True when it is</returns>
		internal static bool TooSteep(float rise, bool onPiece)
		{
			return(Mathf.Abs(rise) > (onPiece ? 0.4f : 1.5f));
		}
	}
}
