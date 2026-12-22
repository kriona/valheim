using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a city's music plays, by the Vikings in its building
	/// </summary>
	public class CityMusicCrowdTests
	{
		/// <summary>
		/// Checks that only the taverns' music needs a crowd, whatever the case of its kind
		/// </summary>
		[Fact]
		public void OnlyTavernsNeedACrowd()
		{
			Assert.Equal(CityMusicCrowd.TavernCrowd, CityMusicCrowd.Needed("Tavern"));
			Assert.Equal(CityMusicCrowd.TavernCrowd, CityMusicCrowd.Needed("tavern"));
			Assert.Equal(0, CityMusicCrowd.Needed("Barracks"));
		}

		/// <summary>
		/// Checks that a spot is on the first floor only inside the walls and below where the upstairs starts
		/// </summary>
		[Fact]
		public void FindsTheFirstFloor()
		{
			VillagePaths.House house = new VillagePaths.House { Center = new Vector3(10f, 30f, 20f), HalfSize = 8f, Half = new Vector2(4f, 6f), Yaw = 0f };
			Assert.True(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 30f, 24f)));
			Assert.True(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 30.5f, 24f)));
			Assert.False(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 30f + VillageLife.UpstairsRise, 24f)));
			Assert.False(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 33.5f, 24f)));
			Assert.False(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 28f, 24f)));
			Assert.False(CityMusicCrowd.OnFirstFloor(house, new Vector3(15f, 30f, 24f)));
			Assert.False(CityMusicCrowd.OnFirstFloor(house, new Vector3(12f, 30f, 27f)));
		}

		/// <summary>
		/// Checks that the music starts as soon as the crowd is big enough, and stops only once it's been too small for
		/// the stop delay
		/// </summary>
		[Fact]
		public void StartsAtTheCrowdAndStopsAfterTheDelay()
		{
			int needed = CityMusicCrowd.TavernCrowd;
			Assert.False(CityMusicCrowd.ShouldPlay(false, needed - 1, needed, 0f));
			Assert.True(CityMusicCrowd.ShouldPlay(false, needed, needed, 0f));
			Assert.True(CityMusicCrowd.ShouldPlay(true, needed + 3, needed, 0f));
			Assert.True(CityMusicCrowd.ShouldPlay(true, needed - 1, needed, 0f));
			Assert.True(CityMusicCrowd.ShouldPlay(true, 0, needed, CityMusicCrowd.StopDelay - 0.1f));
			Assert.False(CityMusicCrowd.ShouldPlay(true, needed - 1, needed, CityMusicCrowd.StopDelay));
			Assert.False(CityMusicCrowd.ShouldPlay(false, needed - 1, needed, CityMusicCrowd.StopDelay + 10f));
		}

		/// <summary>
		/// Checks that music needing no crowd always plays
		/// </summary>
		[Fact]
		public void PlaysWithoutACrowdWhenNoneIsNeeded()
		{
			Assert.True(CityMusicCrowd.ShouldPlay(false, 0, 0, 0f));
		}
	}
}
