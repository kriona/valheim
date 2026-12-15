using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a farm finds the farms its village is joined to, where a farm's beehive stands, how an abandoned
	/// house taken in late is fixed up, and which farms are left abandoned
	/// </summary>
	public class FarmSpawnsTests
	{
		/// <summary>
		/// How far from its planned spot a farm's generator can stand in the tests, in meters
		/// </summary>
		private const float Reach = 16f;

		/// <summary>
		/// Makes a farm the world plans
		/// </summary>
		/// <param name="x">Where it stands across</param>
		/// <param name="z">Where it stands deep</param>
		/// <param name="placed">Whether its zone has been generated</param>
		/// <returns>The farm</returns>
		private static FarmSpawns.PlannedFarm Farm(float x, float z, bool placed = true)
		{
			return(new FarmSpawns.PlannedFarm { Position = new Vector3(x, 0f, z), Placed = placed });
		}

		/// <summary>
		/// Makes a farmhouse
		/// </summary>
		/// <param name="x">Where its middle stands across</param>
		/// <param name="y">How high its middle stands</param>
		/// <param name="z">Where its middle stands deep</param>
		/// <param name="halfSize">How far its walls reach from its middle, in meters</param>
		/// <returns>The farmhouse</returns>
		private static FarmSpawns.Farmhouse House(float x, float y, float z, float halfSize)
		{
			return(new FarmSpawns.Farmhouse { Center = new Vector3(x, y, z), HalfSize = halfSize });
		}

		/// <summary>
		/// Checks that a farm with no others planned near it is its own planned spot where its generator stands, with no
		/// farms to join
		/// </summary>
		[Fact]
		public void NoFarmsNearLeavesTheGeneratorsSpot()
		{
			Vector3 generator = new Vector3(5f, 30f, 5f);
			Assert.True(FarmSpawns.NearbyFarms(generator, Reach, new List<FarmSpawns.PlannedFarm>(), out Vector3 self, out List<Vector3> farms));
			Assert.Equal(generator, self);
			Assert.Empty(farms);
		}

		/// <summary>
		/// Checks that the farm nearest the generator is its own, and the others near it are the ones to join
		/// </summary>
		[Fact]
		public void NearestFarmIsItsOwn()
		{
			List<FarmSpawns.PlannedFarm> planned = new List<FarmSpawns.PlannedFarm> { Farm(10f, 0f), Farm(3f, 4f), Farm(80f, 0f) };
			Assert.True(FarmSpawns.NearbyFarms(Vector3.zero, Reach, planned, out Vector3 self, out List<Vector3> farms));
			Assert.Equal(new Vector3(3f, 0f, 4f), self);
			Assert.Equal(new List<Vector3> { new Vector3(10f, 0f, 0f), new Vector3(80f, 0f, 0f) }, farms);
		}

		/// <summary>
		/// Checks that a farm exactly 100 meters from the farm's own is joined to it, whatever its height, and one a
		/// little farther isn't
		/// </summary>
		[Fact]
		public void FarmAtTheLinkRangeIsJoined()
		{
			FarmSpawns.PlannedFarm high = Farm(100f, 0f);
			high.Position.y = 50f;
			List<FarmSpawns.PlannedFarm> planned = new List<FarmSpawns.PlannedFarm> { Farm(0f, 0f), high, Farm(0f, 100.1f) };
			Assert.True(FarmSpawns.NearbyFarms(Vector3.zero, Reach, planned, out Vector3 self, out List<Vector3> farms));
			Assert.Equal(Vector3.zero, self);
			Assert.Equal(new List<Vector3> { high.Position }, farms);
		}

		/// <summary>
		/// Checks that a farm whose zone hasn't been generated yet holds the village up while it's near enough to look at
		/// </summary>
		[Fact]
		public void UnplacedFarmNearHoldsUp()
		{
			List<FarmSpawns.PlannedFarm> planned = new List<FarmSpawns.PlannedFarm> { Farm(5f, 0f), Farm(60f, 0f, false) };
			Assert.False(FarmSpawns.NearbyFarms(Vector3.zero, Reach, planned, out Vector3 _, out List<Vector3> _));
		}

		/// <summary>
		/// Checks that farms beyond the link range and the generator's reach of it aren't looked at - not joined, even
		/// within the link range of the farm's own, and not holding the village up when they haven't been generated
		/// </summary>
		[Fact]
		public void FarmsBeyondTheGeneratorsReachAreNotLookedAt()
		{
			List<FarmSpawns.PlannedFarm> planned = new List<FarmSpawns.PlannedFarm> { Farm(50f, 0f), Farm(130f, 0f), Farm(-200f, 0f, false) };
			Assert.True(FarmSpawns.NearbyFarms(Vector3.zero, Reach, planned, out Vector3 self, out List<Vector3> farms));
			Assert.Equal(new Vector3(50f, 0f, 0f), self);
			Assert.Empty(farms);
		}

		/// <summary>
		/// Checks that a beehive stands outside the farmhouse nearest the wild one, on its side and at its middle's height
		/// </summary>
		[Fact]
		public void HiveStandsOutsideTheNearestHouse()
		{
			List<FarmSpawns.Farmhouse> houses = new List<FarmSpawns.Farmhouse> { House(0f, 0f, 0f, 4f), House(20f, 1f, 0f, 5f) };
			Vector3 spot = FarmSpawns.HiveSpot(new Vector3(18f, 3f, 0f), houses, out Vector3 outward);
			Assert.Equal(13f, spot.x, 4);
			Assert.Equal(1f, spot.y, 4);
			Assert.Equal(0f, spot.z, 4);
			Assert.Equal(-1f, outward.x, 4);
			Assert.Equal(0f, outward.y, 4);
		}

		/// <summary>
		/// Checks that a beehive stands 2 meters past the farmhouse's walls, however high the wild one hung
		/// </summary>
		[Fact]
		public void HiveStandsClearOfTheWalls()
		{
			List<FarmSpawns.Farmhouse> houses = new List<FarmSpawns.Farmhouse> { House(0f, 0f, 0f, 4f) };
			Vector3 spot = FarmSpawns.HiveSpot(new Vector3(3f, 10f, 4f), houses, out Vector3 _);
			Assert.Equal(6f, Utils.DistanceXZ(spot, Vector3.zero), 4);
			Assert.Equal(3.6f, spot.x, 4);
			Assert.Equal(4.8f, spot.z, 4);
			Assert.Equal(0f, spot.y, 4);
		}

		/// <summary>
		/// Checks that a wild beehive hanging right over the farmhouse's middle has its beehive stand out along the
		/// world's forward axis
		/// </summary>
		/// <param name="y">How high the wild beehive hung</param>
		/// <param name="z">How far off the middle it hung, too little to tell a side</param>
		[Theory]
		[InlineData(5f, 0f)]
		[InlineData(2.5f, 0.05f)]
		public void HiveOverTheMiddleFallsBackOnForward(float y, float z)
		{
			List<FarmSpawns.Farmhouse> houses = new List<FarmSpawns.Farmhouse> { House(10f, 0f, 10f, 3f) };
			Vector3 spot = FarmSpawns.HiveSpot(new Vector3(10f, y, 10f + z), houses, out Vector3 outward);
			Assert.Equal(Vector3.forward, outward);
			Assert.Equal(10f, spot.x, 4);
			Assert.Equal(15f, spot.z, 4);
		}

		[Fact]
		public void LivestockIsShownAsItsVillages()
		{
			Assert.Equal("Boar (Oakhollow livestock)", FarmSpawns.LivestockHover("Boar", "Oakhollow"));
		}

		[Fact]
		public void LivestockWithNoVillageNameIsShownAsTheVikings()
		{
			Assert.Equal("Boar (Viking livestock)", FarmSpawns.LivestockHover("Boar", ""));
			Assert.Equal("Boar (Viking livestock)", FarmSpawns.LivestockHover("Boar", null));
		}

		/// <summary>
		/// Checks that a planned farm takes in a house whose nearest farm it is, and not one nearer another farm or with
		/// no farm near it
		/// </summary>
		[Fact]
		public void PlannedFarmTakesHousesNearestIt()
		{
			Vector3 farm = new Vector3(0f, 0f, 0f);
			Vector3 house = new Vector3(40f, 0f, 0f);
			Assert.True(FarmSpawns.TakesHouse(house, farm, Reach, true, true, new Vector3(5f, 0f, 0f)));
			Assert.False(FarmSpawns.TakesHouse(house, farm, Reach, true, true, new Vector3(80f, 0f, 0f)));
			Assert.False(FarmSpawns.TakesHouse(house, farm, Reach, true, false, house));
		}

		/// <summary>
		/// Checks that a farm left out of the world's plan takes in any house within FarmGuardRange of it, whichever
		/// planned farm the house is nearest, and none past that
		/// </summary>
		[Fact]
		public void UnplannedFarmTakesHousesWithinGuardRange()
		{
			Vector3 farm = new Vector3(0f, 0f, 0f);
			Assert.True(FarmSpawns.TakesHouse(new Vector3(30f, 0f, 0f), farm, Reach, false, false, new Vector3(30f, 0f, 0f)));
			Assert.True(FarmSpawns.TakesHouse(new Vector3(0f, 0f, FarmSpawns.FarmGuardRange), farm, Reach, false, true, new Vector3(0f, 0f, 150f)));
			Assert.False(FarmSpawns.TakesHouse(new Vector3(FarmSpawns.FarmGuardRange + 1f, 0f, 0f), farm, Reach, false, false, Vector3.zero));
		}

		/// <summary>
		/// Checks that about AbandonedShare of farms are left abandoned, in a few worlds, spread over the world's spots
		/// </summary>
		[Theory]
		[InlineData(0)]
		[InlineData(12345)]
		[InlineData(-987654321)]
		public void AQuarterOfFarmsStayAbandoned(int seed)
		{
			int abandoned = 0;
			int count = 0;
			for (int x = -10000; x < 10000; x += 173)
			{
				for (int z = -10000; z < 10000; z += 211)
				{
					count++;
					if (FarmSpawns.StaysAbandoned(seed, new Vector3(x + 0.3f, 40f, z - 0.4f)))
					{
						abandoned++;
					}
				}
			}
			Assert.InRange(abandoned / (float)count, FarmSpawns.AbandonedShare - 0.02f, FarmSpawns.AbandonedShare + 0.02f);
		}

		/// <summary>
		/// Checks that a farm's pick depends only on the world's seed and where it stands to the meter, so the server
		/// and every client make the same one, and that another world picks other farms
		/// </summary>
		[Fact]
		public void PickFollowsTheSeedAndTheSpot()
		{
			int differ = 0;
			for (int i = 0; i < 400; i++)
			{
				Vector3 spot = new Vector3(i * 97.1f - 5000f, 30f, i * -53.7f + 2000f);
				bool picked = FarmSpawns.StaysAbandoned(42, spot);
				Assert.Equal(picked, FarmSpawns.StaysAbandoned(42, spot));
				Assert.Equal(picked, FarmSpawns.StaysAbandoned(42, new Vector3(spot.x, spot.y + 12f, spot.z)));
				if (picked != FarmSpawns.StaysAbandoned(43, spot))
				{
					differ++;
				}
			}
			Assert.True(differ > 80, "another seed leaves other farms abandoned");
		}

		/// <summary>
		/// Checks that a farm spawned by a command is moved, a few whole meters at most, to a spot that isn't left
		/// abandoned, and stays put where it already isn't
		/// </summary>
		[Fact]
		public void SpawnedFarmMovesToAVillageSpot()
		{
			int moved = 0;
			for (int i = 0; i < 200; i++)
			{
				Vector3 point = new Vector3(i * 131f - 9000f, 25f, i * 77f - 3000f);
				Vector3 spot = FarmSpawns.VillageSpot(7, point);
				Assert.False(FarmSpawns.StaysAbandoned(7, spot));
				Assert.Equal(point.y, spot.y);
				Assert.True(Mathf.Abs(spot.x - point.x) <= 3f && Mathf.Abs(spot.z - point.z) <= 3f);
				if (FarmSpawns.StaysAbandoned(7, point))
				{
					moved++;
					Assert.NotEqual(point, spot);
				}
				else
				{
					Assert.Equal(point, spot);
				}
			}
			Assert.True(moved > 0, "some of the points were left abandoned and moved");
		}

		/// <summary>
		/// Makes one of a village's houses
		/// </summary>
		/// <param name="x">Where its middle stands across</param>
		/// <param name="z">Where its middle stands deep</param>
		/// <returns>The house</returns>
		private static VillagePaths.House VillageHouse(float x, float z)
		{
			return(new VillagePaths.House { Center = new Vector3(x, 0f, z), HalfSize = 4f });
		}

		/// <summary>
		/// Checks that an object belongs to the nearest house reaching it, seen from above, whatever its height
		/// </summary>
		[Fact]
		public void ObjectStandsInTheNearestHouseReachingIt()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { VillageHouse(0f, 0f), VillageHouse(10f, 0f) };
			List<float> reaches = new List<float> { 8f, 8f };
			Assert.Equal(0, FarmSpawns.HouseOf(new Vector3(2f, 3f, 1f), houses, reaches));
			Assert.Equal(1, FarmSpawns.HouseOf(new Vector3(6f, 3f, 0f), houses, reaches));
			Assert.Equal(0, FarmSpawns.HouseOf(new Vector3(0f, 40f, 0f), houses, reaches));
		}

		/// <summary>
		/// Checks that an object past every house's reach stands in none of them, each house going by its own reach
		/// </summary>
		[Fact]
		public void ObjectOutsideEveryHouseStandsInNone()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { VillageHouse(0f, 0f), VillageHouse(10f, 0f) };
			List<float> reaches = new List<float> { 8f, 3f };
			Assert.Equal(-1, FarmSpawns.HouseOf(new Vector3(0f, 0f, 9f), houses, reaches));
			Assert.Equal(0, FarmSpawns.HouseOf(new Vector3(6f, 0f, 0f), houses, reaches));
			Assert.Equal(-1, FarmSpawns.HouseOf(new Vector3(20f, 0f, 0f), new List<VillagePaths.House>(), new List<float>()));
		}

		/// <summary>
		/// Checks that fixing up a house taken in late takes out its wild beehive whoever's it is, clears its vines and
		/// repairs the rest of what wears, leaving what a player or the village built and what doesn't wear alone
		/// </summary>
		[Fact]
		public void LateHouseFixesHivesVinesAndDamage()
		{
			Assert.Equal(FarmSpawns.LateFix.TakeOutHive, FarmSpawns.LateFixFor("Beehive", true, false, false));
			Assert.Equal(FarmSpawns.LateFix.TakeOutHive, FarmSpawns.LateFixFor("Beehive", true, false, true));
			Assert.Equal(FarmSpawns.LateFix.ClearVines, FarmSpawns.LateFixFor("vines", true, false, false));
			Assert.Equal(FarmSpawns.LateFix.ClearVines, FarmSpawns.LateFixFor("Vines2", false, false, false));
			Assert.Equal(FarmSpawns.LateFix.Repair, FarmSpawns.LateFixFor("wood_wall_half", true, false, false));
			Assert.Equal(FarmSpawns.LateFix.None, FarmSpawns.LateFixFor("wood_wall_half", true, true, false));
			Assert.Equal(FarmSpawns.LateFix.None, FarmSpawns.LateFixFor("piece_beehive", true, false, true));
			Assert.Equal(FarmSpawns.LateFix.None, FarmSpawns.LateFixFor("Pickable_Mushroom", false, false, false));
		}

		/// <summary>
		/// Checks that the farms kept for villages are all at least the gap apart, that one far from the rest is always
		/// kept, and that the same seed leaves the same farms abandoned
		/// </summary>
		[Fact]
		public void KeepsVillagesAGapApart()
		{
			List<Vector2> farms = new List<Vector2> { new Vector2(0f, 0f), new Vector2(200f, 0f), new Vector2(400f, 100f), new Vector2(-300f, -300f), new Vector2(3000f, 3000f), new Vector2(3100f, 3000f), new Vector2(-3000f, 0f) };
			for (int seed = 1; seed <= 20; seed++)
			{
				List<int> dropped = FarmSpawns.CrowdedFarms(seed, farms, 500f);
				List<int> kept = new List<int>();
				for (int i = 0; i < farms.Count; i++)
				{
					if (!dropped.Contains(i))
					{
						kept.Add(i);
					}
				}
				foreach (int a in kept)
				{
					foreach (int b in kept)
					{
						Assert.True(a == b || Vector2.Distance(farms[a], farms[b]) >= 500f, "seed " + seed + " keeps farms " + a + " and " + b);
					}
				}
				Assert.Contains(6, kept);
				Assert.True(kept.Contains(4) != kept.Contains(5), "seed " + seed + " keeps one of the pair 100m apart");
				Assert.Equal(dropped, FarmSpawns.CrowdedFarms(seed, farms, 500f));
			}
			Assert.Empty(FarmSpawns.CrowdedFarms(1, new List<Vector2> { new Vector2(0f, 0f), new Vector2(600f, 0f) }, 500f));
		}
	}
}
