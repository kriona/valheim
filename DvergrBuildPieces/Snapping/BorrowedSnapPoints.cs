using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Gives the game's props the snap points they lack - a prop built just like another piece takes that piece's snap
	/// points in place of its own, and a prop with none gets them at set places
	/// </summary>
	/// <remarks>
	/// The Dvergr towns' wooden corner stair has the Dvergr spiral staircase's meshes and colliders but no snap points,
	/// and More Vanilla Build Prefabs gives it one at each corner of its box, which the spiral staircase's replace. The
	/// large wood beam and pole and the 4x4 wood wall have none, and get them where More Vanilla Build Prefabs puts
	/// them - at the middle of each end of the beam and pole, so they join end to end, and at each corner of the wall. The
	/// beam also gets them along its top, every meter, for the beams of a deck laid across it, and two along its bottom,
	/// for the two beams it's laid across. The tall black marble column has only the middle and corners of its top and of
	/// its bottom, whatever another mod gives it, so a pole snaps to its center and a 2x2x2 black marble block lines up
	/// with it
	/// </remarks>
	internal static class BorrowedSnapPoints
	{
		/// <summary>
		/// The tag Piece.GetSnapPoints looks for on a piece's direct children
		/// </summary>
		private const string SnapPointTag = "snappoint";

		/// <summary>
		/// The name of the snap points added at set places, followed by each one's number - the game's own beams name
		/// their end points so, and shows the name when cycling through snap points by hand
		/// </summary>
		private const string AddedName = "$hud_snappoint_edge";

		/// <summary>
		/// How close two snap points sit to count as at the same place, in meters
		/// </summary>
		private const float SamePlace = 0.01f;

		/// <summary>
		/// The pieces given another piece's snap points, by prefab name, with the prefab whose snap points they take
		/// </summary>
		private static readonly Dictionary<string, string> borrowedFrom = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "dvergrtown_stair_corner_wood_left", "piece_dvergr_spiralstair" },
		};

		/// <summary>
		/// The props given snap points at set places, by prefab name, with the places in the prop's space, from its middle -
		/// the large wood beam is 6m long along x and 0.8m thick, the large pole 4m tall along y, the 4x4 wall 4.4m wide
		/// along x and 4m tall along y, and the tall marble column 8m tall along y and 2m wide
		/// </summary>
		internal static readonly Dictionary<string, Vector3[]> addedAt = new Dictionary<string, Vector3[]>(StringComparer.OrdinalIgnoreCase)
		{
			{
				"dvergrprops_wood_beam",
				new Vector3[]
				{
					new Vector3(3f, 0f, 0f), new Vector3(-3f, 0f, 0f),
					new Vector3(2.5f, 0.4f, 0f), new Vector3(1.5f, 0.4f, 0f), new Vector3(0.5f, 0.4f, 0f), new Vector3(-0.5f, 0.4f, 0f), new Vector3(-1.5f, 0.4f, 0f), new Vector3(-2.5f, 0.4f, 0f),
					new Vector3(2.1f, -0.4f, 0f), new Vector3(-2.1f, -0.4f, 0f)
				}
			},
			{ "dvergrprops_wood_pole", new Vector3[] { new Vector3(0f, 2f, 0f), new Vector3(0f, -2f, 0f) } },
			{ "dvergrprops_wood_wall", new Vector3[] { new Vector3(2.2f, 2f, 0f), new Vector3(-2.2f, 2f, 0f), new Vector3(2.2f, -2f, 0f), new Vector3(-2.2f, -2f, 0f) } },
			{
				"blackmarble_column_3",
				new Vector3[]
				{
					new Vector3(0f, 4f, 0f), new Vector3(0f, -4f, 0f),
					new Vector3(1f, 4f, 1f), new Vector3(1f, 4f, -1f), new Vector3(-1f, 4f, 1f), new Vector3(-1f, 4f, -1f),
					new Vector3(1f, -4f, 1f), new Vector3(1f, -4f, -1f), new Vector3(-1f, -4f, 1f), new Vector3(-1f, -4f, -1f)
				}
			},
		};

		/// <summary>
		/// The props whose snap points at set places stand in for any others they have
		/// </summary>
		private static readonly HashSet<string> addedOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "blackmarble_column_3" };

		/// <summary>
		/// The piece prefabs given snap points, so they can be taken away again when the mod is turned off without a world
		/// loaded, and those whose given points stand in for any others they have by the stable hash of their names, as a
		/// piece's ZDO stores its prefab
		/// </summary>
		private static readonly HashSet<GameObject> prefabsWithPoints = new HashSet<GameObject>();
		private static readonly HashSet<int> borrowingHashes = new HashSet<int>();

		/// <summary>
		/// Whether any piece prefab has given snap points that stand in for its others, so the snap point search can skip
		/// the lookup when none has
		/// </summary>
		public static bool Any
		{
			get
			{
				return(borrowingHashes.Count > 0);
			}
		}

		/// <summary>
		/// Gives the pieces the snap points they lack while the mod is on - their prefabs, the pieces already in the world
		/// and the placement ghost - or takes them away while it's off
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
				foreach (KeyValuePair<string, Vector3[]> pair in addedAt)
				{
					AddPlacesToPrefab(scene, pair.Key, pair.Value);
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
		/// Whether a piece's prefab has given snap points that stand in for any others it has - another piece's, or its
		/// only ones at set places (see addedOnly)
		/// </summary>
		/// <param name="prefabHash">The stable hash of the piece's prefab name</param>
		/// <returns>True when it has them</returns>
		public static bool Borrows(int prefabHash)
		{
			return(borrowingHashes.Contains(prefabHash));
		}

		/// <summary>
		/// Whether a snap point was given to a piece by this mod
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
		/// Gives the copy of a prop on the hammer the snap points the prop gets at set places, when it gets any, taking off
		/// its others when they stand in for them
		/// </summary>
		/// <param name="copy">The copy</param>
		/// <param name="propName">The prefab name of the game's prop it places</param>
		public static void AddPlacesTo(GameObject copy, string propName)
		{
			if (addedAt.TryGetValue(propName, out Vector3[] places) && !HasBorrowed(copy.transform))
			{
				for (int i = copy.transform.childCount - 1; i >= 0 && addedOnly.Contains(propName); i--)
				{
					GameObject child = copy.transform.GetChild(i).gameObject;
					if (child.CompareTag(SnapPointTag))
					{
						UnityEngine.Object.DestroyImmediate(child);
					}
				}
				AddPoints(copy.transform, places, false);
			}
		}

		/// <summary>
		/// Gives a prop's prefab its snap points at set places, when it doesn't have them yet, so the props built with this
		/// mod get them (see DvergrProps)
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="prefabName">The prop's prefab name</param>
		/// <param name="places">Where the snap points go, in the prop's space</param>
		private static void AddPlacesToPrefab(ZNetScene scene, string prefabName, Vector3[] places)
		{
			GameObject prefab = scene.GetPrefab(prefabName);
			if (prefab == null)
			{
				return;
			}
			bool only = addedOnly.Contains(prefabName);
			if (!HasBorrowed(prefab.transform))
			{
				AddPoints(prefab.transform, places, only);
			}
			prefabsWithPoints.Add(prefab);
			if (only)
			{
				borrowingHashes.Add(prefabName.GetStableHashCode());
			}
		}

		/// <summary>
		/// Adds a snap point at each of a list of places in a piece's space, marked as given by this mod
		/// </summary>
		/// <param name="to">The root of the piece given them</param>
		/// <param name="places">Where they go</param>
		/// <param name="all">Whether to add one where the piece already has one too, for a piece whose others are left
		/// out - More Vanilla Build Prefabs gives most of these props the same ones</param>
		private static void AddPoints(Transform to, Vector3[] places, bool all)
		{
			for (int i = 0; i < places.Length; i++)
			{
				if (!all && HasPointAt(to, places[i]))
				{
					continue;
				}
				GameObject point = new GameObject(AddedName + " " + (i + 1));
				point.tag = SnapPointTag;
				point.transform.SetParent(to, false);
				point.transform.localPosition = places[i];
				point.AddComponent<BorrowedPoint>();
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
		/// Gives a piece in the world the snap points this mod gave its prefab, or takes them away when its prefab has none
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="instance">A placed piece or placement ghost</param>
		private static void MatchPrefab(ZNetScene scene, GameObject instance)
		{
			string name = Utils.GetPrefabName(instance);
			if (!borrowedFrom.ContainsKey(name) && !addedAt.ContainsKey(name))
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
		/// given by this mod
		/// </summary>
		/// <param name="from">The root of the piece whose snap points are copied</param>
		/// <param name="to">The root of the piece given them</param>
		/// <param name="borrowed">True to copy only the points this mod gave it, false only the piece's own</param>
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
		/// Takes away the snap points this mod gave a piece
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
		/// Whether a piece has snap points this mod gave it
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

		/// <summary>
		/// Whether a piece has a snap point at a place in its space
		/// </summary>
		/// <param name="root">The piece's root transform</param>
		/// <param name="place">The place</param>
		/// <returns>True when a snap point sits within a centimeter of it</returns>
		private static bool HasPointAt(Transform root, Vector3 place)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (child.CompareTag(SnapPointTag) && (child.localPosition - place).sqrMagnitude < SamePlace * SamePlace)
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
