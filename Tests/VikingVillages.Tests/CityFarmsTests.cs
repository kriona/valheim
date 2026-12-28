using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the farms outside a city's gates are laid out
	/// </summary>
	public class CityFarmsTests
	{
		/// <summary>
		/// Checks that each gate gets a farm with everything it has - a farmhouse, every field, a pen, its windmills, a
		/// ward, two carts and a signpost - and that nothing on it overlaps anything else, the path or the other farm, or lies
		/// on the moat's side of where the farm starts
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(7)]
		[InlineData(42)]
		[InlineData(99)]
		public void LaysFarmsClearOfEachOther(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			Assert.Equal(2, plan.Farms.Count);
			List<CityLayout.Box> all = new List<CityLayout.Box>();
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse));
				Assert.Equal(CityFarms.Fields.Length, farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Field).Count);
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Pen));
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Apiary));
				Assert.Equal(CityFarms.WindmillCount, farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Windmill).Count);
				Assert.Equal(2, farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Cart).Count);
				Assert.Single(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Signpost));
				float start = CityLayout.Reach(plan.Walls.Line, farm.Side) + plan.MoatTo;
				foreach (CityFarms.Thing thing in farm.Things)
				{
					Assert.False(thing.Box.Overlaps(farm.Path), thing.Kind + " is on the path");
					Assert.True(Mathf.Min(Vector2.Dot(thing.Box.Min, farm.Out), Vector2.Dot(thing.Box.Max, farm.Out)) >= start, thing.Kind + " is in the moat");
					foreach (CityLayout.Box other in all)
					{
						Assert.False(thing.Box.Overlaps(other), thing.Kind + " overlaps another thing");
					}
					all.Add(thing.Box);
				}
			}
		}

		/// <summary>
		/// Checks that each field has the plants the design asks for, inside its fence, and that a field's fence is sized
		/// so its gate falls on a section
		/// </summary>
		[Fact]
		public void PlantsFields()
		{
			CityPlan plan = CityPlanTests.Make(7);
			int onions = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant && item.Prefab == "Onion").Count;
			int barley = plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant && item.Prefab == "Barley").Count;
			Assert.Equal(2 * 3 * 23 * 23, onions);
			Assert.Equal(2 * 21 * 21, barley);
			foreach (CityPlan.Item plant in plan.Items.FindAll((CityPlan.Item item) => item.Kind == CityPlan.ItemKind.Plant))
			{
				Assert.True(plan.InField(new Vector2(plant.Position.x, plant.Position.z)));
			}
			foreach (CityFarms.FieldSize field in CityFarms.Fields)
			{
				Vector2 half = CityFarms.FenceHalf(field, CityPlanTests.Spacing);
				Assert.Equal(0f, half.y % 2f);
				Assert.True(half.x * 2f >= field.Columns * CityPlanTests.Spacing && half.y * 2f >= field.Rows * CityPlanTests.Spacing);
			}
		}

		/// <summary>
		/// Checks that a city's ground loads at once around its load points, farms and all, and that the farms' ground is
		/// level with the city's
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void KeepsFarmsLevel(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			CityPlanTests.AssertLoads(plan);
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.True(plan.InSite(farm.Box.Min) && plan.InSite(farm.Box.Max));
			}
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				foreach (CityFarms.Thing thing in farm.Things)
				{
					Assert.Equal(0f, plan.GroundAt(thing.Center, 5f));
				}
			}
		}

		/// <summary>
		/// Checks that a farm levels only the ground it uses - its stone path, things and dirt paths and the strip by the
		/// moat - and banks the rest of the box they lie in back toward the world's ground rather than leveling it, keeping
		/// what grows on it far enough from the leveled ground where the ground hardly moves
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void LevelsOnlyTheGroundItUses(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			const float world = 5f;
			const float nearLevel = 0.2f;
			CityLayout.Box moat = plan.Walls.Line.Grow(plan.MoatTo);
			List<CityFarms.Farm> leveled = new List<CityFarms.Farm>(plan.Farms);
			leveled.AddRange(plan.Landings);
			int banked = 0;
			int keeps = 0;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				Assert.Equal(1 + farm.Things.Count + farm.Things.FindAll((CityFarms.Thing thing) => System.Array.IndexOf(CityPlan.FarmPathKinds, thing.Kind) >= 0).Count + 1, farm.Ground.Count);
				foreach (CityLayout.Box piece in farm.Ground)
				{
					foreach (Vector2 corner in new[] { piece.Min, piece.Max, new Vector2(piece.Min.x, piece.Max.y), new Vector2(piece.Max.x, piece.Min.y) })
					{
						if (!moat.Contains(corner))
						{
							Assert.Equal(farm.LevelAt(corner), plan.GroundAt(corner, world), 3);
						}
					}
				}
				for (float x = farm.Box.Min.x; x <= farm.Box.Max.x; x += 1f)
				{
					for (float z = farm.Box.Min.y; z <= farm.Box.Max.y; z += 1f)
					{
						Vector2 point = new Vector2(x, z);
						if (moat.Contains(point) || leveled.Exists((CityFarms.Farm other) => other.DistanceFrom(point, CityPlan.FarmMargin) <= 0f))
						{
							continue;
						}
						float height = plan.GroundAt(point, world);
						Assert.True(height > 0f && height <= world, "the ground at " + point + " is leveled to " + height);
						banked++;
						if (plan.KeepsGrowth(point, nearLevel))
						{
							Assert.True(farm.DistanceFrom(point, CityPlan.FarmMargin) > CityPlan.FarmBlend);
							keeps++;
						}
					}
				}
			}
			Assert.True(banked > 0, "every farm levels all of its box");
			Assert.True(keeps > 0, "no farm keeps what grows in its box");
		}

		/// <summary>
		/// Checks that a dirt path leads from each farmhouse, field, pen, apiary and windmill to its farm's stone path,
		/// ending on it, and that the dirt stops at a field's and pen's fence
		/// </summary>
		[Fact]
		public void LaysFarmPaths()
		{
			CityPlan plan = CityPlanTests.Make(42);
			int wanted = 0;
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				wanted += farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse || thing.Kind == CityFarms.Kind.Field || thing.Kind == CityFarms.Kind.Pen || thing.Kind == CityFarms.Kind.Apiary || thing.Kind == CityFarms.Kind.Windmill).Count;
				foreach (CityFarms.Thing thing in farm.Things)
				{
					if (thing.Kind == CityFarms.Kind.Field)
					{
						Assert.False(plan.OnFarmPath(thing.Center));
					}
				}
			}
			Assert.Equal(wanted, plan.FarmPaths.Count);
			foreach (KeyValuePair<Vector2, Vector2> path in plan.FarmPaths)
			{
				Assert.True(plan.Farms.Exists((CityFarms.Farm farm) => farm.Path.Grow(0.01f).Contains(path.Value)));
			}
		}

		/// <summary>
		/// Checks that a thing goes on the terrace it lies within, reaches the last one out under it when the ground
		/// there is near its height, starts a new one only past a long enough ramp and no more than MostStep higher, and
		/// never goes across or onto a ramp - unless it may go on the last terrace however the ground lies
		/// </summary>
		[Fact]
		public void PicksTerraces()
		{
			List<CityFarms.Terrace> terraces = new List<CityFarms.Terrace>
			{
				new CityFarms.Terrace { From = 50f, To = 70f, Level = 0f },
				new CityFarms.Terrace { From = 76f, To = 90f, Level = 3f }
			};
			Assert.True(CityFarms.TerraceFor(terraces, 55f, 65f, 9f, false, out CityFarms.TerraceStep step));
			Assert.Equal(0, step.Index);
			Assert.Equal(0f, step.Level);
			Assert.False(CityFarms.TerraceFor(terraces, 65f, 80f, 3f, false, out step));
			Assert.False(CityFarms.TerraceFor(terraces, 72f, 80f, 3f, false, out step));
			Assert.True(CityFarms.TerraceFor(terraces, 85f, 100f, 3f + CityFarms.TerraceSlack, false, out step));
			Assert.Equal(1, step.Index);
			Assert.Equal(100f, step.To);
			Assert.False(CityFarms.TerraceFor(terraces, 85f, 100f, 6f, false, out step));
			Assert.True(CityFarms.TerraceFor(terraces, 85f, 100f, 6f, true, out step));
			Assert.Equal(3f, step.Level);
			float ramp = CityFarms.MostStep * CityFarms.RampRun;
			Assert.False(CityFarms.TerraceFor(terraces, 90f + ramp - 0.5f, 110f, 20f, false, out step));
			Assert.True(CityFarms.TerraceFor(terraces, 90f + ramp, 110f, 20f, false, out step));
			Assert.Equal(-1, step.Index);
			Assert.Equal(3f + CityFarms.MostStep, step.Level);
			Assert.Equal(3f + CityFarms.MostStep, CityFarms.TakeTerrace(terraces, step));
			Assert.Equal(3, terraces.Count);
			Assert.Equal(90f + ramp, terraces[2].From);
		}

		/// <summary>
		/// Checks that a farm's ground is flat across each terrace, climbs straight across the ramp between two, and
		/// keeps the first terrace's height nearer in and the last's farther out
		/// </summary>
		[Fact]
		public void LevelsTerraces()
		{
			List<CityFarms.Terrace> terraces = new List<CityFarms.Terrace>
			{
				new CityFarms.Terrace { From = 50f, To = 70f, Level = 0f },
				new CityFarms.Terrace { From = 76f, To = 90f, Level = 3f }
			};
			Assert.Equal(0f, CityFarms.TerraceLevel(terraces, 10f));
			Assert.Equal(0f, CityFarms.TerraceLevel(terraces, 70f));
			Assert.Equal(1.5f, CityFarms.TerraceLevel(terraces, 73f), 3);
			Assert.Equal(3f, CityFarms.TerraceLevel(terraces, 76f));
			Assert.Equal(3f, CityFarms.TerraceLevel(terraces, 200f));
		}

		/// <summary>
		/// Checks that the ground table averages the cells under a box, and takes the nearest cell for a box too small to
		/// take in a cell's middle
		/// </summary>
		[Fact]
		public void AveragesGround()
		{
			CityFarms.GroundTable table = new CityFarms.GroundTable(CityLayout.Box.Of(Vector2.zero, new Vector2(20f, 10f)), (Vector2 point) => point.x);
			Assert.Equal(10f, table.Average(CityLayout.Box.Of(Vector2.zero, new Vector2(20f, 10f))), 3);
			Assert.Equal(4f, table.Average(CityLayout.Box.Of(new Vector2(2f, 0f), new Vector2(6f, 10f))), 3);
			Assert.Equal(7f, table.Average(CityLayout.Box.Of(new Vector2(7.2f, 2f), new Vector2(7.6f, 2.5f))), 3);
		}

		/// <summary>
		/// Checks that farms on ground rising or falling away from the city, as far as a side with a farm can (see
		/// CitySites.FarmRise), step up or down it in terraces where they fit - everything still placed, the city's ground
		/// within the reach its site is picked for, each thing flat on its terrace with the ground leveled around it, no
		/// terrace climbing more than MostStep from the one before it, each ramp long enough to climb it, and the first
		/// terrace at the city's height
		/// </summary>
		/// <param name="rises">Whether the ground rises away from the city, or falls</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TerracesSlopingGround(bool rises)
		{
			float slope = (rises ? 1f : -1f) * CitySites.FarmRise / (CitySites.SiteReach - 70f);
			System.Func<Vector2, float> sloping = (Vector2 point) => 30f + slope * Mathf.Max(0f, Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) - 70f);
			bool stepped = false;
			foreach (int seed in new[] { 1, 3, 42 })
			{
				CityPlan flat = CityPlanTests.Make(seed);
				CityPlan plan = CityPlan.Make(CityPlanTests.Designs(), seed, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, null, sloping);
				Assert.Equal(30f, plan.Level);
				Assert.Equal(2, plan.Farms.Count);
				float reach = Mathf.Max(-plan.Site.Min.x, plan.Site.Max.x, -plan.Site.Min.y, plan.Site.Max.y);
				Assert.True(reach <= CitySites.SiteReach, "the site reaches " + reach);
				for (int i = 0; i < plan.Farms.Count; i++)
				{
					CityFarms.Farm farm = plan.Farms[i];
					Assert.Equal(flat.Farms[i].Things.Count, farm.Things.Count);
					Assert.Equal(0f, farm.Terraces[0].Level);
					for (int t = 1; t < farm.Terraces.Count; t++)
					{
						CityFarms.Terrace before = farm.Terraces[t - 1];
						CityFarms.Terrace terrace = farm.Terraces[t];
						float climb = Mathf.Abs(terrace.Level - before.Level);
						Assert.True(climb <= CityFarms.MostStep + 0.001f);
						Assert.True(terrace.From - before.To >= climb * CityFarms.RampRun - 0.001f);
						stepped = true;
					}
					foreach (CityFarms.Thing thing in farm.Things)
					{
						foreach (Vector2 corner in new[] { thing.Box.Min, thing.Box.Max, new Vector2(thing.Box.Min.x, thing.Box.Max.y), new Vector2(thing.Box.Max.x, thing.Box.Min.y) })
						{
							Vector2 margin = corner + (corner - thing.Box.Center).normalized * (CityPlan.FarmMargin - 0.01f);
							Assert.Equal(thing.Level, farm.LevelAt(margin), 3);
						}
						Assert.Equal(thing.Level, plan.GroundAt(thing.Center, sloping(thing.Center) - plan.Level), 3);
					}
				}
			}
			Assert.True(stepped, "no farm stepped with the sloping ground");
		}

		/// <summary>
		/// Checks that farms on ground dropping away under the water are raised out of it, past the 8 meters the game lets
		/// players raise ground - whether it drops gently enough for terraces to follow it or not - with everything still
		/// placed, all the ground each farm levels at least CitySites.AboveWater over the water, no way out from its gate
		/// steeper than 1 in 2, and its banks meeting the world's ground at the edge of the city's
		/// </summary>
		/// <param name="level">The city's height, the water's being 30</param>
		/// <param name="slope">How far the ground drops for each meter out past the walls, in meters</param>
		[Theory]
		[InlineData(32f, 0.2f)]
		[InlineData(34f, 0.2f)]
		[InlineData(32f, 1f)]
		[InlineData(45f, 1f)]
		public void RaisesFarmsOutOfTheWater(float level, float slope)
		{
			const float water = 30f;
			const float seabed = 12f;
			System.Func<Vector2, float> shore = (Vector2 point) => Mathf.Max(seabed, level - slope * Mathf.Max(0f, Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) - 70f));
			CityPlan flat = CityPlanTests.Make(42);
			CityPlan plan = CityPlan.Make(CityPlanTests.Designs(), 42, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, null, shore, null, water);
			Assert.Equal(level, plan.Level);
			Assert.Equal(2, plan.Farms.Count);
			float mostRaised = 0f;
			for (int i = 0; i < plan.Farms.Count; i++)
			{
				CityFarms.Farm farm = plan.Farms[i];
				Assert.Equal(flat.Farms[i].Things.Count, farm.Things.Count);
				CityLayout.Box moat = plan.Walls.Line.Grow(plan.MoatTo);
				foreach (CityLayout.Box piece in farm.Ground)
				{
					for (float x = piece.Min.x; x <= piece.Max.x; x += 2f)
					{
						for (float z = piece.Min.y; z <= piece.Max.y; z += 2f)
						{
							Vector2 point = new Vector2(x, z);
							if (moat.Contains(point))
							{
								continue;
							}
							float height = CityGround.HeightAt(plan, point, shore(point), plan.Level);
							Assert.True(height >= water + CitySites.AboveWater - 0.01f, "the farm's ground at " + point + " stands at " + height);
							mostRaised = Mathf.Max(mostRaised, height - shore(point));
						}
					}
				}
				float pathFrom = Mathf.Min(Vector2.Dot(farm.Path.Min, farm.Out), Vector2.Dot(farm.Path.Max, farm.Out)) + plan.MoatTo + 0.1f;
				float pathTo = Mathf.Max(Vector2.Dot(farm.Path.Min, farm.Out), Vector2.Dot(farm.Path.Max, farm.Out));
				for (float distance = pathFrom; distance + 0.5f <= pathTo; distance += 0.5f)
				{
					float climb = farm.LevelAt(farm.Out * (distance + 0.5f)) - farm.LevelAt(farm.Out * distance);
					Assert.True(Mathf.Abs(climb) <= 0.5f / CityFarms.RampRun + 0.01f, "the path climbs " + climb + " at " + distance);
				}
				CityLayout.Box edge = farm.Box.Grow(CityPlan.FarmMargin + CityPlan.FarmBankMax);
				Vector2 outermost = farm.Out * CityLayout.Reach(edge, farm.Side);
				Assert.Equal(shore(outermost), CityGround.HeightAt(plan, outermost, shore(outermost), plan.Level), 0.01f);
			}
			Assert.True(mostRaised > CityPlan.MoatDepth, "the ground was raised no more than " + mostRaised);
		}

		/// <summary>
		/// Checks that a farm's thing keeps the city's ground within the reach its site is picked for, on either axis and
		/// either side, counting the ground leveled and banked past it
		/// </summary>
		/// <param name="room">How far the city may reach past the usual size</param>
		[Theory]
		[InlineData(0)]
		[InlineData(CitySize.MostRoom)]
		public void KeepsThingsInSite(int room)
		{
			CitySize size = CitySize.Of(room);
			float reach = CitySites.SiteReach + room - CityPlan.FarmMargin - CityPlan.FarmBankMax;
			Assert.True(CityFarms.InSite(CityLayout.Box.Of(new Vector2(reach - 10f, -20f), new Vector2(reach, 20f)), size));
			Assert.True(CityFarms.InSite(CityLayout.Box.Of(new Vector2(-20f, -reach), new Vector2(20f, -reach + 10f)), size));
			Assert.False(CityFarms.InSite(CityLayout.Box.Of(new Vector2(reach - 10f, -20f), new Vector2(reach + 0.5f, 20f)), size));
			Assert.False(CityFarms.InSite(CityLayout.Box.Of(new Vector2(-reach - 0.5f, 0f), new Vector2(-reach + 10f, 10f)), size));
			Assert.False(CityFarms.InSite(CityLayout.Box.Of(new Vector2(0f, reach - 10f), new Vector2(10f, reach + 0.5f)), size));
		}

		/// <summary>
		/// Checks that a windmill's hub is sheltered only in the directions the game looks in that pass through something
		/// tall within reach - straight across and climbing toward a tall thing beside it, only straight across toward one
		/// a little taller than the hub, and not at all by one lower than the hub, past reach or off to the side
		/// </summary>
		[Fact]
		public void ShelterLooksTheGamesWays()
		{
			Vector2 hub = Vector2.zero;
			float height = CityFarms.HubHeight;
			Assert.Equal(0, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall>()));
			CityFarms.Tall tower = new CityFarms.Tall { Box = CityLayout.Box.Of(new Vector2(10f, -1f), new Vector2(12f, 1f)), Bottom = 0f, Top = 100f };
			Assert.Equal(2, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { tower }));
			CityFarms.Tall shed = new CityFarms.Tall { Box = tower.Box, Bottom = 0f, Top = height + 5f };
			Assert.Equal(1, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { shed }));
			CityFarms.Tall low = new CityFarms.Tall { Box = tower.Box, Bottom = 0f, Top = height - 1f };
			Assert.Equal(0, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { low }));
			CityFarms.Tall far = new CityFarms.Tall { Box = CityLayout.Box.Of(new Vector2(CityFarms.ShelterReach + 1f, -1f), new Vector2(CityFarms.ShelterReach + 3f, 1f)), Bottom = 0f, Top = 100f };
			Assert.Equal(0, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { far }));
			CityFarms.Tall between = new CityFarms.Tall { Box = CityLayout.Box.Of(new Vector2(19f, 7f), new Vector2(21f, 9f)), Bottom = 0f, Top = 100f };
			Assert.Equal(0, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { between }));
			CityFarms.Tall diagonal = new CityFarms.Tall { Box = CityLayout.Box.Of(new Vector2(9f, 9f), new Vector2(11f, 11f)), Bottom = 0f, Top = 100f };
			Assert.Equal(2, CityFarms.Sheltered(hub, height, new List<CityFarms.Tall> { diagonal }));
		}

		/// <summary>
		/// Checks that a design's top is its highest piece's middle and a little more, and that a city's walls stand
		/// taller than a windmill's hub, so they shelter one beside them
		/// </summary>
		[Fact]
		public void MeasuresHeights()
		{
			CityFarms.Heights heights = CityFarms.Measure(CityPlanTests.Designs());
			Assert.True(heights.Walls > CityFarms.HubHeight);
			Assert.True(heights.Towers > heights.Walls);
			Assert.True(heights.TowerHalf > 0f);
			Assert.True(heights.Farmhouse > 0f);
			Assert.Equal(0f, CityFarms.DesignTop(null));
		}

		/// <summary>
		/// Checks that the other windmills shelter each farm's windmill in at most one of the directions the game looks
		/// in from its hub, so each one grinds nearly as fast as the walls and farmhouses around it let it
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(42)]
		public void WindmillsBarelyShelterEachOther(int seed)
		{
			CityPlan plan = CityPlanTests.Make(seed);
			CityFarms.Heights heights = CityFarms.Measure(CityPlanTests.Designs());
			List<CityFarms.Thing> windmills = new List<CityFarms.Thing>();
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				windmills.AddRange(farm.Things.FindAll((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Windmill));
			}
			Assert.Equal(plan.Farms.Count * CityFarms.WindmillCount, windmills.Count);
			foreach (CityFarms.Thing windmill in windmills)
			{
				List<CityFarms.Tall> others = new List<CityFarms.Tall>();
				foreach (CityFarms.Thing other in windmills)
				{
					if (other != windmill && CityFarms.TallOf(other, heights, out CityFarms.Tall tall))
					{
						others.Add(tall);
					}
				}
				Assert.InRange(CityFarms.Sheltered(windmill.Center, windmill.Level + CityFarms.HubHeight, others), 0, 1);
			}
		}

		/// <summary>
		/// Checks that the fields noted on a city's anchor read back as written
		/// </summary>
		[Fact]
		public void WritesFields()
		{
			List<CityFarms.FieldRecord> fields = new List<CityFarms.FieldRecord>
			{
				new CityFarms.FieldRecord { Center = new Vector3(1f, 2f, 3f), Yaw = 90f, Crop = "Onion", Columns = 19, Rows = 20, Spacing = 0.75f, Side = 2 },
				new CityFarms.FieldRecord { Center = new Vector3(-4f, 5f, 6f), Yaw = 270f, Crop = "Flax", Columns = 5, Rows = 10, Spacing = 1f, Side = 1 }
			};
			List<CityFarms.FieldRecord> read = CityFarms.ReadFields(CityFarms.WriteFields(fields));
			Assert.Equal(fields, read);
			Assert.Empty(CityFarms.ReadFields(null));
		}
	}
}
