using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Keeps the zombies and the corpses that rise or that zombies leave out of the world while the mod is off, until the
	/// server removes them (see ZombieSweep)
	/// </summary>
	/// <remarks>
	/// A zombie is the creature's own prefab with a mark in its ZDO, so it's told apart by that mark rather than by its
	/// prefab, the way HiddenPrefabs keeps out the mod's own prefabs - its ZDO is taken out of the lists ZNetScene
	/// creates and keeps objects from, any object already made is destroyed without its ZDO, and it doesn't count as a
	/// valid prefab while hidden, so ZNetScene.IsAreaReady doesn't wait for it. That covers the moment before the
	/// server's sweep reaches every game, and a zombie carrying a player's things the sweep couldn't put in a tombstone,
	/// which stays hidden rather than lost. Only the ZDOs of prefabs with a Character or a Ragdoll are read for the marks
	/// </remarks>
	internal static class HiddenZombies
	{
		/// <summary>
		/// Whether each prefab, by its hash, is a creature or a corpse that can carry the marks
		/// </summary>
		private static readonly Dictionary<int, bool> markable = new Dictionary<int, bool>();

		/// <summary>
		/// Whether a ZDO is kept out of the world right now
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <returns>True while the mod is off for a zombie, a corpse that rises or a zombie's corpse</returns>
		public static bool IsHidden(ZDO zdo)
		{
			if (ModSwitch.IsOn || zdo == null || !IsMarkable(zdo.GetPrefab()))
			{
				return(false);
			}
			return(zdo.GetBool(ZombieState.ZombieKey) || zdo.GetLong(ZombieState.RiseAtKey) != 0L);
		}

		/// <summary>
		/// Checks whether a prefab is a creature or a corpse, looking it up the first time
		/// </summary>
		/// <param name="prefabHash">The prefab's hash</param>
		/// <returns>True when it has a Character or a Ragdoll</returns>
		internal static bool IsMarkable(int prefabHash)
		{
			if (markable.TryGetValue(prefabHash, out bool known))
			{
				return(known);
			}
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(prefabHash) : null);
			if (prefab == null)
			{
				return(false);
			}
			bool found = (prefab.GetComponent<Character>() != null || prefab.GetComponent<Ragdoll>() != null);
			markable[prefabHash] = found;
			return(found);
		}

		/// <summary>
		/// Takes the hidden ZDOs out of a list ZNetScene creates and keeps objects from, destroying each one's object
		/// when it has one, the way ZNetScene.RemoveObjects does but keeping the ZDO
		/// </summary>
		/// <param name="scene">The scene</param>
		/// <param name="zdos">The list</param>
		public static void RemoveHidden(ZNetScene scene, List<ZDO> zdos)
		{
			if (ModSwitch.IsOn)
			{
				return;
			}
			for (int i = zdos.Count - 1; i >= 0; i--)
			{
				ZDO zdo = zdos[i];
				if (IsHidden(zdo))
				{
					zdos.RemoveAt(i);
					RemoveObject(scene, zdo);
				}
			}
		}

		/// <summary>
		/// Destroys the objects of the hidden ZDOs already in the world, without destroying their ZDOs, as the mod is
		/// turned off
		/// </summary>
		public static void RemoveLoaded()
		{
			ZNetScene scene = ZNetScene.instance;
			if (scene == null)
			{
				return;
			}
			List<ZDO> loaded = new List<ZDO>(scene.m_instances.Keys);
			foreach (ZDO zdo in loaded)
			{
				if (IsHidden(zdo))
				{
					RemoveObject(scene, zdo);
				}
			}
		}

		/// <summary>
		/// Destroys a ZDO's object, when it has one, keeping the ZDO
		/// </summary>
		/// <param name="scene">The scene</param>
		/// <param name="zdo">The ZDO</param>
		private static void RemoveObject(ZNetScene scene, ZDO zdo)
		{
			if (!scene.m_instances.TryGetValue(zdo, out ZNetView view))
			{
				return;
			}
			scene.m_instances.Remove(zdo);
			if (view != null)
			{
				view.ResetZDO();
				Object.Destroy(view.gameObject);
			}
		}
	}
}
