using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// Empties the lists of what can be marked when the mod is turned off, and fills them with what's already loaded
	/// when it's turned on, the way the lists' patches add things as they load
	/// </summary>
	internal static class ListSwitch
	{
		/// <summary>
		/// Adds the treasure chests, dungeons, NPCs, pickables, portals, spawners and tombstones already loaded to their
		/// lists
		/// </summary>
		public static void FindAll()
		{
			foreach (Container container in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
			{
				ChestList.Add(container);
			}
			foreach (Location location in Object.FindObjectsByType<Location>(FindObjectsSortMode.None))
			{
				DungeonList.Add(location);
				foreach (Petable petable in location.GetComponentsInChildren<Petable>(true))
				{
					NpcList.Add(petable, petable.m_name);
				}
			}
			foreach (Trader trader in Object.FindObjectsByType<Trader>(FindObjectsSortMode.None))
			{
				NpcList.Add(trader, trader.m_name);
			}
			foreach (Raven raven in Object.FindObjectsByType<Raven>(FindObjectsSortMode.None))
			{
				NpcList.Add(raven, raven.m_name);
			}
			foreach (Leviathan leviathan in Object.FindObjectsByType<Leviathan>(FindObjectsSortMode.None))
			{
				AddNamedByPrefab(leviathan);
			}
			foreach (Odin odin in Object.FindObjectsByType<Odin>(FindObjectsSortMode.None))
			{
				AddNamedByPrefab(odin);
			}
			foreach (Valkyrie valkyrie in Object.FindObjectsByType<Valkyrie>(FindObjectsSortMode.None))
			{
				AddNamedByPrefab(valkyrie);
			}
			foreach (Pickable pickable in Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None))
			{
				PickableList.Add(pickable);
			}
			foreach (PickableItem item in Object.FindObjectsByType<PickableItem>(FindObjectsSortMode.None))
			{
				PickableList.Add(item);
			}
			foreach (TeleportWorld portal in Object.FindObjectsByType<TeleportWorld>(FindObjectsSortMode.None))
			{
				if (portal.m_nview != null && portal.m_nview.GetZDO() != null)
				{
					PortalList.Add(portal);
				}
			}
			foreach (SpawnArea spawner in Object.FindObjectsByType<SpawnArea>(FindObjectsSortMode.None))
			{
				SpawnerList.Add(spawner);
			}
			foreach (TombStone tombstone in Object.FindObjectsByType<TombStone>(FindObjectsSortMode.None))
			{
				TombstoneList.Add(tombstone);
			}
		}

		/// <summary>
		/// Empties every list
		/// </summary>
		public static void ClearAll()
		{
			ChestList.Clear();
			DungeonList.Clear();
			NpcList.Clear();
			PickableList.Clear();
			PortalList.Clear();
			SpawnerList.Clear();
			TombstoneList.Clear();
		}

		/// <summary>
		/// Adds a leviathan, Oden or Valkyrie to the NPC list, named after its prefab since the game gives it no name
		/// </summary>
		/// <param name="source">The Leviathan, Odin or Valkyrie</param>
		private static void AddNamedByPrefab(Component source)
		{
			NpcList.Add(source, CreatureConfig.GetPrefabNameToken(Utils.GetPrefabName(source.gameObject)));
		}
	}
}
