using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieApocalypse
{
	/// <summary>
	/// The wall along the safe circle's edge - the force field that shields Haldor's and Hildir's camps, shimmering
	/// </summary>
	/// <remarks>
	/// The force field is a band following the ground around the circle from a little below the ground, so slopes
	/// leave no gaps, with faces on both sides so it shimmers from inside and out. Over water it stands on the water. It
	/// takes the ground's height from the world generator, as a client has it for every zone loaded or not, so it
	/// doesn't follow what players have dug or raised. Haldor's camp is loaded once to borrow its force field's
	/// material and held loaded, so the material's textures stay loaded. The glowing line on the ground along its foot
	/// is GlowLine, and the motes rising from it are WallMotes
	/// </remarks>
	internal static class SafeCircleWall
	{
		/// <summary>
		/// How high the force field stands above the ground, and how far below the ground the wall starts
		/// </summary>
		private const float Height = 12f;
		private const float Sink = 3f;

		/// <summary>
		/// About how long each piece of the wall is, and the fewest and most pieces
		/// </summary>
		private const float SegmentLength = 5f;
		private const int MinSegments = 64;
		private const int MaxSegments = 4000;

		/// <summary>
		/// How many meters along the wall the force field's texture spans before it repeats
		/// </summary>
		private const float TileLength = 40f;

		/// <summary>
		/// The camps whose force field the wall borrows, tried in turn, and the force field's object in them
		/// </summary>
		private static readonly string[] Sources = new[] { "Vendor_BlackForest", "Hildir_camp" };
		private const string FieldName = "ForceField";

		private static Material material;

		/// <summary>
		/// The meshes of the wall last built
		/// </summary>
		private static readonly List<Mesh> meshes = new List<Mesh>();

		/// <summary>
		/// Whether the force field couldn't be found, so it's looked for only once
		/// </summary>
		private static bool missing;

		/// <summary>
		/// Builds the force field around a circle, when the force field can be found
		/// </summary>
		/// <param name="parent">What the wall goes under</param>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		public static void Build(Transform parent, Vector3 center, float radius)
		{
			DestroyMeshes();
			Vector3 origin = new Vector3(center.x, 0f, center.z);
			Material field = FindMaterial();
			if (field != null)
			{
				AddPart(parent, "Wall", field, BuildWall(center, radius), origin);
			}
		}

		/// <summary>
		/// Puts one of the wall's parts under its parent with its material
		/// </summary>
		/// <param name="parent">What the part goes under</param>
		/// <param name="name">The part's name</param>
		/// <param name="partMaterial">Its material</param>
		/// <param name="mesh">Its mesh, relative to the origin</param>
		/// <param name="origin">The circle's center at height 0</param>
		private static void AddPart(Transform parent, string name, Material partMaterial, Mesh mesh, Vector3 origin)
		{
			meshes.Add(mesh);
			GameObject part = new GameObject(name);
			part.transform.SetParent(parent, false);
			part.transform.position = origin;
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = partMaterial;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
		}

		/// <summary>
		/// Destroys the wall's meshes, which outlast the wall when the wall goes with the world
		/// </summary>
		public static void DestroyMeshes()
		{
			foreach (Mesh mesh in meshes)
			{
				if (mesh != null)
				{
					Object.Destroy(mesh);
				}
			}
			meshes.Clear();
		}

		/// <summary>
		/// Builds the force field's band around the circle from Sink below the ground to Height above it, its points
		/// relative to the circle's center at height 0, with an outer and an inner face
		/// </summary>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <returns>The mesh</returns>
		private static Mesh BuildWall(Vector3 center, float radius)
		{
			int segments = CircleMath.Segments(radius, SegmentLength, MinSegments, MaxSegments);
			int columns = segments + 1;
			float pieceLength = 2f * Mathf.PI * radius / segments;
			Vector3[] vertices = new Vector3[columns * 4];
			Vector3[] normals = new Vector3[vertices.Length];
			Vector2[] uvs = new Vector2[vertices.Length];
			Vector3 origin = new Vector3(center.x, 0f, center.z);
			for (int i = 0; i < columns; i++)
			{
				Vector3 edge = CircleMath.EdgePoint(origin, radius, i, segments);
				float ground = GroundHeight(edge.x, edge.z, center.y);
				Vector3 bottom = new Vector3(edge.x - origin.x, ground - Sink, edge.z - origin.z);
				Vector3 top = new Vector3(bottom.x, ground + Height, bottom.z);
				Vector3 outward = new Vector3(bottom.x, 0f, bottom.z).normalized;
				float u = i * pieceLength / TileLength;
				// The outer face's two points, then the inner face's
				for (int face = 0; face < 2; face++)
				{
					int at = i * 4 + face * 2;
					vertices[at] = bottom;
					vertices[at + 1] = top;
					normals[at] = ((face == 0) ? outward : -outward);
					normals[at + 1] = normals[at];
					uvs[at] = new Vector2(u, 0f);
					uvs[at + 1] = new Vector2(u, 1f);
				}
			}
			int[] triangles = new int[segments * 12];
			int t = 0;
			for (int i = 0; i < segments; i++)
			{
				int at = i * 4;
				int next = at + 4;
				// Seen from outside, the points run right to left, so these wind clockwise facing out
				triangles[t++] = at;
				triangles[t++] = next;
				triangles[t++] = at + 1;
				triangles[t++] = at + 1;
				triangles[t++] = next;
				triangles[t++] = next + 1;
				// And these the other way, facing in
				triangles[t++] = at + 2;
				triangles[t++] = at + 3;
				triangles[t++] = next + 2;
				triangles[t++] = at + 3;
				triangles[t++] = next + 3;
				triangles[t++] = next + 2;
			}
			Mesh mesh = new Mesh();
			mesh.name = "ZombieApocalypse_SafeCircleWall";
			mesh.vertices = vertices;
			mesh.normals = normals;
			mesh.uv = uvs;
			mesh.triangles = triangles;
			mesh.RecalculateBounds();
			return(mesh);
		}

		/// <summary>
		/// The height the wall stands on at a point - the generated ground, or the water over it
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <param name="fallback">The height to use when there's no world generator</param>
		/// <returns>The height</returns>
		internal static float GroundHeight(float x, float z, float fallback)
		{
			if (WorldGenerator.instance == null)
			{
				return(fallback);
			}
			return(Mathf.Max(WorldGenerator.instance.GetHeight(x, z), WaterLevel()));
		}

		/// <summary>
		/// The height of the terrain at a point as it is now, with what players have dug or raised, or of the water over
		/// it - once the terrain there is loaded
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <param name="height">The height</param>
		/// <returns>True when the terrain there is loaded</returns>
		internal static bool TerrainHeight(float x, float z, out float height)
		{
			height = 0f;
			if (ZoneSystem.instance == null || !ZoneSystem.instance.GetGroundHeight(new Vector3(x, 0f, z), out float ground))
			{
				return(false);
			}
			height = Mathf.Max(ground, WaterLevel());
			return(true);
		}

		/// <summary>
		/// The height of the sea, which the rivers' water is at too
		/// </summary>
		/// <returns>The height</returns>
		private static float WaterLevel()
		{
			return(((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f));
		}

		/// <summary>
		/// Finds the force field's material in the first camp that has it, loading the camp and holding it loaded
		/// </summary>
		/// <returns>The material, or null when no camp has it</returns>
		private static Material FindMaterial()
		{
			if (material != null || missing || ZoneSystem.instance == null)
			{
				return(material);
			}
			foreach (string source in Sources)
			{
				ZoneSystem.ZoneLocation location = ZoneSystem.instance.m_locations.Find((ZoneSystem.ZoneLocation candidate) => candidate.m_prefabName == source || candidate.m_name == source);
				if (location == null)
				{
					continue;
				}
				location.m_prefab.Load();
				GameObject asset = location.m_prefab.Asset;
				Transform field = ((asset != null) ? Utils.FindChild(asset.transform, FieldName) : null);
				MeshRenderer renderer = ((field != null) ? field.GetComponent<MeshRenderer>() : null);
				if (renderer != null && renderer.sharedMaterial != null)
				{
					material = renderer.sharedMaterial;
					return(material);
				}
				if (asset != null)
				{
					location.m_prefab.Release();
				}
			}
			missing = true;
			Plugin.Log.LogWarning("Couldn't find the traders' force field, so the safe circle has no shimmering wall");
			return(null);
		}
	}
}
