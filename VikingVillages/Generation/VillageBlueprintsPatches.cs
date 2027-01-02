using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Adds the vv_blueprints, vv_spawnvillage, vv_villagemap, vv_tourvillages, vv_spawncity, vv_tryharbor, vv_testlog, vv_quest, vv_serverrun, vv_travel,
	/// vv_spawnboat, vv_destroyboats, vv_spawnviking, vv_spawnvalkyrie, vv_cart, vv_event,
	/// vv_cityorders, vv_yule, vv_job, vv_trydvergr, vv_introduce, vv_spawnward and vv_wards commands when the console sets up its
	/// commands, and the yawn and stretch emotes (see PlayerPoses) - also while the mod is turned off, since the console
	/// sets them up only once, with the commands held back meanwhile (see CommandGuard and PlayerPoses)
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
			VillageTourCommand.Register();
			CitySpawnCommand.Register();
			CityOutpostCommand.Register();
			CitySiteScan.Register();
			HarborSiteScan.Register();
			AshlandsSiteScan.Register();
			HarborTryCommand.Register();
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
			JobCommand.Register();
			DvergrSheatheCommand.Register();
			TryDvergrCommand.Register();
			ShakeCommand.Register();
			DodgeCommand.Register();
			WolfLieCommand.Register();
			IntroduceCommand.Register();
			WardSpawnCommand.Register();
			WardListCommand.Register();
			PlayerPoses.Register();
		}
	}
}
