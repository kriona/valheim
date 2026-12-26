using HarmonyLib;
using Kriona.Shared;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Has a valkyrie take the place of the game's own at its end as she loads (see ValkyrieEnd) - while the mod is off
	/// too, so one already loaded is replaced once it's turned on
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	[KeepPatched]
	internal static class ValkyrieEndPatch
	{
		/// <summary>
		/// Watches over the game's valkyrie once her ZDO is there
		/// </summary>
		/// <param name="__instance">The object that loaded</param>
		private static void Postfix(ZNetView __instance)
		{
			if (__instance.IsValid() && ValkyrieColor.IsEndValkyrie(__instance.GetZDO()) && __instance.GetComponent<ValkyrieEnd>() == null)
			{
				__instance.gameObject.AddComponent<ValkyrieEnd>();
			}
		}
	}

	/// <summary>
	/// Has the server check that the world still has the valkyrie from its end once it's loaded (see
	/// ValkyrieEnding.Check)
	/// </summary>
	[HarmonyPatch(typeof(ZNet), nameof(ZNet.ServerLoadWorld))]
	[KeepPatched]
	internal static class ValkyrieEndLoadPatch
	{
		/// <summary>
		/// Checks for her among the world's objects
		/// </summary>
		private static void Postfix()
		{
			ValkyrieEnding.Check();
		}
	}
}
