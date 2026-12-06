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
		/// Checks that shopkeepers and Tavernkeepers start in their buildings at work, and a shopkeeper minding its shop
		/// after work does too
		/// </summary>
		[Fact]
		public void KeepersStartInTheirBuildings()
		{
			Assert.Equal(Place.Shop, At(Profession.Merchant, Shift.Morning, 10f));
			Assert.Equal(Place.Shop, At(Profession.Baker, Shift.Morning, 6.5f));
			Assert.Equal(Place.Shop, At(Profession.Tavernkeeper, Shift.Morning, 21f));
			Assert.Equal(Place.Arrival, At(Profession.Tavernkeeper, Shift.Morning, 12f));
			Assert.Equal(Place.Arrival, At(Profession.Merchant, Shift.Morning, 18f));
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
			Assert.Equal(Place.Arrival, At(Profession.Adventurer, Shift.Morning, 18f));
			Assert.Equal(Place.Arrival, CityStartSpots.PlaceFor(Profession.Hunter, Activity.Celebrate, false));
		}
	}
}
