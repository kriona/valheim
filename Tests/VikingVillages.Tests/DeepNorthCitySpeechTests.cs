using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the vikings of a Deep North city say of their work and of living there (see DeepNorthCitySpeech) - that
	/// nothing they say is about what the city doesn't have, that every profession still has something to say, and that the
	/// lines read cleanly
	/// </summary>
	public class DeepNorthCitySpeechTests
	{
		private static readonly Regex Token = new Regex("\\{[^}]*\\}");

		/// <summary>
		/// Lists every line said to a player that only a Deep North city's vikings say
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> OwnChat()
		{
			return(DeepNorthCitySpeech.WorkChat.Values.SelectMany((string[] lines) => lines).Concat(DeepNorthCitySpeech.LifeChat).ToList());
		}

		/// <summary>
		/// Lists every talk that only a Deep North city's vikings have
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> OwnTalks()
		{
			return(DeepNorthCitySpeech.WorkTalks.Values.SelectMany((string[][] talks) => talks).Concat(DeepNorthCitySpeech.LifeTalks).ToList());
		}

		/// <summary>
		/// Checks that every profession of the city has at least 3 lines for a player, but for the Merchant, whose shop
		/// opens instead, and a talk to start
		/// </summary>
		[Fact]
		public void EveryProfessionTalksOfItsWork()
		{
			foreach (Profession profession in CityKind.DeepNorth.Slots.Select((CityProfessions.Slot slot) => slot.Profession).Distinct())
			{
				Assert.NotEmpty(DeepNorthCitySpeech.TalksOf(profession));
				if (profession == Profession.Merchant)
				{
					Assert.Null(DeepNorthCitySpeech.ChatOf(profession));
				}
				else
				{
					Assert.True(DeepNorthCitySpeech.ChatOf(profession).Length >= 3, profession + " has " + DeepNorthCitySpeech.ChatOf(profession).Length);
				}
			}
			Assert.Null(DeepNorthCitySpeech.ChatOf(Profession.Jarl));
			Assert.Null(DeepNorthCitySpeech.TalksOf(Profession.None));
		}

		/// <summary>
		/// Checks that no profession's lines are about the Plains' food and creatures, and that the rest are kept
		/// </summary>
		[Fact]
		public void LeavesOutWhatTheCityHasnt()
		{
			foreach (Profession profession in CityKind.DeepNorth.Slots.Select((CityProfessions.Slot slot) => slot.Profession).Distinct())
			{
				IEnumerable<string> lines = (DeepNorthCitySpeech.ChatOf(profession) ?? new string[0]).Concat(DeepNorthCitySpeech.TalksOf(profession).SelectMany((string[] talk) => talk));
				foreach (string word in new[] { "lox", "barley", "onion", "bread", "crypts", "Farmers" })
				{
					Assert.DoesNotContain(lines, (string line) => line.ToLowerInvariant().Contains(word.ToLowerInvariant()));
				}
			}
			Assert.Equal(CityWorkSpeech.ChatOf(Profession.Tavernkeeper), DeepNorthCitySpeech.ChatOf(Profession.Tavernkeeper));
			Assert.Contains("Everyone visits the Smithy when it's cold, {0}. Nobody visits when there's ore to haul.", DeepNorthCitySpeech.ChatOf(Profession.Smith));
		}

		/// <summary>
		/// Checks that each line to a player names them and that each talk reads cleanly with a name and without one
		/// </summary>
		/// <param name="listener">The name of the one spoken to, or ""</param>
		[Theory]
		[InlineData("Jane")]
		[InlineData("")]
		public void LinesReadCleanly(string listener)
		{
			foreach (string line in OwnChat())
			{
				Assert.Contains("{0}", line);
				Assert.All(Token.Matches(line), (Match token) => Assert.Equal("{0}", token.Value));
			}
			foreach (string line in OwnTalks().SelectMany((string[] talk) => talk))
			{
				Assert.All(Token.Matches(line), (Match token) => Assert.Equal("{name}", token.Value));
				string said = VikingSpeech.Address(line, listener, "", "", "", "");
				Assert.False(said.Contains("{") || said.Contains("  ") || said.StartsWith(" ") || said.Contains(" .") || said.Contains(" ,") || said.Contains(" ?") || said.Contains(",."), "\"" + line + "\" reads \"" + said + "\"");
			}
		}

		/// <summary>
		/// Checks that no two lines or talks start the same, those of every city's work among them, since they're
		/// remembered by it (see LineMemory)
		/// </summary>
		[Fact]
		public void LinesDiffer()
		{
			List<string> firsts = OwnChat().Concat(OwnTalks().ConvertAll((string[] talk) => talk[0])).ToList();
			firsts.AddRange(CityWorkSpeech.Chat.Values.SelectMany((string[] lines) => lines));
			firsts.AddRange(CityWorkSpeech.Talks.Values.SelectMany((string[][] talks) => talks).Select((string[] talk) => talk[0]).Where((string first) => first != "My back aches, {name}."));
			Assert.Equal(firsts.Count, firsts.Distinct().Count());
		}

		/// <summary>
		/// Checks that NPC vikings are given no line only PC vikings say, and that the Watch's, Hunters' and Adventurers'
		/// own lines are all such lines
		/// </summary>
		[Fact]
		public void NPCVikingsNeverTalkOfFighting()
		{
			foreach (CityProfessions.Slot slot in CityKind.DeepNorth.Slots.Where((CityProfessions.Slot slot) => slot.NPC))
			{
				Assert.All(DeepNorthCitySpeech.ChatOf(slot.Profession) ?? new string[0], (string line) => Assert.False(NPCSpeech.PCOnly(line), line));
			}
			Assert.All(DeepNorthCitySpeech.LifeChat, (string line) => Assert.False(NPCSpeech.PCOnly(line), line));
			Assert.All(OwnTalks(), (string[] talk) => Assert.False(NPCSpeech.PCOnly(talk[0]), talk[0]));
			foreach (Profession profession in new[] { Profession.Watch, Profession.Hunter, Profession.Adventurer })
			{
				Assert.All(DeepNorthCitySpeech.WorkChat[profession], (string line) => Assert.True(NPCSpeech.PCOnly(line), line));
			}
		}
	}
}
