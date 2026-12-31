using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using Kriona.Shared;

namespace CreatureMarker
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(PortalPreviewPatches.PortalPreviewGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.CreatureMarker";
		public const string PluginName = "Creature Marker";
		public const string PluginVersion = "1.12.0";

		private MarkerHud markers = new MarkerHud();
		private MapMarkers mapMarkers = new MapMarkers();
		private readonly List<Target> marked = new List<Target>();

		/// <summary>
		/// Applies the hand-made patches into PortalPreview while the mod is on
		/// </summary>
		private Harmony portalPreviewHarmony;

		/// <summary>
		/// The loaded plugin, whose markers the camera patch places each frame
		/// </summary>
		private static Plugin instance;

		/// <summary>
		/// Watches the config file, which the creature list also writes when the scene starts
		/// </summary>
		internal static ConfigWatcher Watcher;

		/// <summary>
		/// Binds the settings for Configuration Manager, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			instance = this;
			CreatureConfig.Init(Config);
			Watcher = new ConfigWatcher(CreatureConfig.FilePath, CreatureConfig.Reload, Logger, PluginName);
			portalPreviewHarmony = new Harmony(PluginGuid + ".portalpreview");
			ModSwitch.Start(PluginGuid, OnSwitched);
			if (ModSwitch.IsOn)
			{
				PortalPreviewPatches.Apply(portalPreviewHarmony);
			}
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Removes every marker on screen and on the map, empties the lists of what can be marked and clears the
		/// targets stored on the monsters this game runs when the mod is turned off, and when it's turned on, fills
		/// the lists with what's already loaded
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private void OnSwitched(bool on)
		{
			if (on)
			{
				PortalPreviewPatches.Apply(portalPreviewHarmony);
				ListSwitch.FindAll();
				return;
			}
			portalPreviewHarmony.UnpatchSelf();
			markers.Destroy();
			mapMarkers.Destroy();
			markers = new MarkerHud();
			mapMarkers = new MapMarkers();
			marked.Clear();
			ListSwitch.ClearAll();
			MonsterTargetPatch.ClearAll();
		}

		/// <summary>
		/// Reads the config file again once it has been saved
		/// </summary>
		private void Update()
		{
			Watcher.Update();
		}

		/// <summary>
		/// Places the markers on screen and on the map, called once the camera has moved for the frame so the markers
		/// track the creatures' final positions - none while the game logs out or quits, whose creatures are being
		/// destroyed
		/// </summary>
		internal static void UpdateMarkers()
		{
			Player player = Player.m_localPlayer;
			if (instance == null || player == null)
			{
				return;
			}
			if (Game.instance != null && Game.instance.IsShuttingDown())
			{
				instance.marked.Clear();
			}
			else
			{
				CreatureConfig.GetMarked(player, instance.marked);
			}
			instance.markers.Update(instance.marked, player);
			instance.mapMarkers.Update(instance.marked, player);
		}

		/// <summary>
		/// Hides the markers on screen as the game starts logging out or quitting (see GameShutdownPatch)
		/// </summary>
		internal static void HideMarkers()
		{
			if (instance != null)
			{
				instance.markers.Hide();
			}
		}

		/// <summary>
		/// Removes the markers, stops watching the config file and removes the patches when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			instance = null;
			markers.Destroy();
			mapMarkers.Destroy();
			Watcher?.Dispose();
			portalPreviewHarmony?.UnpatchSelf();
			ModSwitch.Stop();
		}
	}
}
