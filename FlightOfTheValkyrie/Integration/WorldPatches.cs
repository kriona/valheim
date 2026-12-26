using HarmonyLib;
using Kriona.Shared;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// Adds the valkyrie to each world's prefabs, and listens for her lines, for calls for help and for where the one from
	/// the end of the game is, as the world loads - while the mod is off too, since a server destroys the objects of a
	/// prefab it doesn't have, and her lines and calls for help are let be while it's off
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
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
			ValkyrieMarker.Register();
		}
	}
}
