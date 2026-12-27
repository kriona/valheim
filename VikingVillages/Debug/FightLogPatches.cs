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
			}
			__state = (TestLog.On && FightLog.HitComes(__instance, hit));
		}

		/// <summary>
		/// Notes the hit once the game has worked out any block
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
		}
	}
}
