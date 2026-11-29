using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Kriona.Talk;
using Kriona.Vikings;

namespace FlightOfTheValkyrie
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.FlightOfTheValkyrie";
		public const string PluginName = "Flight of the Valkyrie";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		private Harmony harmony;

		/// <summary>
		/// Sets up the shared code and the server's settings, and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			// The mod has no settings of its own, but a server with it still sends what it has to the clients it welcomes
			ConfigSync.Init(Config);
			harmony = new Harmony(PluginGuid);
			harmony.PatchAll();
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Shares or puts back the server's settings after a change, and opens and keeps up a valkyrie's pack (see
		/// ValkyriePackWindow)
		/// </summary>
		private void Update()
		{
			ConfigSync.Update();
			ValkyriePackWindow.Update();
		}

		/// <summary>
		/// Removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			harmony?.UnpatchSelf();
		}
	}
}
