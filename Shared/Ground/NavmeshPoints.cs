using UnityEngine;
using UnityEngine.AI;

namespace Kriona.Ground
{
	/// <summary>
	/// Finds points on the navmesh for a kind of agent
	/// </summary>
	/// <remarks>
	/// The game's Pathfinding.FindValidPoint asks the navmesh about the agent by its AgentType number rather than the
	/// agent type id its navmesh is built for, so it never finds a point. This asks with the id, the way the game's
	/// own path finding does
	/// </remarks>
	internal static partial class NavmeshPoints
	{
		/// <summary>
		/// The navmesh area the game builds the water's surface into for agents that swim (see Pathfinding.BuildTile)
		/// </summary>
		private const int WaterArea = 3;

		/// <summary>
		/// How far under the terrain a point on the navmesh has to lie to count as under the ground, in meters - the
		/// game's Pathfinding.IsUnderTerrain's
		/// </summary>
		private const float UnderGroundDepth = 1f;

		/// <summary>
		/// Told whether a point out of the water was found each time the nearest point found lay under the ground, for a
		/// mod's test log, or null
		/// </summary>
		internal static System.Action<bool> PassedUnderGround;

		/// <summary>
		/// Finds the point on an agent's navmesh nearest a spot, keeping the navmesh there built - passing over the
		/// water's surface where it runs on under the land, which the navmesh is built on too, for the nearest point
		/// out of the water
		/// </summary>
		/// <param name="point">The point found, or the spot when there's none</param>
		/// <param name="center">The spot</param>
		/// <param name="range">How far from the spot to look, in meters</param>
		/// <param name="agentType">The kind of agent</param>
		/// <param name="dry">True to pass over the water's surface everywhere, for a point on the ground, which can lie
		/// under water, or on something built</param>
		/// <returns>False when there's no navmesh that close above the ground</returns>
		public static bool FindValidPoint(out Vector3 point, Vector3 center, float range, Pathfinding.AgentType agentType, bool dry = false)
		{
			point = center;
			Pathfinding pathfinding = Pathfinding.instance;
			if (pathfinding == null)
			{
				return(false);
			}
			pathfinding.PokePoint(center, agentType);
			Pathfinding.AgentSettings settings = pathfinding.GetSettings(agentType);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (dry)
			{
				filter.areaMask = filter.areaMask & ~(1 << WaterArea);
			}
			if (!NavMesh.SamplePosition(center, out NavMeshHit hit, range, filter))
			{
				return(false);
			}
			if (UnderTerrain(hit.position))
			{
				filter.areaMask = filter.areaMask & ~(1 << WaterArea);
				bool found = (NavMesh.SamplePosition(center, out hit, range, filter) && !UnderTerrain(hit.position));
				PassedUnderGround?.Invoke(found);
				if (!found)
				{
					return(false);
				}
			}
			point = hit.position;
			return(true);
		}

		/// <summary>
		/// Checks whether a point lies under the terrain, the way the game's Pathfinding.IsUnderTerrain does
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		private static bool UnderTerrain(Vector3 point)
		{
			ZoneSystem zones = ZoneSystem.instance;
			return(zones != null && zones.GetGroundHeight(point, out float ground) && UnderGround(point.y, ground));
		}

		/// <summary>
		/// Checks whether a height lies more than UnderGroundDepth under the terrain
		/// </summary>
		/// <param name="height">The height</param>
		/// <param name="ground">The terrain's height there</param>
		/// <returns>True when it does</returns>
		internal static bool UnderGround(float height, float ground)
		{
			return(height < ground - UnderGroundDepth);
		}
	}
}
