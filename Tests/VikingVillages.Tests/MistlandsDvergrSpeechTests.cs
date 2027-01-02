using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the Dvergr say in a harbor - its own Dvergr and an envoy's
	/// </summary>
	public class MistlandsDvergrSpeechTests
	{
		/// <summary>
		/// The harbor's lines, beside the usual list each joins
		/// </summary>
		private static readonly (string[] Usual, string[] Added)[] LineLists =
		{
			(VillageDvergrSpeech.Moments[DvergrMoment.ChatDay].Mist, MistlandsDvergrSpeech.DayChat),
			(VillageDvergrSpeech.Moments[DvergrMoment.ChatNight].Mist, MistlandsDvergrSpeech.NightChat),
			(AshlandsDvergrSpeech.EnvoyAnswers, MistlandsDvergrSpeech.EnvoyAnswers),
			(AshlandsDvergrSpeech.EnvoyIdleTalk, MistlandsDvergrSpeech.EnvoyIdleTalk),
			(AshlandsDvergrSpeech.AmbassadorAnswers, MistlandsDvergrSpeech.AmbassadorAnswers),
			(AshlandsDvergrSpeech.AmbassadorIdleTalk, MistlandsDvergrSpeech.AmbassadorIdleTalk)
		};

		/// <summary>
		/// The harbor's talks, beside the usual ones each joins
		/// </summary>
		private static readonly (string[][] Usual, string[][] Added)[] TalkLists =
		{
			(VillageDvergrSpeech.Among.Mist, MistlandsDvergrSpeech.AmongTalks),
			(VillageDvergrSpeech.WithViking.Mist, MistlandsDvergrSpeech.WithVikingTalks),
			(VillageDvergrSpeech.FromViking.Mist, MistlandsDvergrSpeech.FromVikingTalks),
			(AshlandsDvergrSpeech.EnvoyTalks, MistlandsDvergrSpeech.EnvoyTalks)
		};

		/// <summary>
		/// The talks the harbor's Dvergr and an envoy's have with each other
		/// </summary>
		private static readonly string[][][] VisitTalks = { MistlandsDvergrSpeech.ToEnvoyTalks, MistlandsDvergrSpeech.ToAmbassadorTalks, MistlandsDvergrSpeech.FromEnvoyTalks };

		/// <summary>
		/// Lists every talk only had in a harbor
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> EveryTalk()
		{
			return(TalkLists.SelectMany(((string[][] Usual, string[][] Added) list) => list.Added).Concat(VisitTalks.SelectMany((string[][] talks) => talks)).ToList());
		}

		/// <summary>
		/// Lists every line only said in a harbor, the talks' included
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			return(LineLists.SelectMany(((string[] Usual, string[] Added) list) => list.Added).Concat(EveryTalk().SelectMany((string[] talk) => talk)).ToList());
		}

		/// <summary>
		/// Lists the tokens some lines hold
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>The tokens</returns>
		private static HashSet<string> TokensOf(IEnumerable<string> lines)
		{
			return(new HashSet<string>(lines.SelectMany((string line) => Regex.Matches(line, "\\{[^}]*\\}").Select((Match token) => token.Value))));
		}

		/// <summary>
		/// Checks that a harbor's lists are the usual lines that fit there and its own, and the usual lists anywhere else
		/// </summary>
		[Fact]
		public void AHarborAddsItsLinesToTheUsualOnes()
		{
			Assert.Equal(LineLists.Length, MistlandsDvergrSpeech.Lines.Count);
			foreach ((string[] usual, string[] added) in LineLists)
			{
				Assert.Same(usual, MistlandsDvergrSpeech.For(usual, false));
				Assert.Equal(usual.Where((string line) => !MistlandsDvergrSpeech.LeftOut.Contains(line)).Concat(added), MistlandsDvergrSpeech.For(usual, true));
			}
			Assert.Equal(TalkLists.Length, MistlandsDvergrSpeech.Talks.Count);
			foreach ((string[][] usual, string[][] added) in TalkLists)
			{
				Assert.Same(usual, MistlandsDvergrSpeech.For(usual, false));
				Assert.Equal(usual.Where((string[] talk) => !MistlandsDvergrSpeech.LeftOut.Contains(talk[0])).Concat(added), MistlandsDvergrSpeech.For(usual, true));
			}
		}

		/// <summary>
		/// Checks that lists a harbor adds nothing to, like those of another land's Dvergr, are left as they are
		/// </summary>
		[Fact]
		public void OtherListsAreLeftAsTheyAre()
		{
			Assert.Same(VillageDvergrSpeech.Moments[DvergrMoment.ChatDay].Ash, MistlandsDvergrSpeech.For(VillageDvergrSpeech.Moments[DvergrMoment.ChatDay].Ash, true));
			Assert.Same(VillageDvergrSpeech.Among.North, MistlandsDvergrSpeech.For(VillageDvergrSpeech.Among.North, true));
			Assert.Same(EnvoySpeech.DvergrAnswers, MistlandsDvergrSpeech.For(EnvoySpeech.DvergrAnswers, true));
			Assert.Null(MistlandsDvergrSpeech.For((string[])null, true));
			Assert.Null(MistlandsDvergrSpeech.For((string[][])null, true));
		}

		/// <summary>
		/// Checks that every line left out is one of the usual ones, so rewording one there doesn't put it back
		/// </summary>
		[Fact]
		public void EveryLineLeftOutIsAUsualOne()
		{
			HashSet<string> usual = new HashSet<string>(LineLists.SelectMany(((string[] Usual, string[] Added) list) => list.Usual).Concat(TalkLists.SelectMany(((string[][] Usual, string[][] Added) list) => list.Usual.Select((string[] talk) => talk[0]))));
			Assert.All(MistlandsDvergrSpeech.LeftOut, (string line) => Assert.Contains(line, usual));
		}

		/// <summary>
		/// Checks that each line holds only what's filled in where it's said
		/// </summary>
		[Fact]
		public void LinesHoldOnlyTokensFilledIn()
		{
			Assert.Subset(new HashSet<string> { "{0}" }, TokensOf(MistlandsDvergrSpeech.DayChat.Concat(MistlandsDvergrSpeech.NightChat)));
			Assert.Subset(new HashSet<string> { "{player}" }, TokensOf(MistlandsDvergrSpeech.EnvoyAnswers.Concat(MistlandsDvergrSpeech.AmbassadorAnswers)));
			Assert.Empty(TokensOf(MistlandsDvergrSpeech.EnvoyIdleTalk.Concat(MistlandsDvergrSpeech.AmbassadorIdleTalk)));
			Assert.Subset(new HashSet<string> { "{name}" }, TokensOf(EveryTalk().SelectMany((string[] talk) => talk)));
		}

		/// <summary>
		/// Checks that in the talks between the harbor's Dvergr and the envoy's, only the envoy's call the other by name
		/// </summary>
		[Fact]
		public void OnlyTheHarborsDvergrAreNamed()
		{
			foreach (string[] talk in MistlandsDvergrSpeech.ToEnvoyTalks.Concat(MistlandsDvergrSpeech.ToAmbassadorTalks))
			{
				Assert.Empty(TokensOf(talk.Where((string line, int turn) => turn % 2 == 0)));
			}
			foreach (string[] talk in MistlandsDvergrSpeech.FromEnvoyTalks)
			{
				Assert.Empty(TokensOf(talk.Where((string line, int turn) => turn % 2 == 1)));
			}
		}

		/// <summary>
		/// Checks that no line is said twice or is already one of the usual ones, and that talks take two to four turns
		/// </summary>
		[Fact]
		public void LinesAreNew()
		{
			List<string> lines = EveryLine();
			Assert.Equal(lines.Count, new HashSet<string>(lines).Count);
			HashSet<string> usual = new HashSet<string>(LineLists.SelectMany(((string[] Usual, string[] Added) list) => list.Usual).Concat(TalkLists.SelectMany(((string[][] Usual, string[][] Added) list) => list.Usual.SelectMany((string[] talk) => talk))));
			Assert.DoesNotContain(lines, usual.Contains);
			Assert.All(EveryTalk(), (string[] talk) => Assert.InRange(talk.Length, 2, 4));
		}

		/// <summary>
		/// Checks that every line keeps to the plain hyphen, apostrophe and three dots, and never has anyone rowing
		/// </summary>
		[Fact]
		public void LinesAreWellFormed()
		{
			Assert.All(EveryLine(), (string line) => Assert.DoesNotMatch("[\u2010-\u2015\u2026\u2019]", line));
			Assert.All(EveryLine(), (string line) => Assert.DoesNotMatch("(?i)\\b(PC|NPC|row|rowing|oars?)\\b", line));
		}

		/// <summary>
		/// Checks that DIALOG.md lists every line only said in a harbor, and each left out there
		/// </summary>
		[Fact]
		public void EveryLineIsInTheDocs()
		{
			string docs = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ThisFile()), "..", "..", "VikingVillages", "DIALOG.md"));
			string section = docs.Substring(docs.IndexOf("### Dvergr in a Harbor"));
			section = section.Substring(0, section.IndexOf("\n## "));
			Assert.All(EveryLine().Concat(MistlandsDvergrSpeech.LeftOut), (string line) => Assert.Contains("\"" + line.Replace("{0}", "{player}") + "\"", section));
		}

		/// <summary>
		/// Finds this file, to reach the docs from
		/// </summary>
		/// <param name="path">Filled in by the compiler</param>
		/// <returns>Its path</returns>
		private static string ThisFile([CallerFilePath] string path = "")
		{
			return(path);
		}
	}
}
