using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the buildings facing the walls' ring road moving up to it (see CityWalls.BuildingsUpToRing)
	/// </summary>
	public class CityRingFrontTests
	{
		/// <summary>
		/// Makes a building placed in a layout, facing a side
		/// </summary>
		/// <param name="min">The lowest corner of the ground it takes</param>
		/// <param name="max">The highest corner of the ground it takes</param>
		/// <param name="facing">The side it faces, an index into CityLayout.Sides</param>
		/// <returns>The building</returns>
		private static CityLayout.Placed Placed(Vector2 min, Vector2 max, int facing)
		{
			return(new CityLayout.Placed { Box = new CityLayout.Box { Min = min, Max = max }, Center = (min + max) / 2f, Facing = facing });
		}

		/// <summary>
		/// A box stretches out on the side it's given, and only that side
		/// </summary>
		[Fact]
		public void StretchesOneSide()
		{
			CityLayout.Box box = new CityLayout.Box { Min = new Vector2(0f, 0f), Max = new Vector2(2f, 4f) };
			CityLayout.Box north = CityWalls.Stretched(box, 0, 3f);
			Assert.Equal(new Vector2(0f, 0f), north.Min);
			Assert.Equal(new Vector2(2f, 7f), north.Max);
			CityLayout.Box west = CityWalls.Stretched(box, 3, 3f);
			Assert.Equal(new Vector2(-3f, 0f), west.Min);
			Assert.Equal(new Vector2(2f, 4f), west.Max);
		}

		/// <summary>
		/// A building with open ground out to the ring road moves up to a gap from it, while one with a road or another
		/// building in the way stays where it is
		/// </summary>
		[Fact]
		public void MovesUpOnlyWithNothingBetween()
		{
			CityLayout.Plan layout = new CityLayout.Plan();
			CityLayout.Placed open = Placed(new Vector2(-2f, 0f), new Vector2(2f, 4f), 0);
			CityLayout.Placed behindRoad = Placed(new Vector2(6f, 0f), new Vector2(10f, 4f), 0);
			CityLayout.Placed behindOther = Placed(new Vector2(-10f, 0f), new Vector2(-6f, 4f), 0);
			CityLayout.Placed inFront = Placed(new Vector2(-10f, 5f), new Vector2(-6f, 7f), 2);
			layout.Buildings.AddRange(new[] { open, behindRoad, behindOther, inFront });
			CityWalls.Plan walls = new CityWalls.Plan { RingInner = new CityLayout.Box { Min = new Vector2(-20f, -20f), Max = new Vector2(20f, 10f) } };
			walls.Roads.Add(new CityLayout.Road { Box = new CityLayout.Box { Min = new Vector2(4f, 6f), Max = new Vector2(12f, 7f) } });
			CityWalls.BuildingsUpToRing(layout, walls);
			Assert.Equal(10f - CityLayout.Gap, open.Box.Max.y, 3);
			Assert.Equal(7f, open.Center.y, 3);
			Assert.Equal(0f, open.Center.x, 3);
			Assert.Equal(4f, behindRoad.Box.Max.y, 3);
			Assert.Equal(4f, behindOther.Box.Max.y, 3);
			Assert.Equal(7f, inFront.Box.Max.y, 3);
		}

		/// <summary>
		/// In a whole city, every building stands a gap from the road it faces when nothing stands between it and the
		/// ring road, keeps a gap from every road and every other building, and stays inside the ring road
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		[InlineData(6)]
		public void CityBuildingsUpToTheRing(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			foreach (CityPlan.Building building in plan.Buildings)
			{
				CityLayout.Placed placed = building.Placed;
				Assert.True(plan.Walls.RingInner.Grow(0.01f).Contains(placed.Box), building.Design.Name + " reaches into the ring road");
				CityLayout.Box clear = placed.Box.Grow(CityLayout.Gap - 0.02f);
				foreach (CityLayout.Road road in plan.Walls.Roads)
				{
					Assert.False(road.Box.Overlaps(clear), building.Design.Name + " crowds a road");
				}
				foreach (CityPlan.Building other in plan.Buildings)
				{
					Assert.False(other != building && other.Placed.Box.Overlaps(clear), building.Design.Name + " crowds " + other.Design.Name);
				}
				float shift = CityLayout.Reach(plan.Walls.RingInner, placed.Facing) - CityLayout.Gap - CityLayout.Reach(placed.Box, placed.Facing);
				if (shift <= 0.02f)
				{
					continue;
				}
				CityLayout.Box ahead = CityWalls.Stretched(placed.Box, placed.Facing, shift + CityLayout.Gap).Grow(CityLayout.Gap - 0.02f);
				bool blocked = (plan.Walls.Roads.Exists((CityLayout.Road road) => road.Box.Overlaps(ahead)) || plan.Buildings.Exists((CityPlan.Building other) => other != building && other.Placed.Box.Overlaps(ahead)));
				Assert.True(blocked, building.Design.Name + " stands " + shift.ToString("F1") + "m farther from the ring road than it needs to with nothing between");
			}
		}

		/// <summary>
		/// The Jarl's house and the Bakery, whose ways in stand back from their fronts, each have a stone path from their
		/// way in out to a road
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		[InlineData(4)]
		[InlineData(5)]
		[InlineData(6)]
		public void JarlAndBakeryHavePaths(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			foreach (CityPlan.Building building in plan.Buildings)
			{
				if (building.Design.Name != "Jarl" && building.Design.Name != "Bakery")
				{
					continue;
				}
				CityLayout.Box box = building.Placed.Box;
				bool path = (plan.EdgePaths.Exists((CityPlan.EdgePath edge) => box.Contains(edge.From) && plan.OnStoneRoad(edge.To)) || plan.DoorPaths.Exists((System.Collections.Generic.KeyValuePair<Vector2, Vector2> door) => box.Contains(door.Key) && plan.OnStoneRoad(door.Value)));
				Assert.True(path, building.Design.Name + " has no path out to a road");
			}
		}
	}
}
