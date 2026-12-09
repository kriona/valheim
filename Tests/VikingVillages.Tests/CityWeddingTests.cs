using Activity = VikingVillages.CitySchedule.Activity;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's vikings do on a wedding's day, and the ceremony's timing
	/// </summary>
	public class CityWeddingTests
	{
		/// <summary>
		/// Checks that everyone works a normal day, is in the plaza from 17:00 to 18:20 but the Watch keeping their posts
		/// and anyone asleep, and goes to the taverns early after - but the couple, who go straight to bed
		/// </summary>
		[Fact]
		public void GathersForTheWedding()
		{
			Assert.Equal(Activity.Work, CityWedding.ActivityAt(Profession.Baker, Activity.Work, 10f, false, true));
			Assert.Equal(Activity.Celebrate, CityWedding.ActivityAt(Profession.Baker, Activity.Free, 17f, false, true));
			Assert.Equal(Activity.Celebrate, CityWedding.ActivityAt(Profession.Tavernkeeper, Activity.Work, 18f, false, true));
			Assert.Equal(Activity.Work, CityWedding.ActivityAt(Profession.Watch, Activity.Work, 17.5f, false, true));
			Assert.Equal(Activity.Celebrate, CityWedding.ActivityAt(Profession.Watch, Activity.Work, 17.5f, true, true));
			Assert.Equal(Activity.Sleep, CityWedding.ActivityAt(Profession.Watch, Activity.Sleep, 17.5f, false, false));
			Assert.Equal(Activity.Tavern, CityWedding.ActivityAt(Profession.Baker, Activity.Free, 18.5f, false, true));
			Assert.Equal(Activity.Tavern, CityWedding.ActivityAt(Profession.None, Activity.Free, 19f, false, true));
			Assert.Equal(Activity.Work, CityWedding.ActivityAt(Profession.Watch, Activity.Work, 18.5f, true, true));
			Assert.Equal(Activity.Sleep, CityWedding.ActivityAt(Profession.Baker, Activity.Sleep, 22f, false, true));
			Assert.Equal(Activity.Celebrate, CityWedding.ActivityAt(Profession.Baker, Activity.Free, 18f, false, true, true));
			Assert.Equal(Activity.Sleep, CityWedding.ActivityAt(Profession.Baker, Activity.Free, 18.5f, false, true, true));
			Assert.Equal(Activity.Sleep, CityWedding.ActivityAt(Profession.Hunter, Activity.Tavern, 20f, false, true, true));
		}

		/// <summary>
		/// Checks that the ceremony runs a line every 5 minutes from 17:30 - the speech, the vows and the Jarl naming the
		/// couple wed - with Tankards up through the vows, and the fireworks from 18:00
		/// </summary>
		[Fact]
		public void TimesTheCeremony()
		{
			Assert.Equal(-1, CityWedding.LineAt(17.4f));
			Assert.Equal(0, CityWedding.LineAt(17.5f));
			Assert.Equal(CityWedding.FirstVow, CityWedding.LineAt(17.5f + 16f / 60f));
			Assert.Equal(CityWedding.SecondVow, CityWedding.LineAt(17.5f + 21f / 60f));
			Assert.Equal(CityWedding.Pronounce, CityWedding.LineAt(17.5f + 26f / 60f));
			Assert.Equal(-1, CityWedding.LineAt(18f));
			Assert.False(CityWedding.RaisesTankards(2));
			Assert.True(CityWedding.RaisesTankards(CityWedding.FirstVow));
			Assert.True(CityWedding.FireworksDue(18f));
			Assert.False(CityWedding.FireworksDue(CityWedding.EndHour));
			Assert.Null(WeddingSpeech.JarlLines(CityWedding.FirstVow));
			Assert.Same(WeddingSpeech.JarlPronounce, WeddingSpeech.JarlLines(CityWedding.Pronounce));
			Assert.Equal("Sigrun, Bjorn, Bjorn", WeddingSpeech.Fill("{first}, {second}, {partner}", "Sigrun", "Bjorn", "Bjorn"));
		}

		/// <summary>
		/// Checks that the couple talk of their own wedding while it's on, an engaged viking of the one it's to wed, and
		/// the rest of the city of the wedding only while it's on
		/// </summary>
		[Fact]
		public void PicksWhatToSayOfAWedding()
		{
			Assert.Same(WeddingSpeech.EngagedPrepare, WeddingSpeech.AnswersFor(CityCelebration.Stage.PrepareWedding, true, true));
			Assert.Same(WeddingSpeech.EngagedDay, WeddingSpeech.AnswersFor(CityCelebration.Stage.Wedding, true, true));
			Assert.Same(WeddingSpeech.Engaged, WeddingSpeech.AnswersFor(CityCelebration.Stage.None, true, false));
			Assert.Same(WeddingSpeech.Engaged, WeddingSpeech.AnswersFor(CityCelebration.Stage.Wedding, true, false));
			Assert.Same(WeddingSpeech.CityPrepare, WeddingSpeech.AnswersFor(CityCelebration.Stage.PrepareWedding, false, false));
			Assert.Same(WeddingSpeech.CityDay, WeddingSpeech.AnswersFor(CityCelebration.Stage.Wedding, false, false));
			Assert.Null(WeddingSpeech.AnswersFor(CityCelebration.Stage.Harvest, false, false));
			Assert.Null(WeddingSpeech.AnswersFor(CityCelebration.Stage.CleanUp, false, false));
		}
	}
}
