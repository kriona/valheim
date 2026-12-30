using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kriona.Vikings;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the PC and NPC Dvergr's lines - that the two lands share none, that none is a viking's, and that each fills
	/// in only what its moment has
	/// </summary>
	public class VillageDvergrSpeechTests
	{
		/// <summary>
		/// The indexes of the biomes Dvergr are from
		/// </summary>
		private static readonly int Mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
		private static readonly int Ashlands = VikingGear.IndexOf(Heightmap.Biome.AshLands);
		private static readonly int DeepNorth = VikingGear.IndexOf(Heightmap.Biome.DeepNorth);

		/// <summary>
		/// The most values each moment's lines are filled in with, for those that have any
		/// </summary>
		private static readonly Dictionary<DvergrMoment, int> Values = new Dictionary<DvergrMoment, int>
		{
			{ DvergrMoment.Introduce, 1 },
			{ DvergrMoment.Greet, 1 },
			{ DvergrMoment.Wave, 1 },
			{ DvergrMoment.ChatDay, 1 },
			{ DvergrMoment.ChatNight, 1 },
			{ DvergrMoment.Named, 1 },
			{ DvergrMoment.Refused, 1 },
			{ DvergrMoment.Spotted, 1 },
			{ DvergrMoment.Alarm, 1 },
			{ DvergrMoment.Fetch, 1 }
		};

		/// <summary>
		/// Lists every set of talks
		/// </summary>
		/// <returns>The sets</returns>
		private static VillageDvergrSpeech.Talks[] TalkSets()
		{
			return(new[] { VillageDvergrSpeech.Among, VillageDvergrSpeech.Across, VillageDvergrSpeech.WithViking, VillageDvergrSpeech.FromViking });
		}

		/// <summary>
		/// Lists every line of a land's Dvergr, their talks' included
		/// </summary>
		/// <param name="ashlands">Whether to list the Ashlands' or the Mistlands'</param>
		/// <returns>The lines</returns>
		private static List<string> EveryLine(bool ashlands)
		{
			List<string> lines = new List<string>();
			foreach (DvergrMoment moment in Enum.GetValues(typeof(DvergrMoment)))
			{
				lines.AddRange(VillageDvergrSpeech.For(moment, (ashlands ? Ashlands : Mistlands)));
			}
			foreach (VillageDvergrSpeech.Talks talks in TalkSets())
			{
				lines.AddRange((ashlands ? talks.Ash : talks.Mist).SelectMany((string[] talk) => talk));
			}
			return(lines);
		}

		/// <summary>
		/// Lists every line kept in a class's fields of lines and of talks
		/// </summary>
		/// <param name="type">The class</param>
		/// <returns>The lines</returns>
		private static IEnumerable<string> LinesOf(Type type)
		{
			foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (field.FieldType == typeof(string[]))
				{
					foreach (string line in (string[])field.GetValue(null))
					{
						yield return line;
					}
				}
				else if (field.FieldType == typeof(string[][]))
				{
					foreach (string line in ((string[][])field.GetValue(null)).SelectMany((string[] talk) => talk))
					{
						yield return line;
					}
				}
			}
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void EveryMomentHasLinesThatFormat(bool ashlands)
		{
			foreach (DvergrMoment moment in Enum.GetValues(typeof(DvergrMoment)))
			{
				string[] lines = VillageDvergrSpeech.For(moment, (ashlands ? Ashlands : Mistlands));
				int most = (Values.TryGetValue(moment, out int count) ? count : 0);
				Assert.True(lines.Length >= 3, moment + " has fewer than 3 lines");
				foreach (string line in lines)
				{
					foreach (Match token in Regex.Matches(line, "\\{([^}]*)\\}"))
					{
						Assert.True(int.TryParse(token.Groups[1].Value, out int index) && index < most, moment + " fills in " + token.Value + ": " + line);
					}
				}
			}
		}

		[Fact]
		public void IntroductionsAndNamesSayTheName()
		{
			foreach (DvergrMoment moment in new[] { DvergrMoment.Introduce, DvergrMoment.Named, DvergrMoment.Refused, DvergrMoment.Spotted, DvergrMoment.Alarm, DvergrMoment.Fetch })
			{
				Assert.All(VillageDvergrSpeech.For(moment, Mistlands), (string line) => Assert.Contains("{0}", line));
				Assert.All(VillageDvergrSpeech.For(moment, Ashlands), (string line) => Assert.Contains("{0}", line));
			}
		}

		[Fact]
		public void TalksOnlyNameTheOneSpokenTo()
		{
			foreach (VillageDvergrSpeech.Talks talks in TalkSets())
			{
				foreach (string[][] land in new[] { talks.Mist, talks.Ash })
				{
					Assert.True(land.Length >= 3);
					foreach (string[] talk in land)
					{
						Assert.True(talk.Length >= 2);
						Assert.All(talk, (string line) => Assert.DoesNotContain("{", line.Replace("{name}", "")));
					}
				}
			}
		}

		[Fact]
		public void TheLandsShareNoLine()
		{
			Assert.Empty(EveryLine(false).Intersect(EveryLine(true)));
		}

		[Fact]
		public void NoLineIsAVikingsOrAnotherDvergrs()
		{
			HashSet<string> own = new HashSet<string>(EveryLine(false).Concat(EveryLine(true)));
			foreach (Type type in new[] { typeof(VikingSpeech), typeof(NPCSpeech), typeof(DvergrSpeech), typeof(GameDvergrSpeech), typeof(EnvoySpeech), typeof(AshlandsDvergrSpeech), typeof(FiresideSpeech) })
			{
				Assert.DoesNotContain(LinesOf(type), own.Contains);
			}
		}

		[Fact]
		public void LinesUseNoDashOrEllipsisCharacters()
		{
			Assert.All(EveryLine(false).Concat(EveryLine(true)), (string line) => Assert.DoesNotMatch("[\u2010-\u2015\u2026]", line));
		}

		[Fact]
		public void TalksGoByWhoStartsAndTheirLands()
		{
			Assert.Same(VillageDvergrSpeech.Among.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.Among.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.Across.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.Across.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithViking.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, false, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithViking.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, false, Mistlands));
			Assert.Same(VillageDvergrSpeech.FromViking.Mist, VillageDvergrSpeech.TalksFor(false, Mistlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.FromViking.Ash, VillageDvergrSpeech.TalksFor(false, Mistlands, true, Ashlands));
		}

		[Fact]
		public void TheDeepNorthSaysTheAshlandsLinesUntilItHasItsOwn()
		{
			string[] ash = { "ash" };
			string[] north = { "north" };
			string[][] northTalks = { north };
			VillageDvergrSpeech.Lines lines = new VillageDvergrSpeech.Lines { Mist = new[] { "mist" }, Ash = ash };
			VillageDvergrSpeech.Talks talks = new VillageDvergrSpeech.Talks { Mist = new[] { new[] { "mist" } }, Ash = new[] { ash } };
			Assert.Same(ash, lines.Of(DeepNorth));
			Assert.Same(talks.Ash, talks.Of(DeepNorth));
			lines.North = north;
			talks.North = northTalks;
			Assert.Same(north, lines.Of(DeepNorth));
			Assert.Same(ash, lines.Of(Ashlands));
			Assert.Same(lines.Mist, lines.Of(Mistlands));
			Assert.Same(northTalks, talks.Of(DeepNorth));
			Assert.Same(talks.Ash, talks.Of(Ashlands));
			Assert.Same(VillageDvergrSpeech.Among.Of(DeepNorth), VillageDvergrSpeech.TalksFor(true, DeepNorth, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.Across.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, DeepNorth));
		}
	}
}
