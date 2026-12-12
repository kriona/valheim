using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Adds the kri_vv_blueprints, kri_vv_spawnvillage, kri_vv_spawncity, kri_vv_testlog, kri_vv_quest, kri_vv_serverrun, kri_vv_travel,
	/// kri_vv_spawnboat, kri_vv_destroyboats, kri_vv_spawnviking, kri_vv_spawnvalkyrie, kri_vv_cart, kri_vv_event,
	/// kri_vv_yule, kri_vv_job, kri_vv_navmesh, kri_vv_introduce, kri_vv_spawnward, kri_vv_wards, kri_vv_levelground, kri_vv_undo,
	/// kri_vv_redo, kri_vv_repairbuild and kri_vv_dev commands when the console sets up its commands, the words heal takes (see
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
			CitySpawnCommand.Register();
			CitySiteScan.Register();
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
			DvergrSheatheCommand.Register();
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
