using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_spawnward console command, for trying out Viking wards - spawning one on the ground in front of the
	/// player (see VikingWard)
	/// </summary>
	internal static class WardSpawnCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_spawnward";

		/// <summary>
		/// How far in front of the player the ward goes, in meters
		/// </summary>
		private const float Ahead = 3f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- spawns a Viking ward on the ground " + Ahead.ToString("F0") + " meters in front of you, which keeps no one out, flashes when an enemy damages anything in its area and keeps the world running around it while you're within reach", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(VikingWard.PrefabName) : null);
			if (player == null || ZoneSystem.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (prefab == null)
			{
				args.Context.AddString("Couldn't find the Viking ward's prefab");
				return;
			}
			Vector3 facing = player.transform.forward;
			facing.y = 0f;
			facing = ((facing.sqrMagnitude > 0.01f) ? facing.normalized : Vector3.forward);
			Vector3 spot = player.transform.position + facing * Ahead;
			spot.y = ZoneSystem.instance.GetGroundHeight(spot);
			Object.Instantiate(prefab, spot, Quaternion.LookRotation(-facing));
			string message = "Spawned a Viking ward at " + Coords.Of(spot);
			Plugin.Log.LogInfo("Ward: " + message);
			args.Context.AddString(message);
		}
	}
}
