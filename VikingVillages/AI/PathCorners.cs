using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a PC or NPC viking walking to the corner of its path ahead of it while the straight way from where it stands
	/// to the corner after leaves the navmesh (see VikingPathCornerPatch). The game drops a corner once a creature is
	/// within half a meter of it walking, or a meter running, and walks straight at the next one - which takes a viking
	/// standing beside a table or a post, as it does idling on a house's floor, across the piece's corner, where its body,
	/// wider than the navmesh keeps its paths from what's built, catches and holds it
	/// </summary>
	internal static class PathCorners
	{
		/// <summary>
		/// How near a corner of its path a viking has to come for it to count as reached however its way on from there
		/// runs, in meters - its body can't stand right on a corner that runs round a piece, the navmesh keeping its paths
		/// nearer what's built than the body is wide
		/// </summary>
		internal const float CornerReached = 0.15f;

		/// <summary>
		/// How long a viking keeps walking at one corner before it's left to the game to drop, in seconds - for a
		/// corner it can't get within CornerReached of with the way past it never clearing, like one at the seam of two
		/// navmesh tiles, which the navmesh's straight-line checks don't cross
		/// </summary>
		internal const float HoldMax = 2f;

		/// <summary>
		/// Checks whether a viking keeps walking to the corner of its path ahead of it rather than the game dropping it -
		/// within the reach the game drops it at, not yet within CornerReached of it, with the straight way from where it
		/// stands to the corner after leaving the navmesh
		/// </summary>
		/// <param name="toCorner">How far the corner is from the viking, seen from above, in meters</param>
		/// <param name="dropReach">How near the game drops a corner at, in meters - half a meter walking, a meter
		/// running</param>
		/// <param name="wayPastClear">Whether the straight way from the viking to the corner after stays on the
		/// navmesh</param>
		/// <returns>True when it keeps walking to the corner</returns>
		internal static bool KeepCorner(float toCorner, float dropReach, bool wayPastClear)
		{
			return(toCorner < dropReach && toCorner > CornerReached && !wayPastClear);
		}

		/// <summary>
		/// Checks whether the straight way between two points leaves the navmesh a creature's AI walks on, in the areas
		/// its paths take
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="along">Given how far along the way it leaves the navmesh, in meters, or 0 when it doesn't</param>
		/// <returns>True when it leaves it, false when it stays on it or there's no navmesh to check against</returns>
		internal static bool LeavesNavmesh(BaseAI ai, Vector3 from, Vector3 to, out float along)
		{
			along = 0f;
			if (ai == null || Pathfinding.instance == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(ai.m_pathAgentType);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (!NavMesh.Raycast(from, to, out NavMeshHit hit, filter))
			{
				return(false);
			}
			along = hit.distance;
			return(true);
		}

		/// <summary>
		/// Describes for the log whether the straight way from a viking to the point it walks at stays on the navmesh -
		/// a way that leaves it runs across something the navmesh goes around, like a table's corner - and the navmesh
		/// the way starts from when that's away from the viking (see StartNote)
		/// </summary>
		/// <param name="ai">The viking's AI</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="to">The point it walks at</param>
		/// <returns>The words, like ", its way there leaving the navmesh 0.3m on", or nothing when there's no navmesh to
		/// check against</returns>
		internal static string WayNote(BaseAI ai, Vector3 from, Vector3 to)
		{
			if (ai == null || Pathfinding.instance == null)
			{
				return("");
			}
			string start = StartNote(ai.m_pathAgentType, from);
			if (LeavesNavmesh(ai, from, to, out float along))
			{
				return(", its way there leaving the navmesh " + along.ToString("F1") + "m on" + start);
			}
			return(", its way there on the navmesh" + start);
		}

		/// <summary>
		/// How far the navmesh a viking's path or way starts from can be from the viking before the log names it, in
		/// meters (see StartNote)
		/// </summary>
		internal const float StartNoteReach = 0.5f;

		/// <summary>
		/// How far from a point the game looks for the navmesh to start a path from, one after another until it finds
		/// some, in meters (see Pathfinding.SnapToNavMesh)
		/// </summary>
		private static readonly float[] SnapRanges = { 1.5f, 3f, 6f, 12f };

		/// <summary>
		/// Names for the log the navmesh a path or way from a viking starts from, when it's more than StartNoteReach from
		/// the viking - the nearest within the first of SnapRanges that has any, as the game starts a path - so a whole
		/// path or a way on the navmesh that starts across a rail or a wall from the viking shows
		/// </summary>
		/// <param name="agent">The agent the viking walks as</param>
		/// <param name="from">Where the viking stands</param>
		/// <returns>The words, like ", starting at the navmesh at (...), 1.3m from the viking", or nothing when it starts
		/// within StartNoteReach or there's no navmesh near</returns>
		internal static string StartNote(Pathfinding.AgentType agent, Vector3 from)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(agent) : null);
			if (settings == null)
			{
				return("");
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			foreach (float range in SnapRanges)
			{
				if (NavMesh.SamplePosition(from, out NavMeshHit hit, range, filter))
				{
					float distance = Vector3.Distance(from, hit.position);
					return((distance > StartNoteReach) ? ", starting at the navmesh at " + Coords.Of(hit.position, "F1") + ", " + distance.ToString("F1") + "m from the viking" : "");
				}
			}
			return("");
		}
	}
}
