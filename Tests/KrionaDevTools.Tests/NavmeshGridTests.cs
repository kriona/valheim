using Kriona.Ground;
using UnityEngine;
using Xunit;

namespace KrionaDevTools.Tests
{
	/// <summary>
	/// Tests the grid of navmesh points zz_navmesh draws
	/// </summary>
	public class NavmeshGridTests
	{
		/// <summary>
		/// Checks that the grid reaches the radius out from its middle on every side, with a column at its middle
		/// </summary>
		[Fact]
		public void ReachesTheRadius()
		{
			NavmeshGrid grid = new NavmeshGrid(new Vector3(100f, 30f, 200f), 2f, 0.5f);
			Assert.Equal(9, grid.Size);
			Assert.Equal(98f, grid.ColumnMiddle(0, 0, 0f).x, 3);
			Assert.Equal(198f, grid.ColumnMiddle(0, 0, 0f).z, 3);
			Assert.Equal(100f, grid.ColumnMiddle(4, 4, 0f).x, 3);
			Assert.Equal(102f, grid.ColumnMiddle(8, 8, 0f).x, 3);
			Assert.Equal(-1, grid.ColumnOf(9, 0));
			Assert.Equal(-1, grid.ColumnOf(0, -1));
		}

		/// <summary>
		/// Checks that a grid around a spot off the world's columns puts its columns on them, so two grids around
		/// different spots give the same column the same place
		/// </summary>
		[Fact]
		public void ColumnsOnTheWorlds()
		{
			NavmeshGrid grid = new NavmeshGrid(new Vector3(-3078.3f, 37f, 3288.1f), 2f, 0.5f);
			Assert.Equal(-3080.5f, grid.ColumnMiddle(0, 0, 0f).x, 3);
			Assert.Equal(3286f, grid.ColumnMiddle(0, 0, 0f).z, 3);
			Assert.Equal(new Vector2Int(-6161, 6572), grid.WorldColumn(0, 0));
			NavmeshGrid moved = new NavmeshGrid(new Vector3(-3077.4f, 37f, 3288.1f), 2f, 0.5f);
			Assert.Equal(grid.WorldColumn(4, 4), moved.WorldColumn(2, 4));
		}

		/// <summary>
		/// Checks that heights fall in bands from 0, below 0 included
		/// </summary>
		[Fact]
		public void HeightBands()
		{
			Assert.Equal(9, NavmeshGrid.Band(37.4f, 4f));
			Assert.Equal(10, NavmeshGrid.Band(40f, 4f));
			Assert.Equal(-1, NavmeshGrid.Band(-0.2f, 4f));
		}

		/// <summary>
		/// Checks that a point found within half a step of a column's middle counts as in it, and one past that doesn't
		/// </summary>
		[Fact]
		public void InColumnWithinHalfAStep()
		{
			Vector3 middle = new Vector3(10f, 5f, 10f);
			Assert.True(NavmeshGrid.InColumn(middle, new Vector3(10.2f, 3f, 9.8f), 0.5f));
			Assert.False(NavmeshGrid.InColumn(middle, new Vector3(10.3f, 5f, 10f), 0.5f));
			Assert.False(NavmeshGrid.InColumn(middle, new Vector3(10f, 5f, 9.7f), 0.5f));
		}

		/// <summary>
		/// Checks that a column keeps one point for each floor - a second found near the same height is left out, and
		/// one a floor up is kept
		/// </summary>
		[Fact]
		public void OnePointAFloor()
		{
			NavmeshGrid grid = new NavmeshGrid(Vector3.zero, 1f, 0.5f);
			Assert.True(grid.Add(1, 1, new Vector3(0f, 0.1f, 0f), 1f));
			Assert.False(grid.Add(1, 1, new Vector3(0f, 0.4f, 0f), 1f));
			Assert.True(grid.Add(1, 1, new Vector3(0f, 4.6f, 0f), 1f));
			Assert.False(grid.Add(5, 1, new Vector3(0f, 0f, 0f), 1f));
			Assert.Equal(2, grid.PointsIn(1, 1).Count);
			Assert.Empty(grid.PointsIn(0, 0));
			Assert.Empty(grid.PointsIn(-1, 0));
		}

