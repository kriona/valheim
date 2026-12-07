using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the sphere a player is within for the name of the village they're in to show at the top of the screen
	/// </summary>
	public class VillageNameHudTests
	{
		/// <summary>
		/// Checks points on the ground and in the air around a village of radius 50 whose middle is at 30 m
		/// </summary>
		/// <param name="x">How far across from the middle the point is</param>
		/// <param name="y">The point's height</param>
		/// <param name="within">Whether it's within the sphere</param>
		[Theory]
		[InlineData(0f, 30f, true)]
		[InlineData(45f, 30f, true)]
		[InlineData(0f, 75f, true)]
		[InlineData(0f, 85f, false)]
		[InlineData(40f, 65f, false)]
		[InlineData(51f, 30f, false)]
		[InlineData(30f, 0f, true)]
		public void OnlyTheAirJustOverTheVillageCounts(float x, float y, bool within)
		{
			Assert.Equal(within, VillageNameHud.InSphere(new Vector3(x, y, 0f), new Vector3(0f, 30f, 0f), 50f));
		}

		/// <summary>
		/// Checks that the time under a city's name is to the last 10 minutes on a 24-hour clock, from midnight round to
		/// just before the next
		/// </summary>
		[Fact]
		public void ShowsTheTimeToTheLastTenMinutes()
		{
			Assert.Equal("0:00", VillageNameHud.CityTime(0f));
			Assert.Equal("6:10", VillageNameHud.CityTime(6.25f / 24f));
			Assert.Equal("6:10", VillageNameHud.CityTime(6.19f / 24f));
			Assert.Equal("12:00", VillageNameHud.CityTime(0.5f));
			Assert.Equal("23:50", VillageNameHud.CityTime(0.9999f));
			Assert.Equal("0:00", VillageNameHud.CityTime(1f));
		}

		/// <summary>
		/// Checks that Clock Mod counts as showing the time only while it's on and always showing, with a format giving
		/// the hours and minutes and a clock string showing that time rather than only the fuzzy words
		/// </summary>
		[Fact]
		public void TellsWhenClockModShowsTheTime()
		{
			Assert.True(VillageNameHud.ClockShowsTime(true, true, false, false, "HH:mm", "<b>{0}</b>"));
			Assert.True(VillageNameHud.ClockShowsTime(true, true, false, false, "h:mm tt", "Day {2} - {0}"));
			// A clock string of only the fuzzy words, whatever the format says
			Assert.False(VillageNameHud.ClockShowsTime(true, true, false, false, "HH:mm", "<b>{1}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, true, false, false, "fuzzy", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, true, false, false, "HH", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(false, true, false, false, "HH:mm", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, false, false, false, "HH:mm", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, true, true, false, "HH:mm", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, true, false, true, "HH:mm", "<b>{0}</b>"));
			Assert.False(VillageNameHud.ClockShowsTime(true, true, false, false, null, "<b>{0}</b>"));
		}
	}
}
