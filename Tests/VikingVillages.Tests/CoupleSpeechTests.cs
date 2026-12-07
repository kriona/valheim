using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the couple's chats a city's married and engaged couples have (see CoupleSpeech)
	/// </summary>
	public class CoupleSpeechTests
	{
		/// <summary>
		/// Checks that a couple's chat is picked from the occasion's talks, married or engaged
		/// </summary>
		[Fact]
		public void PicksTheOccasionsTalks()
		{
			Assert.Same(CoupleSpeech.MarriedMorning, CoupleSpeech.Talks(false, CoupleSpeech.Occasion.Morning));
			Assert.Same(CoupleSpeech.EngagedEvening, CoupleSpeech.Talks(true, CoupleSpeech.Occasion.Evening));
			Assert.Same(CoupleSpeech.MarriedBedtime, CoupleSpeech.Talks(false, CoupleSpeech.Occasion.Bedtime));
			Assert.Same(CoupleSpeech.EngagedDay, CoupleSpeech.Talks(true, CoupleSpeech.Occasion.Day));
			Assert.Equal(CoupleSpeech.Occasion.Morning, CoupleSpeech.OccasionOf(CitySchedule.Activity.WakeUp));
			Assert.Equal(CoupleSpeech.Occasion.Evening, CoupleSpeech.OccasionOf(CitySchedule.Activity.Tavern));
			Assert.Equal(CoupleSpeech.Occasion.Day, CoupleSpeech.OccasionOf(CitySchedule.Activity.Free));
			Assert.Equal(CoupleSpeech.Occasion.Day, CoupleSpeech.OccasionOf(null));
		}

		/// <summary>
		/// Checks that each occasion's chat is had once a day, the day after starting afresh
		/// </summary>
		[Fact]
		public void ChatsOnceADayEachOccasion()
		{
			long hadDay = -1;
			int had = CoupleSpeech.Mark(0, ref hadDay, 12, CoupleSpeech.Occasion.Morning);
			Assert.True(CoupleSpeech.Had(had, hadDay, 12, CoupleSpeech.Occasion.Morning));
			Assert.False(CoupleSpeech.Had(had, hadDay, 12, CoupleSpeech.Occasion.Evening));
			had = CoupleSpeech.Mark(had, ref hadDay, 12, CoupleSpeech.Occasion.Evening);
			Assert.True(CoupleSpeech.Had(had, hadDay, 12, CoupleSpeech.Occasion.Morning));
			Assert.True(CoupleSpeech.Had(had, hadDay, 12, CoupleSpeech.Occasion.Evening));
			Assert.False(CoupleSpeech.Had(had, hadDay, 13, CoupleSpeech.Occasion.Morning));
			had = CoupleSpeech.Mark(had, ref hadDay, 13, CoupleSpeech.Occasion.Bedtime);
			Assert.Equal(13, hadDay);
			Assert.False(CoupleSpeech.Had(had, hadDay, 13, CoupleSpeech.Occasion.Morning));
			Assert.True(CoupleSpeech.Had(had, hadDay, 13, CoupleSpeech.Occasion.Bedtime));
		}

		/// <summary>
		/// Checks that every couple's chat has a line for each of them, and opens by naming the one spoken to
		/// </summary>
		[Fact]
		public void EveryChatHasBothSpeak()
		{
			foreach (bool engaged in new[] { false, true })
			{
				foreach (CoupleSpeech.Occasion occasion in new[] { CoupleSpeech.Occasion.Day, CoupleSpeech.Occasion.Morning, CoupleSpeech.Occasion.Evening, CoupleSpeech.Occasion.Bedtime })
				{
					Assert.NotEmpty(CoupleSpeech.Talks(engaged, occasion));
					foreach (string[] talk in CoupleSpeech.Talks(engaged, occasion))
					{
						Assert.True(talk.Length >= 2);
						Assert.Contains("{name}", talk[0]);
					}
				}
			}
		}
	}
}
