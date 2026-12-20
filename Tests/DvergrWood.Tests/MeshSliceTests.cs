using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace DvergrWood.Tests
{
	/// <summary>
	/// Tests cutting a mesh's triangles across planes along x (see MeshSlice), and where a curved beam is cut (see
	/// CurvedBeam.Cuts)
	/// </summary>
	public class MeshSliceTests
	{
		/// <summary>
		/// How close two numbers have to be to count as the same
		/// </summary>
		private const float Close = 0.0001f;

		/// <summary>
		/// Checks that a 2m quad cut at three places comes out as pieces each between two cuts, covering the same area and
		/// facing the same way
		/// </summary>
		[Fact]
		public void CutsAQuadIntoSlices()
		{
			List<MeshSlice.Vertex> vertices = Quad();
			int[] triangles = { 0, 1, 2, 0, 2, 3 };
			float[] cuts = { -0.5f, 0f, 0.5f };
			List<MeshSlice.Vertex> outVertices = new List<MeshSlice.Vertex>();
			List<int> outTriangles = new List<int>();
			MeshSlice.Cut(vertices, triangles, cuts, outVertices, outTriangles);
			float area = 0f;
			for (int t = 0; t < outTriangles.Count; t += 3)
			{
				Vector3 a = outVertices[outTriangles[t]].Position;
				Vector3 b = outVertices[outTriangles[t + 1]].Position;
				Vector3 c = outVertices[outTriangles[t + 2]].Position;
				float least = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
				float most = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
				foreach (float cut in cuts)
				{
					Assert.False(least < cut - Close && most > cut + Close, "a triangle reaches past the cut at " + cut);
				}
				Vector3 normal = Vector3.Cross(b - a, c - a);
				Assert.True(normal.y >= 0f, "a triangle turned over");
				area += 0.5f * normal.magnitude;
			}
			Assert.Equal(2f, area, 3);
		}

		/// <summary>
		/// Checks that a corner made on a cut takes the texture coordinates and color part of the way between the corners
		/// it's cut between
		/// </summary>
		[Fact]
		public void CornersOnACutTakeWhatsBetween()
		{
			List<MeshSlice.Vertex> vertices = Quad();
			int[] triangles = { 0, 1, 2, 0, 2, 3 };
			List<MeshSlice.Vertex> outVertices = new List<MeshSlice.Vertex>();
			MeshSlice.Cut(vertices, triangles, new[] { 0.5f }, outVertices, new List<int>());
			bool found = false;
			foreach (MeshSlice.Vertex vertex in outVertices)
			{
				if (Mathf.Abs(vertex.Position.x - 0.5f) < Close && Mathf.Abs(vertex.Position.z) < Close)
				{
					found = true;
					Assert.Equal(0.75f, vertex.Uv.x, 4);
					Assert.Equal(191, vertex.Color.r);
					Assert.Equal(Vector3.up, vertex.Normal);
				}
			}
			Assert.True(found, "no corner on the cut along the quad's edge");
		}

		/// <summary>
		/// Checks that a triangle between two cuts is kept as it is, and that the cuts can come in any order
		/// </summary>
		[Fact]
		public void KeepsTrianglesBetweenCuts()
		{
			List<MeshSlice.Vertex> vertices = new List<MeshSlice.Vertex>
			{
				Corner(0.1f, 0f, 0f, 0f),
				Corner(0.1f, 1f, 0f, 0f),
				Corner(0.4f, 1f, 0f, 0f)
			};
			List<MeshSlice.Vertex> outVertices = new List<MeshSlice.Vertex>();
			List<int> outTriangles = new List<int>();
			MeshSlice.Cut(vertices, new[] { 0, 1, 2 }, new[] { 0.5f, -1f, 0f }, outVertices, outTriangles);
			Assert.Equal(3, outVertices.Count);
			Assert.Equal(new[] { 0, 1, 2 }, outTriangles);
		}

		/// <summary>
		/// Checks that a curved beam's half is cut into SlicesPerHalf stretches of the same length, ends left uncut
		/// </summary>
		[Fact]
		public void CutsABeamIntoEvenStretches()
		{
			List<float> cuts = CurvedBeam.Cuts(1f);
			Assert.Equal(CurvedBeam.SlicesPerHalf - 1, cuts.Count);
			float step = 2f / CurvedBeam.SlicesPerHalf;
			for (int i = 0; i < cuts.Count; i++)
			{
				Assert.Equal(-1f + (step * (i + 1)), cuts[i], 4);
			}
		}

		/// <summary>
		/// A 2m by 1m quad lying flat, facing up, its texture running from 0 to 1 along x and its red from 0 to 255
		/// </summary>
		/// <returns>Its corners, wound so its triangles face up</returns>
		private static List<MeshSlice.Vertex> Quad()
		{
			return(new List<MeshSlice.Vertex>
			{
				Corner(-1f, 0f, 0f, 0f),
				Corner(-1f, 1f, 0f, 0f),
				Corner(1f, 1f, 1f, 255f),
				Corner(1f, 0f, 1f, 255f)
			});
		}

		/// <summary>
		/// Makes a corner on the ground facing up
		/// </summary>
		/// <param name="x">Where it is along x</param>
		/// <param name="z">Where it is along z</param>
		/// <param name="u">Its place along the texture</param>
		/// <param name="red">Its red</param>
		/// <returns>The corner</returns>
		private static MeshSlice.Vertex Corner(float x, float z, float u, float red)
		{
			return(new MeshSlice.Vertex { Position = new Vector3(x, 0f, z), Normal = Vector3.up, Uv = new Vector2(u, 0f), Color = new Color32((byte)red, 0, 0, 255) });
		}
	}
}
