using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Draws the flat metal between raised rims in a darker shade than the rims, on the game's meshes that draw both as
	/// one part - the spiral staircases' band, the Dvergr furniture and chests and the hexagonal gate's frame
	/// </summary>
	internal static class InnerMetal
	{
		/// <summary>
		/// How bright the metal between the rims is next to them
		/// </summary>
		private const float Shade = 0.6f;

		/// <summary>
		/// How far apart two corners can be and still be the same one, and how far a face has to rise above the flat beside
		/// it to be a rim, in meters
		/// </summary>
		private const float SameCorner = 0.0001f;
		private const float RimRise = 0.0015f;

		/// <summary>
		/// The cosine of the widest angle between two faces of one flat, and how much of a flat's edge has to have a rim
		/// beside it
		/// </summary>
		private const float FlatCosine = 0.99f;
		private const float RimmedShare = 0.6f;

		/// <summary>
		/// The colors of a metal that are darkened - its own, and its patina's
		/// </summary>
		private static readonly string[] shadedColors = { "_Color", "_MossColor" };

		/// <summary>
		/// The copies of the game's meshes with the metal between the rims as a part added at the end, by the mesh, its
		/// metal's part and its place in the piece, shared by every piece that draws it, and those that couldn't be read
		/// </summary>
		private static readonly Dictionary<string, Mesh> splitMeshes = new Dictionary<string, Mesh>();
		private static readonly HashSet<string> unreadable = new HashSet<string>();

		/// <summary>
		/// An edge of a triangle - the triangle, and which of its corners the edge starts at
		/// </summary>
		private struct Side
		{
			public int Triangle;
			public int Start;
		}

		/// <summary>
		/// Copies a metal in the darker shade it has between the rims
		/// </summary>
		/// <param name="metal">The rims' metal</param>
		/// <returns>The copy</returns>
		public static Material Darker(Material metal)
		{
			Material inner = new Material(metal);
			inner.name = metal.name + "_inner";
			foreach (string name in shadedColors)
			{
				if (metal.HasProperty(name))
				{
					Color color = metal.GetColor(name);
					inner.SetColor(name, new Color(color.r * Shade, color.g * Shade, color.b * Shade, color.a));
				}
			}
			return(inner);
		}

		/// <summary>
		/// Swaps a metal in a piece's renderers for another, darker between the rims - its inactive parts included
		/// </summary>
		/// <remarks>
		/// A mesh with nothing between rims gets an empty part for it, so a look's less detailed meshes have the same parts
		/// as its most detailed one, which a spiral staircase base draws in place of them (see SpiralBase)
		/// </remarks>
		/// <param name="piece">The piece</param>
		/// <param name="replaces">The game's metal</param>
		/// <param name="rims">The metal the rims take</param>
		/// <param name="inner">The metal between them</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void Recolor(GameObject piece, Material replaces, Material rims, Material inner, List<DvergrSkin.Swapped> before)
		{
			Recolor(piece, replaces, null, null, rims, inner, before);
		}

		/// <summary>
		/// Swaps a material that draws both planks and metal in a piece's renderers for a wood on its planks and another
		/// metal on the rest, darker between the rims - its inactive parts included
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="replaces">The game's material</param>
		/// <param name="wood">The material the planks take, which a mesh that can't be read takes all over, or null when it
		/// draws only metal</param>
		/// <param name="planks">Where the planks lie in its texture, as texture coordinates, or null when it draws only
		/// metal</param>
		/// <param name="rims">The metal the rims take</param>
		/// <param name="inner">The metal between them</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void Recolor(GameObject piece, Material replaces, Material wood, Rect? planks, Material rims, Material inner, List<DvergrSkin.Swapped> before)
		{
			foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				int part = System.Array.IndexOf(materials, replaces);
				if (part < 0)
				{
					continue;
				}
				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				Mesh mesh = ((filter != null) ? filter.sharedMesh : null);
				Mesh split = ((mesh != null && mesh.subMeshCount == materials.Length) ? Split(mesh, part, planks, PlaceIn(piece.transform, renderer.transform)) : null);
				List<Material> changed = new List<Material>(materials);
				changed[part] = ((wood != null) ? wood : rims);
				DvergrSkin.Swapped entry = new DvergrSkin.Swapped { Renderer = renderer, Materials = materials };
				if (split != null)
				{
					if (planks != null)
					{
						changed.Add(rims);
					}
					changed.Add(inner);
					entry.Filter = filter;
					entry.Mesh = mesh;
					filter.sharedMesh = split;
				}
				renderer.sharedMaterials = changed.ToArray();
				before?.Add(entry);
			}
		}

		/// <summary>
		/// Works out where a part sits in a piece from its place under each parent, which is the same for every such piece
		/// - worked out from their places in the world, it would differ a little from one to the next
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <param name="part">The part</param>
		/// <returns>Moves points from the part's space into the piece's</returns>
		private static Matrix4x4 PlaceIn(Transform piece, Transform part)
		{
			Matrix4x4 place = Matrix4x4.identity;
			for (Transform at = part; at != null && at != piece; at = at.parent)
			{
				place = Matrix4x4.TRS(at.localPosition, at.localRotation, at.localScale) * place;
			}
			return(place);
		}

		/// <summary>
		/// Gets the copy of a mesh with the metal between the rims as a part added at the end, making it the first time. A
		/// part that's planks as well keeps those alone, and its rims are a part added before that one
		/// </summary>
		/// <param name="mesh">The mesh</param>
		/// <param name="part">Which of its parts is the metal</param>
		/// <param name="planks">Where the part's planks lie in its texture, as texture coordinates, or null when it has
		/// none</param>
		/// <param name="toPiece">Where it sits in the piece's space</param>
		/// <returns>The copy, or null when the mesh couldn't be read</returns>
		private static Mesh Split(Mesh mesh, int part, Rect? planks, Matrix4x4 toPiece)
		{
			string key = mesh.GetInstanceID() + "|" + part + "|" + (planks != null) + "|" + CurvedFloor.MatrixKey(toPiece);
			if (splitMeshes.TryGetValue(key, out Mesh split) && split != null)
			{
				return(split);
			}
			if (unreadable.Contains(key))
			{
				return(null);
			}
			MeshReader.Read read = CurvedFloor.ReadMesh(mesh);
			if (read == null || (planks != null && (read.Uvs == null || read.Uvs.Length != read.Positions.Length)))
			{
				unreadable.Add(key);
				return(null);
			}
			List<int[]> parts = new List<int[]>(read.Parts);
			int[] metal = read.Parts[part];
			if (planks != null)
			{
				bool[] wood = OnPlanks(read.Uvs, metal, planks.Value);
				parts[part] = Pick(metal, wood, true);
				metal = Pick(metal, wood, false);
			}
			Vector3[] placed = System.Array.ConvertAll(read.Positions, (Vector3 position) => toPiece.MultiplyPoint3x4(position));
			bool[] between = BetweenRims(placed, metal, toPiece.determinant < 0f);
			int[] rims = Pick(metal, between, false);
			if (planks != null)
			{
				parts.Add(rims);
			}
			else
			{
				parts[part] = rims;
			}
			parts.Add(Pick(metal, between, true));
			split = new Mesh();
			split.name = mesh.name + "_rims";
			split.indexFormat = mesh.indexFormat;
			split.vertices = read.Positions;
			split.normals = read.Normals;
			split.tangents = read.Tangents;
			split.uv = read.Uvs;
			split.colors32 = read.Colors;
			split.subMeshCount = parts.Count;
			for (int sub = 0; sub < parts.Count; sub++)
			{
				split.SetTriangles(parts[sub], sub);
			}
			split.bounds = mesh.bounds;
			splitMeshes[key] = split;
			return(split);
		}

		/// <summary>
		/// Finds the triangles drawn in a texture's planks - those whose middle lies in them
		/// </summary>
		/// <param name="uvs">Where the mesh's corners lie in the texture</param>
		/// <param name="triangles">The triangles, three corners each</param>
		/// <param name="planks">Where the planks lie in it, as texture coordinates</param>
		/// <returns>Whether each triangle is planks</returns>
		internal static bool[] OnPlanks(Vector2[] uvs, int[] triangles, Rect planks)
		{
			bool[] wood = new bool[triangles.Length / 3];
			for (int i = 0; i < wood.Length; i++)
			{
				wood[i] = planks.Contains((uvs[triangles[i * 3]] + uvs[triangles[i * 3 + 1]] + uvs[triangles[i * 3 + 2]]) / 3f);
			}
			return(wood);
		}

		/// <summary>
		/// Picks the triangles that were found or the rest
		/// </summary>
		/// <param name="triangles">The triangles, three corners each</param>
		/// <param name="found">Whether each was found</param>
		/// <param name="wanted">True for those found, false for the rest</param>
		/// <returns>Those picked, three corners each</returns>
		internal static int[] Pick(int[] triangles, bool[] found, bool wanted)
		{
			List<int> picked = new List<int>();
			for (int i = 0; i < found.Length; i++)
			{
				if (found[i] == wanted)
				{
					picked.AddRange(new[] { triangles[i * 3], triangles[i * 3 + 1], triangles[i * 3 + 2] });
				}
			}
			return(picked.ToArray());
		}

		/// <summary>
		/// Finds the triangles between rims - those of a flat with faces that rise above it along most of its edge
		/// </summary>
		/// <param name="positions">The mesh's corners, in meters</param>
		/// <param name="triangles">The metal's triangles, three corners each</param>
		/// <param name="mirrored">Whether the corners are mirrored, so the triangles show from their other side</param>
		/// <returns>Whether each triangle is between rims</returns>
		internal static bool[] BetweenRims(Vector3[] positions, int[] triangles, bool mirrored)
		{
			int count = triangles.Length / 3;
			int[] corners = JoinCorners(positions, triangles);
			Vector3[] normals = new Vector3[count];
			int[] flats = new int[count];
			Dictionary<Vector2Int, List<Side>> edges = new Dictionary<Vector2Int, List<Side>>();
			for (int i = 0; i < count; i++)
			{
				flats[i] = i;
				Vector3 a = positions[triangles[i * 3]];
				Vector3 normal = Vector3.Cross(positions[triangles[i * 3 + 1]] - a, positions[triangles[i * 3 + 2]] - a);
				float size = normal.magnitude;
				if (size <= 0.000000001f)
				{
					continue;
				}
				normals[i] = normal / (mirrored ? -size : size);
				for (int start = 0; start < 3; start++)
				{
					int from = corners[i * 3 + start];
					int to = corners[i * 3 + (start + 1) % 3];
					Vector2Int edge = new Vector2Int(Mathf.Min(from, to), Mathf.Max(from, to));
					if (!edges.TryGetValue(edge, out List<Side> sides))
					{
						sides = new List<Side>();
						edges[edge] = sides;
					}
					sides.Add(new Side { Triangle = i, Start = start });
				}
			}
			foreach (List<Side> sides in edges.Values)
			{
				for (int i = 1; i < sides.Count; i++)
				{
					for (int j = 0; j < i; j++)
					{
						if (Vector3.Dot(normals[sides[i].Triangle], normals[sides[j].Triangle]) > FlatCosine)
						{
							flats[FlatOf(flats, sides[i].Triangle)] = FlatOf(flats, sides[j].Triangle);
						}
					}
				}
			}
			float[] around = new float[count];
			float[] rimmed = new float[count];
			foreach (List<Side> sides in edges.Values)
			{
				foreach (Side side in sides)
				{
					int flat = FlatOf(flats, side.Triangle);
					Vector3 from = positions[triangles[side.Triangle * 3 + side.Start]];
					bool inside = false;
					bool rises = false;
					foreach (Side other in sides)
					{
						if (other.Triangle == side.Triangle)
						{
							continue;
						}
						if (FlatOf(flats, other.Triangle) == flat)
						{
							inside = true;
							break;
						}
						Vector3 far = positions[triangles[other.Triangle * 3 + (other.Start + 2) % 3]];
						if (Vector3.Dot(far - from, normals[side.Triangle]) > RimRise)
						{
							rises = true;
						}
					}
					if (inside)
					{
						continue;
					}
					float length = Vector3.Distance(from, positions[triangles[side.Triangle * 3 + (side.Start + 1) % 3]]);
					around[flat] += length;
					rimmed[flat] += (rises ? length : 0f);
				}
			}
			bool[] between = new bool[count];
			for (int i = 0; i < count; i++)
			{
				int flat = FlatOf(flats, i);
				between[i] = (around[flat] > 0f && rimmed[flat] > around[flat] * RimmedShare);
			}
			return(between);
		}

		/// <summary>
		/// Numbers each triangle's corners by where they are, so faces that meet share corners even where the mesh has
		/// a corner for each
		/// </summary>
		/// <param name="positions">The mesh's corners</param>
		/// <param name="triangles">The triangles, three corners each</param>
		/// <returns>The number of each triangle's corners</returns>
		private static int[] JoinCorners(Vector3[] positions, int[] triangles)
		{
			Dictionary<Vector3Int, int> numbers = new Dictionary<Vector3Int, int>();
			int[] corners = new int[triangles.Length];
			for (int i = 0; i < triangles.Length; i++)
			{
				Vector3 position = positions[triangles[i]] / SameCorner;
				Vector3Int place = new Vector3Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.y), Mathf.RoundToInt(position.z));
				if (!numbers.TryGetValue(place, out int number))
				{
					number = numbers.Count;
					numbers[place] = number;
				}
				corners[i] = number;
			}
			return(corners);
		}

		/// <summary>
		/// Finds the flat a triangle is in
		/// </summary>
		/// <param name="flats">For each triangle, another in its flat, or itself when it stands for the flat</param>
		/// <param name="triangle">The triangle</param>
		/// <returns>The triangle that stands for the flat</returns>
		private static int FlatOf(int[] flats, int triangle)
		{
			while (flats[triangle] != triangle)
			{
				flats[triangle] = flats[flats[triangle]];
				triangle = flats[triangle];
			}
			return(triangle);
		}
	}
}
