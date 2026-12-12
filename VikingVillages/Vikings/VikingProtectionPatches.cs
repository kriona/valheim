using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has a player's area spell for allies, like the Staff of Protection's, take in the PC and NPC Vikings and a Dvergr
	/// envoy while the player's hits can't anger them and they aren't the player's enemies (see VikingProtection)
	/// </summary>
	/// <remarks>
	/// Aoe.ShouldHit takes a creature that can be angered as an enemy of a player's spell even while it's friendly, and
	/// a spell for allies only hits its friends, so it passes them by
	/// </remarks>
	[HarmonyPatch(typeof(Aoe), nameof(Aoe.ShouldHit))]
	public static class VikingProtectionPatch
	{
		/// <summary>
		/// Lets a player's spell for allies hit a PC or NPC Viking or one of a Dvergr envoy that the player's hits can't
		/// anger and that isn't their enemy, as the game's own checks would for a friend
		/// </summary>
		/// <param name="__instance">The spell's area</param>
		/// <param name="collider">The collider it reaches</param>
		/// <param name="__result">Whether it hits it</param>
		private static void Postfix(Aoe __instance, Collider collider, ref bool __result)
		{
			if (__result || !__instance.m_hitFriendly || __instance.m_hitEnemy || !__instance.m_hitCharacters || !(__instance.m_owner is Player caster))
			{
				return;
			}
			GameObject hit = Projectile.FindHitObject(collider);
			Character target = ((hit != null) ? hit.GetComponent<Character>() : null);
			if (target == null || target == caster || (__instance.m_nview == null && !target.IsOwner()) || (__instance.m_dodgeable && target.IsDodgeInvincible()))
			{
				return;
			}
			__result = VikingProtection.TakesIn(caster, target);
		}
	}

	/// <summary>
	/// Has a Viking, or one of a Dvergr envoy, comment on a shield a player's Staff of Protection just gave them (see
	/// VikingProtection.Comment), on the client that owns them, where the game adds the shield
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class VikingShieldCommentPatch
	{
		/// <summary>
		/// Notes whether the creature is already shielded, so only a new shield draws a comment
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="__state">Set to whether a shield hit finds it unshielded</param>
		private static void Prefix(Character __instance, HitData hit, out bool __state)
		{
			__state = (__instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && VikingProtection.IsShield(hit) && !__instance.GetSEMan().HaveStatusEffect(hit.m_statusEffectHash));
		}

		/// <summary>
		/// Has the creature comment once a shield hit has shielded it
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="__state">Whether the hit found it unshielded</param>
		private static void Postfix(Character __instance, HitData hit, bool __state)
		{
			if (__state && __instance.GetSEMan().HaveStatusEffect(hit.m_statusEffectHash))
			{
				VikingProtection.Comment(__instance, hit.GetAttacker() as Player);
			}
		}
	}
}
