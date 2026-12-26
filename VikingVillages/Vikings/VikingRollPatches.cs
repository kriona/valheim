using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Lets hits land on a rolling viking again when its animation says to, which the game only does for a player
	/// </summary>
	[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.DodgeMortal))]
	internal static class VikingRollMortalPatch
	{
		/// <summary>
		/// Ends the viking's protection
		/// </summary>
		/// <param name="__instance">The animation's events</param>
		private static void Postfix(CharacterAnimEvent __instance)
		{
			if (__instance.m_character is LivingVikingBody body && body.Roll != null)
			{
				body.Roll.EndSafety();
			}
		}
	}

	/// <summary>
	/// Notes a blow finding what it hits (see RollHits)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
	internal static class RollHitsMeleePatch
	{
		/// <summary>
		/// Notes that it starts
		/// </summary>
		/// <param name="__instance">The attack</param>
		private static void Prefix(Attack __instance)
		{
			RollHits.Begin(__instance.m_character, false);
		}

		/// <summary>
		/// Notes that it's done, whether or not it finished
		/// </summary>
		private static void Finalizer()
		{
			RollHits.End();
		}
	}

	/// <summary>
	/// Notes a blow hitting everything around a spot finding what it hits (see RollHits)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.DoAreaAttack))]
	internal static class RollHitsAreaPatch
	{
		/// <summary>
		/// Notes that it starts
		/// </summary>
		/// <param name="__instance">The attack</param>
		private static void Prefix(Attack __instance)
		{
			RollHits.Begin(__instance.m_character, false);
		}

		/// <summary>
		/// Notes that it's done, whether or not it finished
		/// </summary>
		private static void Finalizer()
		{
			RollHits.End();
		}
	}

	/// <summary>
	/// Notes an arrow or anything else in flight checking what it struck (see RollHits)
	/// </summary>
	[HarmonyPatch(typeof(Projectile), nameof(Projectile.IsValidTarget))]
	internal static class RollHitsShotPatch
	{
		/// <summary>
		/// Notes that it starts
		/// </summary>
		/// <param name="__instance">What's in flight</param>
		private static void Prefix(Projectile __instance)
		{
			RollHits.Begin(__instance.m_owner, true);
		}

		/// <summary>
		/// Notes that it's done, whether or not it finished
		/// </summary>
		private static void Finalizer()
		{
			RollHits.End();
		}
	}
}
