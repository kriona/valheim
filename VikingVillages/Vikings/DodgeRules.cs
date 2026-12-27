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
		/// The share of its most health an attack has to take from a viking for it to be worth a roll, and the share once
		/// it's badly hurt
		/// </summary>
		internal const float WorthShare = 0.3f;
		internal const float WorthShareHurt = 0.05f;

		/// <summary>
		/// The chance a viking tries to roll out of the way of an attack that's worth it, from no Dodge skill to full
		/// skill
		/// </summary>
		internal const float TryChanceMin = 0.3f;
		internal const float TryChanceMax = 0.9f;

		/// <summary>
		/// The most a viking misjudges when a hit lands by, early or late, from no Dodge skill to full skill, in seconds
		/// </summary>
		internal const float MisjudgeMin = 0.6f;
		internal const float MisjudgeMax = 0.2f;

		/// <summary>
		/// How long before the moment it takes a hit to land a viking starts its roll, in seconds, and how long the
		/// moments a roll can start in and still carry it clear of the hit last - a little under the 0.41 seconds nothing
		/// can hit it
		/// </summary>
		internal const float RollAhead = 0.2f;
		internal const float ClearTime = 0.38f;

		/// <summary>
		/// The share of a training dummy's blows a viking training with a shield rolls out of the way of, leaving the rest
		/// to block
		/// </summary>
		internal const float SparShare = 1f / 3f;

		/// <summary>
		/// How long before a roll a viking starts no swing that could still be going when it has to roll, in seconds
		/// </summary>
		internal const float SwingHoldTime = 1f;

		/// <summary>
		/// The ways a viking tries to roll from an enemy, in degrees from the way to it, best first - fighting hand to
		/// hand, to the side or past it, so it can strike back, and keeping away, off from it
		/// </summary>
		private static readonly float[] CloseTurns = { 90f, -90f, 50f, -50f, 135f, -135f, 180f };
		private static readonly float[] AwayTurns = { 180f, 140f, -140f, 100f, -100f };

		/// <summary>
		/// Works out what a hit takes from a viking - through its shield's block power first when it's blocking, the way
		/// the game's block goes (see Humanoid.BlockAttack), then through its armor
		/// </summary>
		/// <param name="hit">The hit, through the viking's resistances</param>
		/// <param name="blockPower">Its shield's block power, or 0 when it isn't blocking</param>
		/// <param name="armor">Its armor</param>
		/// <returns>The health it loses</returns>
		internal static float Taken(float hit, float blockPower, float armor)
		{
			if (hit <= 0f)
			{
				return(0f);
			}
			float through = ((blockPower > 0f) ? HitData.DamageTypes.ApplyArmor(hit, blockPower) : hit);
			return(HitData.DamageTypes.ApplyArmor(through, armor));
		}

		/// <summary>
		/// Checks whether an attack is worth rolling out of the way of - it would take WorthShare of the viking's most
		/// health, WorthShareHurt when it's badly hurt, or all it has left
		/// </summary>
		/// <param name="taken">What the attack would take from it (see Taken)</param>
		/// <param name="health">Its health now</param>
		/// <param name="maxHealth">Its most health</param>
		/// <param name="badlyHurt">Whether it's badly hurt</param>
		/// <returns>True when it is</returns>
		internal static bool Worth(float taken, float health, float maxHealth, bool badlyHurt)
		{
			if (taken <= 0f)
			{
				return(false);
			}
			return(taken >= health || taken >= maxHealth * (badlyHurt ? WorthShareHurt : WorthShare));
		}

		/// <summary>
		/// Works out the chance a viking tries to roll out of the way of an attack that's worth it
		/// </summary>
		/// <param name="level">Its Dodge skill's level, from 0 to 100</param>
		/// <returns>The chance, from 0 to 1</returns>
		internal static float TryChance(float level)
		{
			return(Mathf.Lerp(TryChanceMin, TryChanceMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Works out the chance a viking training on a dummy tries to roll out of the way of one of its blows, whatever
		/// its Dodge skill, which it's there to train
		/// </summary>
		/// <param name="shield">Whether it trains with a shield</param>
		/// <returns>The chance, from 0 to 1</returns>
		internal static float SparChance(bool shield)
		{
			return(shield ? SparShare : 1f);
		}

		/// <summary>
		/// Works out the most a viking misjudges when a hit lands by, early or late
		/// </summary>
		/// <param name="level">Its Dodge skill's level, from 0 to 100</param>
		/// <returns>The time, in seconds</returns>
		internal static float Misjudges(float level)
		{
			return(Mathf.Lerp(MisjudgeMin, MisjudgeMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Works out the share of the attacks worth it that a viking rolls clear of, on average - those it tries to, times
		/// the share of its tries that start within the ClearTime that works
		/// </summary>
		/// <param name="level">Its Dodge skill's level, from 0 to 100</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float ClearShare(float level)
		{
			return(TryChance(level) * Mathf.Min(1f, ClearTime / (2f * Misjudges(level))));
		}

		/// <summary>
		/// Finds an attack's next blow
		/// </summary>
		/// <param name="blows">When each of its blows lands, in seconds from its start, soonest first - at least one</param>
		/// <param name="at">How far along it is, in seconds</param>
		/// <returns>When the next one lands, in seconds from its start, or when the last one did once all have</returns>
		internal static float NextBlow(float[] blows, float at)
		{
			foreach (float blow in blows)
			{
				if (blow > at)
				{
					return(blow);
				}
			}
			return(blows[blows.Length - 1]);
		}

		/// <summary>
		/// Names the ten levels a skill's level is among, for the test log's totals
		/// </summary>
		/// <param name="skill">What to call the skill</param>
		/// <param name="level">The level, from 0 to 100</param>
		/// <returns>The levels, like "Dodge 10-19" - the top level counts among the last ten</returns>
		internal static string LevelBand(string skill, float level)
		{
			int from = Mathf.Clamp(Mathf.FloorToInt(level / 10f), 0, 9) * 10;
			return(skill + " " + from + "-" + ((from == 90) ? 100 : from + 9));
		}

		/// <summary>
		/// Checks whether a viking holds back its next swing for a roll it's about to make, except at a staggering enemy
		/// </summary>
		/// <param name="untilRoll">How long until the roll, in seconds</param>
		/// <param name="staggering">Whether the enemy it would swing at is staggering</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsSwing(float untilRoll, bool staggering)
		{
			return(!staggering && untilRoll <= SwingHoldTime);
		}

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
