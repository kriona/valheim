using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Listens for the requests to have a dedicated server run a village, and its answers, in each world (see
	/// ServerVillageRun) - also while the mod is turned off, with those that come in meanwhile dropped (see SwitchRpcs)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class ServerVillageRunRpcPatch
	{
		/// <summary>
		/// Registers the routed RPCs once the world's network is up
		/// </summary>
		private static void Postfix()
		{
			SwitchRpcs.Track(ServerVillageRun.RegisterRpc);
		}
	}
}
