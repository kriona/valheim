using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace BuildWater.Tests
{
	/// <summary>
	/// Tests of the cells water pieces are cut into, and of which cells are left out where a piece pokes out past a wall
	/// </summary>
	public class WaterGridTests
	{
		/// <summary>
		/// Checks how many cells the squares have
		/// </summary>
		[Fact]
		public void SquaresHaveEveryCell()
		{
			Assert.Equal(36, WaterGrid.For(WaterShape.Square1).Count);
			Assert.Equal(144, WaterGrid.For(WaterShape.Square2).Count);
		}

		/// <summary>
		/// Checks that each shape's cells hold the whole shape between them, and that the curved shapes have fewer cells
		/// than the square
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		[Theory]
		[InlineData((int)WaterShape.Square1)]
		[InlineData((int)WaterShape.Square2)]
		[InlineData((int)WaterShape.Convex)]
		[InlineData((int)WaterShape.Concave)]
		public void CellsHoldTheShape(int shapeNumber)
		{
			WaterShape shape = (WaterShape)shapeNumber;
			WaterGrid grid = WaterGrid.For(shape);
			float area = 0f;
			foreach (List<List<Vector2>> parts in grid.Parts)
			{
				foreach (List<Vector2> part in parts)
				{
					area += WaterShapes.SignedArea(part);
				}
			}
			Assert.Equal(WaterShapes.SignedArea(WaterShapes.Outline(shape)), area, 3);
			Assert.True(grid.Count <= grid.Across * grid.Across);
		}

		/// <summary>
		/// Checks that each stretch of a shape's sides belongs to a cell beside it
		/// </summary>
		/// <param name="shapeNumber">The shape, as a number</param>
		[Theory]
		[InlineData((int)WaterShape.Square1)]
		[InlineData((int)WaterShape.Square2)]
		[InlineData((int)WaterShape.Convex)]
		[InlineData((int)WaterShape.Concave)]
		public void EdgesBelongToCellsBesideThem(int shapeNumber)
		{
			WaterGrid grid = WaterGrid.For((WaterShape)shapeNumber);
			for (int i = 0; i < grid.Edges.Count; i++)
			{
				Vector2 center = grid.Centers[grid.EdgeCells[i]];
				Assert.True((center - grid.Edges[i].Point).magnitude <= WaterGrid.CellSize, "Edge " + i + " is far from its cell");
			}
		}

		/// <summary>
		/// Checks that a wall across a square splits its cells into the two sides, and that blocked cells join neither
		/// </summary>
		[Fact]
		public void WallSplitsTheCells()
		{
			WaterGrid grid = WaterGrid.For(WaterShape.Square2);
			bool[] blocked = new bool[grid.Count];
			bool[] open = new bool[grid.Links.Count];
			for (int i = 0; i < grid.Links.Count; i++)
			{
				Vector2Int link = grid.Links[i];
				// A wall along x = 0, between columns 5 and 6
				open[i] = !(grid.Places[link.x].x == 5 && grid.Places[link.y].x == 6);
			}
			blocked[grid.At(0, 0)] = true;
			int[] group = grid.Group(blocked, open, out int groups);
			Assert.Equal(2, groups);
			Assert.Equal(-1, group[grid.At(0, 0)]);
			Assert.Equal(group[grid.At(1, 0)], group[grid.At(5, 11)]);
			Assert.Equal(group[grid.At(6, 0)], group[grid.At(11, 11)]);
			Assert.NotEqual(group[grid.At(5, 0)], group[grid.At(6, 0)]);
		}

		/// <summary>
		/// Checks that the rectangles over the kept cells cover each of them once and nothing else
		/// </summary>
		[Fact]
		public void CoverHoldsTheKeptCells()
		{
			WaterGrid grid = WaterGrid.For(WaterShape.Square2);
			bool[] kept = new bool[grid.Count];
			int count = 0;
			for (int i = 0; i < grid.Count; i++)
			{
				// A diagonal cut, as a wall at an angle leaves
				kept[i] = (grid.Places[i].x + grid.Places[i].y < 14);
				count += (kept[i] ? 1 : 0);
			}
			List<Rect> rectangles = grid.Cover(kept);
			float area = 0f;
			foreach (Rect rectangle in rectangles)
			{
				area += rectangle.width * rectangle.height;
			}
			Assert.Equal(count * WaterGrid.CellSize * WaterGrid.CellSize, area, 4);
			for (int i = 0; i < grid.Count; i++)
			{
				int holding = 0;
				foreach (Rect rectangle in rectangles)
				{
					holding += (rectangle.Contains(grid.Centers[i]) ? 1 : 0);
				}
				Assert.Equal((kept[i] ? 1 : 0), holding);
			}
			Assert.True(rectangles.Count <= 12);
		}

		/// <summary>
		/// Checks that which cells are left out comes back the same from the ZDO's bytes, and that none left out takes no
		/// bytes
		/// </summary>
		[Fact]
		public void PacksAndUnpacks()
		{
			bool[] removed = new bool[144];
			removed[0] = true;
			removed[9] = true;
			removed[143] = true;
			byte[] bytes = WaterGrid.Pack(removed);
			Assert.Equal(18, bytes.Length);
			Assert.Equal(removed, WaterGrid.Unpack(bytes, 144));
			Assert.Empty(WaterGrid.Pack(new bool[144]));
			Assert.Empty(WaterGrid.Pack(null));
			Assert.Null(WaterGrid.Unpack(new byte[0], 144));
			Assert.Null(WaterGrid.Unpack(bytes, 36));
		}

		/// <summary>
		/// Checks that the parts that leak are left out while another holds, that a piece with no part holding drains,
		/// and that one blocked all over holds
		/// </summary>
		[Fact]
		public void LeakingPartsAreLeftOut()
		{
			int[] group = { 0, 0, 1, -1 };
			Assert.True(WaterSeal.Decide(group, new bool[] { false, true }, out bool[] removed));
			Assert.Equal(new bool[] { false, false, true, false }, removed);
			Assert.True(WaterSeal.Decide(group, new bool[] { false, false }, out removed));
			Assert.Null(removed);
			Assert.False(WaterSeal.Decide(group, new bool[] { true, true }, out removed));
			Assert.True(WaterSeal.Decide(new int[] { -1, -1 }, new bool[0], out removed));
			Assert.Null(removed);
		}

		/// <summary>
		/// Checks that cutting a square to a triangle whose long side crosses it leaves the half on the triangle's side,
		/// and that a triangle holding the whole square leaves all of it
		/// </summary>
		[Fact]
		public void ClipsToAConvexPolygon()
		{
			List<Vector2> square = new List<Vector2> { new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(2f, 2f), new Vector2(0f, 2f) };
			List<Vector2> crossing = new List<Vector2> { new Vector2(-1f, -1f), new Vector2(3f, -1f), new Vector2(-1f, 3f) };
			List<Vector2> holding = new List<Vector2> { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(0f, 4f) };
			Assert.Equal(2f, WaterShapes.SignedArea(WaterGrid.Clip(square, crossing)), 4);
			Assert.Equal(4f, WaterShapes.SignedArea(WaterGrid.Clip(square, holding)), 4);
		}
	}
}
