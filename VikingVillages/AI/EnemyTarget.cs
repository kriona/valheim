using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Sends a creature after an enemy by the game's AI, with where it thinks the enemy is - while the AI doesn't see or
	/// hear its target it goes to the spot it last knew it at, which the game doesn't set along with a target
	/// </summary>
	internal static class EnemyTarget
	{
		/// <summary>
		/// Sends a creature after an enemy
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="enemy">The enemy</param>
		/// <param name="spot">Where it thinks the enemy is</param>
		internal static void Set(MonsterAI ai, Character enemy, Vector3 spot)
		{
			ai.m_targetCreature = enemy;
			ai.m_lastKnownTargetPos = spot;
			ai.m_beenAtLastPos = false;
			ai.m_targetStatic = null;
			ai.SetAlerted(true);
		}

		/// <summary>
		/// Sends a creature after the enemy another is after, knowing only what that one does - where the enemy is while
		/// the other sees or hears it, and otherwise where the other last knew it to be
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="other">The other's AI, with a target</param>
		internal static void Share(MonsterAI ai, MonsterAI other)
		{
			Character enemy = other.m_targetCreature;
			bool senses = (other.CanHearTarget(enemy) || other.CanSeeTarget(enemy));
			Set(ai, enemy, (senses ? enemy.transform.position : other.m_lastKnownTargetPos));
		}
	}
}
