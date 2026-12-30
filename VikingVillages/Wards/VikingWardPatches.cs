using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Registers the Viking wards' prefabs in each world's prefabs (see VikingWard) - also while the mod is turned off,
	/// so the world keeps its wards
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class VikingWardPrefabPatch
	{
		/// <summary>
		/// Registers the prefabs once the game's own are in
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			VikingWard.Register(__instance);
		}
	}

	/// <summary>
	/// Flashes the Viking wards around what an enemy damaged, as the game flashes its own wards (see
	/// VikingWard.OnObjectDamaged)
	/// </summary>
	[HarmonyPatch(typeof(PrivateArea), nameof(PrivateArea.OnObjectDamaged), new[] { typeof(Vector3), typeof(Character), typeof(bool) })]
	public static class VikingWardDamagePatch
	{
		/// <summary>
		/// Flashes the Viking wards whose radius reaches where it was damaged
		/// </summary>
		/// <param name="point">Where it was damaged</param>
		/// <param name="attacker">Who damaged it</param>
		private static void Postfix(Vector3 point, Character attacker)
		{
			VikingWard.OnObjectDamaged(point, attacker);
		}
	}
}
