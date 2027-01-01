using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Lets the Vikings' paths run through the gates of a village's stake wall even while they're shut, the way their
	/// paths would run through any opening - the gates' leaves are left out of the navmesh the Vikings walk on, so a
	/// Viking heads for a shut gate as for an open one, then opens it as they come up to it and shuts it behind them
	/// (see VikingDoors.Update)
	/// </summary>
	internal static class WallGatePaths
	{
		/// <summary>
		/// The piece layer, which the gates' leaves are on, or -1 until it's looked up
		/// </summary>
		private static int pieceLayer = -1;

		/// <summary>
		/// Takes the leaves of the wall's gates out of a navmesh tile's sources, for the agents the Vikings walk as
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="agentTypeID">The agent the tile is built for</param>
		/// <returns>How many it took out</returns>
		public static int LeaveOut(List<NavMeshBuildSource> sources, int agentTypeID)
		{
			if (!ForVikings(agentTypeID))
			{
				return(0);
			}
			return(sources.RemoveAll((NavMeshBuildSource source) => IsLeftOutLeaf(source.component as Collider)));
		}

		/// <summary>
		/// Checks whether a collider is left out of the navmesh an agent walks on as the leaf of a wall's gate
		/// </summary>
		/// <param name="collider">The collider</param>
		/// <param name="agentType">The agent</param>
		/// <returns>True when it is</returns>
		internal static bool LeavesOut(Collider collider, Pathfinding.AgentType agentType)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(agentType) : null);
			return(settings != null && ForVikings(settings.m_build.agentTypeID) && IsLeftOutLeaf(collider));
		}

		/// <summary>
		/// Checks whether a collider is a leaf of a wall's gate that's left out of the Vikings' navmesh - one on the piece
		/// layer
		/// </summary>
		/// <param name="collider">The collider, or null</param>
		/// <returns>True when it is</returns>
		private static bool IsLeftOutLeaf(Collider collider)
		{
			if (pieceLayer < 0)
			{
				pieceLayer = LayerMask.NameToLayer("piece");
			}
			return(collider != null && collider.gameObject.layer == pieceLayer && VillageStakeWall.IsWallGateLeaf(collider, out Door _));
		}

		/// <summary>
		/// Checks whether a navmesh is built for one of the agents the Vikings walk as
		/// </summary>
		/// <param name="agentTypeID">The navmesh's agent</param>
		/// <returns>True when it is</returns>
		internal static bool ForVikings(int agentTypeID)
		{
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			foreach (Pathfinding.AgentType agent in NavmeshRoofs.VikingAgents)
			{
				Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(agent);
				if (settings != null && settings.m_build.agentTypeID == agentTypeID)
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
