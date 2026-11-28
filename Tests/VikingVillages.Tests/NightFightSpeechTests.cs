namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a viking says about a fight it had in the night - what it calls what it fought, the watch's words as
	/// it wakes its relief, and the talks the next day
	/// </summary>
	public class NightFightSpeechTests
	{
		/// <summary>
		/// Checks that a creature is called "a" or "an" one, in lower case, and a player or viking by its name
		/// </summary>
		[Fact]
		public void EnemyIsCalledByWhatItIs()
		{
			Assert.Equal("a greydwarf", NightFightSpeech.EnemyPhrase("Greydwarf", false));
			Assert.Equal("an abomination", NightFightSpeech.EnemyPhrase("Abomination", false));
			Assert.Equal("Zombie Ragnar", NightFightSpeech.EnemyPhrase("Zombie Ragnar", true));
			Assert.Equal("", NightFightSpeech.EnemyPhrase("", false));
		}

		/// <summary>
		/// Checks that every line about a fight in the night names what was fought, and leaves no token once it's filled in
		/// for a talk
		/// </summary>
		[Fact]
		public void EveryLineNamesTheEnemy()
		{
			foreach (string line in NightFightSpeech.WakeLines)
			{
				Assert.Contains(NightFightSpeech.EnemyToken, line);
				string said = VikingSpeech.Address(NightFightSpeech.Fill(line, "a troll"), "Astrid", "", "", "", "");
				Assert.DoesNotContain("{", said);
				Assert.Contains("a troll", said);
			}
			foreach (string[][] talks in new[] { NightFightSpeech.WokenTalks, NightFightSpeech.WatchTalks })
			{
				foreach (string[] talk in talks)
				{
					Assert.True(talk.Length >= 2);
					Assert.Contains(talk, (string line) => line.Contains(NightFightSpeech.EnemyToken));
					foreach (string line in talk)
					{
						Assert.DoesNotContain("{", VikingSpeech.Address(NightFightSpeech.Fill(line, "a troll"), "Astrid", "", "", "", ""));
					}
				}
			}
		}

		/// <summary>
		/// Checks that the talk about the fight is only had now and then, only after a fight, and is about being woken or
		/// about the watch as it was
		/// </summary>
		[Fact]
		public void TalkIsAboutTheFightNowAndThen()
		{
			Assert.Null(NightFightSpeech.Talk("", true, 0f, 0f));
			Assert.Null(NightFightSpeech.Talk("a troll", true, NightFightSpeech.TalkChance, 0f));
			string[] woken = NightFightSpeech.Talk("a troll", true, 0f, 0f);
			Assert.Equal(NightFightSpeech.WokenTalks[0].Length, woken.Length);
			Assert.Contains(woken, (string line) => line.Contains("a troll"));
			string[] watch = NightFightSpeech.Talk("a troll", false, 0f, 0.999f);
			Assert.Equal(NightFightSpeech.WatchTalks[NightFightSpeech.WatchTalks.Length - 1].Length, watch.Length);
		}
	}
}
