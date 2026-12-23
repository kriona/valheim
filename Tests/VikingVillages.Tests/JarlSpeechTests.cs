using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's vikings, the Jarl's spouse among them, say of their Jarl - that every talk and line names the
	/// Jarl, uses only the tokens filled in for it, suits a woman or a man, and reads cleanly filled in - and what the
	/// Jarl says, naming only the one spoken to
	/// </summary>
	public class JarlSpeechTests
	{
		/// <summary>
		/// Any token in a line, and any word for a woman or a man
		/// </summary>
		private static readonly Regex Token = new Regex("\\{[^}]*\\}");
		private static readonly Regex Pronoun = new Regex("\\b(?:he|she|him|her|his|hers|himself|herself)\\b", RegexOptions.IgnoreCase);

		/// <summary>
		/// Lists the talks about the Jarl
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> AllTalks()
		{
			return(JarlSpeech.PraiseTalks.Concat(JarlSpeech.AwayTalks).Concat(JarlSpeech.SpouseTalks).ToList());
		}

		/// <summary>
		/// Lists the talks the Jarl has about being Jarl, whoever starts them
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> OwnTalks()
		{
			return(JarlSpeech.OwnTalks.Concat(JarlSpeech.ToJarlTalks).ToList());
		}

		/// <summary>
		/// Lists the lines about the Jarl said to a player
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> AllChat()
		{
			return(JarlSpeech.PraiseChat.Concat(JarlSpeech.AwayChat).Concat(JarlSpeech.SpouseChat).ToList());
		}

		/// <summary>
		/// Checks that a line uses only some tokens and no word for a woman or a man
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="allowed">The tokens it can use</param>
		private static void AssertFits(string line, params string[] allowed)
		{
			foreach (Match token in Token.Matches(line))
			{
				Assert.True(allowed.Contains(token.Value), "\"" + line + "\" has " + token.Value);
			}
			Assert.False(Pronoun.IsMatch(line), "\"" + line + "\"");
		}

		/// <summary>
		/// Checks that every talk has both vikings speak, names the Jarl, and uses only the tokens filled in for it
		/// </summary>
		[Fact]
		public void TalksNameTheJarl()
		{
			foreach (string[] talk in AllTalks())
			{
				Assert.True(talk.Length >= 2);
				Assert.Contains(talk, (string line) => line.Contains(JarlSpeech.JarlToken));
				foreach (string line in talk)
				{
					AssertFits(line, "{name}", JarlSpeech.JarlToken);
				}
			}
		}

		/// <summary>
		/// Checks that every line said to a player names the player and the Jarl, and reads cleanly filled in
		/// </summary>
		[Fact]
		public void ChatNamesThePlayerAndTheJarl()
		{
			foreach (string line in AllChat())
			{
				Assert.Contains("{0}", line);
				Assert.Contains(JarlSpeech.JarlToken, line);
				AssertFits(line, "{0}", JarlSpeech.JarlToken);
				string said = JarlSpeech.Fill(line, "Alice", "Jane");
				Assert.Contains("Alice", said);
				Assert.Contains("Jane", said);
				Assert.DoesNotContain("{", said);
			}
		}

		/// <summary>
		/// Checks that what the Jarl says to a player names the player, and that both speak in the Jarl's talks, which name
		/// only the one spoken to
		/// </summary>
		[Fact]
		public void TheJarlNamesTheOneSpokenTo()
		{
			foreach (string line in JarlSpeech.OwnChat)
			{
				Assert.Contains("{0}", line);
				AssertFits(line, "{0}");
			}
			foreach (string[] talk in OwnTalks())
			{
				Assert.True(talk.Length >= 2);
				Assert.All(talk, (string line) => AssertFits(line, "{name}"));
			}
		}

		/// <summary>
		/// Checks that every talk reads cleanly filled in, with a name to speak to and without one
		/// </summary>
		/// <param name="listener">The name of the one spoken to, or ""</param>
		[Theory]
		[InlineData("Jane")]
		[InlineData("")]
		public void TalksReadCleanly(string listener)
		{
			foreach (string line in AllTalks().Concat(OwnTalks()).SelectMany((string[] talk) => JarlSpeech.Fill(talk, "Alice")))
			{
				string said = VikingSpeech.Address(line, listener, "", "", "", "");
				Assert.False(said.Contains("{") || said.Contains("  ") || said.StartsWith(" "), "\"" + line + "\" reads \"" + said + "\"");
				Assert.False(said.Contains(" .") || said.Contains(" ,") || said.Contains(" ?") || said.Contains(",."), "\"" + line + "\" reads \"" + said + "\"");
				Assert.False(char.IsLower(said[0]), "\"" + line + "\" reads \"" + said + "\"");
			}
		}

		/// <summary>
		/// Checks that no two talks start with the same line, since a talk is remembered by it (see LineMemory)
		/// </summary>
		[Fact]
		public void TalksStartWithDifferentLines()
		{
			List<string> firsts = AllTalks().Concat(OwnTalks()).Select((string[] talk) => talk[0]).ToList();
			Assert.Equal(firsts.Count, firsts.Distinct().Count());
		}
	}
}
