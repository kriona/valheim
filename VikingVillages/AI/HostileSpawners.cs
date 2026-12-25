using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The game's spawner buildings loaded on this client that spawn monsters, like greydwarf nests and body piles, which
	/// PC vikings take out when they see one near home (see VillageLife.FindSpawnerWork) - each one that can be broken and
	/// spawns at least one creature hostile to players, so not one that spawns only animals or a creature on the Dvergr's
	/// side, like the Bog Witch's Kvastur
	/// </summary>
	/// <remarks>
	/// The prefabs are worked out once from the game's prefabs, and the loaded objects looked through by their prefab
	/// once every RefreshInterval seconds, for every viking on this client
	/// </remarks>
	internal static class HostileSpawners
	{
		/// <summary>
		/// Seconds between looks through the loaded objects
		/// </summary>
		private const float RefreshInterval = 2f;

		private static readonly List<Destructible> spawners = new List<Destructible>();
		private static HashSet<int> prefabs;
		private static float nextRefresh;

		/// <summary>
		/// Checks whether creatures of a faction are hostile to players, so a spawner of them is taken out - every
		/// faction of monsters, but not the players' own, animals, the Dvergr, what players spawn or the training dummy
		/// </summary>
		/// <param name="faction">The creatures' faction</param>
		/// <returns>True when they are</returns>
		internal static bool IsHostile(Character.Faction faction)
		{
			switch (faction)
			{
				case Character.Faction.Players:
				case Character.Faction.AnimalsVeg:
				case Character.Faction.Dverger:
				case Character.Faction.PlayerSpawned:
				case Character.Faction.TrainingDummy:
					return(false);
				default:
					return(true);
			}
		}

		/// <summary>
		/// Lists the hostile spawners loaded on this client
		/// </summary>
		/// <returns>The spawners, each still loaded</returns>
		public static List<Destructible> Loaded()
		{
			Refresh();
			spawners.RemoveAll((Destructible spawner) => spawner == null || spawner.m_nview == null || !spawner.m_nview.IsValid());
			return(spawners);
		}

		/// <summary>
		/// Gets the space a spawner's solid colliders take up
		/// </summary>
		/// <param name="spawner">The spawner</param>
		/// <returns>The space, or a point at the spawner's position when it has none</returns>
		public static Bounds Body(Destructible spawner)
		{
			Bounds bounds = new Bounds(spawner.transform.position, Vector3.zero);
			bool any = false;
			foreach (Collider collider in spawner.GetComponentsInChildren<Collider>())
			{
				if (collider.isTrigger || !collider.enabled)
				{
					continue;
				}
				if (any)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					any = true;
				}
			}
			return(bounds);
		}

		/// <summary>
		/// Gets a spawner's health, as its ZDO keeps it, the way Destructible reads it
		/// </summary>
		/// <param name="spawner">The spawner</param>
		/// <returns>Its health</returns>
		public static float Health(Destructible spawner)
		{
			return(spawner.m_nview.GetZDO().GetFloat(ZDOVars.s_health, float.MaxValue));
		}

		/// <summary>
		/// Checks whether a viking's eye can see a spawner - nothing solid between them but the spawner itself
		/// </summary>
		/// <param name="eye">The viking's eye</param>
		/// <param name="spawner">The spawner</param>
		/// <returns>True when it can</returns>
		public static bool InSight(Vector3 eye, Destructible spawner)
		{
			if (sightMask == 0)
			{
				sightMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
			}
			Vector3 middle = Body(spawner).center;
			Vector3 toward = middle - eye;
			if (!Physics.Raycast(eye, toward.normalized, out RaycastHit hit, toward.magnitude, sightMask, QueryTriggerInteraction.Ignore))
			{
				return(true);
			}
			return(hit.collider.GetComponentInParent<Destructible>() == spawner);
		}

		/// <summary>
		/// The layers that block a viking's sight of a spawner, or 0 until they're looked up
		/// </summary>
		private static int sightMask;

		/// <summary>
		/// Looks through the loaded objects for the hostile spawners, once every RefreshInterval seconds
		/// </summary>
		private static void Refresh()
		{
			if (Time.time < nextRefresh || ZNetScene.instance == null)
			{
				return;
			}
			long start = PerfLog.Start();
			nextRefresh = Time.time + RefreshInterval;
			if (prefabs == null)
			{
				prefabs = FindPrefabs();
			}
			spawners.Clear();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Value == null || !prefabs.Contains(instance.Key.GetPrefab()))
				{
					continue;
				}
				Destructible spawner = instance.Value.GetComponent<Destructible>();
				if (spawner != null && instance.Value.IsValid())
				{
					spawners.Add(spawner);
				}
			}
			PerfLog.End(PerfLog.FindGroup, "looking for spawners", start);
		}

		/// <summary>
		/// Works out which of the game's prefabs are hostile spawners - a spawner building that can be broken, spawning at
		/// least one creature hostile to players (see IsHostile)
		/// </summary>
		/// <returns>The prefabs' name hashes</returns>
		private static HashSet<int> FindPrefabs()
		{
			HashSet<int> found = new HashSet<int>();
			foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
			{
				SpawnArea area = ((prefab != null) ? prefab.GetComponent<SpawnArea>() : null);
				if (area == null || prefab.GetComponent<Destructible>() == null)
				{
					continue;
				}
				foreach (SpawnArea.SpawnData data in area.m_prefabs)
				{
					Character creature = ((data != null && data.m_prefab != null) ? data.m_prefab.GetComponent<Character>() : null);
					if (creature != null && IsHostile(creature.m_faction))
					{
						found.Add(prefab.name.GetStableHashCode());
						break;
					}
				}
			}
			return(found);
		}
	}
}
