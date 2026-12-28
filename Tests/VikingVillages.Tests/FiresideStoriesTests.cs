using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the stories told by a village's fire, who tells them and the comments said once they're over
	/// </summary>
	public class FiresideStoriesTests
	{
		/// <summary>
		/// Finds a story by how it starts as anyone tells it
		/// </summary>
		/// <param name="start">The start of its first line</param>
		/// <returns>The story</returns>
		private static FiresideStories.Story Find(string start)
		{
			FiresideStories.Story story = System.Array.Find(FiresideStories.All, (FiresideStories.Story each) => each.Lines[0].StartsWith(start));
			Assert.NotNull(story);
			return(story);
		}

		/// <summary>
		/// Lists every telling of every story - as anyone tells it, and in the words of each one it's about
		/// </summary>
		/// <returns>The tellings</returns>
		private static List<FiresideStories.Telling> AllTellings()
		{
			List<FiresideStories.Telling> tellings = new List<FiresideStories.Telling>();
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				tellings.Add(story.Told);
				if (story.Tellings != null)
				{
					tellings.AddRange(story.Tellings.Values);
				}
			}
			return(tellings);
		}

		/// <summary>
		/// Checks that every telling has 4 to 6 lines and comments of its own, and that every line and comment reads with
		/// nothing left to fill in but the village, which some fill in with or without a name
		/// </summary>
		[Fact]
		public void StoriesReadWithNothingLeftToFillIn()
		{
			Assert.NotEmpty(FiresideStories.All);
			foreach (FiresideStories.Telling telling in AllTellings())
			{
				Assert.InRange(telling.Lines.Length, 4, 6);
				Assert.True(telling.Comments.Length >= 3, telling.Lines[0]);
				foreach (string line in telling.Lines)
				{
					foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
					{
						Assert.Equal("{village}", token.Value);
					}
					Assert.DoesNotContain("{", FiresideStories.Fill(line, "Eikvik"));
					Assert.DoesNotContain("{", FiresideStories.Fill(line, ""));
				}
				foreach (string comment in telling.Comments)
				{
					Assert.DoesNotContain("{", comment);
				}
			}
			Assert.Equal("Do you know how Eikvik began?", FiresideStories.Fill("Do you know how {village} began?", "Eikvik"));
			Assert.Equal("Do you know how this village began?", FiresideStories.Fill("Do you know how {village} began?", ""));
		}

		/// <summary>
		/// Checks that no line, comment or hush calls the All-Father anything but Oden, has anyone rowing, or uses a dash
		/// or ellipsis character other than "-" and "..."
		/// </summary>
		[Fact]
		public void LinesKeepToTheGamesWords()
		{
			List<string> all = new List<string>(FiresideStories.GeneralComments);
			all.AddRange(FiresideStories.TellerShushes);
			all.AddRange(FiresideStories.ListenerShushes);
			all.AddRange(FiresideStories.PartingLines);
			foreach (string[] comments in FiresideStories.InvolvedComments.Values)
			{
				all.AddRange(comments);
			}
			foreach (FiresideStories.Telling telling in AllTellings())
			{
				all.AddRange(telling.Lines);
				all.AddRange(telling.Comments);
			}
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				if (story.InSwamp != null)
				{
					all.AddRange(story.InSwamp.Values);
				}
				if (story.Namesakes != null)
				{
					all.AddRange(story.Namesakes.Values);
				}
			}
			foreach (string line in all)
			{
				Assert.DoesNotContain("Odin", line);
				Assert.DoesNotMatch("(?i)\\b(row|rowed|rowing|oars?)\\b", line);
				Assert.DoesNotMatch("[–—…]", line);
			}
		}

		/// <summary>
		/// Checks that no two stories start the same way, since the village remembers the stories told lately by their
		/// first lines
		/// </summary>
		[Fact]
		public void StoriesStartDifferently()
		{
			HashSet<string> firsts = new HashSet<string>();
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				Assert.True(firsts.Add(story.Lines[0]), story.Lines[0]);
			}
		}

		/// <summary>
		/// Checks that the stories told lately are left out until every other has been told, that they're forgotten past
		/// LatelyMost, and that a fire of NPC vikings never hears one only PC vikings tell
		/// </summary>
		[Fact]
		public void StoriesToldLatelyWait()
		{
			List<string> names = new List<string> { "Rolf", "Astrid", "Ulf" };
			List<bool> pcs = new List<bool> { false, false, false };
			List<string> lately = new List<string>();
			int swamp = ResourceBook.Swamp;
			List<FiresideStories.Story> pc = FiresideStories.Tellable(lately, "Eikvik", swamp, names, pcs);
			Assert.NotEmpty(pc);
			FiresideStories.Told(lately, pc[0]);
			Assert.DoesNotContain(pc[0], FiresideStories.Tellable(lately, "Eikvik", swamp, names, pcs));
			for (int i = 1; i <= FiresideStories.LatelyMost; i++)
			{
				FiresideStories.Told(lately, pc[i]);
			}
			Assert.Equal(FiresideStories.LatelyMost, lately.Count);
			Assert.Contains(pc[0], FiresideStories.Tellable(lately, "Eikvik", swamp, names, pcs));
			Assert.DoesNotContain(pc[1], FiresideStories.Tellable(lately, "Eikvik", swamp, names, pcs));
			List<FiresideStories.Story> npc = FiresideStories.Tellable(new List<string>(), "Eikvik", swamp, names, new List<bool> { true, true, true });
			Assert.NotEmpty(npc);
			Assert.True(npc.Count < pc.Count);
			Assert.DoesNotContain(npc, (FiresideStories.Story story) => NPCSpeech.PCOnly(story.Lines[0]));
		}

		/// <summary>
		/// Checks that a story told lately comes up again once it's the only one left, rather than no story at all
		/// </summary>
		[Fact]
		public void StoriesToldLatelyComeBackWhenNoneAreLeft()
		{
			List<string> names = new List<string> { "Rolf", "Astrid", "Ulf" };
			List<bool> pcs = new List<bool> { false, false, false };
			List<string> lately = new List<string>();
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				lately.Add(story.Lines[0]);
			}
			Assert.Equal(FiresideStories.Tellable(new List<string>(), "Eikvik", ResourceBook.Meadows, names, pcs).Count, FiresideStories.Tellable(lately, "Eikvik", ResourceBook.Meadows, names, pcs).Count);
		}

		/// <summary>
		/// Checks that every story told in any village belongs to exactly one biome from the Meadows through the Plains,
		/// that each biome has as many as the others, and that no biome lists a story there isn't
		/// </summary>
		[Fact]
		public void StoriesSplitEvenlyBetweenBiomes()
		{
			List<string> firsts = new List<string>();
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				if (story.Village == null)
				{
					firsts.Add(story.Lines[0]);
				}
			}
			Assert.Equal(ResourceBook.Plains + 1, FiresideBiomes.Stories.Length);
			List<string> split = new List<string>();
			foreach (string[] stories in FiresideBiomes.Stories)
			{
				Assert.Equal(firsts.Count / FiresideBiomes.Stories.Length, stories.Length);
				split.AddRange(stories);
			}
			firsts.Sort(System.StringComparer.Ordinal);
			split.Sort(System.StringComparer.Ordinal);
			Assert.Equal(firsts, split);
		}

		/// <summary>
		/// Checks that a village tells only its own biome's stories, and one a player started past the Plains every
		/// biome's
		/// </summary>
		[Fact]
		public void VillagesTellTheirBiomesStories()
		{
			List<string> names = new List<string> { "Rolf", "Astrid", "Ulf" };
			List<bool> pcs = new List<bool> { false, false, false };
			int all = 0;
			for (int biome = ResourceBook.Meadows; biome <= ResourceBook.Plains; biome++)
			{
				List<FiresideStories.Story> told = FiresideStories.Tellable(new List<string>(), "Eikvik", biome, names, pcs);
				Assert.Equal(FiresideBiomes.Stories[biome].Length, told.Count);
				Assert.All(told, (FiresideStories.Story story) => Assert.Contains(story.Lines[0], FiresideBiomes.Stories[biome]));
				all += told.Count;
			}
			Assert.Equal(all, FiresideStories.Tellable(new List<string>(), "Eikvik", ResourceBook.Mistlands, names, pcs).Count);
			Assert.Contains(Find("Deep in the swamp"), FiresideStories.Tellable(new List<string>(), "Eikvik", ResourceBook.Swamp, names, pcs));
			Assert.DoesNotContain(Find("Deep in the swamp"), FiresideStories.Tellable(new List<string>(), "Eikvik", ResourceBook.Meadows, names, pcs));
		}

		/// <summary>
		/// Checks that the Frozen stories are only told in a village named Arendelle, whatever its case, alongside the rest
		/// </summary>
		[Fact]
		public void FrozenStoriesStayInArendelle()
		{
			List<string> names = new List<string> { "Rolf", "Astrid", "Ulf" };
			List<bool> pcs = new List<bool> { false, false, false };
			List<FiresideStories.Story> elsewhere = FiresideStories.Tellable(new List<string>(), "Eikvik", ResourceBook.Mountain, names, pcs);
			List<FiresideStories.Story> arendelle = FiresideStories.Tellable(new List<string>(), "arendelle", ResourceBook.Mountain, names, pcs);
			Assert.DoesNotContain(elsewhere, (FiresideStories.Story story) => story.Village != null);
			Assert.Contains(arendelle, (FiresideStories.Story story) => story.Village == "Arendelle");
			Assert.Contains(arendelle, (FiresideStories.Story story) => story.Village == null);
			Assert.True(arendelle.Count > elsewhere.Count);
		}

		/// <summary>
		/// Checks that one named after someone in a story tells it in their own words when they're at the fire, that
		/// someone else tells it as anyone does otherwise, and that a namesake of someone in it never tells it in place of
		/// them - Hans never tells of Hans, nor Olaf of Olaf
		/// </summary>
		[Fact]
		public void TheOneItHappenedToTellsIt()
		{
			FiresideStories.Story sisters = Find("Long ago, the queen and king of Arendelle");
			List<bool> pcs = new List<bool> { false, false, false };
			Assert.Equal(new List<int> { 1 }, FiresideStories.Tellers(sisters, new List<string> { "Rolf", "Elsa", "Astrid" }, pcs));
			Assert.Equal(new List<int> { 0, 1, 2 }, FiresideStories.Tellers(sisters, new List<string> { "Rolf", "Ulf", "Astrid" }, pcs));			Assert.Same(sisters.Tellings["Elsa"], FiresideStories.TellingFor(sisters, "elsa"));
			Assert.Same(sisters.Told, FiresideStories.TellingFor(sisters, "Rolf"));
			FiresideStories.Story winter = Find("When Elsa was crowned queen");
			Assert.Equal(new List<int> { 1, 2 }, FiresideStories.Tellers(winter, new List<string> { "Anna", "Rolf", "Astrid" }, pcs));
			FiresideStories.Story prince = Find("A prince named Hans");
			Assert.Equal(new List<int> { 1, 2 }, FiresideStories.Tellers(prince, new List<string> { "Hans", "Rolf", "Astrid" }, pcs));
			Assert.Equal(new List<int> { 2 }, FiresideStories.Tellers(prince, new List<string> { "Hans", "Rolf", "Anna" }, pcs));
			FiresideStories.Story cloud = Find("Olaf the snowman");
			Assert.Equal(new List<int> { 1, 2 }, FiresideStories.Tellers(cloud, new List<string> { "Olaf", "Rolf", "Astrid" }, pcs));
		}

		/// <summary>
		/// Checks that a Hans or Olaf at the fire always says it was someone else, that one named after someone in a story
		/// comments only as themselves, and that a story told by the one it happened to has only its own comments
		/// </summary>
		[Fact]
		public void CommentsFitWhoIsListening()
		{
			HashSet<string> used = new HashSet<string>();
			FiresideStories.Story prince = Find("A prince named Hans");
			FiresideStories.Story heart = Find("Elsa's ice struck her sister");
			FiresideStories.Story cloud = Find("Olaf the snowman");
			FiresideStories.Story journey = Find("Anna went up the mountain");
			Assert.Equal("That wasn't me, that was a different Hans.", FiresideStories.CommentFor(prince, prince.Told, "Hans", false, false, used, 0f, 0f));
			Assert.Equal("That wasn't me, that was a different Hans.", FiresideStories.CommentFor(heart, heart.Told, "hans", false, false, used, 0f, 0f));
			Assert.Equal("Must be a different Olaf.", FiresideStories.CommentFor(cloud, cloud.Told, "Olaf", false, false, used, 0f, 0f));
			Assert.Equal("Must be a different Olaf.", FiresideStories.CommentFor(journey, journey.Told, "Olaf", false, false, used, 0f, 0f));
			FiresideStories.Telling annas = prince.Tellings["Anna"];
			Assert.Contains(FiresideStories.CommentFor(prince, annas, "Elsa", false, false, used, 0f, 0f), FiresideStories.InvolvedComments["Elsa"]);
			Assert.Contains(FiresideStories.CommentFor(journey, journey.Told, "Kristoff", false, false, used, 0f, 0f), FiresideStories.InvolvedComments["Kristoff"]);
			for (int i = 0; i < 3; i++)
			{
				string comment = FiresideStories.CommentFor(prince, annas, "Rolf", false, false, used, 0.99f, 0f);
				Assert.Contains(comment, annas.Comments);
				used.Add(comment);
			}
			Assert.Null(FiresideStories.CommentFor(prince, annas, "Rolf", false, false, used, 0.99f, 0f));
			Assert.Contains(FiresideStories.CommentFor(prince, prince.Told, "Rolf", false, false, new HashSet<string>(), 0.99f, 0f), FiresideStories.GeneralComments);
		}

		/// <summary>
		/// Checks that a Hans listening to a Frozen story that isn't about Hans comments like anyone else
		/// </summary>
		[Fact]
		public void OtherNamesCommentLikeAnyone()
		{
			FiresideStories.Story sisters = Find("Long ago, the queen and king of Arendelle");
			Assert.Contains(FiresideStories.CommentFor(sisters, sisters.Told, "Hans", false, false, new HashSet<string>(), 0f, 0f), sisters.Comments);
		}

		/// <summary>
		/// Checks that a comment only PC vikings say is left out for an NPC viking, and that a story's comments swap in
		/// their swamp versions at a fire in the swamp
		/// </summary>
		[Fact]
		public void OwnCommentsFitTheListener()
		{
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				List<string> npc = FiresideStories.OwnComments(story, story.Told, false, true);
				Assert.DoesNotContain(npc, (string comment) => NPCSpeech.PCOnly(comment));
				Assert.NotEmpty(npc);
				if (story.InSwamp == null)
				{
					continue;
				}
				List<string> away = FiresideStories.OwnComments(story, story.Told, false, false);
				List<string> swamp = FiresideStories.OwnComments(story, story.Told, true, false);
				foreach (KeyValuePair<string, string> swap in story.InSwamp)
				{
					Assert.Contains(swap.Key, away);
					Assert.DoesNotContain(swap.Key, swamp);
					Assert.Contains(swap.Value, swamp);
				}
			}
			Assert.Contains(FiresideStories.All, (FiresideStories.Story story) => story.InSwamp != null);
		}

		/// <summary>
		/// Checks that a comment comes from the story's own most of the time, from the general ones otherwise, never one
		/// already said, and from whichever is left when one runs out
		/// </summary>
		[Fact]
		public void CommentsComeFromTheStoryFirst()
		{
			string[] own = { "Poor Tyr.", "A ribbon?" };
			string[] general = { "Ha! Good one.", "Tell another!" };
			HashSet<string> used = new HashSet<string>();
			Assert.Equal("Poor Tyr.", FiresideStories.PickComment(own, general, used, 0f, 0f));
			Assert.Equal("A ribbon?", FiresideStories.PickComment(own, general, used, 0f, 1f));
			Assert.Equal("Ha! Good one.", FiresideStories.PickComment(own, general, used, 0.9f, 0f));
			used.Add("Poor Tyr.");
			Assert.Equal("A ribbon?", FiresideStories.PickComment(own, general, used, 0f, 0f));
			used.Add("A ribbon?");
			Assert.Equal("Tell another!", FiresideStories.PickComment(own, general, used, 0f, 0.99f));
			used.Add("Ha! Good one.");
			used.Add("Tell another!");
			Assert.Null(FiresideStories.PickComment(own, general, used, 0f, 0f));
		}

		/// <summary>
		/// Checks that story names listed as legends or places are ones a viking won't be named after, so a viking never
		/// shares a name with someone from a story told at its fire
		/// </summary>
		[Theory]
		[InlineData("Jormungandr")]
		[InlineData("Ratatoskr")]
		[InlineData("Sleipnir")]
		[InlineData("Fafnir")]
		[InlineData("Andvari")]
		[InlineData("Thjazi")]
		[InlineData("Utgard")]
		[InlineData("Kvastur")]
		[InlineData("Gylfi")]
		[InlineData("Hugi")]
		[InlineData("Fólkvangr")]
		[InlineData("Sokkvabekk")]
		public void StoryNamesAreLegends(string name)
		{
			Assert.True(VikingNames.IsLegend(name) || VikingNames.IsPlace(name), name);
		}
	}
}
