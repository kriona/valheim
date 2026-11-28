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
	}
}
