using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the stories told by a village's fire and the comments said once they're over
	/// </summary>
	public class FiresideStoriesTests
	{
		/// <summary>
		/// Checks that every story has 4 to 6 lines and comments of its own, and that every line and comment reads with
		/// nothing left to fill in but the village, which some fill in with or without a name
		/// </summary>
		[Fact]
		public void StoriesReadWithNothingLeftToFillIn()
		{
			Assert.NotEmpty(FiresideStories.All);
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				Assert.InRange(story.Lines.Length, 4, 6);
				Assert.True(story.Comments.Length >= 3, story.Lines[0]);
				foreach (string line in story.Lines)
				{
					foreach (Match token in Regex.Matches(line, "\\{[a-z]+\\}"))
					{
						Assert.Equal("{village}", token.Value);
					}
					Assert.DoesNotContain("{", FiresideStories.Fill(line, "Eikvik"));
					Assert.DoesNotContain("{", FiresideStories.Fill(line, ""));
				}
				foreach (string comment in story.Comments)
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
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				all.AddRange(story.Lines);
				all.AddRange(story.Comments);
				if (story.InSwamp != null)
				{
					all.AddRange(story.InSwamp.Values);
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
		/// LatelyMost, and that an NPC viking never tells one only PC vikings tell
		/// </summary>
		[Fact]
		public void StoriesToldLatelyWait()
		{
			List<string> lately = new List<string>();
			List<FiresideStories.Story> pc = FiresideStories.Tellable(lately, false);
			Assert.Equal(FiresideStories.All.Length, pc.Count);
			FiresideStories.Told(lately, pc[0]);
			Assert.DoesNotContain(pc[0], FiresideStories.Tellable(lately, false));
			for (int i = 1; i <= FiresideStories.LatelyMost; i++)
			{
				FiresideStories.Told(lately, pc[i]);
			}
			Assert.Equal(FiresideStories.LatelyMost, lately.Count);
			Assert.Contains(pc[0], FiresideStories.Tellable(lately, false));
			Assert.DoesNotContain(pc[1], FiresideStories.Tellable(lately, false));
			List<FiresideStories.Story> npc = FiresideStories.Tellable(new List<string>(), true);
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
			List<string> lately = new List<string>();
			foreach (FiresideStories.Story story in FiresideStories.All)
			{
				lately.Add(story.Lines[0]);
			}
			Assert.Equal(FiresideStories.All.Length, FiresideStories.Tellable(lately, false).Count);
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
				List<string> npc = FiresideStories.OwnComments(story, false, true);
				Assert.DoesNotContain(npc, (string comment) => NPCSpeech.PCOnly(comment));
				Assert.NotEmpty(npc);
				if (story.InSwamp == null)
				{
					continue;
				}
				List<string> away = FiresideStories.OwnComments(story, false, false);
				List<string> swamp = FiresideStories.OwnComments(story, true, false);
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
		/// Checks that every story name listed as a legend or place is one a viking won't be named after, so a viking
		/// never shares a name with someone from a story told at its fire
		/// </summary>
		[Theory]
		[InlineData("Jormungandr")]
		[InlineData("Ratatoskr")]
		[InlineData("Sleipnir")]
		[InlineData("Fafnir")]
		[InlineData("Andvari")]
		[InlineData("Thjazi")]
		[InlineData("Utgard")]
		public void StoryNamesAreLegends(string name)
		{
			Assert.True(VikingNames.IsLegend(name) || VikingNames.IsPlace(name), name);
		}
	}
}
