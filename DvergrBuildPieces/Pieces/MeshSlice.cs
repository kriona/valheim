using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Cuts a mesh's triangles across planes standing along x, so no triangle reaches past one - a board with only its
	/// two ends along its length gets corners along it, which a curved beam bends it at (see CurvedBeam)
	/// </summary>
	internal static class MeshSlice
	{
		/// <summary>
		/// How near a corner has to be to a cut to count as on it, in meters
		/// </summary>
		private const float OnCut = 0.00001f;

		/// <summary>
		/// A corner of a triangle - where it is, which way its face looks, its place in the texture and its color
		/// </summary>
		internal struct Vertex
		{
			public Vector3 Position;
			public Vector3 Normal;
			public Vector2 Uv;
			public Color32 Color;

			/// <summary>
			/// Finds the corner part of the way from one corner to another
			/// </summary>
			/// <param name="a">The first corner</param>
			/// <param name="b">The second corner</param>
			/// <param name="t">How far along, from 0 at a to 1 at b</param>
			/// <returns>The corner between them</returns>
			public static Vertex Between(Vertex a, Vertex b, float t)
			{
				return(new Vertex
				{
					Position = a.Position + ((b.Position - a.Position) * t),
					Normal = (a.Normal + ((b.Normal - a.Normal) * t)).normalized,
					Uv = a.Uv + ((b.Uv - a.Uv) * t),
					Color = new Color32(Mix(a.Color.r, b.Color.r, t), Mix(a.Color.g, b.Color.g, t), Mix(a.Color.b, b.Color.b, t), Mix(a.Color.a, b.Color.a, t))
				});
			}

			/// <summary>
			/// Mixes two parts of a color
			/// </summary>
			/// <param name="a">The first</param>
			/// <param name="b">The second</param>
			/// <param name="t">How far along, from 0 at a to 1 at b</param>
			/// <returns>The part between them</returns>
			private static byte Mix(byte a, byte b, float t)
			{
				return((byte)Mathf.Clamp(Mathf.RoundToInt(a + ((b - a) * t)), 0, 255));
			}
		}

		/// <summary>
		/// Cuts triangles across planes along x, each piece made into triangles facing the way the triangle it's cut from
		/// faces
		/// </summary>
		/// <param name="vertices">The mesh's corners</param>
		/// <param name="triangles">One part's triangles, three corners each</param>
		/// <param name="cuts">Where the planes stand along x</param>
		/// <param name="outVertices">Gets the cut triangles' corners, three or more for each piece</param>
		/// <param name="outTriangles">Gets the cut triangles, numbered into outVertices</param>
		public static void Cut(IList<Vertex> vertices, IList<int> triangles, IList<float> cuts, List<Vertex> outVertices, List<int> outTriangles)
		{
			List<float> sorted = new List<float>(cuts);
			sorted.Sort();
			for (int t = 0; t + 2 < triangles.Count; t += 3)
			{
				List<Vertex> rest = new List<Vertex> { vertices[triangles[t]], vertices[triangles[t + 1]], vertices[triangles[t + 2]] };
				foreach (float cut in sorted)
				{
					if (rest.Count < 3 || MaxX(rest) <= cut + OnCut)
					{
						break;
					}
					if (MinX(rest) >= cut - OnCut)
					{
						continue;
					}
					Add(Keep(rest, cut, -1f), outVertices, outTriangles);
					rest = Keep(rest, cut, 1f);
				}
				Add(rest, outVertices, outTriangles);
			}
		}

		/// <summary>
		/// Keeps the part of a convex polygon on one side of a plane along x
		/// </summary>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <param name="cut">Where the plane stands along x</param>
		/// <param name="side">+1 to keep the part past it, -1 the part before it</param>
		/// <returns>The part's corners in the same order</returns>
		private static List<Vertex> Keep(List<Vertex> polygon, float cut, float side)
		{
			List<Vertex> kept = new List<Vertex>();
			for (int i = 0; i < polygon.Count; i++)
			{
				Vertex a = polygon[i];
				Vertex b = polygon[(i + 1) % polygon.Count];
				float da = side * (a.Position.x - cut);
				float db = side * (b.Position.x - cut);
				if (da >= 0f)
				{
					kept.Add(a);
				}
				if ((da > 0f && db < 0f) || (da < 0f && db > 0f))
				{
					kept.Add(Vertex.Between(a, b, da / (da - db)));
				}
			}
			return(kept);
		}

		/// <summary>
		/// Adds a convex polygon as a fan of triangles from its first corner
		/// </summary>
		/// <param name="polygon">The polygon's corners in order</param>
		/// <param name="outVertices">Gets its corners</param>
		/// <param name="outTriangles">Gets its triangles</param>
		private static void Add(List<Vertex> polygon, List<Vertex> outVertices, List<int> outTriangles)
		{
			if (polygon.Count < 3)
			{
				return;
			}
			int first = outVertices.Count;
			outVertices.AddRange(polygon);
			for (int i = 1; i + 1 < polygon.Count; i++)
			{
				outTriangles.Add(first);
				outTriangles.Add(first + i);
				outTriangles.Add(first + i + 1);
			}
		}

		/// <summary>
		/// Finds a polygon's least x
		/// </summary>
		/// <param name="polygon">The polygon's corners</param>
		/// <returns>The least x</returns>
		private static float MinX(List<Vertex> polygon)
		{
			float least = float.MaxValue;
			foreach (Vertex vertex in polygon)
			{
				least = Mathf.Min(least, vertex.Position.x);
			}
			return(least);
		}

		/// <summary>
		/// Finds a polygon's greatest x
		/// </summary>
		/// <param name="polygon">The polygon's corners</param>
		/// <returns>The greatest x</returns>
		private static float MaxX(List<Vertex> polygon)
		{
			float most = float.MinValue;
			foreach (Vertex vertex in polygon)
			{
				most = Mathf.Max(most, vertex.Position.x);
			}
			return(most);
		}
	}
}
