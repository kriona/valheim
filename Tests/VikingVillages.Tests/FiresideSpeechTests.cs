using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines said around a village's fire in the evening
	/// </summary>
	public class FiresideSpeechTests
	{
		/// <summary>
		/// Checks that the lines to the ring fill in only the village, the talks take turns and fill in only the one spoken
		/// to and the village, and every line reads with nothing left to fill in
		/// </summary>
		[Fact]
		public void LinesFillInWhatTheyNeed()
		{
			Assert.NotEmpty(FiresideSpeech.RingLines);
			foreach (string line in FiresideSpeech.RingLines)
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
				{
					Assert.Equal("{village}", token.Value);
				}
				Assert.DoesNotContain("{", VikingSpeech.Address(line, "", "", "", "", "Eikvik"));
			}
			Assert.NotEmpty(FiresideSpeech.Talks);
			foreach (string[] talk in FiresideSpeech.Talks)
			{
				Assert.True(talk.Length >= 2);
				foreach (string line in talk)
				{
					Assert.DoesNotContain("{", VikingSpeech.Address(line, "Astrid", "", "", "", "Eikvik"));
					Assert.DoesNotContain("{", VikingSpeech.Address(line, "", "", "", "", ""));
				}
			}
		}

		/// <summary>
		/// Checks that the goodnights fill in only the village, and some name none, for a village with no name
		/// </summary>
		[Fact]
		public void GoodnightsFillInOnlyTheVillage()
		{
			Assert.NotEmpty(FiresideSpeech.GoodnightLines);
			foreach (string line in FiresideSpeech.GoodnightLines)
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
				{
					Assert.Equal("{village}", token.Value);
				}
				Assert.DoesNotContain("{", VikingSpeech.Address(line, "", "", "", "", "Eikvik"));
			}
			Assert.Contains(FiresideSpeech.GoodnightLines, (string line) => !line.Contains("{village}"));
		}

		/// <summary>
		/// Checks that no more than GoodnightMost goodnights show at once, and another can be said once one stops showing
		/// </summary>
		[Fact]
		public void GoodnightsShowTwoAtOnce()
		{
			List<float> showing = new List<float>();
			Assert.True(FiresideSpeech.HasGoodnightRoom(showing, 0f));
			showing.Add(6f);
			Assert.True(FiresideSpeech.HasGoodnightRoom(showing, 1f));
			showing.Add(8f);
			Assert.False(FiresideSpeech.HasGoodnightRoom(showing, 2f));
			Assert.True(FiresideSpeech.HasGoodnightRoom(showing, 6f));
			Assert.Equal(new List<float> { 8f }, showing);
		}
	}
}
