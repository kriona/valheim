using System;
using HarmonyLib;
using Kriona.Shared;

namespace VikingVillages
{
	/// <summary>
	/// Writes the groups on the road, and those waiting to come into their village, as the world saves (see
	/// VillageTravel.SaveWithWorld) - also while the mod is turned off, since the groups it took in before are only kept
	/// there
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.PrepareSave))]
	[KeepPatched]
	public static class TravelSavePatch
	{
		/// <summary>
		/// Writes them before the game copies the world's objects for the save
		/// </summary>
		private static void Prefix()
		{
			VillageTravel.SaveWithWorld();
		}
	}

	/// <summary>
	/// Notes while a console command runs, so a PC viking it spawns out in the wild starts out lost (see
	/// VillageTravel.NoteSpawned) - the game's spawn command, and any other mod's that spawns through a console command
	/// </summary>
	[HarmonyPatch(typeof(Terminal.ConsoleCommand), nameof(Terminal.ConsoleCommand.RunAction))]
	public static class ConsoleCommandSpawnPatch
	{
		/// <summary>
		/// Notes that a command is running
		/// </summary>
		private static void Prefix()
		{
			VillageTravel.CommandsRunning++;
		}

		/// <summary>
		/// Notes that the command is done, whether or not it threw
		/// </summary>
		/// <param name="__exception">What it threw, or null</param>
		/// <returns>The exception, so it's thrown on as usual</returns>
		private static Exception Finalizer(Exception __exception)
		{
			VillageTravel.CommandsRunning = Math.Max(0, VillageTravel.CommandsRunning - 1);
			return(__exception);
		}
	}
}
