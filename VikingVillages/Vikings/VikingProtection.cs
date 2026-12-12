using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Lets a player's Staff of Protection shield the PC and NPC Vikings and a Dvergr envoy that aren't their enemies
	/// while their hits can't anger them, the same as it shields other players. The game's area spells take any creature that can be angered as an enemy of the player
	/// who cast them, so a spell for allies passes the Vikings and the Dvergr by (see VikingProtectionPatch), and the
	/// hit it shields them with is turned away while the player's PvP is off (see VikingPvpPatch and TravelerPVPPatch)
	/// </summary>
	internal static class VikingProtection
	{
		/// <summary>
		/// Checks whether a hit only shields what it lands on - a player's, doing no damage and pushing nothing, and
		/// carrying a shield, like the Staff of Protection's
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>True when it does</returns>
		public static bool IsShield(HitData hit)
		{
			if (hit == null || hit.m_statusEffectHash == 0 || hit.GetTotalDamage() > 0f || hit.m_pushForce > 0f || ObjectDB.instance == null)
			{
				return(false);
			}
			if (!(hit.GetAttacker() is Player))
			{
				return(false);
			}
			return(ObjectDB.instance.GetStatusEffect(hit.m_statusEffectHash) is SE_Shield);
		}

		/// <summary>
		/// Checks whether a player's spell for allies takes in a creature the game passes by - a PC or NPC Viking, or one
		/// of a Dvergr envoy (see Envoy), that the player's hits can't anger, their PvP being off (see VikingPvpPatch), and
		/// that isn't their enemy, angry at them or otherwise. A creature the player's hits can anger, with their PvP on
		/// or a village's Dvergr Vikings, which PvP doesn't spare, is left to the game, which passes it by
		/// </summary>
		/// <param name="caster">The player who cast it</param>
		/// <param name="target">The creature</param>
		/// <returns>True when it does</returns>
		public static bool TakesIn(Player caster, Character target)
		{
			if (caster == null || target == null || target.IsDead() || caster.IsPVPEnabled())
			{
				return(false);
			}
			if (!VikingCore.IsPlayerLikeViking(target) && !Envoy.Is(target))
			{
				return(false);
			}
			return(!BaseAI.IsEnemy(caster, target));
		}
	}
}
