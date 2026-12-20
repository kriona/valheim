using System.Collections.Generic;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// The meshes a water piece is made of - the surface it shows on top, the sides it shows where no water is beside it,
	/// the sides and bottom its placement ghost shows, and the shapes of its water volumes' colliders
	/// </summary>
	/// <remarks>
	/// Unity draws a triangle's front where its corners run clockwise as seen, so a polygon running counterclockwise
	/// seen from above is laid in reverse for a face looking up
	/// </remarks>
	internal static class WaterMeshes
	{
		/// <summary>
		/// The water's top, at y 0 - each convex piece of the shape laid as a fan of triangles looking up
		/// </summary>
		/// <param name="shape">The piece's shape</param>
		/// <returns>The mesh</returns>
		public static Mesh Surface(WaterShape shape)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			foreach (List<Vector2> part in WaterShapes.ConvexParts(shape, WaterShapes.ArcSegments))
			{
				AddCap(vertices, triangles, part, 0f, true);
			}
			Mesh mesh = Build("BuildWater surface " + shape, vertices, triangles);
			List<Vector2> uvs = new List<Vector2>();
			foreach (Vector3 vertex in vertices)
			{
				uvs.Add(new Vector2(vertex.x, vertex.z));
			}
			mesh.SetUVs(0, uvs);
			mesh.RecalculateTangents();
			return(mesh);
		}

		/// <summary>
		/// The water's top over only the cells of a piece that are kept, at y 0 - each cell's part of the shape laid as a
		/// fan of triangles looking up
		/// </summary>
		/// <param name="grid">The piece's grid</param>
		/// <param name="kept">Whether each cell is kept</param>
		/// <returns>The mesh</returns>
		public static Mesh Surface(WaterGrid grid, bool[] kept)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			for (int i = 0; i < grid.Count; i++)
			{
				if (!kept[i])
				{
					continue;
				}
				foreach (List<Vector2> part in grid.Parts[i])
				{
					AddCap(vertices, triangles, part, 0f, true);
				}
			}
			Mesh mesh = Build("BuildWater kept surface", vertices, triangles);
			List<Vector2> uvs = new List<Vector2>();
			foreach (Vector3 vertex in vertices)
			{
				uvs.Add(new Vector2(vertex.x, vertex.z));
			}
			mesh.SetUVs(0, uvs);
			mesh.RecalculateTangents();
			return(mesh);
		}

		/// <summary>
		/// The piece's sides and bottom, which show it whole while it's being placed, with its surface on top
		/// </summary>
		/// <param name="shape">The piece's shape</param>
		/// <returns>The mesh</returns>
		public static Mesh Body(WaterShape shape)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddSides(vertices, triangles, WaterShapes.Outline(shape), 0f, WaterShapes.Height);
			foreach (List<Vector2> part in WaterShapes.ConvexParts(shape, WaterShapes.ArcSegments))
			{
				AddCap(vertices, triangles, part, 0f, false);
			}
			Mesh mesh = Build("BuildWater body " + shape, vertices, triangles);
			mesh.SetColors(SideColors(vertices));
			return(mesh);
		}

		/// <summary>
		/// Finds the colors of the corners of a piece's sides, by how high each is (see SideColor)
		/// </summary>
		/// <param name="vertices">The corners</param>
		/// <returns>Their colors</returns>
		private static List<Color> SideColors(List<Vector3> vertices)
		{
			List<Color> colors = new List<Color>();
			foreach (Vector3 vertex in vertices)
			{
				colors.Add(SideColor(vertex.y / WaterShapes.Height));
			}
			return(colors);
		}

		/// <summary>
		/// A convex piece of the shape as a solid as tall as the piece, for a convex collider
		/// </summary>
		/// <param name="part">The piece's corners, counterclockwise</param>
		/// <returns>The mesh</returns>
		public static Mesh Prism(List<Vector2> part)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddSides(vertices, triangles, part, 0f, WaterShapes.Height);
			AddCap(vertices, triangles, part, WaterShapes.Height, true);
			AddCap(vertices, triangles, part, 0f, false);
			return(Build("BuildWater volume", vertices, triangles));
		}

		/// <summary>
		/// Lays a convex polygon flat as a fan of triangles
		/// </summary>
		/// <param name="vertices">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		/// <param name="polygon">The polygon's corners, counterclockwise seen from above</param>
		/// <param name="height">How high it's laid</param>
		/// <param name="up">Whether it looks up, or down</param>
		private static void AddCap(List<Vector3> vertices, List<int> triangles, List<Vector2> polygon, float height, bool up)
		{
			int first = vertices.Count;
			foreach (Vector2 corner in polygon)
			{
				vertices.Add(new Vector3(corner.x, height, corner.y));
			}
			for (int i = 1; i < polygon.Count - 1; i++)
			{
				triangles.Add(first);
				triangles.Add(first + (up ? i + 1 : i));
				triangles.Add(first + (up ? i : i + 1));
			}
		}

		/// <summary>
		/// Stands a wall on each side of a polygon, looking out
		/// </summary>
		/// <param name="vertices">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		/// <param name="polygon">The polygon's corners, counterclockwise seen from above</param>
		/// <param name="bottom">How high the walls start</param>
		/// <param name="top">How high they reach</param>
		private static void AddSides(List<Vector3> vertices, List<int> triangles, List<Vector2> polygon, float bottom, float top)
		{
			for (int i = 0; i < polygon.Count; i++)
			{
				AddWall(vertices, triangles, polygon[i], polygon[(i + 1) % polygon.Count], bottom, top);
			}
		}

		/// <summary>
		/// The color of a piece's sides at their top and bottom - deeper water darker and harder to see through
		/// </summary>
		private static readonly Color SideTop = new Color(0.36f, 0.6f, 0.62f, 0.5f);
		private static readonly Color SideBottom = new Color(0.12f, 0.3f, 0.34f, 0.8f);

		/// <summary>
		/// Finds the color of a piece's sides at a height
		/// </summary>
		/// <param name="height">How high up the side, from 0 at its bottom to 1 at its top</param>
		/// <returns>The color</returns>
		internal static Color SideColor(float height)
		{
			return(Color.Lerp(SideBottom, SideTop, height));
		}

		/// <summary>
		/// Lays the stretches of a piece's sides that show into a mesh, from its bottom to its top, replacing what the
		/// mesh held
		/// </summary>
		/// <param name="mesh">The mesh, laid anew</param>
		/// <param name="stretches">The stretches of the piece's sides</param>
		/// <param name="shown">Whether each stretch shows</param>
		public static void Sides(Mesh mesh, List<EdgeSample> stretches, bool[] shown)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			for (int i = 0; i < stretches.Count; i++)
			{
				if (shown[i])
				{
					AddWall(vertices, triangles, stretches[i].From, stretches[i].To, 0f, WaterShapes.Height);
				}
			}
			List<Vector2> uvs = new List<Vector2>();
			foreach (Vector3 vertex in vertices)
			{
				uvs.Add(new Vector2(vertex.x + vertex.z, vertex.y));
			}
			mesh.Clear();
			mesh.SetVertices(vertices);
			mesh.SetTriangles(triangles, 0);
			mesh.SetUVs(0, uvs);
			mesh.SetColors(SideColors(vertices));
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
		}

		/// <summary>
		/// Stands a wall along one stretch of a polygon's side, looking out
		/// </summary>
		/// <param name="vertices">The mesh's corners, added to</param>
		/// <param name="triangles">The mesh's triangles, added to</param>
		/// <param name="from">Where the stretch starts, running counterclockwise around the polygon seen from above</param>
		/// <param name="to">Where it ends</param>
		/// <param name="bottom">How high the wall starts</param>
		/// <param name="top">How high it reaches</param>
		private static void AddWall(List<Vector3> vertices, List<int> triangles, Vector2 from, Vector2 to, float bottom, float top)
		{
			int first = vertices.Count;
			// Seen from outside, the stretch runs from left to right
			vertices.Add(new Vector3(from.x, bottom, from.y));
			vertices.Add(new Vector3(from.x, top, from.y));
			vertices.Add(new Vector3(to.x, top, to.y));
			vertices.Add(new Vector3(to.x, bottom, to.y));
			triangles.Add(first);
			triangles.Add(first + 1);
			triangles.Add(first + 2);
			triangles.Add(first);
			triangles.Add(first + 2);
			triangles.Add(first + 3);
		}

		/// <summary>
		/// Makes a mesh of corners and triangles, with its normals and bounds worked out
		/// </summary>
		/// <param name="name">The mesh's name</param>
		/// <param name="vertices">The corners</param>
		/// <param name="triangles">The triangles</param>
		/// <returns>The mesh</returns>
		private static Mesh Build(string name, List<Vector3> vertices, List<int> triangles)
		{
			Mesh mesh = new Mesh();
			mesh.name = name;
			mesh.SetVertices(vertices);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return(mesh);
		}
	}
}
