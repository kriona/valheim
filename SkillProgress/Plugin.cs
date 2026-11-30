using BepInEx;
using Kriona.Shared;

namespace SkillProgress
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.SkillProgress";
		public const string PluginName = "Skill Progress";
		public const string PluginVersion = "1.0.1";

		private readonly SkillBars bars = new SkillBars();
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
		/// Removes the bars and forgets the skills trained when the mod is turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private void OnSwitched(bool on)
		{
			if (!on)
			{
				bars.Destroy();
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
		/// Runs after the HUD has updated so the bars follow the stamina bar's final position, while the mod is on
		/// </summary>
		private void LateUpdate()
		{
			if (!ModSwitch.IsOn)
			{
				return;
			}
			bars.Update();
		}

		/// <summary>
		/// Removes the bars, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			bars.Destroy();
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
