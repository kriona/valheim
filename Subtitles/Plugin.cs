using System;
using System.Collections.Generic;
using BepInEx;
using Kriona.Shared;

namespace Subtitles
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.Subtitles";
		public const string PluginName = "Subtitles";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// Turns the sounds the game plays into subtitles
		/// </summary>
		internal static SoundListener Listener { get; private set; }

		/// <summary>
		/// The options in the game's settings that turn the subtitles on and off
		/// </summary>
		internal static MenuToggles Toggles { get; private set; }

		private Settings settings;
		private ConfigWatcher watcher;
		private TranslationFiles translations;
		private SubtitlePanel panel;
		private CreatureAlerts alerts;

		/// <summary>
		/// Binds the settings, loads the sounds' rules, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			ModSwitch.Bind(Config);
			settings = new Settings(Config, TranslationFiles.Languages());
			SubtitleList list = new SubtitleList();
			translations = new TranslationFiles(() => settings.ForcedLanguage, () => Listener.ForgetTexts());
			alerts = new CreatureAlerts();
			Listener = new SoundListener(settings, list, translations, new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt")), alerts);
			panel = new SubtitlePanel(settings, list);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			Toggles = new MenuToggles(translations, () => settings.ShowSubtitles.Value, SetShown);
			settings.ShowSubtitles.SettingChanged += (sender, args) => OnSwitched(IsShowing());
			settings.ForceLanguage.SettingChanged += (sender, args) => translations.Forget();
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Checks whether subtitles are shown
		/// </summary>
		/// <returns>True when both the mod and the subtitles are on</returns>
		private bool IsShowing()
		{
			return(ModSwitch.IsOn && settings.ShowSubtitles.Value);
		}

		/// <summary>
		/// Turns the subtitles on or off from the game's settings
		/// </summary>
		/// <param name="on">Whether they're on</param>
		private void SetShown(bool on)
		{
			if (settings.ShowSubtitles.Value != on)
			{
				settings.ShowSubtitles.Value = on;
				watcher.Remember();
			}
		}

		/// <summary>
		/// Removes the subtitles from the HUD when the mod or the subtitles are turned off
		/// </summary>
		/// <param name="on">Whether the one that changed is on</param>
		private void OnSwitched(bool on)
		{
			if (!on)
			{
				panel.Destroy();
				alerts.Clear();
			}
			else
			{
				Listener.FindConstant();
			}
		}

		/// <summary>
		/// Adds the subtitles of other mods, once all of them have loaded
		/// </summary>
		private void Start()
		{
			List<ModFile> files = ModFiles.Find(Logger);
			foreach (ModFile file in files)
			{
				if (file.Name.Equals("Sounds.txt", StringComparison.OrdinalIgnoreCase))
				{
					Listener.AddMod(file.Contents, (string problem) => Logger.LogWarning(file.Mod + "'s Sounds.txt: " + problem));
				}
			}
			translations.AddMods(files);
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			watcher.Update();
		}

		/// <summary>
		/// Shows the subtitles after the camera has moved, so their arrows follow it, while they're on
		/// </summary>
		private void LateUpdate()
		{
			if (IsShowing())
			{
				alerts.Update();
				Listener.Update();
				panel.Update();
			}
		}

		/// <summary>
		/// Removes the subtitles, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			panel?.Destroy();
			translations?.Dispose();
			watcher?.Dispose();
			ModSwitch.Stop();
		}
	}
}
