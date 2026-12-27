using System.Collections.Generic;
using Splatform;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The curved walls - an arc of the wall's slats around a spiral staircase (see CurveLayout), placed as two of the
	/// game's walls, each marked as half of the curve and showing its half once dressed (see Shape). Without the mod
	/// they're the two walls. The two halves know each other, so they're taken down, broken, repaired and
	/// highlighted together (see CurvedWallPatches). A curved beam's two beams are placed and paired the same way, and
	/// shaped by CurvedBeam
	/// </summary>
	internal static class CurvedWall
	{
		/// <summary>
		/// How far a piece can be from where a half's other half belongs, in meters, and how far it can be turned from
		/// the way it faces there, in degrees, to be taken for it - the world saves a piece's position and rotation as
		/// they were placed, so the two halves stay in step
		/// </summary>
		private const float MatchDistance = 0.05f;
		private const float MatchAngle = 1f;

		/// <summary>
		/// Each loaded half's other half once found, and the pieces found near where one belongs, reused for each search
		/// </summary>
		private static readonly Dictionary<WearNTear, WearNTear> partners = new Dictionary<WearNTear, WearNTear>();
		private static readonly List<Piece> nearby = new List<Piece>();

		/// <summary>
		/// The tag the game's snap points have, and the tag a snap point takes while it's left out
		/// </summary>
		private const string SnapPointTag = "snappoint";
		private const string UntaggedTag = "Untagged";

		/// <summary>
		/// The name of the child of each of a wall's looks that holds its planks, each a box the look's drawn mesh is made
		/// of, with its renderer off
		/// </summary>
		private const string PlanksChild = "high";

		/// <summary>
		/// How much shorter every other slat's planks are at the top and at the bottom, in meters - side by side on the
		/// curve, a plank overlaps the next one near the pole, so with the same height their tops and bottoms would lie
		/// in the same plane there and flicker
		/// </summary>
		private const float StaggerInset = 0.003f;

		/// <summary>
		/// How much taller a snow mesh's bounds are made, and how far up they're moved, as WearNTear.Awake does, so the
		/// snow's lumps aren't culled
		/// </summary>
		private const float SnowBoundsHeight = 1.25f;

		/// <summary>
		/// What a curved wall's piece shows - the curve it's half of, which way the curve faces, and which half, or the
		/// whole curve for the hammer's copy, whether it's a curved beam's (see CurvedBeam), and whether it's a Dvergr Town
		/// piece, made from the Dvergr towns' wall or pole (see TownWood)
		/// </summary>
		internal class Part
		{
			public CurveLayout Arc;
			public int Side;
			public int Mirror;
			public bool Whole;
			public bool Beam;
			public bool Town;
		}

		/// <summary>
		/// What shaping a wall changed, to put back as it's undressed
		/// </summary>
		internal class Changes
		{
			public readonly List<DvergrSkin.Swapped> Swapped = new List<DvergrSkin.Swapped>();
			public readonly List<GameObject> Added = new List<GameObject>();
			public readonly List<Collider> Disabled = new List<Collider>();
			public readonly List<Transform> Untagged = new List<Transform>();
			public readonly List<KeyValuePair<Transform, Vector3>> Scaled = new List<KeyValuePair<Transform, Vector3>>();
			public bool Weatherproofed;
		}

		/// <summary>
		/// The bent copies of the game's snow meshes, by the mesh, which way the curve faces and which half, shared by every
		/// wall that shows them
		/// </summary>
		private static readonly Dictionary<string, Mesh> bentSnow = new Dictionary<string, Mesh>();

		/// <summary>
		/// Shapes one of the game's walls as a curved wall - each look's planks hidden and laid around the curve in the
		/// Dvergr material, its collider swapped for one box per slat, the snap points away from the curve left out (or
		/// for the whole curve, moved to the curve's far end) and its snow bent along the curve
		/// </summary>
		/// <param name="gameObject">The wall</param>
		/// <param name="part">What it shows</param>
		/// <param name="material">The Dvergr material its wood takes, or null to keep the game's wood</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when the wall isn't built the way a curve needs, leaving it unchanged</returns>
		public static bool Shape(GameObject gameObject, Part part, Material material, Changes changes)
		{
			if (part.Beam)
			{
				return(CurvedBeam.Shape(gameObject, part, material, changes));
			}
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			BoxCollider box = gameObject.GetComponent<BoxCollider>();
			if (wear == null || box == null || wear.m_new == null || wear.m_new.transform.Find(PlanksChild) == null)
			{
				return(false);
			}
			List<CurveLayout.Pose> halves = new List<CurveLayout.Pose>();
			List<int> mirrors = new List<int>();
			Halves(part, halves, mirrors);
			Transform root = gameObject.transform;
			bool town = (part.Town && TownWood.ShapeCurved(gameObject, part, halves, mirrors, box, changes));
			if (!town)
			{
				foreach (GameObject look in new GameObject[] { wear.m_new, wear.m_worn, wear.m_broken })
				{
					ShapeLook(root, look, part.Arc, part.Side, halves, mirrors, material, changes);
				}
			}
			AddColliders(gameObject, box, (town ? TownWood.WallThickness : box.size.z), part.Arc, part.Side, halves, mirrors, changes);
			MoveSnapPoints(root, part, changes);
			if (wear.m_snow != null)
			{
				BendSnow(root, wear.m_snow, part, changes);
			}
			wear.m_colliders = null;
			RefreshRenderers(gameObject);
			return(true);
		}

		/// <summary>
		/// Lists the halves a piece shows - its own, or for the whole curve its own and the other, where the other sits in
		/// its space
		/// </summary>
		/// <param name="part">What it shows</param>
		/// <param name="halves">Gets where each half sits in the piece's space</param>
		/// <param name="mirrors">Gets which half each is, +1 for the first and -1 for the second</param>
		internal static void Halves(Part part, List<CurveLayout.Pose> halves, List<int> mirrors)
		{
			halves.Add(new CurveLayout.Pose());
			mirrors.Add(part.Whole ? 1 : part.Mirror);
			if (part.Whole)
			{
				halves.Add(part.Arc.Partner(part.Side));
				mirrors.Add(-1);
			}
		}

		/// <summary>
		/// Puts back what shaping a wall changed that the rest of undressing doesn't - its collider, its snap points, the
		/// size and bounds of its snow, the colliders its support is worked out from, its wear in the rain and the renderers
		/// the game holds for it
		/// </summary>
		/// <param name="gameObject">The wall</param>
		/// <param name="changes">What shaping changed</param>
		public static void Unshape(GameObject gameObject, Changes changes)
		{
			foreach (Collider collider in changes.Disabled)
			{
				if (collider != null)
				{
					collider.enabled = true;
				}
			}
			changes.Disabled.Clear();
			foreach (Transform point in changes.Untagged)
			{
				if (point != null)
				{
					point.tag = SnapPointTag;
				}
			}
			changes.Untagged.Clear();
			foreach (KeyValuePair<Transform, Vector3> scaled in changes.Scaled)
			{
				if (scaled.Key != null)
				{
					scaled.Key.localScale = scaled.Value;
				}
			}
			changes.Scaled.Clear();
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (wear != null)
			{
				if (wear.m_snow != null)
				{
					FitSnowBounds(wear.m_snow);
				}
				wear.m_colliders = null;
				if (changes.Weatherproofed)
				{
					wear.m_noRoofWear = true;
					changes.Weatherproofed = false;
				}
			}
			RefreshRenderers(gameObject);
		}

		/// <summary>
		/// Has the game find a wall's renderers again where it already holds them, for its highlight and its snow - it
		/// finds them as the wall wakes, which a wall placed or dressed while loaded is already past
		/// </summary>
		/// <param name="gameObject">The wall</param>
		internal static void RefreshRenderers(GameObject gameObject)
		{
			if (MaterialMan.instance != null && MaterialMan.instance.m_blocks.ContainsKey(gameObject.GetInstanceID()))
			{
				MaterialMan.instance.RegisterRenderers(gameObject, true);
			}
		}

		/// <summary>
		/// Hides the wood of one of a wall's looks and lays its planks around the curve in their place - each slat in its
		/// own place, taking the look's slats in turn from the wall's end of the curve, with a piece of each cross board
		/// behind it - then lays the Dvergr planks along them
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="look">The look, or null when the wall has none</param>
		/// <param name="arc">The curve</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="halves">Where each half shown sits in the wall's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="material">The Dvergr material the wood takes, or null to keep the game's wood</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		private static void ShapeLook(Transform root, GameObject look, CurveLayout arc, int side, List<CurveLayout.Pose> halves, List<int> mirrors, Material material, Changes changes)
		{
			Transform planks = ((look != null) ? look.transform.Find(PlanksChild) : null);
			if (planks == null)
			{
				return;
			}
			List<Transform> slats = new List<Transform>();
			List<Transform> boards = new List<Transform>();
			foreach (MeshRenderer renderer in planks.GetComponentsInChildren<MeshRenderer>(true))
			{
				Vector3 half = CurveLayout.HalfExtents(InRoot(root, renderer.transform.rotation), ScaleUnder(renderer.transform, root));
				if (half.y > half.x)
				{
					slats.Add(renderer.transform);
				}
				else
				{
					boards.Add(renderer.transform);
				}
			}
			if (slats.Count == 0)
			{
				return;
			}
			foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
			{
				if (!renderer.enabled || !IsActiveUnder(renderer.transform, look.transform) || !DvergrSkin.IsWood(renderer.sharedMaterials))
				{
					continue;
				}
				renderer.enabled = false;
				changes?.Swapped.Add(new DvergrSkin.Swapped { Renderer = renderer, Hidden = true });
			}
			for (int h = 0; h < halves.Count; h++)
			{
				int mirror = mirrors[h];
				slats.Sort((a, b) => (mirror * InRootPosition(root, a).x).CompareTo(mirror * InRootPosition(root, b).x));
				for (int segment = 0; segment < arc.SegmentsPerHalf; segment++)
				{
					Transform slat = slats[Mathf.Min(segment, slats.Count - 1)];
					AddPlank(root, look.transform, slat, true, arc, segment, halves[h], side, mirror, changes);
					foreach (Transform board in boards)
					{
						AddPlank(root, look.transform, board, false, arc, segment, halves[h], side, mirror, changes);
					}
				}
			}
			if (material != null)
			{
				DvergrSkin.Swap(look, material, changes?.Swapped);
			}
		}

		/// <summary>
		/// Adds a copy of one of a wall's planks in one slat's place on the curve - a slat made as wide as its place on the
		/// curve, or a cross board cut to the slat's width - those of every other slat a little shorter (see StaggerInset)
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="look">The look the copy is added to</param>
		/// <param name="plank">The plank</param>
		/// <param name="slat">True for a slat, false for a cross board</param>
		/// <param name="arc">The curve</param>
		/// <param name="segment">The slat's place, counted from the wall's end of the curve</param>
		/// <param name="half">Where the half sits in the wall's space</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="mirror">+1 for the first half, -1 for the second</param>
		/// <param name="changes">Gets the copy, or null to keep none</param>
		private static void AddPlank(Transform root, Transform look, Transform plank, bool slat, CurveLayout arc, int segment, CurveLayout.Pose half, int side, int mirror, Changes changes)
		{
			Vector3 position = InRootPosition(root, plank);
			Quaternion rotation = InRoot(root, plank.rotation);
			Vector3 scale = ScaleUnder(plank, root);
			Vector3 extents = CurveLayout.HalfExtents(rotation, scale);
			int along = CurveLayout.AlongAxis(rotation);
			float width = arc.Width(position.z, extents.z, side);
			scale[along] = (slat ? (scale[along] * width / CurveLayout.SlatPitch) : width);
			if (segment % 2 == 1)
			{
				int up = CurveLayout.UpAxis(rotation);
				scale[up] = Mathf.Max(scale[up] - (2f * StaggerInset), 0.5f * scale[up]);
			}
			CurveLayout.Pose pose = CurveLayout.Compose(half, arc.Place(segment, position.y, position.z, side, mirror));
			GameObject copy = Object.Instantiate(plank.gameObject, look, false);
			copy.name = "curved " + plank.name;
			copy.transform.SetPositionAndRotation(root.TransformPoint(pose.Position), root.rotation * Quaternion.Euler(0f, pose.Yaw, 0f) * rotation);
			copy.transform.localScale = DivideBy(scale, ScaleUnder(look, root));
			copy.SetActive(true);
			// The game's planks are only drawn merged into their look's combined mesh, so their own renderers are off
			copy.GetComponent<MeshRenderer>().enabled = true;
			changes?.Added.Add(copy);
		}

		/// <summary>
		/// Turns the wall's collider off and adds a box in each slat's place, as tall as it, on the wall's layer
		/// </summary>
		/// <param name="gameObject">The wall</param>
		/// <param name="box">The wall's collider</param>
		/// <param name="thickness">How thick the boxes are, in meters</param>
		/// <param name="arc">The curve</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <param name="halves">Where each half shown sits in the wall's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="changes">Gets the boxes and the turned off collider, or null to keep none</param>
		private static void AddColliders(GameObject gameObject, BoxCollider box, float thickness, CurveLayout arc, int side, List<CurveLayout.Pose> halves, List<int> mirrors, Changes changes)
		{
			float width = arc.Width(box.center.z, thickness * 0.5f, side);
			for (int h = 0; h < halves.Count; h++)
			{
				for (int segment = 0; segment < arc.SegmentsPerHalf; segment++)
				{
					CurveLayout.Pose pose = CurveLayout.Compose(halves[h], arc.Place(segment, box.center.y, box.center.z, side, mirrors[h]));
					GameObject holder = new GameObject("curved collider");
					holder.layer = gameObject.layer;
					holder.transform.SetParent(gameObject.transform, false);
					holder.transform.localPosition = pose.Position;
					holder.transform.localRotation = Quaternion.Euler(0f, pose.Yaw, 0f);
					BoxCollider added = holder.AddComponent<BoxCollider>();
					added.size = new Vector3(width, box.size.y, thickness);
					changes?.Added.Add(holder);
				}
			}
			box.enabled = false;
			changes?.Disabled.Add(box);
		}

		/// <summary>
		/// Leaves out a half's snap points at the wall's end away from its end of the curve, which isn't on the curve, so
		/// only those at its end of the curve snap - or for the whole curve, moves the first wall's other points to the
		/// curve's far end
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="part">What it shows</param>
		/// <param name="changes">Gets the points left out, or null to keep none</param>
		internal static void MoveSnapPoints(Transform root, Part part, Changes changes)
		{
			int mirror = (part.Whole ? 1 : part.Mirror);
			Vector3 far = part.Arc.FarEnd(part.Side);
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (!child.CompareTag(SnapPointTag) || (child.localPosition.x * mirror) <= 0f)
				{
					continue;
				}
				if (part.Whole)
				{
					child.localPosition = new Vector3(far.x, child.localPosition.y, far.z);
				}
				else
				{
					child.tag = UntaggedTag;
					changes?.Untagged.Add(child);
				}
			}
		}

		/// <summary>
		/// Bends the wall's snow along its half of the curve, or the whole curve, giving its renderer bounds that hold it
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="snow">The wall's snow</param>
		/// <param name="part">What it shows</param>
		/// <param name="changes">Gets the snow's mesh before, or null to keep none</param>
		internal static void BendSnow(Transform root, MeshRenderer snow, Part part, Changes changes)
		{
			MeshFilter filter = snow.GetComponent<MeshFilter>();
			Mesh mesh = ((filter != null) ? filter.sharedMesh : null);
			if (mesh == null || !mesh.isReadable)
			{
				return;
			}
			Matrix4x4 toRoot = root.worldToLocalMatrix * snow.transform.localToWorldMatrix;
			string key = mesh.GetInstanceID() + " " + part.Arc.Angle + " " + part.Side + " " + (part.Whole ? 0 : part.Mirror) + " " + toRoot.GetHashCode();
			if (!bentSnow.TryGetValue(key, out Mesh bent) || bent == null)
			{
				bent = Bent(mesh, toRoot, part);
				bentSnow[key] = bent;
			}
			changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = mesh });
			filter.sharedMesh = bent;
			FitSnowBounds(snow);
		}

		/// <summary>
		/// Copies a snow mesh bent along a half of the curve, or both halves laid end to end for the whole curve
		/// </summary>
		/// <param name="mesh">The snow mesh</param>
		/// <param name="toRoot">Moves points from the snow's space into the wall's</param>
		/// <param name="part">What the wall shows</param>
		/// <returns>The bent copy</returns>
		private static Mesh Bent(Mesh mesh, Matrix4x4 toRoot, Part part)
		{
			Matrix4x4 fromRoot = toRoot.inverse;
			Vector3[] vertices = mesh.vertices;
			Vector3[] normals = mesh.normals;
			int[] triangles = mesh.triangles;
			Vector2[] uv = mesh.uv;
			List<CurveLayout.Pose> halves = new List<CurveLayout.Pose>();
			List<int> mirrors = new List<int>();
			Halves(part, halves, mirrors);
			List<Vector3> outVertices = new List<Vector3>();
			List<Vector3> outNormals = new List<Vector3>();
			List<Vector2> outUv = new List<Vector2>();
			List<int> outTriangles = new List<int>();
			for (int h = 0; h < halves.Count; h++)
			{
				int first = outVertices.Count;
				for (int i = 0; i < vertices.Length; i++)
				{
					Vector3 point = toRoot.MultiplyPoint3x4(vertices[i]);
					float yaw = CurveLayout.YawAt(part.Arc.BendAngle(point, mirrors[h]), part.Side, mirrors[h]);
					CurveLayout.Pose bent = CurveLayout.Compose(halves[h], new CurveLayout.Pose { Position = part.Arc.Bend(point, part.Side, mirrors[h]), Yaw = yaw });
					outVertices.Add(fromRoot.MultiplyPoint3x4(bent.Position));
					Vector3 normal = ((i < normals.Length) ? toRoot.MultiplyVector(normals[i]) : Vector3.up);
					outNormals.Add(fromRoot.MultiplyVector(CurveLayout.Turn(normal, bent.Yaw)).normalized);
					outUv.Add((i < uv.Length) ? uv[i] : Vector2.zero);
				}
				foreach (int index in triangles)
				{
					outTriangles.Add(first + index);
				}
			}
			Mesh copy = new Mesh();
			copy.name = mesh.name + "_curved";
			copy.SetVertices(outVertices);
			copy.SetNormals(outNormals);
			copy.SetUVs(0, outUv);
			copy.SetTriangles(outTriangles, 0);
			copy.RecalculateBounds();
			copy.RecalculateTangents();
			return(copy);
		}

		/// <summary>
		/// Gives a snow renderer bounds that hold its mesh, made taller as WearNTear.Awake makes them
		/// </summary>
		/// <param name="snow">The snow's renderer</param>
		internal static void FitSnowBounds(MeshRenderer snow)
		{
			snow.ResetBounds();
			Bounds bounds = snow.bounds;
			bounds.Expand(Vector3.up * SnowBoundsHeight);
			bounds.center += Vector3.up * 0.5f * SnowBoundsHeight;
			snow.bounds = bounds;
		}

		/// <summary>
		/// Places the second half of a curved wall just placed - another of the game's walls at the curve's far end, made
		/// by the same player
		/// </summary>
		/// <param name="first">The first half, just placed</param>
		/// <param name="prefab">The game's wall</param>
		/// <param name="arc">The curve</param>
		/// <param name="side">+1 for slats facing the pole, -1 for cross boards facing it</param>
		/// <returns>The second half, or null when it couldn't be placed</returns>
		public static GameObject PlacePartner(Piece first, GameObject prefab, CurveLayout arc, int side)
		{
			CurveLayout.Pose pose = arc.Partner(side);
			Transform at = first.transform;
			GameObject second = Object.Instantiate(prefab, at.TransformPoint(pose.Position), at.rotation * Quaternion.Euler(0f, pose.Yaw, 0f));
			ZNetView view = second.GetComponent<ZNetView>();
			Piece piece = second.GetComponent<Piece>();
			if (view == null || !view.IsValid() || piece == null)
			{
				Object.Destroy(second);
				return(null);
			}
			piece.SetCreator(first.GetCreator(), PlatformManager.DistributionPlatform.LocalUser.PlatformUserID);
			second.GetComponent<WearNTear>()?.OnPlaced();
			if (first.m_nview.GetZDO().IsCheated())
			{
				view.GetZDO().SetCheated(true);
			}
			return(second);
		}

		/// <summary>
		/// Finds the other half of a curved wall, when it's loaded - the piece of the same wall marked as its other half,
		/// where that half belongs and facing the way it faces there
		/// </summary>
		/// <remarks>
		/// The halves are found by where they are rather than by their ZDOIDs, since a world gives its ZDOs new ZDOIDs as
		/// it loads
		/// </remarks>
		/// <param name="wear">One half</param>
		/// <returns>The other half, or null when it's not a half or the other isn't loaded</returns>
		public static WearNTear Partner(WearNTear wear)
		{
			ZNetView view = wear.m_nview;
			if (view == null || !view.IsValid())
			{
				return(null);
			}
			if (partners.TryGetValue(wear, out WearNTear known))
			{
				if (known != null && known.m_nview != null && known.m_nview.IsValid())
				{
					return(known);
				}
				partners.Remove(wear);
			}
			ZDO zdo = view.GetZDO();
			if (!DvergrPieces.CurveHalf(zdo, out CurveLayout arc, out int side, out int mirror, out int otherSkin))
			{
				return(null);
			}
			CurveLayout.Pose other = arc.OtherHalf(side, mirror);
			Transform at = wear.transform;
			Vector3 position = at.TransformPoint(other.Position);
			Quaternion rotation = at.rotation * Quaternion.Euler(0f, other.Yaw, 0f);
			nearby.Clear();
			Piece.GetAllPiecesInRadius(position, MatchDistance, nearby);
			foreach (Piece piece in nearby)
			{
				ZNetView otherView = piece.m_nview;
				if (piece.gameObject == wear.gameObject || otherView == null || !otherView.IsValid() || Quaternion.Angle(piece.transform.rotation, rotation) > MatchAngle)
				{
					continue;
				}
				ZDO otherZdo = otherView.GetZDO();
				WearNTear found = piece.GetComponent<WearNTear>();
				if (found == null || otherZdo.GetPrefab() != zdo.GetPrefab() || otherZdo.GetInt(DvergrPieces.SkinKey) != otherSkin)
				{
					continue;
				}
				partners[wear] = found;
				partners[found] = wear;
				nearby.Clear();
				return(found);
			}
			nearby.Clear();
			return(null);
		}

		/// <summary>
		/// Forgets a half's other half, as it's taken down
		/// </summary>
		/// <param name="wear">The half</param>
		public static void Forget(WearNTear wear)
		{
			if (wear != null && partners.TryGetValue(wear, out WearNTear other))
			{
				partners.Remove(wear);
				if (other != null)
				{
					partners.Remove(other);
				}
			}
		}

		/// <summary>
		/// Turns a rotation into the wall's space
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="rotation">The rotation in the world</param>
		/// <returns>The rotation in the wall's space</returns>
		private static Quaternion InRoot(Transform root, Quaternion rotation)
		{
			return(Quaternion.Inverse(root.rotation) * rotation);
		}

		/// <summary>
		/// Finds where a part is in the wall's space
		/// </summary>
		/// <param name="root">The wall</param>
		/// <param name="part">The part</param>
		/// <returns>Its position in the wall's space</returns>
		private static Vector3 InRootPosition(Transform root, Transform part)
		{
			return(root.InverseTransformPoint(part.position));
		}

		/// <summary>
		/// Works out the scale a part of a wall is drawn at within it - its own and its parents' up to the wall
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="root">The wall</param>
		/// <returns>The scale</returns>
		internal static Vector3 ScaleUnder(Transform part, Transform root)
		{
			Vector3 scale = Vector3.one;
			for (Transform at = part; at != null && at != root; at = at.parent)
			{
				scale = Vector3.Scale(scale, at.localScale);
			}
			return(scale);
		}

		/// <summary>
		/// Divides one scale by another, axis by axis
		/// </summary>
		/// <param name="scale">The scale</param>
		/// <param name="by">The scale it's divided by</param>
		/// <returns>The quotient</returns>
		private static Vector3 DivideBy(Vector3 scale, Vector3 by)
		{
			return(new Vector3(scale.x / by.x, scale.y / by.y, scale.z / by.z));
		}

		/// <summary>
		/// Whether a transform and its parents up to a root are active, which works on a copy under an inactive object
		/// where activeInHierarchy doesn't
		/// </summary>
		/// <param name="transform">The transform to check</param>
		/// <param name="root">The root, which isn't checked</param>
		/// <returns>True when nothing between them is inactive</returns>
		internal static bool IsActiveUnder(Transform transform, Transform root)
		{
			for (Transform current = transform; current != null && current != root; current = current.parent)
			{
				if (!current.gameObject.activeSelf)
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
