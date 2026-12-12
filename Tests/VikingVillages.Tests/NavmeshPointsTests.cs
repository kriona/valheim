using Kriona.Ground;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the navmesh tiles over an area are told apart for the log - which tile a coordinate falls in, which
	/// two tiles meet at the edge nearest a point, and whether a tile has caught up with what's been built since a time - and which points on the navmesh lie under
	/// the ground
	/// </summary>
	public class NavmeshPointsTests
	{
		/// <summary>
		/// How wide the game's navmesh tiles are, in meters - Pathfinding's m_tileSize
		/// </summary>
		private const float TileSize = 32f;

		/// <summary>
		/// Checks that a coordinate falls in the tile centered on the nearest multiple of the tile's width, the way
		/// Pathfinding.GetTile has it, with a coordinate half a tile out starting the next tile
		/// </summary>
		/// <param name="coordinate">The coordinate, in meters</param>
		/// <param name="index">The tile it falls in</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(15.9f, 0)]
		[InlineData(16f, 1)]
		[InlineData(-16f, 0)]
		[InlineData(-16.1f, -1)]
		[InlineData(-1124f, -35)]
		[InlineData(-699f, -22)]
		public void CoordinateFallsInTheNearestTile(float coordinate, int index)
		{
			Assert.Equal(index, NavmeshPoints.TileIndex(coordinate, TileSize));
		}

		/// <summary>
		/// Checks that a tile the game doesn't have, or has never built, counts as never built, whatever else is said
		/// about it
		/// </summary>
		[Fact]
		public void TileNeverBuiltIsUnbuilt()
		{
			Assert.Equal(NavmeshPoints.TileState.Unbuilt, NavmeshPoints.TileStateOf(false, 50f, false, 10f));
			Assert.Equal(NavmeshPoints.TileState.Unbuilt, NavmeshPoints.TileStateOf(true, -1000f, true, 10f));
		}

		/// <summary>
		/// Checks that the tile being built now counts as building, however long ago its build started
		/// </summary>
		[Fact]
		public void TileBeingBuiltIsBuilding()
		{
			Assert.Equal(NavmeshPoints.TileState.Building, NavmeshPoints.TileStateOf(true, 5f, true, 10f));
			Assert.Equal(NavmeshPoints.TileState.Building, NavmeshPoints.TileStateOf(true, 15f, true, 10f));
		}

		/// <summary>
		/// Checks that a tile last built before the time is stale, and one built at it or after has caught up
		/// </summary>
		[Fact]
		public void TileBuiltBeforeTheTimeIsStale()
		{
			Assert.Equal(NavmeshPoints.TileState.Stale, NavmeshPoints.TileStateOf(true, 9.9f, false, 10f));
			Assert.Equal(NavmeshPoints.TileState.Current, NavmeshPoints.TileStateOf(true, 10f, false, 10f));
			Assert.Equal(NavmeshPoints.TileState.Current, NavmeshPoints.TileStateOf(true, 30f, false, 10f));
		}

		/// <summary>
		/// Checks that a point counts as under the ground only more than a meter under the terrain, like the water's
		/// surface under a house standing above the sea - and not the water's surface over a sea floor below it
		/// </summary>
		/// <param name="height">The point's height</param>
		/// <param name="ground">The terrain's height there</param>
		/// <param name="expected">Whether it's under the ground</param>
		[Theory]
		[InlineData(30f, 35.5f, true)]
		[InlineData(30f, 31.1f, true)]
		[InlineData(30f, 31f, false)]
		[InlineData(36.2f, 36f, false)]
		[InlineData(30f, 22f, false)]
		public void UnderGroundOnlyPastAMeter(float height, float ground, bool expected)
		{
			Assert.Equal(expected, NavmeshPoints.UnderGround(height, ground));
		}

		/// <summary>
		/// Checks that the tiles either side of the edge nearest a point are the point's own and the one across that
		/// edge - along x when the x edge is nearer, along z when the z edge is, and to the lower side when the point lies
		/// in the lower half of its tile - as at the corner of four tiles a viking was cut off at in Plains-15
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <param name="nearX">The column of the point's tile</param>
		/// <param name="nearZ">The row of the point's tile</param>
		/// <param name="farX">The column of the tile across the edge</param>
		/// <param name="farZ">The row of the tile across the edge</param>
		[Theory]
		[InlineData(5134.4f, 2064.1f, 160, 65, 160, 64)]
		[InlineData(5136.1f, 2064.8f, 161, 65, 160, 65)]
		[InlineData(5167.5f, 2103.5f, 161, 66, 162, 66)]
		[InlineData(5199.7f, 2160.1f, 162, 68, 162, 67)]
		[InlineData(0f, 15f, 0, 0, 0, 1)]
		[InlineData(-17.2f, 5f, -1, 0, 0, 0)]
		public void FindsTheTilesAcrossTheNearestEdge(float x, float z, int nearX, int nearZ, int farX, int farZ)
		{
			NavmeshPoints.TilesAcrossEdge(new Vector3(x, 47.4f, z), TileSize, out Vector2Int near, out Vector2Int far);
			Assert.Equal(new Vector2Int(nearX, nearZ), near);
			Assert.Equal(new Vector2Int(farX, farZ), far);
		}

		/// <summary>
		/// Checks that the tile edge nearest a point is found along x or z, whichever is nearer, on either side of the
		/// point and either side of zero - as the edge at x = -3056 Gellir's way up the Brewery's stairs crossed twice in
		/// Plains-16
		/// </summary>
		/// <param name="x">The point's x</param>
		/// <param name="z">The point's z</param>
		/// <param name="acrossX">Whether the edge is a line of constant x</param>
		/// <param name="line">The x or z the edge lies along</param>
		/// <param name="distance">How far the point is from it</param>
		[Theory]
		[InlineData(-3057f, 3270f, true, -3056f, 1f)]
		[InlineData(-3055.5f, 3270f, true, -3056f, 0.5f)]
		[InlineData(-3070f, 3245f, false, 3248f, 3f)]
		[InlineData(5135f, 2070f, true, 5136f, 1f)]
		[InlineData(0f, 15f, false, 16f, 1f)]
		public void FindsTheNearestTileEdge(float x, float z, bool acrossX, float line, float distance)
		{
			float found = NavmeshPoints.NearestTileEdge(new Vector3(x, 45f, z), TileSize, out bool foundAcrossX, out float foundLine);
			Assert.Equal(acrossX, foundAcrossX);
			Assert.Equal(line, foundLine, 3);
			Assert.Equal(distance, found, 3);
		}
	}
}
