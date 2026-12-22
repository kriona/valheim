using System.Collections.Generic;
using UnityEngine;
using Profession = VikingVillages.CityProfessions.Profession;
using Shift = VikingVillages.CityProfessions.Shift;
using Activity = VikingVillages.CitySchedule.Activity;
using Place = VikingVillages.CityStartSpots.Place;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a new city's vikings start, by their profession and the hour
	/// </summary>
	public class CityStartSpotsTests
	{
		/// <summary>
		/// Works out where a profession starts at an hour, on time and not minding its shop
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="shift">The Watch's shift</param>
		/// <param name="hour">The hour of the day</param>
		/// <returns>Where it starts</returns>
		private static Place At(Profession profession, Shift shift, float hour)
		{
			return(CityStartSpots.PlaceFor(profession, CitySchedule.OnTime(profession, shift, hour), false));
		}

		/// <summary>
		/// Checks that the Watch on watch start at their posts and the rest at home, by shift
		/// </summary>
		[Fact]
		public void WatchStartsOnShift()
		{
			Assert.Equal(Place.Post, At(Profession.Watch, Shift.Morning, 3f));
			Assert.Equal(Place.Post, At(Profession.Watch, Shift.Night, 3f));
			Assert.Equal(Place.Home, At(Profession.Watch, Shift.Day, 3f));
			Assert.Equal(Place.Home, At(Profession.Watch, Shift.Afternoon, 3f));
			Assert.Equal(Place.Post, At(Profession.Watch, Shift.Day, 9f));
			Assert.Equal(Place.Arrival, At(Profession.Watch, Shift.Afternoon, 9f));
		}

		/// <summary>
		/// Checks that shopkeepers and Tavernkeepers start in their buildings at work, a shopkeeper in a tavern after work,
		/// and a shopkeeper minding its shop in its free time in its shop
		/// </summary>
		[Fact]
		public void KeepersStartInTheirBuildings()
		{
			Assert.Equal(Place.Shop, At(Profession.Merchant, Shift.Morning, 10f));
			Assert.Equal(Place.Shop, At(Profession.Baker, Shift.Morning, 6.5f));
			Assert.Equal(Place.Shop, At(Profession.Tavernkeeper, Shift.Morning, 21f));
			Assert.Equal(Place.Arrival, At(Profession.Tavernkeeper, Shift.Morning, 12f));
			Assert.Equal(Place.Tavern, At(Profession.Merchant, Shift.Morning, 18f));
			Assert.Equal(Place.Shop, CityStartSpots.PlaceFor(Profession.Merchant, Activity.Free, true));
		}

		/// <summary>
		/// Checks that the rest start in a tavern in the evening, at home asleep or getting up, and where they came at
		/// work and in their free time
		/// </summary>
		[Fact]
		public void OthersFollowTheirDay()
		{
			Assert.Equal(Place.Tavern, At(Profession.Hunter, Shift.Morning, 21f));
			Assert.Equal(Place.Home, At(Profession.Hunter, Shift.Morning, 23f));
			Assert.Equal(Place.Home, At(Profession.Hunter, Shift.Morning, 6.5f));
			Assert.Equal(Place.Arrival, At(Profession.Hunter, Shift.Morning, 10f));
			Assert.Equal(Place.Tavern, At(Profession.Adventurer, Shift.Morning, 18f));
			Assert.Equal(Place.Arrival, At(Profession.Watch, Shift.Day, 19f));
			Assert.Equal(Place.Arrival, CityStartSpots.PlaceFor(Profession.Hunter, Activity.Celebrate, false));
		}

		/// <summary>
		/// Checks that the vikings' homes are counted by the building within a meter of them, seen from above, and those
		/// near none as elsewhere
		/// </summary>
		[Fact]
		public void CountsHomesByBuilding()
		{
			List<Vector3> centers = new List<Vector3> { new Vector3(-3028f, 55f, 4088f), new Vector3(-3020f, 55f, 4034f), new Vector3(-3086f, 55f, 4039f) };
			List<Vector3> homes = new List<Vector3> { new Vector3(-3028f, 55f, 4088f), new Vector3(-3028.5f, 58f, 4088.5f), new Vector3(-3020f, 55f, 4034f), new Vector3(-3000f, 55f, 4061f), new Vector3(-3028f, 55f, 4090f) };
			int[] counts = CityStartSpots.HomeCounts(centers, homes, out int elsewhere);
			Assert.Equal(new int[] { 2, 1, 0 }, counts);
			Assert.Equal(2, elsewhere);
		}

		/// <summary>
		/// Checks that a viking caught up starts where a new city's would, but at home or at the plaza in its free time,
		/// by its seed, and at the plaza at work with no post or shop, or celebrating
		/// </summary>
		[Fact]
		public void CatchesUpWhereScheduled()
		{
			Assert.Equal(Place.Post, CityStartSpots.CatchUpPlaceFor(Profession.Watch, Activity.Work, false, 1));
			Assert.Equal(Place.Shop, CityStartSpots.CatchUpPlaceFor(Profession.Smith, Activity.Free, true, 1));
			Assert.Equal(Place.Home, CityStartSpots.CatchUpPlaceFor(Profession.Farmer, Activity.Sleep, false, 1));
			Assert.Equal(Place.Tavern, CityStartSpots.CatchUpPlaceFor(Profession.Hunter, Activity.Tavern, false, 1));
			Assert.Equal(Place.Home, CityStartSpots.CatchUpPlaceFor(Profession.Hunter, Activity.Free, false, 2));
			Assert.Equal(Place.Plaza, CityStartSpots.CatchUpPlaceFor(Profession.Hunter, Activity.Free, false, 3));
			Assert.Equal(Place.Plaza, CityStartSpots.CatchUpPlaceFor(Profession.Farmer, Activity.Work, false, 2));
			Assert.Equal(Place.Plaza, CityStartSpots.CatchUpPlaceFor(Profession.Hunter, Activity.Celebrate, false, 2));
		}

		/// <summary>
		/// Checks that a Watch viking's spot up on the walls is taken only with room to stand there and clear of the
		/// fires, and is passed over otherwise, with no room named first
		/// </summary>
		[Fact]
		public void PassesOverCrampedOrFieryPostsUpTop()
		{
			Assert.Equal("", CityStartSpots.PassOverWhy(true, false));
			Assert.Equal("by a fire", CityStartSpots.PassOverWhy(true, true));
			Assert.Equal("no room to stand there", CityStartSpots.PassOverWhy(false, false));
			Assert.Equal("no room to stand there", CityStartSpots.PassOverWhy(false, true));
		}
	}
}
