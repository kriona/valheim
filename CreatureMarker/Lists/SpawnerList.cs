using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// A spawner in the world that keeps bringing out monsters until it is destroyed, like a greydwarf nest, a body pile
	/// or a bone pile, with its height measured the first time it is marked
	/// </summary>
	internal class WorldSpawner
	{
		/// <summary>
		/// The spawner
		/// </summary>
		public SpawnArea source;

		/// <summary>
		/// How far the top of the spawner sits above its position, or -1 until it has been measured
		/// </summary>
		private float height = -1f;

		/// <summary>
		/// The name token from the spawner's hover text, or null until it has been looked up
		/// </summary>
		private string nameToken;

		/// <summary>
		/// How far the top of the spawner sits above its position, measured the first time it is needed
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
		/// The spawner's name token, like "$enemy_draugrspawner", which the game shows when hovering over it
		/// </summary>
		/// <returns>The name token, or the prefab name split into words when it has no hover text</returns>
		public string GetNameToken()
		{
			if (nameToken == null)
			{
				nameToken = CreatureConfig.GetSpawnerNameToken(source.gameObject);
			}
			return(nameToken);
		}
	}

	/// <summary>
	/// The spawners in the world, gathered as they are created since the game keeps no list of them
	/// </summary>
	internal static class SpawnerList
	{
		private static readonly List<WorldSpawner> spawners = new List<WorldSpawner>();

		/// <summary>
		/// The spawners never marked and given no line in the config file, by prefab name - the Kvastur's, which has
		/// nothing to see, only the spawn area itself
		/// </summary>
		private static readonly HashSet<string> hidden = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase) { "Spawner_Kvastur" };

		/// <summary>
		/// Checks whether a spawner is never marked and gets no line in the config file
		/// </summary>
		/// <param name="prefabName">The spawner's prefab name</param>
		/// <returns>True when it's hidden</returns>
		public static bool IsHidden(string prefabName)
		{
			return(hidden.Contains(prefabName));
		}

		/// <summary>
		/// The spawners that still exist
		/// </summary>
		/// <returns>The list, with destroyed spawners removed</returns>
		public static List<WorldSpawner> Get()
		{
			spawners.RemoveAll((WorldSpawner spawner) => (spawner.source == null));
			return(spawners);
		}

		/// <summary>
		/// Empties the list, for when the mod is turned off
		/// </summary>
		public static void Clear()
		{
			spawners.Clear();
		}

		/// <summary>
		/// Adds a spawner, unless it's hidden (see IsHidden), removing the destroyed ones so the list stays as long as the
		/// spawners loaded even while spawners aren't marked
		/// </summary>
		/// <param name="source">The spawner that was just created</param>
		public static void Add(SpawnArea source)
		{
			spawners.RemoveAll((WorldSpawner entry) => (entry.source == null));
			if (IsHidden(Utils.GetPrefabName(source.gameObject)))
			{
				return;
			}
			foreach (WorldSpawner existing in spawners)
			{
				if (existing.source == source)
				{
					return;
				}
			}
			WorldSpawner spawner = new WorldSpawner();
			spawner.source = source;
			spawners.Add(spawner);
		}
	}
}
