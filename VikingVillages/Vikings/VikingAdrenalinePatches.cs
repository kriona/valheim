using System;
using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has the sound of a viking's trinket going off fade with distance on the clients that don't own the viking, which
	/// load its effect from its ZDO
	/// </summary>
	[HarmonyPatch(typeof(ZSFX), nameof(ZSFX.Start))]
	internal static class VikingTrinketSoundPatch
	{
		/// <summary>
		/// Has the sound fade before it first plays
		/// </summary>
		/// <param name="__instance">The sound</param>
		private static void Prefix(ZSFX __instance)
		{
			if (__instance.m_audioSource != null && VikingAdrenaline.IsPopSound(__instance))
			{
				VikingAdrenaline.FadeWithDistance(__instance.m_audioSource);
			}
		}
	}

	/// <summary>
	/// Takes a PC, NPC or dvergr viking's adrenaline down by as much as a player's for a hit it takes without blocking
	/// it (see Player.m_nonBlockDamageAdrenaline), which the game only does for a player
	/// </summary>
	/// <remarks>
	/// The game takes it off as the hit reaches its pushback, past every check that turns a hit away, so the viking is
	/// noted as the RPC starts and the adrenaline taken as its pushback is applied
	/// </remarks>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	internal static class VikingUnblockedHitPatch
	{
		/// <summary>
		/// The viking being hit while the RPC runs, and whether it's blocking the hit
		/// </summary>
		public static LivingVikingBody Target;
		public static bool Blocked;

		/// <summary>
		/// Notes the viking being hit and whether it blocks the hit, keeping what an outer hit noted
		/// </summary>
		/// <remarks>
		/// A blocked hit damages the attacker inside this RPC, which runs it again at once when this client owns the
		/// attacker
		/// </remarks>
		/// <param name="__instance">The creature being hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="__state">What was noted before this hit, put back once it's done</param>
		private static void Prefix(Character __instance, HitData hit, out Tuple<LivingVikingBody, bool> __state)
		{
			__state = Tuple.Create(Target, Blocked);
			Target = __instance as LivingVikingBody;
			Blocked = (Target != null && hit.m_blockable && Target.IsBlocking());
		}

		/// <summary>
		/// Puts back what was noted before this hit, whether or not the RPC finished
		/// </summary>
		/// <param name="__exception">An exception the RPC threw, or null</param>
		/// <param name="__state">What was noted before this hit</param>
		/// <returns>The exception, so it's still thrown</returns>
		private static Exception Finalizer(Exception __exception, Tuple<LivingVikingBody, bool> __state)
		{
			Target = __state.Item1;
			Blocked = __state.Item2;
			return(__exception);
		}
	}

	/// <summary>
	/// Takes the adrenaline off a viking that didn't block a hit as the hit's pushback is applied (see
	/// VikingUnblockedHitPatch)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.ApplyPushback), new Type[] { typeof(HitData) })]
	internal static class VikingUnblockedPushbackPatch
	{
		/// <summary>
		/// Takes the adrenaline off the viking being hit, once per hit
		/// </summary>
		/// <param name="__instance">The creature pushed back</param>
		private static void Prefix(Character __instance)
		{
			if (VikingUnblockedHitPatch.Target == null || VikingUnblockedHitPatch.Target != __instance)
			{
				return;
			}
			VikingUnblockedHitPatch.Target = null;
			Player player = VikingAdrenaline.Source();
			if (!VikingUnblockedHitPatch.Blocked && player != null)
			{
				__instance.AddAdrenaline(player.m_nonBlockDamageAdrenaline);
			}
		}
	}

	/// <summary>
	/// Gives a PC, NPC or dvergr viking as much adrenaline as a player gets for staggering an enemy (see
	/// Player.m_staggerEnemyAdrenaline), which the game only gives a player
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.AddStaggerDamage))]
	internal static class VikingStaggerAdrenalinePatch
	{
		/// <summary>
		/// Gives the viking that staggered the creature its adrenaline, on the client that owns it, the way the game
		/// gives a player's
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit, or null</param>
		/// <param name="__result">Whether the hit staggered it</param>
		private static void Postfix(Character __instance, HitData hit, bool __result)
		{
			if (!__result || hit == null)
			{
				return;
			}
			Player player = VikingAdrenaline.Source();
			if (!(hit.GetAttacker() is LivingVikingBody attacker) || player == null || attacker.m_nview == null || !attacker.m_nview.IsValid())
			{
				return;
			}
			float gain = player.m_staggerEnemyAdrenaline * __instance.m_enemyAdrenalineMultiplier;
			if (attacker.IsOwner())
			{
				attacker.AddAdrenaline(gain);
			}
			else
			{
				attacker.m_nview.InvokeRPC("RPC_AddAdrenaline", gain);
			}
		}
	}

	/// <summary>
	/// Takes a PC, NPC or dvergr viking's adrenaline down by as much as a player's for a melee swing that hits nothing
	/// (see Player.m_attackMissAdrenaline), which the game only does for a player
	/// </summary>
	/// <remarks>
	/// The game gives an attacker adrenaline for each creature its swing hits, so a swing that gave the viking none hit
	/// nothing
	/// </remarks>
	[HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
	internal static class VikingMissPatch
	{
		/// <summary>
		/// The viking swinging, and whether its swing has hit a creature
		/// </summary>
		private static LivingVikingBody swinging;
		private static bool hit;

		/// <summary>
		/// Notes that a viking was given adrenaline, which its swing gives it for each creature it hits
		/// </summary>
		/// <param name="body">The viking</param>
		public static void NoteGain(LivingVikingBody body)
		{
			if (body == swinging)
			{
				hit = true;
			}
		}

		/// <summary>
		/// Notes the viking swinging
		/// </summary>
		/// <param name="__instance">The attack</param>
		/// <param name="__state">The viking noted before, put back once the swing is done</param>
		private static void Prefix(Attack __instance, out Tuple<LivingVikingBody, bool> __state)
		{
			__state = Tuple.Create(swinging, hit);
			swinging = __instance.m_character as LivingVikingBody;
			hit = false;
		}

		/// <summary>
		/// Takes the adrenaline off a viking whose swing hit no creature
		/// </summary>
		/// <param name="__exception">An exception the swing threw, or null</param>
		/// <param name="__state">The viking noted before</param>
		/// <returns>The exception, so it's still thrown</returns>
		private static Exception Finalizer(Exception __exception, Tuple<LivingVikingBody, bool> __state)
		{
			LivingVikingBody body = swinging;
			bool landed = hit;
			swinging = __state.Item1;
			hit = __state.Item2;
			Player player = VikingAdrenaline.Source();
			if (__exception == null && body != null && !landed && player != null)
			{
				body.AddAdrenaline(player.m_attackMissAdrenaline);
			}
			return(__exception);
		}
	}
}
