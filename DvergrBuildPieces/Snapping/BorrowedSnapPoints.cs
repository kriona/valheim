using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives pieces built just like another piece that piece's snap points in place of their own - the Dvergr towns'
	/// wooden corner stair has the Dvergr spiral staircase's meshes and colliders but no snap points, and More Vanilla
	/// Build Prefabs gives it one at each corner of its box
	/// </summary>
	internal static class BorrowedSnapPoints
	{
		/// <summary>
		/// The tag Piece.GetSnapPoints looks for on a piece's direct children
		/// </summary>
		private const string SnapPointTag = "snappoint";

		/// <summary>
		/// The pieces given another piece's snap points, by prefab name, with the prefab whose snap points they take
		/// </summary>
		private static readonly Dictionary<string, string> borrowedFrom = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "dvergrtown_stair_corner_wood_left", "piece_dvergr_spiralstair" },
		};

		/// <summary>
		/// The piece prefabs given snap points, so they can be taken away again when the mod is turned off without a world
		/// loaded, and the same prefabs by the stable hash of their names, as a piece's ZDO stores its prefab
		/// </summary>
		private static readonly HashSet<GameObject> prefabsWithPoints = new HashSet<GameObject>();
		private static readonly HashSet<int> borrowingHashes = new HashSet<int>();

		/// <summary>
		/// Whether any piece prefab has another piece's snap points, so the snap point search can skip the lookup when
		/// none has
		/// </summary>
		public static bool Any
		{
			get
			{
				return(borrowingHashes.Count > 0);
			}
		}

		/// <summary>
		/// Gives the pieces the snap points of the pieces they're built like while the mod is on - their prefabs, the
		/// pieces already in the world and the placement ghost - or takes them away while it's off
		/// </summary>
		/// <remarks>
		/// Piece prefabs outlive the world, so while the mod is off the prefabs given snap points in an earlier world
		/// lose them too
		/// </remarks>
		/// <param name="on">Whether the mod is on</param>
		public static void ApplyAll(bool on)
		{
			if (!on)
			{
				foreach (GameObject prefab in prefabsWithPoints)
				{
					if (prefab != null)
					{
						RemovePoints(prefab.transform, true);
					}
				}
				prefabsWithPoints.Clear();
				borrowingHashes.Clear();
			}
			ZNetScene scene = ZNetScene.instance;
			if (scene == null)
			{
				return;
			}
			if (on)
			{
				foreach (KeyValuePair<string, string> pair in borrowedFrom)
				{
					AddToPrefab(scene, pair.Key, pair.Value);
				}
			}
			foreach (Piece piece in Piece.s_allPieces)
			{
				if (piece != null)
				{
					MatchPrefab(scene, piece.gameObject);
				}
			}
			if (Player.m_localPlayer != null && Player.m_localPlayer.m_placementGhost != null)
			{
				MatchPrefab(scene, Player.m_localPlayer.m_placementGhost);
			}
		}

		/// <summary>
		/// Whether a piece's prefab has another piece's snap points, which stand in for any others it has
		/// </summary>
		/// <param name="prefabHash">The stable hash of the piece's prefab name</param>
		/// <returns>True when it has them</returns>
		public static bool Borrows(int prefabHash)
		{
			return(borrowingHashes.Contains(prefabHash));
		}

		/// <summary>
		/// Whether a snap point was taken from another piece
		/// </summary>
		/// <param name="point">A snap point</param>
		/// <returns>True when it's marked with BorrowedPoint</returns>
		public static bool IsBorrowed(Transform point)
		{
			return(point.GetComponent<BorrowedPoint>() != null);
		}

		/// <summary>
		/// Gives the copy of a piece on the hammer the snap points of the piece it's built like
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="copy">The copy</param>
		/// <param name="sourceName">The prefab name of the piece whose snap points it takes</param>
		public static void CopyTo(ZNetScene scene, GameObject copy, string sourceName)
		{
			GameObject source = scene.GetPrefab(sourceName);
			if (source != null && !HasBorrowed(copy.transform))
			{
				CopyPoints(source.transform, copy.transform, false);
			}
		}

		/// <summary>
		/// Gives a prefab the snap points of the piece it's built like, when it doesn't have them yet - a game prop
		/// without a piece too, so the props built with this mod get them (see DvergrProps)
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="prefabName">The piece's prefab name</param>
		/// <param name="sourceName">The prefab name of the piece whose snap points it takes</param>
		private static void AddToPrefab(ZNetScene scene, string prefabName, string sourceName)
		{
			GameObject prefab = scene.GetPrefab(prefabName);
			GameObject source = scene.GetPrefab(sourceName);
			if (prefab == null || source == null)
			{
				return;
			}
			if (!HasBorrowed(prefab.transform))
			{
				int added = CopyPoints(source.transform, prefab.transform, false);
				if (added == 0)
				{
					Plugin.Log.LogWarning(prefabName + " has no snap points to take from " + sourceName);
					return;
				}
			}
			prefabsWithPoints.Add(prefab);
			borrowingHashes.Add(prefabName.GetStableHashCode());
		}

		/// <summary>
		/// Gives a piece in the world its prefab's snap points taken from another piece, or takes them away when its
		/// prefab has none
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="instance">A placed piece or placement ghost</param>
		private static void MatchPrefab(ZNetScene scene, GameObject instance)
		{
			string name = Utils.GetPrefabName(instance);
			if (!borrowedFrom.ContainsKey(name))
			{
				return;
			}
			GameObject prefab = scene.GetPrefab(name);
			bool want = (prefab != null && HasBorrowed(prefab.transform));
			if (want == HasBorrowed(instance.transform))
			{
				return;
			}
			if (want)
			{
				CopyPoints(prefab.transform, instance.transform, true);
			}
			else
			{
				RemovePoints(instance.transform, false);
			}
		}

		/// <summary>
		/// Adds a copy of each of a piece's snap points to another piece, at the same place in its local space, marked as
		/// taken from another piece
		/// </summary>
		/// <param name="from">The root of the piece whose snap points are copied</param>
		/// <param name="to">The root of the piece given them</param>
		/// <param name="borrowed">True to copy only the points taken from another piece, false only the piece's own</param>
		/// <returns>How many were added</returns>
		private static int CopyPoints(Transform from, Transform to, bool borrowed)
		{
			List<Transform> points = new List<Transform>();
			for (int i = 0; i < from.childCount; i++)
			{
				Transform child = from.GetChild(i);
				if (child.CompareTag(SnapPointTag) && IsBorrowed(child) == borrowed)
				{
					points.Add(child);
				}
			}
			foreach (Transform point in points)
			{
				GameObject copy = new GameObject(point.name);
				copy.tag = SnapPointTag;
				copy.transform.SetParent(to, false);
				copy.transform.localPosition = point.localPosition;
				copy.AddComponent<BorrowedPoint>();
			}
			return(points.Count);
		}

		/// <summary>
		/// Takes away the snap points a piece was given from another piece
		/// </summary>
		/// <param name="root">The piece's root transform</param>
		/// <param name="isPrefab">Whether the piece is the prefab asset rather than an instance in the world</param>
		private static void RemovePoints(Transform root, bool isPrefab)
		{
			for (int i = root.childCount - 1; i >= 0; i--)
			{
				Transform child = root.GetChild(i);
				if (!child.CompareTag(SnapPointTag) || !IsBorrowed(child))
				{
					continue;
				}
				if (isPrefab)
				{
					UnityEngine.Object.DestroyImmediate(child.gameObject, true);
				}
				else
				{
					// Detached first so GetSnapPoints stops finding it before Destroy runs at the end of the frame
					child.SetParent(null, false);
					UnityEngine.Object.Destroy(child.gameObject);
				}
			}
		}

		/// <summary>
		/// Whether a piece has snap points taken from another piece
		/// </summary>
		/// <param name="root">The piece's root transform</param>
		/// <returns>True when any child is one</returns>
		private static bool HasBorrowed(Transform root)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (child.CompareTag(SnapPointTag) && IsBorrowed(child))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
