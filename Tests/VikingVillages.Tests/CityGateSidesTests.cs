using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how each side of a city is rated for a gate by the ground past it
	/// </summary>
	public class CityGateSidesTests
	{
		/// <summary>
		/// The water's height and the city's in these tests, in meters
		/// </summary>
		private const float Water = 30f;
		private const float Level = 60f;

		/// <summary>
		/// Checks that a side is by the water when any of its ground lies under it, even rough ground, rough in the
		/// mountains or past MostRise from the city's height either way, and open otherwise
		/// </summary>
		[Fact]
		public void RatesSides()
		{
			Assert.Equal(CityGateSides.Open, CityGateSides.RateSide(new List<float> { Level, Level + 5f, Level - CityGateSides.MostRise, Level + CityGateSides.MostRise }, false, Level, Water));
			Assert.Equal(CityGateSides.Rough, CityGateSides.RateSide(new List<float> { Level, Level + 1f }, true, Level, Water));
			Assert.Equal(CityGateSides.Rough, CityGateSides.RateSide(new List<float> { Level, Level + CityGateSides.MostRise + 1f }, false, Level, Water));
			Assert.Equal(CityGateSides.Rough, CityGateSides.RateSide(new List<float> { Level, Level - CityGateSides.MostRise - 1f }, false, Level, Water));
			Assert.Equal(CityGateSides.Water, CityGateSides.RateSide(new List<float> { Level, Level + 40f, Water - 0.1f }, true, Level, Water));
		}

		/// <summary>
		/// Checks that the ground read past a side lies out past it and no farther from its middle than a farm reaches
		/// aside, reaching the edge of the city's ground
		/// </summary>
		[Fact]
		public void ReadsGroundPastEachSide()
		{
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				float farthest = 0f;
				foreach (Vector2 point in CityGateSides.SidePoints(side))
				{
					float distance = Vector2.Dot(point, outward);
					Assert.InRange(distance, CityGateSides.From - 0.01f, CityGateSides.To + 0.01f);
					Assert.True(Mathf.Abs(Vector2.Dot(point, new Vector2(outward.y, -outward.x))) <= CityGateSides.Aside + 0.01f);
					farthest = Mathf.Max(farthest, distance);
				}
				Assert.Equal(CityGateSides.To, farthest, 2);
			}
		}

		/// <summary>
		/// Checks that the ground read past a side for a gate with no farm lies along the gate's road, narrower than a
		/// farm, and reaches past the farthest the moat's bank does, where the way out meets the world's ground
		/// </summary>
		[Fact]
		public void ReadsAWayOutPastEachSide()
		{
			Assert.True(CityGateSides.WayAside < CityGateSides.Aside);
			Assert.True(CityGateSides.WayAside > CityLayout.GateRoadWidth / 2f);
			Assert.True(CityGateSides.WayTo > CitySites.BankReach);
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				float farthest = 0f;
				foreach (Vector2 point in CityGateSides.MakeWayPoints(side))
				{
					float distance = Vector2.Dot(point, outward);
					Assert.InRange(distance, CityGateSides.From - 0.01f, CityGateSides.WayTo + 0.01f);
					Assert.True(Mathf.Abs(Vector2.Dot(point, new Vector2(outward.y, -outward.x))) <= CityGateSides.WayAside + 0.01f);
					farthest = Mathf.Max(farthest, distance);
				}
				Assert.Equal(CityGateSides.WayTo, farthest, 2);
			}
		}

		/// <summary>
		/// Checks that the points kept for each side are the same list each time and match the points worked out fresh
		/// </summary>
		[Fact]
		public void KeepsEachSidesPoints()
		{
			for (int side = 0; side < 4; side++)
			{
				Assert.Same(CityGateSides.SidePoints(side), CityGateSides.SidePoints(side));
				Assert.Equal(CityGateSides.MakeSidePoints(side), CityGateSides.SidePoints(side));
			}
		}

		/// <summary>
		/// Checks that the strip whose zones a farm's ground is checked by takes in every point read past its side, and
		/// that it reaches as far as a city's ground
		/// </summary>
		[Fact]
		public void StripTakesInThePointsRead()
		{
			for (int side = 0; side < 4; side++)
			{
				CityLayout.Box strip = CityGateSides.Strip(side);
				foreach (Vector2 point in CityGateSides.SidePoints(side))
				{
					Assert.True(strip.Grow(0.01f).Contains(point));
				}
				Assert.Equal(CitySites.SiteReach, CityLayout.Reach(strip, side), 2);
			}
		}

		/// <summary>
		/// Checks that a side with no Plains for a farm is rated below every other, so the first two gates, which get
		/// the farms, take sides with Plains whenever two have it
		/// </summary>
		[Fact]
		public void FarmsGoOnPlainsSides()
		{
			int[] ratings = { CityGateSides.NoFarm, CityGateSides.Water, CityGateSides.NoFarm, CityGateSides.Rough };
			for (int seed = 0; seed < 20; seed++)
			{
				List<int> gates = CityLayout.PickGates(CityLayoutTests.Seeded(seed), ratings);
				Assert.Equal(new List<int> { 3, 1 }, gates.GetRange(0, 2));
			}
		}
	}
}
