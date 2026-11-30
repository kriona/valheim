using BepInEx;
using Kriona.Shared;

namespace TooLow
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.TooLow";
		public const string PluginName = "Too Low";
		public const string PluginVersion = "1.0.1";

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the Enabled setting, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Clears the message when the mod is turned off while it's showing
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (!on)
			{
				TooLowMessage.Hide();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			watcher.Update();
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
