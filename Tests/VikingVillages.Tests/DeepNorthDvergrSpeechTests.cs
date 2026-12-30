using System.Collections.Generic;
using System.Text.RegularExpressions;
using Kriona.Vikings;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the lines a Dvergr traveler from the Deep North says - that it shares none with the other lands' Dvergr, that
	/// each holds only tokens that are filled in, and that it always has something to say
	/// </summary>
	public class DeepNorthDvergrSpeechTests
	{
		/// <summary>
		/// The tokens a traveler's lines can hold, "{name}" only in talks
		/// </summary>
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{from}", "{to}", "{fromfolk}", "{tofolk}", "{home}", "{traveler}", "{village}", "{player}" };

		/// <summary>
		/// The sets of lines, in a village and in a city
		/// </summary>
		private static readonly TravelerSpeech.LineSet[] Sets = { DeepNorthDvergrSpeech.VillageLines, DeepNorthDvergrSpeech.CityLines };

		/// <summary>
		/// Lists every line said outside a talk
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			List<string> lines = new List<string>();
			foreach (string[] own in DeepNorthDvergrSpeech.Lines.Values)
			{
				lines.AddRange(own);
			}
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				foreach (string[] own in new[] { set.DayAnswers, set.NightAnswers, set.VisitingAnswers, set.VisitedAnswers, set.FarewellLines })
				{
					lines.AddRange(own);
				}
			}
			return(lines);
		}

		/// <summary>
		/// Lists every talk
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> EveryTalk()
		{
			List<string[]> talks = new List<string[]>();
			foreach (string[][] own in DeepNorthDvergrSpeech.Talks.Values)
			{
				talks.AddRange(own);
			}
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				foreach (string[][] own in new[] { set.TravelerTalks, set.VillagerTalks, set.VisitingTalks, set.VisitedTalks })
				{
					talks.AddRange(own);
				}
			}
			return(talks);
		}

		/// <summary>
		/// Checks that lines hold only tokens that are filled in, with "{name}" only in talks and "{player}" only outside
		/// them, and that a call at a gate names no more than the village
		/// </summary>
		[Fact]
		public void LinesHoldOnlyTokensFilledIn()
		{
			foreach (string line in EveryLine())
			{
				Assert.All(Regex.Matches(line, "\\{[^}]*\\}"), (Match token) => Assert.Contains(token.Value, KnownTokens));
			}
			foreach (string[] talk in EveryTalk())
			{
				Assert.InRange(talk.Length, 2, 3);
				foreach (string line in talk)
				{
					Assert.DoesNotContain("{player}", line);
					Assert.All(Regex.Matches(line, "\\{[^}]*\\}"), (Match token) => Assert.True(token.Value == "{name}" || KnownTokens.Contains(token.Value), "Unknown token in: " + line));
				}
			}
			Assert.All(DeepNorthDvergrSpeech.GateCalls, (string line) => Assert.DoesNotContain("{", line.Replace("{village}", "")));
		}

		/// <summary>
		/// Checks that it says none of the Mistlands' or the Ashlands' travelers' lines
		/// </summary>
		[Fact]
		public void NoLineIsShared()
		{
			HashSet<string> others = new HashSet<string>();
			foreach (KeyValuePair<string[], string[]> pair in AshlandsDvergrSpeech.Lines)
			{
				others.UnionWith(pair.Key);
				others.UnionWith(pair.Value);
			}
			foreach (Heightmap.Biome biome in new[] { Heightmap.Biome.Mistlands, Heightmap.Biome.AshLands })
			{
				foreach (bool city in new[] { false, true })
				{
					TravelerSpeech.LineSet set = DvergrTravelerSpeech.Lines(city, VikingGear.IndexOf(biome));
					foreach (string[] lines in new[] { set.DayAnswers, set.NightAnswers, set.VisitingAnswers, set.VisitedAnswers, set.FarewellLines })
					{
						others.UnionWith(lines);
					}
				}
			}
			Assert.All(EveryLine(), (string line) => Assert.DoesNotContain(line, others));
		}

		/// <summary>
		/// Checks that with no names to fill in, it still has an answer by day and by night, a talk each way, a farewell and
		/// a trade line, and a Jarl a welcome
		/// </summary>
		[Fact]
		public void SomethingFitsWithNoNames()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("", "", "", "", "", "", "", "");
			foreach (TravelerSpeech.LineSet set in Sets)
			{
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.DayAnswers, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.NightAnswers, values));
				Assert.NotEmpty(TravelerSpeech.FittingLines(set.FarewellLines, values));
				Assert.NotEmpty(TravelerSpeech.Fitting(set.TravelerTalks, values));
				Assert.NotEmpty(TravelerSpeech.Fitting(set.VillagerTalks, values));
			}
			Assert.NotEmpty(TravelerSpeech.FittingLines(DeepNorthDvergrSpeech.TravelerTrades, values));
			Assert.NotEmpty(TravelerSpeech.Fitting(DeepNorthDvergrSpeech.JarlWelcomes, values));
		}

		/// <summary>
		/// Checks that every line keeps to the plain hyphen, apostrophe and three dots, and has no one at the oars
		/// </summary>
		[Fact]
		public void LinesAreWellFormed()
		{
			List<string> lines = EveryLine();
			EveryTalk().ForEach(lines.AddRange);
			foreach (string line in lines)
			{
				Assert.DoesNotMatch("[\u2013\u2014\u2026\u2019]", line);
				Assert.DoesNotMatch("(?i)\\b(little|PC|row|rowing|oars?)\\b", line);
			}
		}
	}
}
