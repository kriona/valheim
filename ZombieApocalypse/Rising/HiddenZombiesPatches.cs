using System.Collections.Generic;
using HarmonyLib;
using Kriona.Shared;

namespace ZombieApocalypse
{
	/// <summary>
	/// Keeps the zombies and their corpses out of the world while the mod is off (see HiddenZombies)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.CreateObjects))]
	[KeepPatched]
	public static class HiddenZombiesCreatePatch
	{
		/// <summary>
		/// Takes the hidden ZDOs out of the lists the scene creates and keeps objects from
		/// </summary>
		/// <param name="__instance">The scene</param>
		/// <param name="currentNearObjects">The ZDOs near the player</param>
		/// <param name="currentDistantObjects">The distant ZDOs loaded further out</param>
		private static void Prefix(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects)
		{
			HiddenZombies.RemoveHidden(__instance, currentNearObjects);
			HiddenZombies.RemoveHidden(__instance, currentDistantObjects);
		}
	}

	/// <summary>
	/// Keeps ZNetScene.IsAreaReady from waiting for the zombies and corpses kept out of the world while the mod is off
	/// (see HiddenZombies)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.IsPrefabZDOValid))]
	[KeepPatched]
	public static class HiddenZombiesValidPatch
	{
		/// <summary>
		/// Treats a hidden ZDO as having no prefab
		/// </summary>
		/// <param name="zdo">The ZDO being checked</param>
		/// <param name="__result">Whether its prefab is valid</param>
		private static void Postfix(ZDO zdo, ref bool __result)
		{
			if (__result && HiddenZombies.IsHidden(zdo))
			{
				__result = false;
			}
		}
	}
}
