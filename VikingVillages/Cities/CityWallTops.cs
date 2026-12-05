using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a Viking stands up on a city's walls, towers and gates - the walkway between their parapets, and the
	/// towers' top floors at the same height - from the navmesh, so a spot is only ever one a Viking can walk to, up the
	/// gates' stairs
	/// </summary>
	internal static class CityWallTops
	{
		/// <summary>
		/// How far above the city's ground the walkway is, from the blueprints, and how far above it a spot has to be to
		/// count as up top, in meters
		/// </summary>
		internal const float WalkwayRise = 4.5f;
		internal const float MinRise = 3f;

		/// <summary>
		/// How far from a probe the walkway is looked for, in meters
		/// </summary>
		private const float ProbeReach = 1f;

		/// <summary>
		/// The rings of probes around a spot, how far out each is, in meters, and how many probes go around each one past
		/// the first, which is the spot itself
		/// </summary>
		private static readonly float[] Rings = { 0f, 1.5f, 3f };
		private const int ProbesAround = 8;

		/// <summary>
		/// The game's walkable navmesh area, the only one a spot up top is taken from - not a roof's (see NavmeshRoofs)
		/// </summary>
		private const int WalkableMask = 1;

		/// <summary>
		/// Finds the spot up top nearest a spot seen from above - the spot itself, or the first of the probes around it
		/// that's on the walkway
		/// </summary>
		/// <param name="spot">The spot, in the world</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="agent">The agent the Viking walks as</param>
		/// <param name="top">The spot up top</param>
		/// <returns>False when none of the probes is up top</returns>
		internal static bool Find(Vector3 spot, float level, Pathfinding.AgentType agent, out Vector3 top)
		{
			top = spot;
			if (Pathfinding.instance == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(agent);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = WalkableMask };
			foreach (Vector2 offset in Probes())
			{
				Vector3 probe = new Vector3(spot.x + offset.x, level + WalkwayRise, spot.z + offset.y);
				Pathfinding.instance.PokePoint(probe, agent);
				if (NavMesh.SamplePosition(probe, out NavMeshHit hit, ProbeReach, filter) && IsUpTop(hit.position.y, level))
				{
					top = hit.position;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the probes around a spot, the spot itself first, then each ring outward
		/// </summary>
		/// <returns>Their offsets from the spot, across the ground</returns>
		internal static List<Vector2> Probes()
		{
			List<Vector2> probes = new List<Vector2>();
			foreach (float ring in Rings)
			{
				if (ring <= 0f)
				{
					probes.Add(Vector2.zero);
					continue;
				}
				for (int i = 0; i < ProbesAround; i++)
				{
					float angle = i * Mathf.PI * 2f / ProbesAround;
					probes.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring);
				}
			}
			return(probes);
		}

		/// <summary>
		/// Checks whether a height is up on the walls rather than on the city's ground
		/// </summary>
		/// <param name="height">The height</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <returns>True when it is</returns>
		internal static bool IsUpTop(float height, float level)
		{
			return(height >= level + MinRise);
		}
	}
}
