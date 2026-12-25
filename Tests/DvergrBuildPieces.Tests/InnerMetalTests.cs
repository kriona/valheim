using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests finding the metal between raised rims in a mesh that draws both as one part
	/// </summary>
	public class InnerMetalTests
	{
		/// <summary>
		/// Checks that of a band's faces, only the plate between its rims is found, on faces turned any way
		/// </summary>
		[Fact]
		public void FindsABandsPlateBetweenItsRims()
		{
			GateBands.Shape shape = GateBands.Build(GateBands.DoorStrips());
			List<int> triangles = shape.Rims.Concat(shape.Plates).ToList();
			bool[] between = InnerMetal.BetweenRims(shape.Positions.ToArray(), triangles.ToArray(), false);
			// The plate's own ends face along the band, with nothing raised beside them
			for (int i = 0; i < between.Length; i++)
			{
				bool plate = (i * 3 >= shape.Rims.Count);
				bool facesOut = (Mathf.Abs(shape.Normals[triangles[i * 3]].z) > 0.9f);
				Assert.Equal(plate && facesOut, between[i]);
			}
		}

		/// <summary>
		/// Checks that the floor of a tray is found whichever way the tray is mirrored, and that the top of a block, which
		/// has the same shape with its sides going down, isn't
		/// </summary>
		/// <param name="sides">How far the sides rise from the flat, in meters</param>
		/// <param name="mirrored">Whether the mesh is mirrored across x</param>
		/// <param name="found">Whether the flat is between rims</param>
		[Theory]
		[InlineData(0.02f, false, true)]
		[InlineData(0.02f, true, true)]
		[InlineData(-0.02f, false, false)]
		[InlineData(-0.02f, true, false)]
		[InlineData(0.001f, false, false)]
		public void FindsAFlatWithSidesThatRise(float sides, bool mirrored, bool found)
		{
			List<Vector3> positions = new List<Vector3>();
			Vector3[] flat = { new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f) };
			AddQuad(positions, flat[0], flat[1], flat[2], flat[3]);
			for (int i = 0; i < 4; i++)
			{
				Vector3 from = flat[i];
				Vector3 to = flat[(i + 1) % 4];
				AddQuad(positions, to, from, from + new Vector3(0f, sides, 0f), to + new Vector3(0f, sides, 0f));
			}
			if (mirrored)
			{
				positions = positions.ConvertAll((Vector3 position) => new Vector3(-position.x, position.y, position.z));
			}
			int[] triangles = Enumerable.Range(0, positions.Count).ToArray();
			bool[] between = InnerMetal.BetweenRims(positions.ToArray(), triangles, mirrored);
			Assert.Equal(found, between[0]);
			Assert.Equal(found, between[1]);
		}

		/// <summary>
		/// Checks that a triangle is planks when it's drawn in the texture's planks, one that touches their edge included,
		/// and metal when it's drawn beside or below them
		/// </summary>
		[Fact]
		public void TellsPlanksFromMetalByTheTexture()
		{
			Rect planks = Rect.MinMaxRect(0f, 0.7f, 0.883f, 1f);
			Vector2[] uvs =
			{
				new Vector2(0.1f, 0.8f), new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.7f),
				new Vector2(0.9f, 0.8f), new Vector2(0.98f, 0.8f), new Vector2(0.98f, 0.9f),
				new Vector2(0.12f, 0.5f), new Vector2(0.18f, 0.5f), new Vector2(0.18f, 0.58f)
			};
			Assert.Equal(new[] { true, false, false }, InnerMetal.OnPlanks(uvs, Enumerable.Range(0, 9).ToArray(), planks));
		}

		/// <summary>
		/// Checks that the triangles are shared out between the two parts with none lost
		/// </summary>
		[Fact]
		public void PicksEachTriangleOnce()
		{
			int[] triangles = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };
			bool[] between = { false, true, false };
			Assert.Equal(new[] { 3, 4, 5 }, InnerMetal.Pick(triangles, between, true));
			Assert.Equal(new[] { 0, 1, 2, 6, 7, 8 }, InnerMetal.Pick(triangles, between, false));
		}

		/// <summary>
		/// Adds a flat face of two triangles, each with its own corners
		/// </summary>
		/// <param name="positions">The corners, three for each triangle</param>
		/// <param name="a">The face's first corner</param>
		/// <param name="b">The second</param>
		/// <param name="c">The third</param>
		/// <param name="d">The fourth</param>
		private static void AddQuad(List<Vector3> positions, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
		{
			positions.AddRange(new[] { a, b, c, a, c, d });
		}
	}
}
