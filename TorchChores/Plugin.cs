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
			KeyClaims.Add(() => FuelConfig.FuelChestMainKey, KeyTaken);
			ModSwitch.Start(PluginGuid, OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Lets the candles be refilled or stops them as the mod turns on or off, and drops the chests waiting to be handed
		/// over when it's turned off, so none is changed once it's back on
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			Candles.Apply();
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
			if (KeyTarget(out Player player, out Container chest))
			{
				FuelChest.Toggle(chest, player);
			}
			ChestHandoff.Update();
			FireClaims.Update();
			Refuel.Update();
		}

		/// <summary>
		/// Checks whether the fuel chest key makes a chest a fuel chest or stops it being one this frame, so the game
		/// leaves the press alone - the Forsaken Power when the two are on the same key (see KeyClaims)
		/// </summary>
		/// <returns>True when it does</returns>
		private static bool KeyTaken()
		{
			return(KeyTarget(out Player _, out Container _));
		}

		/// <summary>
		/// Finds the chest the fuel chest key makes a fuel chest or stops being one this frame - none unless it was just
		/// pressed, with all of its modifiers held, while the player takes input and looks at a chest
		/// </summary>
		/// <param name="player">The local player, or null</param>
		/// <param name="chest">The chest, or null</param>
		/// <returns>True when there's one</returns>
		private static bool KeyTarget(out Player player, out Container chest)
		{
			player = Player.m_localPlayer;
			chest = null;
			if (!KeyClaims.Pressed(FuelConfig.FuelChestMainKey, FuelConfig.FuelChestModifiers) || player == null || !player.TakeInput())
			{
				return(false);
			}
			chest = FuelChest.GetHovered(player);
			return(chest != null);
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
