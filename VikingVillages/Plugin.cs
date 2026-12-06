using BepInEx;
using BepInEx.Configuration;
using Kriona.Ground;
using Kriona.Shared;
using Kriona.Talk;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
	[BepInDependency(VillageNameHud.ClockGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.VikingVillages";
		public const string PluginName = "Viking Villages";
		public const string PluginVersion = "1.0.0";

		private const string VikingGearSection = "Viking Gear";
		private const string DvergrVikingsSection = "Dvergr Vikings";
		private const string ControlsSection = "Controls";
		private const string DisplaySection = "Display";
		private const string LivestockSection = "Livestock";
		private const string DebugSection = "Debug";

		/// <summary>
		/// The plugin's log, with the time in front of each line while a test run is going (see TestLog)
		/// </summary>
		internal static StampedLog Log;

		/// <summary>
		/// The percent chance a dvergr viking drops each piece of its gear when it dies, and the most pieces it drops
		/// </summary>
		public static ConfigEntry<float> DvergrGearDropChance;
		public static ConfigEntry<int> DvergrGearDropMax;

		private ConfigWatcher watcher;

		/// <summary>
		/// Binds the settings, Enabled first, watches the config file for changes and applies the patches
		/// </summary>
		private void Awake()
		{
			Log = new StampedLog(Logger);
			TestLog.Start(Logger);
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			ModSwitch.Bind(Config, true);
			VikingSettings.HelmetChance = Config.Bind(VikingGearSection, "HelmetChance", 50, new ConfigDescription("Percent chance that a PC viking also wears its armor set's helmet - from the Mountains on, every one wears one", new AcceptableValueRange<int>(0, 100)));
			VikingSettings.CapeChance = Config.Bind(VikingGearSection, "CapeChance", 50, new ConfigDescription("Percent chance that a PC viking also wears its armor set's cape - from the Mountains on, every one wears one", new AcceptableValueRange<int>(0, 100)));
			DvergrGearDropChance = Config.Bind(DvergrVikingsSection, "GearDropChance", 5f, new ConfigDescription("Percent chance that a dvergr viking drops each piece of its gear when it dies", new AcceptableValueRange<float>(0f, 100f)));
			DvergrGearDropMax = Config.Bind(DvergrVikingsSection, "GearDropMax", 2, new ConfigDescription("Most pieces of gear a dvergr viking drops", new AcceptableValueRange<int>(0, 10)));
			Livestock.Untameable = Config.Bind(LivestockSection, "UntameableLivestock", true, "Villages keep deer, hares and seals in their pens too - animals you can't tame, kept calm so they stay put");
			AltKey.Key = Config.Bind(ControlsSection, AltKey.SettingName, new KeyboardShortcut(KeyCode.LeftShift), "Key to hold while pressing the use key to rename a Viking or unclaim your bed, and while pressing V at a village's fire to disband it - a Unity KeyCode name, e.g. LeftShift, LeftControl or LeftAlt. Either side of Ctrl, Shift, Alt and Command counts, and None uses the game's Alt Place key");
			LockKey.Key = Config.Bind(ControlsSection, LockKey.SettingName, new KeyboardShortcut(KeyCode.K), "Key to press while looking at a door to close it to the Vikings or open it again, or at a chest in a village to keep them out of it or let them use it again - a Unity KeyCode name, optionally with modifiers, e.g. K or LeftShift + K. None uses AltKey with the use key instead. A gamepad always uses the game's own alternate button with the use key");
			ChairStand.StandBeside = Config.Bind(ControlsSection, ChairStand.SettingName, true, "Getting up from a chair, you stand beside it when there's room, rather than on the seat or the table in front of it - false leaves it to the game");
			VikingSkillBars.Enabled = Config.Bind(DisplaySection, VikingSkillBars.SettingName, true, "With Skill Progress installed and turned on, shows a bar with the skill's icon under the health bar of a Viking you know while they train a skill");
			StampedLog.Debug = Config.Bind(DebugSection, StampedLog.SettingName, false, "Writes what the villages and Vikings are doing to the BepInEx console and LogOutput.log, for tracking down bugs - warnings and errors are written either way, and a test run (kri_vv_testlog) saves every line to its own file");
			PlanBuildReload.Enabled = Config.Bind(DebugSection, PlanBuildReload.SettingName, false, "With PlanBuild installed, keeps its blueprints in step with the files in its search directory while the game runs - a blueprint file added there is loaded onto the Blueprint Rune, one changed, or whose thumbnail changed, is loaded again and one deleted is removed, for designing the village buildings");
			SpeechBubbles.NameOf = VikingSpeech.BubbleName;
			NavmeshPoints.PassedUnderGround = NavmeshPoints.CountPassedUnderGround;
			FlameEscape.Logged = FireDodge.Log;
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			// Each player's keys, what they see and what their log gets are their own, so a server's don't replace them
			ConfigSync.Init(Config, AltKey.SettingName, LockKey.SettingName, ChairStand.SettingName, VikingSkillBars.SettingName, StampedLog.SettingName, PlanBuildReload.SettingName);
			KeyClaims.Add(VillageArea.AreaKey, VillageArea.KeyTaken);
			KeyClaims.Add(VillageNames.NameKey, VillageArea.NameKeyTaken);
			KeyClaims.Add(VillageStock.StockKey, VillageStock.KeyTaken);
			KeyClaims.Add(VikingInventory.InventoryKey, VikingInventory.KeyTaken);
			KeyClaims.Add(VillageTradeWindow.TradeKey, VillageTradeWindow.TakesKey);
			KeyClaims.Add(KeyCode.Return, () => TraderWindow.TakesEnter(KeyCode.Return));
			KeyClaims.Add(KeyCode.KeypadEnter, () => TraderWindow.TakesEnter(KeyCode.KeypadEnter));
			KeyClaims.Add(LockKey.MainKey, LockKey.KeyTaken);
			KeyClaims.Add(CityPlayerHouse.BuyKey, CityPlayerHouse.KeyTaken);
			KeyClaims.Add(VillageDebugPanel.PanelKey, VillageDebugPanel.KeyTaken);
			KeyClaims.Add(DebugCopy.CopyKey, DebugCopy.KeyTaken);
			ModSwitch.Start(PluginGuid, VillageSwitch.OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved and shares or puts back the server's settings after a
		/// change, and while the mod is on, lays the paths of villages as they load, picks where the world's cities go and
		/// builds them as they load, joins their hubs' portals and opens and closes their gates (see CitySites, CityBuilder, CityHub and CityGates), keeps track of the villages this client looks after -
		/// their night watch, their records, the vikings they're missing, the gear they're working toward (see
		/// VillageLife.UpdateGoals), their quests (see VillageQuests), their events (see VillageEvents) and their carts (see VillageCarts) - moves a player who spawned a village out of
		/// anything built on them as it goes up (see VillageSpawnCommand), starts a quest from the console once the
		/// server has planned its road (see QuestCommand), tames the farms' pen animals that came
		/// out wild, closes the door or chest looked at to the vikings with the lock key (see LockKey), lets the people of
		/// a village squeeze past each other, buys a city's Player House from the Jarl looked at with its key (see
		/// CityPlayerHouse.UpdateKey) (see CrowdPassing), shows the villages' areas the player turns on and the pieces
		/// waiting to be built back while they hold a building tool (see RebuildGhosts), notes the villages' reach for running all of a village
		/// the player is in (see VillageSimulation), works out on the server the Viking wards each player's game runs the
		/// areas around (see WardSimulation), moves a dedicated server's own area to the village it runs (see
		/// ServerVillageRun), keeps the news the vikings tell and watches for more (see VikingNewsStore and
		/// VikingNewsWatch) and the news the villages hear of each other (see NeighborNews), has the dvergr's outposts hire their vikings (see DvergrVikingSpawns), links the ladders for the vikings to climb (see LadderLinks), shows the
		/// name of the village the player is in at the top of the screen (see VillageNameHud) and its debug summary
		/// in the sidebar when it's turned on (see VillageDebugPanel), copies a bonfire's or viking's debug summary (see
		/// DebugCopy), runs the test log's checks (see TestLog) and loads PlanBuild's blueprints again as their files
		/// change when that's turned on (see PlanBuildReload)
		/// </summary>
		private void Update()
		{
			watcher.Update();
			ConfigSync.Update();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			VillagePaths.Update();
			CitySites.Update();
			CitySiteScan.Update();
			CityBuilder.Update();
			PortalVillageQueue.Update();
			CitySetupQueue.Update();
			CityHub.Update();
			CityGates.Update();
			VillagePortals.Update();
			VillageWatch.Update();
			VillageRespawn.Update();
			VillageSpawnCommand.Update();
			QuestCommand.Update();
			VillageTravel.Update();
			TravelMapPins.Update();
			VillageDisband.Update();
			VillageLivestock.Update();
			VillageLife.UpdateNaming();
			LockKey.Update();
			CrowdPassing.Update();
			VillageLife.UpdateGoals();
			VillageQuests.Update();
			VillageEvents.Update();
			Merchant.Update();
			TraderMapSearch.Update();
			TraderMapSearch.UpdateShownCamps();
			TraderWindow.Prefetch();
			VikingSpeech.UpdateHelpCalls();
			GhostPlayers.Update();
			FiresideSpeech.Update();
			VillageJoker.Update();
			PortalArrivals.Update();
			VikingInventory.Update();
			VillageTradeWindow.UpdateKey();
			CityPlayerHouse.UpdateKey();
			ValkyrieSighting.Update();
			VikingConcernSpeech.Update();
			VillageArea.Update();
			RebuildGhosts.Update();
			VillageMapPins.Update();
			VillageNameList.Update();
			VillagePlannedNames.Update();
			VillageBases.Update();
			SleepSkip.Update();
			VillageFireSound.Update();
			VillageGroundPaths.Update();
			VillageStock.Update();
			VillageCarts.Update();
			VillageSimulation.Update();
			WardSimulation.Update();
			ServerVillageRun.Update();
			VikingNewsStore.Update();
			VikingNewsWatch.Update();
			NeighborNews.Update();
			DvergrVikingSpawns.Update();
			LadderLinks.Update();
			VillageNameHud.Update();
			VillageDebugPanel.Update();
			DebugCopy.Update();
			TestLog.Update();
			PlanBuildReload.Update();
		}

		/// <summary>
		/// Stops watching the config file and PlanBuild's blueprints, ends a test run and stops watching Unity's exceptions, and removes the patches
		/// when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			PlanBuildReload.Stop();
			TestLog.Stop();
			ModSwitch.Stop();
			HiddenPrefabs.Stop();
		}
	}
}
