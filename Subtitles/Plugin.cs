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
			Settings settings = new Settings(Config);
			SubtitleList list = new SubtitleList();
			translations = new TranslationFiles(() => Listener.ForgetTexts());
			alerts = new CreatureAlerts();
			Listener = new SoundListener(settings, list, translations, new SoundRules(TranslationFiles.ReadEmbedded("Sounds.txt")), alerts);
			panel = new SubtitlePanel(settings, list);
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Removes the subtitles from the HUD when the mod is turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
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
		/// Shows the subtitles after the camera has moved, so their arrows follow it, while the mod is on
		/// </summary>
		private void LateUpdate()
		{
			if (ModSwitch.IsOn)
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
