using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the navmesh a viking's body clear of the pieces to sit on in a village - chairs, benches and sitting logs -
	/// as each navmesh tile is built (see NavmeshRoofs.UpdateNavMeshDataAsync), so a path doesn't squeeze between the
	/// chairs round a table, or past a chair's thin back, where a viking's body is held up
	/// </summary>
	/// <remarks>
	/// The navmesh is kept the humanoid agent's 0.4m clear of what's built, while a viking's body, a player's, reaches
	/// 0.49m from its middle, and a chair's back is thinner than the navmesh's voxels, so it can be left out of them.
	/// Each piece to sit on gets a solid box around all its colliders that can't be walked, SeatMargin wider on every
	/// side, which the navmesh is kept the agent's width clear of in turn
	/// </remarks>
	internal static class ChairBlockers
	{
		/// <summary>
		/// How far past a seat's colliders its box reaches on every side, in meters - a little more than a viking's body
		/// reaches past the navmesh's width
		/// </summary>
		internal const float SeatMargin = 0.1f;

		/// <summary>
		/// The game's navmesh area for what can't be walked
		/// </summary>
		private const int NotWalkableArea = 1;

		/// <summary>
		/// How far past a tile's bounds a seat can stand and still get its box in the tile, in meters - more than any
		/// seat's box reaches from where it stands
		/// </summary>
		private const float TileReach = 2f;

		/// <summary>
		/// The layer building pieces are on, looked up on first use
		/// </summary>
		private static int pieceLayer = -1;

		/// <summary>
		/// The seats counted for the test log, so each is counted once
		/// </summary>
		private static readonly HashSet<ZDOID> counted = new HashSet<ZDOID>();

		/// <summary>
		/// Adds a box the navmesh can't be walked on for each piece to sit on in a village standing within reach of a tile
		/// (see SeatBox), leaving out seats on a ship
		/// </summary>
		/// <param name="sources">The tile's sources</param>
		/// <param name="tile">The tile's bounds, in the world</param>
		public static void AddAll(List<NavMeshBuildSource> sources, Bounds tile)
		{
			if (pieceLayer < 0)
			{
				pieceLayer = LayerMask.NameToLayer("piece");
			}
			List<Chair> seats = LoadedObjects.Chairs.Loaded();
			List<ZNetView> views = LoadedObjects.Chairs.Views();
			List<NavMeshBuildSource> boxes = new List<NavMeshBuildSource>();
			for (int i = 0; i < seats.Count; i++)
			{
				ZNetView view = views[i];
				Vector3 at = view.transform.position;
				if (seats[i].m_inShip || !NavmeshRoofs.Reaches(tile, at, TileReach) || Village.Find(at) == null)
				{
					continue;
				}
				if (!SeatBox(view.transform, out NavMeshBuildSource box))
				{
					continue;
				}
				boxes.Add(box);
				if (counted.Add(view.GetZDO().m_uid))
				{
					TestLog.Count("Seats the navmesh is kept clear of", Utils.GetPrefabName(view.gameObject));
				}
			}
			sources.AddRange(boxes);
		}

		/// <summary>
		/// Makes the box for a piece to sit on - around the solid colliders of the piece on the piece layer, in its own
		/// frame, SeatMargin wider on every side (see PadBox), built as solid that can't be walked
		/// </summary>
		/// <param name="piece">The piece's transform, where its ZNetView is</param>
		/// <param name="box">Set to the box's source</param>
		/// <returns>False when the piece has no solid collider</returns>
		private static bool SeatBox(Transform piece, out NavMeshBuildSource box)
		{
			box = new NavMeshBuildSource();
			bool any = false;
			Vector3 min = Vector3.zero;
			Vector3 max = Vector3.zero;
			foreach (Collider collider in piece.GetComponentsInChildren<Collider>())
			{
				if (collider == null || collider.isTrigger || !collider.enabled || collider.gameObject.layer != pieceLayer)
				{
					continue;
				}
				foreach (Vector3 corner in NavmeshRoofs.Corners(collider))
				{
					Vector3 local = piece.InverseTransformPoint(corner);
					min = (any ? Vector3.Min(min, local) : local);
					max = (any ? Vector3.Max(max, local) : local);
					any = true;
				}
			}
			if (!any)
			{
				return(false);
			}
			PadBox(min, max, SeatMargin, out Vector3 center, out Vector3 size);
			box.shape = NavMeshBuildSourceShape.Box;
			box.transform = piece.localToWorldMatrix * Matrix4x4.Translate(center);
			box.size = size;
			box.area = NotWalkableArea;
			return(true);
		}

		/// <summary>
		/// Works out a box around a piece's colliders, in its own frame, reaching a margin past them on every side seen
		/// from above and no higher or lower than they do
		/// </summary>
		/// <param name="min">The lowest corner of the colliders' box</param>
		/// <param name="max">The highest corner of the colliders' box</param>
		/// <param name="margin">How far past them the box reaches on every side, in meters</param>
		/// <param name="center">Set to the box's middle</param>
		/// <param name="size">Set to the box's size</param>
		internal static void PadBox(Vector3 min, Vector3 max, float margin, out Vector3 center, out Vector3 size)
		{
			center = (min + max) / 2f;
			size = max - min + new Vector3(margin * 2f, 0f, margin * 2f);
		}

		/// <summary>
		/// Forgets which seats were counted when leaving a world
		/// </summary>
		public static void Forget()
		{
			counted.Clear();
		}
	}
}
