using HarmonyLib;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Adds the valkyrie to each world's prefabs, and listens for her lines and for calls for help, as the world loads
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	internal static class ValkyrieWorldPatch
	{
		/// <summary>
		/// Registers her prefab once the game's own are in, and her RPCs once the world's routed RPC is up
		/// </summary>
		/// <param name="__instance">The world's ZNetScene</param>
		private static void Postfix(ZNetScene __instance)
		{
			ValkyriePrefab.Register(__instance);
			ValkyrieSpeech.Register();
			ValkyrieHelp.Register();
		}
	}
}
