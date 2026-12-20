using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Cuts a Dvergr wood floor 2x2 along the curve of a spiral staircase and its curved walls (see FloorCut) - its
	/// meshes and its snow cut along the curve, a rim along the cut from the bottom of what's cut to its top, and its box
	/// collider swapped for one of the floor's shape, so nothing stands on the part that's cut away
	/// </summary>
	/// <remarks>
	/// The floor is the game's wood floor 2x2 with the Dvergr floor's parts (see DvergrSkin.Remodel), so without the mod
	/// it's a wood floor 2x2
	/// </remarks>
	internal static class CurvedFloor
	{
		/// <summary>
		/// The name of the collider added in place of the floor's own
		/// </summary>
		private const string ColliderName = "curved floor collider";

		/// <summary>
		/// The cut copies of the game's meshes, by the mesh, the floor and where the mesh sits in it, shared by every floor
		/// that shows them
		/// </summary>
		private static readonly Dictionary<string, Mesh> cutMeshes = new Dictionary<string, Mesh>();

		/// <summary>
		/// The colliders' meshes, by the floor and the colliders' bottom and top
		/// </summary>
		private static readonly Dictionary<string, List<Mesh>> colliderMeshes = new Dictionary<string, List<Mesh>>();

		/// <summary>
		/// A corner of a cut triangle - all a mesh's vertex holds, and where it is in the floor's space
		/// </summary>
		private struct Corner
		{
			public Vector3 Position;
			public Vector3 Normal;
			public Vector4 Tangent;
			public Vector2 Uv;
			public Color Color;
			public Vector3 InFloor;
		}

		/// <summary>
		/// Cuts a dressed floor along the curve - its Dvergr parts' meshes and its snow - and gives it a collider of its
		/// shape
		/// </summary>
		/// <param name="gameObject">The floor, dressed in the Dvergr floor's parts</param>
		/// <param name="side">+1 for the convex floor inside the curve, -1 for the concave floor outside it</param>
		/// <param name="turned">Whether its planks are turned a quarter turn, to run across the other way</param>
		/// <param name="changes">Gets what was changed, or null to keep none</param>
		/// <returns>False when it's not built the way a curved floor needs, changing nothing</returns>
		public static bool Cut(GameObject gameObject, int side, bool turned, CurvedWall.Changes changes)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (wear == null || !HasBox(gameObject))
			{
				return(false);
			}
			Transform root = gameObject.transform;
			foreach (GameObject look in new[] { wear.m_new, wear.m_worn, wear.m_broken })
			{
				if (look == null)
				{
					continue;
				}
				foreach (MeshRenderer renderer in look.GetComponentsInChildren<MeshRenderer>(true))
				{
					if (renderer.enabled && CurvedWall.IsActiveUnder(renderer.transform, look.transform))
					{
						CutPart(root, renderer, side, turned, true, changes);
					}
				}
			}
			if (wear.m_snow != null)
			{
				CutPart(root, wear.m_snow, side, turned, false, changes);
				CurvedWall.FitSnowBounds(wear.m_snow);
			}
			SwapColliders(gameObject, side, changes);
			wear.m_colliders = null;
			CurvedWall.RefreshRenderers(gameObject);
			return(true);
		}

		/// <summary>
		/// Checks whether a floor has the box collider its shape's collider is made from
		/// </summary>
		/// <param name="gameObject">The floor</param>
		/// <returns>True when it has</returns>
		private static bool HasBox(GameObject gameObject)
		{
			foreach (BoxCollider box in gameObject.GetComponentsInChildren<BoxCollider>(true))
			{
				if (!box.isTrigger)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gives one of a floor's renderers its mesh cut along the curve
		/// </summary>
		/// <param name="root">The floor</param>
		/// <param name="renderer">The renderer</param>
		/// <param name="side">Which side of the curve the floor keeps</param>
		/// <param name="turned">Whether the mesh is turned a quarter turn in the floor before it's cut</param>
		/// <param name="rim">Whether a rim is laid along the cut</param>
		/// <param name="changes">Gets the mesh before, or null</param>
		private static void CutPart(Transform root, MeshRenderer renderer, int side, bool turned, bool rim, CurvedWall.Changes changes)
		{
			MeshFilter filter = renderer.GetComponent<MeshFilter>();
			Mesh mesh = ((filter != null) ? filter.sharedMesh : null);
			if (mesh == null)
			{
				return;
			}
			Matrix4x4 toFloor = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
			string key = mesh.GetInstanceID() + "|" + side + "|" + turned + "|" + rim + "|" + MatrixKey(toFloor);
			if (!cutMeshes.TryGetValue(key, out Mesh cut) || cut == null)
			{
				cut = CutMesh(mesh, toFloor, side, turned, rim);
				if (cut == null)
				{
					Plugin.Log.LogWarning("Couldn't cut the mesh " + mesh.name + " along the curve - it keeps the Dvergr floor's look");
				}
				else
				{
					Plugin.Log.LogInfo("Cut the mesh " + mesh.name + " (" + mesh.vertexCount + " vertices) along the curve for the " + ((side > 0) ? "convex" : "concave") + " floor - " + cut.vertexCount + " vertices");
				}
				cutMeshes[key] = cut;
			}
			if (cut == null)
			{
				return;
			}
			changes?.Swapped.Add(new DvergrSkin.Swapped { Filter = filter, Mesh = mesh });
			filter.sharedMesh = cut;
		}

		/// <summary>
		/// Reads a mesh - from what the game keeps of it when that's all of it, or else back from the graphics card, as
		/// the game keeps only some of its meshes' data even when it marks them readable
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <returns>What was read, or null when it couldn't be</returns>
		private static MeshReader.Read ReadMesh(Mesh mesh)
		{
			if (mesh.isReadable)
			{
				MeshReader.Read kept = new MeshReader.Read
				{
					Positions = mesh.vertices,
					Normals = mesh.normals,
					Tangents = mesh.tangents,
					Uvs = mesh.uv,
					Colors = mesh.colors32,
					Parts = new int[mesh.subMeshCount][]
				};
				bool whole = (kept.Positions.Length == mesh.vertexCount && kept.Positions.Length > 0);
				for (int sub = 0; sub < mesh.subMeshCount; sub++)
				{
					kept.Parts[sub] = mesh.GetTriangles(sub);
					if (kept.Parts[sub].Length != (int)mesh.GetIndexCount(sub))
					{
						whole = false;
					}
				}
				if (whole)
				{
					return(kept);
				}
			}
			return(MeshReader.From(mesh));
		}

		/// <summary>
		/// A mesh's place in the floor written out, rounded to a tenth of a millimeter, so meshes placed alike share a key
		/// </summary>
		/// <param name="matrix">The mesh's place in the floor</param>
		/// <returns>The key</returns>
		private static string MatrixKey(Matrix4x4 matrix)
		{
			System.Text.StringBuilder key = new System.Text.StringBuilder();
			for (int i = 0; i < 12; i++)
			{
				key.Append(Mathf.RoundToInt(matrix[i] * 10000f)).Append(',');
			}
			return(key.ToString());
		}

		/// <summary>
		/// Moves what was read of a mesh - its positions, normals and tangents
		/// </summary>
		/// <param name="read">What was read</param>
		/// <param name="move">The move, in the mesh's own space</param>
		private static void Turn(MeshReader.Read read, Matrix4x4 move)
		{
			Matrix4x4 normalMove = move.inverse.transpose;
			for (int i = 0; i < read.Positions.Length; i++)
			{
				read.Positions[i] = move.MultiplyPoint3x4(read.Positions[i]);
			}
			if (read.Normals != null)
			{
				for (int i = 0; i < read.Normals.Length; i++)
				{
					read.Normals[i] = normalMove.MultiplyVector(read.Normals[i]).normalized;
				}
			}
			if (read.Tangents != null)
			{
				for (int i = 0; i < read.Tangents.Length; i++)
				{
					Vector4 tangent = read.Tangents[i];
					Vector3 along = move.MultiplyVector(new Vector3(tangent.x, tangent.y, tangent.z)).normalized;
					read.Tangents[i] = new Vector4(along.x, along.y, along.z, tangent.w);
				}
			}
		}

		/// <summary>
		/// Makes a copy of a mesh with only the part on the floor's side of the curve, and a rim along the cut
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="toFloor">Where the mesh sits in the floor</param>
		/// <param name="side">Which side of the curve the floor keeps</param>
		/// <param name="turned">Whether the mesh is turned a quarter turn around the floor's middle before it's cut</param>
		/// <param name="rim">Whether a rim is laid along the cut</param>
		/// <returns>The cut mesh, or null when the mesh couldn't be read or nothing of it is kept</returns>
		private static Mesh CutMesh(Mesh mesh, Matrix4x4 toFloor, int side, bool turned, bool rim)
		{
			MeshReader.Read read = ReadMesh(mesh);
			if (read == null)
			{
				return(null);
			}
			if (turned)
			{
				Turn(read, toFloor.inverse * Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f)) * toFloor);
			}
			Vector3[] positions = read.Positions;
			Vector3[] normals = read.Normals ?? new Vector3[0];
			Vector4[] tangents = read.Tangents ?? new Vector4[0];
			Vector2[] uvs = read.Uvs ?? new Vector2[0];
			Color32[] colors = read.Colors ?? new Color32[0];
			Corner[] corners = new Corner[positions.Length];
			for (int i = 0; i < positions.Length; i++)
			{
				corners[i] = new Corner
				{
					Position = positions[i],
					Normal = ((normals.Length > 0) ? normals[i] : Vector3.up),
					Tangent = ((tangents.Length > 0) ? tangents[i] : Vector4.zero),
					Uv = ((uvs.Length > 0) ? uvs[i] : Vector2.zero),
					Color = ((colors.Length > 0) ? (Color)colors[i] : Color.white),
					InFloor = toFloor.MultiplyPoint3x4(positions[i])
				};
			}
			List<FloorCut.Edge[]> wedges = FloorCut.Wedges(side);
			List<Corner> kept = new List<Corner>();
			List<List<int>> triangles = new List<List<int>>();
			List<Corner> made = new List<Corner>();
			System.Func<Corner, Vector2> at = (Corner corner) => new Vector2(corner.InFloor.x, corner.InFloor.z);
			foreach (int[] indices in read.Parts)
			{
				List<int> subTriangles = new List<int>();
				for (int t = 0; t + 2 < indices.Length; t += 3)
				{
					List<Corner> triangle = new List<Corner> { corners[indices[t]], corners[indices[t + 1]], corners[indices[t + 2]] };
					foreach (FloorCut.Edge[] wedge in wedges)
					{
						List<Corner> piece = triangle;
						foreach (FloorCut.Edge edge in wedge)
						{
							piece = FloorCut.Clip(piece, edge, at, Between, (edge.Curve ? made : null));
							if (piece.Count < 3)
							{
								break;
							}
						}
						AddFan(piece, kept, subTriangles);
					}
				}
				triangles.Add(subTriangles);
			}
			if (rim && made.Count > 0 && triangles.Count > 0)
			{
				AddRim(mesh, corners, made, toFloor, side, kept, triangles[0]);
			}
			if (kept.Count == 0)
			{
				return(null);
			}
			return(Build(mesh.name + "_curved", kept, triangles, normals.Length > 0, tangents.Length > 0, uvs.Length > 0, colors.Length > 0));
		}

		/// <summary>
		/// Adds a convex polygon to a mesh as a fan of triangles from its first corner
		/// </summary>
		/// <param name="polygon">The polygon's corners, in the order of the triangle it was cut from</param>
		/// <param name="corners">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		private static void AddFan(List<Corner> polygon, List<Corner> corners, List<int> triangles)
		{
			if (polygon.Count < 3)
			{
				return;
			}
			int first = corners.Count;
			corners.AddRange(polygon);
			for (int i = 1; i + 1 < polygon.Count; i++)
			{
				triangles.Add(first);
				triangles.Add(first + i);
				triangles.Add(first + i + 1);
			}
		}

		/// <summary>
		/// Lays a rim along the curve from the lowest point of the mesh cut to the highest, facing away from the floor,
		/// in the wood of the mesh's top
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="corners">The mesh's own corners</param>
		/// <param name="made">The corners made where the mesh was cut along the curve</param>
		/// <param name="toFloor">Where the mesh sits in the floor</param>
		/// <param name="side">Which side of the curve the floor keeps</param>
		/// <param name="kept">The cut mesh's corners, added to</param>
		/// <param name="triangles">The cut mesh's first submesh's triangles, added to</param>
		private static void AddRim(Mesh mesh, Corner[] corners, List<Corner> made, Matrix4x4 toFloor, int side, List<Corner> kept, List<int> triangles)
		{
			float bottom = float.MaxValue;
			float top = float.MinValue;
			foreach (Corner corner in made)
			{
				bottom = Mathf.Min(bottom, corner.InFloor.y);
				top = Mathf.Max(top, corner.InFloor.y);
			}
			if (top - bottom < 0.001f)
			{
				return;
			}
			Rect wood = TopWood(corners);
			Matrix4x4 fromFloor = toFloor.inverse;
			// The wood is laid along the rim as it lies along the planks - the planks' length of the texture stretched over
			// the whole curve, so none of the rim reaches past the wood into the rest of the texture, and a plank's width
			// of the texture to the plank width of 0.5m
			List<Vector2> points = FloorCut.RimPoints(made.ConvertAll((Corner corner) => new Vector2(corner.InFloor.x, corner.InFloor.z)));
			float curve = 0f;
			for (int i = 0; i < FloorCut.Segments; i++)
			{
				curve += Vector2.Distance(points[i], points[i + 1]);
			}
			float uPerMeter = wood.width / curve;
			float vPerMeter = wood.height / 0.5f;
			float along = 0f;
			for (int i = 0; i < FloorCut.Segments; i++)
			{
				Vector2 from = points[i];
				Vector2 to = points[i + 1];
				Vector2 middle = (from + to) * 0.5f - FloorCut.Pole;
				Vector3 facing = new Vector3(middle.x, 0f, middle.y).normalized * side;
				float length = Vector2.Distance(from, to);
				Vector3 normal = fromFloor.MultiplyVector(facing).normalized;
				int first = kept.Count;
				kept.Add(RimCorner(fromFloor, new Vector3(from.x, bottom, from.y), normal, new Vector2(wood.xMin + along * uPerMeter, wood.yMin)));
				kept.Add(RimCorner(fromFloor, new Vector3(to.x, bottom, to.y), normal, new Vector2(wood.xMin + (along + length) * uPerMeter, wood.yMin)));
				kept.Add(RimCorner(fromFloor, new Vector3(to.x, top, to.y), normal, new Vector2(wood.xMin + (along + length) * uPerMeter, wood.yMin + (top - bottom) * vPerMeter)));
				kept.Add(RimCorner(fromFloor, new Vector3(from.x, top, from.y), normal, new Vector2(wood.xMin + along * uPerMeter, wood.yMin + (top - bottom) * vPerMeter)));
				along += length;
				// Front faces wind clockwise seen from the way they face, which is away from the pole on the convex floor
				if (side > 0)
				{
					triangles.AddRange(new[] { first, first + 3, first + 2, first, first + 2, first + 1 });
				}
				else
				{
					triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
				}
			}
		}

		/// <summary>
		/// A corner of the rim, in the mesh's own space
		/// </summary>
		/// <param name="fromFloor">Where the floor's space sits in the mesh's</param>
		/// <param name="inFloor">Where the corner is in the floor</param>
		/// <param name="normal">The way the rim faces, in the mesh's space</param>
		/// <param name="uv">Where it is in the texture</param>
		/// <returns>The corner</returns>
		private static Corner RimCorner(Matrix4x4 fromFloor, Vector3 inFloor, Vector3 normal, Vector2 uv)
		{
			return(new Corner { Position = fromFloor.MultiplyPoint3x4(inFloor), Normal = normal, Tangent = new Vector4(1f, 0f, 0f, 1f), Uv = uv, Color = Color.white, InFloor = inFloor });
		}

		/// <summary>
		/// Where in the texture the wood of a mesh's top is - the bounds of the texture coordinates of its corners facing
		/// up, which on the Dvergr floor are its planks'
		/// </summary>
		/// <param name="corners">The mesh's corners</param>
		/// <returns>The part of the texture</returns>
		private static Rect TopWood(Corner[] corners)
		{
			Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
			Vector2 max = new Vector2(float.MinValue, float.MinValue);
			foreach (Corner corner in corners)
			{
				if (corner.Normal.y > 0.9f)
				{
					min = Vector2.Min(min, corner.Uv);
					max = Vector2.Max(max, corner.Uv);
				}
			}
			if (min.x > max.x)
			{
				return(new Rect(0f, 0f, 1f, 1f));
			}
			return(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
		}

		/// <summary>
		/// A corner part of the way from one corner to another
		/// </summary>
		/// <param name="from">The first corner</param>
		/// <param name="to">The second corner</param>
		/// <param name="t">How far, from 0 to 1</param>
		/// <returns>The corner</returns>
		private static Corner Between(Corner from, Corner to, float t)
		{
			return(new Corner
			{
				Position = Vector3.Lerp(from.Position, to.Position, t),
				Normal = Vector3.Lerp(from.Normal, to.Normal, t).normalized,
				Tangent = Vector4.Lerp(from.Tangent, to.Tangent, t),
				Uv = Vector2.Lerp(from.Uv, to.Uv, t),
				Color = Color.Lerp(from.Color, to.Color, t),
				InFloor = Vector3.Lerp(from.InFloor, to.InFloor, t)
			});
		}

		/// <summary>
		/// Makes a mesh from corners and triangles, with the channels the mesh it was cut from had
		/// </summary>
		/// <param name="name">The mesh's name</param>
		/// <param name="corners">Its corners</param>
		/// <param name="triangles">Its triangles, by submesh</param>
		/// <param name="normals">Whether it has normals</param>
		/// <param name="tangents">Whether it has tangents</param>
		/// <param name="uvs">Whether it has texture coordinates</param>
		/// <param name="colors">Whether it has colors</param>
		/// <returns>The mesh</returns>
		private static Mesh Build(string name, List<Corner> corners, List<List<int>> triangles, bool normals, bool tangents, bool uvs, bool colors)
		{
			Mesh mesh = new Mesh();
			mesh.name = name;
			if (corners.Count > 65535)
			{
				mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
			}
			mesh.SetVertices(corners.ConvertAll((Corner corner) => corner.Position));
			if (normals)
			{
				mesh.SetNormals(corners.ConvertAll((Corner corner) => corner.Normal));
			}
			if (uvs)
			{
				mesh.SetUVs(0, corners.ConvertAll((Corner corner) => corner.Uv));
			}
			if (colors)
			{
				mesh.SetColors(corners.ConvertAll((Corner corner) => corner.Color));
			}
			mesh.subMeshCount = triangles.Count;
			for (int sub = 0; sub < triangles.Count; sub++)
			{
				mesh.SetTriangles(triangles[sub], sub);
			}
			if (tangents)
			{
				mesh.RecalculateTangents();
			}
			mesh.RecalculateBounds();
			return(mesh);
		}

		/// <summary>
		/// Turns off a floor's colliders and adds one of the floor's shape, as thick as its box collider
		/// </summary>
		/// <param name="gameObject">The floor</param>
		/// <param name="side">Which side of the curve the floor keeps</param>
		/// <param name="changes">Gets the colliders turned off and the one added, or null</param>
		private static void SwapColliders(GameObject gameObject, int side, CurvedWall.Changes changes)
		{
			Transform root = gameObject.transform;
			float bottom = float.MaxValue;
			float top = float.MinValue;
			int layer = gameObject.layer;
			foreach (Collider collider in gameObject.GetComponentsInChildren<Collider>(true))
			{
				if (collider.isTrigger || !collider.enabled || collider.gameObject.name == ColliderName)
				{
					continue;
				}
				if (collider is BoxCollider box)
				{
					Matrix4x4 toFloor = root.worldToLocalMatrix * box.transform.localToWorldMatrix;
					for (int corner = 0; corner < 8; corner++)
					{
						Vector3 offset = Vector3.Scale(box.size * 0.5f, new Vector3(((corner & 1) != 0) ? 1f : -1f, ((corner & 2) != 0) ? 1f : -1f, ((corner & 4) != 0) ? 1f : -1f));
						float y = toFloor.MultiplyPoint3x4(box.center + offset).y;
						bottom = Mathf.Min(bottom, y);
						top = Mathf.Max(top, y);
					}
					layer = box.gameObject.layer;
				}
				collider.enabled = false;
				changes?.Disabled.Add(collider);
			}
			if (bottom > top)
			{
				return;
			}
			GameObject shape = new GameObject(ColliderName);
			shape.layer = layer;
			shape.transform.SetParent(root, false);
			// The game sets a piece being placed onto what it's placed on from the closest points of its colliders, which
			// it finds only on convex ones
			foreach (Mesh mesh in ColliderMeshes(side, bottom, top))
			{
				MeshCollider meshCollider = shape.AddComponent<MeshCollider>();
				meshCollider.convex = true;
				meshCollider.sharedMesh = mesh;
			}
			changes?.Added.Add(shape);
		}

		/// <summary>
		/// The meshes of a floor's colliders - each convex piece of what it covers (see FloorCut.Cover) as a slab from a
		/// bottom to a top
		/// </summary>
		/// <param name="side">Which side of the curve the floor keeps</param>
		/// <param name="bottom">The slabs' bottom, in the floor's space</param>
		/// <param name="top">The slabs' top</param>
		/// <returns>The meshes</returns>
		private static List<Mesh> ColliderMeshes(int side, float bottom, float top)
		{
			string key = side + "|" + Mathf.RoundToInt(bottom * 10000f) + "|" + Mathf.RoundToInt(top * 10000f);
			if (colliderMeshes.TryGetValue(key, out List<Mesh> meshes) && meshes.TrueForAll((Mesh mesh) => mesh != null))
			{
				return(meshes);
			}
			meshes = new List<Mesh>();
			foreach (List<Vector2> piece in FloorCut.Cover(side))
			{
				meshes.Add(Slab(piece, bottom, top));
			}
			colliderMeshes[key] = meshes;
			return(meshes);
		}

		/// <summary>
		/// Makes a slab from an outline
		/// </summary>
		/// <param name="outline">The outline, convex and going counterclockwise seen from above</param>
		/// <param name="bottom">The slab's bottom</param>
		/// <param name="top">The slab's top</param>
		/// <returns>The slab's mesh</returns>
		private static Mesh Slab(List<Vector2> outline, float bottom, float top)
		{
			int count = outline.Count;
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			foreach (Vector2 point in outline)
			{
				vertices.Add(new Vector3(point.x, top, point.y));
			}
			foreach (Vector2 point in outline)
			{
				vertices.Add(new Vector3(point.x, bottom, point.y));
			}
			// The outline goes counterclockwise seen from above, and front faces wind clockwise seen from the way they face
			for (int i = 1; i + 1 < count; i++)
			{
				triangles.AddRange(new[] { 0, i + 1, i });
				triangles.AddRange(new[] { count, count + i, count + i + 1 });
			}
			for (int i = 0; i < count; i++)
			{
				int next = (i + 1) % count;
				triangles.AddRange(new[] { i, next, count + next, i, count + next, count + i });
			}
			Mesh mesh = new Mesh();
			mesh.name = "curved floor collider";
			mesh.SetVertices(vertices);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return(mesh);
		}
	}
}
