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
	[BepInDependency(DvergrPiecesNotBuildableGuid, BepInDependency.DependencyFlags.SoftDependency)]
	public class Plugin : BaseUnityPlugin
	{
		public const string PluginGuid = "kriona.VikingVillages";
		public const string PluginName = "Viking Villages";
		public const string PluginVersion = "1.0.0";

		/// <summary>
		/// The ID that has Dvergr Build Pieces, which comes with this mod, start with its pieces off the hammer - no
		/// plugin has it, so the dependency only tells Dvergr Build Pieces
		/// </summary>
		private const string DvergrPiecesNotBuildableGuid = "kriona.DvergrBuildPieces.NotBuildableByPlayer";

		private const string VillagesSection = "Villages";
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
		/// Binds the settings, Enabled first, watches the config file for changes, adds the content packs and applies the
		/// patches
		/// </summary>
		private void Awake()
		{
			Log = new StampedLog(Logger);
			TestLog.Start(Logger);
			VikingMod.Init(PluginGuid, PluginName, PluginVersion, Logger);
			ModSwitch.Bind(Config, true);
			DvergrGearDropChance = Config.Bind(DvergrVikingsSection, "GearDropChance", 5f, new ConfigDescription("Percent chance that a dvergr viking drops each piece of its gear when it dies", new AcceptableValueRange<float>(0f, 100f)));
			DvergrGearDropMax = Config.Bind(DvergrVikingsSection, "GearDropMax", 2, new ConfigDescription("Most pieces of gear a dvergr viking drops", new AcceptableValueRange<int>(0, 10)));
			VillageSites.Bind(Config, VillagesSection);
			Livestock.Untameable = Config.Bind(LivestockSection, "UntameableLivestock", true, "Villages keep deer, hares and seals in their pens too - animals you can't tame, kept calm so they stay put");
			AltKey.Key = Config.Bind(ControlsSection, AltKey.SettingName, new KeyboardShortcut(KeyCode.LeftShift), "Key to hold while pressing the use key to rename a Viking or unclaim your bed, and while pressing V at a village's fire to disband it - a Unity KeyCode name, e.g. LeftShift, LeftControl or LeftAlt. Either side of Ctrl, Shift, Alt and Command counts, and None uses the game's Alt Place key");
			LockKey.Key = Config.Bind(ControlsSection, LockKey.SettingName, new KeyboardShortcut(KeyCode.K), "Key to press while looking at a door to close it to the Vikings or open it again, or at a chest in a village to keep them out of it or let them use it again - a Unity KeyCode name, optionally with modifiers, e.g. K or LeftShift + K. None uses AltKey with the use key instead. A gamepad always uses the game's own alternate button with the use key");
			ChairStand.StandBeside = Config.Bind(ControlsSection, ChairStand.SettingName, true, "Getting up from a chair, you stand on the floor in the direction you're heading, or on another side of the chair when there's no room there, rather than on the seat or the table in front of it - false leaves it to the game");
			VikingSkillBars.Enabled = Config.Bind(DisplaySection, VikingSkillBars.SettingName, true, "With Skill Progress installed and turned on, shows a bar with the skill's icon under the health bar of a Viking you know while they train a skill");
			StampedLog.Debug = Config.Bind(DebugSection, StampedLog.SettingName, false, "Writes what the villages and Vikings are doing to the BepInEx console and LogOutput.log, for tracking down bugs - warnings and errors are written either way, and a test run (vv_testlog) saves every line to its own file");
			SpeechBubbles.NameOf = VikingSpeech.BubbleName;
			NavmeshPoints.PassedUnderGround = NavmeshPoints.CountPassedUnderGround;
			FlameEscape.Logged = FireDodge.Log;
			watcher = new ConfigWatcher(Config, Logger, PluginName);
			// Each player's keys, what they see and what their log gets are their own, so a server's don't replace them
			ConfigSync.Init(Config, AltKey.SettingName, LockKey.SettingName, ChairStand.SettingName, VikingSkillBars.SettingName, StampedLog.SettingName);
			KeyClaims.Add(VillageArea.AreaKey, VillageArea.KeyTaken);
			KeyClaims.Add(VillageNames.NameKey, VillageArea.NameKeyTaken);
			KeyClaims.Add(VillageStock.StockKey, VillageStock.KeyTaken);
			KeyClaims.Add(VikingInventory.InventoryKey, VikingInventory.KeyTaken);
			KeyClaims.Add(ShopKey.TradeKey, ShopKey.TakesKey);
			KeyClaims.Add(KeyCode.Return, () => TraderWindow.TakesEnter(KeyCode.Return));
			KeyClaims.Add(KeyCode.KeypadEnter, () => TraderWindow.TakesEnter(KeyCode.KeypadEnter));
			KeyClaims.Add(LockKey.MainKey, LockKey.KeyTaken);
			KeyClaims.Add(CityPlayerHouse.BuyKey, CityPlayerHouse.KeyTaken);
			KeyClaims.Add(VillageDebugPanel.PanelKey, VillageDebugPanel.KeyTaken);
			KeyClaims.Add(DebugCopy.CopyKey, DebugCopy.KeyTaken);
			ContentPacks.Load(Paths.PluginPath);
			ModSwitch.Start(PluginGuid, VillageSwitch.OnSwitched);
			Logger.LogInfo(PluginName + " " + PluginVersion + " loaded");
		}

		/// <summary>
		/// Reads the config file again once it has been saved and shares or puts back the server's settings after a
		/// change, and while the mod is on, lays the paths of villages as they load, picks where the world's cities go and
		/// builds them as they load, joins their hubs' portals and opens and closes their gates (see CitySites, CityBuilder, CityHub and CityGates), grows the cities' bushes back (see CityRegrowth), adds the farms the world needs for its villages in each biome (see VillageSites), keeps track of the villages this client looks after -
		/// their night watch, their records and the missing pieces worked out from them (see VillageRecords.UpdateScans), the vikings they're missing, the gear they're working toward (see
		/// VillageLife.UpdateGoals), their quests (see VillageQuests), their events (see VillageEvents) and their carts (see VillageCarts) - runs the Sailing, Flight of the Valkyries and Valkyries Drake Raid Assist world events (see SailingEvent, ValkyrieFlightEvent and ValkyrieRaidEvent), moves a player who spawned a village out of
		/// anything built on them as it goes up (see VillageSpawnCommand), takes a player touring the villages on to the next (see VillageTourCommand), starts a quest from the console once the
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
		/// DebugCopy), runs the test log's checks (see TestLog) and seats a Viking by the main menu's fire (see MenuViking)
		/// </summary>
		private void Update()
		{
			watcher.Update();
			ConfigSync.Update();
			TravelPlanner.ForgetVillageZdos();
			if (!ModSwitch.IsOn)
			{
				return;
			}
			// Each part is timed for the test log, which leaves it untimed while no run is going
			long start = PerfLog.Start();
			VillagePaths.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillagePaths", start);
			CitySites.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CitySites", start);
			VillageSites.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageSites", start);
			CitySiteScan.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CitySiteScan", start);
			HarborSiteScan.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "HarborSiteScan", start);
			AshlandsSiteScan.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "AshlandsSiteScan", start);
			CalmWater.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CalmWater", start);
			HarborBiome.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "HarborBiome", start);
			CityNaming.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityNaming", start);
			CityBuilder.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityBuilder", start);
			CityOutpostSearch.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityOutpostSearch", start);
			CityOutpostBuilder.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityOutpostBuilder", start);
			CityRegrowth.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityRegrowth", start);
			PortalVillageQueue.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "PortalVillageQueue", start);
			CitySetupQueue.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CitySetupQueue", start);
			CityHub.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityHub", start);
			CityGates.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityGates", start);
			CityInn.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityInn", start);
			VillagePortals.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillagePortals", start);
			VillageWatch.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageWatch", start);
			VillageRespawn.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageRespawn", start);
			VillageRecords.UpdateScans();
			PieceGone.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageRecords", start);
			VillageSpawnCommand.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageSpawnCommand", start);
			VillageTourCommand.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageTourCommand", start);
			QuestCommand.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "QuestCommand", start);
			VillageTravel.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageTravel", start);
			TravelMapPins.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "TravelMapPins", start);
			VillageDisband.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageDisband", start);
			VillageLivestock.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageLivestock", start);
			VillageLife.UpdateNaming();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageLife naming", start);
			LockKey.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "LockKey", start);
			CrowdPassing.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CrowdPassing", start);
			PartnerEmotes.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "PartnerEmotes", start);
			VillageLife.UpdateGoals();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageLife goals", start);
			CityLedger.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "CityLedger", start);
			VillageQuests.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageQuests", start);
			VillageEvents.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageEvents", start);
			SailingEvent.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "SailingEvent", start);
			ValkyrieFlightEvent.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "ValkyrieFlightEvent", start);
			ValkyrieRaidEvent.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "ValkyrieRaidEvent", start);
			HarborFlights.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "HarborFlights", start);
			Merchant.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "Merchant", start);
			TraderMapSearch.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "TraderMapSearch", start);
			TraderMapSearch.UpdateShownCamps();
			start = PerfLog.Next(PerfLog.ModGroup, "TraderMapSearch shown camps", start);
			TraderWindow.Prefetch();
			start = PerfLog.Next(PerfLog.ModGroup, "TraderWindow prefetch", start);
			VikingSpeech.UpdateHelpCalls();
			start = PerfLog.Next(PerfLog.ModGroup, "VikingSpeech help calls", start);
			GhostPlayers.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "GhostPlayers", start);
			FiresideSpeech.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "FiresideSpeech", start);
			VillageJoker.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageJoker", start);
			VillageProviders.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageProviders", start);
			PortalArrivals.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "PortalArrivals", start);
			VikingInventory.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VikingInventory", start);
			ShopKey.UpdateKey();
			start = PerfLog.Next(PerfLog.ModGroup, "ShopKey", start);
			CityPlayerHouse.UpdateKey();
			start = PerfLog.Next(PerfLog.ModGroup, "CityPlayerHouse key", start);
			VillageLife.UpdateRespawnAid();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageLife respawn aid", start);
			ValkyrieSighting.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "ValkyrieSighting", start);
			VikingConcernSpeech.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VikingConcernSpeech", start);
			VillageArea.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageArea", start);
			RebuildGhosts.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "RebuildGhosts", start);
			VillageMapPins.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageMapPins", start);
			VillageNameList.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageNameList", start);
			VillagePlannedNames.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillagePlannedNames", start);
			VillageBases.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageBases", start);
			SleepSkip.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "SleepSkip", start);
			VillageFireSound.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageFireSound", start);
			VillageGroundPaths.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageGroundPaths", start);
			VillageStock.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageStock", start);
			VillageCarts.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageCarts", start);
			VillageSimulation.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageSimulation", start);
			WardSimulation.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "WardSimulation", start);
			ServerVillageRun.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "ServerVillageRun", start);
			VikingNewsStore.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VikingNewsStore", start);
			VikingNewsWatch.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VikingNewsWatch", start);
			NeighborNews.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "NeighborNews", start);
			DvergrVikingSpawns.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "DvergrVikingSpawns", start);
			LadderLinks.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "LadderLinks", start);
			SeamLinks.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "SeamLinks", start);
			JumpLinks.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "JumpLinks", start);
			VillageNameHud.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageNameHud", start);
			VillageDebugPanel.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "VillageDebugPanel", start);
			DebugCopy.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "DebugCopy", start);
			TestLog.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "TestLog", start);
			HiveWatch.Update();
			start = PerfLog.Next(PerfLog.ModGroup, "HiveWatch", start);
			MenuViking.Update();
			PerfLog.End(PerfLog.ModGroup, "MenuViking", start);
		}

		/// <summary>
		/// Stops watching the config file, ends a test run and stops watching Unity's exceptions, and removes the patches
		/// when the plugin unloads
		/// </summary>
		private void OnDestroy()
		{
			watcher?.Dispose();
			TestLog.Stop();
			ModSwitch.Stop();
			HiddenPrefabs.Stop();
		}
	}
}
