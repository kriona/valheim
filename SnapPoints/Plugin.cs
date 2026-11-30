using BepInEx;
using BepInEx.Logging;
using Kriona.Shared;

namespace SnapPoints
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.SnapPoints";
		public const string PluginName = "Snap Points";
		public const string PluginVersion = "1.1.2";

		/// <summary>
		/// The plugin's log, for the classes outside the plugin
		/// </summary>
		internal static ManualLogSource Log;

		/// <summary>
		/// Watches the config file, which the build piece list also writes when the scene starts
		/// </summary>
		internal static ConfigWatcher Watcher;

		/// <summary>
		/// Mirrors the config file for Configuration Manager and reads whether the mod is on, watches the file for
		/// changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			PieceConfig.Init(Config);
			Watcher = new ConfigWatcher(PieceConfig.FilePath, PieceConfig.Reload, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Takes away every snap point the mod added when it's turned off, and gives them back when it's turned on -
		/// reading the build piece list first when the world loaded while the mod was off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			ZNetScene scene = ZNetScene.instance;
			if (on && scene != null && !PieceConfig.IsLoaded(scene))
			{
				PieceConfig.Load(scene);
				Watcher?.Remember();
			}
			if (!on)
			{
				PlayerFindClosestSnapPointsPatch.Clear();
			}
			Snapping.ApplyAll();
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			Watcher.Update();
		}

		/// <summary>
		/// Stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			Watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
