using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a Dvergr traveler says and what the village says about it - that every line holds only tokens that are
	/// filled in, that its sets are the ones picked for it, and that its talks take turns
	/// </summary>
	public class DvergrTravelerSpeechTests
	{
		/// <summary>
		/// The tokens its lines can hold - a traveler's, and "{name}" in talks, which EnvoySpeech.Address fills in
		/// </summary>
		private static readonly HashSet<string> KnownTokens = new HashSet<string> { "{from}", "{to}", "{fromfolk}", "{tofolk}", "{home}", "{traveler}", "{village}", "{player}", "{name}" };

		/// <summary>
		/// Lists every talk of a set of lines, and the Jarl's welcomes
		/// </summary>
		/// <returns>The talks</returns>
		private static List<string[]> EveryTalk()
		{
			List<string[]> talks = new List<string[]>(DvergrTravelerSpeech.JarlWelcomes);
			foreach (TravelerSpeech.LineSet set in new[] { DvergrTravelerSpeech.VillageLines, DvergrTravelerSpeech.CityLines })
			{
				foreach (string[][] group in new[] { set.TravelerTalks, set.VillagerTalks, set.VisitingTalks, set.VisitedTalks })
				{
					talks.AddRange(group);
				}
			}
			return(talks);
		}

		/// <summary>
		/// Lists every line and talk line
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			List<string> lines = new List<string>();
			lines.AddRange(DvergrTravelerSpeech.TradeLines);
			lines.AddRange(DvergrTravelerSpeech.IdleTalk);
			lines.AddRange(DvergrTravelerSpeech.CityIdleTalk);
			lines.AddRange(DvergrTravelerSpeech.Greets);
			foreach (TravelerSpeech.LineSet set in new[] { DvergrTravelerSpeech.VillageLines, DvergrTravelerSpeech.CityLines })
			{
				lines.AddRange(set.DayAnswers);
				lines.AddRange(set.NightAnswers);
				lines.AddRange(set.VisitingAnswers);
				lines.AddRange(set.VisitedAnswers);
				lines.AddRange(set.FarewellLines);
			}
			foreach (string[] talk in EveryTalk())
			{
				lines.AddRange(talk);
			}
			return(lines);
		}

		/// <summary>
		/// Checks that every line holds only tokens that are filled in
		/// </summary>
		[Fact]
		public void LinesHoldOnlyKnownTokens()
		{
			foreach (string line in EveryLine())
			{
				foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
				{
					Assert.True(KnownTokens.Contains(token.Value), "Unknown token " + token.Value + " in: " + line);
				}
			}
		}

		/// <summary>
		/// Checks that every talk has two or three lines
		/// </summary>
		[Fact]
		public void TalksTakeTwoOrThreeTurns()
		{
			foreach (string[] talk in EveryTalk())
			{
				Assert.InRange(talk.Length, 2, 3);
			}
		}

		/// <summary>
		/// Checks that a Dvergr traveler gets its own lines, in a village and a city, whichever way a viking would have come
		/// </summary>
		[Fact]
		public void DvergrGetTheirOwnLines()
		{
			int mistlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.Mistlands);
			int ashlands = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.AshLands);
			int deepNorth = Kriona.Vikings.VikingGear.IndexOf(Heightmap.Biome.DeepNorth);
			Assert.Same(DvergrTravelerSpeech.VillageLines, TravelerSpeech.Lines(false, false, mistlands, true));
			Assert.Same(DvergrTravelerSpeech.CityLines, TravelerSpeech.Lines(true, false, mistlands, true));
			Assert.Same(DvergrTravelerSpeech.CityLines, TravelerSpeech.Lines(true, true, mistlands, true));
			Assert.Same(AshlandsDvergrSpeech.VillageLines, TravelerSpeech.Lines(false, false, ashlands, true));
			Assert.Same(DeepNorthDvergrSpeech.VillageLines, TravelerSpeech.Lines(false, false, deepNorth, true));
			Assert.Same(DeepNorthDvergrSpeech.CityLines, TravelerSpeech.Lines(true, false, deepNorth, true));
			Assert.Same(TravelerSpeech.CityPortalLines, TravelerSpeech.Lines(true, true, mistlands, false));
		}

		/// <summary>
		/// Checks that the lines that need a player, a village or a destination are left out when there's none to fill
		/// them in with
		/// </summary>
		[Fact]
		public void LinesWithoutValuesAreLeftOut()
		{
			Dictionary<string, string> values = TravelerSpeech.Values("", "", "", "", "", "", "the Mistlands", "Brokkr");
			foreach (string line in TravelerSpeech.FittingLines(DvergrTravelerSpeech.IdleTalk, values))
			{
				Assert.DoesNotContain("{", line);
			}
			Assert.Contains("A long road from the Mistlands. My knees want a word with me.", TravelerSpeech.FittingLines(DvergrTravelerSpeech.IdleTalk, values));
		}
	}
}
