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
			if (pieceLayer < 0)
			{
				pieceLayer = LayerMask.NameToLayer("piece");
			}
			return(sources.RemoveAll((NavMeshBuildSource source) =>
			{
				Collider collider = source.component as Collider;
				return(collider != null && collider.gameObject.layer == pieceLayer && VillageStakeWall.IsWallGateLeaf(collider, out Door _));
			}));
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
