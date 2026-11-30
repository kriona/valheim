using System.Collections.Generic;

namespace CreatureMarker
{
	/// <summary>
	/// A dungeon's door - its entrance outside, or its exit inside - with its height measured the first time it is marked
	/// </summary>
	internal class WorldDungeonDoor
	{
		/// <summary>
		/// The door, which takes the player into or out of the dungeon
		/// </summary>
		public Teleport source;

		/// <summary>
		/// How far the top of the door sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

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
