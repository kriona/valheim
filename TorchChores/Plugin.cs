using BepInEx;
using BepInEx.Logging;
using Kriona.Shared;
using TorchChores.Config;
using TorchChores.Fuel;
using UnityEngine;

namespace TorchChores
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.TorchChores";
		public const string PluginName = "Torch Chores";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log, for the classes outside the plugin
		/// </summary>
		internal static ManualLogSource Log;

		/// <summary>
		/// Watches the config file, which the fire list also writes when the scene starts
		/// </summary>
		internal static ConfigWatcher Watcher;

		/// <summary>
		/// Reads the config file and mirrors it for Configuration Manager, watches it for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			FuelConfig.Init(Config);
			Watcher = new ConfigWatcher(FuelConfig.FilePath, FuelConfig.Reload, Logger, PluginName);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Drops the chests waiting to be handed over when the mod is turned off, so none is changed once it's back on
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (!on)
			{
				ChestHandoff.Stop();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved, and while the mod is on, makes the chest being looked at
		/// a fuel chest or stops it being one when the key is pressed, and fills lights from fuel chests
		/// </summary>
		private void Update()
		{
			Watcher.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			if (IsFuelChestKeyDown())
			{
				Player player = Player.m_localPlayer;
				if (player != null && player.TakeInput())
				{
					Container chest = FuelChest.GetHovered(player);
					if (chest != null)
					{
						FuelChest.Toggle(chest, player);
					}
				}
			}
			ChestHandoff.Update();
			FireClaims.Update();
			Refuel.Update();
		}

		/// <summary>
		/// Whether the fuel chest key was pressed this frame with all of its modifiers held
		/// </summary>
		/// <returns>True when the shortcut was pressed</returns>
		internal static bool IsFuelChestKeyDown()
		{
			KeyCode mainKey = FuelConfig.FuelChestMainKey;
			if (mainKey == KeyCode.None || !ZInput.GetKeyDown(mainKey, false))
			{
				return(false);
			}
			foreach (KeyCode modifier in FuelConfig.FuelChestModifiers)
			{
				if (!ZInput.GetKey(modifier, false))
				{
					return(false);
				}
			}
			return(true);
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
