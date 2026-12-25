using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using Kriona.Join;
using Kriona.Shared;

namespace DvergrBuildPieces
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(DvergrCategory.JotunnGuid, BepInDependency.DependencyFlags.SoftDependency)]
	[BepInDependency(BlueprintCopy.PlanBuildGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.DvergrBuildPieces";
		public const string PluginName = "Dvergr Build Pieces";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The plugin's log
		/// </summary>
		internal static ManualLogSource Log;

		/// <summary>
		/// The ID a mod that comes with this one names in a soft dependency to have BuildableByPlayer start false, as
		/// Viking Villages does - no plugin has it, so BepInEx passes over the dependency
		/// </summary>
		public const string NotBuildableByPlayerGuid = "kriona.DvergrBuildPieces.NotBuildableByPlayer";

		/// <summary>
		/// Whether players can build the Dvergr wood pieces with the hammer
		/// </summary>
		internal static ConfigEntry<bool> BuildableByPlayer;

		/// <summary>
		/// Whether players can build the curved walls and floors in the game's wood with the hammer
		/// </summary>
		internal static ConfigEntry<bool> CurvedWoodPieces;

		/// <summary>
		/// Whether overlapping build pieces are kept from flickering, how far apart their surfaces are kept in
		/// millimeters, and which pieces are drawn in front (see PieceDepth)
		/// </summary>
		internal static ConfigEntry<bool> StopFlicker;
		internal static ConfigEntry<float> Spacing;
		internal static ConfigEntry<string> Ranks;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = Logger;
			ConfigEntry<bool> enabled = ModSwitch.Bind(Config);
			BuildableByPlayer = Config.Bind("General", "BuildableByPlayer", !AskedNotBuildable(), "Puts the Dvergr wood pieces on the hammer for players to build - false leaves them off, except for a player with build costs turned off, while those already built stay Dvergr wood. Starts false when a mod that comes with this one asks it to, like Viking Villages");
			BuildableByPlayer.SettingChanged += (sender, args) => OnBuildableChanged();
			CurvedWoodPieces = Config.Bind("General", "CurvedWoodPieces", false, "Puts the curved walls, beams and floors on the hammer in the game's wood too, costing wood at a workbench - false leaves them off, except for a player with build costs turned off, while those already built stay curved");
			CurvedWoodPieces.SettingChanged += (sender, args) => OnBuildableChanged();
			StopFlicker = Config.Bind("Flicker", "StopFlicker", true, "Keeps build pieces from flickering where they overlap, like a beam snapped to a pole, by drawing one in front of the other - false draws them as the game does");
			Spacing = Config.Bind("Flicker", "Spacing", 4f, new ConfigDescription("How far apart, in millimeters, overlapping pieces' surfaces are kept - each rank pushes a piece's surfaces out by this much more, and pieces of the same rank differ by up to this much. Raise it if pieces still flicker from far away", new AcceptableValueRange<float>(0.5f, 20f)));
			Ranks = Config.Bind("Flicker", "Ranks", "", "Pieces drawn in front of others where they overlap - prefab names with a rank from 0 to " + DepthRanks.MaxRank + ", like piece_dvergr_pole:2, wood_beam*:1. A higher rank is drawn in front, a * at the end of a name covers every prefab starting with what comes before it, and pieces not listed are rank 0");
			PieceDepth.ReadRanks();
			StopFlicker.SettingChanged += (sender, args) => OnDepthChanged();
			Spacing.SettingChanged += (sender, args) => OnDepthChanged();
			Ranks.SettingChanged += (sender, args) =>
			{
				PieceDepth.ReadRanks();
				OnDepthChanged();
			};
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			JoinChoice.Init(enabled, watcher);
			ModSwitch.Start(PluginGuid, OnSwitched);
			WarnIfUnplaceable();
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Says in the log why the Dvergr pieces aren't on the hammer when they can't be placed, while the mod is on (see
		/// DvergrPieces.Placeable)
		/// </summary>
		private static void WarnIfUnplaceable()
		{
			if (ModSwitch.IsOn && !DvergrPieces.Placeable())
			{
				Log.LogError("The Dvergr wood pieces are left off the hammer - another mod's broken patch of Player.PlacePiece or Piece.SetCreator kept this mod from patching them, so other players couldn't see the pieces placed. Updating or removing that mod, the one loaded just before the first HarmonyX error about that method, puts them back");
			}
		}

		/// <summary>
		/// Puts the Dvergr wood pieces on the hammer and the Dvergr pieces in their category, dresses those loaded
		/// meanwhile, pushes out every loaded piece's meshes, gives the game's spiral staircases their drawn icons and its
		/// hexagonal gate its Dvergr Town name, and gives pieces built like another that piece's snap points as the mod is
		/// turned on, and takes them off the hammer, puts the Dvergr pieces back in their own categories, puts every loaded
		/// one back to a wood piece, puts every piece's meshes and the game's icons and name back and takes the
		/// snap points away as it's turned off
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		private static void OnSwitched(bool on)
		{
			if (on)
			{
				WarnIfUnplaceable();
				DvergrPieces.AddToHammer();
				HexagonalGate.Apply(true);
				DvergrPieces.DressLoaded();
				PieceDepth.ShiftAll();
			}
			else
			{
				DvergrCategory.PutBack();
				DvergrPieces.RemoveFromHammer();
				DvergrPieces.UndressAll();
				HexagonalGate.Apply(false);
				PieceDepth.RestoreAll();
			}
			SpiralIcons.Apply(on);
			BorrowedSnapPoints.ApplyAll(on);
			DvergrPieces.Refresh();
		}

		/// <summary>
		/// Pushes out every loaded piece's meshes anew, or puts them back, as StopFlicker, Spacing or Ranks change, while
		/// the mod is on
		/// </summary>
		private static void OnDepthChanged()
		{
			if (ModSwitch.IsOn)
			{
				PieceDepth.ShiftAll();
			}
		}

		/// <summary>
		/// Whether any installed mod has a dependency on NotBuildableByPlayerGuid - every plugin's dependencies are read
		/// before any of them wakes, so it's found whichever loads first
		/// </summary>
		/// <returns>True when a mod asks for the pieces to start off the hammer</returns>
		private static bool AskedNotBuildable()
		{
			foreach (PluginInfo info in Chainloader.PluginInfos.Values)
			{
				foreach (BepInDependency dependency in info.Dependencies)
				{
					if (dependency.DependencyGUID == NotBuildableByPlayerGuid)
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Puts the pieces on the hammer or takes them off as BuildableByPlayer or CurvedWoodPieces changes, while the mod
		/// is on (see DvergrPieces.Sync)
		/// </summary>
		private static void OnBuildableChanged()
		{
			if (ModSwitch.IsOn)
			{
				DvergrPieces.Sync();
			}
		}

		/// <summary>
		/// Reads the config file again once it has been saved, takes down the join question once its connection has gone,
		/// and makes the pieces a blueprint just placed the game's
		/// </summary>
		private void Update()
		{
			watcher.Update();
			JoinPrompt.Update();
			BlueprintPlacing.Update();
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
