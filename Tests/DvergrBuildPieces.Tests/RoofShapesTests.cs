using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;
using Vertex = DvergrBuildPieces.MeshSlice.Vertex;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how the Dvergr roofs are made, with flat squares standing in for the grausten roof's slabs
	/// </summary>
	public class RoofShapesTests
	{
		/// <summary>
		/// How far apart the grausten roof's rows are, in meters
		/// </summary>
		private const float Pitch = 0.353553f;

		/// <summary>
		/// Checks that each of the 12 shingle roofs has a Dvergr Wood and a Dvergr Town roof, marked with the skins of the
		/// plain pieces
		/// </summary>
		[Fact]
		public void EveryShingleRoofComesInBothWoods()
		{
			List<DvergrPieces.Kind> roofs = DvergrPieces.Kinds.Where(kind => RoofShapes.Of(kind.Source) != null).ToList();
			Assert.All(roofs, kind => Assert.StartsWith("darkwood_roof", kind.Source));
			Assert.All(roofs, kind => Assert.Equal((kind.Town ? 101 : 1), kind.Skin));
			Assert.Equal(12, roofs.Where(kind => !kind.Town).Select(kind => kind.Source).Distinct().Count());
			Assert.Equal(12, roofs.Where(kind => kind.Town).Select(kind => kind.Source).Distinct().Count());
			Assert.Equal(24, roofs.Count);
		}

		/// <summary>
		/// Checks that slopes get an even number of rows, so roofs one above the other keep the stagger, and a ridge the
		/// number that carries it on
		/// </summary>
		/// <param name="length">How long the slope is</param>
		/// <param name="rows">How many rows it gets</param>
		[Theory]
		[InlineData(2.236068f, 6)]
		[InlineData(2.828427f, 8)]
		[InlineData(4.472136f, 12)]
		[InlineData(1.118034f, 3)]
		[InlineData(1.414214f, 4)]
		public void SlopesGetRowsToFit(float length, int rows)
		{
			Assert.Equal(rows, RoofShapes.RowCount(length));
		}

		/// <summary>
		/// Checks that the slabs are sorted into the rows they're in
		/// </summary>
		[Fact]
		public void SortsSlabsIntoRows()
		{
			List<Vertex>[] rows = RoofShapes.Rows(Grausten());
			Assert.All(rows, row => Assert.Equal(6, row.Count));
			for (int i = 1; i < rows.Length; i++)
			{
				Assert.Equal(Pitch, rows[i - 1].Average(vertex => vertex.Position.z) - rows[i].Average(vertex => vertex.Position.z), 3);
			}
		}

		/// <summary>
		/// Checks that a 45° roof has the grausten roof's own rows, lowered onto the planks
		/// </summary>
		[Fact]
		public void AFortyFiveDegreeRoofIsLaidLikeTheGraustenRoof()
		{
			List<Vertex> grausten = Grausten();
			List<Vertex> laid = RoofShapes.Slabs(RoofShapes.Rows(grausten), RoofShapes.Of("darkwood_roof_45"));
			// The top row takes the place of the last, and the one before it repeats the first
			float down = RoofShapes.Sink * Mathf.Sqrt(0.5f);
			Assert.Equal(grausten.Count, laid.Count);
			Assert.Equal(grausten.Min(vertex => vertex.Position.y) - down, laid.Min(vertex => vertex.Position.y), 3);
			Assert.Equal(grausten.Max(vertex => vertex.Position.y) - down, laid.Max(vertex => vertex.Position.y), 3);
		}

		/// <summary>
		/// Checks that every roof's slabs lie on its slopes and face up
		/// </summary>
		/// <param name="source">The shingle roof</param>
		[Theory]
		[InlineData("darkwood_roof")]
		[InlineData("darkwood_roof_67")]
		[InlineData("darkwood_roof_top")]
		[InlineData("darkwood_roof_top_67")]
		[InlineData("darkwood_roof_icorner")]
		[InlineData("darkwood_roof_icorner_67")]
		[InlineData("darkwood_roof_ocorner_45")]
		[InlineData("darkwood_roof_ocorner_67")]
		public void SlabsLieOnTheSlopes(string source)
		{
			RoofShapes.Roof roof = RoofShapes.Of(source);
			List<Vertex> slabs = RoofShapes.Slabs(RoofShapes.Rows(Grausten()), roof);
			Assert.NotEmpty(slabs);
			float lower = RoofShapes.Sink * Mathf.Sqrt(4f + roof.Rise * roof.Rise) * 0.5f;
			foreach (Vertex vertex in slabs)
			{
				Vector3 at = vertex.Position;
				float down = at.z;
				if (roof.Form == RoofShapes.Form.Ridge)
				{
					down = Mathf.Abs(at.z) * 2f - 1f;
				}
				else if (roof.Form == RoofShapes.Form.OuterCorner)
				{
					down = Mathf.Max(at.x, at.z);
				}
				else if (roof.Form == RoofShapes.Form.InnerCorner)
				{
					down = Mathf.Min(at.x, at.z);
				}
				float rise = ((roof.Form == RoofShapes.Form.Ridge) ? roof.Rise * 0.5f : roof.Rise);
				Assert.Equal(roof.Bottom + rise * (1f - down) * 0.5f - lower, at.y, 2);
				Assert.True(vertex.Normal.y > 0f);
			}
		}

		/// <summary>
		/// Checks that a mesh is split into its wood and shingles by where they are in the texture, with the wood laid with
		/// planks
		/// </summary>
		[Fact]
		public void SplitsWoodFromShingles()
		{
			List<Vertex> corners = Square(0f, 0f, 0.5f, 1f, new Vector2(0.7f, 0.2f));
			corners.AddRange(Square(0f, 3f, 0.5f, 1f, new Vector2(0.2f, 0.2f)));
			PlankMapping.Area plank = new PlankMapping.Area { U0 = 0.1f, U1 = 0.5f, VMid = 0.3f, VHalf = 0.05f, UPerMeter = 0.25f, VPerMeter = 0.25f };
			List<Vertex> wood = new List<Vertex>();
			List<Vertex> shingles = new List<Vertex>();
			RoofShapes.Split(corners.ToArray(), Enumerable.Range(0, corners.Count), plank, null, wood, shingles);
			Assert.Equal(6, wood.Count);
			Assert.Equal(6, shingles.Count);
			Assert.All(wood, vertex => Assert.InRange(vertex.Uv.x, 0.1f, 0.5f));
			Assert.All(wood, vertex => Assert.InRange(vertex.Uv.y, 0.25f, 0.35f));
			Assert.All(shingles, vertex => Assert.Equal(0.2f, vertex.Uv.x));
		}

		/// <summary>
		/// Checks that the cap over a ridge is found among its planks, and its plank runs along it within the plank's area
		/// </summary>
		[Fact]
		public void LaysAPlankAlongTheCap()
		{
			List<Vertex> board = Square(0.5f, 0.6f, 0.25f, 0.5f, Vector2.zero);
			List<Vertex> cap = Square(0f, 0f, 1f, 0.33f, Vector2.zero);
			int found = RoofShapes.FindCap(new List<List<Vertex>> { board, cap }, RoofShapes.Of("darkwood_roof_top"));
			Assert.Equal(1, found);
			PlankMapping.Area plank = new PlankMapping.Area { U0 = 0.1f, U1 = 0.5f, VMid = 0.3f, VHalf = 0.05f, UPerMeter = 1f, VPerMeter = 1f };
			List<Vertex> laid = RoofShapes.LayCap(cap, plank);
			Assert.Equal(0.1f, laid.Min(vertex => vertex.Uv.x), 3);
			Assert.Equal(0.5f, laid.Max(vertex => vertex.Uv.x), 3);
			Assert.Equal(0.25f, laid.Min(vertex => vertex.Uv.y), 3);
			Assert.Equal(0.35f, laid.Max(vertex => vertex.Uv.y), 3);
		}

		/// <summary>
		/// Makes a 45° grausten roof of one flat slab a row, on the slope's plane
		/// </summary>
		/// <returns>The slabs' triangles</returns>
		private static List<Vertex> Grausten()
		{
			List<Vertex> slabs = new List<Vertex>();
			for (int row = 0; row < RoofShapes.SlabRows; row++)
			{
				// Short of the next row, so no two slabs share a corner
				slabs.AddRange(Square(0f, Pitch * 4f - 0.254f - row * Pitch, 1f, 0.15f, Vector2.zero));
			}
			return(RoofShapes.Tilt(slabs, 45f, Vector3.zero));
		}

		/// <summary>
		/// Makes a flat rectangle facing up
		/// </summary>
		/// <param name="x">Where its middle is along x</param>
		/// <param name="z">Where its middle is along z</param>
		/// <param name="halfWidth">How far it reaches along x from there</param>
		/// <param name="halfLength">How far it reaches along z from there</param>
		/// <param name="uv">Every corner's texture coordinate</param>
		/// <returns>Its triangles</returns>
		private static List<Vertex> Square(float x, float z, float halfWidth, float halfLength, Vector2 uv)
		{
			Vector2[] corners = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };
			return(corners.Select(corner => new Vertex { Position = new Vector3(x + corner.x * halfWidth, 0f, z + corner.y * halfLength), Normal = Vector3.up, Uv = uv }).ToList());
		}
	}
}
