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
	/// Tests the PC and NPC Dvergr's lines - that the three lands share none, that none is a viking's, and that each
	/// fills in only what its moment has
	/// </summary>
	public class VillageDvergrSpeechTests
	{
		/// <summary>
		/// The indexes of the biomes Dvergr are from
		/// </summary>
		private static readonly int Mistlands = VikingGear.IndexOf(Heightmap.Biome.Mistlands);
		private static readonly int Ashlands = VikingGear.IndexOf(Heightmap.Biome.AshLands);
		private static readonly int DeepNorth = VikingGear.IndexOf(Heightmap.Biome.DeepNorth);
		private static readonly int[] Homes = { Mistlands, Ashlands, DeepNorth };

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
			return(new[] { VillageDvergrSpeech.Among, VillageDvergrSpeech.WithWhitebeard, VillageDvergrSpeech.WithRedbeard, VillageDvergrSpeech.WithBrownbeard, VillageDvergrSpeech.WithViking, VillageDvergrSpeech.FromViking });
		}

		/// <summary>
		/// Lists every line of a land's Dvergr, their talks' included
		/// </summary>
		/// <param name="home">The index of the biome they're from</param>
		/// <returns>The lines</returns>
		private static List<string> EveryLine(int home)
		{
			List<string> lines = new List<string>();
			foreach (DvergrMoment moment in Enum.GetValues(typeof(DvergrMoment)))
			{
				lines.AddRange(VillageDvergrSpeech.For(moment, home));
			}
			foreach (VillageDvergrSpeech.Talks talks in TalkSets())
			{
				lines.AddRange((talks.Of(home) ?? new string[0][]).SelectMany((string[] talk) => talk));
			}
			return(lines);
		}

		/// <summary>
		/// Lists every line of every land's Dvergr, their talks' included
		/// </summary>
		/// <returns>The lines</returns>
		private static List<string> EveryLine()
		{
			return(Homes.SelectMany(EveryLine).ToList());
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
		[InlineData(Heightmap.Biome.Mistlands)]
		[InlineData(Heightmap.Biome.AshLands)]
		[InlineData(Heightmap.Biome.DeepNorth)]
		public void EveryMomentHasLinesThatFormat(Heightmap.Biome biome)
		{
			foreach (DvergrMoment moment in Enum.GetValues(typeof(DvergrMoment)))
			{
				string[] lines = VillageDvergrSpeech.For(moment, VikingGear.IndexOf(biome));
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
				Assert.All(Homes.SelectMany((int home) => VillageDvergrSpeech.For(moment, home)), (string line) => Assert.Contains("{0}", line));
			}
		}

		[Fact]
		public void TalksOnlyNameTheOneSpokenTo()
		{
			foreach (VillageDvergrSpeech.Talks talks in TalkSets())
			{
				foreach (string[][] land in Homes.Select(talks.Of).Where((string[][] land) => land != null))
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
			Assert.Empty(EveryLine().GroupBy((string line) => line).Where((IGrouping<string, string> same) => same.Count() > 1).Select((IGrouping<string, string> same) => same.Key));
		}

		[Fact]
		public void NoLineIsAVikingsOrAnotherDvergrs()
		{
			HashSet<string> own = new HashSet<string>(EveryLine());
			foreach (Type type in new[] { typeof(VikingSpeech), typeof(NPCSpeech), typeof(DvergrSpeech), typeof(GameDvergrSpeech), typeof(EnvoySpeech), typeof(AshlandsDvergrSpeech), typeof(FiresideSpeech) })
			{
				Assert.DoesNotContain(LinesOf(type), own.Contains);
			}
		}

		[Fact]
		public void LinesUseNoDashOrEllipsisCharacters()
		{
			Assert.All(EveryLine(), (string line) => Assert.DoesNotMatch("[\u2010-\u2015\u2026]", line));
		}

		[Fact]
		public void TalksGoByWhoStartsAndTheirLands()
		{
			Assert.Same(VillageDvergrSpeech.Among.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.Among.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.Among.North, VillageDvergrSpeech.TalksFor(true, DeepNorth, true, DeepNorth));
			Assert.Same(VillageDvergrSpeech.WithWhitebeard.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithWhitebeard.North, VillageDvergrSpeech.TalksFor(true, DeepNorth, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithRedbeard.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.WithRedbeard.North, VillageDvergrSpeech.TalksFor(true, DeepNorth, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.WithBrownbeard.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, true, DeepNorth));
			Assert.Same(VillageDvergrSpeech.WithBrownbeard.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, true, DeepNorth));
			Assert.Same(VillageDvergrSpeech.WithViking.Mist, VillageDvergrSpeech.TalksFor(true, Mistlands, false, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithViking.Ash, VillageDvergrSpeech.TalksFor(true, Ashlands, false, Mistlands));
			Assert.Same(VillageDvergrSpeech.WithViking.North, VillageDvergrSpeech.TalksFor(true, DeepNorth, false, Mistlands));
			Assert.Same(VillageDvergrSpeech.FromViking.Mist, VillageDvergrSpeech.TalksFor(false, Mistlands, true, Mistlands));
			Assert.Same(VillageDvergrSpeech.FromViking.Ash, VillageDvergrSpeech.TalksFor(false, Mistlands, true, Ashlands));
			Assert.Same(VillageDvergrSpeech.FromViking.North, VillageDvergrSpeech.TalksFor(false, Mistlands, true, DeepNorth));
		}

		[Fact]
		public void EveryPairHasTalks()
		{
			foreach (int leader in Homes)
			{
				Assert.All(Homes, (int partner) => Assert.NotEmpty(VillageDvergrSpeech.TalksFor(true, leader, true, partner)));
			}
		}
	}
}
