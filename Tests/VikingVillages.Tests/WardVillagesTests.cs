using System.Collections.Generic;
using Kriona.Areas;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which villages the Viking wards a player reaches leave out, since they'd run only part of them, which city
	/// each ward is reached with, and which cities the wards run whole
	/// </summary>
	public class WardVillagesTests
	{
		/// <summary>
		/// Makes a village's circle
		/// </summary>
		/// <param name="x">Its middle, east to west</param>
		/// <param name="z">Its middle, north to south</param>
		/// <param name="radius">Its radius</param>
		/// <returns>The circle</returns>
		private static KeyValuePair<Vector3, float> Circle(float x, float z, float radius)
		{
			return(new KeyValuePair<Vector3, float>(new Vector3(x, 0f, z), radius));
		}

		/// <summary>
		/// Makes a check for an area within 100 meters of a point, seen from above
		/// </summary>
		/// <param name="x">The point, east to west</param>
		/// <param name="z">The point, north to south</param>
		/// <returns>The check</returns>
		private static System.Func<Vector3, bool> Within100(float x, float z)
		{
			return((Vector3 point) => new Vector2(point.x - x, point.z - z).magnitude < 100f);
		}

		/// <summary>
		/// An area that holds no point
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>False</returns>
		private static bool Nowhere(Vector3 point)
		{
			return(false);
		}

		[Fact]
		public void AVillageWhollyInAWardsAreaIsKept()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(10f, 0f, 60f) };
			Assert.Empty(WardVillages.PartlyRun(circles, Within100(0f, 0f), Nowhere));
		}

		[Fact]
		public void AVillageReachingPastTheWardsAreaIsLeftOut()
		{
			KeyValuePair<Vector3, float> village = Circle(60f, 0f, 60f);
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { village };
			Assert.Equal(new List<KeyValuePair<Vector3, float>> { village }, WardVillages.PartlyRun(circles, Within100(0f, 0f), Nowhere));
		}

		[Fact]
		public void AVillageTheWardsDontReachIsntLeftOut()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(500f, 0f, 60f) };
			Assert.Empty(WardVillages.PartlyRun(circles, Within100(0f, 0f), Nowhere));
		}

		[Fact]
		public void TheWardsAndThePlayerTogetherKeepAVillage()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(60f, 0f, 60f) };
			Assert.Empty(WardVillages.PartlyRun(circles, Within100(0f, 0f), Within100(120f, 0f)));
		}

		[Fact]
		public void TwoWardsTogetherKeepAVillage()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(60f, 0f, 70f) };
			System.Func<Vector3, bool> west = Within100(0f, 0f);
			System.Func<Vector3, bool> east = Within100(120f, 0f);
			Assert.Empty(WardVillages.PartlyRun(circles, (Vector3 point) => west(point) || east(point), Nowhere));
			Assert.Single(WardVillages.PartlyRun(circles, west, Nowhere));
		}

		[Fact]
		public void OnlyTheVillagesPartlyRunAreLeftOut()
		{
			KeyValuePair<Vector3, float> partly = Circle(90f, 0f, 30f);
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(-30f, 0f, 30f), partly, Circle(400f, 0f, 30f) };
			Assert.Equal(new List<KeyValuePair<Vector3, float>> { partly }, WardVillages.PartlyRun(circles, Within100(0f, 0f), Nowhere));
		}

		[Fact]
		public void AVillageJustPastTheAreaAtItsEdgeIsLeftOut()
		{
			// Only a sliver of its edge, 3 meters across, sticks out of the area
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(40f, 0f, 63f) };
			Assert.Single(WardVillages.PartlyRun(circles, Within100(0f, 0f), Nowhere));
		}

		[Fact]
		public void PointsCoverTheMiddleTheInsideAndTheEdge()
		{
			List<Vector3> points = WardVillages.Points(new Vector3(100f, 5f, 200f), 20f);
			Assert.Contains(new Vector3(100f, 5f, 200f), points);
			Assert.Contains(new Vector3(108f, 5f, 208f), points);
			Assert.All(points, (Vector3 point) => Assert.True(new Vector2(point.x - 100f, point.z - 200f).magnitude <= 20.001f));
			Assert.Contains(points, (Vector3 point) => Mathf.Abs(new Vector2(point.x - 100f, point.z - 200f).magnitude - 20f) < 0.001f);
		}

		[Fact]
		public void APointInAnyVillageIsInOne()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 10f), Circle(100f, 0f, 10f) };
			Assert.True(AreaCircles.InAny(circles, new Vector3(105f, 30f, 0f)));
			Assert.True(AreaCircles.InAny(circles, new Vector3(0f, 0f, 10f)));
			Assert.False(AreaCircles.InAny(circles, new Vector3(50f, 0f, 0f)));
		}

		[Fact]
		public void AZoneIsWithinAVillageOnlyWithAllItsCorners()
		{
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 50f) };
			Assert.True(AreaCircles.ZoneWithin(circles, Vector3.zero, 64f));
			Assert.False(AreaCircles.ZoneWithin(circles, new Vector3(20f, 0f, 0f), 64f));
			Assert.False(AreaCircles.ZoneWithin(new List<KeyValuePair<Vector3, float>>(), Vector3.zero, 64f));
		}

		[Fact]
		public void AWardInACitysCircleIsInItsGroup()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f), Circle(2000f, 0f, 180f) };
			Assert.Equal(1, WardVillages.GroupOf(new Vector3(2150f, 40f, 0f), cities));
			Assert.Equal(0, WardVillages.GroupOf(new Vector3(0f, 0f, -180f), cities));
		}

		[Fact]
		public void AWardInNoCityIsInNoGroup()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f), Circle(2000f, 0f, 180f) };
			Assert.Equal(-1, WardVillages.GroupOf(new Vector3(1000f, 0f, 0f), cities));
			Assert.Equal(-1, WardVillages.GroupOf(Vector3.zero, new List<KeyValuePair<Vector3, float>>()));
		}

		[Fact]
		public void AWardInTwoCitiesIsInTheNearer()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f), Circle(300f, 0f, 180f) };
			Assert.Equal(1, WardVillages.GroupOf(new Vector3(160f, 0f, 0f), cities));
			Assert.Equal(0, WardVillages.GroupOf(new Vector3(140f, 0f, 0f), cities));
		}

		[Fact]
		public void OnlyTheCitiesReachedAreRunWhole()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f), Circle(2000f, 0f, 180f) };
			Assert.Equal(new List<KeyValuePair<Vector3, float>> { Circle(2000f, 0f, 180f) }, WardVillages.WholeCities(new HashSet<int> { 1 }, cities, new List<KeyValuePair<Vector3, float>>()));
			Assert.Empty(WardVillages.WholeCities(new HashSet<int>(), cities, new List<KeyValuePair<Vector3, float>>()));
		}

		[Fact]
		public void ACityRunWholeTakesInItsVillage()
		{
			// The city's village reaches 10 meters past its circle, which is widened to WholeSlack past that, and the
			// village outside it is left be
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f) };
			List<KeyValuePair<Vector3, float>> villages = new List<KeyValuePair<Vector3, float>> { Circle(20f, 0f, 170f), Circle(300f, 0f, 60f) };
			List<KeyValuePair<Vector3, float>> whole = WardVillages.WholeCities(new HashSet<int> { 0 }, cities, villages);
			Assert.Single(whole);
			Assert.Equal(190f + WardVillages.WholeSlack, whole[0].Value, 3);
		}

		/// <summary>
		/// Checks that a city whose village's middle stands a few meters off its anchor is never left out as partly run,
		/// wherever rounding puts the points around the village's edge - far from the world's middle, where positions
		/// round the most
		/// </summary>
		[Fact]
		public void ACityIsntLeftOutByRounding()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(-2650f, 5000f, 160f) };
			for (int x = -5; x <= 5; x++)
			{
				for (int z = -5; z <= 5; z++)
				{
					for (int grown = 0; grown < 5; grown++)
					{
						List<KeyValuePair<Vector3, float>> villages = new List<KeyValuePair<Vector3, float>> { Circle(-2655f + x * 0.1f, 5003f + z * 0.1f, 159.6f + grown * 0.2f) };
						List<KeyValuePair<Vector3, float>> whole = WardVillages.WholeCities(new HashSet<int> { 0 }, cities, villages);
						Assert.Empty(WardVillages.PartlyRun(villages, (Vector3 point) => AreaCircles.InAny(whole, point), Nowhere));
					}
				}
			}
		}

		[Fact]
		public void ACityRunWholeIsntLeftOut()
		{
			// The city's village reaches past the areas around its two wards, which reach it
			KeyValuePair<Vector3, float> village = Circle(0f, 0f, 152f);
			List<KeyValuePair<Vector3, float>> circles = new List<KeyValuePair<Vector3, float>> { village };
			System.Func<Vector3, bool> west = Within100(-60f, 0f);
			System.Func<Vector3, bool> east = Within100(60f, 0f);
			System.Func<Vector3, bool> byWards = (Vector3 point) => west(point) || east(point);
			Assert.Single(WardVillages.PartlyRun(circles, byWards, Nowhere));
			List<KeyValuePair<Vector3, float>> cities = WardVillages.WholeCities(new HashSet<int> { 0 }, new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 180f) }, circles);
			Assert.Empty(WardVillages.PartlyRun(circles, (Vector3 point) => byWards(point) || AreaCircles.InAny(cities, point), Nowhere));
		}

		[Fact]
		public void VillagesAreTheSameOnlyInTheSameOrder()
		{
			List<KeyValuePair<Vector3, float>> a = new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 10f), Circle(5f, 0f, 10f) };
			Assert.True(AreaCircles.Same(a, new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 10f), Circle(5f, 0f, 10f) }));
			Assert.False(AreaCircles.Same(a, new List<KeyValuePair<Vector3, float>> { Circle(5f, 0f, 10f), Circle(0f, 0f, 10f) }));
			Assert.False(AreaCircles.Same(a, new List<KeyValuePair<Vector3, float>> { Circle(0f, 0f, 10f), Circle(5f, 0f, 11f) }));
		}

		/// <summary>
		/// Checks that a city is found once an area comes within the margin of its circle, by whole zones, and not while
		/// it's farther, or past the area's reach from the player
		/// </summary>
		[Fact]
		public void FindsTheCitiesAnAreaComesNear()
		{
			List<KeyValuePair<Vector3, float>> cities = new List<KeyValuePair<Vector3, float>> { Circle(1000f, 0f, 180f), Circle(-1000f, 0f, 180f) };
			// The area is every zone whose middle is east of 700 - the city's edge is at 820, its margin at 756
			System.Func<Vector3, bool> eastOf700 = (Vector3 point) => Mathf.Floor((point.x + 32f) / 64f) * 64f >= 700f;
			Assert.Equal(new List<int> { 0 }, WardVillages.NearCities(cities, 64f, 64f, Vector3.zero, 2000f, eastOf700));
			System.Func<Vector3, bool> eastOf900 = (Vector3 point) => Mathf.Floor((point.x + 32f) / 64f) * 64f >= 900f;
			Assert.Equal(new List<int> { 0 }, WardVillages.NearCities(cities, 64f, 64f, Vector3.zero, 2000f, eastOf900));
			System.Func<Vector3, bool> eastOf1300 = (Vector3 point) => point.x >= 1300f;
			Assert.Empty(WardVillages.NearCities(cities, 64f, 64f, Vector3.zero, 2000f, eastOf1300));
			Assert.Empty(WardVillages.NearCities(cities, 64f, 64f, Vector3.zero, 500f, eastOf700));
		}
	}
}
