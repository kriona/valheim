using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which heights count as on a house's floor for a spot picked on it to rest, shelter or talk on, and the order
	/// spots on it are taken in
	/// </summary>
	public class FloorSpotTests
	{
		/// <summary>
		/// Checks that a spot from a meter below the house's floor up to where its upper floors start is on its ground
		/// floor - a city building's floor raised a meter or more above the ground its middle stands on too - and an
		/// upper floor or the water's surface at the sea's level under a house standing higher isn't
		/// </summary>
		/// <param name="height">The spot's height</param>
		/// <param name="floor">The floor's height</param>
		/// <param name="expected">Whether it's on the floor</param>
		[Theory]
		[InlineData(36.2f, 36f, true)]
		[InlineData(37.3f, 36.5f, true)]
		[InlineData(35f, 36f, true)]
		[InlineData(46.2f, 45.2f, true)]
		[InlineData(46.7f, 45.2f, true)]
		[InlineData(38.4f, 36f, true)]
		[InlineData(34.9f, 36f, false)]
		[InlineData(38.5f, 36f, false)]
		[InlineData(50.2f, 45.2f, false)]
		[InlineData(30f, 36f, false)]
		[InlineData(30f, 31.8f, false)]
		public void OnGroundFloorBelowTheUpperFloors(float height, float floor, bool expected)
		{
			Assert.Equal(expected, VillageLife.OnHouseFloor(height, floor));
		}

		/// <summary>
		/// Checks that the points tried on a house's floor reach across and along it as far as its walls less the inset
		/// from them, so a long, narrow house is tried all along it and no point falls outside it
		/// </summary>
		[Fact]
		public void FloorSamplesStayWithinTheWalls()
		{
			Vector2 half = new Vector2(3f, 8f);
			Vector2 corner = VillageLife.FloorSampleLocal(half, 1f, -1f);
			Assert.Equal(1.5f, corner.x, 3);
			Assert.Equal(-6.5f, corner.y, 3);
			Assert.Equal(Vector2.zero, VillageLife.FloorSampleLocal(half, 0f, 0f));
			Vector2 narrow = VillageLife.FloorSampleLocal(new Vector2(1f, 4f), 1f, 1f);
			Assert.Equal(0f, narrow.x, 3);
			Assert.Equal(2.5f, narrow.y, 3);
		}

		/// <summary>
		/// Checks that spots rank indoors with room around them first, then indoors by the navmesh's edge, indoors near a
		/// door, outdoors clear of the doors and outdoors near them
		/// </summary>
		[Fact]
		public void RanksRoomyIndoorSpotsFirst()
		{
			int roomy = VillageLife.FloorSpotRank(true, true, true);
			int byEdge = VillageLife.FloorSpotRank(true, true, false);
			int nearDoor = VillageLife.FloorSpotRank(true, false, false);
			int outdoorClear = VillageLife.FloorSpotRank(false, true, false);
			int outdoorNearDoor = VillageLife.FloorSpotRank(false, false, false);
			Assert.Equal(0, roomy);
			Assert.True(roomy < byEdge);
			Assert.True(byEdge < nearDoor);
			Assert.True(nearDoor < outdoorClear);
			Assert.True(outdoorClear < outdoorNearDoor);
		}

		/// <summary>
		/// Checks that every indoor spot ranks among the indoor ranks, taken before the house's middle, and no outdoor one
		/// does
		/// </summary>
		/// <param name="inside">Whether the spot is indoors</param>
		/// <param name="clear">Whether it's clear of the doors</param>
		/// <param name="roomy">Whether it has room around it</param>
		[Theory]
		[InlineData(true, true, true)]
		[InlineData(true, true, false)]
		[InlineData(true, false, false)]
		[InlineData(true, false, true)]
		[InlineData(false, true, false)]
		[InlineData(false, false, false)]
		[InlineData(false, true, true)]
		public void IndoorSpotsRankBeforeTheMiddle(bool inside, bool clear, bool roomy)
		{
			Assert.Equal(inside, VillageLife.FloorSpotRank(inside, clear, roomy) < VillageLife.FloorSpotIndoorRanks);
		}

		/// <summary>
		/// Checks that room around a spot only puts it first indoors and clear of the doors
		/// </summary>
		[Fact]
		public void RoomOnlyCountsIndoorsClearOfDoors()
		{
			Assert.Equal(VillageLife.FloorSpotRank(true, false, false), VillageLife.FloorSpotRank(true, false, true));
			Assert.Equal(VillageLife.FloorSpotRank(false, true, false), VillageLife.FloorSpotRank(false, true, true));
		}
	}
}
