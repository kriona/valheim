using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the PC and NPC Vikings' paths clear of sharp stakes, Dvergr sharp stakes and Ashwood stakewalls (see
	/// PLAINS_CITIES.md's Hazards) - the ground their spikes hit, with Margin around it, is built into its own navmesh area
	/// that a Viking's paths leave out, unless it stands in it already (see VikingCore.AvoidedAreas), so one pushed into
	/// stakes can still walk out
	/// </summary>
	/// <remarks>
	/// The area costs what open ground costs, so every other creature's paths are the game's own, and a monster still
	/// walks into the stakes a player set for it
	/// </remarks>
	internal static class StakeSafety
	{
		/// <summary>
		/// The navmesh area the ground stakes hit is built into, after CityMoat's moat area
		/// </summary>
		public const int StakeArea = 9;

		/// <summary>
		/// How far past the ground a stake's spikes hit the area reaches, and how far above and below them, in meters
		/// </summary>
		private const float Margin = 0.75f;
		private const float Rise = 1f;

		/// <summary>
		/// How far from a stake the area around the ground its spikes hit can reach across the ground, in meters - its
		/// spikes reach about 2.5m out from where it stands, Margin included
		/// </summary>
		private const float Reach = 4f;

		/// <summary>
		/// The pieces with spikes that hurt whoever walks into them
		/// </summary>
		internal static readonly string[] Prefabs = { "piece_sharpstakes", "piece_dvergr_sharpstakes", "piece_stakewall_blackwood" };

		/// <summary>
		/// The pieces' prefab hashes, worked out on first use
		/// </summary>
		private static HashSet<int> hashes;

		/// <summary>
		/// Whether the stake area's cost has been set
		/// </summary>
		private static bool costSet;

		/// <summary>
		/// Checks whether a prefab is one of the stakes
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <returns>True when it is</returns>
		internal static bool IsStake(int prefab)
		{
			if (hashes == null)
			{
				hashes = new HashSet<int>();
				foreach (string name in Prefabs)
				{
					hashes.Add(name.GetStableHashCode());
				}
			}
			return(hashes.Contains(prefab));
		}

		/// <summary>
		/// Puts the ground the spikes of each stake hit into the stake area in a navmesh tile, setting the area's cost the
		/// first time - leaving out the tiles of a creature that can't walk, which have no walkable sources. A stake
		/// standing within Reach of the tile is marked too, since its spikes can reach across the tile's edge, and the
		/// tile's build keeps only the part of its area inside the tile
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="bounds">The tile's bounds, in the world</param>
		public static void Mark(List<NavMeshBuildSource> sources, Bounds bounds)
		{
			if (ZNetScene.instance == null || Pathfinding.instance == null || !sources.Exists((NavMeshBuildSource source) => source.area == 0))
			{
				return;
			}
			if (!costSet)
			{
				NavMesh.SetAreaCost(StakeArea, Pathfinding.instance.m_defaultCost);
				costSet = true;
			}
			List<NavMeshBuildSource> stakes = new List<NavMeshBuildSource>();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				ZNetView view = instance.Value;
				if (view == null || !IsStake(instance.Key.GetPrefab()) || !NavmeshRoofs.Reaches(bounds, instance.Key.GetPosition(), Reach))
				{
					continue;
				}
				foreach (Aoe spikes in view.GetComponentsInChildren<Aoe>(true))
				{
					BoxCollider hit = spikes.GetComponent<BoxCollider>();
					if (hit == null)
					{
						continue;
					}
					Vector3 scale = hit.transform.lossyScale;
					NavMeshBuildSource box = new NavMeshBuildSource();
					box.shape = NavMeshBuildSourceShape.ModifierBox;
					box.transform = Matrix4x4.TRS(hit.transform.TransformPoint(hit.center), hit.transform.rotation, Vector3.one);
					box.size = new Vector3(Mathf.Abs(hit.size.x * scale.x) + Margin * 2f, Mathf.Abs(hit.size.y * scale.y) + Rise * 2f, Mathf.Abs(hit.size.z * scale.z) + Margin * 2f);
					box.area = StakeArea;
					stakes.Add(box);
				}
			}
			sources.AddRange(stakes);
		}
	}
}
