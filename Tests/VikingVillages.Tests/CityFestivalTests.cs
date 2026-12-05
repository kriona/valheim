using Activity = VikingVillages.CitySchedule.Activity;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's vikings do on the day of its Harvest Festival
	/// </summary>
	public class CityFestivalTests
	{
		/// <summary>
		/// Checks that nobody does their chores that day but the Watch and the Tavernkeepers
		/// </summary>
		[Fact]
		public void TakesTheDayOff()
		{
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Baker, Activity.Work, 10f, false, true));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 10f, false, true));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Tavernkeeper, Activity.Work, 18f, false, true));
			Assert.Equal(Activity.WakeUp, CityFestival.ActivityAt(Profession.Baker, Activity.WakeUp, 5.5f, false, true));
		}

		/// <summary>
		/// Checks that everyone up at 21:00 is in the plaza until 22:00, the Tavernkeepers and guests too, but the Watch
		/// keeping their posts and anyone asleep by then
		/// </summary>
		[Fact]
		public void GathersInThePlaza()
		{
			Assert.Equal(Activity.Tavern, CityFestival.ActivityAt(Profession.Baker, Activity.Tavern, 20.5f, false, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Baker, Activity.Tavern, 21f, false, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Tavernkeeper, Activity.Work, 21.75f, false, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.None, Activity.Tavern, 21.75f, false, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Watch, Activity.Sleep, 21.75f, false, true));
			Assert.Equal(Activity.Sleep, CityFestival.ActivityAt(Profession.Watch, Activity.Sleep, 21.75f, false, false));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 21.25f, false, true));
			Assert.Equal(Activity.Sleep, CityFestival.ActivityAt(Profession.Baker, Activity.Sleep, 22f, false, true));
		}

		/// <summary>
		/// Checks that the Jarl's speech runs from 21:05 to 21:25, a line every 5 minutes ending with the toast, and that
		/// the fireworks are due from 21:30 until bed
		/// </summary>
		[Fact]
		public void TimesTheSpeechAndFireworks()
		{
			Assert.Equal(-1, CityFestival.SpeechLineAt(21f));
			Assert.Equal(0, CityFestival.SpeechLineAt(21f + 6f / 60f));
			Assert.Equal(1, CityFestival.SpeechLineAt(21f + 11f / 60f));
			Assert.Equal(3, CityFestival.SpeechLineAt(21f + 24f / 60f));
			Assert.Equal(-1, CityFestival.SpeechLineAt(21f + 26f / 60f));
			Assert.True(CityFestival.Toasting(21f + 21f / 60f));
			Assert.False(CityFestival.Toasting(21f + 16f / 60f));
			Assert.False(CityFestival.FireworksDue(21.4f));
			Assert.True(CityFestival.FireworksDue(21.5f));
			Assert.False(CityFestival.FireworksDue(22f));
			Assert.True(CityFestival.SpeechEndHour <= CityFestival.FireworksHour);
		}

		/// <summary>
		/// Checks that the Watch leaving their posts join the tavern at 20:00 and the plaza at 21:00, and go back to their
		/// posts at 22:00
		/// </summary>
		[Fact]
		public void WatchLeavesItsPosts()
		{
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 19.5f, true, true));
			Assert.Equal(Activity.Tavern, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 20.5f, true, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 21.5f, true, true));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 22f, true, true));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Walls, 1)));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Streets, 0)));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Gate, 2)));
			Assert.False(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Gate, 3)));
			Assert.False(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Tower, 0)));
		}
	}
}
