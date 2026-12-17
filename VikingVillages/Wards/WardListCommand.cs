using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The vv_wards console command, for checking that the world runs around Viking wards - listing the wards this
	/// game runs the areas around (see WardSimulation), how much of each area is loaded and run here and the Vikings in
	/// it (see WardDebug), the villages they leave out, any ward loaded here that isn't among them, and on the server, how
	/// many wards and villages it knows of and how many wards each player reaches
	/// </summary>
	internal static class WardListCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "vv_wards";

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- lists the Viking wards your game runs the world around, how much of each one's area is loaded and run by your game, the Vikings in it, the villages they leave out, and on the server, how many wards and villages it knows of and how many wards each player reaches", Run, isCheat: true);
		}

		/// <summary>
		/// Runs the command
		/// </summary>
		/// <param name="args">The command line</param>
		private static void Run(Terminal.ConsoleEventArgs args)
		{
			Player player = Player.m_localPlayer;
			if (player == null || ZNet.instance == null || ZDOMan.instance == null || ZoneSystem.instance == null || ZNetScene.instance == null)
			{
				args.Context.AddString("Load a world first");
				return;
			}
			if (!ServerCheck.Active)
			{
				args.Context.AddString("The server doesn't run Viking Villages, so no ward runs the world around it");
				return;
			}
			List<string> lines = new List<string>();
			Vector3 from = player.transform.position;
			List<Vector3> centers = WardSimulation.LocalCenters();
			List<Vector3> loaded = VikingWard.LoadedPositions();
			lines.Add("Your game runs the world around " + centers.Count + " Viking wards" + ((centers.Count > 0) ? ", in " + WardSimulation.LocalZoneCount() + " zones" : "") + " - each within " + WardSimulation.MostReach.ToString("F0") + " m of you, reached from your area or another's");
			for (int i = 0; i < centers.Count; i++)
			{
				AddWardLines(lines, i + 1, centers[i], from, loaded);
			}
			if (centers.Count > 0)
			{
				lines.Add("  Left out, as the wards would run only part of each: " + WardDebug.LeftOutLine());
			}
			foreach (Vector3 position in loaded)
			{
				if (WardDebug.FindNear(centers, position) < 0)
				{
					lines.Add("  Loaded but not run: " + Coords.Of(position) + " - " + Utils.DistanceXZ(from, position).ToString("F0") + " m away (the server finds a new ward within 10 seconds)");
				}
			}
			if (ZNet.instance.IsServer())
			{
				AddServerLines(lines);
			}
			foreach (string line in lines)
			{
				args.Context.AddString(line);
				Plugin.Log.LogInfo("Wards: " + line);
			}
		}

		/// <summary>
		/// Adds the lines about a ward this game runs the area around - where it is, how far away, whether it's loaded
		/// here, how much of its area is loaded and run here, and the Vikings in it
		/// </summary>
		/// <param name="lines">The lines, added to</param>
		/// <param name="number">Its place in the order the wards are reached, from 1</param>
		/// <param name="center">Where the ward is</param>
		/// <param name="from">Where the player is</param>
		/// <param name="loaded">Where the wards loaded here are</param>
		private static void AddWardLines(List<string> lines, int number, Vector3 center, Vector3 from, List<Vector3> loaded)
		{
			string ward = ((WardDebug.FindNear(loaded, center) >= 0) ? "ward loaded" : "ward not loaded");
			lines.Add("  " + number + ". " + Coords.Of(center) + " - " + Utils.DistanceXZ(from, center).ToString("F0") + " m away, " + ward + " - " + WardDebug.AreaLine(center));
			lines.Add("     Vikings: " + WardDebug.VikingsLine(center));
		}

		/// <summary>
		/// Adds the server's own lines - how many wards and villages it found in the world and how many wards each player
		/// reaches
		/// </summary>
		/// <param name="lines">The lines, added to</param>
		private static void AddServerLines(List<string> lines)
		{
			float age = WardSimulation.ScanAge();
			lines.Add("The server knows of " + WardSimulation.KnownCount() + " Viking wards and " + WardSimulation.KnownVillageCount() + " villages in the world - " + ((age < 0f) ? "it hasn't finished looking through the world for them yet" : "it last looked through the world for them " + age.ToString("F0") + " seconds ago"));
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				int reached = WardSimulation.ReachedCount(peer.m_uid);
				lines.Add("  " + peer.m_playerName + ": " + ((reached < 0) ? "not worked out yet" : reached + " wards"));
			}
		}
	}
}
