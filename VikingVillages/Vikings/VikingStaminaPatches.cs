using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Has a PC, NPC or dvergr viking's gear change the stamina its attacks take, which the game only does for a player
	/// (see Attack.GetAttackStamina)
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.GetAttackStamina))]
	internal static class VikingAttackStaminaPatch
	{
		/// <summary>
		/// Adds what the viking's gear does to the stamina an attack takes
		/// </summary>
		/// <param name="__instance">The attack</param>
		/// <param name="__result">The stamina it takes</param>
		private static void Postfix(Attack __instance, ref float __result)
		{
			if (__result > 0f && !__instance.m_isHomeItem && __instance.m_character is LivingVikingBody body)
			{
				__result *= 1f + body.GetEquipmentAttackStaminaModifier();
			}
		}
	}
}
