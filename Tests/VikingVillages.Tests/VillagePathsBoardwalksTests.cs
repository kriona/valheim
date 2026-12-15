using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the boardwalks out to the ladders of raised houses standing in the water - their deck's height, which
	/// ladders share one, how their floors are laid and the way they find to dry ground
	/// </summary>
	public class VillagePathsBoardwalksTests
	{
		/// <summary>
		/// The water's height in the tests, and the ground's height in the water and out of it, in meters
		/// </summary>
		private const float Water = 0f;
		private const float Wet = -1f;
		private const float Dry = 1f;

		/// <summary>
		/// Makes a grid of ground 40 meters each way, a pond west of x 20 and dry ground from there east
		/// </summary>
		/// <returns>The grid</returns>
		private static VillagePaths.Grid Pond()
		{
			return(new VillagePaths.Grid(Vector3.zero, new Vector3(40f, 0f, 40f), Water, (Vector3 point) => ((point.x < 20f) ? Wet : Dry)));
		}

		/// <summary>
		/// Makes a house lined up with the world
		/// </summary>
		/// <param name="x">Its middle's place east</param>
		/// <param name="z">Its middle's place north</param>
		/// <param name="halfX">How far it reaches east and west of its middle</param>
		/// <param name="halfZ">How far it reaches north and south</param>
		/// <returns>The house</returns>
		private static VillagePaths.House House(float x, float z, float halfX, float halfZ)
		{
			return(new VillagePaths.House { Center = new Vector3(x, 0f, z), Half = new Vector2(halfX, halfZ) });
		}

		/// <summary>
		/// Checks that a boardwalk's deck stands at its ladders' feet, or BoardwalkAbove over the water when they're lower
		/// </summary>
		[Fact]
		public void StandsTheDeckOverTheWater()
		{
			Assert.Equal(30.5f, VillagePaths.BoardwalkDeck(29f, 30f), 4);
			Assert.Equal(30.8f, VillagePaths.BoardwalkDeck(30.8f, 30f), 4);
		}

		/// <summary>
		/// Checks that ladders side by side facing the same way share a boardwalk, and one facing another way or standing
		/// apart has its own
		/// </summary>
		[Fact]
		public void GroupsLaddersSideBySide()
		{
			List<Vector3> feet = new List<Vector3> { new Vector3(3.5f, 0f, 14f), new Vector3(4.5f, 0f, 14f), new Vector3(4f, 0f, -1f), new Vector3(10f, 0f, 14f), new Vector3(5.5f, 0f, 14f) };
			List<Vector3> outs = new List<Vector3> { Vector3.forward, Vector3.forward, Vector3.back, Vector3.forward, Vector3.forward };
			List<List<int>> groups = VillagePaths.LadderGroups(feet, outs);
			Assert.Equal(3, groups.Count);
			Assert.Equal(new List<int> { 0, 1, 4 }, groups[0]);
			Assert.Equal(new List<int> { 2 }, groups[1]);
			Assert.Equal(new List<int> { 3 }, groups[2]);
		}

		/// <summary>
		/// Checks that the floors under a group of ladders are as many as cover their width, centered on them
		/// </summary>
		[Fact]
		public void LaysFloorsAcrossUnderTheLadders()
		{
			Assert.Equal(new List<float> { 0f }, VillagePaths.RowSides(1f));
			Assert.Equal(new List<float> { 0f }, VillagePaths.RowSides(2f));
			Assert.Equal(new List<float> { -1f, 1f }, VillagePaths.RowSides(4f));
			Assert.Equal(new List<float> { -2f, 0f, 2f }, VillagePaths.RowSides(5f));
		}

		/// <summary>
		/// Checks that a straight stretch of boardwalk is covered end to end by as few floors as it takes, evenly spaced
		/// </summary>
		[Fact]
		public void CoversAStretchWithFloors()
		{
			List<Vector3> four = VillagePaths.StretchFloors(Vector3.zero, new Vector3(4f, 0f, 0f));
			Assert.Equal(2, four.Count);
			Assert.Equal(1f, four[0].x, 4);
			Assert.Equal(3f, four[1].x, 4);
			List<Vector3> five = VillagePaths.StretchFloors(Vector3.zero, new Vector3(5f, 0f, 0f));
			Assert.Equal(3, five.Count);
			Assert.Equal(5f / 6f, five[0].x, 4);
			Assert.Equal(25f / 6f, five[2].x, 4);
			Assert.Empty(VillagePaths.StretchFloors(Vector3.zero, Vector3.zero));
		}

		/// <summary>
		/// Checks that a boardwalk from a house in a pond runs straight out to the nearest dry ground
		/// </summary>
		[Fact]
		public void RunsStraightToDryGround()
		{
			VillagePaths.Grid grid = Pond();
			List<VillagePaths.House> houses = new List<VillagePaths.House> { House(8f, 20f, 4f, 4f) };
			Assert.True(grid.FindBoardwalkRoute(new Vector3(14f, 0f, 20f), houses, VillagePaths.BoardwalkReach, out List<Vector3> route));
			Assert.Equal(2, route.Count);
			Assert.Equal(new Vector3(14f, 0f, 20f), route[0]);
			Assert.Equal(new Vector3(20f, Dry, 20f), route[1]);
		}

		/// <summary>
		/// Checks that a boardwalk turns around a house standing in its way, every turn clear of it
		/// </summary>
		[Fact]
		public void TurnsAroundAHouseInTheWay()
		{
			VillagePaths.Grid grid = Pond();
			VillagePaths.House inWay = House(17f, 20f, 1f, 3f);
			List<VillagePaths.House> houses = new List<VillagePaths.House> { House(8f, 20f, 4f, 4f), inWay };
			Assert.True(grid.FindBoardwalkRoute(new Vector3(14f, 0f, 20f), houses, VillagePaths.BoardwalkReach, out List<Vector3> route));
			Assert.True(route.Count > 2, "Ran straight through the house in the way");
			Assert.True(route[route.Count - 1].x >= 20f);
			for (int i = 1; i < route.Count; i++)
			{
				for (float t = 0f; t <= 1f; t += 0.05f)
				{
					Assert.False(Village.InHouse(inWay, Vector3.Lerp(route[i - 1], route[i], t), -0.5f), "Crosses the house between " + route[i - 1] + " and " + route[i]);
				}
			}
		}

		/// <summary>
		/// Checks that no boardwalk is found when dry ground is farther than its reach
		/// </summary>
		[Fact]
		public void FindsNoBoardwalkPastItsReach()
		{
			VillagePaths.Grid grid = Pond();
			Assert.False(grid.FindBoardwalkRoute(new Vector3(5f, 0f, 20f), new List<VillagePaths.House>(), 10f, out List<Vector3> _));
		}
	}
}
