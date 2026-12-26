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
		/// Checks that a festival takes 2 days of each food for those who eat it, wherever in the city it is, and that
		/// neither plenty of another food nor what it's made from makes up for one that's short
		/// </summary>
		[Fact]
		public void TakesTwoDaysOfEachFood()
		{
			// Each food eaten every 600 seconds of a 1800-second day, 3 a day each - 4 vikings on the PC diet and 2 on the
			// NPC diet
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.Deer };
			ledger.Stored["OnionSoup"] = 30;
			ledger.Delivered["OnionSoup"] = 6;
			ledger.Stored["CookedLoxMeat"] = 20;
			ledger.Carried["CookedLoxMeat"] = 4;
			ledger.Stored[CityFood.CookedDeerMeat] = 24;
			ledger.Stored["Bread"] = 12;
			ledger.Stored["Cloudberry"] = 12;
			Assert.True(CityFestival.HasFood(ledger, 4, 2, 1800f, (string food) => 1000f));
			ledger.Stored[CityFood.CookedDeerMeat] = 23;
			ledger.Stored["Bread"] = 500;
			ledger.Stored["LoxMeat"] = 500;
			Assert.False(CityFestival.HasFood(ledger, 4, 2, 1800f, (string food) => 1000f));
			Assert.True(CityFestival.HasFood(ledger, 0, 2, 1800f, (string food) => 1000f));
		}

		/// <summary>
		/// Checks that nobody does their chores that day but the Watch and the Tavernkeepers
		/// </summary>
		[Fact]
		public void TakesTheDayOff()
		{
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Baker, Activity.Work, 10f, false, true, false));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 10f, false, true, false));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Tavernkeeper, Activity.Work, 18f, false, true, false));
			Assert.Equal(Activity.WakeUp, CityFestival.ActivityAt(Profession.Baker, Activity.WakeUp, 5.5f, false, true, false));
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Farmer, Activity.Work, 10f, false, true, false));
		}

		/// <summary>
		/// Checks that the Farmers and the Adventurers helping them work the fields until noon while the onions and
		/// barley have work left, and have the afternoon off
		/// </summary>
		[Fact]
		public void WorksTheFieldsInTheMorning()
		{
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Farmer, Activity.Work, 6f, false, true, true));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Adventurer, Activity.Work, 11.9f, false, true, true));
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Farmer, Activity.Work, 12f, false, true, true));
			Assert.Equal(Activity.WakeUp, CityFestival.ActivityAt(Profession.Farmer, Activity.WakeUp, 5.5f, false, true, true));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Farmer, Activity.Tavern, 21.5f, false, true, true));
			Assert.True(CityFestival.WorksCrop("Onion"));
			Assert.True(CityFestival.WorksCrop("Barley"));
			Assert.False(CityFestival.WorksCrop("Flax"));
			Assert.False(CityFestival.WorksCrop(null));
		}

		/// <summary>
		/// Checks that the Brewer works in the morning while there's a round of the beehives to make, and has the rest of
		/// the day off
		/// </summary>
		[Fact]
		public void GoesRoundTheHivesInTheMorning()
		{
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Brewer, Activity.Work, 7.5f, false, true, true));
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Brewer, Activity.Work, 9f, false, true, false));
			Assert.Equal(Activity.Free, CityFestival.ActivityAt(Profession.Brewer, Activity.Work, 12f, false, true, true));
		}

		/// <summary>
		/// Checks that each of the 4 Farmers gets an Adventurer, in their order, and the rest have the day off
		/// </summary>
		[Fact]
		public void SendsAnAdventurerToEachFarmer()
		{
			Assert.Equal(0, CityFestival.FarmerHelped(0, 4));
			Assert.Equal(1, CityFestival.FarmerHelped(1, 4));
			Assert.Equal(2, CityFestival.FarmerHelped(2, 4));
			Assert.Equal(3, CityFestival.FarmerHelped(3, 4));
			Assert.Equal(-1, CityFestival.FarmerHelped(4, 4));
			Assert.Equal(-1, CityFestival.FarmerHelped(0, 0));
			Assert.Equal(-1, CityFestival.FarmerHelped(-1, 4));
		}

		/// <summary>
		/// Checks that the city has an Adventurer for every helper its Farmers get
		/// </summary>
		[Fact]
		public void HasAdventurersForEveryFarmer()
		{
			int farmers = 0;
			int adventurers = 0;
			foreach (CityProfessions.Slot slot in CityProfessions.Slots)
			{
				farmers += ((slot.Profession == Profession.Farmer) ? slot.Count : 0);
				adventurers += ((slot.Profession == Profession.Adventurer) ? slot.Count : 0);
			}
			Assert.True(farmers * CityFestival.HelpersPerFarmer <= adventurers);
		}

		/// <summary>
		/// Checks that everyone up at 21:00 is in the plaza until 22:00, the Tavernkeepers and guests too, but the Watch
		/// keeping their posts and anyone asleep by then
		/// </summary>
		[Fact]
		public void GathersInThePlaza()
		{
			Assert.Equal(Activity.Tavern, CityFestival.ActivityAt(Profession.Baker, Activity.Tavern, 20.5f, false, true, false));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Baker, Activity.Tavern, 21f, false, true, false));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Tavernkeeper, Activity.Work, 21.75f, false, true, false));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.None, Activity.Tavern, 21.75f, false, true, false));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Watch, Activity.Sleep, 21.75f, false, true, false));
			Assert.Equal(Activity.Sleep, CityFestival.ActivityAt(Profession.Watch, Activity.Sleep, 21.75f, false, false, false));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 21.25f, false, true, false));
			Assert.Equal(Activity.Sleep, CityFestival.ActivityAt(Profession.Baker, Activity.Sleep, 22f, false, true, false));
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
		/// Checks that a city viking talks about its work for the festival only when its profession has lines for it,
		/// and otherwise about the festival and the city's stores
		/// </summary>
		[Fact]
		public void PicksWhatToSayAboutTheFestival()
		{
			Assert.Same(FestivalSpeech.PrepareWork[Profession.Brewer], FestivalSpeech.AnswersFor(true, false, Profession.Brewer, true));
			Assert.Same(FestivalSpeech.FestivalLow, FestivalSpeech.AnswersFor(false, true, Profession.Brewer, true));
			Assert.Same(FestivalSpeech.FestivalWork[Profession.Hunter], FestivalSpeech.AnswersFor(false, true, Profession.Hunter, true));
			Assert.Same(FestivalSpeech.FestivalStocked, FestivalSpeech.AnswersFor(false, false, Profession.Hunter, false));
			string[] preparing = FestivalSpeech.AnswersFor(true, true, Profession.Watch, true);
			Assert.Contains(FestivalSpeech.PrepareExcited[0], preparing);
			Assert.Contains(FestivalSpeech.PrepareLow[0], preparing);
			Assert.DoesNotContain(FestivalSpeech.PrepareStocked[0], preparing);
			Assert.Same(FestivalSpeech.TraderLow, FestivalSpeech.GuestAnswersFor(true, true));
			Assert.Same(FestivalSpeech.TravelerStocked, FestivalSpeech.GuestAnswersFor(false, false));
			Assert.Same(FestivalSpeech.PrepareTalks, FestivalSpeech.TalksFor(true, true));
			Assert.Same(FestivalSpeech.FestivalLowTalks, FestivalSpeech.TalksFor(false, true));
			Assert.Equal("Hello, Astrid!", FestivalSpeech.Fill("Hello, {player}!", "Astrid"));
		}

		/// <summary>
		/// Checks that the Watch leaving their posts join the tavern at 20:00 and the plaza at 21:00, and go back to their
		/// posts at 22:00
		/// </summary>
		[Fact]
		public void WatchLeavesItsPosts()
		{
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 19.5f, true, true, false));
			Assert.Equal(Activity.Tavern, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 20.5f, true, true, false));
			Assert.Equal(Activity.Celebrate, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 21.5f, true, true, false));
			Assert.Equal(Activity.Work, CityFestival.ActivityAt(Profession.Watch, Activity.Work, 22f, true, true, false));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Walls, 1)));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Streets, 0)));
			Assert.True(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Gate, 2)));
			Assert.False(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Gate, 3)));
			Assert.False(CityFestival.LeavesPost(new CityWatch.Role(CityWatch.Kind.Tower, 0)));
		}
	}
}
