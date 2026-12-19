using HarmonyLib;
using Kriona.Shared;

namespace TorchChores.Config
{
	/// <summary>
	/// Lists every kind of fire in the config file once the game's prefabs are registered, after any other mod's
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
	[KeepPatched]
	public static class ConfigScenePatch
	{
		/// <summary>
		/// Reads the config file, adds the fires it doesn't list yet and writes it back
		/// </summary>
		/// <param name="__instance">The scene holding the game's prefabs</param>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(ZNetScene __instance)
		{
			FuelConfig.Load(__instance);
			Plugin.Watcher?.Remember();
		}
	}
}
