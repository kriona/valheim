using System;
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
	/// Whether an attack that tells a player it was dodged is finding what it hits, so a viking it passes over for
	/// rolling is told too (see LivingVikingBody.IsDodgeInvincible)
	/// </summary>
	internal static class RollHits
	{
		/// <summary>
		/// How many such attacks are finding what they hit - one can start another
		/// </summary>
		private static int finding;

		/// <summary>
		/// Checks whether one is
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool Finding()
		{
			return(finding > 0);
		}

		/// <summary>
		/// Notes that an attack starts finding what it hits
		/// </summary>
		public static void Begin()
		{
			finding++;
		}

		/// <summary>
		/// Notes that an attack is done finding what it hits
		/// </summary>
		public static void End()
		{
			finding = Math.Max(0, finding - 1);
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
		private static void Prefix()
		{
			RollHits.Begin();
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
		private static void Prefix()
		{
			RollHits.Begin();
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
		private static void Prefix()
		{
			RollHits.Begin();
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
