using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the village joker's puns and who can be the joker
	/// </summary>
	public class VillageJokerTests
	{
		/// <summary>
		/// Checks that an Elsa or an Anna is never the joker, whatever the case of their name, and anyone else can be
		/// </summary>
		[Theory]
		[InlineData("Elsa", false)]
		[InlineData("anna", false)]
		[InlineData("Kristoff", true)]
		[InlineData("Olaf", true)]
		[InlineData("Rolf", true)]
		[InlineData("", true)]
		public void ElsaAndAnnaNeverJoke(string firstName, bool can)
		{
			Assert.Equal(can, VillageJoker.CanJoke(firstName));
		}

		/// <summary>
		/// Checks that every pun takes four turns, fills in only the one spoken to, and keeps to the game's words
		/// </summary>
		[Fact]
		public void PunsReadWithNothingLeftToFillIn()
		{
			Assert.NotEmpty(VillageJoker.Talks);
			HashSet<string> firsts = new HashSet<string>();
			foreach (string[] talk in VillageJoker.Talks)
			{
				Assert.Equal(4, talk.Length);
				Assert.True(firsts.Add(talk[0]), talk[0]);
				foreach (string line in talk)
				{
					foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
					{
						Assert.Equal("{name}", token.Value);
					}
					Assert.DoesNotContain("{", VikingSpeech.Address(line, "Astrid", "", "", "", ""));
					Assert.DoesNotContain("{", VikingSpeech.Address(line, "", "", "", "", ""));
					Assert.DoesNotContain("Odin", line);
					Assert.DoesNotMatch("(?i)\\b(row|rowed|rowing|oars?)\\b", line);
					Assert.DoesNotMatch("[–—…]", line);
				}
			}
		}
	}
}
