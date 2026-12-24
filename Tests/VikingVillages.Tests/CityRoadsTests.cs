using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the city's road network its vikings walk along, and where each profession's jobs may take it
	/// </summary>
	public class CityRoadsTests
	{
		/// <summary>
		/// How far apart the points along a walk are checked to be on a road, in meters
		/// </summary>
		private const float SampleStep = 0.5f;

		/// <summary>
		/// Lists the middles of a city's buildings that have a path from a door, or from a floor or stair at their
		/// design's edge, out to a road
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>The middles</returns>
		private static List<Vector2> BuildingsWithPaths(CityPlan plan)
		{
			List<Vector2> middles = new List<Vector2>();
			foreach (CityPlan.Building building in plan.Buildings)
			{
				CityLayout.Box box = building.Placed.Box.Grow(CityRoads.BuildingPadding);
				if (plan.DoorPaths.Exists((KeyValuePair<Vector2, Vector2> path) => box.Contains(path.Key)) || plan.EdgePaths.Exists((CityPlan.EdgePath path) => box.Contains(path.From)))
				{
					middles.Add(building.Placed.Center);
				}
			}
			return(middles);
		}

		/// <summary>
		/// Checks that a walk between any two buildings leaves by a door, keeps to the roads and the paths to the doors
		/// all the way, and ends where it was going
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void WalksTheRoads(int seed)
		{
			AssertWalksTheRoads(CityPlanTests.Make(seed), seed);
		}

		/// <summary>
		/// Checks that a city with more houses than the rows by its roads hold has lanes, and that walks between its
		/// buildings keep to them and the roads
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void WalksTheLanes(int seed)
		{
			CityDesigns designs = CityPlanTests.Designs();
			VillageBlueprints.Design house = designs.Buildings.Find((VillageBlueprints.Design design) => design.File.EndsWith("Player_House.blueprint"));
			Assert.NotNull(house);
			for (int i = 0; i < 32; i++)
			{
				designs.Buildings.Add(house);
			}
			CityPlan plan = CityPlan.Make(designs, seed, CityPlanTests.IsDoor, (string crop) => 1f);
			Assert.Contains(plan.Walls.Roads, (CityLayout.Road road) => road.Lane);
			AssertWalksTheRoads(plan, seed);
		}

		/// <summary>
		/// Checks that a walk between any two of a city's buildings leaves by a door, keeps to the roads and the paths to
		/// the doors all the way, and ends where it was going
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="seed">The city's seed, for the message</param>
		private static void AssertWalksTheRoads(CityPlan plan, int seed)
		{
			CityRoads roads = CityRoads.Of(plan);
			List<Vector2> middles = BuildingsWithPaths(plan);
			Assert.True(middles.Count >= 2);
			foreach (Vector2 from in middles)
			{
				foreach (Vector2 to in middles)
				{
					if (from == to)
					{
						continue;
					}
					List<Vector2> route = roads.Route(from, to);
					Assert.NotNull(route);
					Assert.True(route.Count >= 3);
					Assert.Equal(to, route[route.Count - 1]);
					// From its own door to the other building's door it keeps to the stone
					for (int i = 1; i < route.Count - 1; i++)
					{
						Vector2 a = route[i - 1];
						Vector2 b = route[i];
						int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / SampleStep));
						for (int step = 0; step <= steps; step++)
						{
							Vector2 point = Vector2.Lerp(a, b, (float)step / steps);
							Assert.True(plan.OnRoad(point), "Seed " + seed + ": " + point + " between " + a + " and " + b + " is off the roads");
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that a walk from a farm into the city comes in by its gate, and that there's no way along the roads
		/// between two spots outside the walls
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void ComesInByTheGate(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			CityRoads roads = CityRoads.Of(plan);
			Vector2 building = BuildingsWithPaths(plan)[0];
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				List<Vector2> route = roads.Route(farm.Box.Center, building);
				Assert.NotNull(route);
				Assert.Contains(route, (Vector2 point) => Vector2.Distance(point, farm.Gate) < 1f);
				Assert.Null(roads.Route(farm.Box.Center, farm.Box.Center + farm.Out * 5f));
			}
		}

		/// <summary>
		/// Checks that a walk into the city from a spot on a farm's path heads for the gate first, never back out along
		/// the path behind it - so a viking put down on the path works out a way in from where it stands
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void HeadsInAlongTheFarmPath(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			CityRoads roads = CityRoads.Of(plan);
			Vector2 building = BuildingsWithPaths(plan)[0];
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				float far = Vector2.Dot(CityRoads.FarmPathEnd(farm) - farm.Gate, farm.Out);
				foreach (float share in new[] { 0.25f, 0.5f, 0.75f })
				{
					Vector2 from = farm.Gate + farm.Out * (far * share);
					List<Vector2> route = roads.Route(from, building);
					Assert.NotNull(route);
					Assert.True(Vector2.Distance(route[0], farm.Gate) < 1f, "Seed " + seed + ": the walk from " + from + " first heads for " + route[0] + ", not the gate at " + farm.Gate);
				}
			}
		}

		/// <summary>
		/// Checks that a walk's end up on the walls or in a tower, past the walls' line, counts as inside them, clear of
		/// the gateways, while one on the ground outside or anywhere inside the line stays where it is
		/// </summary>
		[Fact]
		public void CountsTheWallsAndTowersAsInside()
		{
			CityLayout.Box line = CityLayout.Box.Of(new Vector2(-50f, -40f), new Vector2(50f, 40f));
			float inner = CityGates.GatewayIn;
			Assert.Equal(new Vector2(10f, 40f - inner), CityRoads.WalkEnd(line, 3f, new Vector2(10f, 41.3f), 5f));
			Assert.Equal(new Vector2(-50f + inner, -7f), CityRoads.WalkEnd(line, 3f, new Vector2(-51.2f, -7f), 5f));
			Assert.Equal(new Vector2(50f - inner, 40f - inner), CityRoads.WalkEnd(line, 3f, new Vector2(51.3f, 41.3f), 5f));
			Assert.Equal(new Vector2(50f - inner, 40f - inner), CityRoads.WalkEnd(line, 3f, new Vector2(51.3f, 41.3f), 2.1f));
			foreach (Vector2 outside in new[] { new Vector2(10f, 41.3f), new Vector2(51.3f, 41.3f), new Vector2(90f, 0f) })
			{
				Assert.Equal(outside, CityRoads.WalkEnd(line, 3f, outside, 0f));
			}
			foreach (Vector2 inside in new[] { new Vector2(10f, 39.5f), new Vector2(0f, 0f) })
			{
				Assert.Equal(inside, CityRoads.WalkEnd(line, 3f, inside, 0f));
				Assert.Equal(inside, CityRoads.WalkEnd(line, 3f, inside, 5f));
			}
		}

		/// <summary>
		/// Checks that a walk down from the walls beside a gate or from a tower to a building, and one back up, keeps
		/// clear of the gates, and that one from up there to a farm still goes out by its gate
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void KeepsInsideFromTheWalls(int seed)
		{
			const float rise = 5f;
			CityPlan plan = CityPlanTests.Make(seed);
			CityRoads roads = CityRoads.Of(plan);
			CityLayout.Box line = plan.Walls.Line;
			List<Vector2> middles = BuildingsWithPaths(plan);
			List<Vector2> upTop = new List<Vector2> { line.Min - Vector2.one * 1.5f, line.Max + Vector2.one * 1.5f };
			foreach (Vector2 gate in plan.Walls.Gates)
			{
				int side = CityMoat.SideOf(line, gate);
				foreach (float along in new[] { -11f, -3f, 3f, 11f })
				{
					upTop.Add(gate + CityLayout.Sides[side] * 1.3f + CityWalls.AxisOf(side) * along);
				}
			}
			foreach (Vector2 spot in upTop)
			{
				Assert.False(line.Contains(spot));
				Vector2 end = CityRoads.WalkEnd(line, plan.MoatFrom, spot, rise);
				foreach (Vector2 building in middles)
				{
					foreach (List<Vector2> route in new[] { roads.Route(end, building), roads.Route(building, end) })
					{
						Assert.NotNull(route);
						foreach (Vector2 point in route)
						{
							Assert.True(line.Grow(-CityGates.GatewayIn + 0.01f).Contains(point), "Seed " + seed + ": the walk between " + spot + " up top and " + building + " goes by " + point + ", in or past a gateway");
						}
					}
				}
				foreach (CityFarms.Farm farm in plan.Farms)
				{
					List<Vector2> route = roads.Route(end, farm.Box.Center);
					Assert.NotNull(route);
					Assert.Contains(route, (Vector2 point) => Vector2.Distance(point, farm.Gate) < 1f);
				}
			}
		}

		/// <summary>
		/// Checks where a city's vikings' jobs may take them - inside the walls for all, the farms and their farmhouses'
		/// chests only for those that go out to them, and anywhere for the Hunters
		/// </summary>
		[Fact]
		public void KeepsJobsInRange()
		{
			CityPlan plan = CityPlanTests.Make(1);
			Vector2 far = plan.Walls.Line.Max + new Vector2(80f, 80f);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.True(CityRange.Allows(plan, CityRange.Range.City, Vector2.zero));
				Assert.False(CityRange.Allows(plan, CityRange.Range.City, farm.Box.Center));
				Assert.True(CityRange.Allows(plan, CityRange.Range.CityAndFarm, farm.Box.Center));
				CityFarms.Thing farmhouse = farm.Things.Find((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse);
				Assert.NotNull(farmhouse);
				Assert.False(CityRange.Allows(plan, CityRange.Range.City, farmhouse.Box.Center));
				Assert.True(CityRange.Allows(plan, CityRange.Range.CityAndFarm, farmhouse.Box.Center));
				Assert.True(CityRange.Allows(plan, CityRange.Range.CityAndFarm, CityRoads.FarmPathEnd(farm)));
				Assert.False(CityRange.Allows(plan, CityRange.Range.CityAndFarm, far));
				Assert.True(CityRange.Allows(plan, CityRange.Range.Anywhere, far));
			}
		}
	}
}
