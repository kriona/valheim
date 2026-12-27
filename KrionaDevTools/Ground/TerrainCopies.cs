using System;
using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Keeps a zone's changed ground when the game makes its terrain compiler twice, and logs each time a zone gets a
	/// second one
	/// </summary>
	/// <remarks>
	/// A zone's leveled, raised and painted ground is saved in one object, its terrain compiler's ZDO. When the game
	/// finds two compilers in a zone it destroys the one with fewer operations along with its ZDO
	/// (TerrainComp.TryCleanInvalidTCs) - so when both were made from the same ZDO, the ground's only save goes with it.
	/// The extra copies of a ZDO are taken away here first, leaving the ZDO alone, and the game is left those with ZDOs
	/// that differ
	/// </remarks>
	internal static class TerrainCopies
	{
		/// <summary>
		/// Logs that a zone has got a second terrain compiler, with both and what made the new one
		/// </summary>
		/// <param name="made">The compiler just made</param>
		public static void NoteMade(TerrainComp made)
		{
			if (!TerrainComp.s_duplicateInstances.Contains(made))
			{
				return;
			}
			List<string> copies = new List<string>();
			foreach (TerrainComp copy in TerrainComp.FindAllTerrainCompilers(made.transform.position))
			{
				copies.Add(((copy == made) ? "new " : "") + Describe(copy));
			}
			bool teleporting = (Player.m_localPlayer != null && Player.m_localPlayer.IsTeleporting());
			Plugin.Log.LogWarning("Ground: the zone around " + Coords.Of(made.transform.position) + " has " + copies.Count + " terrain compilers" + (teleporting ? " while you teleport" : "") + " - " + string.Join(", ", copies) + ". The new one was made by:\n" + Environment.StackTrace);
		}

		/// <summary>
		/// Describes a terrain compiler for the log
		/// </summary>
		/// <param name="terrain">The compiler</param>
		/// <returns>Its ZDO, how many operations it holds and whether it's the one the game keeps track of</returns>
		private static string Describe(TerrainComp terrain)
		{
			ZDO zdo = ZdoOf(terrain);
			return(((zdo != null) ? zdo.m_uid.ToString() : "without a ZDO") + " with " + terrain.m_operations + " operations" + (IsTracked(terrain, zdo) ? "" : ", not tracked"));
		}

		/// <summary>
		/// Gets a terrain compiler's ZDO
		/// </summary>
		/// <param name="terrain">The compiler</param>
		/// <returns>The ZDO, or null when it has none, as one being unloaded</returns>
		private static ZDO ZdoOf(TerrainComp terrain)
		{
			return((terrain.m_nview != null) ? terrain.m_nview.GetZDO() : null);
		}

		/// <summary>
		/// Checks whether a terrain compiler is the object the game has for its ZDO
		/// </summary>
		/// <param name="terrain">The compiler</param>
		/// <param name="zdo">Its ZDO, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsTracked(TerrainComp terrain, ZDO zdo)
		{
			return(zdo != null && ZNetScene.instance.FindInstance(zdo) == terrain.m_nview);
		}

		/// <summary>
		/// Takes away the extra copies among the compilers the game found sharing a zone, before it destroys all but one
		/// of them
		/// </summary>
		public static void DropExtras()
		{
			HashSet<TerrainComp> duplicates = TerrainComp.s_duplicateInstances;
			if (duplicates.Count == 0 || ZNetScene.instance == null)
			{
				return;
			}
			duplicates.RemoveWhere((TerrainComp terrain) => terrain == null);
			List<TerrainComp> terrains = new List<TerrainComp>(duplicates);
			List<object> saves = new List<object>();
			List<bool> tracked = new List<bool>();
			foreach (TerrainComp terrain in terrains)
			{
				ZDO zdo = ZdoOf(terrain);
				saves.Add(zdo);
				tracked.Add(IsTracked(terrain, zdo));
			}
			List<int> extras = Extras(saves, tracked);
			if (extras.Count == 0)
			{
				return;
			}
			List<Heightmap> maps = new List<Heightmap>();
			foreach (int index in extras)
			{
				TerrainComp terrain = terrains[index];
				Plugin.Log.LogWarning("Ground: took away an extra copy of the terrain compiler of the zone around " + Coords.Of(terrain.transform.position) + ", keeping its saved ground - " + Describe(terrain));
				// ZNetView.ResetZDO would mark the ZDO as not made, and the game would make it once more
				terrain.m_nview.m_zdo = null;
				duplicates.Remove(terrain);
				TerrainComp.s_instances.Remove(terrain);
				if (terrain.m_hmap != null && !maps.Contains(terrain.m_hmap))
				{
					maps.Add(terrain.m_hmap);
				}
				UnityEngine.Object.Destroy(terrain.gameObject);
			}
			// The game destroys all but one of those left here, whichever zones they're in
			duplicates.RemoveWhere((TerrainComp terrain) => TerrainComp.FindAllTerrainCompilers(terrain.transform.position).Count < 2);
			foreach (Heightmap map in maps)
			{
				map.Poke(1, false);
			}
		}

		/// <summary>
		/// Picks the extra copies among terrain compilers - those without a save, and all but one of those sharing one,
		/// keeping the one the game keeps track of, or the first when it's none of them
		/// </summary>
		/// <param name="saves">What each compiler's ground is saved in, null for one without</param>
		/// <param name="tracked">Whether each is the one the game keeps track of for its save</param>
		/// <returns>The extras' indices, in order</returns>
		internal static List<int> Extras(List<object> saves, List<bool> tracked)
		{
			List<int> extras = new List<int>();
			for (int i = 0; i < saves.Count; i++)
			{
				if (saves[i] == null)
				{
					extras.Add(i);
					continue;
				}
				int keep = -1;
				for (int j = 0; j < saves.Count; j++)
				{
					if (ReferenceEquals(saves[i], saves[j]) && (keep < 0 || (tracked[j] && !tracked[keep])))
					{
						keep = j;
					}
				}
				if (keep != i)
				{
					extras.Add(i);
				}
			}
			return(extras);
		}
	}
}
