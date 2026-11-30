using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Drops the mod's routed RPCs that come in while it's turned off (see SwitchRpcs) - also while it's off, which is
	/// when it's needed
	/// </summary>
	[HarmonyPatch(typeof(ZRoutedRpc), nameof(ZRoutedRpc.HandleRoutedRPC))]
	[KeepPatched]
	public static class SwitchRpcPatch
	{
		/// <summary>
		/// Skips running an RPC of the mod's while it's off
		/// </summary>
		/// <param name="data">The RPC</param>
		/// <returns>False to drop it</returns>
		private static bool Prefix(ZRoutedRpc.RoutedRPCData data)
		{
			return(data == null || !SwitchRpcs.Drops(data.m_methodHash));
		}
	}

	/// <summary>
	/// Takes the villages' pins off the map of a player who joins a world while the mod is turned off (see
	/// VillageMapPins.HideAll) - the patch is there while it's off, which is when it's needed
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
	[KeepPatched]
	public static class SwitchMapPinsPatch
	{
		/// <summary>
		/// Hides the pins once the local player is in the world, with their map loaded
		/// </summary>
		/// <param name="__instance">The player who spawned</param>
		private static void Postfix(Player __instance)
		{
			if (!ModSwitch.IsOn && __instance == Player.m_localPlayer)
			{
				VillageMapPins.HideAll();
			}
		}
	}
}
