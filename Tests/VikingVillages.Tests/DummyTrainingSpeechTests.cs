using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a viking says as it trains on the village's dummy - when it holds its tongue, and that its lines only
	/// use the tokens filled in and are known as lines only PC vikings say
	/// </summary>
	public class DummyTrainingSpeechTests
	{
		/// <summary>
		/// Checks that a viking holds its tongue while a skill it trains is about to reach a new level, and for a while
		/// after any of its skills did, and talks otherwise
		/// </summary>
		[Theory]
		[InlineData(0.2f, 1000f, false)]
		[InlineData(0.89f, 1000f, false)]
		[InlineData(0.9f, 1000f, true)]
		[InlineData(0.99f, 1000f, true)]
		[InlineData(0.2f, 5f, true)]
		[InlineData(0.2f, 29f, true)]
		[InlineData(0.2f, 31f, false)]
		public void HoldsTongueNearALevel(float progress, float sinceLevelUp, bool expected)
		{
			Assert.Equal(expected, DummyTrainingSpeech.HoldsTongue(progress, sinceLevelUp));
		}

		/// <summary>
		/// Checks that the lines it says to itself fill in nothing, and its answers to a player only the player's name and
		/// the skill
		/// </summary>
		[Fact]
		public void LinesOnlyUseTokensThatAreFilledIn()
		{
			foreach (string[] lines in new[] { DummyTrainingSpeech.SparLines, DummyTrainingSpeech.ShootLines, DummyTrainingSpeech.CraftLines })
			{
				foreach (string line in lines)
				{
					Assert.DoesNotMatch("\\{[0-9a-z]+\\}", line);
				}
			}
			foreach (string line in DummyTrainingSpeech.AnswerLines)
			{
				foreach (Match token in Regex.Matches(line, "\\{[0-9a-z]+\\}"))
				{
					Assert.Contains(token.Value, new[] { "{0}", "{1}" });
				}
				Assert.Contains("{0}", line);
			}
		}

		/// <summary>
		/// Checks that an archer gets enough wooden arrows for a whole session - one every 2.5 seconds for 3 minutes
		/// </summary>
		[Fact]
		public void ArchersGetArrowsForAWholeSession()
		{
			Assert.Equal(72, VillageLife.TrainArrows);
		}

		/// <summary>
		/// Checks that every line of a viking training is one only PC vikings say, since NPC vikings never train
		/// </summary>
		[Fact]
		public void EveryLineIsPCOnly()
		{
			foreach (string[] lines in new[] { DummyTrainingSpeech.SparLines, DummyTrainingSpeech.ShootLines, DummyTrainingSpeech.CraftLines, DummyTrainingSpeech.AnswerLines })
			{
				foreach (string line in lines)
				{
					Assert.True(NPCSpeech.PCOnly(line), line + " isn't known as a line only PC vikings say");
				}
			}
			Assert.False(DummyTrainingSpeech.Has("Hail."));
		}
	}
}