		/// <summary>
		/// Checks that the points joined to the start are those the links reach through any number of others, both ways,
		/// and that a floor no link reaches isn't
		/// </summary>
		[Fact]
		public void JoinedThroughTheLinks()
		{
			NavmeshGrid grid = new NavmeshGrid(Vector3.zero, 1f, 0.5f);
			grid.Add(0, 0, new Vector3(-1f, 0f, -1f), 1f);
			grid.Add(1, 0, new Vector3(-0.5f, 0f, -1f), 1f);
			grid.Add(2, 0, new Vector3(0f, 0.5f, -1f), 1f);
			grid.Add(2, 0, new Vector3(0f, 4.5f, -1f), 1f);
			grid.Links.Add(new Vector2Int(1, 0));
			grid.Links.Add(new Vector2Int(1, 2));
			bool[] joined = grid.JoinedTo(0);
			Assert.Equal(new[] { true, true, true, false }, joined);
			grid.Links.Add(new Vector2Int(3, 2));
			Assert.True(grid.JoinedTo(0)[3]);
			Assert.Equal(new[] { 1, 2, 2, 1 }, grid.LinkCounts());
		}

		/// <summary>
		/// Checks that with no start nothing is joined
		/// </summary>
		[Fact]
		public void NoStartJoinsNothing()
		{
			NavmeshGrid grid = new NavmeshGrid(Vector3.zero, 1f, 0.5f);
			grid.Add(0, 0, Vector3.zero, 1f);
			Assert.Equal(new[] { false }, grid.JoinedTo(-1));
		}

		/// <summary>
		/// Checks that the tile edges within a stretch are found where the game's tiles meet, halfway between their
		/// middles at every 32 meters - like those either side of the city's Barracks
		/// </summary>
		[Fact]
		public void TileEdgesWhereTilesMeet()
		{
			Assert.Equal(new[] { -3088f }, NavmeshPoints.TileEdges(-3090f, -3066f, 32f));
			Assert.Equal(new[] { 3280f }, NavmeshPoints.TileEdges(3276f, 3300f, 32f));
			Assert.Equal(new[] { -16f, 16f }, NavmeshPoints.TileEdges(-20f, 20f, 32f));
			Assert.Empty(NavmeshPoints.TileEdges(-10f, 10f, 32f));
		}

		/// <summary>
		/// Checks that two points count as across a tile edge only when one lies past it along x or z
		/// </summary>
		[Fact]
		public void AcrossTileEdgeAlongEitherAxis()
		{
			Assert.True(NavmeshPoints.AcrossTileEdge(new Vector3(-3088.2f, 42f, 3290f), new Vector3(-3087.7f, 42f, 3290f), 32f));
			Assert.True(NavmeshPoints.AcrossTileEdge(new Vector3(-3080f, 42f, 3279.8f), new Vector3(-3080f, 42f, 3280.3f), 32f));
			Assert.False(NavmeshPoints.AcrossTileEdge(new Vector3(-3080f, 38f, 3290f), new Vector3(-3079.5f, 42f, 3290.5f), 32f));
		}

		/// <summary>
		/// Checks that a path's length is the sum of the stretches between its corners, and nothing for one corner
		/// </summary>
		[Fact]
		public void PathLengthAlongCorners()
		{
			Assert.Equal(7f, NavmeshPoints.PathLength(new[] { Vector3.zero, new Vector3(3f, 0f, 0f), new Vector3(3f, 4f, 0f) }), 3);
			Assert.Equal(0f, NavmeshPoints.PathLength(new[] { Vector3.one }), 3);
		}

		/// <summary>
		/// Checks that the nearest point is found only within the reach
		/// </summary>
		[Fact]
		public void NearestWithinReach()
		{
			NavmeshGrid grid = new NavmeshGrid(Vector3.zero, 1f, 0.5f);
			grid.Add(0, 0, new Vector3(-1f, 0f, -1f), 1f);
			grid.Add(2, 2, new Vector3(0f, 0f, 0f), 1f);
			Assert.Equal(1, grid.Nearest(new Vector3(0.3f, 0.5f, 0f), 2f));
			Assert.Equal(-1, grid.Nearest(new Vector3(5f, 0f, 5f), 2f));
		}
	}
}
