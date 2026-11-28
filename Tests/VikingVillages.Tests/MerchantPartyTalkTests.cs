using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the talks a merchant and their guard have with each other
	/// </summary>
	public class MerchantPartyTalkTests
	{
		/// <summary>
		/// Checks that every talk the two have with each other takes turns, fills in only the one spoken to and the
		/// village, and never asks about the road they came along together
		/// </summary>
		[Fact]
		public void PartyTalksAreBetweenTheTwo()
		{
			foreach (string[][] talks in new[] { MerchantSpeech.MerchantPartyTalks, MerchantSpeech.GuardPartyTalks })
			{
				Assert.NotEmpty(talks);
				foreach (string[] talk in talks)
				{
					Assert.True(talk.Length >= 2);
					foreach (string line in talk)
					{
						foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
						{
							Assert.Contains(token.Value, new[] { "{name}", "{village}" });
						}
						Assert.DoesNotContain("trouble on the road", line);
					}
				}
			}
		}
	}
}
