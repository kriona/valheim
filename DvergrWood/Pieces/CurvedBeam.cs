using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrWood
{
	/// <summary>
	/// The curved beams - two of the game's 2m beams, or for the shorter curve two 1m beams, bent along the curve a
	/// curved wall of their length follows (see CurveLayout), along the line its top's snap points are on, so a curved
	/// beam snaps onto a curved wall's top. Each beam is placed and paired as a curved wall's half is (see CurvedWall),
	/// and shows its half once dressed (see Shape)
	/// </summary>
	internal static class CurvedBeam
	{
		/// <summary>
		/// How many straight stretches each half of a curved beam is bent in
		/// </summary>
		internal const int SlicesPerHalf = 8;

		/// <summary>
		/// The bent copies of the beams' meshes, by the mesh, the curve, which way it faces and which half, shared by every
		/// beam that shows them
		/// </summary>
		private static readonly Dictionary<string, Mesh> bentMeshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// Shapes one of the game's beams as a curved beam - each look's mesh cut along its length and bent along the
		/// curve, in the Dvergr material, its collider swapped for one box per stretch of the curve, the snap point away
		/// from the curve left out (or for the whole curve, moved to the curve's far end) and its snow bent along the curve
		/// </summary>
		/// <param name="gameObject">The beam</param>
		/// <param name="part">What it shows</param>
		/// <param name="material">The Dvergr material its wood takes, or null to keep the game's wood</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when the beam isn't built the way a curve needs, leaving it unchanged</returns>
		public static bool Shape(GameObject gameObject, CurvedWall.Part part, Material material, CurvedWall.Changes changes)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			BoxCollider box = FindCollider(gameObject);
			if (wear == null || box == null || wear.m_new == null || wear.m_new.GetComponent<MeshFilter>() == null)
			{
				return(false);
			}
			List<CurveLayout.Pose> halves = new List<CurveLayout.Pose>();
			List<int> mirrors = new List<int>();
			CurvedWall.Halves(part, halves, mirrors);
			Transform root = gameObject.transform;
			List<GameObject> looks = new List<GameObject>();
			foreach (GameObject look in new GameObject[] { wear.m_new, wear.m_worn, wear.m_broken })
			{
				// A beam's broken look can be its worn one, which mustn't be bent twice
				if (look != null && !looks.Contains(look))
				{
					looks.Add(look);
					BendLook(root, look, part, halves, mirrors, material, changes);
				}
			}
			AddColliders(gameObject, box, part.Arc, part.Side, halves, mirrors, changes);
			CurvedWall.MoveSnapPoints(root, part, changes);
			if (wear.m_snow != null)
			{
				CurvedWall.BendSnow(root, wear.m_snow, part, changes);
			}
			wear.m_colliders = null;
			CurvedWall.RefreshRenderers(gameObject);
			return(true);
		}

		/// <summary>
		/// Finds the beam's collider - on a part of its own, which may sit under an inactive object
		/// </summary>
		/// <param name="gameObject">The beam</param>
		/// <returns>The collider, or null when it has none</returns>
		private static BoxCollider FindCollider(GameObject gameObject)
		{
			foreach (BoxCollider box in gameObject.GetComponentsInChildren<BoxCollider>(true))
			{
				if (box.enabled && CurvedWall.IsActiveUnder(box.transform, gameObject.transform))
				{
					return(box);
				}
			}
			return(null);
		}

		/// <summary>
		/// Bends each of a look's wooden meshes along the curve, after laying the Dvergr planks along them, so the planks
		/// follow the bend
		/// </summary>
		/// <param name="root">The beam</param>
		/// <param name="look">The look</param>
		/// <param name="part">What the beam shows</param>
		/// <param name="halves">Where each half shown sits in the beam's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="material">The Dvergr material the wood takes, or null to keep the game's wood</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		private static void BendLook(Transform root, GameObject look, CurvedWall.Part part, List<CurveLayout.Pose> halves, List<int> mirrors, Material material, CurvedWall.Changes changes)
		{
			List<MeshFilter> filters = new List<MeshFilter>();
			foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (filter != null && filter.sharedMesh != null && DvergrSkin.IsWood(renderer.sharedMaterials))
				{
					filters.Add(filter);
					changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = filter.sharedMesh });
				}
			}
			if (material != null)
			{
				DvergrSkin.Swap(look, root, material, changes?.Swapped);
			}
			foreach (MeshFilter filter in filters)
			{
				Matrix4x4 toRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
				Mesh mesh = filter.sharedMesh;
				string key = mesh.GetInstanceID() + " " + part.Arc.Angle + " " + part.Side + " " + (part.Whole ? 0 : part.Mirror) + " " + toRoot.GetHashCode();
				if (!bentMeshes.TryGetValue(key, out Mesh bent) || bent == null)
				{
					bent = Bent(mesh, toRoot, part, halves, mirrors);
					if (bent == null)
					{
						continue;
					}
					bentMeshes[key] = bent;
				}
				filter.sharedMesh = bent;
			}
		}

		/// <summary>
		/// Copies a beam's mesh cut along its length and bent along a half of the curve, or both halves laid end to end
		/// for the whole curve - its texture coordinates kept, so the planks laid along it bend with it
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="toRoot">Moves points from the mesh's space into the beam's</param>
		/// <param name="part">What the beam shows</param>
		/// <param name="halves">Where each half shown sits in the beam's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <returns>The bent copy, or null when the mesh couldn't be read</returns>
		private static Mesh Bent(Mesh mesh, Matrix4x4 toRoot, CurvedWall.Part part, List<CurveLayout.Pose> halves, List<int> mirrors)
		{
			if (!Read(mesh, out Vector3[] positions, out Vector3[] normals, out Vector2[] uvs, out Color32[] colors, out int[][] parts))
			{
				return(null);
			}
			// Normals move by the inverse transpose, so the scaled beam's bevels keep facing the right way
			Matrix4x4 normalsToRoot = toRoot.inverse.transpose;
			Matrix4x4 fromRoot = toRoot.inverse;
			Matrix4x4 normalsFromRoot = toRoot.transpose;
			MeshSlice.Vertex[] vertices = new MeshSlice.Vertex[positions.Length];
			for (int i = 0; i < positions.Length; i++)
			{
				vertices[i] = new MeshSlice.Vertex
				{
					Position = toRoot.MultiplyPoint3x4(positions[i]),
					Normal = normalsToRoot.MultiplyVector(normals[i]).normalized,
					Uv = ((uvs != null && i < uvs.Length) ? uvs[i] : Vector2.zero),
					Color = ((colors != null && i < colors.Length) ? colors[i] : new Color32(255, 255, 255, 255))
				};
			}
			List<float> cuts = Cuts(part.Arc.HalfWall);
			List<Vector3> outPositions = new List<Vector3>();
			List<Vector3> outNormals = new List<Vector3>();
			List<Vector2> outUvs = new List<Vector2>();
			List<Color32> outColors = new List<Color32>();
			List<int>[] outParts = new List<int>[parts.Length];
			for (int p = 0; p < parts.Length; p++)
			{
				outParts[p] = new List<int>();
				List<MeshSlice.Vertex> cutVertices = new List<MeshSlice.Vertex>();
				List<int> cutTriangles = new List<int>();
				MeshSlice.Cut(vertices, parts[p], cuts, cutVertices, cutTriangles);
				for (int h = 0; h < halves.Count; h++)
				{
					int first = outPositions.Count;
					foreach (MeshSlice.Vertex vertex in cutVertices)
					{
						float yaw = CurveLayout.YawAt(part.Arc.BendAngle(vertex.Position, mirrors[h]), part.Side, mirrors[h]);
						CurveLayout.Pose bent = CurveLayout.Compose(halves[h], new CurveLayout.Pose { Position = part.Arc.Bend(vertex.Position, part.Side, mirrors[h]), Yaw = yaw });
						outPositions.Add(fromRoot.MultiplyPoint3x4(bent.Position));
						outNormals.Add(normalsFromRoot.MultiplyVector(CurveLayout.Turn(vertex.Normal, bent.Yaw)).normalized);
						outUvs.Add(vertex.Uv);
						outColors.Add(vertex.Color);
					}
					foreach (int index in cutTriangles)
					{
						outParts[p].Add(first + index);
					}
				}
			}
			Mesh copy = new Mesh();
			copy.name = mesh.name + "_curved";
			copy.indexFormat = ((outPositions.Count > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16);
			copy.SetVertices(outPositions);
			copy.SetNormals(outNormals);
			copy.SetUVs(0, outUvs);
			if (colors != null)
			{
				copy.SetColors(outColors);
			}
			copy.subMeshCount = outParts.Length;
			for (int p = 0; p < outParts.Length; p++)
			{
				copy.SetTriangles(outParts[p], p, false);
			}
			copy.RecalculateBounds();
			copy.RecalculateTangents();
			return(copy);
		}

		/// <summary>
		/// Works out where a beam's half is cut along its length - SlicesPerHalf stretches of the same length
		/// </summary>
		/// <param name="halfWall">Half the beam's length</param>
		/// <returns>Where each cut stands along the beam's x</returns>
		internal static List<float> Cuts(float halfWall)
		{
			List<float> cuts = new List<float>();
			for (int i = 1; i < SlicesPerHalf; i++)
			{
				cuts.Add(-halfWall + (2f * halfWall * i / SlicesPerHalf));
			}
			return(cuts);
		}

		/// <summary>
		/// Reads a mesh's vertices and triangles, from the graphics card when the game keeps it only there (see
		/// MeshReader)
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="positions">Set to its vertices</param>
		/// <param name="normals">Set to their normals</param>
		/// <param name="uvs">Set to their texture coordinates, or null when it has none</param>
		/// <param name="colors">Set to their colors, or null when it has none</param>
		/// <param name="parts">Set to each part's triangles</param>
		/// <returns>False when it couldn't be read, or has no normals</returns>
		private static bool Read(Mesh mesh, out Vector3[] positions, out Vector3[] normals, out Vector2[] uvs, out Color32[] colors, out int[][] parts)
		{
			if (mesh.isReadable)
			{
				positions = mesh.vertices;
				normals = mesh.normals;
				uvs = mesh.uv;
				colors = mesh.colors32;
				parts = new int[mesh.subMeshCount][];
				for (int p = 0; p < parts.Length; p++)
				{
					parts[p] = mesh.GetTriangles(p);
				}
			}
			else
			{
				MeshReader.Read read = MeshReader.From(mesh);
				positions = read?.Positions;
				normals = read?.Normals;
				uvs = read?.Uvs;
				colors = read?.Colors;
				parts = read?.Parts;
			}
			if (uvs != null && uvs.Length == 0)
			{
				uvs = null;
			}
			if (colors != null && colors.Length == 0)
			{
				colors = null;
			}
			return(positions != null && positions.Length > 0 && normals != null && normals.Length == positions.Length && parts != null);
		}

		/// <summary>
		/// Turns the beam's collider off and adds a box in each stretch of the curve, as tall and thick as the beam, on
		/// the beam's layer
		/// </summary>
		/// <param name="gameObject">The beam</param>
		/// <param name="box">The beam's collider</param>
		/// <param name="arc">The curve</param>
		/// <param name="side">Which way the curve faces (see CurvedWall.Part)</param>
		/// <param name="halves">Where each half shown sits in the beam's space</param>
		/// <param name="mirrors">Which half each is, +1 for the first and -1 for the second</param>
		/// <param name="changes">Gets the boxes and the turned off collider, or null to keep none</param>
		private static void AddColliders(GameObject gameObject, BoxCollider box, CurveLayout arc, int side, List<CurveLayout.Pose> halves, List<int> mirrors, CurvedWall.Changes changes)
		{
			Transform root = gameObject.transform;
			Vector3 center = root.InverseTransformPoint(box.transform.TransformPoint(box.center));
			Vector3 size = Vector3.Scale(box.size, CurvedWall.ScaleUnder(box.transform, root));
			float width = arc.Width(center.z, size.z * 0.5f, side);
			for (int h = 0; h < halves.Count; h++)
			{
				for (int segment = 0; segment < arc.SegmentsPerHalf; segment++)
				{
					CurveLayout.Pose pose = CurveLayout.Compose(halves[h], arc.Place(segment, center.y, center.z, side, mirrors[h]));
					GameObject holder = new GameObject("curved collider");
					holder.layer = box.gameObject.layer;
					holder.transform.SetParent(root, false);
					holder.transform.localPosition = pose.Position;
					holder.transform.localRotation = Quaternion.Euler(0f, pose.Yaw, 0f);
					BoxCollider added = holder.AddComponent<BoxCollider>();
					added.size = new Vector3(width, size.y, size.z);
					changes?.Added.Add(holder);
				}
			}
			box.enabled = false;
			changes?.Disabled.Add(box);
		}
	}
}
