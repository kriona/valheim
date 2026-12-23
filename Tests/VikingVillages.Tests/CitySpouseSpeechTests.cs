using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's vikings say of their spouse, living or dead (see CitySpouseSpeech) - that every line and talk
	/// names the spouse, suits a woman or a man, and reads cleanly filled in, and that the two never share a line
	/// </summary>
	public class CitySpouseSpeechTests
	{
		/// <summary>
		/// Any word for a woman or a man
		/// </summary>
		private static readonly Regex Pronoun = new Regex("\\b(?:he|she|him|her|his|hers|himself|herself|wife|husband)\\b", RegexOptions.IgnoreCase);

		/// <summary>
		/// Checks that every line said to a player names the player and the spouse, and leaves nothing to fill in
		/// </summary>
		[Fact]
		public void ChatNamesThePlayerAndTheSpouse()
		{
			foreach (string line in CitySpouseSpeech.MarriedChat.Concat(CitySpouseSpeech.Chat))
			{
				Assert.False(Pronoun.IsMatch(line), "\"" + line + "\"");
				string said = CitySpouseSpeech.Fill(line, "Alice", "Jane");
				Assert.Contains("Alice", said);
				Assert.Contains("Jane", said);
				Assert.DoesNotContain("{", said);
			}
		}

		/// <summary>
		/// Checks that every talk has both vikings speak, names the spouse as it starts, and reads cleanly filled in, with a
		/// name to speak to and without one
		/// </summary>
		/// <param name="listener">The name of the one spoken to, or ""</param>
		[Theory]
		[InlineData("Jane")]
		[InlineData("")]
		public void TalksReadCleanly(string listener)
		{
			foreach (string[] talk in CitySpouseSpeech.MarriedTalks)
			{
				Assert.True(talk.Length >= 2);
				Assert.Contains(CitySpouseSpeech.SpouseToken, talk[0]);
				foreach (string line in CitySpouseSpeech.Fill(talk, "Alice"))
				{
					Assert.False(Pronoun.IsMatch(line), "\"" + line + "\"");
					string said = VikingSpeech.Address(line, listener, "", "", "", "");
					Assert.False(said.Contains("{") || said.Contains("  ") || said.StartsWith(" ") || said.Contains(" .") || said.Contains(" ,") || said.Contains(" ?") || said.Contains(",."), "\"" + line + "\" reads \"" + said + "\"");
				}
			}
		}

		/// <summary>
		/// Checks that no line of a spouse who died is said of a living one
		/// </summary>
		[Fact]
		public void LivingAndDeadShareNoLine()
		{
			Assert.Empty(CitySpouseSpeech.MarriedChat.Intersect(CitySpouseSpeech.Chat));
		}
	}
}
