using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Adds the vv_blueprints, vv_spawnvillage, vv_villagemap, vv_spawncity, vv_testlog, vv_quest, vv_serverrun, vv_travel,
	/// vv_spawnboat, vv_destroyboats, vv_spawnviking, vv_spawnvalkyrie, vv_cart, vv_event,
	/// vv_cityorders, vv_yule, vv_job, vv_navmesh, vv_introduce, vv_spawnward, vv_wards, vv_levelground, vv_undo,
	/// vv_redo, vv_repairbuild and vv_dev commands when the console sets up its commands, the words heal takes (see
	/// HealCommand) and the yawn and stretch emotes (see PlayerPoses) - also while the mod is turned off, since the
	/// console sets them up only once, with the commands held back meanwhile (see CommandGuard, HealCommand and
	/// PlayerPoses)
	/// </summary>
	[HarmonyPatch(typeof(Terminal), nameof(Terminal.InitTerminal))]
	[KeepPatched]
	public static class VillageBlueprintsCommandPatch
	{
		/// <summary>
		/// Registers the commands after the game's own
		/// </summary>
		private static void Postfix()
		{
			VillageBlueprints.RegisterCommand();
			VillageSpawnCommand.Register();
			VillageMapCommand.Register();
			CitySpawnCommand.Register();
			CitySiteScan.Register();
			CityOrdersCommand.Register();
			TestLogCommand.Register();
			QuestCommand.Register();
			ServerVillageRun.RegisterCommand();
			TravelCommand.Register();
			BoatSpawnCommand.Register();
			BoatDestroyCommand.Register();
			VikingSpawnCommand.Register();
			KillVikingsCommand.Register();
			CartCommand.Register();
			EventCommand.Register();
			YuleHats.Register();
			HealCommand.Register();
			JobCommand.Register();
			NavmeshView.Register();
			DvergrSitCommand.Register();
			DvergrRideCommand.Register();
			DvergrSheatheCommand.Register();
			TraderLookCommand.Register();
			ShakeCommand.Register();
			WolfLieCommand.Register();
			IntroduceCommand.Register();
			WardSpawnCommand.Register();
			WardListCommand.Register();
			LevelGroundCommand.Register();
			UndoCommand.Register();
			RedoCommand.Register();
			RepairBuildCommand.Register();
			DevCommand.Register();
			MistCommand.Register();
			PlayerPoses.Register();
		}
	}
}
