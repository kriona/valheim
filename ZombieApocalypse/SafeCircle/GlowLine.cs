using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieApocalypse
{
	/// <summary>
	/// The soft glowing line lying on the ground along the safe circle's edge, following the terrain closely
	/// </summary>
	/// <remarks>
	/// The line is a row of points around the circle every SegmentLength for each of GlowOffsets, a meter apart like
	/// the terrain's own points, so it bends with the ground down a riverbank rather than cutting through it. It's
	/// built on the ground as the world generator has it, which a client has for every zone loaded or not, and the
	/// stretch within RefreshRange of the local player is laid again on the terrain as it is now every RefreshInterval,
	/// so it follows what's loaded and what players have dug or raised
	/// </remarks>
	internal class GlowLine : MonoBehaviour
	{
		/// <summary>
		/// How long each piece of the line is, and the fewest and most pieces - the most keeps the mesh's points within
		/// what one mesh can hold
		/// </summary>
		private const float SegmentLength = 1f;
		private const int MinSegments = 64;
		private const int MaxSegments = 12000;

		/// <summary>
		/// How high above the ground the line lies so the ground doesn't hide it, and how bright it is along the edge,
		/// where 1 adds full white
		/// </summary>
		private const float Lift = 0.15f;
		private const float Strength = 1f;

		/// <summary>
		/// The line's rows across the edge - how far each is from the edge in meters, outward positive, and how bright
		/// it is there as a share of Strength - a thin bright core blurring out to nothing
		/// </summary>
		private static readonly float[] GlowOffsets = new[] { -0.3f, -0.1f, 0f, 0.1f, 0.3f };
		private static readonly float[] GlowShares = new[] { 0f, 0.35f, 1f, 0.35f, 0f };

		/// <summary>
		/// How much of the line to each side of the point nearest the local player is laid on the terrain, in meters,
		/// and how many seconds apart
		/// </summary>
		private const float RefreshRange = 80f;
		private const float RefreshInterval = 1f;

		/// <summary>
		/// How far a point has to move before the mesh is updated, in meters
		/// </summary>
		private const float MoveThreshold = 0.02f;

		private Mesh mesh;
		private Vector3[] vertices;
		private Vector3 center;
		private Vector3 origin;
		private float radius;
		private int segments;
		private float nextRefresh;

		/// <summary>
		/// Makes the line around a circle
		/// </summary>
		/// <param name="parent">What the line goes under</param>
		/// <param name="center">The circle's center</param>
		/// <param name="radius">The circle's radius</param>
		/// <returns>The line, or null when its material can't be made</returns>
		public static GlowLine Create(Transform parent, Vector3 center, float radius)
		{
			Material material = CircleGlow.Strip();
			if (material == null)
			{
				return(null);
			}
			GameObject go = new GameObject("Glow");
			go.transform.SetParent(parent, false);
			Vector3 origin = new Vector3(center.x, 0f, center.z);
			go.transform.position = origin;
			GlowLine line = go.AddComponent<GlowLine>();
			line.center = center;
			line.origin = origin;
			line.radius = radius;
			line.segments = CircleMath.Segments(radius, SegmentLength, MinSegments, MaxSegments);
			line.mesh = line.BuildMesh();
			go.AddComponent<MeshFilter>().sharedMesh = line.mesh;
			MeshRenderer renderer = go.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			return(line);
		}

		/// <summary>
		/// Builds the line's mesh on the generated ground, its points relative to the circle's center at height 0
		/// </summary>
		/// <returns>The mesh</returns>
		private Mesh BuildMesh()
		{
			int columns = segments + 1;
			int rows = GlowOffsets.Length;
			vertices = new Vector3[columns * rows];
			Vector3[] normals = new Vector3[vertices.Length];
			Vector2[] uvs = new Vector2[vertices.Length];
			Color[] colors = new Color[vertices.Length];
			for (int i = 0; i < columns; i++)
			{
				for (int row = 0; row < rows; row++)
				{
					int at = i * rows + row;
					Vector3 point = CircleMath.EdgePoint(origin, radius + GlowOffsets[row], i, segments);
					float ground = SafeCircleWall.GroundHeight(point.x, point.z, center.y);
					vertices[at] = new Vector3(point.x - origin.x, ground + Lift, point.z - origin.z);
					normals[at] = Vector3.up;
					uvs[at] = new Vector2(0.5f, 0.5f);
					colors[at] = new Color(1f, 1f, 1f, Strength * GlowShares[row]);
				}
			}
			// The shader draws both sides of a face, so each quad needs only one
			int[] triangles = new int[segments * (rows - 1) * 6];
			int t = 0;
			for (int i = 0; i < segments; i++)
			{
				for (int row = 0; row < rows - 1; row++)
				{
					int at = i * rows + row;
					int next = at + rows;
					triangles[t++] = at;
					triangles[t++] = at + 1;
					triangles[t++] = next;
					triangles[t++] = at + 1;
					triangles[t++] = next + 1;
					triangles[t++] = next;
				}
			}
			Mesh built = new Mesh();
			built.name = "ZombieApocalypse_SafeCircleGlow";
			built.vertices = vertices;
			built.normals = normals;
			built.uv = uvs;
			built.colors = colors;
			built.triangles = triangles;
			built.RecalculateBounds();
			return(built);
		}

		/// <summary>
		/// Lays the stretch of the line near the local player on the terrain every RefreshInterval, while they're near
		/// the edge and not in a dungeon
		/// </summary>
		private void Update()
		{
			if (Time.time < nextRefresh)
			{
				return;
			}
			nextRefresh = Time.time + RefreshInterval;
			Player player = Player.m_localPlayer;
			if (player == null || player.InInterior() || CircleMath.DistanceToEdge(center, radius, player.transform.position) > RefreshRange)
			{
				return;
			}
			int nearest = CircleMath.PlaceAt(CircleMath.AngleOf(center, player.transform.position), segments);
			int span = Mathf.Min(Mathf.CeilToInt(RefreshRange / SegmentLength), segments / 2);
			bool moved = false;
			for (int step = -span; step <= span; step++)
			{
				int column = CircleMath.Wrap(nearest + step, segments);
				moved |= LayColumn(column);
				// The last column closes the loop on top of the first
				if (column == 0)
				{
					moved |= LayColumn(segments);
				}
			}
			if (moved)
			{
				mesh.vertices = vertices;
				mesh.RecalculateBounds();
			}
		}

		/// <summary>
		/// Lays one column of the line's points on the terrain where it's loaded
		/// </summary>
		/// <param name="column">The column</param>
		/// <returns>True when any of its points moved</returns>
		private bool LayColumn(int column)
		{
			bool moved = false;
			int rows = GlowOffsets.Length;
			for (int row = 0; row < rows; row++)
			{
				int at = column * rows + row;
				Vector3 point = vertices[at];
				if (!SafeCircleWall.TerrainHeight(point.x + origin.x, point.z + origin.z, out float ground))
				{
					continue;
				}
				float height = ground + Lift;
				if (Mathf.Abs(height - point.y) > MoveThreshold)
				{
					vertices[at].y = height;
					moved = true;
				}
			}
			return(moved);
		}

		/// <summary>
		/// Destroys the line's mesh along with it
		/// </summary>
		private void OnDestroy()
		{
			if (mesh != null)
			{
				Destroy(mesh);
			}
		}
	}
}
