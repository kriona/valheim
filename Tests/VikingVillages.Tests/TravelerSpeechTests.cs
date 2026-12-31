using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a traveler says and what the village says about it - how lines are filled in, which fit, and that
	/// every line holds only tokens that are filled in
	/// </summary>
	public class TravelerSpeechTests
	{
		/// <summary>
		/// The tokens a traveler's lines can hold - its own, and "{name}" in talks, which VikingSpeech.Address fills in
		/// </summary>
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{from}", "{to}", "{fromfolk}", "{tofolk}", "{home}", "{traveler}", "{village}", "{player}", "{name}" };

		/// <summary>
		/// Makes the values a traveler's lines are filled in with, everything given
		/// </summary>
		/// <returns>The values</returns>
		private static Dictionary<string, string> AllValues()
		{
			return(TravelerSpeech.Values("Kari", "Ashby", "Brekka", "Dalby", "Eir", "Folki", "the Mountains", "Hrafn"));
		}

		/// <summary>
		/// Lists every line and talk line
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			List<string> lines = new List<string>();
			lines.AddRange(DeepNorthTravelerSpeech.TradeLines);
			foreach (string[] talk in DeepNorthTravelerSpeech.OwnJarlWelcomes)
			{
				lines.AddRange(talk);
			}
			foreach (string[] talk in TravelerSpeech.JarlRoadWelcomes)
			{
				lines.AddRange(talk);
			}
			foreach (string[] talk in TravelerSpeech.JarlPortalWelcomes)
			{
				lines.AddRange(talk);
			}
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				lines.AddRange(set.DayFirstGreetings);
				lines.AddRange(set.NightFirstGreetings);
				lines.AddRange(set.DayGreetings);
				lines.AddRange(set.NightGreetings);
				lines.AddRange(set.DayAnswers);
				lines.AddRange(set.NightAnswers);
				lines.AddRange(set.VisitingAnswers);
				lines.AddRange(set.VisitedAnswers);
				lines.AddRange(set.FarewellLines);
				foreach (string[] talk in EveryTalk(set))
				{
					lines.AddRange(talk);
				}
			}
			return(lines);
		}

		/// <summary>
		/// Every set of lines - a village's traveler's and a city's guest's, by road and through a portal, and
		/// those of one from the Deep North
		/// </summary>
		private static readonly TravelerSpeech.LineSet[] Sets = { TravelerSpeech.VillageLines, TravelerSpeech.CityRoadLines, TravelerSpeech.CityPortalLines, TravelerSpeech.VillagePortalLines, DeepNorthTravelerSpeech.VillageLines, DeepNorthTravelerSpeech.CityLines };

		/// <summary>
		/// Lists every talk of a set of lines
		/// </summary>
		/// <param name="set">The set</param>
		/// <returns>The talks</returns>
		private static List<string[]> EveryTalk(TravelerSpeech.LineSet set)
		{
			List<string[]> talks = new List<string[]>();
			foreach (string[][] group in new[] { set.TravelerTalks, set.VillagerTalks, set.VisitingTalks, set.VisitedTalks })
			{
				talks.AddRange(group);
			}
			return(talks);
		}

		/// <summary>
		/// Checks that every line holds only tokens that get filled in
		/// </summary>
		[Fact]
		public void EveryLineHoldsOnlyKnownTokens()
		{
			foreach (string line in EveryLine())
			{
				foreach (Match token in Regex.Matches(line, "\\{[^}]*\\}"))
				{
					Assert.Contains(token.Value, KnownTokens);
				}
			}
		}

		/// <summary>
		/// Checks that no line has a viking rowing, since every boat in the game sails
		/// </summary>
		[Fact]
		public void NoLineRows()
		{
			foreach (string line in EveryLine())
			{
				Assert.DoesNotContain("row", line.ToLowerInvariant().Replace("arrow", "").Replace("brow", "").Replace("throw", "").Replace("grow", "").Replace("tomorrow", ""));
				Assert.DoesNotContain("oar", line.ToLowerInvariant());
			}
		}

		/// <summary>
		/// Checks that every talk has at least two lines, so each viking speaks
		/// </summary>
		[Fact]
		public void EveryTalkHasTwoSpeakers()
		{
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				foreach (string[] talk in EveryTalk(set))
				{
					Assert.True(talk.Length >= 2);
				}
			}
		}

		/// <summary>
		/// Checks that a line fits only when each of its tokens has something to fill it in, leaving out tokens that aren't
		/// a traveler's
		/// </summary>
		[Fact]
		public void FitsNeedsEveryToken()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("Kari", "", "Brekka", "", "", "", "", "");
			Assert.True(TravelerSpeech.Fits("I came from {from}, {player}.", values));
			Assert.False(TravelerSpeech.Fits("I'm bound for {to}.", values));
			Assert.False(TravelerSpeech.Fits("Welcome to {village}.", values));
			Assert.True(TravelerSpeech.Fits("Hail, {name}.", values));
			Assert.True(TravelerSpeech.Fits("Hail!", values));
		}

		/// <summary>
		/// Checks that a line is filled in once, so a name that reads like a token is said as given, and "{name}" is left
		/// for the talk to fill in
		/// </summary>
		[Fact]
		public void FillFillsInOnePass()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("{to}", "", "Brekka", "Dalby", "", "", "", "");
			Assert.Equal("Hail {to}, from Brekka to Dalby, {name}.", TravelerSpeech.Fill("Hail {player}, from {from} to {to}, {name}.", values));
		}

		/// <summary>
		/// Checks that a value starting a sentence gets a capital, and one inside a sentence is left as given
		/// </summary>
		[Fact]
		public void FillCapitalizesAtSentenceStart()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("Asa", "", "", "", "", "", "the Mistlands", "");
			Assert.Equal("The Mistlands is home, Asa.", TravelerSpeech.Fill("{home} is home, {player}.", values));
			Assert.Equal("Far off. The Mistlands, Asa.", TravelerSpeech.Fill("Far off. {home}, {player}.", values));
			Assert.Equal("A long road from the Mistlands.", TravelerSpeech.Fill("A long road from {home}.", values));
		}

		/// <summary>
		/// Checks that a viking from the Deep North gets any traveler's lines and its own, in a village and a city, that one
		/// from elsewhere doesn't, and that no line is there twice
		/// </summary>
		[Fact]
		public void TheDeepNorthAddsItsOwnLines()
		{
			int deepNorth = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.DeepNorth);
			int ashlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.AshLands);
			Assert.Same(DeepNorthTravelerSpeech.VillageLines, TravelerSpeech.Lines(false, false, deepNorth));
			Assert.Same(DeepNorthTravelerSpeech.CityLines, TravelerSpeech.Lines(true, false, deepNorth));
			Assert.Same(DeepNorthTravelerSpeech.JarlWelcomes, TravelerSpeech.JarlWelcomes(false, deepNorth));
			Assert.Same(DeepNorthTravelerSpeech.TradeLines, TravelerSpeech.Trades(deepNorth));
			foreach (int origin in new[] { ashlands, -1 })
			{
				Assert.Same(TravelerSpeech.VillageLines, TravelerSpeech.Lines(false, false, origin));
				Assert.Same(TravelerSpeech.CityRoadLines, TravelerSpeech.Lines(true, false, origin));
				Assert.Same(TravelerSpeech.JarlRoadWelcomes, TravelerSpeech.JarlWelcomes(false, origin));
				Assert.Same(TravelerSpeech.TradeLines, TravelerSpeech.Trades(origin));
			}
			foreach (TravelerSpeech.LineSet set in new[] { DeepNorthTravelerSpeech.VillageLines, DeepNorthTravelerSpeech.CityLines })
			{
				foreach (string[] lines in new[] { set.DayFirstGreetings, set.NightFirstGreetings, set.DayGreetings, set.NightGreetings, set.DayAnswers, set.NightAnswers, set.VisitingAnswers, set.VisitedAnswers, set.FarewellLines })
				{
					Assert.Distinct(lines);
				}
			}
			Assert.Subset(new HashSet<string>(DeepNorthTravelerSpeech.VillageLines.DayAnswers), new HashSet<string>(TravelerSpeech.DayAnswers));
			Assert.Subset(new HashSet<string>(DeepNorthTravelerSpeech.VillageLines.DayAnswers), new HashSet<string>(DeepNorthTravelerSpeech.VillageOwn.DayAnswers));
		}

		/// <summary>
		/// Checks that picking leaves out the lines and talks that don't fit, and gives null when none does
		/// </summary>
		[Fact]
		public void PickLeavesOutWhatDoesNotFit()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("", "", "Brekka", "", "", "", "", "");
			Assert.Equal(new List<string> { "From Brekka." }, TravelerSpeech.FittingLines(new[] { "To {to}.", "From {from}." }, values));
			Assert.Empty(TravelerSpeech.FittingLines(new[] { "To {to}." }, values));
			List<string[]> talks = TravelerSpeech.Fitting(new[] { new[] { "From {from}.", "To {to}." }, new[] { "From {from}, {name}.", "Far." } }, values);
			Assert.Single(talks);
			Assert.Equal(new[] { "From Brekka, {name}.", "Far." }, talks[0]);
		}

		/// <summary>
		/// Checks that with everything given, every line and talk fits and is filled in
		/// </summary>
		[Fact]
		public void EverythingFitsWithAllValues()
		{
			Dictionary<string, string> values = AllValues();
			foreach (string line in EveryLine())
			{
				Assert.True(TravelerSpeech.Fits(line, values));
				Assert.DoesNotMatch("\\{(?:from|to|fromfolk|tofolk|home|traveler|village|player)\\}", TravelerSpeech.Fill(line, values));
			}
		}

		/// <summary>
		/// Checks that a traveler always has something to say with no names at all - a greeting, an answer by day and by
		/// night, a talk each way, a trade line and a farewell
		/// </summary>
		[Fact]
		public void SomethingFitsWithNoNames()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("", "", "", "", "", "", "", "");
			Assert.NotEmpty(TravelerSpeech.FittingLines(TravelerSpeech.TradeLines, values));
			Assert.NotEmpty(TravelerSpeech.Fitting(TravelerSpeech.JarlWelcomes(false, -1), values));
			Assert.NotEmpty(TravelerSpeech.Fitting(TravelerSpeech.JarlWelcomes(true, -1), values));
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.DayFirstGreetings, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.NightFirstGreetings, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.FarewellLines, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.DayAnswers, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.NightAnswers, values));
				Assert.NotEmpty(TravelerSpeech.Fitting(set.TravelerTalks, values));
				Assert.NotEmpty(TravelerSpeech.Fitting(set.VillagerTalks, values));
			}
		}
	}
}
