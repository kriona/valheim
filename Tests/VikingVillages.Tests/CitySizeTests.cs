using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how large a city may be - what each size reads of the ground, and the size cities with larger added
	/// buildings get (see CitySize and CitySizing)
	/// </summary>
	public class CitySizeTests
	{
		/// <summary>
		/// Gets the test city's designs with square buildings added to them
		/// </summary>
		/// <param name="count">How many</param>
		/// <param name="side">How long each one's sides are, in meters</param>
		/// <returns>The designs</returns>
		private static CityDesigns WithAdded(int count, float side)
		{
			CityDesigns designs = CityPlanTests.Designs();
			for (int i = 0; i < count; i++)
			{
				designs.Buildings.Add(CityPicks.StandIn(AddedPick(i, side)));
			}
			return(designs);
		}

		/// <summary>
		/// Gets the pick of a square building another mod adds
		/// </summary>
		/// <param name="index">Which of the buildings added it is, from 0</param>
		/// <param name="side">How long its sides are, in meters</param>
		/// <returns>The pick, with its footprint</returns>
		private static string AddedPick(int index, float side)
		{
			return(CityPicks.WithFootprint(new VillageBlueprints.Design { Id = "Hall" + (char)('A' + index) + "@0000000" + index, Half = Vector2.one * (side / 2f), DoorDirection = Vector3.forward, HiveDirection = Vector3.forward }));
		}

		/// <summary>
		/// Works out a city's plan at a size, with its gates on the sides rated for them
		/// </summary>
		/// <param name="designs">The city's designs</param>
		/// <param name="seed">The city's seed</param>
		/// <param name="ratings">Each side's rating for a gate</param>
		/// <param name="size">How far it may reach</param>
		/// <returns>The plan</returns>
		private static CityPlan Make(CityDesigns designs, int seed, int[] ratings, CitySize size)
		{
			return(CityPlan.Make(designs, seed, CityPlanTests.IsDoor, (string crop) => CityPlanTests.Spacing, ratings, size: size));
		}

		/// <summary>
		/// Checks that the usual size has the usual reaches, and that a room out of range gives the nearest size
		/// </summary>
		[Fact]
		public void SizesKeepInRange()
		{
			Assert.Same(CitySize.Usual, CitySize.Of(0));
			Assert.Same(CitySize.Usual, CitySize.Of(-3));
			Assert.Same(CitySize.Largest, CitySize.Of(CitySize.MostRoom + 5));
			Assert.Equal(CitySites.SiteReach, CitySize.Usual.Site);
			Assert.Equal(CitySites.WalledReach, CitySize.Usual.Walls);
			Assert.Equal(CitySites.PlainsReach, CitySize.Usual.Plains);
			Assert.Equal(CitySites.BankReach, CitySize.Usual.Bank);
			Assert.Equal(CitySites.SiteRadius, CitySize.Usual.SiteRadius, 2);
		}

		/// <summary>
		/// Checks that walls get the smallest size they fit, and the largest when they fit none
		/// </summary>
		/// <param name="walls">How far the walls reach</param>
		/// <param name="room">The room they need</param>
		[Theory]
		[InlineData(67f, 0)]
		[InlineData(75f, 0)]
		[InlineData(75.0001f, 0)]
		[InlineData(75.5f, 1)]
		[InlineData(79f, 4)]
		[InlineData(83f, 8)]
		[InlineData(87f, 8)]
		public void WallsGetTheSmallestSizeTheyFit(float walls, int room)
		{
			Assert.Equal(room, CitySize.ForWalls(walls).Room);
		}

		/// <summary>
		/// Checks that the bank past the largest city's moat loads around the city's middle, and that a meter more
		/// wouldn't
		/// </summary>
		[Fact]
		public void TheLargestSizeStillLoads()
		{
			float past = CityParts.WallFace + CityPlan.StakeStrip + CityPlan.MoatWidth + CityPlan.BankMax;
			Assert.True(CitySize.Largest.Walls + past <= CityPlan.LoadReach);
			Assert.True(CitySize.Largest.Walls + 1f + past > CityPlan.LoadReach);
		}

		/// <summary>
		/// Checks that the points read under a city's walls and around them never leave a gap wider than the step, out to
		/// near their reach, at every size
		/// </summary>
		[Fact]
		public void PointsReachTheEdges()
		{
			for (int room = 0; room <= CitySize.MostRoom; room++)
			{
				CitySize size = CitySize.Of(room);
				AssertSteps(size.LevelSteps, size.Walls);
				AssertSteps(size.SamplePoints.ConvertAll((Vector2 point) => point.x), size.Plains);
				AssertSteps(size.BankPoints.ConvertAll((Vector2 point) => point.y), size.Bank);
				Assert.Equal(Vector2.zero, size.SamplePoints[0]);
				Assert.Contains(Vector2.one * size.Plains, size.SamplePoints);
				Assert.All(size.BankPoints, (Vector2 point) => Assert.True(Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) > size.Walls));
			}
		}

		/// <summary>
		/// Asserts that distances run from one side of a reach to the other with no gap wider than the step
		/// </summary>
		/// <param name="distances">The distances, in any order</param>
		/// <param name="reach">The reach</param>
		private static void AssertSteps(List<float> distances, float reach)
		{
			List<float> sorted = new List<float>(distances);
			sorted.Sort();
			Assert.Equal(-reach, sorted[0], 2);
			Assert.InRange(sorted[sorted.Count - 1], reach - CitySites.SampleStep / 4f - 0.01f, reach + 0.01f);
			for (int i = 1; i < sorted.Count; i++)
			{
				Assert.True(sorted[i] - sorted[i - 1] <= CitySites.SampleStep + 0.01f);
			}
		}

		/// <summary>
		/// Checks that larger cities keep farther apart by as much as they reach farther, still nearer than the gap
		/// tried before the least one
		/// </summary>
		[Fact]
		public void LargerCitiesKeepFartherApart()
		{
			Assert.Equal(CitySites.RunGap, CitySize.RunGap(CitySize.Usual, CitySize.Usual));
			Assert.Equal(CitySites.RunGap + 5f, CitySize.RunGap(CitySize.Of(2), CitySize.Of(3)), 2);
			Assert.True(CitySize.RunGap(CitySize.Largest, CitySize.Largest) < CitySites.NearCityGap);
		}

		/// <summary>
		/// Checks that every set of two to four gate sides is tried, and that its ratings put the gates on those sides
		/// </summary>
		[Fact]
		public void TriesEverySetOfGates()
		{
			List<int[]> sets = CitySizing.GateSets();
			Assert.Equal(11, sets.Count);
			foreach (int[] ratings in sets)
			{
				List<int> gates = CityLayout.PickGates((int count) => 0, ratings);
				List<int> open = new List<int>();
				for (int side = 0; side < ratings.Length; side++)
				{
					if (ratings[side] == CityGateSides.Open)
					{
						open.Add(side);
					}
				}
				gates.Sort();
				Assert.Equal(open, gates);
			}
		}

		/// <summary>
		/// Checks that a city with none but the mod's own buildings needs no more than the usual size
		/// </summary>
		[Fact]
		public void OwnBuildingsFitTheUsualSize()
		{
			Assert.Same(CitySize.Usual, CitySizing.SizeFor(new List<KeyValuePair<CityDesigns, int>> { new KeyValuePair<CityDesigns, int>(CityPlanTests.Designs(), 1) }));
		}

		/// <summary>
		/// Checks that only picks with an added design in them count as added to
		/// </summary>
		[Fact]
		public void KnowsAddedPicks()
		{
			List<string> picks = new List<string> { "Barracks", "Gate" };
			Assert.False(CitySizing.HasAdded(""));
			Assert.False(CitySizing.HasAdded(CityPicks.Write(picks)));
			picks.Add(AddedPick(0, 20f));
			Assert.True(CitySizing.HasAdded(CityPicks.Write(picks)));
		}

		/// <summary>
		/// Checks that a city with a large added building outgrows the usual size, is given one it fits whichever sides
		/// its gates are on, and that all of its ground loads and its farms keep within it
		/// </summary>
		/// <param name="seed">The city's seed</param>
		[Theory]
		[InlineData(1)]
		[InlineData(7)]
		public void ALargeBuildingGetsALargerCity(int seed)
		{
			CityDesigns designs = WithAdded(1, 30f);
			// How far the walls reach differs by seed, and the size is only as large as it has to be
			CitySize size = CitySizing.SizeFor(new List<KeyValuePair<CityDesigns, int>> { new KeyValuePair<CityDesigns, int>(designs, seed) });
			int needed = 0;
			foreach (int[] ratings in CitySizing.GateSets())
			{
				float walls = CityPlan.WallsReachOf(designs, seed, ratings);
				needed = Mathf.Max(needed, CitySize.ForWalls(walls).Room);
			}
			Assert.Equal(needed, size.Room);
			CityPlan plan = Make(designs, seed, null, size);
			Assert.Equal(CityPlan.WallsReachOf(designs, seed, null), plan.WallsReach);
			Assert.True(plan.FitsSite);
			CityPlanTests.AssertLoads(plan);
		}

		/// <summary>
		/// Checks that a city too large for the usual size fits a larger one, laid out whole with both farms, while the
		/// same city doesn't fit the usual one
		/// </summary>
		[Fact]
		public void AGrownCityIsLaidOutWhole()
		{
			CityDesigns designs = WithAdded(1, 40f);
			for (int seed = 1; seed <= 20; seed++)
			{
				float walls = CityPlan.WallsReachOf(designs, seed, CityPlanTests.ThreeGates);
				if (walls <= CitySites.WalledReach || walls > CitySize.Largest.Walls)
				{
					continue;
				}
				CitySize size = CitySize.ForWalls(walls);
				Assert.False(Make(designs, seed, CityPlanTests.ThreeGates, CitySize.Usual).FitsSite);
				CityPlan plan = Make(designs, seed, CityPlanTests.ThreeGates, size);
				Assert.True(plan.FitsSite);
				Assert.Equal(CityFarms.FarmCount, plan.Farms.Count);
				Assert.Single(plan.Buildings, (CityPlan.Building building) => building.Design.Half == Vector2.one * 20f);
				CityPlanTests.AssertLoads(plan);
				return;
			}
			Assert.Fail("no city came out larger than the usual size");
		}
	}
}
