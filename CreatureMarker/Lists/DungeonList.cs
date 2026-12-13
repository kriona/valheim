using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// A dungeon's door - its entrance outside, or its exit inside - with its height measured the first time it is marked
	/// </summary>
	internal class WorldDungeonDoor
	{
		/// <summary>
		/// How far, in meters, a campfire can stand from an entrance and still hide it
		/// </summary>
		private const float CampfireRadius = 10f;

		/// <summary>
		/// Seconds between looks for a campfire by an entrance, since the markers are gathered every frame and the
		/// look goes through every piece loaded
		/// </summary>
		private const float CampfireCheckInterval = 2f;

		/// <summary>
		/// The campfire's prefab name
		/// </summary>
		private const string CampfirePrefab = "fire_pit";

		/// <summary>
		/// The door, which takes the player into or out of the dungeon
		/// </summary>
		public Teleport source;

		/// <summary>
		/// How far the top of the door sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

		/// <summary>
		/// Whether a campfire stood by the entrance at the last look
		/// </summary>
		private bool hasCampfire;

		/// <summary>
		/// The Time.time of the next look for a campfire
		/// </summary>
		private float nextCampfireCheck;

		/// <summary>
		/// Checks whether a campfire stands within CampfireRadius of the door, for an entrance outside,
		/// looking again every CampfireCheckInterval seconds
		/// </summary>
		/// <returns>True when one does, and always false for an exit inside a dungeon</returns>
		public bool HasCampfire()
		{
			if (Time.time < nextCampfireCheck)
			{
				return(hasCampfire);
			}
			nextCampfireCheck = Time.time + CampfireCheckInterval;
			hasCampfire = false;
			Vector3 position = source.transform.position;
			if (Character.InInterior(position))
			{
				return(false);
			}
			float radiusSquared = CampfireRadius * CampfireRadius;
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece == null || piece.gameObject.layer == Piece.s_ghostLayer)
				{
					continue;
				}
				if (Vector3.SqrMagnitude(piece.transform.position - position) > radiusSquared)
				{
					continue;
				}
				if (Utils.GetPrefabName(piece.gameObject) == CampfirePrefab)
				{
					hasCampfire = true;
					break;
				}
			}
			return(hasCampfire);
		}

		/// <summary>
		/// How far the top of the door sits above its position, measured the first time it is needed
		/// </summary>
		/// <returns>The height in meters</returns>
		public float GetHeight()
		{
			if (height < 0f)
			{
				height = NPC.MeasureHeight(source);
			}
			return(height);
		}

		/// <summary>
		/// The dungeon's name for an entrance, like "$location_forestcrypt", which the game shows on entering, or the
		/// door's own hover text for an exit, like "$location_exit"
		/// </summary>
		/// <returns>The name token</returns>
		public string GetNameToken()
		{
			if (string.IsNullOrEmpty(source.m_enterText))
			{
				return(source.m_hoverText);
			}
			return(source.m_enterText);
		}
	}

	/// <summary>
	/// The doors of the dungeons in the world, like burial chambers, troll caves and sunken crypts, gathered as their
	/// locations are created since the game keeps no list of them
	/// </summary>
	internal static class DungeonList
	{
		private static readonly List<WorldDungeonDoor> doors = new List<WorldDungeonDoor>();

		/// <summary>
		/// The doors that still exist
		/// </summary>
		/// <returns>The list, with destroyed doors removed</returns>
		public static List<WorldDungeonDoor> Get()
		{
			doors.RemoveAll((WorldDungeonDoor door) => (door.source == null));
			return(doors);
		}

		/// <summary>
		/// Checks whether a point is in the same place as the player - both outside, or both inside the same dungeon. Each
		/// dungeon's inside lies high above its entrance, in the same zone, so a monster or exit inside one in a zone next
		/// to the player's can be near enough to mark although no way leads there from inside the player's
		/// </summary>
		/// <param name="point">The point, like where a creature stands</param>
		/// <param name="player">Where the player stands</param>
		/// <returns>True when it is</returns>
		internal static bool SamePlace(Vector3 point, Vector3 player)
		{
			bool inside = Character.InInterior(point);
			if (inside != Character.InInterior(player))
			{
				return(false);
			}
			return(!inside || ZoneSystem.GetZone(point) == ZoneSystem.GetZone(player));
		}

		/// <summary>
		/// Empties the list, for when the mod is turned off
		/// </summary>
		public static void Clear()
		{
			doors.Clear();
		}

		/// <summary>
		/// Adds a location's doors that lead somewhere, removing the destroyed ones so the list stays as long as the
		/// doors loaded even while dungeons aren't marked
		/// </summary>
		/// <param name="location">The location that was just created</param>
		public static void Add(Location location)
		{
			doors.RemoveAll((WorldDungeonDoor entry) => (entry.source == null));
			foreach (Teleport source in location.GetComponentsInChildren<Teleport>(true))
			{
				if (source.m_targetPoint == null || Contains(source))
				{
					continue;
				}
				WorldDungeonDoor door = new WorldDungeonDoor();
				door.source = source;
				doors.Add(door);
			}
		}

		/// <summary>
		/// Checks whether a door is already in the list
		/// </summary>
		/// <param name="source">The door</param>
		/// <returns>True when it is</returns>
		private static bool Contains(Teleport source)
		{
			foreach (WorldDungeonDoor existing in doors)
			{
				if (existing.source == source)
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
