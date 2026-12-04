using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the pools dvergr vikings tell news from - their own for every kind of event, and the PC vikings' for
	/// the news of the Mistlands or the Ashlands, where the dvergr hired them
	/// </summary>
	public class DvergrNewsLinesTests
	{
		/// <summary>
		/// Makes an event of a kind and subject
		/// </summary>
		/// <param name="kind">Its kind</param>
		/// <param name="subject">Its subject</param>
		/// <returns>The event</returns>
		private static VikingNews.Event Event(string kind, string subject)
		{
			VikingNews.Event news = new VikingNews.Event();
			news.Kind = kind;
			news.Subject = subject;
			news.Remaining = 4;
			return(news);
		}

		/// <summary>
		/// Checks that every kind of event goes to a dvergr viking's pool that's there
		/// </summary>
		[Theory]
		[InlineData(VikingNews.Boss, "Eikthyr", "dvergr/boss")]
		[InlineData(VikingNews.Miniboss, "Brenna", "dvergr/miniboss")]
		[InlineData(VikingNews.Trader, "Haldor", "dvergr/trader/Haldor")]
		[InlineData(VikingNews.Trader, "Hildir", "dvergr/trader/Hildir")]
		[InlineData(VikingNews.Trader, "BogWitch", "dvergr/trader/BogWitch")]
		[InlineData(VikingNews.Dungeon, "TrollCave", "dvergr/dungeon")]
		[InlineData(VikingNews.Biome, "Plains", "dvergr/biome")]
		[InlineData(VikingNews.Tame, "Wolf", "dvergr/tame")]
		[InlineData(VikingNews.Skill, "Swords", "dvergr/skill")]
		[InlineData(VikingNews.AllSkills, "", "dvergr/allskills")]
		[InlineData(VikingNews.Achievement, "ach_grindtrees", "dvergr/achievement")]
		[InlineData(VikingNews.Leviathan, "", "dvergr/leviathan")]
		[InlineData(VikingNews.Tree, "Troll", "dvergr/tree")]
		[InlineData(VikingNews.Serpent, "Serpent", "dvergr/serpent")]
		[InlineData(VikingNews.Edge, "", "dvergr/edge")]
		[InlineData(VikingNews.Death, "any", "dvergr/death/any")]
		[InlineData(VikingNews.Death, "player", "dvergr/death/player")]
		[InlineData(VikingNews.Death, "dvergr", "dvergr/death/dvergr")]
		[InlineData(VikingNews.Death, "hit/Fall", "dvergr/death/hit")]
		[InlineData(VikingNews.Death, "boss/Eikthyr", "dvergr/death/boss")]
		[InlineData(VikingNews.Death, "miniboss/Brenna", "dvergr/death/boss")]
		[InlineData(VikingNews.Death, "troll", "dvergr/death/creature")]
		[InlineData(VikingNews.Death, "creature", "dvergr/death/creature")]
		public void EveryKindHasADvergrPool(string kind, string subject, string expected)
		{
			foreach (bool ashlands in new[] { false, true })
			{
				string key = VikingNewsLines.DvergrPoolKey(Event(kind, subject), ashlands);
				Assert.Equal(expected, key);
				Assert.True(VikingNewsLines.Pools().ContainsKey(key), "Missing pool " + key);
			}
		}

		/// <summary>
		/// Checks that a viking hired in the Mistlands tells the Mistlands' news with the PC vikings' lines, and one hired
		/// in the Ashlands with its own
		/// </summary>
		[Theory]
		[InlineData(VikingNews.Biome, "Mistlands", "biome/Mistlands")]
		[InlineData(VikingNews.Boss, "SeekerQueen", "boss/SeekerQueen")]
		[InlineData(VikingNews.Death, "seeker", "death/seeker")]
		[InlineData(VikingNews.Death, "tick", "death/tick")]
		[InlineData(VikingNews.Death, "gjall", "death/gjall")]
		[InlineData(VikingNews.Death, "boss/SeekerQueen", "death/boss/SeekerQueen")]
		public void SharesTheMistlandsLines(string kind, string subject, string expected)
		{
			Assert.Equal(expected, VikingNewsLines.DvergrPoolKey(Event(kind, subject), false));
			Assert.StartsWith(VikingNewsLines.DvergrPrefix, VikingNewsLines.DvergrPoolKey(Event(kind, subject), true));
		}

		/// <summary>
		/// Checks that a viking hired in the Ashlands tells the Ashlands' news with the PC vikings' lines, and one hired
		/// in the Mistlands with its own
		/// </summary>
		[Theory]
		[InlineData(VikingNews.Biome, "AshLands", "biome/AshLands")]
		[InlineData(VikingNews.Boss, "Fader", "boss/Fader")]
		[InlineData(VikingNews.Death, "boss/Fader", "death/boss/Fader")]
		[InlineData(VikingNews.Death, "charred", "death/charred")]
		[InlineData(VikingNews.Death, "morgen", "death/morgen")]
		[InlineData(VikingNews.Death, "asksvin", "death/asksvin")]
		[InlineData(VikingNews.Death, "volture", "death/volture")]
		[InlineData(VikingNews.Death, "valkyrie", "death/valkyrie")]
		[InlineData(VikingNews.Death, "hit/AshlandsLava", "death/hit/AshlandsLava")]
		public void SharesTheAshlandsLines(string kind, string subject, string expected)
		{
			Assert.Equal(expected, VikingNewsLines.DvergrPoolKey(Event(kind, subject), true));
			Assert.StartsWith(VikingNewsLines.DvergrPrefix, VikingNewsLines.DvergrPoolKey(Event(kind, subject), false));
		}

		/// <summary>
		/// Checks that a dvergr viking picks its own line, with its own impressed sentence after one about a boss beyond
		/// the Mistlands
		/// </summary>
		[Fact]
		public void ChoosesItsOwnLines()
		{
			VikingNews.Event news = Event(VikingNews.Boss, "Fader");
			string[] pool = VikingNewsLines.Pools()["dvergr/boss"];
			string[] after = VikingNewsLines.Pools()["dvergr/" + VikingNewsLines.ImpressedBoss];
			string said = VikingNewsLines.Choose(news, 5, "Astrid", "Fader", (int count) => 0, out int line, true);
			Assert.Equal(pool[0].GetStableHashCode(), line);
			Assert.Equal(VikingNewsLines.Fill(pool[0] + " " + after[0], "Astrid", "Fader"), said);
		}

		/// <summary>
		/// Checks that no PC viking's pool is one a dvergr viking tells news from, but for the Mistlands' shared
		/// ones, so the two kinds' words stay apart
		/// </summary>
		[Fact]
		public void KeepsItsWordsApart()
		{
			List<string> own = new List<string>();
			foreach (string key in VikingNewsLines.Pools().Keys)
			{
				if (key.StartsWith(VikingNewsLines.DvergrPrefix, System.StringComparison.Ordinal))
				{
					own.Add(key);
				}
			}
			Assert.True(own.Count > 0);
			List<string> everyShared = new List<string>(VikingNewsLines.SharedWithDvergr);
			everyShared.AddRange(VikingNewsLines.SharedWithAshlandsDvergr);
			foreach (string shared in everyShared)
			{
				Assert.True(VikingNewsLines.Pools().ContainsKey(shared), "Missing shared pool " + shared);
				Assert.False(shared.StartsWith(VikingNewsLines.DvergrPrefix, System.StringComparison.Ordinal));
			}
		}

		/// <summary>
		/// Checks that a dvergr viking's own news lines, said wherever it was hired, name neither biome's mist
		/// </summary>
		[Fact]
		public void OwnLinesSuitEveryBiome()
		{
			foreach (KeyValuePair<string, string[]> pool in VikingNewsLines.Pools())
			{
				if (!pool.Key.StartsWith(VikingNewsLines.DvergrPrefix, System.StringComparison.Ordinal))
				{
					continue;
				}
				foreach (string line in pool.Value)
				{
					Assert.DoesNotContain("mist", line.ToLowerInvariant());
				}
			}
		}
	}
}
