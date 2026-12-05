using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the game's monsters spawn around the Vikings as they spawn around players - its spawns of each zone (see
	/// SpawnSystem), its spawners at locations (see CreatureSpawner) and its spawner buildings, like greydwarf nests
	/// (see SpawnArea) - so a village's outskirts get their monsters with no player near. Raids keep to the players
	/// </summary>
	/// <remarks>
	/// Each of the game's spawners only spawns with a player near it, through Player.IsPlayerInRange, and a zone's
	/// spawns through the players inside it (see SpawnSystem.GetPlayersInZone), around one of whom it picks where they
	/// come (see SpawnSystem.FindBaseSpawnPoint). While one of them decides, a living Viking - a PC, NPC or Dvergr Viking -
	/// counts as a player for those checks too, and a zone's spawns come around the players and Vikings inside it alike.
	/// A raid's own spawns come only around the players in the zone, as the game has them, since a raid is only ever
	/// on a player (see RandEventSystem)
	/// </remarks>
	internal static class SpawnNearVikings
	{
		/// <summary>
		/// Whether one of the game's spawners is deciding whether and where to spawn
		/// </summary>
		private static bool deciding;

		/// <summary>
		/// While a zone's spawns decide, whether the players and Vikings inside the zone have been noted, where they
		/// stand, and where the players among them stand
		/// </summary>
		private static bool noted;
		private static readonly List<Vector3> anchors = new List<Vector3>();
		private static readonly List<Vector3> playerAnchors = new List<Vector3>();

		/// <summary>
		/// While a zone's spawns decide, whether it's a raid's spawns being decided
		/// </summary>
		private static bool raidPass;

		/// <summary>
		/// The living Vikings loaded here, and the frame they were found in
		/// </summary>
		private static readonly List<Character> vikings = new List<Character>();
		private static int vikingsFrame = -1;

		/// <summary>
		/// Notes that one of the game's spawners is deciding, so the Vikings count as players for it
		/// </summary>
		public static void BeginDeciding()
		{
			deciding = true;
			noted = false;
			raidPass = false;
			anchors.Clear();
			playerAnchors.Clear();
		}

		/// <summary>
		/// Notes that the spawner is done deciding
		/// </summary>
		public static void EndDeciding()
		{
			deciding = false;
			noted = false;
			raidPass = false;
			anchors.Clear();
			playerAnchors.Clear();
		}

		/// <summary>
		/// Checks whether a living Viking is within a distance of a point, while a spawner decides - the way
		/// Player.IsPlayerInRange checks for a player
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The distance, in meters</param>
		/// <returns>True when one is, and a spawner is deciding</returns>
		public static bool VikingInRange(Vector3 point, float range)
		{
			if (!deciding)
			{
				return(false);
			}
			foreach (Character viking in Vikings())
			{
				if (Vector3.Distance(viking.transform.position, point) < range)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a living Viking within a distance of a point is making enough noise to be heard there, while a
		/// spawner decides (see Heard) - the way Player.IsPlayerInRange checks for a player making noise
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The distance, in meters</param>
		/// <param name="minNoise">The least noise that counts, in meters</param>
		/// <returns>True when one is, and a spawner is deciding</returns>
		public static bool VikingHeard(Vector3 point, float range, float minNoise)
		{
			if (!deciding)
			{
				return(false);
			}
			foreach (Character viking in Vikings())
			{
				if (Vector3.Distance(viking.transform.position, point) < range && Heard(range, viking.GetNoiseRange(), minNoise))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether someone within a spawner's range makes enough noise for it - their noise reaching as far as the
		/// range and at least the least it takes, the same rule as Player.IsPlayerInRange's
		/// </summary>
		/// <param name="range">The spawner's range, in meters</param>
		/// <param name="noise">How far their noise carries, in meters</param>
		/// <param name="minNoise">The least noise that counts, in meters</param>
		/// <returns>True when it's enough</returns>
		internal static bool Heard(float range, float noise, float minNoise)
		{
			return(range <= noise && noise >= minNoise);
		}

		/// <summary>
		/// Notes where the players and living Vikings inside a zone stand as its spawns decide, and when there are only
		/// Vikings, adds the local player to the zone's players as a stand-in, so the game goes on to spawn - where they
		/// come is picked around those noted (see FindSpawnPoint), never around the stand-in
		/// </summary>
		/// <param name="system">The zone's spawns</param>
		/// <param name="players">The players inside the zone, added to</param>
		public static void NoteZone(SpawnSystem system, List<Player> players)
		{
			if (!deciding)
			{
				return;
			}
			noted = true;
			anchors.Clear();
			playerAnchors.Clear();
			foreach (Player player in players)
			{
				playerAnchors.Add(player.transform.position);
			}
			anchors.AddRange(playerAnchors);
			foreach (Character viking in Vikings())
			{
				if (system.InsideZone(viking.transform.position))
				{
					anchors.Add(viking.transform.position);
				}
			}
			if (players.Count == 0 && anchors.Count > 0 && Player.m_localPlayer != null)
			{
				players.Add(Player.m_localPlayer);
			}
		}

		/// <summary>
		/// Notes whether a zone's spawns are deciding a raid's spawns or its own
		/// </summary>
		/// <param name="eventSpawners">True for a raid's</param>
		public static void NoteRaidPass(bool eventSpawners)
		{
			raidPass = eventSpawners;
		}

		/// <summary>
		/// Checks whether where a zone's spawns come is picked here - once the players and Vikings inside it are noted
		/// </summary>
		/// <returns>True when it is</returns>
		public static bool PicksSpawnPoint()
		{
			return(deciding && noted);
		}

		/// <summary>
		/// Picks where a zone's spawn comes, the way SpawnSystem.FindBaseSpawnPoint does - out from one of the players and
		/// Vikings inside it picked at random, between the spawn's least and most distance from them, at a point the
		/// spawn can come at, up to 20 tries - and for a raid's spawn, out from one of the players only
		/// </summary>
		/// <param name="system">The zone's spawns</param>
		/// <param name="spawn">The spawn</param>
		/// <param name="center">Set to where it comes</param>
		/// <returns>False when no point was found</returns>
		public static bool FindSpawnPoint(SpawnSystem system, SpawnSystem.SpawnData spawn, out Vector3 center)
		{
			center = Vector3.zero;
			List<Vector3> from = (raidPass ? playerAnchors : anchors);
			if (from.Count == 0)
			{
				return(false);
			}
			float least = ((spawn.m_spawnRadiusMin > 0f) ? spawn.m_spawnRadiusMin : 40f);
			float most = ((spawn.m_spawnRadiusMax > 0f) ? spawn.m_spawnRadiusMax : 80f);
			for (int i = 0; i < 20; i++)
			{
				Vector3 anchor = from[Random.Range(0, from.Count)];
				Vector3 direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
				Vector3 point = anchor + direction * Random.Range(least, most);
				if (system.IsSpawnPointGood(spawn, ref point))
				{
					center = point;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the living Vikings loaded here, found again once a frame - dropping any destroyed since they were found,
		/// as Unity destroys objects partway through a frame, between one spawner's pass and the next
		/// </summary>
		/// <returns>The Vikings</returns>
		private static List<Character> Vikings()
		{
			if (vikingsFrame == Time.frameCount)
			{
				for (int i = vikings.Count - 1; i >= 0; i--)
				{
					if (vikings[i] == null)
					{
						vikings.RemoveAt(i);
					}
				}
				return(vikings);
			}
			vikingsFrame = Time.frameCount;
			vikings.Clear();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character != null && !character.IsDead() && VikingCore.IsLivingViking(character))
				{
					vikings.Add(character);
				}
			}
			return(vikings);
		}
	}
}
