using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The kri_vv_wards console command, for checking that the world runs around Viking wards - listing the wards this
	/// game runs the areas around (see WardSimulation), how much of each area is loaded and run here, any ward loaded
	/// here that isn't among them, and on the server, how many wards it knows of and how many each player reaches
	/// </summary>
	internal static class WardListCommand
	{
		/// <summary>
		/// The command's name
		/// </summary>
		private const string Command = "kri_vv_wards";

		/// <summary>
		/// How close a loaded ward is to a ward's position for it to be that ward, in meters
		/// </summary>
		private const float SameWard = 1f;

		/// <summary>
		/// Adds the command to the console
		/// </summary>
		public static void Register()
		{
			new Terminal.ConsoleCommand(Command, "- lists the Viking wards your game runs the world around, how much of each one's area is loaded and run by your game, and on the server, how many wards it knows of and how many each player reaches", Run, isCheat: true);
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
				lines.Add("  " + (i + 1) + ". " + Describe(centers[i], from, loaded));
			}
			foreach (Vector3 position in loaded)
			{
				if (FindNear(centers, position) < 0)
				{
					lines.Add("  Loaded but not run: " + position.ToString("F0") + " - " + Utils.DistanceXZ(from, position).ToString("F0") + " m away (the server finds a new ward within 10 seconds)");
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
		/// Describes a ward this game runs the area around - where it is, how far away, whether it's loaded here, and how
		/// many of its area's zones are loaded and its objects run and made here
		/// </summary>
		/// <param name="center">Where the ward is</param>
		/// <param name="from">Where the player is</param>
		/// <param name="loaded">Where the wards loaded here are</param>
		/// <returns>The line</returns>
		private static string Describe(Vector3 center, Vector3 from, List<Vector3> loaded)
		{
			List<Vector2s> zones = WardSimulation.ZonesAround(center);
			int zonesLoaded = 0;
			int objects = 0;
			int owned = 0;
			int made = 0;
			foreach (Vector2s zone in zones)
			{
				if (ZoneSystem.instance.IsZoneLoaded(zone))
				{
					zonesLoaded++;
				}
				List<ZDO> inZone = ZDOMan.instance.m_objectsBySector[ZoneSystem.SectorToIndex(zone).Sector];
				if (inZone == null)
				{
					continue;
				}
				foreach (ZDO zdo in inZone)
				{
					objects++;
					if (zdo.IsOwner())
					{
						owned++;
					}
					if (ZNetScene.instance.FindInstance(zdo) != null)
					{
						made++;
					}
				}
			}
			string ward = ((FindNear(loaded, center) >= 0) ? "ward loaded" : "ward not loaded");
			return(center.ToString("F0") + " - " + Utils.DistanceXZ(from, center).ToString("F0") + " m away, " + ward + " - " + zonesLoaded + " of " + zones.Count + " zones loaded, " + objects + " objects known here, " + owned + " run by your game, " + made + " made");
		}

		/// <summary>
		/// Adds the server's own lines - how many wards it found in the world and how many each player reaches
		/// </summary>
		/// <param name="lines">The lines, added to</param>
		private static void AddServerLines(List<string> lines)
		{
			lines.Add("The server knows of " + WardSimulation.KnownCount() + " Viking wards in the world");
			foreach (ZNetPeer peer in ZNet.instance.GetPeers())
			{
				int reached = WardSimulation.ReachedCount(peer.m_uid);
				lines.Add("  " + peer.m_playerName + ": " + ((reached < 0) ? "not worked out yet" : reached + " wards"));
			}
		}

		/// <summary>
		/// Finds the position in a list within SameWard of a point, seen from above
		/// </summary>
		/// <param name="positions">The positions</param>
		/// <param name="point">The point</param>
		/// <returns>Its index, or -1 when none is</returns>
		private static int FindNear(List<Vector3> positions, Vector3 point)
		{
			for (int i = 0; i < positions.Count; i++)
			{
				if (Utils.DistanceXZ(positions[i], point) < SameWard)
				{
					return(i);
				}
			}
			return(-1);
		}
	}
}
