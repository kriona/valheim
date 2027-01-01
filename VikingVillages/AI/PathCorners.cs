using System.Collections.Generic;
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
		/// How long a viking can go without keeping to its corner before coming back to the same corner starts its hold
		/// over, in seconds - longer than the gaps between its AI's updates, so a hold kept up from one update to the next
		/// runs on
		/// </summary>
		internal const float HoldGap = 0.5f;

		/// <summary>
		/// Checks whether a viking's hold on the corner of its path ahead of it starts over - a corner other than the one
		/// it last kept to, or the same one come back to more than HoldGap seconds after it last kept to it, as on its way
		/// back down the stairs it came up
		/// </summary>
		/// <param name="sameCorner">Whether the corner is the one it last kept to</param>
		/// <param name="sinceLast">How long since it last kept to that corner, in seconds</param>
		/// <returns>True when the hold starts over</returns>
		internal static bool HoldStartsOver(bool sameCorner, float sinceLast)
		{
			return(!sameCorner || sinceLast > HoldGap);
		}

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
		/// How far from a point the nearest navmesh is looked for, to tell whether the point is off it, in meters (see
		/// LeavesNavmesh)
		/// </summary>
		private const float OffNavmeshLook = 1.5f;

		/// <summary>
		/// Checks whether a point stands off the navmesh - farther than CornerReached from the nearest of it, seen from
		/// above, as a viking does on a floor's edge beside a stairwell, which the navmesh keeps clear of
		/// </summary>
		/// <param name="fromNavmesh">How far the nearest navmesh is from the point, seen from above, in meters</param>
		/// <returns>True when it's off it</returns>
		internal static bool OffNavmesh(float fromNavmesh)
		{
			return(fromNavmesh > CornerReached);
		}

		/// <summary>
		/// Checks whether the straight way between two points leaves the navmesh a creature's AI walks on, in the areas
		/// its paths take. A way from a point off the navmesh (see OffNavmesh) leaves it right away, since the navmesh's
		/// straight-line check starts it from the nearest navmesh, which would count the way of a viking standing beside
		/// the navmesh as clear while its body walks into what the navmesh keeps clear of
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="from">Where the way starts</param>
		/// <param name="to">Where it ends</param>
		/// <param name="along">Given how far along the way it leaves the navmesh, in meters, or 0 when it doesn't or
		/// starts off it</param>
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
			if (NavMesh.SamplePosition(from, out NavMeshHit nearest, OffNavmeshLook, filter) && OffNavmesh(Utils.DistanceXZ(nearest.position, from)))
			{
				return(true);
			}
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
		/// How far past a viking's body the colliders around a corner it couldn't get to are looked for, how far above
		/// its feet the look starts, in meters, how many of them are named (see CornerBlockNote), and the colliders found
		/// </summary>
		private const float CornerBlockSlack = 0.2f;
		private const float CornerBlockFrom = 0.3f;
		private const int CornerBlocksNamed = 4;
		private static readonly Collider[] cornerHits = new Collider[16];

		/// <summary>
		/// Names for the log what a viking's body would meet standing on a corner of its path it couldn't get to - the
		/// colliders it collides with within CornerBlockSlack past its body, from CornerBlockFrom above its feet up to its
		/// head, nearest first, each with how far it stands from the corner seen from above, its layer, and whether the
		/// navmesh the viking walks on is built around it - around that layer (see Pathfinding.m_layers), other than the
		/// leaves of a wall's gates (see WallGatePaths.LeavesOut) - so a piece the body meets that the navmesh lets the
		/// path pass close by shows
		/// </summary>
		/// <param name="character">The viking</param>
		/// <param name="corner">The corner</param>
		/// <returns>The words, like "; around the corner the piece_walltorch at (...), 0.3m off, on its piece_nonsolid
		/// layer, left out of the navmesh", or nothing when it has no body</returns>
		internal static string CornerBlockNote(Character character, Vector3 corner)
		{
			CapsuleCollider body = character.m_collider;
			if (body == null || Pathfinding.instance == null)
			{
				return("");
			}
			float radius = body.radius + CornerBlockSlack;
			float low = CornerBlockFrom + radius;
			float high = Mathf.Max(low, body.height - radius);
			int mask = CollidesWith(character.gameObject.layer);
			BaseAI ai = character.GetBaseAI();
			int count = Physics.OverlapCapsuleNonAlloc(corner + Vector3.up * low, corner + Vector3.up * high, radius, cornerHits, mask, QueryTriggerInteraction.Ignore);
			List<KeyValuePair<float, string>> found = new List<KeyValuePair<float, string>>();
			for (int i = 0; i < count; i++)
			{
				Collider collider = cornerHits[i];
				if (collider == null || collider.transform.IsChildOf(character.transform))
				{
					continue;
				}
				Vector3 nearest = collider.ClosestPointOnBounds(corner + Vector3.up * low);
				float off = Utils.DistanceXZ(nearest, corner);
				int layer = collider.gameObject.layer;
				bool baked = ((Pathfinding.instance.m_layers.value & (1 << layer)) != 0 && (ai == null || !WallGatePaths.LeavesOut(collider, ai.m_pathAgentType)));
				WearNTear piece = collider.GetComponentInParent<WearNTear>();
				Character other = collider.GetComponentInParent<Character>();
				string name = ((other != null) ? TestLog.Name(other, "F1") : "the " + Utils.GetPrefabName((piece != null) ? piece.gameObject : collider.gameObject) + " at " + Coords.Of(nearest, "F1"));
				found.Add(new KeyValuePair<float, string>(off, name + ", " + off.ToString("F2") + "m off, on its " + LayerMask.LayerToName(layer) + " layer, " + (baked ? "in the navmesh" : "left out of the navmesh")));
			}
			if (found.Count == 0)
			{
				return("; around the corner nothing within " + radius.ToString("F2") + "m");
			}
			found.Sort((a, b) => a.Key.CompareTo(b.Key));
			List<string> names = new List<string>();
			for (int i = 0; i < found.Count && i < CornerBlocksNamed; i++)
			{
				names.Add(found[i].Value);
			}
			return("; around the corner " + string.Join(" | ", names));
		}

		/// <summary>
		/// Works out the layers a layer's colliders collide with, from the physics settings' collision matrix
		/// </summary>
		/// <param name="layer">The layer</param>
		/// <returns>The layer mask</returns>
		private static int CollidesWith(int layer)
		{
			int mask = 0;
			for (int other = 0; other < 32; other++)
			{
				if (!Physics.GetIgnoreLayerCollision(layer, other))
				{
					mask |= (1 << other);
				}
			}
			return(mask);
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

		/// <summary>
		/// Says for the log whether a viking stands on the navmesh it walks on (see OffNavmesh), and how far off it
		/// when it doesn't
		/// </summary>
		/// <param name="agent">The agent the viking walks as</param>
		/// <param name="from">Where the viking stands</param>
		/// <returns>The words, like "on the navmesh", "0.6m off the navmesh, beside it at (...)" or "with no navmesh within
		/// 1.5m"</returns>
		internal static string StandNote(Pathfinding.AgentType agent, Vector3 from)
		{
			Pathfinding.AgentSettings settings = ((Pathfinding.instance != null) ? Pathfinding.instance.GetSettings(agent) : null);
			if (settings == null)
			{
				return("with no navmesh to check against");
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			if (!NavMesh.SamplePosition(from, out NavMeshHit nearest, OffNavmeshLook, filter))
			{
				return("with no navmesh within " + OffNavmeshLook.ToString("F1") + "m");
			}
			float off = Utils.DistanceXZ(nearest.position, from);
			return(OffNavmesh(off) ? off.ToString("F1") + "m off the navmesh, beside it at " + Coords.Of(nearest.position, "F1") : "on the navmesh");
		}
	}
}
