using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the vikings' paths from crossing under the low edge of a roof's outer corner in a village where a body
	/// doesn't fit, as each navmesh tile is built (see NavmeshRoofs.UpdateNavMeshDataAsync), so a viking doesn't walk in
	/// under it and get wedged between it and the ground
	/// </summary>
	/// <remarks>
	/// The humanoid navmesh is built for a body 1.8m tall, while a viking's, a player's, is 1.85m. With the ground level
	/// with the top of a wood floor, as it's laid under a blueprint building's eaves, the outer corner of a roof two
	/// meters up leaves 1.83m under its edge, so the navmesh runs under it. The straight roof pieces beside it leave
	/// 1.855m, too near a body's height to tell apart from uneven ground, so only outer corners are looked at and the
	/// ways in under the straight edges always stay open. The other creatures that walk as the humanoid agent share its
	/// navmesh, so their paths keep out from under these edges too
	/// </remarks>
	internal static class LowEaves
	{
		/// <summary>
		/// How tall a viking's body is, the same as a player's, in meters
		/// </summary>
		internal const float BodyHeight = 1.85f;

		/// <summary>
		/// The least room under an edge for it to be blocked, in meters - with less, the navmesh doesn't run under it
		/// anyway, even with the heights rounded to its voxels
		/// </summary>
		internal const float LeastRoom = 1.6f;

		/// <summary>
		/// How far across the edge the box under it reaches, and how far into the ground, in meters - wider than one of
		/// the navmesh's voxels, so it's never missed between two
		/// </summary>
		internal const float BoxDepth = 0.2f;
		internal const float BoxSunk = 0.3f;

		/// <summary>
		/// How far apart in height the two ends of a plank's low edge can be, in meters, for it to count as an edge
		/// rather than a plank turned onto a corner
		/// </summary>
		internal const float LevelEdge = 0.1f;

		/// <summary>
		/// The text in the prefab name of a roof's outer corner
		/// </summary>
		private const string OuterCornerName = "ocorner";

		/// <summary>
		/// The game's navmesh area for what can't be walked
		/// </summary>
		private const int NotWalkableArea = 1;

		/// <summary>
		/// Whether each roof collider seen so far is part of an outer corner, held as OuterCorner or NotOuterCorner
		/// </summary>
		private static readonly ConditionalWeakTable<Collider, object> outerCorners = new ConditionalWeakTable<Collider, object>();
		private static readonly object OuterCorner = new object();
		private static readonly object NotOuterCorner = new object();

		/// <summary>
		/// The corners written to the test log, so each is counted once
		/// </summary>
		private static readonly HashSet<ZDOID> counted = new HashSet<ZDOID>();

		/// <summary>
		/// Adds a thin box that can't be walked under each low edge of the roofs' outer corners in a village, to a tile
		/// built for the vikings - each plank of a corner on its own, over the ground under its edge. It goes by the area
		/// NavmeshRoofs.MarkRoofs gave the roofs, so it runs after that
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="agentTypeID">The agent the tile is built for</param>
		public static void AddAll(List<NavMeshBuildSource> sources, int agentTypeID)
		{
			if (ZoneSystem.instance == null || !WallGatePaths.ForVikings(agentTypeID))
			{
				return;
			}
			List<NavMeshBuildSource> boxes = new List<NavMeshBuildSource>();
			foreach (NavMeshBuildSource source in sources)
			{
				if (source.area != NavmeshRoofs.RoofArea || !(source.component is BoxCollider plank) || plank == null || !IsOuterCorner(plank))
				{
					continue;
				}
				if (!LowEdge(NavmeshRoofs.Corners(plank), out Vector3 start, out Vector3 end))
				{
					continue;
				}
				Vector3 middle = (start + end) / 2f;
				if (!ZoneSystem.instance.GetGroundHeight(middle, out float ground) || !TooLow(middle.y - ground) || Village.Find(middle) == null)
				{
					continue;
				}
				EdgeBox(start, end, ground, out Vector3 center, out Vector3 size, out Vector3 along);
				boxes.Add(new NavMeshBuildSource
				{
					shape = NavMeshBuildSourceShape.Box,
					transform = Matrix4x4.TRS(center, Quaternion.LookRotation(along, Vector3.up), Vector3.one),
					size = size,
					area = NotWalkableArea
				});
				Note(plank, middle.y - ground);
			}
			sources.AddRange(boxes);
		}

		/// <summary>
		/// Finds the low edge of a roof's plank - the line between the two lowest corners of its box
		/// </summary>
		/// <param name="corners">The eight corners of the plank's box, in the world</param>
		/// <param name="start">Set to one end of the edge</param>
		/// <param name="end">Set to the other end</param>
		/// <returns>False when the two lowest corners aren't level or are one above the other, so there's no edge</returns>
		internal static bool LowEdge(Vector3[] corners, out Vector3 start, out Vector3 end)
		{
			start = Vector3.zero;
			end = Vector3.zero;
			if (corners == null || corners.Length < 2)
			{
				return(false);
			}
			int lowest = 0;
			for (int i = 1; i < corners.Length; i++)
			{
				if (corners[i].y < corners[lowest].y)
				{
					lowest = i;
				}
			}
			int next = -1;
			for (int i = 0; i < corners.Length; i++)
			{
				if (i != lowest && (next < 0 || corners[i].y < corners[next].y))
				{
					next = i;
				}
			}
			start = corners[lowest];
			end = corners[next];
			Vector3 across = end - start;
			across.y = 0f;
			return(end.y - start.y <= LevelEdge && across.sqrMagnitude > 0.0001f);
		}

		/// <summary>
		/// Checks whether the room under an edge is too low for a viking's body but high enough that the navmesh may run
		/// under it
		/// </summary>
		/// <param name="room">The height of the edge above the ground, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool TooLow(float room)
		{
			return(room >= LeastRoom && room < BodyHeight);
		}

		/// <summary>
		/// Works out the box under a plank's low edge, as long as the edge and from in the ground up to it
		/// </summary>
		/// <param name="start">One end of the edge, in the world</param>
		/// <param name="end">The other end</param>
		/// <param name="ground">The height of the ground under it</param>
		/// <param name="center">Set to the box's middle, in the world</param>
		/// <param name="size">Set to the box's size, across the edge, up and along it</param>
		/// <param name="along">Set to the way the edge runs, level</param>
		internal static void EdgeBox(Vector3 start, Vector3 end, float ground, out Vector3 center, out Vector3 size, out Vector3 along)
		{
			along = end - start;
			along.y = 0f;
			float length = along.magnitude;
			along /= length;
			float top = Mathf.Min(start.y, end.y);
			float bottom = ground - BoxSunk;
			center = (start + end) / 2f;
			center.y = (top + bottom) / 2f;
			size = new Vector3(BoxDepth, top - bottom, length);
		}

		/// <summary>
		/// Checks whether a roof's collider belongs to an outer corner, remembering the answer
		/// </summary>
		/// <param name="collider">The collider of a roof piece</param>
		/// <returns>True when its piece's prefab name has ocorner in it</returns>
		private static bool IsOuterCorner(Collider collider)
		{
			if (outerCorners.TryGetValue(collider, out object known))
			{
				return(known == OuterCorner);
			}
			WearNTear piece = collider.GetComponentInParent<WearNTear>();
			bool corner = (piece != null && Utils.GetPrefabName(piece.gameObject).IndexOf(OuterCornerName, StringComparison.OrdinalIgnoreCase) >= 0);
			outerCorners.Add(collider, (corner ? OuterCorner : NotOuterCorner));
			return(corner);
		}

		/// <summary>
		/// Writes a corner the paths are kept out from under to the test log and counts it, the first time one of its
		/// planks is blocked
		/// </summary>
		/// <param name="plank">The plank's collider</param>
		/// <param name="room">The room under its edge, in meters</param>
		private static void Note(Collider plank, float room)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			ZNetView view = plank.GetComponentInParent<ZNetView>();
			if (view == null || !view.IsValid() || !counted.Add(view.GetZDO().m_uid))
			{
				return;
			}
			string name = Utils.GetPrefabName(view.gameObject);
			TestLog.Count("Low roof corners the paths are kept out from under", name);
			Plugin.Log.LogInfo("Low eave: the " + name + " at " + Coords.Of(view.transform.position, "F1") + " leaves " + room.ToString("F3") + "m under its edge, too low for a viking, so the paths keep out from under it");
		}

		/// <summary>
		/// Forgets which corners were counted when leaving a world
		/// </summary>
		public static void Forget()
		{
			counted.Clear();
		}
	}
}
