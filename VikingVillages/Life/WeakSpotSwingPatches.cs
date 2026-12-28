using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has a viking land its swing on its enemy's weak spot when it can reach it, and off a city's trees and
	/// bushes (see VillageLife.AimSwing)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.GetMeleeAttackDir))]
	internal static class WeakSpotSwingPatch
	{
		/// <summary>
		/// Turns the swing to the viking's
		/// </summary>
		/// <param name="__instance">The swing</param>
		/// <param name="originJoint">Where it starts from</param>
		/// <param name="attackDir">The way it swings, changed here</param>
		private static void Postfix(Attack __instance, Transform originJoint, ref Vector3 attackDir)
		{
			if (__instance.m_character is LivingVikingBody body && body.TryGetComponent(out VillageLife life))
			{
				life.AimSwing(__instance, originJoint, ref attackDir);
			}
		}
	}
}
