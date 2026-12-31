using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how a village's houses are noted and read back, which of them are its core rather than outposts, and how
	/// far a point is outside it or whether it's in one of its houses
	/// </summary>
	public class VillageTests
	{
		/// <summary>
		/// Makes a house
		/// </summary>
		/// <param name="x">Where its middle is east</param>
		/// <param name="z">Where its middle is north</param>
		/// <param name="halfSize">How far its walls are from its middle</param>
		/// <returns>The house</returns>
		private static VillagePaths.House House(float x, float z, float halfSize)
		{
			return(new VillagePaths.House { Center = new Vector3(x, 0f, z), HalfSize = halfSize });
		}

		/// <summary>
		/// Makes a village with zones, a middle and a reach around them, and no generator
		/// </summary>
		/// <param name="zones">Its zones</param>
		/// <param name="middle">Its middle</param>
		/// <param name="radius">How far from its middle its zones reach</param>
		/// <returns>The village</returns>
		private static Village MakeVillage(List<Village.Zone> zones, Vector3 middle, float radius)
		{
			Village village = new Village();
			village.Zones = zones;
			village.Middle = middle;
			village.Radius = radius;
			return(village);
		}

		/// <summary>
		/// Checks that the village's edge in a direction is where the farthest zone that way ends, whatever a zone in
		/// another direction reaches, and its whole reach with no zones
		/// </summary>
		[Fact]
		public void EdgeLiesPastTheLastZoneThatWay()
		{
			Vector3 middle = new Vector3(100f, 30f, 200f);
			List<Village.Zone> zones = new List<Village.Zone>
			{
				new Village.Zone { Center = middle, Radius = 31f },
				new Village.Zone { Center = middle + new Vector3(60f, 5f, 0f), Radius = 9f },
				new Village.Zone { Center = middle + new Vector3(3f, 0f, 40f), Radius = 5f }
			};
			Village village = MakeVillage(zones, middle, 69f);
			Assert.Equal(69f, village.EdgeAlong(Vector3.right), 3);
			Assert.Equal(31f, village.EdgeAlong(Vector3.left), 3);
			// The line north goes through the third zone 3 meters from its middle
			Assert.Equal(44f, village.EdgeAlong(Vector3.forward), 3);
			Assert.Equal(31f, village.EdgeAlong(Vector3.back), 3);
			Village offCenter = MakeVillage(new List<Village.Zone> { zones[1] }, middle, 69f);
			Assert.Equal(69f, offCenter.EdgeAlong(Vector3.right), 3);
			Assert.Equal(0f, offCenter.EdgeAlong(Vector3.left), 3);
			Assert.Equal(0f, offCenter.EdgeAlong(Vector3.forward), 3);
			Assert.Equal(69f, MakeVillage(new List<Village.Zone>(), middle, 69f).EdgeAlong(Vector3.left), 3);
		}

		/// <summary>
		/// Writes houses and reads them back
		/// </summary>
		/// <param name="houses">The houses</param>
		/// <returns>The houses read back</returns>
		private static List<VillagePaths.House> RoundTrip(List<VillagePaths.House> houses)
		{
			return(VillagePaths.ReadHouses(Village.WriteHouses(houses)));
		}

		/// <summary>
		/// Checks that a village with no houses reads back with none
		/// </summary>
		[Fact]
		public void ReadsBackNoHouses()
		{
			Assert.Empty(RoundTrip(new List<VillagePaths.House>()));
		}

		/// <summary>
		/// Checks that one house reads back with its middle, height and all, and its half size
		/// </summary>
		[Fact]
		public void ReadsBackOneHouse()
		{
			List<VillagePaths.House> read = RoundTrip(new List<VillagePaths.House> { new VillagePaths.House { Center = new Vector3(12.5f, 30.25f, -7.75f), HalfSize = 6f } });
			Assert.Single(read);
			Assert.Equal(12.5f, read[0].Center.x);
			Assert.Equal(30.25f, read[0].Center.y);
			Assert.Equal(-7.75f, read[0].Center.z);
			Assert.Equal(6f, read[0].HalfSize);
		}

		/// <summary>
		/// Checks that a turned house reads back with half its width and depth and which way it's turned
		/// </summary>
		[Fact]
		public void ReadsBackATurnedHouse()
		{
			List<VillagePaths.House> read = RoundTrip(new List<VillagePaths.House> { new VillagePaths.House { Center = new Vector3(1f, 2f, 3f), HalfSize = 6f, Half = new Vector2(3.5f, 6f), Yaw = 137.5f } });
			Assert.Single(read);
			Assert.Equal(new Vector2(3.5f, 6f), read[0].Half);
			Assert.Equal(137.5f, read[0].Yaw);
		}

		/// <summary>
		/// Checks that three houses read back in the order they were written, each with its own middle and half size
		/// </summary>
		[Fact]
		public void ReadsBackThreeHousesInOrder()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House>
			{
				new VillagePaths.House { Center = new Vector3(-100f, 22f, 340.5f), HalfSize = 4.5f },
				new VillagePaths.House { Center = new Vector3(0f, 0f, 0f), HalfSize = 0f },
				new VillagePaths.House { Center = new Vector3(2048.125f, -3f, -9000f), HalfSize = 11.25f }
			};
			List<VillagePaths.House> read = RoundTrip(houses);
			Assert.Equal(3, read.Count);
			for (int i = 0; i < houses.Count; i++)
			{
				Assert.Equal(houses[i].Center.x, read[i].Center.x);
				Assert.Equal(houses[i].Center.y, read[i].Center.y);
				Assert.Equal(houses[i].Center.z, read[i].Center.z);
				Assert.Equal(houses[i].HalfSize, read[i].HalfSize);
			}
		}

		/// <summary>
		/// Checks that the gap between two houses is measured wall to wall across the ground, and is 0 when they touch
		/// or overlap
		/// </summary>
		[Fact]
		public void MeasuresTheGapWallToWall()
		{
			Assert.Equal(13f, Village.Gap(House(0f, 0f, 3f), House(20f, 0f, 4f)), 3);
			Assert.Equal(13f, Village.Gap(House(0f, 0f, 3f), new VillagePaths.House { Center = new Vector3(20f, 50f, 0f), HalfSize = 4f }), 3);
			Assert.Equal(0f, Village.Gap(House(0f, 0f, 3f), House(7f, 0f, 4f)), 3);
			Assert.Equal(0f, Village.Gap(House(0f, 0f, 5f), House(2f, 0f, 5f)), 3);
		}

		/// <summary>
		/// Checks that the core reaches out from a farmhouse along a chain of houses each within 15 meters of the last,
		/// wall to wall - the gap right at the limit counting - leaving out an outpost farther off, whatever order the
		/// houses are listed in
		/// </summary>
		[Fact]
		public void CoreChainsOutFromTheFarmhouse()
		{
			VillagePaths.House farmhouse = House(0f, 0f, 5f);
			VillagePaths.House near = House(25f, 0f, 5f);
			VillagePaths.House chained = House(50f, 0f, 5f);
			VillagePaths.House outpost = House(100f, 0f, 5f);
			List<VillagePaths.House> core = Village.Core(new List<VillagePaths.House> { farmhouse }, new List<VillagePaths.House> { outpost, chained, near, farmhouse });
			Assert.Equal(3, core.Count);
			Assert.Contains(core, (VillagePaths.House house) => house.Center.x == 0f);
			Assert.Contains(core, (VillagePaths.House house) => house.Center.x == 25f);
			Assert.Contains(core, (VillagePaths.House house) => house.Center.x == 50f);
			Assert.DoesNotContain(core, (VillagePaths.House house) => house.Center.x == 100f);
		}

		/// <summary>
		/// Checks that a house just past 15 meters from the farmhouse's walls is an outpost, as is one that's only near
		/// that outpost
		/// </summary>
		[Fact]
		public void CoreLeavesOutHousesPastTheGap()
		{
			VillagePaths.House farmhouse = House(0f, 0f, 5f);
			List<VillagePaths.House> houses = new List<VillagePaths.House> { farmhouse, House(25.5f, 0f, 5f), House(40f, 0f, 5f) };
			List<VillagePaths.House> core = Village.Core(new List<VillagePaths.House> { farmhouse }, houses);
			Assert.Single(core);
			Assert.Equal(0f, core[0].Center.x);
		}

		/// <summary>
		/// Checks that a farmhouse is matched to a house of the village within a meter of its middle
		/// </summary>
		[Fact]
		public void CoreMatchesAFarmhouseWithinAMeter()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { House(0f, 0f, 5f), House(100f, 0f, 5f) };
			List<VillagePaths.House> core = Village.Core(new List<VillagePaths.House> { House(0.3f, 0.4f, 5f) }, houses);
			Assert.Single(core);
			Assert.Equal(0f, core[0].Center.x);
		}

		/// <summary>
		/// Checks that every house is in the core when the village has no farmhouses, or none of them is among its
		/// houses
		/// </summary>
		[Fact]
		public void CoreIsEveryHouseWithNoFarmhouses()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { House(0f, 0f, 5f), House(100f, 0f, 5f), House(300f, 0f, 5f) };
			Assert.Equal(3, Village.Core(new List<VillagePaths.House>(), houses).Count);
			Assert.Equal(3, Village.Core(new List<VillagePaths.House> { House(500f, 0f, 5f) }, houses).Count);
		}

		/// <summary>
		/// Checks that a village keeps its lists of houses when the same houses are read again, from the same arrays or
		/// from new ones holding the same bytes
		/// </summary>
		[Fact]
		public void KeepsItsHouseListsWhileTheHousesAreTheSame()
		{
			byte[] farmhouses = Village.WriteHouses(new List<VillagePaths.House> { House(0f, 0f, 5f) });
			byte[] all = Village.WriteHouses(new List<VillagePaths.House> { House(0f, 0f, 5f), House(20f, 0f, 5f), House(300f, 0f, 5f) });
			Village village = new Village();
			village.ReadHouseLists(farmhouses, all);
			List<VillagePaths.House> houses = village.Houses;
			List<VillagePaths.House> core = village.CoreHouses;
			Assert.Equal(3, houses.Count);
			Assert.Equal(2, core.Count);
			village.ReadHouseLists(farmhouses, all);
			village.ReadHouseLists((byte[])farmhouses.Clone(), (byte[])all.Clone());
			Assert.Same(houses, village.Houses);
			Assert.Same(core, village.CoreHouses);
		}

		/// <summary>
		/// Checks that a house added, changed or removed, and a change to the farmhouses alone, show in a village's lists
		/// of houses the next time they're read
		/// </summary>
		[Fact]
		public void ReadsItsHousesAgainOnceTheyChange()
		{
			byte[] farmhouses = Village.WriteHouses(new List<VillagePaths.House> { House(0f, 0f, 5f) });
			Village village = new Village();
			village.ReadHouseLists(farmhouses, farmhouses);
			Assert.Single(village.Houses);
			village.ReadHouseLists(farmhouses, Village.WriteHouses(new List<VillagePaths.House> { House(0f, 0f, 5f), House(300f, 0f, 5f) }));
			Assert.Equal(2, village.Houses.Count);
			Assert.Single(village.CoreHouses);
			byte[] moved = Village.WriteHouses(new List<VillagePaths.House> { House(0f, 0f, 5f), House(310f, 0f, 5f) });
			village.ReadHouseLists(farmhouses, moved);
			Assert.Equal(310f, village.Houses[1].Center.x);
			village.ReadHouseLists(Village.WriteHouses(new List<VillagePaths.House> { House(310f, 0f, 5f) }), moved);
			Assert.Equal(310f, Assert.Single(village.CoreHouses).Center.x);
			village.ReadHouseLists(farmhouses, farmhouses);
			Assert.Single(village.Houses);
			village.ReadHouseLists(null, null);
			Assert.Empty(village.Houses);
			Assert.Empty(village.CoreHouses);
		}

		/// <summary>
		/// Checks that arrays are the same by the bytes in them, and that no array is only the same as no array
		/// </summary>
		[Fact]
		public void ComparesArraysByTheirBytes()
		{
			Assert.True(Village.SameBytes(null, null));
			Assert.True(Village.SameBytes(new byte[] { 1, 2 }, new byte[] { 1, 2 }));
			Assert.False(Village.SameBytes(new byte[] { 1, 2 }, new byte[] { 1, 3 }));
			Assert.False(Village.SameBytes(new byte[] { 1, 2 }, new byte[] { 1, 2, 3 }));
			Assert.False(Village.SameBytes(null, new byte[0]));
			Assert.False(Village.SameBytes(new byte[0], null));
		}

		/// <summary>
		/// Checks that a point on a zone's edge is 0 outside the village and inside it, however high it is, and a point
		/// past the edge is as far outside as it is past it
		/// </summary>
		[Fact]
		public void EdgeOfAZoneIsInside()
		{
			Village village = MakeVillage(new List<Village.Zone> { new Village.Zone { Center = new Vector3(0f, 0f, 0f), Radius = 10f } }, new Vector3(0f, 0f, 0f), 10f);
			Assert.Equal(0f, village.DistanceOutside(new Vector3(10f, 0f, 0f)), 3);
			Assert.True(village.Contains(new Vector3(10f, 0f, 0f)));
			Assert.True(village.Contains(new Vector3(6f, 50f, 8f)));
			Assert.Equal(3f, village.DistanceOutside(new Vector3(13f, 0f, 0f)), 3);
			Assert.False(village.Contains(new Vector3(13f, 0f, 0f)));
		}

		/// <summary>
		/// Checks that a point in either of two zones is inside the village, and one between them is as far outside as
		/// it is from the nearer zone's edge
		/// </summary>
		[Fact]
		public void InsideEitherOfTwoZones()
		{
			List<Village.Zone> zones = new List<Village.Zone>
			{
				new Village.Zone { Center = new Vector3(0f, 0f, 0f), Radius = 10f },
				new Village.Zone { Center = new Vector3(40f, 0f, 0f), Radius = 5f }
			};
			Village village = MakeVillage(zones, new Vector3(20f, 0f, 0f), 30f);
			Assert.True(village.Contains(new Vector3(38f, 0f, 0f)));
			Assert.Equal(0f, village.DistanceOutside(new Vector3(38f, 0f, 0f)), 3);
			Assert.True(village.Contains(new Vector3(-5f, 0f, 5f)));
			Assert.Equal(10f, village.DistanceOutside(new Vector3(25f, 0f, 0f)), 3);
			Assert.False(village.Contains(new Vector3(25f, 0f, 0f)));
			Assert.Equal(10f, village.DistanceOutside(new Vector3(20f, 0f, 0f)), 3);
		}

		/// <summary>
		/// Checks that a point is within a reach of the village when it's no further outside it than the reach, both near
		/// a zone and past the village's whole radius
		/// </summary>
		[Fact]
		public void WithinReachOfTheZones()
		{
			List<Village.Zone> zones = new List<Village.Zone>
			{
				new Village.Zone { Center = new Vector3(0f, 0f, 0f), Radius = 10f },
				new Village.Zone { Center = new Vector3(40f, 0f, 0f), Radius = 5f }
			};
			Village village = MakeVillage(zones, new Vector3(20f, 0f, 0f), 30f);
			Assert.True(village.Within(new Vector3(5f, 0f, 0f), 0f));
			Assert.False(village.Within(new Vector3(25f, 0f, 0f), 0f));
			Assert.True(village.Within(new Vector3(25f, 0f, 0f), 10f));
			Assert.False(village.Within(new Vector3(25f, 0f, 0f), 9.9f));
			Assert.True(village.Within(new Vector3(-30f, 0f, 0f), 20f));
			Assert.False(village.Within(new Vector3(-30f, 0f, 0f), 19.9f));
			Assert.False(village.Within(new Vector3(500f, 0f, 0f), 100f));
			Assert.False(village.Within(new Vector3(5f, 5000f, 0f), 100f));
		}

		/// <summary>
		/// Checks that a village with no zones measures from its middle and reach instead
		/// </summary>
		[Fact]
		public void NoZonesMeasuresFromTheMiddle()
		{
			Village village = MakeVillage(new List<Village.Zone>(), new Vector3(100f, 0f, 100f), 20f);
			Assert.Equal(10f, village.DistanceOutside(new Vector3(100f, 0f, 130f)), 3);
			Assert.False(village.Contains(new Vector3(100f, 0f, 130f)));
			Assert.Equal(0f, village.DistanceOutside(new Vector3(120f, 0f, 100f)), 3);
			Assert.True(village.Contains(new Vector3(110f, 0f, 100f)));
		}

		/// <summary>
		/// Checks that a point is in a house within its square walls and the padding past them, right at the padding
		/// counting, and the corners too
		/// </summary>
		[Fact]
		public void InHousePaddingCounts()
		{
			VillagePaths.House house = House(0f, 0f, 4f);
			Assert.True(Village.InHouse(house, new Vector3(4f, 0f, 0f), 0f));
			Assert.True(Village.InHouse(house, new Vector3(5f, 0f, 0f), 1f));
			Assert.True(Village.InHouse(house, new Vector3(-5f, 0f, 5f), 1f));
			Assert.False(Village.InHouse(house, new Vector3(5.5f, 0f, 0f), 1f));
			Assert.False(Village.InHouse(house, new Vector3(0f, 0f, -4.5f), 0f));
		}

		/// <summary>
		/// Checks that the house a point is in is the one whose bounds hold it, as a bed in the corner of a city's
		/// barracks whose middle is farther than a smaller house's beside it - and none when no house holds it, with the
		/// padding counting
		/// </summary>
		[Fact]
		public void HouseAroundHoldsThePointRatherThanTheNearestMiddle()
		{
			VillagePaths.House barracks = new VillagePaths.House { Center = new Vector3(3738f, 46f, 2628f), HalfSize = 19f, Half = new Vector2(19f, 18.25f) };
			VillagePaths.House neighbor = new VillagePaths.House { Center = new Vector3(3711f, 46f, 2622f), HalfSize = 7f };
			List<VillagePaths.House> houses = new List<VillagePaths.House> { neighbor, barracks };
			Assert.True(Village.HouseAround(houses, new Vector3(3725f, 52f, 2617f), 0f, out VillagePaths.House house));
			Assert.Equal(barracks.Center, house.Center);
			Assert.True(Village.HouseAround(houses, new Vector3(3708f, 46f, 2622f), 0f, out house));
			Assert.Equal(neighbor.Center, house.Center);
			Assert.False(Village.HouseAround(houses, new Vector3(3700f, 46f, 2700f), 0f, out _));
			Assert.False(Village.HouseAround(houses, new Vector3(3738f, 46f, 2647f), 0f, out _));
			Assert.True(Village.HouseAround(houses, new Vector3(3738f, 46f, 2647f), 1f, out house));
			Assert.Equal(barracks.Center, house.Center);
		}

		/// <summary>
		/// Checks that where two houses' bounds overlap, the house a point is in is the one it stands deeper inside
		/// </summary>
		[Fact]
		public void HouseAroundTakesTheDeeperOfOverlappingHouses()
		{
			VillagePaths.House west = House(0f, 0f, 5f);
			VillagePaths.House east = House(8f, 0f, 5f);
			List<VillagePaths.House> houses = new List<VillagePaths.House> { west, east };
			Assert.True(Village.HouseAround(houses, new Vector3(3.5f, 0f, 0f), 0f, out VillagePaths.House house));
			Assert.Equal(west.Center, house.Center);
			Assert.True(Village.HouseAround(houses, new Vector3(4.5f, 0f, 0f), 0f, out house));
			Assert.Equal(east.Center, house.Center);
		}

		/// <summary>
		/// Checks that a long, narrow house lined up with the world holds points only within its own width, not out
		/// past its long walls as far as its length
		/// </summary>
		[Fact]
		public void NarrowHouseEndsAtItsLongWalls()
		{
			VillagePaths.House house = new VillagePaths.House { Center = Vector3.zero, HalfSize = 6f, Half = new Vector2(3f, 6f) };
			Assert.True(Village.InHouse(house, new Vector3(2.5f, 0f, 5.5f), 0f));
			Assert.False(Village.InHouse(house, new Vector3(4f, 0f, 0f), -0.5f));
			Assert.False(Village.InHouse(house, new Vector3(5f, 0f, 0f), 1f));
			Assert.True(Village.InHouse(house, new Vector3(0f, 0f, 6.5f), 1f));
		}

		/// <summary>
		/// Checks that a turned house holds points along its own length, out at its turned ends, and not the corners
		/// of a square lined up with the world that reach past its walls
		/// </summary>
		[Fact]
		public void TurnedHouseFollowsItsWalls()
		{
			// Turned 90 degrees, its length runs east and west
			VillagePaths.House across = new VillagePaths.House { Center = new Vector3(10f, 0f, 10f), HalfSize = 6f, Half = new Vector2(3f, 6f), Yaw = 90f };
			Assert.True(Village.InHouse(across, new Vector3(15.5f, 0f, 10f), 0f));
			Assert.False(Village.InHouse(across, new Vector3(10f, 0f, 14f), 0f));
			// Turned 45 degrees, a point straight east of its middle is past its side wall
			VillagePaths.House slanted = new VillagePaths.House { Center = Vector3.zero, HalfSize = 6f, Half = new Vector2(3f, 6f), Yaw = 45f };
			Assert.False(Village.InHouse(slanted, new Vector3(5f, 0f, 0f), -0.5f));
			Assert.True(Village.InHouse(slanted, new Vector3(3.5f, 0f, 3.5f), 0f));
			Assert.False(Village.InHouse(slanted, new Vector3(-3.5f, 0f, 3.5f), 0f));
		}

		/// <summary>
		/// Checks how far in from a turned house's nearest wall a point is, and how far out past one
		/// </summary>
		[Fact]
		public void HouseDepthMeasuresToTheWalls()
		{
			VillagePaths.House house = new VillagePaths.House { Center = Vector3.zero, HalfSize = 6f, Half = new Vector2(3f, 6f), Yaw = 90f };
			Assert.Equal(3f, Village.HouseDepth(house, Vector3.zero), 3);
			Assert.Equal(1f, Village.HouseDepth(house, new Vector3(5f, 0f, 0f)), 3);
			Assert.Equal(-1.5f, Village.HouseDepth(house, new Vector3(0f, 0f, 4.5f)), 3);
		}

		/// <summary>
		/// Checks that a house's floor stands at its lowest door - a city building's raised a meter above the ground its
		/// middle stands on, with a door upstairs above it - leaving out a door of the house next to it
		/// </summary>
		[Fact]
		public void FloorStandsAtTheLowestDoor()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 37.2f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			List<Vector3> doors = new List<Vector3> { new Vector3(10f, 42.2f, 10.5f), new Vector3(13.5f, 38.2f, 5f), new Vector3(10f, 36.4f, 16f) };
			Assert.Equal(38.2f, Village.FloorHeight(house, doors), 3);
		}

		/// <summary>
		/// Checks that a house with no door of its own has its floor at its middle's height
		/// </summary>
		[Fact]
		public void FloorWithNoDoorIsAtTheMiddle()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 37.2f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			Assert.Equal(37.2f, Village.FloorHeight(house, new List<Vector3>()), 3);
			Assert.Equal(37.2f, Village.FloorHeight(house, new List<Vector3> { new Vector3(30f, 30f, 5f) }), 3);
		}

		/// <summary>
		/// Checks that a house whose doors are all upstairs, like a city Tavern whose ground floor opens through arches,
		/// has its floor at its middle's height rather than at a door upstairs
		/// </summary>
		[Fact]
		public void FloorWithDoorsOnlyUpstairsIsAtTheMiddle()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 58f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			List<Vector3> doors = new List<Vector3> { new Vector3(8f, 67.2f, 5f), new Vector3(12f, 68.2f, 2f), new Vector3(10f, 67.2f, 9f) };
			Assert.Equal(58f, Village.FloorHeight(house, doors), 3);
		}

		/// <summary>
		/// Checks that a door just under VillageLife.UpstairsRise above a house's middle counts toward its floor, and one
		/// at that rise doesn't
		/// </summary>
		[Fact]
		public void FloorCountsDoorsUnderTheUpstairsRise()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 58f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			Assert.Equal(60.4f, Village.FloorHeight(house, new List<Vector3> { new Vector3(13.5f, 60.4f, 5f) }), 3);
			Assert.Equal(58f, Village.FloorHeight(house, new List<Vector3> { new Vector3(13.5f, 58f + VillageLife.UpstairsRise, 5f) }), 3);
		}

		/// <summary>
		/// Checks that a house whose doors are all upstairs, like a city Tavern whose ground floor opens through arches,
		/// has no door downstairs, and that one door on its ground floor is enough
		/// </summary>
		[Fact]
		public void DoorsOnlyUpstairsAreNoneDownstairs()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(-3780f, 38f, -2734f), HalfSize = 12.5f, Half = new Vector2(12f, 10f), Yaw = 90f };
			List<Vector3> doors = new List<Vector3> { new Vector3(-3773.7f, 48.2f, -2738f), new Vector3(-3774f, 48.2f, -2730f), new Vector3(-3780f, 47.2f, -2736f), new Vector3(-3780f, 47.2f, -2732f) };
			Assert.False(Village.HasDownstairsDoor(house, doors));
			Assert.False(Village.HasDownstairsDoor(house, new List<Vector3>()));
			doors.Add(new Vector3(-3790f, 39.2f, -2734f));
			Assert.True(Village.HasDownstairsDoor(house, doors));
		}

		/// <summary>
		/// Checks that a door just under VillageLife.UpstairsRise above a house's middle is downstairs, and one at that rise
		/// isn't
		/// </summary>
		[Fact]
		public void DownstairsDoorIsUnderTheUpstairsRise()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 58f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			Assert.True(Village.DownstairsDoor(house, new Vector3(13.5f, 60.4f, 5f)));
			Assert.False(Village.DownstairsDoor(house, new Vector3(13.5f, 58f + VillageLife.UpstairsRise, 5f)));
		}

		/// <summary>
		/// Makes a door around a house, as Village.PickDoorsteps reads it
		/// </summary>
		/// <param name="position">Where it stands</param>
		/// <param name="facing">The way it faces</param>
		/// <param name="outer">Whether it's one of a house's outer doors</param>
		/// <returns>The door</returns>
		private static Village.DoorSpot DoorAt(Vector3 position, Vector3 facing, bool outer)
		{
			return(new Village.DoorSpot { Position = position, Facing = facing, Outer = outer });
		}

		/// <summary>
		/// Checks that two points are the same to within a thousandth of a meter
		/// </summary>
		/// <param name="expected">The point expected</param>
		/// <param name="actual">The point found</param>
		private static void AssertNear(Vector3 expected, Vector3 actual)
		{
			Assert.Equal(expected.x, actual.x, 3);
			Assert.Equal(expected.y, actual.y, 3);
			Assert.Equal(expected.z, actual.z, 3);
		}

		/// <summary>
		/// Checks that a city building's doorstep is out from its outer door on its raised ground floor, turned away from
		/// its middle, and not from a door between two rooms upstairs listed before it
		/// </summary>
		[Fact]
		public void DoorstepIsAtTheGroundFloorsOuterDoor()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 37.2f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			List<Village.DoorSpot> doors = new List<Village.DoorSpot>
			{
				DoorAt(new Vector3(10f, 45.7f, 1f), Vector3.forward, false),
				DoorAt(new Vector3(13.5f, 38.2f, 5f), Vector3.left, true)
			};
			List<Vector3> steps = Village.PickDoorsteps(house, doors);
			Assert.Single(steps);
			AssertNear(new Vector3(15.5f, 38.2f, 5f), steps[0]);
		}

		/// <summary>
		/// Checks that a house with no outer door found on its ground floor has the doorsteps of the doors there, still
		/// leaving out the one upstairs
		/// </summary>
		[Fact]
		public void DoorstepsFallBackToTheGroundFloorsDoors()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 37.2f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			List<Village.DoorSpot> doors = new List<Village.DoorSpot>
			{
				DoorAt(new Vector3(10f, 45.7f, 1f), Vector3.forward, false),
				DoorAt(new Vector3(10f, 38.2f, 11.5f), Vector3.forward, false),
				DoorAt(new Vector3(10f, 38.4f, -1.5f), Vector3.forward, false)
			};
			List<Vector3> steps = Village.PickDoorsteps(house, doors);
			Assert.Equal(2, steps.Count);
			AssertNear(new Vector3(10f, 38.2f, 13.5f), steps[0]);
			AssertNear(new Vector3(10f, 38.4f, -3.5f), steps[1]);
		}

		/// <summary>
		/// Checks that a house with no door on its ground floor - only one of the house next to it, well below its middle
		/// - still has that door's doorstep, and one with no doors has none
		/// </summary>
		[Fact]
		public void DoorstepsFallBackToEveryDoor()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 37.2f, 5f), HalfSize = 6.7f, Half = new Vector2(3f, 6f), Yaw = 0f };
			List<Vector3> steps = Village.PickDoorsteps(house, new List<Village.DoorSpot> { DoorAt(new Vector3(18f, 33f, 5f), Vector3.right, true) });
			Assert.Single(steps);
			AssertNear(new Vector3(20f, 33f, 5f), steps[0]);
			Assert.Empty(Village.PickDoorsteps(house, new List<Village.DoorSpot>()));
		}

		/// <summary>
		/// Checks that a house noted with no width and depth of its own is a square of its half size
		/// </summary>
		[Fact]
		public void HouseWithNoWidthIsSquare()
		{
			Assert.Equal(new Vector2(4f, 4f), Village.HouseHalf(House(0f, 0f, 4f)));
			Assert.Equal(new Vector2(2f, 5f), Village.HouseHalf(new VillagePaths.House { HalfSize = 5f, Half = new Vector2(2f, 5f) }));
		}

		/// <summary>
		/// Checks that a point is in the village's houses when it's in any one of them, and in none when it has none
		/// </summary>
		[Fact]
		public void InAnyOfTheVillagesHouses()
		{
			Village village = MakeVillage(new List<Village.Zone>(), new Vector3(0f, 0f, 0f), 0f);
			Assert.False(village.InHouse(new Vector3(0f, 0f, 0f), 1f));
			village.Houses = new List<VillagePaths.House> { House(0f, 0f, 4f), House(30f, 0f, 3f) };
			Assert.True(village.InHouse(new Vector3(34f, 0f, -2f), 1f));
			Assert.False(village.InHouse(new Vector3(15f, 0f, 0f), 1f));
		}

		/// <summary>
		/// Checks that a point in a dungeon right above the village - far up out of the world - counts as nowhere near
		/// it, as the yellow mushrooms in a crypt above a Black Forest village did, while one on the ground there is in it
		/// </summary>
		[Fact]
		public void DungeonAboveIsNotInTheVillage()
		{
			List<Village.Zone> zones = new List<Village.Zone> { new Village.Zone { Center = Vector3.zero, Radius = 30f } };
			Village village = MakeVillage(zones, Vector3.zero, 30f);
			Assert.True(village.Contains(new Vector3(5f, 40f, 5f)));
			Assert.False(village.Contains(new Vector3(5f, 5042f, 5f)));
			Assert.Equal(float.MaxValue, village.DistanceOutside(new Vector3(5f, 5042f, 5f)));
		}

		/// <summary>
		/// Checks that points tried in a zone that hadn't settled, where the navmesh was never built or where nothing is
		/// kept loaded leave whether there's an open spot not known yet, while points that were judged and weren't open
		/// don't
		/// </summary>
		[Fact]
		public void UnsettledUnbuiltOrUnkeptPointsAreNotKnownYet()
		{
			Assert.False(new Village.OpenMisses { InHouse = 3, Water = 2, OffNavmesh = 5, NoWay = 20, Inside = 1 }.NotKnownYet());
			Assert.True(new Village.OpenMisses { NoWay = 29, Unsettled = 1 }.NotKnownYet());
			Assert.True(new Village.OpenMisses { OffNavmesh = 10, Unbuilt = 4 }.NotKnownYet());
			Assert.True(new Village.OpenMisses { NoWay = 29, Unkept = 1 }.NotKnownYet());
		}

		/// <summary>
		/// Checks that the description of points tried names those not judged yet and those lying back inside the fence
		/// only when there are some, so the usual description reads as it does without them
		/// </summary>
		[Fact]
		public void MissesNameUnjudgedPointsOnlyWhenThereAreSome()
		{
			string usual = new Village.OpenMisses { NoWay = 2 }.Describe();
			Assert.DoesNotContain("settled", usual);
			Assert.DoesNotContain("never built", usual);
			Assert.DoesNotContain("kept loaded", usual);
			Assert.DoesNotContain("inside the fence", usual);
			string described = new Village.OpenMisses { Unsettled = 7, Unbuilt = 3, Unkept = 4, Inside = 2 }.Describe();
			Assert.Contains("4 where nothing is kept loaded", described);
			Assert.Contains("7 in a zone that hasn't settled", described);
			Assert.Contains("3 where the navmesh was never built", described);
			Assert.Contains("2 whose spot on the navmesh lay inside the fence", described);
		}

		/// <summary>
		/// Checks that a village's fire is looked for within its radius, measured across the ground, or within 30m of
		/// its middle for a village smaller than that
		/// </summary>
		[Fact]
		public void FireReachIsTheRadiusOrThirtyMeters()
		{
			Vector3 middle = new Vector3(100f, 40f, 100f);
			Assert.True(Village.InFireReach(new Vector3(130f, 40f, 100f), middle, 10f));
			Assert.False(Village.InFireReach(new Vector3(131f, 40f, 100f), middle, 10f));
			Assert.True(Village.InFireReach(new Vector3(100f, 80f, 230f), middle, 130f));
			Assert.False(Village.InFireReach(new Vector3(100f, 40f, 231f), middle, 130f));
		}
	}
}
