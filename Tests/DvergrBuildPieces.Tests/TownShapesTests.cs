using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Xunit;
using Vertex = DvergrBuildPieces.MeshSlice.Vertex;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how the Dvergr Town pieces are made from the Dvergr towns' wall and pole, with plain boxes for their boards,
	/// bands and post
	/// </summary>
	public class TownShapesTests
	{
		/// <summary>
		/// Checks that every Dvergr Town wall, pole, beam and roof cross that isn't curved has a shape, and nothing else does
		/// </summary>
		[Fact]
		public void EveryTownWallPoleBeamAndCrossHasAShape()
		{
			string[] words = { " Wall ", " Pole ", " Beam ", " Roof Cross " };
			foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds)
			{
				bool expected = (kind.Town && kind.CurveSide == 0 && words.Any(word => kind.DisplayName.Contains(word)));
				Assert.Equal(expected, DvergrPieces.TownShapeOf(kind) != null);
			}
		}

		/// <summary>
		/// Checks that beams have no metal, and walls, the pole and roof crosses do
		/// </summary>
		/// <param name="piece">The game's piece</param>
		/// <param name="band">Whether it has metal</param>
		[Theory]
		[InlineData("wood_beam", false)]
		[InlineData("wood_beam_45", false)]
		[InlineData("wood_wall_roof_top", true)]
		[InlineData("wood_wall_roof_top_67", true)]
		[InlineData("wood_pole", true)]
		[InlineData("wood_wall_quarter", true)]
		[InlineData("wood_wall_half", true)]
		[InlineData("wood_wall_roof_a", true)]
		public void OnlyBeamsHaveNoMetal(string piece, bool band)
		{
			Assert.Equal(band, TownShapes.Of(piece).Make(Source(false)).Metal.Count > 0);
			Assert.Equal(band, TownShapes.Of(piece).Make(Source(true)).Metal.Count > 0);
		}

		/// <summary>
		/// Checks that each shape's faces still face out, in the new and the broken look
		/// </summary>
		[Fact]
		public void FacesFaceOut()
		{
			foreach (bool broken in new[] { false, true })
			{
				foreach (DvergrPieces.Kind kind in DvergrPieces.Kinds.Where(kind => DvergrPieces.TownShapeOf(kind) != null))
				{
					TownShapes.Soup made = TownShapes.Of(kind.Source).Make(Source(broken));
					AssertFacesOut(made.Wood);
					AssertFacesOut(made.Metal);
				}
			}
		}

		/// <summary>
		/// Checks that a half wall is a meter tall with its wood meeting under the band
		/// </summary>
		[Fact]
		public void AHalfWallIsAMeterTallWithItsSeamBehindTheBand()
		{
			TownShapes.Soup made = TownShapes.HalfOf(Source(false).Wall, false);
			TownShapes.Box(made.Wood, out Vector3 least, out Vector3 most);
			Assert.Equal(-0.5f, least.y, 4);
			Assert.Equal(0.5f, most.y, 4);
			TownShapes.Box(made.Metal, out Vector3 bandLeast, out Vector3 bandMost);
			Assert.InRange(TownShapes.Seam, bandLeast.y, bandMost.y);
		}

		/// <summary>
		/// Checks that an angled wall's boards' band is at the height of the full wall's beside it, and that nothing of the
		/// boards is past the slope's far side of its diagonal
		/// </summary>
		/// <param name="inverted">Whether it's an inverted wall</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void AnAngledWallsBandLinesUpWithTheFullWalls(bool inverted)
		{
			TownShapes.Source source = Source(false);
			TownShapes.Box(source.Wall.Metal, out Vector3 full, out Vector3 fullMost);
			List<Vertex> metal = TownShapes.SlopedWall(source, 2f, 0f, inverted).Metal;
			// The band's end at the full wall beside it, past the diagonal's band in the middle
			List<Vertex> end = metal.Where(vertex => vertex.Position.x > 0.9f).ToList();
			Assert.Equal(full.y + 1f, end.Min(vertex => vertex.Position.y), 3);
			Assert.Equal(fullMost.y + 1f, end.Max(vertex => vertex.Position.y), 3);
		}

		/// <summary>
		/// Checks that a roof cross is as thick as an angled wall's diagonal, and that its metal is centered on where the
		/// beams cross, reaches the corners of their overlap and stays near it
		/// </summary>
		/// <param name="cross">The roof cross</param>
		/// <param name="wall">The angled wall of the same slope</param>
		/// <param name="rise">How far each beam rises over 2 meters</param>
		[Theory]
		[InlineData("wood_wall_roof_top", "wood_wall_roof_a", 1f)]
		[InlineData("wood_wall_roof_top_45", "wood_wall_roof_45", 2f)]
		[InlineData("wood_wall_roof_top_67", "wood_wall_roof_67_a", 4f)]
		public void ARoofCrossHasMetalOverItsMiddle(string cross, string wall, float rise)
		{
			TownShapes.Soup made = TownShapes.Of(cross).Make(Source(false));
			TownShapes.Box(TownShapes.Of(wall).Make(Source(false)).Wood, out Vector3 diagonalLeast, out Vector3 diagonalMost);
			TownShapes.Box(made.Wood, out Vector3 least, out Vector3 most);
			Assert.Equal(diagonalMost.z - diagonalLeast.z, most.z - least.z, 1);
			TownShapes.Box(made.Metal, out Vector3 metalLeast, out Vector3 metalMost);
			Assert.Equal(0f, (metalLeast.x + metalMost.x) * 0.5f, 3);
			Assert.Equal(rise * 0.5f, (metalLeast.y + metalMost.y) * 0.5f, 3);
			Assert.True(metalMost.z > most.z);
			// The overlap of two 0.6 m beams is a diamond, this far from its middle to its corners
			float angle = Mathf.Atan2(rise, 2f);
			Assert.InRange(metalMost.x, 0.3f / Mathf.Sin(angle), 0.36f / Mathf.Sin(angle));
			Assert.InRange(metalMost.y - rise * 0.5f, 0.3f / Mathf.Cos(angle), 0.36f / Mathf.Cos(angle));
		}

		/// <summary>
		/// Checks that posts of every length a piece needs come out that long, however they're made
		/// </summary>
		/// <param name="length">The length</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(2f)]
		[InlineData(2.83f)]
		[InlineData(4.47f)]
		public void PostsAreTheLengthAskedFor(float length)
		{
			foreach (bool broken in new[] { false, true })
			{
				TownShapes.Box(TownShapes.Post(Source(broken), length, 0f, false).Wood, out Vector3 least, out Vector3 most);
				Assert.Equal(-length * 0.5f, least.y, 3);
				Assert.Equal(length * 0.5f, most.y, 3);
			}
		}

		/// <summary>
		/// Checks that a curved wall has a board in each place around the curve, each the curve's distance from the pole it's
		/// around
		/// </summary>
		[Fact]
		public void ACurvedWallFollowsTheCurve()
		{
			List<CurveLayout.Pose> halves = new List<CurveLayout.Pose> { new CurveLayout.Pose() };
			TownShapes.Soup made = TownShapes.Curved(Source(false), CurveLayout.Arc90, 1, halves, new List<int> { 1 }, 2f, 0f);
			List<List<Vertex>> boards = TownShapes.Parts(made.Wood);
			Assert.Equal(CurveLayout.Arc90.SegmentsPerHalf, boards.Count);
			Vector3 pivot = CurveLayout.Arc90.Pivot(1, 1);
			foreach (List<Vertex> board in boards)
			{
				Vector3 middle = Vector3.zero;
				foreach (Vertex vertex in board)
				{
					middle += vertex.Position / board.Count;
				}
				Assert.Equal(CurveLayout.Radius, new Vector2(middle.x - pivot.x, middle.z - pivot.z).magnitude, 1);
			}
		}

		/// <summary>
		/// Checks that cutting a triangle across keeps the part on the side asked for, between the corners it's cut between
		/// </summary>
		[Fact]
		public void ClipsATriangle()
		{
			List<Vertex> triangle = new List<Vertex>
			{
				new Vertex { Position = Vector3.zero, Normal = Vector3.forward, Uv = new Vector2(0f, 0f) },
				new Vertex { Position = new Vector3(2f, 0f, 0f), Normal = Vector3.forward, Uv = new Vector2(1f, 0f) },
				new Vertex { Position = new Vector3(0f, 2f, 0f), Normal = Vector3.forward, Uv = new Vector2(0f, 1f) }
			};
			List<Vertex> top = TownShapes.Clip(triangle, Vector3.up, 1f);
			Assert.Equal(3, top.Count);
			Assert.Equal(1f, top.Min(vertex => vertex.Position.y), 4);
			Assert.Equal(0.5f, top.Max(vertex => vertex.Uv.x), 4);
			Assert.Equal(6, TownShapes.Clip(triangle, Vector3.down, -1f).Count);
			Assert.Empty(TownShapes.Clip(triangle, Vector3.up, 3f));
		}

		/// <summary>
		/// Checks that the plugs behind the band's studs are left out of the wood
		/// </summary>
		[Fact]
		public void LeavesOutPlugs()
		{
			TownShapes.Soup wall = Wall();
			AddBox(wall.Wood, new Vector3(-0.05f, 0.2f, 0.2f), new Vector3(0.05f, 0.4f, 0.26f));
			TownShapes.Source source = new TownShapes.Source(wall, Pole(), false);
			Assert.Equal(TownShapes.BoardCount, TownShapes.Parts(source.Wall.Wood).Count);
			Assert.All(source.Boards, board => Assert.Single(TownShapes.Parts(board.Wood)));
		}

		/// <summary>
		/// Checks that the rows of an icon kept end up together at the bottom of the last one, with the rest clear
		/// </summary>
		[Fact]
		public void KeepsRowsOfAnIcon()
		{
			// One pixel wide, bottom row first, each holding its row's number from the top plus one
			Color32[] icon = Enumerable.Range(0, 8).Select(i => new Color32((byte)(8 - i), 0, 0, 255)).ToArray();
			Color32[] made = IconReskin.KeepRows(icon, 1, 8, new[] { new Vector2Int(1, 3), new Vector2Int(5, 7) });
			Assert.Equal(new[] { 0, 0, 0, 2, 3, 6, 7, 0 }, made.Reverse().Select(pixel => (int)pixel.r));
		}

		/// <summary>
		/// Checks that triangles are wound to show from the side their normals point to
		/// </summary>
		/// <param name="triangles">The triangles</param>
		private static void AssertFacesOut(List<Vertex> triangles)
		{
			for (int t = 0; t < triangles.Count; t += 3)
			{
				Vector3 wound = Vector3.Cross(triangles[t + 1].Position - triangles[t].Position, triangles[t + 2].Position - triangles[t].Position);
				Assert.True(wound.magnitude < 0.00001f || Vector3.Dot(wound, triangles[t].Normal) > 0f);
			}
		}

		/// <summary>
		/// Makes a look of a wall and pole of plain boxes
		/// </summary>
		/// <param name="broken">Whether it's the broken look</param>
		/// <returns>The look</returns>
		private static TownShapes.Source Source(bool broken)
		{
			return(new TownShapes.Source(Wall(), Pole(), broken));
		}

		/// <summary>
		/// Makes a wall of five boards, each with its part of the band
		/// </summary>
		/// <returns>The wall</returns>
		private static TownShapes.Soup Wall()
		{
			TownShapes.Soup wall = new TownShapes.Soup();
			for (int i = 0; i < TownShapes.BoardCount; i++)
			{
				float x = (i - 2) * TownShapes.BoardPitch;
				AddBox(wall.Wood, new Vector3(x - 0.2f, -1f, -0.25f), new Vector3(x + 0.2f, 1f, 0.25f));
				AddBox(wall.Metal, new Vector3(x - 0.25f, 0.08f, -0.35f), new Vector3(x + 0.25f, 0.47f, 0.35f));
			}
			return(wall);
		}

		/// <summary>
		/// Makes a pole with its band
		/// </summary>
		/// <returns>The pole</returns>
		private static TownShapes.Soup Pole()
		{
			TownShapes.Soup pole = new TownShapes.Soup();
			AddBox(pole.Wood, new Vector3(-0.2f, -1f, -0.2f), new Vector3(0.2f, 1f, 0.2f));
			AddBox(pole.Metal, new Vector3(-0.3f, 0.09f, -0.3f), new Vector3(0.3f, 0.467f, 0.3f));
			return(pole);
		}

		/// <summary>
		/// Adds a box's triangles, facing out
		/// </summary>
		/// <param name="triangles">Gets the triangles</param>
		/// <param name="least">The box's lowest corner</param>
		/// <param name="most">Its highest corner</param>
		private static void AddBox(List<Vertex> triangles, Vector3 least, Vector3 most)
		{
			for (int axis = 0; axis < 3; axis++)
			{
				foreach (float side in new[] { -1f, 1f })
				{
					Vector3 normal = Vector3.zero;
					normal[axis] = side;
					Vector3[] corners = new Vector3[4];
					for (int i = 0; i < 4; i++)
					{
						Vector3 corner = Vector3.zero;
						corner[axis] = ((side > 0f) ? most[axis] : least[axis]);
						int across = (axis + 1) % 3;
						int up = (axis + 2) % 3;
						corner[across] = ((i == 1 || i == 2) ? most[across] : least[across]);
						corner[up] = ((i >= 2) ? most[up] : least[up]);
						corners[i] = corner;
					}
					int[] order = ((side > 0f) ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 });
					triangles.AddRange(order.Select(i => new Vertex { Position = corners[i], Normal = normal }));
				}
			}
		}
	}
}
