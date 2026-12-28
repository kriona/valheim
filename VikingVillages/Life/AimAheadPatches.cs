using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has an archer with a bow or crossbow aim ahead of the moving enemy its AI fights, since the game aims a creature's
	/// shot at where its target is (see VillageLife.AimAhead), and a Dvergr mage aim its spells at its enemy's weak spot
	/// (see VillageLife.AimSpell)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.GetProjectileSpawnPoint))]
	internal static class AimAheadPatch
	{
		/// <summary>
		/// Turns the game's aim to the archer's
		/// </summary>
		/// <param name="__instance">The shot</param>
		/// <param name="spawnPoint">Where the arrow is loosed from</param>
		/// <param name="aimDir">Which way it's aimed, changed here</param>
		private static void Postfix(Attack __instance, Vector3 spawnPoint, ref Vector3 aimDir)
		{
			if (!(__instance.m_character is LivingVikingBody body) || !body.TryGetComponent(out VillageLife life))
			{
				return;
			}
			if (VikingCore.IsRanged(__instance.m_weapon))
			{
				life.AimAhead(__instance, spawnPoint, ref aimDir);
			}
			else
			{
				life.AimSpell(__instance, spawnPoint, ref aimDir);
			}
		}
	}

	/// <summary>
	/// Has an archer settle anew how it aims its next arrow, once one has left its bow (see VillageLife.NoteShotLoosed)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.FireProjectileBurst))]
	internal static class ShotLoosedPatch
	{
		/// <summary>
		/// Tells the archer its arrow is loosed
		/// </summary>
		/// <param name="__instance">The shot</param>
		private static void Postfix(Attack __instance)
		{
			if (__instance.m_character is LivingVikingBody body && VikingCore.IsRanged(__instance.m_weapon) && body.TryGetComponent(out VillageLife life))
			{
				life.NoteShotLoosed();
			}
		}
	}
}
