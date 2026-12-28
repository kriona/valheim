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
		/// Checks that a side gives a way out unless some of its ground is in the mountains, past MostRise from the
		/// city's height either way, or under the water
		/// </summary>
		[Fact]
		public void FindsWaysOut()
		{
			Assert.True(CityGateSides.IsWay(new List<float> { Level, Level + 5f, Level - CityGateSides.MostRise, Level + CityGateSides.MostRise }, false, Level, Water));
			Assert.False(CityGateSides.IsWay(new List<float> { Level, Level + 1f }, true, Level, Water));
			Assert.False(CityGateSides.IsWay(new List<float> { Level, Level + CityGateSides.MostRise + 1f }, false, Level, Water));
			Assert.False(CityGateSides.IsWay(new List<float> { Level, Level - CityGateSides.MostRise - 1f }, false, Level, Water));
			Assert.False(CityGateSides.IsWay(new List<float> { Water + 5f, Water - 0.1f }, false, Water + 5f, Water));
		}

		/// <summary>
		/// Checks that a side of Plains is open up to CitySites.FarmRise from the city's height and steep past that, one
		/// in the water comes behind however steep the dry ones are, and one out of the Plains last
		/// </summary>
		[Fact]
		public void RatesFarmSides()
		{
			const float inWater = float.PositiveInfinity;
			Assert.Equal(new[] { CityGateSides.Open, CityGateSides.Steep, CityGateSides.Water, CityGateSides.NoFarm }, CityGateSides.RateFarms(new[] { true, true, true, false }, new[] { CitySites.FarmRise, 50f, inWater, inWater }));
			Assert.Equal(new[] { CityGateSides.NoFarm, CityGateSides.Water, CityGateSides.Steep, CityGateSides.Water }, CityGateSides.RateFarms(new[] { false, true, true, true }, new[] { inWater, inWater, 13f, inWater }));
		}

		/// <summary>
		/// Checks that with too few open sides, the farms go on the flattest of the steep ones, never on one in the
		/// water or out of the Plains
		/// </summary>
		/// <param name="north">How far the ground past the north side stands from the city's height, or infinite in the
		/// water</param>
		/// <param name="east">How far past the east side</param>
		/// <param name="south">How far past the south side</param>
		/// <param name="west">How far past the west side</param>
		/// <param name="first">One of the sides the farms go on</param>
		/// <param name="second">The other</param>
		[Theory]
		[InlineData(float.PositiveInfinity, 12.3f, 14.7f, 17.7f, 1, 2)]
		[InlineData(20f, 13f, 11f, float.PositiveInfinity, 1, 2)]
		[InlineData(45f, float.PositiveInfinity, float.PositiveInfinity, 13f, 0, 3)]
		public void FarmsGoOnTheFlattestDrySides(float north, float east, float south, float west, int first, int second)
		{
			int[] ratings = CityGateSides.RateFarms(new[] { true, true, true, true }, new[] { north, east, south, west });
			for (int seed = 0; seed < 20; seed++)
			{
				List<int> gates = CityLayout.PickGates(CityLayoutTests.Seeded(seed), ratings);
				Assert.Equal(new HashSet<int> { first, second }, new HashSet<int>(gates.GetRange(0, 2)));
			}
		}

		/// <summary>
		/// Checks that the ground read past a side lies out past it and no farther from its middle than a farm reaches
		/// aside, reaching the edge of the city's ground
		/// </summary>
		/// <param name="room">How far the city may reach past the usual size</param>
		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(CitySize.MostRoom)]
		public void ReadsGroundPastEachSide(int room)
		{
			CitySize size = CitySize.Of(room);
			Assert.Equal(CityGateSides.To + room, size.Site);
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				float farthest = 0f;
				foreach (Vector2 point in size.SidePoints[side])
				{
					float distance = Vector2.Dot(point, outward);
					Assert.InRange(distance, CityGateSides.From - 0.01f, size.Site + 0.01f);
					Assert.True(Mathf.Abs(Vector2.Dot(point, new Vector2(outward.y, -outward.x))) <= CityGateSides.Aside + 0.01f);
					farthest = Mathf.Max(farthest, distance);
				}
				Assert.InRange(farthest, size.Site - CityGateSides.Step / 4f, size.Site + 0.01f);
			}
		}

		/// <summary>
		/// Checks that the ground read past a side for a gate with no farm lies along the gate's road, narrower than a
		/// farm, and reaches past the farthest the moat's bank does, where the way out meets the world's ground
		/// </summary>
		/// <param name="room">How far the city may reach past the usual size</param>
		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		[InlineData(CitySize.MostRoom)]
		public void ReadsAWayOutPastEachSide(int room)
		{
			CitySize size = CitySize.Of(room);
			float to = CityGateSides.WayTo + room;
			Assert.True(CityGateSides.WayAside < CityGateSides.Aside);
			Assert.True(CityGateSides.WayAside > CityLayout.GateRoadWidth / 2f);
			Assert.True(to > size.Bank);
			for (int side = 0; side < 4; side++)
			{
				Vector2 outward = CityLayout.Sides[side];
				float farthest = 0f;
				foreach (Vector2 point in size.WayPoints[side])
				{
					float distance = Vector2.Dot(point, outward);
					Assert.InRange(distance, CityGateSides.From - 0.01f, to + 0.01f);
					Assert.True(Mathf.Abs(Vector2.Dot(point, new Vector2(outward.y, -outward.x))) <= CityGateSides.WayAside + 0.01f);
					farthest = Mathf.Max(farthest, distance);
				}
				Assert.Equal(to, farthest, 2);
			}
		}

		/// <summary>
		/// Checks that the strip whose zones a farm's ground is checked by takes in every point read past its side, and
		/// that it reaches as far as a city's ground
		/// </summary>
		/// <param name="room">How far the city may reach past the usual size</param>
		[Theory]
		[InlineData(0)]
		[InlineData(CitySize.MostRoom)]
		public void StripTakesInThePointsRead(int room)
		{
			CitySize size = CitySize.Of(room);
			for (int side = 0; side < 4; side++)
			{
				CityLayout.Box strip = CityGateSides.Strip(side, size.Site);
				foreach (Vector2 point in size.SidePoints[side])
				{
					Assert.True(strip.Grow(0.01f).Contains(point));
				}
				Assert.Equal(CitySites.SiteReach + room, CityLayout.Reach(strip, side), 2);
			}
		}

		/// <summary>
		/// Checks that a side with no Plains for a farm is rated below every other, so the first two gates, which get
		/// the farms, take sides with Plains whenever two have it
		/// </summary>
		[Fact]
		public void FarmsGoOnPlainsSides()
		{
			int[] ratings = { CityGateSides.NoFarm, CityGateSides.Water, CityGateSides.NoFarm, CityGateSides.Steep };
			for (int seed = 0; seed < 20; seed++)
			{
				List<int> gates = CityLayout.PickGates(CityLayoutTests.Seeded(seed), ratings);
				Assert.Equal(new List<int> { 3, 1 }, gates.GetRange(0, 2));
			}
		}
	}
}
