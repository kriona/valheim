using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the vikings of an Ashlands city say of their work and of living there (see AshlandsCitySpeech) - that
	/// nothing they say is about what the city doesn't have, that every profession still has something to say, and that the
	/// lines read cleanly
	/// </summary>
	public class AshlandsCitySpeechTests
	{
		private static readonly Regex Token = new Regex("\\{[^}]*\\}");

		/// <summary>
		/// Lists every line said to a player that only an Ashlands city's vikings say
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> OwnChat()
		{
			return(AshlandsCitySpeech.WorkChat.Values.SelectMany((string[] lines) => lines).Concat(AshlandsCitySpeech.LifeChat).ToList());
		}

		/// <summary>
		/// Lists every talk that only an Ashlands city's vikings have
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> OwnTalks()
		{
			return(AshlandsCitySpeech.WorkTalks.Values.SelectMany((string[][] talks) => talks).Concat(AshlandsCitySpeech.LifeTalks).ToList());
		}

		/// <summary>
		/// Checks that every profession of the city has at least 3 lines for a player, but for the Merchant, whose shop
		/// opens instead, and a talk to start
		/// </summary>
		[Fact]
		public void EveryProfessionTalksOfItsWork()
		{
			foreach (Profession profession in CityKind.Ashlands.Slots.Select((CityProfessions.Slot slot) => slot.Profession).Distinct())
			{
				Assert.NotEmpty(AshlandsCitySpeech.TalksOf(profession));
				if (profession == Profession.Merchant)
				{
					Assert.Null(AshlandsCitySpeech.ChatOf(profession));
				}
				else
				{
					Assert.True(AshlandsCitySpeech.ChatOf(profession).Length >= 3, profession + " has " + AshlandsCitySpeech.ChatOf(profession).Length);
				}
			}
			Assert.Null(AshlandsCitySpeech.ChatOf(Profession.Jarl));
			Assert.Null(AshlandsCitySpeech.TalksOf(Profession.None));
		}

		/// <summary>
		/// Checks that the lines about the Plains' food and the cold are left out, and the rest kept
		/// </summary>
		[Fact]
		public void LeavesOutWhatTheCityHasnt()
		{
			Assert.DoesNotContain(AshlandsCitySpeech.ChatOf(Profession.Hunter), (string line) => line.Contains("lox"));
			Assert.DoesNotContain(AshlandsCitySpeech.ChatOf(Profession.Farmer), (string line) => line.Contains("barley"));
			Assert.DoesNotContain(AshlandsCitySpeech.TalksOf(Profession.Farmer), (string[] talk) => talk[1].Contains("barley"));
			Assert.DoesNotContain(AshlandsCitySpeech.ChatOf(Profession.Smith), (string line) => line.Contains("cold"));
			Assert.Contains("If something in this city's broken, {0}, I've either fixed it or I'm on my way.", AshlandsCitySpeech.ChatOf(Profession.MaintenanceWorker));
			Assert.Equal(CityWorkSpeech.ChatOf(Profession.Tavernkeeper), AshlandsCitySpeech.ChatOf(Profession.Tavernkeeper));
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
			foreach (CityProfessions.Slot slot in CityKind.Ashlands.Slots.Where((CityProfessions.Slot slot) => slot.NPC))
			{
				Assert.All(AshlandsCitySpeech.ChatOf(slot.Profession) ?? new string[0], (string line) => Assert.False(NPCSpeech.PCOnly(line), line));
			}
			Assert.All(AshlandsCitySpeech.LifeChat, (string line) => Assert.False(NPCSpeech.PCOnly(line), line));
			Assert.All(OwnTalks(), (string[] talk) => Assert.False(NPCSpeech.PCOnly(talk[0]), talk[0]));
			foreach (Profession profession in new[] { Profession.Watch, Profession.Hunter, Profession.Adventurer })
			{
				Assert.All(AshlandsCitySpeech.WorkChat[profession], (string line) => Assert.True(NPCSpeech.PCOnly(line), line));
			}
		}
	}
}
