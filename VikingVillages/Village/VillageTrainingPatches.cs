using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Makes a village's training dummy an enemy only to those it spars with - it swings back at whoever hit it lately
	/// (see VillageTraining.Spars), and only a player, or a viking training on it while its swing lands, can hit it (see
	/// VillageTraining.Hittable) - so no viking or monster takes it for an enemy. The vikings leave a dummy a player built
	/// alone too
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class TrainingDummyEnemyPatch
	{
		/// <summary>
		/// Decides whether a village's dummy and someone are enemies, and keeps a viking from taking a player's dummy for
		/// one, leaving everyone else as the game has them
		/// </summary>
		/// <param name="a">The one whose enemy is asked about</param>
		/// <param name="b">The one who might be its enemy</param>
		/// <param name="__result">Whether they're enemies, set here for a dummy</param>
		private static void Postfix(Character a, Character b, ref bool __result)
		{
			if (VillageTraining.IsDummy(a))
			{
				__result = (a != b && VillageTraining.Spars(a, b));
			}
			else if (VillageTraining.IsDummy(b))
			{
				__result = VillageTraining.Hittable(b, a);
			}
			// The vikings are of the Dverger faction, which the game sets against the training dummy's
			else if (__result && b.GetFaction() == Character.Faction.TrainingDummy && VikingCore.IsLivingViking(a))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Notes whose melee swing is landing while the game works out what it hits, so a viking training on a village's
	/// dummy hits it (see VillageTraining.Striking)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
	public static class TrainingMeleeHitPatch
	{
		/// <summary>
		/// Notes the attacker
		/// </summary>
		/// <param name="__instance">The attack</param>
		private static void Prefix(Attack __instance)
		{
			VillageTraining.Striking = __instance.m_character;
		}

		/// <summary>
		/// Forgets the attacker, however the swing ended
		/// </summary>
		private static void Finalizer()
		{
			VillageTraining.Striking = null;
		}
	}

	/// <summary>
	/// Notes whose area attack is landing, the way TrainingMeleeHitPatch does a melee swing
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.DoAreaAttack))]
	public static class TrainingAreaHitPatch
	{
		/// <summary>
		/// Notes the attacker
		/// </summary>
		/// <param name="__instance">The attack</param>
		private static void Prefix(Attack __instance)
		{
			VillageTraining.Striking = __instance.m_character;
		}

		/// <summary>
		/// Forgets the attacker, however the attack ended
		/// </summary>
		private static void Finalizer()
		{
			VillageTraining.Striking = null;
		}
	}

	/// <summary>
	/// Notes who hit a village's dummy as the hit reaches the client that owns it, so the dummy spars with them (see
	/// VillageTraining.NoteHit)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class TrainingDummyHitPatch
	{
		/// <summary>
		/// Notes the attacker
		/// </summary>
		/// <param name="__instance">The character hit</param>
		/// <param name="hit">The hit</param>
		private static void Prefix(Character __instance, HitData hit)
		{
			if (hit != null && __instance.m_nview != null && __instance.m_nview.IsOwner())
			{
				VillageTraining.NoteHit(__instance, hit.GetAttacker());
			}
		}
	}

	/// <summary>
	/// Keeps a village's dummy awake while a viking trains on it (see VillageTraining.KeepsAwake)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateSleep))]
	public static class TrainingDummyAwakePatch
	{
		/// <summary>
		/// Skips the game's check for players near an awake dummy, which would put it to sleep. One that's asleep is left
		/// to the game, and wakes as it's hit
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <returns>False to skip the check</returns>
		private static bool Prefix(MonsterAI __instance)
		{
			return(__instance.IsSleeping() || !VillageTraining.KeepsAwake(__instance.m_character));
		}
	}

	/// <summary>
	/// Has a village's dummy rest between its blows at a player (see VillageTraining.HoldsBack), and counts its attacks on
	/// vikings for the test log (see VillageTraining.CountAttack)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.DoAttack))]
	public static class TrainingDummyRestPatch
	{
		/// <summary>
		/// Skips the attack while the dummy rests
		/// </summary>
		/// <param name="__instance">The AI about to attack</param>
		/// <param name="target">Who it's about to attack, or null</param>
		/// <param name="__result">Whether the attack started, set to false when it's skipped</param>
		/// <returns>False to skip the attack</returns>
		private static bool Prefix(MonsterAI __instance, Character target, ref bool __result)
		{
			if (!VillageTraining.HoldsBack(__instance.m_character, target))
			{
				return(true);
			}
			__result = false;
			return(false);
		}

		/// <summary>
		/// Counts the attack once it has started
		/// </summary>
		/// <param name="__instance">The AI attacking</param>
		/// <param name="target">Who it attacks, or null</param>
		/// <param name="__result">Whether the attack started</param>
		private static void Postfix(MonsterAI __instance, Character target, bool __result)
		{
			if (__result)
			{
				VillageTraining.CountAttack(__instance.m_character, target);
			}
		}
	}

	/// <summary>
	/// Leaves building pieces whole when a village's dummy or a viking training on it hits them (see
	/// VillageTraining.SparesPieces) - stopped where the hit is sent, on the client the swing, throw or arrow comes from
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Damage))]
	public static class TrainingPieceDamagePatch
	{
		/// <summary>
		/// Drops the hit when it comes from someone sparring
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(HitData hit)
		{
			return(hit == null || !VillageTraining.SparesPieces(hit.GetAttacker()));
		}
	}
}
