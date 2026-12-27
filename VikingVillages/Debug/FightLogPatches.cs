using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has the test log follow each attack that starts in a fight with Vikings (see FightLog)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
	public static class FightLogStartPatch
	{
		/// <summary>
		/// Follows the attack once it has started
		/// </summary>
		/// <param name="__instance">The creature attacking</param>
		/// <param name="target">Whom it attacks, or null</param>
		/// <param name="__result">Whether the attack started</param>
		private static void Postfix(Humanoid __instance, Character target, bool __result)
		{
			if (__result && TestLog.On)
			{
				FightLog.Begin(__instance, target);
			}
		}
	}

	/// <summary>
	/// Tells the test log when an attack strikes (see FightLog)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.OnAttackTrigger))]
	public static class FightLogStrikePatch
	{
		/// <summary>
		/// Notes the strike before anything is hit by it
		/// </summary>
		/// <param name="__instance">The attack</param>
		private static void Prefix(Attack __instance)
		{
			if (TestLog.On)
			{
				FightLog.Strike(__instance);
			}
		}
	}

	/// <summary>
	/// Tells the test log how a block went (see FightLog)
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.BlockAttack))]
	public static class FightLogBlockPatch
	{
		/// <summary>
		/// Notes the block when there was one, rather than a hit from behind or nothing to block with
		/// </summary>
		/// <param name="__instance">The creature blocking</param>
		/// <param name="__result">Whether it blocked</param>
		private static void Postfix(Humanoid __instance, bool __result)
		{
			if (__result && TestLog.On)
			{
				FightLog.Block(__instance);
			}
		}
	}

	/// <summary>
	/// Tells the test log when an attack's hit reaches a creature (see FightLog)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class FightLogHitPatch
	{
		/// <summary>
		/// Notes a hit that a roll didn't get a Viking clear of (see FightLog.NoteRollHit), and checks whether the hit
		/// counts toward the fights (see FightLog.HitComes)
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="__state">Set to whether it does</param>
		private static void Prefix(Character __instance, HitData hit, out bool __state)
		{
			if (TestLog.On)
			{
				FightLog.NoteRollHit(__instance, hit);
				FightDamage.HitStarts(__instance, hit);
			}
			__state = (TestLog.On && FightLog.HitComes(__instance, hit));
		}

		/// <summary>
		/// Notes the hit once the game has worked out any block, and whom a mage's shield covers
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <param name="hit">The hit</param>
		/// <param name="__state">Whether it counts</param>
		private static void Postfix(Character __instance, HitData hit, bool __state)
		{
			if (__state)
			{
				FightLog.Land(__instance, hit);
			}
			if (TestLog.On)
			{
				FightDamage.HitEnds();
				MageShieldLog.Reach(__instance, hit);
			}
		}
	}

	/// <summary>
	/// Tells the test log who sets a creature burning (see FightDamage)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.AddFireDamage))]
	public static class FightLogFirePatch
	{
		/// <summary>
		/// Notes the burning damage before the game adds it to what's left
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="damage">How much</param>
		private static void Prefix(Character __instance, float damage)
		{
			if (TestLog.On)
			{
				FightDamage.Linger(__instance, HitData.DamageType.Fire, damage);
			}
		}
	}

	/// <summary>
	/// Tells the test log who puts spirit damage on a creature (see FightDamage)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.AddSpiritDamage))]
	public static class FightLogSpiritPatch
	{
		/// <summary>
		/// Notes the spirit damage before the game adds it to what's left
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="damage">How much</param>
		private static void Prefix(Character __instance, float damage)
		{
			if (TestLog.On)
			{
				FightDamage.Linger(__instance, HitData.DamageType.Spirit, damage);
			}
		}
	}

	/// <summary>
	/// Tells the test log who poisons a creature (see FightDamage)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.AddPoisonDamage))]
	public static class FightLogPoisonPatch
	{
		/// <summary>
		/// Notes the poison before the game puts it in place of what's left
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="damage">How much</param>
		private static void Prefix(Character __instance, float damage)
		{
			if (TestLog.On)
			{
				FightDamage.Linger(__instance, HitData.DamageType.Poison, damage);
			}
		}
	}

	/// <summary>
	/// Tells the test log when a Staff of Protection's shield soaks up a hit (see FightLog.Absorb)
	/// </summary>
	[HarmonyPatch(typeof(SE_Shield), nameof(SE_Shield.OnDamaged))]
	public static class FightLogAbsorbPatch
	{
		/// <summary>
		/// Notes a hit with damage to soak up, before the shield takes it
		/// </summary>
		/// <param name="__instance">The shield</param>
		/// <param name="hit">The hit</param>
		private static void Prefix(SE_Shield __instance, HitData hit)
		{
			if (TestLog.On && hit.GetTotalDamage() > 0f)
			{
				FightLog.Absorb(__instance.m_character);
			}
		}
	}

	/// <summary>
	/// Tells the test log when Northern Vengeance looses an orb (see MageShieldLog)
	/// </summary>
	[HarmonyPatch(typeof(SE_React), nameof(SE_React.OnDamaged))]
	public static class FightLogOrbPatch
	{
		/// <summary>
		/// Notes a hit on whom the orbs circle
		/// </summary>
		/// <param name="__instance">The effect</param>
		/// <param name="hit">The hit</param>
		/// <param name="attacker">Whose it is, or null</param>
		private static void Prefix(SE_React __instance, HitData hit, Character attacker)
		{
			if (TestLog.On)
			{
				MageShieldLog.Orb(__instance, hit, attacker);
			}
		}
	}
}
