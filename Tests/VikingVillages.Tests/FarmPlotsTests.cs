using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's fields are laid out - their fence and gate, the spots of their beds, how they're turned and
	/// written down, and how the crops are paired into plots
	/// </summary>
	public class FarmPlotsTests
	{
		/// <summary>
		/// How much a distance can be off from float rounding, in meters
		/// </summary>
		private const float Tolerance = 0.001f;

		/// <summary>
		/// How the tests' carrots grow - a crop grown from seeds, its plants 0.74 meters apart
		/// </summary>
		/// <returns>How it grows</returns>
		private static Crops.Growth Carrots()
		{
			return(new Crops.Growth { Crop = Crops.Find("Carrot"), Cost = "CarrotSeeds", CostAmount = 1, SeedCost = "Carrot", SeedCostAmount = 1, Spacing = 0.74f });
		}

		/// <summary>
		/// How the tests' barley grows - sown from itself, its plants 0.95 meters apart
		/// </summary>
		/// <returns>How it grows</returns>
		private static Crops.Growth Barley()
		{
			return(new Crops.Growth { Crop = Crops.Find("Barley"), Cost = "Barley", CostAmount = 1, Spacing = 0.95f });
		}

		/// <summary>
		/// Gets how a crop grows in the tests, by its key
		/// </summary>
		/// <param name="key">The crop's key</param>
		/// <returns>How it grows, or null for a crop the tests don't grow</returns>
		private static Crops.Growth GrowthOf(string key)
		{
			switch (key)
			{
				case "Carrot":
					return(Carrots());
				case "Barley":
					return(Barley());
				case "Vineberry":
					return(new Crops.Growth { Crop = Crops.Find("Vineberry"), Cost = "VineberrySeeds", CostAmount = 1, Spacing = 1f });
				case "Kale":
					return(new Crops.Growth { Crop = Crops.Find("Kale"), Cost = "KaleSeeds", CostAmount = 1, SeedCost = "KaleSeeds", SeedCostAmount = 1, Spacing = 0.95f });
			}
			return(null);
		}

		/// <summary>
		/// Checks that a plot written down reads back the same
		/// </summary>
		[Fact]
		public void PlotsReadBackAsWritten()
		{
			List<FarmPlots.Plot> plots = new List<FarmPlots.Plot>
			{
				new FarmPlots.Plot { Center = new Vector3(10f, 32f, -4f), Yaw = 45f, Beds = new List<string> { "Carrot", "Turnip" } },
				new FarmPlots.Plot { Center = new Vector3(-20f, 30f, 8f), Yaw = -120f, Beds = new List<string> { "Vineberry" } }
			};
			List<FarmPlots.Plot> read = FarmPlots.Read(FarmPlots.Write(plots));
			Assert.Equal(2, read.Count);
			for (int i = 0; i < plots.Count; i++)
			{
				Assert.Equal(plots[i].Center, read[i].Center);
				Assert.Equal(plots[i].Yaw, read[i].Yaw);
				Assert.Equal(plots[i].Beds, read[i].Beds);
			}
		}

		/// <summary>
		/// Checks that nothing written reads as no plots
		/// </summary>
		[Fact]
		public void NothingReadsAsNoPlots()
		{
			Assert.Empty(FarmPlots.Read(null));
			Assert.Empty(FarmPlots.Read(new byte[0]));
		}

		/// <summary>
		/// Checks that a plot's fence closes it in, a section every 2 meters of each side, with one gate on the side
		/// facing the farm's middle
		/// </summary>
		/// <param name="beds">How many beds the plot has</param>
		/// <param name="sections">How many sections its fence has</param>
		[Theory]
		[InlineData(1, 16)]
		[InlineData(2, 24)]
		public void FenceClosesThePlotWithOneGate(int beds, int sections)
		{
			List<FarmPlots.Section> fence = FarmPlots.Fence(beds);
			Vector2 half = FarmPlots.FenceHalf(beds);
			Assert.Equal(sections, fence.Count);
			Assert.Single(fence, (FarmPlots.Section section) => section.Gate);
			FarmPlots.Section gate = fence.Single((FarmPlots.Section section) => section.Gate);
			Assert.Equal(half.x, gate.Local.x, 3);
			Assert.True(gate.Along);
			Assert.Equal(fence.Count, fence.Select((FarmPlots.Section section) => section.Local).Distinct().Count());
		}

		/// <summary>
		/// Checks that turning a plot's frame matches how Unity turns about the vertical - a quarter turn takes forward to
		/// the right, and the right to the back
		/// </summary>
		[Fact]
		public void TurnMatchesUnity()
		{
			Vector3 forward = FarmPlots.Turn(new Vector3(0f, 0f, 1f), 90f);
			Vector3 right = FarmPlots.Turn(new Vector3(1f, 0f, 0f), 90f);
			Assert.True(Vector3.Distance(forward, new Vector3(1f, 0f, 0f)) < Tolerance);
			Assert.True(Vector3.Distance(right, new Vector3(0f, 0f, -1f)) < Tolerance);
		}

		/// <summary>
		/// Checks that a plot turned toward a point has its gate side facing it
		/// </summary>
		/// <param name="x">The point's offset east</param>
		/// <param name="z">Its offset north</param>
		[Theory]
		[InlineData(10f, 0f)]
		[InlineData(0f, 10f)]
		[InlineData(-7f, -3f)]
		[InlineData(4f, -9f)]
		public void GateSideFacesThePoint(float x, float z)
		{
			Vector3 center = new Vector3(5f, 0f, 5f);
			Vector3 toward = center + new Vector3(x, 0f, z);
			float yaw = FarmPlots.YawToward(center, toward);
			Vector3 gateSide = FarmPlots.Turn(new Vector3(1f, 0f, 0f), yaw);
			Assert.True(Vector3.Distance(gateSide, new Vector3(x, 0f, z).normalized) < Tolerance);
		}

		/// <summary>
		/// Checks that every spot of a plot's beds stands far enough in from its fence for the plant to grow - the
		/// fence's own reach and half a meter more, the room a plant needs
		/// </summary>
		/// <param name="first">The first bed's crop</param>
		/// <param name="second">The second bed's crop, or null for a plot of one bed</param>
		[Theory]
		[InlineData("Carrot", null)]
		[InlineData("Carrot", "Barley")]
		[InlineData("Barley", "Carrot")]
		[InlineData("Vineberry", null)]
		public void SpotsStayClearOfTheFence(string first, string second)
		{
			FarmPlots.Plot plot = new FarmPlots.Plot { Center = new Vector3(3f, 10f, -2f), Yaw = 30f, Beds = new List<string> { first } };
			if (second != null)
			{
				plot.Beds.Add(second);
			}
			List<FarmPlots.Spot> spots = FarmPlots.Spots(plot, GrowthOf);
			Vector2 half = FarmPlots.FenceHalf(plot.Beds.Count);
			Assert.NotEmpty(spots);
			foreach (FarmPlots.Spot spot in spots)
			{
				Vector3 local = FarmPlots.Turn(spot.Position - plot.Center, -plot.Yaw);
				Assert.True(Mathf.Abs(local.x) <= half.x - FarmPlots.FenceReach - 0.5f + Tolerance);
				Assert.True(Mathf.Abs(local.z) <= half.y - FarmPlots.FenceReach - 0.5f + Tolerance);
			}
		}

		/// <summary>
		/// Checks that a bed of a crop grown from seeds keeps about a quarter of its spots for seed plants, and a crop
		/// sown from itself none
		/// </summary>
		[Fact]
		public void AQuarterOfTheSpotsGrowSeeds()
		{
			List<FarmPlots.Spot> carrots = FarmPlots.Spots(new FarmPlots.Plot { Beds = new List<string> { "Carrot" } }, GrowthOf);
			List<FarmPlots.Spot> barley = FarmPlots.Spots(new FarmPlots.Plot { Beds = new List<string> { "Barley" } }, GrowthOf);
			Assert.Equal(64, carrots.Count);
			Assert.Equal(16, carrots.Count((FarmPlots.Spot spot) => spot.Seed));
			Assert.Equal(36, barley.Count);
			Assert.DoesNotContain(barley, (FarmPlots.Spot spot) => spot.Seed);
		}

		/// <summary>
		/// Checks that a bed of a crop grown from seeds gives back what planting all of it again takes, at 3 seeds a seed
		/// plant - carrot seeds for its carrots, and kale seeds for its kale and its seed plants
		/// </summary>
		/// <param name="crop">The crop</param>
		[Theory]
		[InlineData("Carrot")]
		[InlineData("Kale")]
		public void ABedGivesBackItsSeeds(string crop)
		{
			Crops.Growth growth = GrowthOf(crop);
			List<FarmPlots.Spot> spots = FarmPlots.Spots(new FarmPlots.Plot { Beds = new List<string> { crop } }, GrowthOf);
			int seedPlants = spots.Count((FarmPlots.Spot spot) => spot.Seed);
			int taken = spots.Count((FarmPlots.Spot spot) => VillageLife.SpotCost(growth, spot.Seed, out int _) == growth.Cost);
			Assert.True(seedPlants * 3 >= taken, seedPlants + " seed plants give " + seedPlants * 3 + " seeds, and planting again takes " + taken);
			Assert.True(seedPlants < spots.Count / 2);
		}

		/// <summary>
		/// Checks that two crops share a plot, an odd one has a plot of its own, and a vine always does
		/// </summary>
		[Fact]
		public void CropsArePairedIntoPlots()
		{
			List<Crops.Crop> crops = new List<string> { "Kale", "Oats", "Poteitr", "Vineberry" }.Select(Crops.Find).ToList();
			Assert.Equal(new List<int> { 2, 1, 1 }, FarmPlots.PlotSizes(crops));
			Assert.Equal(new List<int> { 2 }, FarmPlots.PlotSizes(crops.Take(2).ToList()));
			Assert.Empty(FarmPlots.PlotSizes(new List<Crops.Crop>()));
		}

		/// <summary>
		/// Checks that a farm takes in more ground for more crops, and none for none
		/// </summary>
		[Fact]
		public void MoreCropsTakeMoreGround()
		{
			List<Crops.Crop> two = new List<string> { "Kale", "Oats" }.Select(Crops.Find).ToList();
			List<Crops.Crop> four = new List<string> { "Kale", "Oats", "Poteitr", "Carrot" }.Select(Crops.Find).ToList();
			Assert.Equal(0f, FarmPlots.ExtraArea(new List<Crops.Crop>()));
			Assert.True(FarmPlots.ExtraArea(four) > FarmPlots.ExtraArea(two));
			Assert.True(FarmPlots.ExtraArea(two) > 0f);
		}

		/// <summary>
		/// Checks that the vines of a bed stand far enough apart to spread and close enough to the fence to climb it - at
		/// least 1.8 meters from each other, and within 1.8 meters of the fence's line
		/// </summary>
		[Fact]
		public void VinesSpreadAndReachTheFence()
		{
			Vector2 half = FarmPlots.SingleHalf;
			foreach (Vector2 vine in Crops.VineSpots)
			{
				float toFence = Mathf.Min(half.x - Mathf.Abs(vine.x), half.y - Mathf.Abs(vine.y));
				Assert.True(toFence <= 1.8f);
				Assert.True(toFence >= FarmPlots.FenceReach + 0.5f);
				foreach (Vector2 other in Crops.VineSpots)
				{
					if (other != vine)
					{
						Assert.True(Vector2.Distance(vine, other) >= 1.8f);
					}
				}
			}
		}

		/// <summary>
		/// Checks that a point inside a plot's fence is found in it, and one outside isn't
		/// </summary>
		[Fact]
		public void PointsAreFoundInTheirPlot()
		{
			FarmPlots.Plot plot = new FarmPlots.Plot { Center = new Vector3(20f, 0f, 20f), Yaw = 60f, Beds = new List<string> { "Carrot", "Barley" } };
			List<FarmPlots.Plot> plots = new List<FarmPlots.Plot> { plot };
			Assert.Same(plot, FarmFields.PlotAt(plots, FarmPlots.ToWorld(plot, new Vector2(3f, 7f))));
			Assert.Null(FarmFields.PlotAt(plots, FarmPlots.ToWorld(plot, new Vector2(5f, 0f))));
			Assert.Null(FarmFields.PlotAt(plots, FarmPlots.ToWorld(plot, new Vector2(0f, 9f))));
		}

		/// <summary>
		/// Checks that a house over the ground a field or pen of the farm being generated keeps overlaps it, one beside it
		/// doesn't, and that the next farm starts with none planned
		/// </summary>
		[Fact]
		public void HousesOverlapOnlyTheirOwnFarmsPlots()
		{
			VillageLayout.Footprint over = new VillageLayout.Footprint { Center = new Vector3(25f, 0f, 0f), Rotation = Quaternion.identity, Half = new Vector2(6f, 8f) };
			VillageLayout.Footprint beside = new VillageLayout.Footprint { Center = new Vector3(32f, 0f, 0f), Rotation = Quaternion.identity, Half = new Vector2(6f, 8f) };
			FarmPlots.StartFarm();
			Assert.False(FarmPlots.OverlapsPlanned(over));
			FarmPlots.Reserve(new VillageLayout.Footprint { Center = new Vector3(20f, 0f, 0f), Rotation = Quaternion.identity, Half = new Vector2(5f, 5f) });
			Assert.True(FarmPlots.OverlapsPlanned(over));
			Assert.False(FarmPlots.OverlapsPlanned(beside));
			FarmPlots.StartFarm();
			Assert.False(FarmPlots.OverlapsPlanned(over));
		}

		/// <summary>
		/// Checks that a field's ground has to stand clear of the water, unless its village's ground is raised out of the
		/// water, when it can be as far under it as the raising lifts it
		/// </summary>
		[Fact]
		public void RaisedVillagesTakeFieldsByTheWater()
		{
			Assert.Equal(30f + FarmPlots.WaterClearance, FarmPlots.LowestGround(30f, false), 4);
			Assert.Equal(30f + FarmPlots.WaterClearance - VillagePaths.MaxFlatten, FarmPlots.LowestGround(30f, true), 4);
		}

		/// <summary>
		/// Checks that the rings a field, pen or windmill is tried on go out from the first ring to the reach, then in from
		/// it to the least distance
		/// </summary>
		[Fact]
		public void RingsGoOutFromTheFirstThenIn()
		{
			Assert.Equal(new List<float> { 20f, 23f, 26f, 29f, 17f, 14f }, FarmPlots.RingDistances(13f, 20f, 30f));
		}

		/// <summary>
		/// Checks that a first ring outside the least and most distances is moved into them, and that a reach short of the
		/// least distance has no rings
		/// </summary>
		[Fact]
		public void FirstRingStaysInRange()
		{
			Assert.Equal(new List<float> { 10f, 13f, 16f, 19f }, FarmPlots.RingDistances(10f, 5f, 20f));
			Assert.Equal(new List<float> { 20f, 17f, 14f, 11f }, FarmPlots.RingDistances(10f, 40f, 20f));
			Assert.Empty(FarmPlots.RingDistances(10f, 15f, 8f));
		}

		/// <summary>
		/// Checks that a ring has at least 8 spots and no more than 4 meters between them around it
		/// </summary>
		/// <param name="distance">The ring's distance, in meters</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(13f)]
		[InlineData(40f)]
		public void RingSpotsAreClose(float distance)
		{
			int count = FarmPlots.RingSpots(distance);
			Assert.True(count >= 8);
			Assert.True(2f * Mathf.PI * distance / count <= 4f);
		}

		/// <summary>
		/// Checks that the spots tried stand on each ring in turn, level with the farm's middle, the first of a ring at its
		/// turn - north for none
		/// </summary>
		[Fact]
		public void SpotsStandOnTheirRings()
		{
			Vector3 middle = new Vector3(100f, 30f, -50f);
			List<float> distances = FarmPlots.RingDistances(13f, 20f, 30f);
			List<Vector3> spots = FarmPlots.SpotsOutward(middle, 13f, 20f, 30f, () => 0f);
			Assert.Equal(distances.Sum((float distance) => FarmPlots.RingSpots(distance)), spots.Count);
			int index = 0;
			foreach (float distance in distances)
			{
				Vector3 first = spots[index];
				Assert.Equal(middle.x, first.x, 3);
				Assert.Equal(middle.z + distance, first.z, 3);
				for (int i = 0; i < FarmPlots.RingSpots(distance); i++)
				{
					Vector3 spot = spots[index + i];
					Assert.Equal(middle.y, spot.y, 3);
					Assert.Equal(distance, Vector3.Distance(middle, spot), 3);
				}
				index += FarmPlots.RingSpots(distance);
			}
		}
	}
}
