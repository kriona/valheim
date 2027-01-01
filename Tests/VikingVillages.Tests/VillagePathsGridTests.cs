using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the grid a village's paths are found on - which cell a point is in, how the ground is smoothed and
	/// flattened, how a path finds its way between what stands in it, and where it crosses water and on what bridges
	/// </summary>
	public class VillagePathsGridTests
	{
		/// <summary>
		/// The water's height in the tests, the height of the dry ground, and of the ground under water, in meters
		/// </summary>
		private const float Water = 0f;
		private const float Dry = 1f;
		private const float Wet = -1f;

		/// <summary>
		/// Makes a grid of ground from 0 to a size east and north, a cell a meter
		/// </summary>
		/// <param name="size">How far it reaches each way, in meters</param>
		/// <param name="height">The ground's height at each place east and north</param>
		/// <returns>The grid</returns>
		private static VillagePaths.Grid Ground(int size, System.Func<float, float, float> height)
		{
			return(new VillagePaths.Grid(Vector3.zero, new Vector3(size, 0f, size), Water, (Vector3 point) => height(point.x, point.z)) { FencedIn = (Vector3 point) => false });
		}

		/// <summary>
		/// Makes flat dry ground
		/// </summary>
		/// <param name="size">How far it reaches each way, in meters</param>
		/// <returns>The grid</returns>
		private static VillagePaths.Grid Flat(int size)
		{
			return(Ground(size, (float x, float z) => Dry));
		}

		/// <summary>
		/// Makes the ground's height with a river running north to south across it
		/// </summary>
		/// <param name="fromX">The river's west edge, the first cell in the water</param>
		/// <param name="toX">Its east edge, the last cell in the water</param>
		/// <returns>The ground's height at each place east and north</returns>
		private static System.Func<float, float, float> River(float fromX, float toX)
		{
			return((float x, float z) => ((x >= fromX && x <= toX) ? Wet : Dry));
		}

		/// <summary>
		/// Makes a path east along a row of cells, on the ground
		/// </summary>
		/// <param name="height">The ground's height at each place east and north</param>
		/// <param name="fromX">Where it starts east</param>
		/// <param name="toX">Where it ends east</param>
		/// <param name="z">The row's place north</param>
		/// <returns>The path's points</returns>
		private static List<Vector3> Row(System.Func<float, float, float> height, int fromX, int toX, float z)
		{
			List<Vector3> path = new List<Vector3>();
			for (int x = fromX; x <= toX; x++)
			{
				path.Add(new Vector3(x, height(x, z), z));
			}
			return(path);
		}

		/// <summary>
		/// Finds the cheapest way across a grid between two cells
		/// </summary>
		/// <param name="grid">The grid</param>
		/// <param name="fromX">The cell it starts at's place east</param>
		/// <param name="fromZ">Its place north</param>
		/// <param name="toX">The cell it ends at's place east</param>
		/// <param name="toZ">Its place north</param>
		/// <param name="forced">True to step through what's in the way</param>
		/// <returns>The way's points, or null when there's none</returns>
		private static List<Vector3> Search(VillagePaths.Grid grid, int fromX, int fromZ, int toX, int toZ, bool forced)
		{
			return(grid.Search(grid.Cell(new Vector3(fromX, 0f, fromZ)), grid.Cell(new Vector3(toX, 0f, toZ)), forced));
		}

		/// <summary>
		/// Checks that a point is in a cell
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="x">The cell's place east</param>
		/// <param name="z">Its place north</param>
		private static void AssertAt(Vector3 point, float x, float z)
		{
			Assert.Equal(x, point.x, 3);
			Assert.Equal(z, point.z, 3);
		}

		/// <summary>
		/// Makes something a path steers around standing in a single cell
		/// </summary>
		/// <param name="x">Its place east</param>
		/// <param name="z">Its place north</param>
		/// <returns>The object</returns>
		private static VillagePaths.Blocker Post(float x, float z)
		{
			return(new VillagePaths.Blocker { Center = new Vector3(x, 0f, z), Radius = 0.4f, Kind = VillagePaths.Kind.Avoid });
		}

		/// <summary>
		/// Checks that a point is in the cell nearest it, wherever it is up or down
		/// </summary>
		[Fact]
		public void FindsTheCellAPointIsIn()
		{
			VillagePaths.Grid grid = Flat(4);
			Assert.Equal(0, grid.Cell(new Vector3(0f, 0f, 0f)));
			Assert.Equal(8, grid.Cell(new Vector3(3f, 0f, 1f)));
			Assert.Equal(8, grid.Cell(new Vector3(3.4f, 50f, 1.4f)));
			Assert.Equal(24, grid.Cell(new Vector3(4f, 0f, 4f)));
			Assert.Equal(0, grid.Cell(new Vector3(-0.4f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that a point off the grid is in no cell
		/// </summary>
		[Fact]
		public void FindsNoCellOffTheGrid()
		{
			VillagePaths.Grid grid = Flat(4);
			Assert.Equal(-1, grid.Cell(new Vector3(-1f, 0f, 2f)));
			Assert.Equal(-1, grid.Cell(new Vector3(-0.6f, 0f, 0f)));
			Assert.Equal(-1, grid.Cell(new Vector3(4.6f, 0f, 0f)));
			Assert.Equal(-1, grid.Cell(new Vector3(2f, 0f, 5f)));
			Assert.Equal(-1, grid.Cell(new Vector3(0f, 0f, -3f)));
		}

		/// <summary>
		/// Checks that the cells sit on whole meters, starting at or before the area's lowest corner and reaching to or
		/// past its highest
		/// </summary>
		[Fact]
		public void PutsTheCellsOnWholeMeters()
		{
			VillagePaths.Grid grid = new VillagePaths.Grid(new Vector3(0.7f, 0f, -0.3f), new Vector3(3.2f, 0f, 2.2f), Water, (Vector3 point) => Dry);
			Assert.Equal(0, grid.Cell(new Vector3(0f, 0f, -1f)));
			Assert.Equal(24, grid.Cell(new Vector3(4f, 0f, 3f)));
			Assert.Equal(-1, grid.Cell(new Vector3(5f, 0f, 3f)));
			Assert.Equal(-1, grid.Cell(new Vector3(0f, 0f, -2f)));
		}

		/// <summary>
		/// Checks how strongly a spot is flattened from 10 meters out to 20 - fully inside, not at all outside, half
		/// way at the middle and easing in and out between
		/// </summary>
		/// <param name="distance">How far the spot is, in meters</param>
		/// <param name="expected">How strongly it's flattened</param>
		[Theory]
		[InlineData(0f, 1f)]
		[InlineData(5f, 1f)]
		[InlineData(10f, 1f)]
		[InlineData(12.5f, 0.84375f)]
		[InlineData(15f, 0.5f)]
		[InlineData(17.5f, 0.15625f)]
		[InlineData(20f, 0f)]
		[InlineData(30f, 0f)]
		public void FadesTheFlattening(float distance, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.Falloff(distance, 10f, 20f), 4);
		}

		/// <summary>
		/// Checks that flattening never lowers dry ground into the water - it stops half a meter above it, leaves ground
		/// already that low where it is, and still raises ground and lowers high ground as it would
		/// </summary>
		[Theory]
		[InlineData(32f, -1f, 30f, -1f)]
		[InlineData(31f, -1f, 30f, -0.5f)]
		[InlineData(30.6f, -3f, 30f, -0.1f)]
		[InlineData(30.3f, -1f, 30f, 0f)]
		[InlineData(29f, -1f, 30f, 0f)]
		[InlineData(29f, 2f, 30f, 2f)]
		[InlineData(30.3f, 0.5f, 30f, 0.5f)]
		[InlineData(40f, -3f, 30f, -3f)]
		public void KeepsFlattenedGroundAboveWater(float height, float change, float water, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.AboveWater(height, change, water), 4);
		}

		/// <summary>
		/// Checks that a swamp village's ground is raised to half a meter above the water, by the share it's raised by,
		/// by no more than 3 meters, and that ground already high enough or not raised at all is left alone
		/// </summary>
		[Theory]
		[InlineData(29f, 1f, 30f, 1.5f)]
		[InlineData(30f, 1f, 30f, 0.5f)]
		[InlineData(29f, 0.5f, 30f, 0.75f)]
		[InlineData(25f, 1f, 30f, 3f)]
		[InlineData(30.5f, 1f, 30f, 0f)]
		[InlineData(31f, 1f, 30f, 0f)]
		[InlineData(29f, 0f, 30f, 0f)]
		[InlineData(29f, 2f, 30f, 1.5f)]
		public void RaisesSwampGroundOutOfWater(float height, float weight, float water, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.RaisedOutOfWater(height, weight, water), 4);
		}

		/// <summary>
		/// Checks that fully raised ground near enough the water ends up dry, at half a meter above it
		/// </summary>
		[Fact]
		public void FullyRaisedGroundIsDry()
		{
			for (float height = 27.5f; height < 30.5f; height += 0.25f)
			{
				Assert.Equal(30.5f, height + VillagePaths.Grid.RaisedOutOfWater(height, 1f, 30f), 3);
			}
		}

		/// <summary>
		/// Checks that flattened ground that was dry never ends up under the water, whatever the change
		/// </summary>
		[Fact]
		public void FlattenedDryGroundStaysDry()
		{
			for (float height = 30.5f; height <= 34f; height += 0.25f)
			{
				for (float change = -3f; change <= 3f; change += 0.25f)
				{
					Assert.True(height + VillagePaths.Grid.AboveWater(height, change, 30f) >= 30.5f - 0.0001f, "Lowered " + height + " by " + change + " into the water");
				}
			}
		}

		/// <summary>
		/// Checks that the ground in front of a door is moved no farther than climbs or drops to the doorstep at 0.3
		/// meters a meter, that a change toward the doorstep is kept, and that ground flattening doesn't move stays
		/// where it is
		/// </summary>
		/// <param name="height">The cell's height before flattening</param>
		/// <param name="change">How far flattening moves it</param>
		/// <param name="doorstep">The height of the ground at the door</param>
		/// <param name="distance">How far the cell is from the door</param>
		/// <param name="expected">How far it's moved</param>
		[Theory]
		[InlineData(0f, 3f, 0f, 5f, 1.5f)]
		[InlineData(3f, -3f, 3f, 2f, -0.6f)]
		[InlineData(0f, 0.5f, 2f, 1f, 0.5f)]
		[InlineData(2f, 0f, 0f, 1f, 0f)]
		[InlineData(5f, -2f, 0f, 4f, -2f)]
		[InlineData(0f, 1f, 0f, 10f, 1f)]
		public void EasesTheGroundToADoor(float height, float change, float doorstep, float distance, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.EasedToDoor(height, change, doorstep, distance), 4);
		}

		/// <summary>
		/// Checks that the ground within a meter of a ground floor is level with its top, and past that is moved only as
		/// far as banks it back to the ground at half a meter a meter, ground already within that staying where it is
		/// </summary>
		/// <param name="ground">The ground's height</param>
		/// <param name="outside">How far out from the floor's edge it is</param>
		/// <param name="expected">Its height once fitted to a floor whose top is at 10</param>
		[Theory]
		[InlineData(7f, 0.5f, 10f)]
		[InlineData(13f, 1f, 10f)]
		[InlineData(7f, 2f, 9.5f)]
		[InlineData(14f, 3f, 11f)]
		[InlineData(10.5f, 3f, 10.5f)]
		public void BanksTheGroundToAFloor(float ground, float outside, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.FittedToFloor(ground, 10f, outside), 4);
		}

		/// <summary>
		/// Checks that the ground in front of a door climbs or drops to its floor at a quarter of a meter a meter past the
		/// leveled ground, within a meter and a half of the door's middle, banking back to the ground at half a meter a
		/// meter past that to the side
		/// </summary>
		/// <param name="ground">The ground's height</param>
		/// <param name="forward">How far out in front of the door it is</param>
		/// <param name="lateral">How far to the side of the door's middle it is</param>
		/// <param name="expected">Its height once fitted to a door whose floor's top is at 10</param>
		[Theory]
		[InlineData(6f, 1f, 0f, 10f)]
		[InlineData(6f, 5f, 0f, 9f)]
		[InlineData(14f, 9f, 1.5f, 12f)]
		[InlineData(6f, 5f, 2.5f, 8.5f)]
		[InlineData(9.5f, 5f, 0f, 9.5f)]
		public void RampsTheGroundToADoor(float ground, float forward, float lateral, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.FittedToDoor(ground, 10f, forward, lateral), 4);
		}

		/// <summary>
		/// Checks that the cells rounded off are the bank cells that moved and the bank cells beside them, never a cell
		/// off the banks
		/// </summary>
		[Fact]
		public void RoundsOffTheBankCellsThatMovedAndTheirNeighbors()
		{
			// A row of five cells: level with a floor, then three on the bank, the middle one moved, then one left alone
			float[] before = { 10f, 5f, 5f, 5f, 5f };
			float[] after = { 10f, 5f, 7f, 5f, 5f };
			bool[] sloped = { false, true, true, true, false };
			bool[] soften = VillagePaths.Grid.SlopesMoved(before, after, sloped, 5, 1);
			Assert.Equal(new[] { false, true, true, true, false }, soften);
			Assert.All(VillagePaths.Grid.SlopesMoved(before, before, sloped, 5, 1), (bool cell) => Assert.False(cell));
		}

		/// <summary>
		/// Checks that rounding off sets each cell picked to the average of itself and its neighbors, leaving the cells
		/// not picked as they are and not counting the cells under a floor
		/// </summary>
		[Fact]
		public void RoundsOffACreaseByItsNeighbors()
		{
			float[] heights = { 10f, 10f, 4f, 4f };
			bool[] soften = { false, true, true, false };
			bool[] leftOut = { false, false, false, false };
			VillagePaths.Grid.SoftenCreases(heights, soften, leftOut, 4, 1, 1);
			Assert.Equal(new[] { 10f, 8f, 6f, 4f }, heights);
			// A cell under a floor at 0 isn't counted, so the crease beside it keeps to the cells around it
			float[] beside = { 0f, 10f, 4f };
			VillagePaths.Grid.SoftenCreases(beside, new[] { false, true, false }, new[] { true, false, false }, 3, 1, 1);
			Assert.Equal(7f, beside[1], 4);
		}

		/// <summary>
		/// Checks that the ground within a meter of a raised building's footprint is kept between its stilts' feet and
		/// its floor, and past that is moved only as far as banks it back to the ground at half a meter a meter, ground
		/// already within that staying where it is
		/// </summary>
		/// <param name="ground">The ground's height</param>
		/// <param name="outside">How far out from the footprint it is</param>
		/// <param name="expected">Its height once fitted to a building whose ground is kept from 10 to 11.5</param>
		[Theory]
		[InlineData(7f, 0f, 10f)]
		[InlineData(14f, 1f, 11.5f)]
		[InlineData(10.7f, 0.5f, 10.7f)]
		[InlineData(7f, 2f, 9.5f)]
		[InlineData(14f, 3f, 12.5f)]
		[InlineData(9.5f, 2f, 9.5f)]
		public void BanksTheGroundToRaisedStilts(float ground, float outside, float expected)
		{
			Assert.Equal(expected, VillagePaths.Grid.FittedToRaised(ground, 10f, 11.5f, outside), 4);
		}

		/// <summary>
		/// Checks that the ground under a raised building standing over a pond is raised to just over its stilts' feet,
		/// out to RaisedLevelMargin past its footprint, so it's no longer water, and that the ground under a hill beside
		/// it is lowered under its floor, while ground already between the two is left where it stands
		/// </summary>
		[Fact]
		public void FitsTheGroundUnderARaisedBuilding()
		{
			// A pond 4 meters deep west of x 26, a hill 3 meters up east of x 34, and dry ground a meter up between
			System.Func<float, float, float> height = (float x, float z) => ((x < 26f) ? -4f : ((x > 34f) ? 3f : 1f));
			VillagePaths.Grid grid = Ground(60, height);
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(30f, 0f, 30f), Half = new Vector2(6f, 6f) };
			List<VillagePaths.RaisedGround> raised = new List<VillagePaths.RaisedGround> { new VillagePaths.RaisedGround { House = house, Low = 0.6f, High = 2f } };
			Assert.True(grid.FitToRaised(raised, new List<VillagePaths.Blocker>()) > 0);
			float edge = 6f + VillagePaths.RaisedLevelMargin;
			Assert.Equal(4.6f, Change(grid, 30f - edge, 30f), 4);
			Assert.Equal(4.6f, Change(grid, 25f, 30f), 4);
			Assert.Equal(0f, Change(grid, 30f, 30f), 4);
			Assert.Equal(-1f, Change(grid, 35f, 30f), 4);
			Assert.Equal(-1f, Change(grid, 30f + edge, 30f), 4);
			// Banking down half a meter a meter past the margin, back into the pond
			Assert.Equal(4.1f, Change(grid, 30f - edge - 1f, 30f), 4);
			Assert.Equal(0f, Change(grid, 30f - edge - 10f, 30f), 4);
			// The raised ground is a path's to cross, and the pond past the bank still water to bridge
			Assert.NotNull(grid.Search(grid.Cell(new Vector3(30f - edge, 0f, 30f)), grid.Cell(new Vector3(30f, 0f, 30f)), false));
			Assert.Null(grid.Search(grid.Cell(new Vector3(30f - edge - 10f, 0f, 30f)), grid.Cell(new Vector3(30f, 0f, 30f)), false));
		}

		/// <summary>
		/// Checks that the open ground inside a turned building's footprint lies where the ground meets its floors, not at
		/// the top of a thick stone floor, and that no point of the ground around it stands up from the next like a spike
		/// </summary>
		/// <param name="yaw">Which way the building's turned</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(22.5f)]
		[InlineData(45f)]
		[InlineData(67.5f)]
		public void LeavesNoSpikesAroundAStoneFlooredBuilding(float yaw)
		{
			System.Func<float, float, float> height = (float x, float z) => 10f + (x - 30f) * 0.2f;
			VillagePaths.Grid grid = Ground(60, height);
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(30f, 10f, 30f), Half = new Vector2(6f, 5f), Yaw = yaw };
			VillagePaths.GroundFloor floor = new VillagePaths.GroundFloor { Bounds = new Bounds(new Vector3(30f, 10.4f, 30f), new Vector3(2f, 1f, 2f)), House = house, Level = 10f };
			grid.FitToFloors(new List<VillagePaths.GroundFloor> { floor }, new List<VillagePaths.FloorDoor>(), new List<VillagePaths.Blocker>());
			for (int x = 15; x <= 45; x++)
			{
				for (int z = 15; z <= 45; z++)
				{
					if (Village.InHouse(house, new Vector3(x, 0f, z), 0f))
					{
						Assert.Equal(10f, height(x, z) + Change(grid, x, z), 3);
					}
				}
			}
			Assert.InRange(SteepestStep(grid, height), 0f, VillagePaths.FloorBankSlope * 1.5f);
		}

		/// <summary>
		/// Checks that the ground of a field turned at an angle on a hillside is level all across, and banks back to the
		/// hillside past its edges rather than ending in a jagged step
		/// </summary>
		/// <param name="yaw">Which way the field's turned</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(22.5f)]
		[InlineData(45f)]
		[InlineData(100f)]
		public void BanksTheGroundAroundAField(float yaw)
		{
			System.Func<float, float, float> height = (float x, float z) => 20f + (x - 40f) * 0.25f;
			VillagePaths.Grid grid = Ground(80, height);
			VillagePaths.House field = FarmFields.LeveledGround(new Vector3(40f, 20f, 40f), yaw, new Vector2(4f, 8f));
			Assert.True(grid.FitToPlots(new List<VillagePaths.House> { field }, new List<VillagePaths.Blocker>()) > 0);
			float level = height(40f, 40f) + Change(grid, 40f, 40f);
			Assert.InRange(level, 19.8f, 20.2f);
			for (int x = 25; x <= 55; x++)
			{
				for (int z = 25; z <= 55; z++)
				{
					if (Village.InHouse(field, new Vector3(x, 0f, z), 0f))
					{
						Assert.Equal(level, height(x, z) + Change(grid, x, z), 3);
					}
				}
			}
			Assert.InRange(SteepestStep(grid, height), 0f, VillagePaths.FloorBankSlope * 1.5f);
			// The hillside well past the banks stays as it was
			Assert.Equal(0f, Change(grid, 5f, 5f), 4);
		}

		/// <summary>
		/// Checks that on bumpy ground, once it's reshaped by what the grid moves, each of several plots is already flat
		/// all across, to within the least the reshaping moves
		/// </summary>
		/// <param name="yaw">Which way the first plot's turned</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(22.5f)]
		[InlineData(45f)]
		[InlineData(100f)]
		public void LeavesPlotsFlatOnBumpyGround(float yaw)
		{
			System.Func<float, float, float> height = (float x, float z) => 20f + Mathf.Sin(x * 0.7f) * 0.6f + Mathf.Cos(z * 0.45f) * 0.8f + x * 0.05f;
			VillagePaths.Grid grid = Ground(80, height);
			List<VillagePaths.House> plots = new List<VillagePaths.House>
			{
				FarmFields.LeveledGround(new Vector3(25f, 20f, 25f), yaw, new Vector2(4f, 8f)),
				FarmFields.LeveledGround(new Vector3(52f, 20f, 25f), yaw + 30f, new Vector2(4f, 4f)),
				FarmFields.LeveledGround(new Vector3(40.4f, 20f, 55.7f), yaw - 70f, new Vector2(6f, 6f))
			};
			Assert.True(grid.FitToPlots(plots, new List<VillagePaths.Blocker>()) > 0);
			foreach (VillagePaths.House plot in plots)
			{
				float lowest = float.MaxValue;
				float highest = float.MinValue;
				for (int x = 0; x < 80; x++)
				{
					for (int z = 0; z < 80; z++)
					{
						if (!Village.InHouse(plot, new Vector3(x, 0f, z), 0f))
						{
							continue;
						}
						float change = Change(grid, x, z);
						float ground = height(x, z) + ((Mathf.Abs(change) < VillagePaths.MinFlatten) ? 0f : change);
						lowest = Mathf.Min(lowest, ground);
						highest = Mathf.Max(highest, ground);
					}
				}
				// Each cell is within MinFlatten of the plot's level, either side of it
				Assert.InRange(highest - lowest, 0f, VillagePaths.MinFlatten * 2f);
			}
		}

		/// <summary>
		/// Checks that banking the ground to a field beside a building leaves the building's ground where its floors set it
		/// </summary>
		[Fact]
		public void KeepsABuildingsGroundBesideAField()
		{
			VillagePaths.Grid grid = Ground(60, (float x, float z) => 10f);
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(20f, 11f, 30f), Half = new Vector2(4f, 4f) };
			VillagePaths.GroundFloor floor = new VillagePaths.GroundFloor { Bounds = new Bounds(new Vector3(20f, 11f, 30f), new Vector3(2f, 0.1f, 2f)), House = house, Level = 11f };
			grid.FitToFloors(new List<VillagePaths.GroundFloor> { floor }, new List<VillagePaths.FloorDoor>(), new List<VillagePaths.Blocker>());
			grid.FitToPlots(new List<VillagePaths.House> { FarmFields.LeveledGround(new Vector3(31f, 10f, 30f), 0f, new Vector2(4f, 4f)) }, new List<VillagePaths.Blocker>());
			Assert.Equal(1f, Change(grid, 24f, 30f), 4);
			Assert.Equal(0f, Change(grid, 27f, 30f), 4);
		}

		/// <summary>
		/// A square floor 2 meters across turned at an angle, which measures how far a spot is from it by its own shape
		/// rather than by colliders, and counts how often it's measured
		/// </summary>
		private class TurnedFloor : VillagePaths.GroundFloor
		{
			/// <summary>
			/// The floor as a house's footprint, and how many times it's been measured to
			/// </summary>
			private readonly VillagePaths.House shape;
			public int Measured;

			/// <summary>
			/// Lays a floor in a building
			/// </summary>
			/// <param name="house">The building, which the floor's turned with</param>
			/// <param name="across">How far across the building the floor's middle is, in meters</param>
			/// <param name="along">How far along it the floor's middle is, in meters</param>
			/// <param name="level">The height the ground meets it at</param>
			public TurnedFloor(VillagePaths.House house, float across, float along, float level)
			{
				Vector3 center = VillageBarrels.HouseWorld(house, new Vector2(across, along));
				float yaw = house.Yaw * Mathf.Deg2Rad;
				float size = 2f * (Mathf.Abs(Mathf.Cos(yaw)) + Mathf.Abs(Mathf.Sin(yaw)));
				shape = new VillagePaths.House { Center = center, Half = new Vector2(1f, 1f), Yaw = house.Yaw };
				Bounds = new Bounds(new Vector3(center.x, level, center.z), new Vector3(size, 0.1f, size));
				House = house;
				Level = level;
			}

			/// <summary>
			/// Gets how far a spot lies outside the floor, counting the measurement
			/// </summary>
			/// <param name="point">The spot</param>
			/// <returns>The distance, in meters, or 0 under the floor</returns>
			public override float Outside(Vector3 point)
			{
				Measured++;
				Vector2 local = Village.HouseLocal(shape, point);
				float x = Mathf.Max(0f, Mathf.Abs(local.x) - shape.Half.x);
				float y = Mathf.Max(0f, Mathf.Abs(local.y) - shape.Half.y);
				return(Mathf.Sqrt(x * x + y * y));
			}
		}

		/// <summary>
		/// Checks that fitting the ground to a village's buildings moves every cell exactly as far as measuring every
		/// floor within reach of it does (see FittedByEveryFloor), while measuring far fewer
		/// </summary>
		/// <param name="seed">Which layout of buildings, floors and ground</param>
		/// <param name="hills">How far the ground rises and falls, in meters</param>
		/// <param name="mixed">True for the buildings' floors to come in a mixed order rather than building by building</param>
		[Theory]
		[InlineData(1, 0.3f, false)]
		[InlineData(2, 1f, false)]
		[InlineData(3, 2.5f, false)]
		[InlineData(4, 5f, false)]
		[InlineData(5, 1f, true)]
		[InlineData(6, 5f, true)]
		public void FitsTheGroundAsMeasuringEveryFloorDoes(int seed, float hills, bool mixed)
		{
			const int size = 88;
			System.Random random = new System.Random(seed);
			// As far out as a village can stand, where positions are rounded the most
			Vector3 corner = new Vector3(-9400f, 0f, 3700f);
			float phase = (float)random.NextDouble() * 6f;
			System.Func<Vector3, float> height = (Vector3 point) => 40f + hills * (Mathf.Sin((point.x - corner.x) / 11f + phase) + Mathf.Cos((point.z - corner.z) / 9f));
			float[] yaws = { 0f, 22.5f, 45f, 100f, 187f };
			List<TurnedFloor> floors = new List<TurnedFloor>();
			List<VillagePaths.FloorDoor> doors = new List<VillagePaths.FloorDoor>();
			foreach (Vector2 middle in new[] { new Vector2(31f, 28f), new Vector2(58f, 30f), new Vector2(55f, 57f), new Vector2(30f, 60f) })
			{
				float level = 40f + ((float)random.NextDouble() - 0.5f) * 3f;
				VillagePaths.House house = new VillagePaths.House { Center = corner + new Vector3(middle.x, level, middle.y), Half = new Vector2(5.5f, 7.5f), Yaw = yaws[random.Next(yaws.Length)] };
				for (int across = -3; across <= 3; across += 2)
				{
					for (int along = -5; along <= 5; along += 2)
					{
						// Some floors lie a little higher than the rest, as a stone floor beside wooden ones does
						floors.Add(new TurnedFloor(house, across, along, level + ((random.Next(4) == 0) ? 0.05f : 0f)));
					}
				}
				Vector3 doorway = VillageBarrels.HouseWorld(house, new Vector2(1f, 6f));
				doors.Add(new VillagePaths.FloorDoor { Position = new Vector3(doorway.x, level, doorway.z), Out = (VillageBarrels.HouseWorld(house, new Vector2(1f, 7f)) - doorway).normalized });
			}
			if (mixed)
			{
				for (int i = floors.Count - 1; i > 0; i--)
				{
					int other = random.Next(i + 1);
					(floors[i], floors[other]) = (floors[other], floors[i]);
				}
			}
			float[] expected = FittedByEveryFloor(corner, size, height, floors, doors);
			int every = 0;
			foreach (TurnedFloor floor in floors)
			{
				every += floor.Measured;
				floor.Measured = 0;
			}
			VillagePaths.Grid grid = new VillagePaths.Grid(corner, corner + new Vector3(size - 1, 0f, size - 1), Water, height);
			int moved = grid.FitToFloors(floors.ConvertAll((TurnedFloor floor) => (VillagePaths.GroundFloor)floor), doors, new List<VillagePaths.Blocker>());
			int measured = 0;
			foreach (TurnedFloor floor in floors)
			{
				measured += floor.Measured;
			}
			int expectedMoved = 0;
			for (int i = 0; i < expected.Length; i++)
			{
				Assert.True(grid.TryGetChange(corner + new Vector3(i % size, 0f, i / size), out float change));
				Assert.True(expected[i] == change, "Cell " + (i % size) + ", " + (i / size) + " moved " + change.ToString("R") + " rather than " + expected[i].ToString("R"));
				expectedMoved += ((expected[i] != 0f) ? 1 : 0);
			}
			Assert.True(expectedMoved > 100, "Only " + expectedMoved + " cells moved");
			Assert.Equal(expectedMoved, moved);
			Assert.True(measured * 5 < every, "Measured " + measured + " times, against " + every + " measuring every floor");
		}

		/// <summary>
		/// Works out how far fitting the ground to a village's buildings moves each cell (see Grid.FitToFloors) by
		/// measuring every floor within reach of it, with no other building pieces around
		/// </summary>
		/// <param name="corner">The ground's lowest corner</param>
		/// <param name="size">How many cells it has each way</param>
		/// <param name="ground">The ground's height at a point</param>
		/// <param name="floors">The buildings' ground floors</param>
		/// <param name="doors">Their doors to the outside</param>
		/// <returns>How far each cell moves, in meters</returns>
		private static float[] FittedByEveryFloor(Vector3 corner, int size, System.Func<Vector3, float> ground, List<TurnedFloor> floors, List<VillagePaths.FloorDoor> doors)
		{
			float bankReach = VillagePaths.FloorLevelMargin + VillagePaths.TerrainChangeMost / VillagePaths.FloorBankSlope;
			float doorReach = VillagePaths.FloorLevelMargin + VillagePaths.TerrainChangeMost / VillagePaths.DoorRampSlope;
			List<VillagePaths.House> buildings = new List<VillagePaths.House>();
			foreach (TurnedFloor floor in floors)
			{
				if (!buildings.Exists((VillagePaths.House building) => building.Center == floor.House.Center))
				{
					buildings.Add(floor.House);
				}
			}
			float[] heights = new float[size * size];
			float[] fitted = new float[size * size];
			bool[] sloped = new bool[size * size];
			bool[] underFloor = new bool[size * size];
			float[] outside = new float[floors.Count];
			for (int i = 0; i < heights.Length; i++)
			{
				Vector3 point = corner + new Vector3(i % size, 0f, i / size);
				heights[i] = ground(point);
				fitted[i] = heights[i];
				float level = float.MaxValue;
				for (int f = 0; f < floors.Count && !underFloor[i]; f++)
				{
					outside[f] = (floors[f].Near(point, bankReach) ? floors[f].Outside(point) : float.MaxValue);
					underFloor[i] = (outside[f] <= VillagePaths.UnderTolerance);
					if (outside[f] <= VillagePaths.FloorLevelMargin)
					{
						level = Mathf.Min(level, floors[f].Level);
					}
				}
				if (underFloor[i])
				{
					continue;
				}
				if (level == float.MaxValue)
				{
					foreach (VillagePaths.House building in buildings)
					{
						if (Village.InHouse(building, point, 0f))
						{
							level = Mathf.Min(level, NearestLevel(floors, outside, building));
						}
					}
				}
				if (level < float.MaxValue)
				{
					fitted[i] = level;
					continue;
				}
				sloped[i] = true;
				float height = heights[i];
				foreach (VillagePaths.FloorDoor door in doors)
				{
					Vector3 offset = point - door.Position;
					float forward = offset.x * door.Out.x + offset.z * door.Out.z;
					if (forward >= 0f && forward <= doorReach)
					{
						height = VillagePaths.Grid.FittedToDoor(height, door.Position.y, forward, Mathf.Abs(offset.z * door.Out.x - offset.x * door.Out.z));
					}
				}
				for (int f = 0; f < floors.Count; f++)
				{
					if (outside[f] < bankReach)
					{
						height = VillagePaths.Grid.FittedToFloor(height, floors[f].Level, outside[f]);
					}
				}
				foreach (VillagePaths.House building in buildings)
				{
					float beyond = -Village.HouseDepth(building, point) + VillagePaths.FloorLevelMargin;
					if (beyond < bankReach)
					{
						height = VillagePaths.Grid.FittedToFloor(height, NearestLevel(floors, outside, building), beyond);
					}
				}
				fitted[i] = height;
			}
			VillagePaths.Grid.SoftenCreases(fitted, VillagePaths.Grid.SlopesMoved(heights, fitted, sloped, size, size), underFloor, size, size, VillagePaths.CreasePasses);
			float[] changes = new float[heights.Length];
			for (int i = 0; i < heights.Length; i++)
			{
				float change = fitted[i] - heights[i];
				changes[i] = ((Mathf.Abs(change) < VillagePaths.MinFlatten) ? 0f : change);
			}
			return(changes);
		}

		/// <summary>
		/// Gets the height the ground meets the floor of a building nearest a spot at, the first when several are as near
		/// </summary>
		/// <param name="floors">The floors of every building</param>
		/// <param name="outside">How far outside each floor the spot is</param>
		/// <param name="building">The building</param>
		/// <returns>The height</returns>
		private static float NearestLevel(List<TurnedFloor> floors, float[] outside, VillagePaths.House building)
		{
			int nearest = -1;
			for (int f = 0; f < floors.Count; f++)
			{
				if (floors[f].House.Center == building.Center && (nearest < 0 || outside[f] < outside[nearest]))
				{
					nearest = f;
				}
			}
			return(floors[nearest].Level);
		}

		/// <summary>
		/// Checks that the columns of ground points found between two coordinates are the ones checking each point finds,
		/// across edges on, just past and between the points, in zones either side of the world's middle
		/// </summary>
		/// <param name="middle">The zone's middle, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(64f)]
		[InlineData(-64f)]
		[InlineData(9408f)]
		[InlineData(-9408f)]
		public void FindsThePointsBetweenTwoCoordinates(float middle)
		{
			for (float from = -40f; from <= 40f; from += 0.25f)
			{
				foreach (float width in new[] { 0f, 0.5f, 1f, 2.75f, 6f, 90f })
				{
					float low = middle + from - VillagePaths.UnderTolerance;
					float high = middle + from + width + VillagePaths.UnderTolerance;
					List<int> expected = new List<int>();
					for (int i = 0; i < 65; i++)
					{
						float point = middle + (i - 32) * 1f;
						if (point >= low && point <= high)
						{
							expected.Add(i);
						}
					}
					Assert.Equal(expected.Count > 0, GroundRules.PointSpan(low, high, middle, 32, 1f, 65, out int first, out int last));
					List<int> found = new List<int>();
					for (int i = first; i <= last; i++)
					{
						found.Add(i);
					}
					Assert.Equal(expected, found);
				}
			}
		}

		/// <summary>
		/// Checks that the ground under floors is leveled to exactly the heights checking every floor at every point of
		/// each zone finds, for overlapping floors of several turned buildings standing across the corner where four zones
		/// meet, while measuring far fewer
		/// </summary>
		/// <param name="cornerX">Where the zones' corner is east, in meters</param>
		/// <param name="cornerZ">Where it is north, in meters</param>
		[Theory]
		[InlineData(32f, 32f)]
		[InlineData(-32f, -32f)]
		[InlineData(-9376f, 3744f)]
		public void LevelsUnderFloorsAsCheckingEveryPointDoes(float cornerX, float cornerZ)
		{
			System.Random random = new System.Random(7);
			List<TurnedFloor> floors = new List<TurnedFloor>();
			foreach (float yaw in new[] { 0f, 22.5f, 45f, 100f })
			{
				float level = 40f + (float)random.NextDouble() * 2f;
				// The first building stands on the corner and lined up with the world, so its floors' edges lie on points
				Vector3 center = new Vector3(cornerX, level, cornerZ) + ((yaw == 0f) ? Vector3.zero : new Vector3(random.Next(-6, 7), 0f, random.Next(-6, 7)));
				VillagePaths.House house = new VillagePaths.House { Center = center, Half = new Vector2(5.5f, 7.5f), Yaw = yaw };
				for (int across = -3; across <= 3; across += 2)
				{
					for (int along = -5; along <= 5; along += 2)
					{
						floors.Add(new TurnedFloor(house, across, along, level + ((random.Next(4) == 0) ? 0.05f : 0f)) { RoomUnder = (yaw == 45f), Under = level - 1f });
					}
				}
			}
			List<VillagePaths.GroundFloor> grounds = floors.ConvertAll((TurnedFloor floor) => (VillagePaths.GroundFloor)floor);
			int measured = 0;
			int points = 0;
			// The heights at each point of the world, from every zone it's in
			Dictionary<Vector2, float> shared = new Dictionary<Vector2, float>();
			int seams = 0;
			foreach (Vector2 side in new[] { new Vector2(-32f, -32f), new Vector2(32f, -32f), new Vector2(-32f, 32f), new Vector2(32f, 32f) })
			{
				Vector3 zone = new Vector3(cornerX + side.x, 0f, cornerZ + side.y);
				floors.ForEach((TurnedFloor floor) => floor.Measured = 0);
				Dictionary<int, float> targets = VillagePaths.UnderFloorTargets(grounds, zone, 32, 1f, 65);
				floors.ForEach((TurnedFloor floor) => measured += floor.Measured);
				Dictionary<int, float> expected = new Dictionary<int, float>();
				for (int i = 0; i < 65; i++)
				{
					for (int j = 0; j < 65; j++)
					{
						Vector3 vertex = zone + new Vector3((j - 32) * 1f, 0f, (i - 32) * 1f);
						foreach (TurnedFloor floor in floors)
						{
							if (!floor.Near(vertex, VillagePaths.UnderTolerance) || floor.Outside(vertex) > VillagePaths.UnderTolerance)
							{
								continue;
							}
							float target = (floor.RoomUnder ? floor.Under : floor.Bounds.min.y + Mathf.Min(VillagePaths.GroundIntoFloor, floor.Bounds.size.y / 2f)) - zone.y;
							int index = i * 65 + j;
							expected[index] = (expected.TryGetValue(index, out float had) ? Mathf.Min(had, target) : target);
						}
					}
				}
				Assert.NotEmpty(expected);
				Assert.Equal(expected.Count, targets.Count);
				foreach (KeyValuePair<int, float> point in expected)
				{
					Assert.True(targets.TryGetValue(point.Key, out float target) && target == point.Value, "Point " + point.Key + " isn't leveled to " + point.Value.ToString("R"));
					Vector2 spot = new Vector2(zone.x + point.Key % 65 - 32f, zone.z + point.Key / 65 - 32f);
					if (shared.TryGetValue(spot, out float other))
					{
						Assert.Equal(other, target);
						seams++;
					}
					shared[spot] = target;
				}
				points += 65 * 65;
			}
			Assert.True(seams > 0, "No points on the zones' shared edges");
			Assert.True(measured * 5 < points, "Measured " + measured + " times for " + points + " points");
		}

		/// <summary>
		/// Finds the most the ground rises or drops from one point to the next, east or north, once it's fitted
		/// </summary>
		/// <param name="grid">The grid, over 15 to 60 meters each way</param>
		/// <param name="height">The ground's height before it was fitted</param>
		/// <returns>The step, in meters</returns>
		private static float SteepestStep(VillagePaths.Grid grid, System.Func<float, float, float> height)
		{
			float most = 0f;
			for (int x = 10; x < 59; x++)
			{
				for (int z = 10; z < 59; z++)
				{
					float here = height(x, z) + Change(grid, x, z);
					most = Mathf.Max(most, Mathf.Abs(height(x + 1, z) + Change(grid, x + 1, z) - here), Mathf.Abs(height(x, z + 1) + Change(grid, x, z + 1) - here));
				}
			}
			return(most);
		}

		/// <summary>
		/// Gets how far the ground at a spot was moved
		/// </summary>
		/// <param name="grid">The grid</param>
		/// <param name="x">The spot's place east</param>
		/// <param name="z">Its place north</param>
		/// <returns>How far it moved, in meters</returns>
		private static float Change(VillagePaths.Grid grid, float x, float z)
		{
			Assert.True(grid.TryGetChange(new Vector3(x, 0f, z), out float change));
			return(change);
		}

		/// <summary>
		/// Checks that flattening the ground around a house standing in a hollow leaves the ground in front of its door
		/// climbing no steeper than DoorSlope, where it would climb steeper with no door
		/// </summary>
		[Fact]
		public void EasesAHollowHousesDoorway()
		{
			Assert.True(HollowDoorwaySteepest(true) <= VillagePaths.DoorSlope + 0.0001f, "Too steep in front of the door");
			Assert.True(HollowDoorwaySteepest(false) > VillagePaths.DoorSlope, "Not steep enough with no door to show the easing");
		}

		/// <summary>
		/// Flattens the ground around a house standing at the bottom of a hollow 12 meters across and 6 deep, its door
		/// 4 meters east of its middle, and finds the steepest the ground climbs from the doorstep to the cells east of
		/// the door in the hollow
		/// </summary>
		/// <param name="door">True for the house to have its door</param>
		/// <returns>The steepest climb, as meters of rise for each meter out from the door</returns>
		private static float HollowDoorwaySteepest(bool door)
		{
			Vector3 middle = new Vector3(30f, 0f, 30f);
			System.Func<float, float, float> height = (float x, float z) => ((Utils.DistanceXZ(new Vector3(x, 0f, z), middle) <= 12f) ? 10f : 16f);
			VillagePaths.Grid grid = Ground(60, height);
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(30f, 10f, 30f), HalfSize = 4f, Doors = new List<Vector3>() };
			if (door)
			{
				house.Doors.Add(new Vector3(34f, 11f, 30f));
			}
			List<VillagePaths.Blocker> blockers = new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = house.Center, Radius = 4f, Kind = VillagePaths.Kind.Avoid, Structure = true } };
			grid.Flatten(middle, new List<VillagePaths.House> { house }, blockers);
			float steepest = 0f;
			for (int x = 35; x <= 41; x++)
			{
				Assert.True(grid.TryGetChange(new Vector3(x, 0f, 30f), out float change));
				steepest = Mathf.Max(steepest, change / (x - 34f));
			}
			return(steepest);
		}

		/// <summary>
		/// Checks that the flattening only ever weakens farther out
		/// </summary>
		[Fact]
		public void WeakensTheFlatteningFartherOut()
		{
			float last = 1f;
			for (float distance = 0f; distance <= 25f; distance += 0.1f)
			{
				float weight = VillagePaths.Grid.Falloff(distance, 10f, 20f);
				Assert.True(weight <= last, "Stronger at " + distance);
				Assert.InRange(weight, 0f, 1f);
				last = weight;
			}
		}

		/// <summary>
		/// Checks that smoothing ground of one height leaves it at that height, out to any reach
		/// </summary>
		[Fact]
		public void KeepsLevelGroundLevel()
		{
			VillagePaths.Grid grid = Flat(9);
			float[] values = new float[100];
			for (int i = 0; i < values.Length; i++)
			{
				values[i] = 3.5f;
			}
			foreach (int reach in new[] { 0, 1, 3, 20 })
			{
				Assert.All(grid.Blur(values, reach), (float value) => Assert.Equal(3.5f, value, 4));
			}
		}

		/// <summary>
		/// Checks that smoothing spreads a spike evenly over the cells around it, averaging only the cells on the grid
		/// at its edges
		/// </summary>
		[Fact]
		public void SpreadsASpikeOverTheCellsAround()
		{
			VillagePaths.Grid grid = Flat(4);
			float[] middle = new float[25];
			middle[12] = 9f;
			float[] blurred = grid.Blur(middle, 1);
			Assert.Equal(1f, blurred[12], 4);
			Assert.Equal(1f, blurred[6], 4);
			Assert.Equal(1f, blurred[7], 4);
			Assert.Equal(0f, blurred[2], 4);
			Assert.Equal(0f, blurred[0], 4);
			Assert.Equal(0f, blurred[24], 4);
			float[] corner = new float[25];
			corner[0] = 9f;
			blurred = grid.Blur(corner, 1);
			Assert.Equal(2.25f, blurred[0], 4);
			Assert.Equal(1.5f, blurred[1], 4);
			Assert.Equal(1f, blurred[6], 4);
			Assert.Equal(0f, blurred[12], 4);
		}

		/// <summary>
		/// Checks that a way across flat open ground runs straight, cell by cell on the ground
		/// </summary>
		[Fact]
		public void RunsStraightAcrossOpenGround()
		{
			List<Vector3> path = Search(Flat(10), 1, 5, 9, 5, false);
			Assert.NotNull(path);
			Assert.Equal(9, path.Count);
			for (int i = 0; i < path.Count; i++)
			{
				AssertAt(path[i], 1 + i, 5);
				Assert.Equal(Dry, path[i].y, 3);
			}
		}

		/// <summary>
		/// Checks that a way across open ground cuts straight across on the diagonal
		/// </summary>
		[Fact]
		public void CutsAcrossOnTheDiagonal()
		{
			List<Vector3> path = Search(Flat(10), 0, 0, 3, 3, false);
			Assert.NotNull(path);
			Assert.Equal(4, path.Count);
			for (int i = 0; i < path.Count; i++)
			{
				AssertAt(path[i], i, i);
			}
		}

		/// <summary>
		/// Checks that a way goes around the end of a wall rather than through it
		/// </summary>
		[Fact]
		public void GoesAroundAWall()
		{
			VillagePaths.Grid grid = Flat(10);
			List<VillagePaths.Blocker> wall = new List<VillagePaths.Blocker>();
			for (int z = 0; z <= 8; z++)
			{
				wall.Add(Post(5f, z));
			}
			grid.Mark(wall);
			List<Vector3> path = Search(grid, 2, 2, 8, 2, false);
			Assert.NotNull(path);
			AssertAt(path[0], 2, 2);
			AssertAt(path[path.Count - 1], 8, 2);
			Assert.All(path, (Vector3 point) => Assert.False(Mathf.RoundToInt(point.x) == 5 && point.z < 8.5f, "Through the wall at " + point.x + ", " + point.z));
			Assert.Contains(path, (Vector3 point) => point.z > 8.5f);
		}

		/// <summary>
		/// Checks that a way doesn't step diagonally past the corner of a cell it can't step into
		/// </summary>
		[Fact]
		public void DoesntCutACorner()
		{
			VillagePaths.Grid grid = Ground(10, (float x, float z) => ((x == 5f && z == 4f) ? Wet : Dry));
			List<Vector3> path = Search(grid, 4, 4, 5, 5, false);
			Assert.NotNull(path);
			Assert.Equal(3, path.Count);
			AssertAt(path[0], 4, 4);
			AssertAt(path[1], 4, 5);
			AssertAt(path[2], 5, 5);
		}

		/// <summary>
		/// Checks that there's no way out of a ring of water no bridge crosses, unless the way is forced through it,
		/// when it crosses the ring once
		/// </summary>
		[Fact]
		public void ForcesTheOnlyWayOutOfARing()
		{
			VillagePaths.Grid grid = Ground(10, (float x, float z) => ((Mathf.Max(Mathf.Abs(x - 5f), Mathf.Abs(z - 5f)) == 2f) ? Wet : Dry));
			Assert.Null(Search(grid, 5, 5, 9, 9, false));
			List<Vector3> forced = Search(grid, 5, 5, 9, 9, true);
			Assert.NotNull(forced);
			AssertAt(forced[0], 5, 5);
			AssertAt(forced[forced.Count - 1], 9, 9);
			Assert.Single(forced, (Vector3 point) => point.y < Water);
		}

		/// <summary>
		/// Checks that a river is only crossed once the water a bridge can span is noted, and that water too far from
		/// either bank to bridge stays shut
		/// </summary>
		[Fact]
		public void CrossesOnlyWaterABridgeSpans()
		{
			VillagePaths.Grid narrow = Ground(10, River(4f, 6f));
			Assert.Null(Search(narrow, 1, 5, 9, 5, false));
			narrow.MarkBridgeable();
			Assert.NotNull(Search(narrow, 1, 5, 9, 5, false));
			VillagePaths.Grid wide = Ground(30, River(5f, 24f));
			wide.MarkBridgeable();
			Assert.Null(Search(wide, 1, 15, 29, 15, false));
		}

		/// <summary>
		/// Checks that dry ground that burns is kept out of like water - no way across it until the stretch a bridge can
		/// span is noted, and then one bridge from bank to bank
		/// </summary>
		[Fact]
		public void CrossesLavaOnlyOnABridge()
		{
			System.Func<Vector3, bool> lava = (Vector3 point) => (point.x >= 4f && point.x <= 6f && point.y == Dry);
			VillagePaths.Grid grid = new VillagePaths.Grid(Vector3.zero, new Vector3(10f, 0f, 10f), Water, (Vector3 point) => Dry, lava, VillagePaths.BridgeSpanMax);
			Assert.Null(Search(grid, 1, 5, 9, 5, false));
			grid.MarkBridgeable();
			Assert.NotNull(Search(grid, 1, 5, 9, 5, false));
			List<VillagePaths.Bridge> bridges = grid.FindBridges(Row((float x, float z) => Dry, 0, 10, 5f));
			Assert.Single(bridges);
			Assert.Equal(new Vector3(3f, Dry, 5f), bridges[0].Start);
			Assert.Equal(new Vector3(7f, Dry, 5f), bridges[0].End);
		}

		/// <summary>
		/// Checks that a bridge whose floors span less leaves water shut that a wood bridge would cross
		/// </summary>
		[Fact]
		public void BridgesOnlyWhatTheBridgeSpans()
		{
			System.Func<float, float, float> river = River(1f, 8f);
			VillagePaths.Grid wood = Ground(20, river);
			VillagePaths.Grid stone = new VillagePaths.Grid(Vector3.zero, new Vector3(20f, 0f, 20f), Water, (Vector3 point) => river(point.x, point.z), null, VillagePaths.BridgeSpan(2));
			Assert.Single(wood.FindBridges(Row(river, 0, 20, 5f)));
			Assert.Empty(stone.FindBridges(Row(river, 0, 20, 5f)));
			stone.MarkBridgeable();
			Assert.Null(Search(stone, 0, 5, 12, 5, false));
		}

		/// <summary>
		/// Checks that a stretch of water a path crosses is found from its first point in the water to its last
		/// </summary>
		[Fact]
		public void FindsTheWaterAPathCrosses()
		{
			VillagePaths.Grid grid = Ground(10, River(4f, 6f));
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(4, 6) }, grid.WaterRuns(Row(River(4f, 6f), 0, 10, 5f)));
			System.Func<float, float, float> twoStreams = (float x, float z) => (((x >= 2f && x <= 3f) || (x >= 6f && x <= 7f)) ? Wet : Dry);
			Assert.Equal(new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(2, 3), new KeyValuePair<int, int>(6, 7) }, Ground(10, twoStreams).WaterRuns(Row(twoStreams, 0, 10, 5f)));
		}

		/// <summary>
		/// Checks that water a path starts or ends in, without dry ground on both sides, isn't a stretch it crosses
		/// </summary>
		[Fact]
		public void LeavesOutWaterAtAPathsEnds()
		{
			VillagePaths.Grid grid = Ground(10, River(4f, 6f));
			Assert.Empty(grid.WaterRuns(Row(River(4f, 6f), 5, 10, 5f)));
			Assert.Empty(grid.WaterRuns(Row(River(4f, 6f), 0, 5, 5f)));
			Assert.Empty(grid.WaterRuns(Row(River(4f, 6f), 4, 6, 5f)));
			Assert.Empty(grid.WaterRuns(Row(River(4f, 6f), 0, 3, 5f)));
		}

		/// <summary>
		/// Checks that a narrow river gets one bridge from bank to bank, and that a path crossing beside it crosses on
		/// it, while one farther along gets its own
		/// </summary>
		[Fact]
		public void BridgesANarrowRiverOnce()
		{
			System.Func<float, float, float> river = River(4f, 6f);
			VillagePaths.Grid grid = Ground(10, river);
			List<VillagePaths.Bridge> bridges = grid.FindBridges(Row(river, 0, 10, 5f));
			Assert.Single(bridges);
			Assert.Equal(new Vector3(3f, Dry, 5f), bridges[0].Start);
			Assert.Equal(new Vector3(7f, Dry, 5f), bridges[0].End);
			Assert.Empty(grid.FindBridges(Row(river, 0, 10, 5f)));
			Assert.Empty(grid.FindBridges(Row(river, 0, 10, 6f)));
			Assert.Single(grid.FindBridges(Row(river, 0, 10, 8f)));
		}

		/// <summary>
		/// Checks that a river is bridged when its banks are up to 14 meters apart, and not when they're farther
		/// </summary>
		/// <param name="lastWet">The river's east edge, from 1 meter east</param>
		/// <param name="expected">How many bridges it gets</param>
		[Theory]
		[InlineData(13f, 1)]
		[InlineData(14f, 0)]
		[InlineData(18f, 0)]
		public void BridgesARiverUpToTheWidestSpan(float lastWet, int expected)
		{
			System.Func<float, float, float> river = River(1f, lastWet);
			Assert.Equal(expected, Ground(20, river).FindBridges(Row(river, 0, 20, 5f)).Count);
		}

		/// <summary>
		/// Checks that a river 4 meters across is bridged from a bank a meter high to one up to 25 degrees higher, and
		/// not to one steeper than that
		/// </summary>
		/// <param name="farBank">The far bank's height, in meters</param>
		/// <param name="expected">How many bridges it gets</param>
		[Theory]
		[InlineData(1f, 1)]
		[InlineData(2.8f, 1)]
		[InlineData(3f, 0)]
		[InlineData(4f, 0)]
		public void BridgesARiverNoSteeperThanTheSteepestSlope(float farBank, int expected)
		{
			System.Func<float, float, float> river = (float x, float z) => ((x < 4f) ? Dry : ((x <= 6f) ? Wet : farBank));
			Assert.Equal(expected, Ground(10, river).FindBridges(Row(river, 0, 10, 5f)).Count);
		}

		/// <summary>
		/// Checks that a river isn't bridged where something stands in the water in the way, but is beside it
		/// </summary>
		[Fact]
		public void BridgesNothingStandingInTheWater()
		{
			System.Func<float, float, float> river = River(4f, 6f);
			VillagePaths.Grid grid = Ground(10, river);
			grid.Mark(new List<VillagePaths.Blocker> { Post(5f, 5f) });
			Assert.Empty(grid.FindBridges(Row(river, 0, 10, 5f)));
			Assert.Single(grid.FindBridges(Row(river, 0, 10, 8f)));
		}

		/// <summary>
		/// Checks that a path stepping into the water and back out where it went in gets no bridge, since one from a
		/// bank to the same spot is too short to build
		/// </summary>
		[Fact]
		public void BridgesNothingFromABankBackToItself()
		{
			VillagePaths.Grid grid = Ground(10, River(4f, 6f));
			List<Vector3> path = new List<Vector3> { new Vector3(3f, Dry, 5f), new Vector3(4f, Wet, 5f), new Vector3(3f, Dry, 5f) };
			Assert.Single(grid.WaterRuns(path));
			Assert.Empty(grid.FindBridges(path));
		}

		/// <summary>
		/// Checks that something small has room right at a point of open, flat, dry ground, even between cells and
		/// beside a path, giving the ground's height there
		/// </summary>
		[Fact]
		public void HasRoomOnOpenGround()
		{
			VillagePaths.Grid grid = Flat(10);
			grid.MarkPath(Row((float x, float z) => Dry, 0, 10, 5f));
			Assert.True(grid.HasRoomAt(new Vector3(4.3f, 0f, 6.7f), 0.5f, 0.5f, new List<VillagePaths.Blocker>(), out float height));
			Assert.Equal(Dry, height, 3);
		}

		/// <summary>
		/// Checks that there's no room in or beside the water, or on ground that rises and falls too much
		/// </summary>
		[Fact]
		public void HasNoRoomByWaterOrOnSlopes()
		{
			List<VillagePaths.Blocker> none = new List<VillagePaths.Blocker>();
			VillagePaths.Grid river = Ground(10, River(4f, 6f));
			Assert.False(river.HasRoomAt(new Vector3(5f, 0f, 5f), 0.5f, 0.5f, none, out float _));
			Assert.False(river.HasRoomAt(new Vector3(3f, 0f, 5f), 0.5f, 0.5f, none, out float _));
			Assert.True(river.HasRoomAt(new Vector3(2f, 0f, 5f), 0.5f, 0.5f, none, out float _));
			VillagePaths.Grid slope = Ground(10, (float x, float z) => Dry + x);
			Assert.False(slope.HasRoomAt(new Vector3(5f, 0f, 5f), 0.5f, 0.5f, none, out float _));
			Assert.True(slope.HasRoomAt(new Vector3(5f, 0f, 5f), 0.5f, 3f, none, out float _));
		}

		/// <summary>
		/// Checks that there's no room on ground kept free by something's reach, like a torch already going up, and
		/// room again past it
		/// </summary>
		[Fact]
		public void HasNoRoomWhereKept()
		{
			VillagePaths.Grid grid = Flat(10);
			grid.Mark(new List<VillagePaths.Blocker> { Post(5f, 5f) });
			Assert.False(grid.HasRoomAt(new Vector3(5f, 0f, 5f), 0.5f, 0.5f, new List<VillagePaths.Blocker>(), out float _));
			Assert.False(grid.HasRoomAt(new Vector3(6f, 0f, 5f), 0.5f, 0.5f, new List<VillagePaths.Blocker>(), out float _));
			Assert.True(grid.HasRoomAt(new Vector3(7f, 0f, 5f), 0.5f, 0.5f, new List<VillagePaths.Blocker>(), out float _));
		}

		/// <summary>
		/// Checks that a deep pit of water cut off in the middle of a village's raised ground is filled toward the ground
		/// around it, as far as the game lets terrain move - 8 meters in all, past the 3 the raising alone goes
		/// </summary>
		[Fact]
		public void CutOffPocketsAreFilledAsFarAsTheGameAllows()
		{
			VillagePaths.Grid grid = Ground(60, (float x, float z) => (Vector2.Distance(new Vector2(x, z), new Vector2(30f, 30f)) < 3f) ? -14f : 10f);
			grid.RaiseOutOfWater(new Vector3(30f, 0f, 30f), new List<VillagePaths.House>(), new List<VillagePaths.Blocker>());
			Assert.True(grid.TryGetChange(new Vector3(30f, 0f, 30f), out float change));
			Assert.Equal(8f, change, 3);
		}

		/// <summary>
		/// Checks that a shallow pocket cut off in a village's raised ground is filled right up to the ground around it
		/// </summary>
		[Fact]
		public void ShallowPocketsAreFilledLevel()
		{
			VillagePaths.Grid grid = Ground(60, (float x, float z) => (Vector2.Distance(new Vector2(x, z), new Vector2(30f, 30f)) < 3f) ? -4f : 2f);
			grid.RaiseOutOfWater(new Vector3(30f, 0f, 30f), new List<VillagePaths.House>(), new List<VillagePaths.Blocker>());
			Assert.True(grid.TryGetChange(new Vector3(30f, 0f, 30f), out float change));
			Assert.Equal(6f, change, 3);
		}

		/// <summary>
		/// Checks that water reaching the grid's edge, still joined to a river or sea beyond, isn't filled past what the
		/// raising does
		/// </summary>
		[Fact]
		public void WaterReachingTheEdgeIsNotFilled()
		{
			VillagePaths.Grid grid = Ground(60, (float x, float z) => (z < 4f) ? -14f : 10f);
			grid.RaiseOutOfWater(new Vector3(30f, 0f, 30f), new List<VillagePaths.House>(), new List<VillagePaths.Blocker>());
			for (float z = 0f; z < 4f; z += 1f)
			{
				if (grid.TryGetChange(new Vector3(30f, 0f, z), out float change))
				{
					Assert.True(change <= 3f + 0.001f);
				}
			}
		}

		/// <summary>
		/// Checks that the hollow a tar pit lay in is filled up to the ground at the edge of the tar's square, a deep one
		/// only as far as the game lets ground move, and that the ground around it is left as it is
		/// </summary>
		[Fact]
		public void TarHollowsAreFilledToTheirRim()
		{
			VillagePaths.Grid grid = Ground(60, (float x, float z) => (Vector2.Distance(new Vector2(x, z), new Vector2(30f, 30f)) < 4f) ? ((Vector2.Distance(new Vector2(x, z), new Vector2(30f, 30f)) < 2f) ? -10f : 7f) : 10f);
			int filled = grid.FillHollows(new List<VillagePaths.Hollow> { new VillagePaths.Hollow { Center = new Vector3(30f, 0f, 30f), Half = 8f } });
			Assert.True(filled > 0);
			Assert.True(grid.TryGetChange(new Vector3(33f, 0f, 30f), out float shallow));
			Assert.Equal(3f, shallow, 3);
			Assert.True(grid.TryGetChange(new Vector3(30f, 0f, 30f), out float deep));
			Assert.Equal(8f, deep, 3);
			Assert.True(grid.TryGetChange(new Vector3(30f, 0f, 45f), out float outside));
			Assert.Equal(0f, outside, 3);
		}

		/// <summary>
		/// Checks that the log of why no spot is open for a fire says what ruled the spots out - the water when the ground
		/// is all under it, and the ground rising and falling too far on a steady slope, with how far at the flattest
		/// </summary>
		[Fact]
		public void SaysWhyNoSpotIsOpen()
		{
			VillagePaths.Grid flooded = Ground(20, (float x, float z) => Wet);
			Assert.False(flooded.FindOpenSpot(new Vector3(10f, 0f, 10f), 2.5f, 0f, 30f, 2f, out Vector3 _, out float _));
			string wet = flooded.WhyNoOpenSpot(new Vector3(10f, 0f, 10f), 2.5f, 0f, 30f, 2f);
			Assert.Contains("in the water", wet);
			Assert.DoesNotContain("uneven", wet);
			VillagePaths.Grid slope = Ground(20, (float x, float z) => x + 1f);
			Assert.False(slope.FindOpenSpot(new Vector3(10f, 0f, 10f), 2.5f, 0f, 30f, 2f, out Vector3 _, out float _));
			string steep = slope.WhyNoOpenSpot(new Vector3(10f, 0f, 10f), 2.5f, 0f, 30f, 2f);
			Assert.Contains("on uneven ground", steep);
			Assert.Contains("rising and falling 6.00m", steep);
			Assert.DoesNotContain("in the water", steep);
		}

		/// <summary>
		/// Checks that ground leveled for a fire with no open ground left is cut and filled evenly, or raised out of the
		/// water when it's lower, and that its cost is the most any of it moves
		/// </summary>
		[Fact]
		public void LevelsGroundEvenlyOrOutOfTheWater()
		{
			Assert.Equal(12f, VillagePaths.Grid.LevelableHeight(10f, 14f, Water), 3);
			Assert.Equal(Water + 0.5f, VillagePaths.Grid.LevelableHeight(-3f, -1f, Water), 3);
			Assert.Equal(2f, VillagePaths.Grid.LevelingCost(10f, 14f, 12f), 3);
			Assert.Equal(3.5f, VillagePaths.Grid.LevelingCost(-3f, -1f, Water + 0.5f), 3);
		}

		/// <summary>
		/// Checks that a bonfire goes right in the middle of a village on open ground, flattened only when it slopes
		/// </summary>
		/// <param name="slope">How far the ground rises each meter east</param>
		/// <param name="expected">Whether the ground is flattened for it</param>
		[Theory]
		[InlineData(0f, false)]
		[InlineData(0.2f, true)]
		public void PutsTheFireInTheMiddle(float slope, bool expected)
		{
			VillagePaths.Grid grid = Ground(40, (float x, float z) => Dry + x * slope);
			Assert.True(grid.FindMiddleSpot(new Vector3(20f, 0f, 20f), 3.5f, 7f, true, out Vector3 spot, out bool flatten));
			AssertAt(spot, 20f, 20f);
			Assert.Equal(expected, flatten);
		}

		/// <summary>
		/// Checks that a bonfire stays in the middle on ground too uneven to be open, as long as it can be leveled
		/// </summary>
		[Fact]
		public void LevelsUnevenGroundInTheMiddle()
		{
			VillagePaths.Grid grid = Ground(40, (float x, float z) => Dry + x * 0.4f);
			Assert.True(grid.FindMiddleSpot(new Vector3(20f, 0f, 20f), 3.5f, 7f, true, out Vector3 spot, out bool flatten));
			AssertAt(spot, 20f, 20f);
			Assert.True(flatten);
			Assert.Equal(9f, spot.y, 3);
			Assert.False(grid.FindMiddleSpot(new Vector3(20f, 0f, 20f), 3.5f, 7f, false, out Vector3 _, out bool _));
		}

		/// <summary>
		/// Checks that a bonfire is refused a middle that's under deep water or lava, or too steep to level
		/// </summary>
		[Fact]
		public void RefusesAMiddleWithNoGroundForTheFire()
		{
			Vector3 middle = new Vector3(20f, 0f, 20f);
			Assert.False(Ground(40, (float x, float z) => -2f).FindMiddleSpot(middle, 3.5f, 7f, true, out Vector3 _, out bool _));
			Assert.False(Ground(40, (float x, float z) => Dry + x).FindMiddleSpot(middle, 3.5f, 7f, true, out Vector3 _, out bool _));
			VillagePaths.Grid lava = new VillagePaths.Grid(Vector3.zero, new Vector3(40f, 0f, 40f), Water, (Vector3 point) => Dry, (Vector3 point) => true, VillagePaths.BridgeSpanMax) { FencedIn = (Vector3 point) => false };
			Assert.False(lava.FindMiddleSpot(middle, 3.5f, 7f, true, out Vector3 _, out bool _));
		}

		/// <summary>
		/// Checks that the ground is raised for a bonfire in a middle under shallow water
		/// </summary>
		[Fact]
		public void RaisesTheFireOutOfShallowWater()
		{
			Assert.True(Ground(40, River(10f, 30f)).FindMiddleSpot(new Vector3(20f, 0f, 20f), 3.5f, 7f, true, out Vector3 spot, out bool flatten));
			AssertAt(spot, 20f, 20f);
			Assert.True(flatten);
			Assert.Equal(Water + 0.5f, spot.y, 3);
		}

		/// <summary>
		/// Checks that a bonfire stays in the middle of a Swamp village whose houses stand all around it in the water,
		/// with dry ground all around it as far down as the village's ground is raised
		/// </summary>
		[Fact]
		public void KeepsTheFireBetweenHousesInTheWater()
		{
			Vector3 middle = new Vector3(40f, 0f, 40f);
			List<VillagePaths.Blocker> walls = new List<VillagePaths.Blocker>();
			for (int i = 0; i < 12; i++)
			{
				float angle = i * Mathf.PI / 6f;
				walls.Add(new VillagePaths.Blocker { Center = middle + new Vector3(Mathf.Cos(angle) * 9f, 0f, Mathf.Sin(angle) * 9f), Radius = 2f, Structure = true, Kind = VillagePaths.Kind.Avoid });
			}
			// Water too deep to raise past the houses joins the low ground around them to the edge, so it's no pocket to fill
			VillagePaths.Grid grid = Ground(80, (float x, float z) => ((Vector2.Distance(new Vector2(x, z), new Vector2(40f, 40f)) <= 9f) ? Water + 0.5f - VillagePaths.MaxFlatten : -5f));
			grid.RaiseOutOfWater(middle, new List<VillagePaths.House>(), walls);
			grid.Mark(walls);
			Assert.True(grid.FindMiddleSpot(middle, 2.5f, 7f, true, out Vector3 spot, out bool flatten));
			AssertAt(spot, 40f, 40f);
			Assert.False(flatten);
			Assert.Equal(Water + 0.5f, spot.y, 3);
		}

		/// <summary>
		/// Checks that low ground at the water's edge is dry once flattening raises it, so a bonfire can stand there
		/// </summary>
		[Fact]
		public void GroundFlattenedOutOfTheWaterIsDry()
		{
			Vector3 middle = new Vector3(40f, 0f, 40f);
			VillagePaths.Grid grid = Ground(80, (float x, float z) => ((Mathf.Abs(x - 40f) <= 6f && Mathf.Abs(z - 40f) <= 6f) ? Water + 0.3f : 2f));
			Assert.False(grid.FindMiddleSpot(middle, 2.5f, 7f, false, out Vector3 _, out bool _));
			grid.Flatten(middle, new List<VillagePaths.House>(), new List<VillagePaths.Blocker>());
			Assert.True(grid.FindMiddleSpot(middle, 2.5f, 7f, false, out Vector3 spot, out bool _));
			AssertAt(spot, 40f, 40f);
		}

		/// <summary>
		/// Checks that a path between houses either side of the middle goes around the bonfire standing there
		/// </summary>
		[Fact]
		public void PathsGoAroundTheFire()
		{
			VillagePaths.Grid grid = Flat(40);
			Vector3 middle = new Vector3(20f, 0f, 20f);
			grid.Mark(new List<VillagePaths.Blocker> { new VillagePaths.Blocker { Center = middle, Radius = 3.5f, Kind = VillagePaths.Kind.Avoid } });
			List<Vector3> path = grid.Search(grid.Cell(new Vector3(10f, 0f, 20f)), grid.Cell(new Vector3(30f, 0f, 20f)), false);
			Assert.NotNull(path);
			Assert.All(path, (Vector3 point) => Assert.True(Vector2.Distance(new Vector2(point.x, point.z), new Vector2(20f, 20f)) > 3.5f));
		}
	}
}
