using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests who the Jarl sells a city's Player House to, what its signs then say, and which portals count as its (see
	/// CityPlayerHouse)
	/// </summary>
	public class CityPlayerHouseTests
	{
		/// <summary>
		/// Checks that a pair of portals counts as a Player House's with either end in it or on its wall, so quests' roads
		/// neither go in through one nor come out of one, and that others don't
		/// </summary>
		/// <param name="portal">The x of one portal</param>
		/// <param name="other">The x of the one it leads to</param>
		/// <param name="expected">Whether they're a Player House's</param>
		[Theory]
		[InlineData(1000f, 0f, true)]
		[InlineData(0f, 1000f, true)]
		[InlineData(1006f, 0f, true)]
		[InlineData(1010f, 0f, false)]
		[InlineData(0f, 500f, false)]
		public void PortalsWithAnEndInAPlayerHouseAreIts(float portal, float other, bool expected)
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { new VillagePaths.House { Center = new Vector3(1000f, 30f, 0f), HalfSize = 7f, Half = new Vector2(5f, 5f) } };
			Assert.Equal(expected, CityPlayerHouse.HasPortal(houses, new Vector3(portal, 30f, 0f), new Vector3(other, 30f, 0f)));
			Assert.False(CityPlayerHouse.HasPortal(new List<VillagePaths.House>(), new Vector3(portal, 30f, 0f), new Vector3(other, 30f, 0f)));
		}

		/// <summary>
		/// Checks that a player has to have met at least half the city's Vikings, rounded up
		/// </summary>
		[Fact]
		public void SellsOnceHalfTheCityIsMet()
		{
			Assert.True(CityPlayerHouse.MetEnough(10, 20));
			Assert.False(CityPlayerHouse.MetEnough(9, 20));
			Assert.True(CityPlayerHouse.MetEnough(11, 21));
			Assert.False(CityPlayerHouse.MetEnough(10, 21));
			Assert.True(CityPlayerHouse.MetEnough(0, 0));
		}

		/// <summary>
		/// Checks that once the house is sold, the For Sale sign says it's sold and the other sign welcomes its owner by
		/// name
		/// </summary>
		[Fact]
		public void WritesTheSaleSignsOverOnceSold()
		{
			Assert.Equal("<color=white>Sold!<color=yellow>💰", CityPlayerHouse.SoldSignText("<color=white>For Sale<color=yellow>💰", "Astrid"));
			Assert.Equal("<color=white>Welcome, Astrid", CityPlayerHouse.SoldSignText("<color=white>Speak with the Jarl", "Astrid"));
		}
	}
}
