using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a house's floor is laid out for furnishing - how many cells a piece takes, which way the walls run,
	/// the cells a piece against each wall takes, where a table and its stools go, and when the house is still easy
	/// to get around
	/// </summary>
	public class VillageFurnishingTests
	{
		/// <summary>
		/// Makes a grid with every cell free and one way in
		/// </summary>
		/// <param name="columns">How many columns it has</param>
		/// <param name="rows">How many rows it has</param>
		/// <param name="entry">The cell the way in starts from</param>
		/// <returns>The grid</returns>
		private static VillageFurnishing.FloorGrid OpenGrid(int columns, int rows, Vector2Int entry)
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(columns, rows);
			grid.FreeAtStart = columns * rows;
			grid.Entries.Add(entry);
			return(grid);
		}

		/// <summary>
		/// Takes cells on a grid for one piece
		/// </summary>
		/// <param name="grid">The grid</param>
		/// <param name="cells">The piece's cells</param>
		/// <returns>The pieces laid out - just this one</returns>
		private static List<List<Vector2Int>> Lay(VillageFurnishing.FloorGrid grid, List<Vector2Int> cells)
		{
			grid.Take(cells);
			return(new List<List<Vector2Int>> { cells });
		}

		/// <summary>
		/// Makes a level normal pointing a way
		/// </summary>
		/// <param name="degrees">The way, clockwise from north, in degrees</param>
		/// <returns>The normal</returns>
		private static Vector3 Normal(float degrees)
		{
			float radians = degrees * Mathf.Deg2Rad;
			return(new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)));
		}

		/// <summary>
		/// Makes the normals of four walls at right angles
		/// </summary>
		/// <param name="degrees">How far the first wall's normal is turned from north, in degrees</param>
		/// <returns>The normals</returns>
		private static List<Vector3> SquareWalls(float degrees)
		{
			return(new List<Vector3> { Normal(degrees), Normal(degrees + 90f), Normal(degrees + 180f), Normal(degrees + 270f) });
		}

		/// <summary>
		/// Checks how many half meter cells a piece takes, a piece within 5 centimeters over a whole number of cells
		/// taking no more
		/// </summary>
		/// <param name="size">The piece's size, in meters</param>
		/// <param name="expected">How many cells it takes</param>
		[Theory]
		[InlineData(0f, 0)]
		[InlineData(0.05f, 0)]
		[InlineData(0.3f, 1)]
		[InlineData(0.5f, 1)]
		[InlineData(0.54f, 1)]
		[InlineData(0.55f, 1)]
		[InlineData(0.56f, 2)]
		[InlineData(1f, 2)]
		[InlineData(1.1f, 3)]
		[InlineData(2f, 4)]
		public void CellSpanLeavesSlack(float size, int expected)
		{
			Assert.Equal(expected, VillageFurnishing.CellSpan(size));
		}

		/// <summary>
		/// Checks the mark a cell gets on the navmesh grid - no floor and something standing on it first, then navmesh
		/// on it whatever the headroom, then free but too low, or free with the headroom and no navmesh
		/// </summary>
		/// <param name="floorless">Whether the cell has no floor</param>
		/// <param name="blocked">Whether something stands on it</param>
		/// <param name="navmesh">Whether the navmesh is on it</param>
		/// <param name="headroom">Whether it has the headroom</param>
		/// <param name="expected">The mark</param>
		[Theory]
		[InlineData(true, true, true, true, '_')]
		[InlineData(false, true, true, true, '#')]
		[InlineData(false, false, true, true, 'n')]
		[InlineData(false, false, true, false, 'n')]
		[InlineData(false, false, false, false, 'h')]
		[InlineData(false, false, false, true, '.')]
		public void NavmeshMarkShowsWhyACellIsOffTheNavmesh(bool floorless, bool blocked, bool navmesh, bool headroom, char expected)
		{
			Assert.Equal(expected, VillageFurnishing.NavmeshMark(floorless, blocked, navmesh, headroom));
		}

		/// <summary>
		/// Checks that the spots looked at around a station go all the way around it on two rings, the nearer first, level
		/// with it and within the reach a viking uses it from
		/// </summary>
		[Fact]
		public void StationRingCirclesTheStationWithinReach()
		{
			Vector3 station = new Vector3(10f, 5f, -3f);
			List<Vector3> ring = VillageFurnishing.StationRing(station);
			Assert.Equal(24, ring.Count);
			for (int i = 0; i < ring.Count; i++)
			{
				Assert.Equal(5f, ring[i].y, 3);
				Assert.Equal((i < 12) ? 0.9f : 1.4f, Vector3.Distance(station, ring[i]), 3);
				Assert.True(VillageFurnishing.WithinStationReach(station, ring[i]));
			}
			Vector3 sum = Vector3.zero;
			for (int i = 0; i < 12; i++)
			{
				sum += ring[i] - station;
			}
			Assert.True(sum.magnitude < 0.001f);
		}

		/// <summary>
		/// Checks which navmesh spots a station can be used from - near enough seen from above and on its floor, not up
		/// on the roof over it or down below it
		/// </summary>
		/// <param name="x">How far east of the station the spot is, in meters</param>
		/// <param name="y">How far above it the spot is, in meters</param>
		/// <param name="expected">Whether it can be used from there</param>
		[Theory]
		[InlineData(1f, 0f, true)]
		[InlineData(1.75f, 0f, true)]
		[InlineData(1.9f, 0f, false)]
		[InlineData(1f, 0.9f, true)]
		[InlineData(1f, 2f, false)]
		[InlineData(1f, -1.5f, false)]
		public void WithinStationReachKeepsToItsFloor(float x, float y, bool expected)
		{
			Vector3 station = new Vector3(4f, 20f, 7f);
			Assert.Equal(expected, VillageFurnishing.WithinStationReach(station, station + new Vector3(x, y, 0f)));
		}

		/// <summary>
		/// Checks that walls lined up with the world's axes run at 0, and walls turned 30 degrees either way run at that
		/// </summary>
		/// <param name="turned">How far the walls are turned, in degrees</param>
		/// <param name="expected">The way they're found to run, in degrees</param>
		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(30f, 30f)]
		[InlineData(-30f, -30f)]
		[InlineData(60f, -30f)]
		[InlineData(90f, 0f)]
		[InlineData(40f, 40f)]
		[InlineData(50f, -40f)]
		public void WallYawFoldsIntoAQuarterTurn(float turned, float expected)
		{
			Assert.Equal(expected, VillageFurnishing.WallYaw(SquareWalls(turned)), 2);
		}

		/// <summary>
		/// Checks that a village is done putting up its crafting stations only once they've been put up the first time
		/// and it has every one or has used up its 5 tries again
		/// </summary>
		/// <param name="added">Whether its stations have been put up the first time</param>
		/// <param name="retries">How many more times they've been tried</param>
		/// <param name="expected">Whether it's done</param>
		[Theory]
		[InlineData(false, 0, false)]
		[InlineData(false, 5, false)]
		[InlineData(true, 0, false)]
		[InlineData(true, 4, false)]
		[InlineData(true, 5, true)]
		public void StationsSettleOnceAllInOrTriesUsedUp(bool added, int retries, bool expected)
		{
			Assert.Equal(expected, VillageFurnishing.StationsSettled(added, retries));
		}

		/// <summary>
		/// Checks that a single wall hit gives the way it runs, folded into a quarter turn
		/// </summary>
		[Fact]
		public void WallYawFromOneWall()
		{
			Assert.Equal(20f, VillageFurnishing.WallYaw(new List<Vector3> { Normal(200f) }), 2);
		}

		/// <summary>
		/// Checks that walls a little off square are averaged
		/// </summary>
		[Fact]
		public void WallYawAveragesNearlySquareWalls()
		{
			List<Vector3> normals = new List<Vector3> { Normal(28f), Normal(122f), Normal(208f), Normal(302f) };
			Assert.Equal(30f, VillageFurnishing.WallYaw(normals), 2);
		}

		/// <summary>
		/// Checks that walls either side of the 45 degree fold average out at the fold, rather than cancelling to 0
		/// </summary>
		[Fact]
		public void WallYawAveragesAcrossTheFold()
		{
			float yaw = VillageFurnishing.WallYaw(new List<Vector3> { Normal(44f), Normal(46f) });
			Assert.Equal(45f, Mathf.Abs(yaw), 2);
		}

		/// <summary>
		/// Checks that a piece two cells wide against each wall backs onto that wall's edge of the grid, starting from
		/// the wall's left as seen facing into the house
		/// </summary>
		/// <param name="quarter">Which wall, as quarter turns from facing forward</param>
		/// <param name="firstColumn">The first cell's column</param>
		/// <param name="firstRow">The first cell's row</param>
		/// <param name="secondColumn">The second cell's column</param>
		/// <param name="secondRow">The second cell's row</param>
		[Theory]
		[InlineData(0, 1, 0, 2, 0)]
		[InlineData(1, 0, 2, 0, 1)]
		[InlineData(2, 4, 3, 3, 3)]
		[InlineData(3, 5, 1, 5, 2)]
		public void WallCellsBackOntoEachWall(int quarter, int firstColumn, int firstRow, int secondColumn, int secondRow)
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(6, 4);
			List<Vector2Int> cells = grid.WallCells(quarter, 1, 0, 2, 1);
			Assert.Equal(new[] { new Vector2Int(firstColumn, firstRow), new Vector2Int(secondColumn, secondRow) }, cells);
		}

		/// <summary>
		/// Checks that a piece a cell out from the wall and two deep leaves the wall's cells and takes the two in front
		/// </summary>
		[Fact]
		public void WallCellsStandOutByTheGap()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(6, 4);
			Assert.Equal(new[] { new Vector2Int(0, 1), new Vector2Int(0, 2) }, grid.WallCells(0, 0, 1, 1, 2));
			Assert.Equal(new[] { new Vector2Int(4, 0), new Vector2Int(3, 0) }, grid.WallCells(3, 0, 1, 1, 2));
		}

		/// <summary>
		/// Checks that cells are free only when on the grid and not taken, and free again once released
		/// </summary>
		[Fact]
		public void TakesAndReleasesCells()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 3);
			List<Vector2Int> cells = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0) };
			Assert.True(grid.AreFree(cells));
			Assert.False(grid.AreFree(new List<Vector2Int> { new Vector2Int(2, 0), new Vector2Int(3, 0) }));
			Assert.False(grid.AreFree(new List<Vector2Int> { new Vector2Int(0, -1) }));
			grid.Take(cells);
			Assert.False(grid.AreFree(new List<Vector2Int> { new Vector2Int(1, 0) }));
			Assert.False(grid.Walkable(new Vector2Int(1, 0)));
			grid.Release(cells);
			Assert.True(grid.AreFree(cells));
		}

		/// <summary>
		/// Checks that free cells have nothing keeping them from being free
		/// </summary>
		[Fact]
		public void FreeCellsHaveNoHindrance()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 3);
			Assert.Equal(VillageFurnishing.FloorGrid.Free, grid.Hindrance(new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(2, 2) }));
		}

		/// <summary>
		/// Checks that a cell off the grid counts as blocked
		/// </summary>
		[Fact]
		public void CellOffTheGridIsBlocked()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 3);
			Assert.Equal(VillageFurnishing.FloorGrid.Blocked, grid.Hindrance(new List<Vector2Int> { new Vector2Int(2, 0), new Vector2Int(3, 0) }));
		}

		/// <summary>
		/// Checks that each kind of cell that isn't free is named when it's the only one in the way
		/// </summary>
		[Theory]
		[InlineData(VillageFurnishing.FloorGrid.Blocked)]
		[InlineData(VillageFurnishing.FloorGrid.KeepClear)]
		[InlineData(VillageFurnishing.FloorGrid.Taken)]
		public void NamesTheOneCellInTheWay(byte state)
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 3);
			grid.Cells[1, 0] = state;
			Assert.Equal(state, grid.Hindrance(new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }));
		}

		/// <summary>
		/// Checks that blocked cells are named over kept clear ones, and kept clear ones over taken ones, whichever comes
		/// first
		/// </summary>
		[Fact]
		public void NamesTheLongestLastingCellInTheWay()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 1);
			grid.Cells[0, 0] = VillageFurnishing.FloorGrid.Taken;
			grid.Cells[1, 0] = VillageFurnishing.FloorGrid.KeepClear;
			grid.Cells[2, 0] = VillageFurnishing.FloorGrid.Blocked;
			List<Vector2Int> cells = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0) };
			Assert.Equal(VillageFurnishing.FloorGrid.KeepClear, grid.Hindrance(cells));
			cells.Reverse();
			Assert.Equal(VillageFurnishing.FloorGrid.KeepClear, grid.Hindrance(cells));
			cells.Add(new Vector2Int(2, 0));
			Assert.Equal(VillageFurnishing.FloorGrid.Blocked, grid.Hindrance(cells));
		}

		/// <summary>
		/// Checks that an empty floor is easy to get around
		/// </summary>
		[Fact]
		public void EmptyFloorIsRoomy()
		{
			Assert.True(OpenGrid(6, 6, new Vector2Int(1, 1)).Roomy(new List<List<Vector2Int>>()));
		}

		/// <summary>
		/// Checks that a piece walling the way in off into its corner leaves the house too cramped
		/// </summary>
		[Fact]
		public void WallingOffTheEntryIsCramped()
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(7, 7, new Vector2Int(1, 1));
			List<List<Vector2Int>> pieces = Lay(grid, new List<Vector2Int> { new Vector2Int(3, 0), new Vector2Int(3, 1), new Vector2Int(3, 2), new Vector2Int(3, 3), new Vector2Int(2, 3), new Vector2Int(1, 3), new Vector2Int(0, 3) });
			Assert.False(grid.Roomy(pieces));
		}

		/// <summary>
		/// Checks that a piece in a corner of the free floor is fine on its own, but not once another piece walls it in,
		/// though most of the floor is still free
		/// </summary>
		[Fact]
		public void WalledInPieceIsCramped()
		{
			List<Vector2Int> corner = new List<Vector2Int> { new Vector2Int(6, 6) };
			List<Vector2Int> around = new List<Vector2Int> { new Vector2Int(5, 6), new Vector2Int(5, 5), new Vector2Int(6, 5) };
			VillageFurnishing.FloorGrid alone = OpenGrid(8, 8, new Vector2Int(2, 2));
			Assert.True(alone.Roomy(Lay(alone, corner)));
			VillageFurnishing.FloorGrid walled = OpenGrid(8, 8, new Vector2Int(2, 2));
			walled.Take(corner);
			walled.Take(around);
			Assert.False(walled.Roomy(new List<List<Vector2Int>> { corner, around }));
			Assert.True(walled.Roomy(new List<List<Vector2Int>> { around }));
		}

		/// <summary>
		/// Checks that a piece is reached by a gap two cells deep out from it whose farther cell has room to stand on,
		/// and not by a gap two cells deep between it and a row of blocked cells
		/// </summary>
		[Fact]
		public void ReachableOnlyByAGapTwoCellsDeep()
		{
			List<Vector2Int> piece = new List<Vector2Int> { new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1) };
			VillageFurnishing.FloorGrid narrow = OpenGrid(5, 6, new Vector2Int(2, 3));
			narrow.Take(piece);
			for (int column = 0; column < 5; column++)
			{
				narrow.Cells[column, 4] = VillageFurnishing.FloorGrid.Blocked;
			}
			Assert.False(narrow.Reachable(piece, narrow.Reach(out int _)));
			VillageFurnishing.FloorGrid wide = OpenGrid(5, 6, new Vector2Int(2, 3));
			wide.Take(piece);
			Assert.True(wide.Reachable(piece, wide.Reach(out int _)));
		}

		/// <summary>
		/// Checks that a gap two cells deep beside a piece counts only when it can be walked to from the way in - not
		/// when a wall of blocked cells stands between them
		/// </summary>
		[Fact]
		public void GapHasToBeReached()
		{
			List<Vector2Int> piece = new List<Vector2Int> { new Vector2Int(1, 1) };
			VillageFurnishing.FloorGrid grid = OpenGrid(9, 6, new Vector2Int(6, 2));
			grid.Take(piece);
			for (int row = 0; row < 6; row++)
			{
				grid.Cells[4, row] = VillageFurnishing.FloorGrid.Blocked;
			}
			Assert.True(grid.RoomToStand(new Vector2Int(1, 3)));
			Assert.False(grid.Reachable(piece, grid.Reach(out int _)));
		}

		/// <summary>
		/// Checks that counting the floor reached from the way in counts the free cells a viking stands on or reaches
		/// across from beside them, like those along the grid's edge, but not those kept clear or past a cell with no
		/// room to stand on
		/// </summary>
		[Fact]
		public void ReachCountsFreeCells()
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(6, 3, new Vector2Int(1, 1));
			grid.Cells[2, 1] = VillageFurnishing.FloorGrid.KeepClear;
			grid.Cells[5, 1] = VillageFurnishing.FloorGrid.Blocked;
			bool[,] reached = grid.Reach(out int reachedFree);
			Assert.Equal(14, reachedFree);
			Assert.True(reached[3, 1]);
			Assert.False(reached[4, 1]);
			Assert.False(reached[3, 0]);
			Assert.True(grid.ReachedAcross(new Vector2Int(4, 1), reached));
			Assert.True(grid.ReachedAcross(new Vector2Int(0, 0), reached));
			Assert.False(grid.ReachedAcross(new Vector2Int(5, 0), reached));
			Assert.False(grid.ReachedAcross(new Vector2Int(5, 1), reached));
			Assert.Equal(16, grid.CountFree());
		}

		/// <summary>
		/// Checks that a viking has room to stand on a cell only when it and every cell around it, corners included,
		/// can be walked across, the grid's edge counting as a wall
		/// </summary>
		[Fact]
		public void RoomToStandNeedsEveryCellAround()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(5, 5);
			Assert.True(grid.RoomToStand(new Vector2Int(2, 2)));
			Assert.False(grid.RoomToStand(new Vector2Int(0, 2)));
			Assert.False(grid.RoomToStand(new Vector2Int(-1, 2)));
			grid.Cells[3, 3] = VillageFurnishing.FloorGrid.Taken;
			Assert.False(grid.RoomToStand(new Vector2Int(2, 2)));
			grid.Cells[3, 3] = VillageFurnishing.FloorGrid.KeepClear;
			Assert.True(grid.RoomToStand(new Vector2Int(2, 2)));
		}

		/// <summary>
		/// Checks that a way between two halves of the floor, through a wall of blocked cells, connects them only when
		/// it's at least three cells wide - one or two cells, up to a meter, have no room for a viking to walk through
		/// </summary>
		/// <param name="width">How many cells wide the way is</param>
		/// <param name="connects">Whether the far half is reached</param>
		[Theory]
		[InlineData(1, false)]
		[InlineData(2, false)]
		[InlineData(3, true)]
		public void WayThroughHasToBeThreeCellsWide(int width, bool connects)
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(12, 7, new Vector2Int(2, 3));
			for (int row = 0; row < 7; row++)
			{
				if (row >= 2 && row < 2 + width)
				{
					continue;
				}
				grid.Cells[5, row] = VillageFurnishing.FloorGrid.Blocked;
				grid.Cells[6, row] = VillageFurnishing.FloorGrid.Blocked;
			}
			bool[,] reached = grid.Reach(out int _);
			Assert.Equal(connects, reached[9, 3]);
			Assert.True(reached[2, 3]);
		}

		/// <summary>
		/// Checks that a bed laid alongside one already standing, leaving a gap two cells wide between them, leaves the
		/// house too cramped while the standing bed has to stay reachable - with the wall at its head and blocked cells
		/// past its foot, the gap was its only way in
		/// </summary>
		[Fact]
		public void BedAlongsideAStandingBedIsCramped()
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(10, 7, new Vector2Int(8, 3));
			List<Vector2Int> standing = new List<Vector2Int>();
			for (int row = 0; row < 4; row++)
			{
				standing.Add(new Vector2Int(0, row));
				standing.Add(new Vector2Int(1, row));
			}
			for (int row = 0; row < 7; row++)
			{
				grid.Cells[0, row] = VillageFurnishing.FloorGrid.Blocked;
				grid.Cells[1, row] = VillageFurnishing.FloorGrid.Blocked;
			}
			grid.FreeAtStart = 56;
			Assert.True(grid.Roomy(new List<List<Vector2Int>> { standing }));
			List<Vector2Int> laid = new List<Vector2Int>();
			for (int row = 0; row < 4; row++)
			{
				laid.Add(new Vector2Int(4, row));
				laid.Add(new Vector2Int(5, row));
			}
			grid.Take(laid);
			Assert.False(grid.Roomy(new List<List<Vector2Int>> { laid, standing }));
			Assert.True(grid.Roomy(new List<List<Vector2Int>> { laid }));
		}

		/// <summary>
		/// Checks that pieces can take half the free floor but no more
		/// </summary>
		[Fact]
		public void KeepsHalfTheFloorFree()
		{
			List<Vector2Int> half = new List<Vector2Int>();
			for (int column = 0; column < 6; column++)
			{
				for (int row = 4; row < 8; row++)
				{
					half.Add(new Vector2Int(column, row));
				}
			}
			VillageFurnishing.FloorGrid even = OpenGrid(6, 8, new Vector2Int(2, 1));
			Assert.True(even.Roomy(Lay(even, half)));
			List<Vector2Int> more = new List<Vector2Int>(half) { new Vector2Int(5, 3) };
			VillageFurnishing.FloorGrid over = OpenGrid(6, 8, new Vector2Int(2, 1));
			Assert.False(over.Roomy(Lay(over, more)));
		}

		/// <summary>
		/// Checks that the cells kept clear by a door can be walked across to the free floor beyond, where blocked
		/// cells can't
		/// </summary>
		[Fact]
		public void WalksAcrossCellsKeptClear()
		{
			VillageFurnishing.FloorGrid clear = OpenGrid(10, 3, new Vector2Int(1, 1));
			VillageFurnishing.FloorGrid blocked = OpenGrid(10, 3, new Vector2Int(1, 1));
			for (int row = 0; row < 3; row++)
			{
				clear.Cells[3, row] = VillageFurnishing.FloorGrid.KeepClear;
				blocked.Cells[3, row] = VillageFurnishing.FloorGrid.Blocked;
			}
			clear.FreeAtStart = 27;
			blocked.FreeAtStart = 27;
			Assert.True(clear.Roomy(new List<List<Vector2Int>>()));
			Assert.False(blocked.Roomy(new List<List<Vector2Int>>()));
		}

		/// <summary>
		/// Checks that a house with no way in from a door is entered from its middle cell, or the nearest it with room
		/// to stand on when that's blocked, or the first nearest it not blocked when no cell has room, and one with a
		/// way in already keeps it
		/// </summary>
		[Fact]
		public void EntersAtTheMiddle()
		{
			VillageFurnishing.FloorGrid open = new VillageFurnishing.FloorGrid(5, 5);
			open.EnterAtMiddle();
			Assert.Equal(new[] { new Vector2Int(2, 2) }, open.Entries);
			VillageFurnishing.FloorGrid roomy = new VillageFurnishing.FloorGrid(7, 7);
			roomy.Cells[3, 3] = VillageFurnishing.FloorGrid.Blocked;
			roomy.EnterAtMiddle();
			Assert.Equal(new[] { new Vector2Int(1, 3) }, roomy.Entries);
			VillageFurnishing.FloorGrid blocked = new VillageFurnishing.FloorGrid(5, 5);
			blocked.Cells[2, 2] = VillageFurnishing.FloorGrid.Blocked;
			blocked.EnterAtMiddle();
			Assert.Equal(new[] { new Vector2Int(1, 2) }, blocked.Entries);
			VillageFurnishing.FloorGrid entered = OpenGrid(5, 5, new Vector2Int(0, 4));
			entered.EnterAtMiddle();
			Assert.Equal(new[] { new Vector2Int(0, 4) }, entered.Entries);
		}

		/// <summary>
		/// Checks that a house blocked everywhere gets no way in
		/// </summary>
		[Fact]
		public void BlockedHouseHasNoWayIn()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(2, 2);
			for (int column = 0; column < 2; column++)
			{
				for (int row = 0; row < 2; row++)
				{
					grid.Cells[column, row] = VillageFurnishing.FloorGrid.Blocked;
				}
			}
			grid.EnterAtMiddle();
			Assert.Empty(grid.Entries);
		}

		/// <summary>
		/// Checks that a table keeps two cells from the grid's edges - a 2 by 2 table fits one spot on a 6 by 6 grid and
		/// none on a 5 by 6 one
		/// </summary>
		[Fact]
		public void TableKeepsTwoCellsFromTheWalls()
		{
			Assert.Equal(new[] { new Vector2Int(2, 2) }, new VillageFurnishing.FloorGrid(6, 6).TableSpots(2, 2));
			Assert.Empty(new VillageFurnishing.FloorGrid(5, 6).TableSpots(2, 2));
		}

		/// <summary>
		/// Checks that a table's spots are tried from the middle of the grid out
		/// </summary>
		[Fact]
		public void TableSpotsStartInTheMiddle()
		{
			List<Vector2Int> spots = new VillageFurnishing.FloorGrid(7, 7).TableSpots(1, 1);
			Assert.Equal(9, spots.Count);
			Assert.Equal(new Vector2Int(3, 3), spots[0]);
			Assert.All(spots, (Vector2Int spot) => Assert.InRange(spot.x, 2, 4));
			Assert.All(spots, (Vector2Int spot) => Assert.InRange(spot.y, 2, 4));
			Assert.Contains(spots.GetRange(5, 4), (Vector2Int spot) => spot == new Vector2Int(2, 2));
		}

		/// <summary>
		/// Checks that a table's block of cells runs from its first cell along the columns and rows
		/// </summary>
		[Fact]
		public void TableBlockCoversItsCells()
		{
			List<Vector2Int> cells = VillageFurnishing.FloorGrid.Block(new Vector2Int(1, 2), 2, 3);
			Assert.Equal(6, cells.Count);
			Assert.Contains(new Vector2Int(1, 2), cells);
			Assert.Contains(new Vector2Int(2, 4), cells);
			Assert.DoesNotContain(new Vector2Int(3, 2), cells);
			Assert.DoesNotContain(new Vector2Int(1, 5), cells);
		}

		/// <summary>
		/// Checks that a table wider than it's deep gets its stools below and above it first, at the middle of each side
		/// </summary>
		[Fact]
		public void StoolsGoAtTheLongSidesOfAWideTable()
		{
			Vector2Int[] sides = VillageFurnishing.FloorGrid.StoolSides(new Vector2Int(2, 3), 3, 2);
			Assert.Equal(new List<Vector2Int> { new Vector2Int(3, 2), new Vector2Int(3, 5), new Vector2Int(1, 4), new Vector2Int(5, 4) }, sides);
		}

		/// <summary>
		/// Checks that a table deeper than it's wide gets its stools left and right of it first
		/// </summary>
		[Fact]
		public void StoolsGoAtTheLongSidesOfADeepTable()
		{
			Vector2Int[] sides = VillageFurnishing.FloorGrid.StoolSides(new Vector2Int(2, 3), 2, 3);
			Assert.Equal(new List<Vector2Int> { new Vector2Int(1, 4), new Vector2Int(4, 4), new Vector2Int(3, 2), new Vector2Int(3, 6) }, sides);
		}

		/// <summary>
		/// Checks that a square table's stools go below and above it first
		/// </summary>
		[Fact]
		public void StoolsAroundASquareTable()
		{
			Vector2Int[] sides = VillageFurnishing.FloorGrid.StoolSides(new Vector2Int(2, 2), 2, 2);
			Assert.Equal(new List<Vector2Int> { new Vector2Int(3, 1), new Vector2Int(3, 4), new Vector2Int(1, 3), new Vector2Int(4, 3) }, sides);
		}

		/// <summary>
		/// Checks that every biome a village can be in has starter food, two different foods each
		/// </summary>
		[Fact]
		public void EveryBiomeHasStarterFood()
		{
			Assert.Equal(Kriona.Vikings.VikingGear.Biomes.Length, VillageFurnishing.StarterFoods.Length);
			foreach (string[] foods in VillageFurnishing.StarterFoods)
			{
				Assert.Equal(2, foods.Length);
				Assert.NotEqual(foods[0], foods[1]);
			}
		}

		/// <summary>
		/// Checks that every biome a village can be in but the Meadows starts with pickaxes, no more than the village
		/// keeps, its best never worse than the biome before it's
		/// </summary>
		[Fact]
		public void EveryBiomeButMeadowsHasStarterPickaxes()
		{
			string[] order = { "PickaxeAntler", "PickaxeBronze", "PickaxeIron", "PickaxeBlackMetal" };
			Assert.Equal(Kriona.Vikings.VikingGear.Biomes.Length, VillageFurnishing.StarterPickaxes.Length);
			Assert.Empty(VillageFurnishing.StarterPickaxes[0]);
			int last = 0;
			for (int i = 1; i < VillageFurnishing.StarterPickaxes.Length; i++)
			{
				string[] pickaxes = VillageFurnishing.StarterPickaxes[i];
				Assert.InRange(pickaxes.Length, 1, VillageLife.PickaxesWanted);
				int best = BestOf(pickaxes, order);
				Assert.True(best >= last, Kriona.Vikings.VikingGear.Biomes[i].Biome + "'s pickaxes are worse than the biome before it's");
				last = best;
			}
		}

		/// <summary>
		/// Checks that every biome a village can be in starts with axes, no more than the village keeps, its best never
		/// worse than the biome before it's
		/// </summary>
		[Fact]
		public void EveryBiomeHasStarterAxes()
		{
			string[] order = { "AxeStone", "AxeFlint", "AxeBronze", "AxeIron", "AxeBlackMetal" };
			Assert.Equal(Kriona.Vikings.VikingGear.Biomes.Length, VillageFurnishing.StarterAxes.Length);
			int last = 0;
			for (int i = 0; i < VillageFurnishing.StarterAxes.Length; i++)
			{
				string[] axes = VillageFurnishing.StarterAxes[i];
				Assert.InRange(axes.Length, 1, VillageLife.AxesWanted);
				int best = BestOf(axes, order);
				Assert.True(best >= last, Kriona.Vikings.VikingGear.Biomes[i].Biome + "'s axes are worse than the biome before it's");
				last = best;
			}
		}

		/// <summary>
		/// Finds the best of some tools by their place in an order, failing when one isn't in it
		/// </summary>
		/// <param name="tools">The tools' prefab names</param>
		/// <param name="order">Every tool of the kind, worst first</param>
		/// <returns>The best one's place in the order</returns>
		private static int BestOf(string[] tools, string[] order)
		{
			int best = -1;
			foreach (string tool in tools)
			{
				Assert.Contains(tool, order);
				best = System.Math.Max(best, System.Array.IndexOf(order, tool));
			}
			return(best);
		}

		/// <summary>
		/// Checks that the grid is drawn a row a line, its last row first - pieces by their marks, blocked and taken
		/// cells, the way in, free cells as stood on, reached across or not reached from the way in, and kept clear
		/// cells as reached or not
		/// </summary>
		[Fact]
		public void DrawsTheGridLastRowFirst()
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(7, 4, new Vector2Int(1, 1));
			for (int row = 0; row < 4; row++)
			{
				grid.Cells[4, row] = VillageFurnishing.FloorGrid.Blocked;
			}
			grid.Cells[1, 0] = VillageFurnishing.FloorGrid.KeepClear;
			grid.Cells[6, 0] = VillageFurnishing.FloorGrid.KeepClear;
			grid.Cells[2, 3] = VillageFurnishing.FloorGrid.Taken;
			grid.Cells[5, 3] = VillageFurnishing.FloorGrid.Taken;
			Dictionary<Vector2Int, char> marks = new Dictionary<Vector2Int, char> { { new Vector2Int(2, 3), '1' }, { new Vector2Int(4, 1), 'B' } };
			List<string> lines = grid.Draw(grid.Reach(out int _), marks);
			Assert.Equal(new List<string> { ",,1,#x,", "::::#,,", ":E.:B,,", ":+::#,-" }, lines);
		}

		/// <summary>
		/// Checks that a blocked cell with no floor is drawn apart from one something stands on
		/// </summary>
		[Fact]
		public void DrawsFloorlessCellsApart()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 1);
			grid.Cells[1, 0] = VillageFurnishing.FloorGrid.Blocked;
			grid.Cells[2, 0] = VillageFurnishing.FloorGrid.Blocked;
			grid.Floorless[2, 0] = true;
			List<string> lines = grid.Draw(grid.Reach(out int _), new Dictionary<Vector2Int, char>());
			Assert.Equal(new List<string> { ",#_" }, lines);
			Assert.Equal(1, grid.CountFloorless());
		}

		/// <summary>
		/// Checks that only cells still blocked count as having no floor
		/// </summary>
		[Fact]
		public void CountsOnlyBlockedCellsAsFloorless()
		{
			VillageFurnishing.FloorGrid grid = OpenGrid(2, 1, new Vector2Int(0, 0));
			grid.Floorless[0, 0] = true;
			grid.Floorless[1, 0] = true;
			grid.Cells[1, 0] = VillageFurnishing.FloorGrid.Blocked;
			Assert.Equal(1, grid.CountFloorless());
		}

		/// <summary>
		/// Checks what blocked a house's cells is listed with the cells with no floor first, then what stood on the
		/// most cells, and by name among those alike
		/// </summary>
		[Fact]
		public void DescribesWhatBlockedTheMostCellsFirst()
		{
			Dictionary<string, int> standing = new Dictionary<string, int> { { "wood_pole", 12 }, { "woodwall", 30 }, { "bed", 12 } };
			Assert.Equal("8 with no floor, 30 by woodwall, 12 by bed, 12 by wood_pole", VillageFurnishing.DescribeBlocked(8, standing));
		}

		/// <summary>
		/// Checks that nothing standing leaves only the cells with no floor
		/// </summary>
		[Fact]
		public void DescribesNoBlockedCells()
		{
			Assert.Equal("0 with no floor", VillageFurnishing.DescribeBlocked(0, new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks the room a piece's cells leave on each side of it - a bellows 1.76 meters wide in its 4 cells leaving
		/// 12 centimeters, and none when a piece fills its cells or runs past them
		/// </summary>
		/// <param name="cells">How many cells it takes</param>
		/// <param name="size">Its size, in meters</param>
		/// <param name="expected">The room on each side, in meters</param>
		[Theory]
		[InlineData(4, 1.76f, 0.12f)]
		[InlineData(4, 1.8f, 0.1f)]
		[InlineData(6, 3.01f, 0f)]
		[InlineData(2, 1f, 0f)]
		[InlineData(3, 1.1f, 0.2f)]
		public void SlideRoomIsHalfTheCellsLeftOver(int cells, float size, float expected)
		{
			Assert.Equal(expected, VillageFurnishing.SlideRoom(cells, size), 4);
		}

		/// <summary>
		/// Checks how far a piece slides along a wall to meet a station beside it - the room between their footprints
		/// from either side, nothing when they touch, and nothing when one stands too far out from the wall for them to
		/// meet
		/// </summary>
		[Fact]
		public void SlideToMeetIsTheRoomBetweenFootprints()
		{
			Vector2 half = new Vector2(0.88f, 0.8f);
			Vector2 station = new Vector2(0f, 0.5f);
			Vector2 stationHalf = new Vector2(0.9f, 0.5f);
			Assert.Equal(0.22f, VillageFurnishing.SlideToMeet(new Vector2(2f, 1f), half, station, stationHalf), 4);
			Assert.Equal(0.22f, VillageFurnishing.SlideToMeet(new Vector2(-2f, 1f), half, station, stationHalf), 4);
			Assert.Equal(0f, VillageFurnishing.SlideToMeet(new Vector2(1.7f, 1f), half, station, stationHalf), 4);
			Assert.Equal(0f, VillageFurnishing.SlideToMeet(new Vector2(1.5f, 1f), half, station, stationHalf), 4);
			Assert.Equal(0f, VillageFurnishing.SlideToMeet(new Vector2(2f, 2f), half, station, stationHalf), 4);
		}

		/// <summary>
		/// Works out how far a forge's bellows end from the forge when laid out in the four cells beside it along the
		/// wall, once slid to meet the forge and backed up in their cells - the forge 1.8 by 1 meters in 4x2 cells, the
		/// bellows 1.76 by 1.59 meters in 4x4 cells, their footprint sitting 0.057 meters off their origin, toward their
		/// left
		/// </summary>
		/// <param name="side">1 for the bellows on the forge's right, -1 on its left</param>
		/// <param name="forgeGap">How many cells out from the wall the forge stands</param>
		/// <param name="bellowsGap">How many cells out from the wall the bellows stand</param>
		/// <returns>The distance between their origins, in meters</returns>
		private static float BellowsFromForge(float side, int forgeGap, int bellowsGap)
		{
			// Along the wall and out from it, in meters from the grid's edge, the forge's cells' middle at its origin
			Vector2 forge = new Vector2(0f, (forgeGap + 1) * 0.5f);
			float offset = -0.0572f;
			Vector2 cells = new Vector2(side * 2f, (bellowsGap + 2) * 0.5f);
			Vector2 bellows = new Vector2(cells.x - offset, cells.y);
			float meet = VillageFurnishing.SlideToMeet(cells, new Vector2(1.7606f / 2f, 1.5946f / 2f), forge, new Vector2(0.9f, 0.5f));
			bellows.x -= side * Mathf.Min(meet, VillageFurnishing.SlideRoom(4, 1.7606f) + 0.5f);
			bellows.y -= Mathf.Min(VillageFurnishing.SlideRoom(4, 1.5946f), bellows.y - forge.y);
			return(Vector2.Distance(bellows, forge));
		}

		/// <summary>
		/// Checks that a forge's bellows laid out beside it along the wall, as many cells out from it as the forge -
		/// one, or two to clear a roof's low eaves - end within their 1.9 meters of the forge on either side
		/// </summary>
		/// <param name="side">1 for the bellows on the forge's right, -1 on its left</param>
		/// <param name="gap">How many cells out from the wall the forge and the bellows stand</param>
		[Theory]
		[InlineData(1f, 1)]
		[InlineData(-1f, 1)]
		[InlineData(1f, 2)]
		[InlineData(-1f, 2)]
		public void BellowsReachTheForgeFromEitherSide(float side, int gap)
		{
			Assert.InRange(BellowsFromForge(side, gap, gap), 0f, 1.9f);
		}

		/// <summary>
		/// Checks what stood in the way of the spots tried for a piece is listed in brackets, what stood in the way of
		/// the most first and by name among those alike
		/// </summary>
		[Fact]
		public void DescribesWhatStoodInTheWayTheMostFirst()
		{
			Dictionary<string, int> inTheWay = new Dictionary<string, int> { { "bed", 1 }, { "wood_roof_45", 3 }, { "VikingPC", 1 } };
			Assert.Equal(" (3 by wood_roof_45, 1 by VikingPC, 1 by bed)", VillageFurnishing.DescribeInTheWay(inTheWay));
		}

		/// <summary>
		/// Checks that nothing standing in the way adds nothing
		/// </summary>
		[Fact]
		public void DescribesNothingInTheWay()
		{
			Assert.Equal("", VillageFurnishing.DescribeInTheWay(new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that wide wall and roof pieces count as a house's wall, and so does wide ground or anything else that
		/// isn't a piece
		/// </summary>
		/// <param name="isPiece">Whether it's a building piece</param>
		/// <param name="category">Its piece's category</param>
		[Theory]
		[InlineData(true, Piece.PieceCategory.BuildingWorkbench)]
		[InlineData(true, Piece.PieceCategory.BuildingStonecutter)]
		[InlineData(false, Piece.PieceCategory.Misc)]
		public void WideBuildingCountsAsWall(bool isPiece, Piece.PieceCategory category)
		{
			Assert.True(VillageFurnishing.CountsAsWall(isPiece, category, false, 2f));
		}

		/// <summary>
		/// Checks that what stands in a house against its wall - a workbench or its upgrade, a bed or table, or a chest
		/// even when it isn't a piece - never counts as the wall, however wide
		/// </summary>
		/// <param name="isPiece">Whether it's a building piece</param>
		/// <param name="category">Its piece's category</param>
		/// <param name="isContainer">Whether it's a container</param>
		[Theory]
		[InlineData(true, Piece.PieceCategory.Crafting, false)]
		[InlineData(true, Piece.PieceCategory.Furniture, false)]
		[InlineData(true, Piece.PieceCategory.Furniture, true)]
		[InlineData(false, Piece.PieceCategory.Misc, true)]
		public void FurnishingNeverCountsAsWall(bool isPiece, Piece.PieceCategory category, bool isContainer)
		{
			Assert.True(VillageFurnishing.IsFurnishing(isPiece, category, isContainer));
			Assert.False(VillageFurnishing.CountsAsWall(isPiece, category, isContainer, 3f));
		}

		/// <summary>
		/// Checks that something narrower than a meter across the ray, like a post, isn't a wall even when it's a wall
		/// piece
		/// </summary>
		[Fact]
		public void NarrowPieceIsNotAWall()
		{
			Assert.False(VillageFurnishing.CountsAsWall(true, Piece.PieceCategory.BuildingWorkbench, false, 0.4f));
			Assert.True(VillageFurnishing.CountsAsWall(true, Piece.PieceCategory.BuildingWorkbench, false, 1f));
		}

		/// <summary>
		/// Checks that a ray out of a house's middle through its doorway stops at the door's plane - straight at it, with
		/// the door facing either way, and from above the floor
		/// </summary>
		/// <param name="facingX">Which way the door faces along x</param>
		/// <param name="fromY">How high the ray starts</param>
		[Theory]
		[InlineData(1f, 1f)]
		[InlineData(-1f, 1f)]
		[InlineData(1f, 0f)]
		public void RayThroughDoorwayStopsAtDoor(float facingX, float fromY)
		{
			bool crosses = VillageFurnishing.DoorwayDistance(new Vector3(0f, fromY, 0f), new Vector3(1f, 0f, 0f), new Vector3(4f, 0.9f, 0f), new Vector3(facingX, 0f, 0f), 1f, 8f, out float distance);
			Assert.True(crosses);
			Assert.Equal(4f, distance, 4);
		}

		/// <summary>
		/// Checks that a ray crossing a door's plane at a slant is measured along the ray, and crosses the doorway while
		/// it's within the half width of the door's middle
		/// </summary>
		[Fact]
		public void SlantedRayCrossesDoorwayAlongTheRay()
		{
			Vector3 direction = new Vector3(1f, 0f, 0.2f).normalized;
			bool crosses = VillageFurnishing.DoorwayDistance(Vector3.zero, direction, new Vector3(4f, 0f, 0f), Vector3.right, 1f, 8f, out float distance);
			Assert.True(crosses);
			Assert.Equal(4f / direction.x, distance, 4);
		}

		/// <summary>
		/// Checks that a ray passing the door's plane farther from its middle than the half width doesn't cross the
		/// doorway
		/// </summary>
		[Fact]
		public void RayPastTheDoorwayDoesNotCrossIt()
		{
			Assert.False(VillageFurnishing.DoorwayDistance(new Vector3(0f, 0f, 1.5f), Vector3.right, new Vector3(4f, 0f, 0f), Vector3.right, 1f, 8f, out float _));
		}

		/// <summary>
		/// Checks that a door behind the ray, one beyond its reach and one whose plane the ray runs along never stop it
		/// </summary>
		[Fact]
		public void DoorBehindOutOfReachOrAlongTheRayDoesNotStopIt()
		{
			Assert.False(VillageFurnishing.DoorwayDistance(Vector3.zero, Vector3.right, new Vector3(-4f, 0f, 0f), Vector3.right, 1f, 8f, out float _));
			Assert.False(VillageFurnishing.DoorwayDistance(Vector3.zero, Vector3.right, new Vector3(9f, 0f, 0f), Vector3.right, 1f, 8f, out float _));
			Assert.False(VillageFurnishing.DoorwayDistance(Vector3.zero, Vector3.right, new Vector3(4f, 0f, 0f), Vector3.forward, 1f, 8f, out float _));
		}

		/// <summary>
		/// Checks that the lane in from a door takes in the point the vikings cross it from and the room around it,
		/// leaving out what's beside it, past its depth, outside the house or at another height
		/// </summary>
		[Fact]
		public void DoorLaneRunsStraightIntoTheHouse()
		{
			Vector3 door = new Vector3(4f, 0f, 0f);
			Vector3 middle = Vector3.zero;
			Assert.True(VillageFurnishing.InDoorLane(new Vector3(4f - VikingDoors.StepOut, 0f, 0f), door, Vector3.right, middle));
			Assert.True(VillageFurnishing.InDoorLane(new Vector3(2.1f, 0f, 0.5f), door, Vector3.right, middle));
			Assert.True(VillageFurnishing.InDoorLane(new Vector3(2.8f, 3f, 0f), door, Vector3.right, middle));
			Assert.False(VillageFurnishing.InDoorLane(new Vector3(2.8f, 0f, 0.9f), door, Vector3.right, middle));
			Assert.False(VillageFurnishing.InDoorLane(new Vector3(1.7f, 0f, 0f), door, Vector3.right, middle));
			Assert.False(VillageFurnishing.InDoorLane(new Vector3(5f, 0f, 0f), door, Vector3.right, middle));
		}

		/// <summary>
		/// Checks that the lane runs into the house whichever way the door faces
		/// </summary>
		[Fact]
		public void DoorLaneRunsTowardTheHouseMiddle()
		{
			Vector3 door = new Vector3(4f, 0f, 0f);
			Assert.True(VillageFurnishing.InDoorLane(new Vector3(2.8f, 0f, 0f), door, Vector3.left, Vector3.zero));
			Assert.False(VillageFurnishing.InDoorLane(new Vector3(5.2f, 0f, 0f), door, Vector3.left, Vector3.zero));
		}

		/// <summary>
		/// Checks that the point just inside a door lies StepOut from it on the house's side, on the house's floor,
		/// whichever way the door faces
		/// </summary>
		[Fact]
		public void DoorInsideIsStepOutTowardTheHouse()
		{
			Vector3 door = new Vector3(4f, 0.9f, 0f);
			Vector3 middle = new Vector3(0f, 0.2f, 0f);
			Vector3 inside = new Vector3(4f - VikingDoors.StepOut, 0.2f, 0f);
			Assert.True(Vector3.Distance(VillageFurnishing.DoorInside(door, Vector3.right, middle), inside) < 0.001f);
			Assert.True(Vector3.Distance(VillageFurnishing.DoorInside(door, Vector3.left, middle), inside) < 0.001f);
		}

		/// <summary>
		/// Checks that a level line through a box crosses it, and one passing beside it, over it or stopping short of it
		/// doesn't
		/// </summary>
		[Fact]
		public void LineCrossesBoxOnlyThroughIt()
		{
			Vector3 center = new Vector3(0f, 1f, 0f);
			Vector3 half = new Vector3(1f, 1f, 0.25f);
			Assert.True(VillageFurnishing.CrossesBox(new Vector3(0f, 1.6f, -3f), new Vector3(0f, 1.6f, 3f), center, half, Vector3.right, Vector3.forward));
			Assert.False(VillageFurnishing.CrossesBox(new Vector3(1.5f, 1.6f, -3f), new Vector3(1.5f, 1.6f, 3f), center, half, Vector3.right, Vector3.forward));
			Assert.False(VillageFurnishing.CrossesBox(new Vector3(0f, 2.2f, -3f), new Vector3(0f, 2.2f, 3f), center, half, Vector3.right, Vector3.forward));
			Assert.False(VillageFurnishing.CrossesBox(new Vector3(0f, 1.6f, -3f), new Vector3(0f, 1.6f, -0.5f), center, half, Vector3.right, Vector3.forward));
		}

		/// <summary>
		/// Checks a box turned 23 degrees, like the tanning rack laid out in the Mountain village Setrathwaite's house at
		/// (2026, 205, 2460) across the view from its door to a bed - a line through its middle crosses it, and so does
		/// one through it just inside its end, but one just past its end doesn't
		/// </summary>
		[Fact]
		public void LineCrossesTurnedBox()
		{
			Vector3 right = Normal(113f);
			Vector3 forward = Normal(23f);
			Vector3 half = new Vector3(1f, 1f, 0.25f);
			Assert.True(VillageFurnishing.CrossesBox(new Vector3(-3f, 1f, 0f) + forward * 0.1f, new Vector3(3f, 1f, 0f) + forward * 0.1f, Vector3.up, half, right, forward));
			Vector3 inside = right * 0.9f + Vector3.up;
			Assert.True(VillageFurnishing.CrossesBox(inside - forward * 3f, inside + forward * 3f, Vector3.up, half, right, forward));
			Vector3 past = right * 1.1f + Vector3.up;
			Assert.False(VillageFurnishing.CrossesBox(past - forward * 3f, past + forward * 3f, Vector3.up, half, right, forward));
		}

		/// <summary>
		/// Makes the floor of a house 15 cells across and 12 deep, its first and last rows a wall, with a door facing
		/// out of its right side at the middle - laid out the way the Plains village Frostfjord's house at (2886, 50, 1105)
		/// was - with the door's lane kept clear and noted as where the way in starts
		/// </summary>
		/// <param name="lane">Set to the cells of the door's lane</param>
		/// <returns>The grid</returns>
		private static VillageFurnishing.FloorGrid HouseWithSideDoor(out List<Vector2Int> lane)
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(15, 12);
			Vector3 door = new Vector3(4f, 0f, 0f);
			lane = new List<Vector2Int>();
			for (int column = 0; column < grid.Columns; column++)
			{
				for (int row = 0; row < grid.Rows; row++)
				{
					if (row == 0 || row == grid.Rows - 1)
					{
						grid.Cells[column, row] = VillageFurnishing.FloorGrid.Blocked;
						continue;
					}
					grid.FreeAtStart++;
					Vector3 point = new Vector3(-3.5f + column * 0.5f, 0f, -2.75f + row * 0.5f);
					if (VillageFurnishing.InDoorLane(point, door, Vector3.right, Vector3.zero))
					{
						grid.Cells[column, row] = VillageFurnishing.FloorGrid.KeepClear;
						grid.FreeAtStart--;
						lane.Add(new Vector2Int(column, row));
					}
				}
			}
			Assert.True(grid.EnterByDoor(lane, new List<Vector2Int>()));
			return(grid);
		}

		/// <summary>
		/// Checks that the table that stood across Frostfjord's house door, pinning the vikings stepping through it
		/// against its corner, takes cells kept clear by the door's lane, while a table farther in doesn't
		/// </summary>
		[Fact]
		public void TableCannotStandInTheDoorLane()
		{
			VillageFurnishing.FloorGrid grid = HouseWithSideDoor(out List<Vector2Int> lane);
			Assert.Contains(new Vector2Int(12, 5), lane);
			Assert.Equal(VillageFurnishing.FloorGrid.KeepClear, grid.Hindrance(VillageFurnishing.FloorGrid.Block(new Vector2Int(10, 2), 3, 5)));
			Assert.Equal(VillageFurnishing.FloorGrid.Free, grid.Hindrance(VillageFurnishing.FloorGrid.Block(new Vector2Int(6, 2), 3, 5)));
		}

		/// <summary>
		/// Checks that a piece cutting the door's lane off from the rest of the house leaves the pieces past it out of
		/// reach, since the way in starts from the lane rather than any cell near the door
		/// </summary>
		[Fact]
		public void PieceCuttingOffTheDoorLaneLeavesTheHouseUnreached()
		{
			VillageFurnishing.FloorGrid grid = HouseWithSideDoor(out List<Vector2Int> _);
			List<Vector2Int> across = VillageFurnishing.FloorGrid.Block(new Vector2Int(10, 1), 1, 10);
			List<Vector2Int> beyond = VillageFurnishing.FloorGrid.Block(new Vector2Int(2, 5), 2, 2);
			grid.Take(beyond);
			Assert.True(grid.Roomy(new List<List<Vector2Int>> { beyond }));
			grid.Take(across);
			Assert.False(grid.Roomy(new List<List<Vector2Int>> { beyond, across }));
		}

		/// <summary>
		/// Checks that a door whose lane has no cell with room to stand on has the way in start from the cells near it
		/// </summary>
		[Fact]
		public void CrampedDoorLaneEntersFromNearTheDoor()
		{
			VillageFurnishing.FloorGrid grid = new VillageFurnishing.FloorGrid(3, 3);
			List<Vector2Int> lane = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(0, 1) };
			List<Vector2Int> near = new List<Vector2Int> { new Vector2Int(1, 1) };
			Assert.False(grid.EnterByDoor(lane, near));
			Assert.Equal(near, grid.Entries);
		}
	}
}
