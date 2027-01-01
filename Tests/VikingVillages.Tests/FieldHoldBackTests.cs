using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a village holds back in its chests to plant its fields with (see VillageLife.CountHeld and SpotCost)
	/// </summary>
	public class FieldHoldBackTests
	{
		/// <summary>
		/// How carrots grow - from carrot seeds, with a seed spot growing seeds from a carrot
		/// </summary>
		private static readonly Crops.Growth Carrots = new Crops.Growth { Cost = "CarrotSeeds", CostAmount = 1, SeedCost = "Carrot", SeedCostAmount = 1 };

		/// <summary>
		/// How barley grows - from barley itself, with no seed spots
		/// </summary>
		private static readonly Crops.Growth Barley = new Crops.Growth { Cost = "Barley", CostAmount = 1 };

		/// <summary>
		/// Looks up the tests' crops by name
		/// </summary>
		/// <param name="crop">The crop's name</param>
		/// <returns>How it grows, or null for one the tests don't know</returns>
		private static Crops.Growth GrowthOf(string crop)
		{
			switch (crop)
			{
				case "Carrot":
					return(Carrots);
				case "Barley":
					return(Barley);
				default:
					return(null);
			}
		}

		/// <summary>
		/// Makes a spot of the fields
		/// </summary>
		/// <param name="crop">The crop's name</param>
		/// <param name="seed">Whether it grows seeds</param>
		/// <returns>The spot</returns>
		private static FarmPlots.Spot Spot(string crop, bool seed = false)
		{
			return(new FarmPlots.Spot { Position = Vector3.zero, Crop = crop, Seed = seed });
		}

		/// <summary>
		/// Checks that a spot takes its crop's seeds, a seed spot the crop itself, a seed spot of a crop with no seed cost
		/// its seeds, and a crop that isn't known nothing
		/// </summary>
		[Fact]
		public void SpotCostTakesSeedsOrTheCrop()
		{
			Assert.Equal("CarrotSeeds", VillageLife.SpotCost(Carrots, false, out int seeds));
			Assert.Equal(1, seeds);
			Assert.Equal("Carrot", VillageLife.SpotCost(Carrots, true, out int carrots));
			Assert.Equal(1, carrots);
			Assert.Equal("Barley", VillageLife.SpotCost(Barley, true, out int barley));
			Assert.Equal(1, barley);
			Assert.Null(VillageLife.SpotCost(null, false, out int none));
			Assert.Equal(0, none);
		}

		/// <summary>
		/// Checks that the spots' costs are summed by what they take, leaving out crops that aren't known, and added to
		/// what's already held back
		/// </summary>
		[Fact]
		public void CountHeldSumsTheSpotsCosts()
		{
			Dictionary<string, int> held = new Dictionary<string, int> { { "Barley", 5 } };
			List<FarmPlots.Spot> spots = new List<FarmPlots.Spot> { Spot("Carrot"), Spot("Carrot"), Spot("Carrot", true), Spot("Barley"), Spot("Barley"), Spot("Unknown") };
			VillageLife.CountHeld(held, spots, GrowthOf);
			Assert.Equal(3, held.Count);
			Assert.Equal(2, held["CarrotSeeds"]);
			Assert.Equal(1, held["Carrot"]);
			Assert.Equal(7, held["Barley"]);
		}

		/// <summary>
		/// Checks that a city's reserve counts every spot of its fields in every quarter - its seed spots the crop itself,
		/// the rest its seeds - and nothing for a crop that isn't known
		/// </summary>
		[Fact]
		public void CityReserveCountsEverySpot()
		{
			List<CityFarms.FieldRecord> fields = new List<CityFarms.FieldRecord>
			{
				new CityFarms.FieldRecord { Center = new Vector3(10f, 0f, 10f), Yaw = 0f, Crop = "Carrot", Columns = 4, Rows = 8, Spacing = 1f },
				new CityFarms.FieldRecord { Center = new Vector3(-10f, 0f, 10f), Yaw = 90f, Crop = "Barley", Columns = 5, Rows = 8, Spacing = 1f },
				new CityFarms.FieldRecord { Center = new Vector3(0f, 0f, -10f), Yaw = 0f, Crop = "Unknown", Columns = 3, Rows = 4, Spacing = 1f }
			};
			List<FarmPlots.Spot>[] byQuarter = CityFields.SpotsByQuarter(fields, (string crop) => crop == "Carrot");
			int seedSpots = 0;
			foreach (List<FarmPlots.Spot> spots in byQuarter)
			{
				seedSpots += spots.FindAll((FarmPlots.Spot spot) => spot.Seed).Count;
			}
			Dictionary<string, int> reserve = VillageLife.CountReserve(byQuarter, GrowthOf);
			Assert.True(seedSpots > 0);
			Assert.Equal(3, reserve.Count);
			Assert.Equal(seedSpots, reserve["Carrot"]);
			Assert.Equal(4 * 8 - seedSpots, reserve["CarrotSeeds"]);
			Assert.Equal(5 * 8, reserve["Barley"]);
		}

		/// <summary>
		/// Checks that no spots to plant hold nothing back
		/// </summary>
		[Fact]
		public void CountHeldOfNoSpotsHoldsNothing()
		{
			Dictionary<string, int> held = new Dictionary<string, int>();
			VillageLife.CountHeld(held, new List<FarmPlots.Spot>(), GrowthOf);
			Assert.Empty(held);
		}

		/// <summary>
		/// Checks that a viking setting out to tend the fields takes from the chests only what the spots it plants take
		/// beyond what its harvest gives and what it carries, never less than none
		/// </summary>
		[Fact]
		public void TakesOnlyTheSeedsTheHarvestDoesNotGive()
		{
			Assert.Equal(5, VillageLife.SeedsToTake(10, 3, 2, 1));
			Assert.Equal(10, VillageLife.SeedsToTake(10, 0, 0, 1));
			Assert.Equal(300, VillageLife.SeedsToTake(300, 0, 0, 1));
			Assert.Equal(0, VillageLife.SeedsToTake(4, 0, 4, 1));
			Assert.Equal(0, VillageLife.SeedsToTake(2, 5, 0, 1));
			Assert.Equal(0, VillageLife.SeedsToTake(0, 0, 0, 1));
			Assert.Equal(70, VillageLife.SeedsToTake(360, 60, 30, 3));
			Assert.Equal(0, VillageLife.SeedsToTake(360, 60, 150, 3));
		}

		/// <summary>
		/// Checks that vikings planting the same spots split what they take evenly, rounded up, one on its own taking all
		/// of it, and that no share is so small it's a walk to the chest for a spot or two
		/// </summary>
		/// <param name="wanted">How many the spots take</param>
		/// <param name="sharing">How many vikings plant them</param>
		/// <param name="expected">The share</param>
		[Theory]
		[InlineData(300, 1, 300)]
		[InlineData(300, 3, 100)]
		[InlineData(301, 3, 101)]
		[InlineData(30, 3, VillageLife.SeedShareLeast)]
		[InlineData(8, 3, 8)]
		[InlineData(1, 6, 1)]
		[InlineData(300, 0, 300)]
		[InlineData(0, 3, 0)]
		[InlineData(-5, 3, 0)]
		public void SharesOutWhatTheSpotsTake(int wanted, int sharing, int expected)
		{
			Assert.Equal(expected, VillageLife.SeedShare(wanted, sharing));
		}

		/// <summary>
		/// Checks that vikings coming back for a share of what's left each time plant every spot, even when only one of
		/// those counted does any planting
		/// </summary>
		[Fact]
		public void SharesPlantEverySpotInAFewTrips()
		{
			int left = 414;
			int trips = 0;
			while (left > 0)
			{
				left -= VillageLife.SeedShare(left, 3);
				trips++;
				Assert.True(trips <= 12);
			}
			Assert.Equal(0, left);
		}

		/// <summary>
		/// Checks that a crop is matched to the nearest spot within reach of it, seen from above, and to none farther
		/// </summary>
		[Fact]
		public void FindsTheSpotNearestACrop()
		{
			List<FarmPlots.Spot> spots = new List<FarmPlots.Spot>
			{
				new FarmPlots.Spot { Position = new Vector3(0f, 0f, 0f), Crop = "Carrot" },
				new FarmPlots.Spot { Position = new Vector3(1f, 0f, 0f), Crop = "Carrot", Seed = true },
				new FarmPlots.Spot { Position = new Vector3(2f, 0f, 0f), Crop = "Carrot" }
			};
			Assert.Equal(1, VillageLife.NearestSpot(spots, new Vector3(1.2f, 3f, 0.1f), 0.5f));
			Assert.Equal(0, VillageLife.NearestSpot(spots, new Vector3(-0.3f, 0f, 0f), 0.5f));
			Assert.Equal(-1, VillageLife.NearestSpot(spots, new Vector3(0.5f, 0f, 0.6f), 0.5f));
			Assert.Equal(-1, VillageLife.NearestSpot(new List<FarmPlots.Spot>(), Vector3.zero, 0.5f));
		}

		/// <summary>
		/// Checks that a viking plants a crop's spot again before it harvests on only with a cultivator it holds or can
		/// get, and not once it failed to get one
		/// </summary>
		/// <param name="noCultivator">Whether it already failed to get one</param>
		/// <param name="holds">Whether it holds one that isn't broken</param>
		/// <param name="canGet">Whether it can get one</param>
		/// <param name="expected">Whether it plants the spot</param>
		[Theory]
		[InlineData(false, true, false, true)]
		[InlineData(false, false, true, true)]
		[InlineData(false, false, false, false)]
		[InlineData(true, false, true, false)]
		public void ReplantsOnlyWithACultivator(bool noCultivator, bool holds, bool canGet, bool expected)
		{
			Assert.Equal(expected, VillageLife.ReplantsNow(noCultivator, holds, () => canGet));
		}

		/// <summary>
		/// Checks that the chests aren't looked through for a cultivator while a viking holds one or already failed to get
		/// one
		/// </summary>
		[Fact]
		public void LooksForACultivatorOnlyWhenItMatters()
		{
			int asked = 0;
			System.Func<bool> canGet = () =>
			{
				asked++;
				return(true);
			};
			VillageLife.ReplantsNow(false, true, canGet);
			VillageLife.ReplantsNow(true, false, canGet);
			Assert.Equal(0, asked);
			VillageLife.ReplantsNow(false, false, canGet);
			Assert.Equal(1, asked);
		}

		/// <summary>
		/// Checks that whether a viking has or can get what a spot is planted with is worked out once for each thing,
		/// however many spots ask, and kept whether it's there or not
		/// </summary>
		[Fact]
		public void WorksOutWhatItCanPlantWithOnce()
		{
			Dictionary<string, int> asked = new Dictionary<string, int>();
			System.Func<string, bool> check = (string item) =>
			{
				asked.TryGetValue(item, out int before);
				asked[item] = before + 1;
				return(item == "OnionSeeds");
			};
			Dictionary<string, bool> known = new Dictionary<string, bool>();
			for (int i = 0; i < 50; i++)
			{
				Assert.True(VillageLife.CanPlantWith("OnionSeeds", known, check));
				Assert.False(VillageLife.CanPlantWith("Barley", known, check));
			}
			Assert.Equal(1, asked["OnionSeeds"]);
			Assert.Equal(1, asked["Barley"]);
		}
	}
}
