using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's vikings say of their work (see CityWorkSpeech) - that every profession has its lines, that they
	/// use only the tokens filled in for them and read cleanly, and that no profession NPC vikings have is given a line
	/// only PC vikings say
	/// </summary>
	public class CityWorkSpeechTests
	{
		/// <summary>
		/// Any token in a line, and any word for a woman or a man
		/// </summary>
		private static readonly Regex Token = new Regex("\\{[^}]*\\}");
		private static readonly Regex Pronoun = new Regex("\\b(?:he|she|him|her|his|hers|himself|herself)\\b", RegexOptions.IgnoreCase);

		/// <summary>
		/// Lists the professions with work to talk about - all but the Jarl's
		/// </summary>
		/// <returns>The professions</returns>
		private static List<Profession> Working()
		{
			return(Enum.GetValues(typeof(Profession)).Cast<Profession>().Where((Profession profession) => profession != Profession.None && profession != Profession.Jarl).ToList());
		}

		/// <summary>
		/// Lists every talk about work
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> AllTalks()
		{
			return(CityWorkSpeech.Talks.Values.SelectMany((string[][] talks) => talks).ToList());
		}

		/// <summary>
		/// Checks that every profession but the Jarl's has 4 to 6 lines and talks, one it starts with another viking among
		/// them, and the Jarl none
		/// </summary>
		[Fact]
		public void EveryProfessionTalksOfItsWork()
		{
			foreach (Profession profession in Working())
			{
				string[][] talks = CityWorkSpeech.TalksOf(profession);
				Assert.True(talks != null && talks.Length > 0, profession + " has no talk");
				int count = talks.Length + (CityWorkSpeech.ChatOf(profession)?.Length ?? 0);
				Assert.True(count >= 4 && count <= 6, profession + " has " + count);
			}
			Assert.Null(CityWorkSpeech.ChatOf(Profession.Jarl));
			Assert.Null(CityWorkSpeech.TalksOf(Profession.Jarl));
			Assert.Null(CityWorkSpeech.ChatOf(Profession.None));
			Assert.Null(CityWorkSpeech.TalksOf(Profession.None));
		}

		/// <summary>
		/// Checks that every line said to a player names the player, and uses no other token nor a word for a woman or a man
		/// </summary>
		[Fact]
		public void ChatNamesThePlayer()
		{
			foreach (string line in CityWorkSpeech.Chat.Values.SelectMany((string[] lines) => lines))
			{
				Assert.Contains("{0}", line);
				Assert.All(Token.Matches(line), (Match token) => Assert.Equal("{0}", token.Value));
				Assert.False(Pronoun.IsMatch(line), "\"" + line + "\"");
			}
		}

		/// <summary>
		/// Checks that every talk has both vikings speak and reads cleanly filled in, with a name to speak to and without
		/// one
		/// </summary>
		/// <param name="listener">The name of the one spoken to, or ""</param>
		[Theory]
		[InlineData("Jane")]
		[InlineData("")]
		public void TalksReadCleanly(string listener)
		{
			foreach (string[] talk in AllTalks())
			{
				Assert.True(talk.Length >= 2);
				foreach (string line in talk)
				{
					Assert.All(Token.Matches(line), (Match token) => Assert.Equal("{name}", token.Value));
					Assert.False(Pronoun.IsMatch(line), "\"" + line + "\"");
					string said = VikingSpeech.Address(line, listener, "", "", "", "");
					Assert.False(said.Contains("{") || said.Contains("  ") || said.StartsWith(" ") || said.Contains(" .") || said.Contains(" ,") || said.Contains(" ?") || said.Contains(",."), "\"" + line + "\" reads \"" + said + "\"");
				}
			}
		}

		/// <summary>
		/// Checks that no two talks, nor two lines, start the same, since they're remembered by it (see LineMemory)
		/// </summary>
		[Fact]
		public void LinesDiffer()
		{
			List<string> firsts = AllTalks().ConvertAll((string[] talk) => talk[0]).Concat(CityWorkSpeech.Chat.Values.SelectMany((string[] lines) => lines)).ToList();
			Assert.Equal(firsts.Count, firsts.Distinct().Count());
		}

		/// <summary>
		/// Checks that a profession NPC vikings have is given no line only PC vikings say, and that no talk is one, since
		/// an NPC viking may be the one answering
		/// </summary>
		[Fact]
		public void NPCVikingsNeverTalkOfFighting()
		{
			foreach (CityProfessions.Slot slot in CityProfessions.Slots.Where((CityProfessions.Slot slot) => slot.NPC))
			{
				Assert.All(CityWorkSpeech.ChatOf(slot.Profession) ?? new string[0], (string line) => Assert.False(NPCSpeech.PCOnly(line), line));
			}
			Assert.All(AllTalks(), (string[] talk) => Assert.False(NPCSpeech.PCOnly(talk[0]), talk[0]));
			Assert.True(NPCSpeech.PCOnly(CityWorkSpeech.ChatOf(Profession.Hunter)[0]));
		}
	}
}
