using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The names of prefabs, like an item's drop prefab, and their stable hashes, worked out once a prefab - reading a
	/// Unity object's name makes a new string each time, and the vikings weigh what every slot of every chest holds by
	/// its prefab's name many times a second
	/// </summary>
	internal static class PrefabNames
	{
		/// <summary>
		/// The names and stable hashes of the prefabs looked up so far
		/// </summary>
		private static readonly Dictionary<GameObject, string> names = new Dictionary<GameObject, string>();
		private static readonly Dictionary<GameObject, int> hashes = new Dictionary<GameObject, int>();

		/// <summary>
		/// Gets a prefab's name
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>Its name, or null when there's no prefab</returns>
		public static string Of(GameObject prefab)
		{
			if (prefab == null)
			{
				return(null);
			}
			if (!names.TryGetValue(prefab, out string name))
			{
				name = prefab.name;
				names[prefab] = name;
			}
			return(name);
		}

		/// <summary>
		/// Gets the name of an item's drop prefab
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its prefab's name, or null when it has no prefab</returns>
		public static string Of(ItemDrop.ItemData item)
		{
			return((item != null) ? Of(item.m_dropPrefab) : null);
		}

		/// <summary>
		/// Gets the stable hash of a prefab's name, as the game keys prefabs by
		/// </summary>
		/// <param name="prefab">The prefab</param>
		/// <returns>The hash, or 0 when there's no prefab</returns>
		public static int HashOf(GameObject prefab)
		{
			if (prefab == null)
			{
				return(0);
			}
			if (!hashes.TryGetValue(prefab, out int hash))
			{
				hash = Of(prefab).GetStableHashCode();
				hashes[prefab] = hash;
			}
			return(hash);
		}
	}
}
