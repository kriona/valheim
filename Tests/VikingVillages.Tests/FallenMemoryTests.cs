using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a village's dead a viking knew, and how what they say about them is filled in
	/// </summary>
	public class FallenMemoryTests
	{
		/// <summary>
		/// Checks that a viking knows the dead from when it started knowing them or joined its village, whichever is
		/// later, and none before it started
		/// </summary>
		[Fact]
		public void KnowsTheDeadFromTheLaterOfStartingAndJoining()
		{
			Assert.Equal(100L, FallenMemory.Since(100L, 0L, 500L));
			Assert.Equal(300L, FallenMemory.Since(100L, 300L, 500L));
			Assert.Equal(500L, FallenMemory.Since(0L, 300L, 500L));
			Assert.Equal(500L, FallenMemory.Since(0L, 0L, 500L));
		}

		/// <summary>
		/// Checks that a viking knew those who died after it came, at that time included, and not those before
		/// </summary>
		[Fact]
		public void KnewOnlyThoseWhoDiedAfterItCame()
		{
			Assert.True(FallenMemory.Knew(300L, 300L));
			Assert.True(FallenMemory.Knew(300L, 400L));
			Assert.False(FallenMemory.Knew(300L, 299L));
		}

		/// <summary>
		/// Checks that only the names two vikings both knew are kept, in the first list's order, ignoring case
		/// </summary>
		[Fact]
		public void SharedKeepsNamesInBoth()
		{
			List<string> names = new List<string> { "Bjorn", "Astrid", "Ulf" };
			List<string> known = new List<string> { "ulf", "BJORN", "Sigrid" };
			Assert.Equal(new List<string> { "Bjorn", "Ulf" }, FallenMemory.Shared(names, known));
			Assert.Empty(FallenMemory.Shared(names, new List<string>()));
		}

		/// <summary>
		/// Checks that every line about the dead names them and the player, and fills in both and the dead's words, for
		/// a woman and for a man
		/// </summary>
		[Fact]
		public void ChatLinesNameTheDeadAndThePlayer()
		{
			foreach (string line in FallenSpeech.Chat)
			{
				Assert.Contains(FallenSpeech.FallenToken, line);
				Assert.Contains("{0}", line);
				foreach (bool woman in new[] { true, false })
				{
					string said = FallenSpeech.Fill(line, "Kara", "Bjorn", woman);
					Assert.Contains("Kara", said);
					Assert.Contains("Bjorn", said);
					Assert.DoesNotContain("{", said);
				}
			}
		}

		/// <summary>
		/// Checks that the dead's words are a woman's or a man's, at the start of a sentence and inside one
		/// </summary>
		[Fact]
		public void PronounsAreAWomansOrAMans()
		{
			string line = "{They} said {they} would bring {their} axe. Ask {them}.";
			Assert.Equal("She said she would bring her axe. Ask her.", FallenSpeech.WithPronouns(line, true));
			Assert.Equal("He said he would bring his axe. Ask him.", FallenSpeech.WithPronouns(line, false));
		}

		/// <summary>
		/// Checks that every namesake talk names the dead and the one spoken to, and leaves no token unfilled once the
		/// dead's words are in
		/// </summary>
		[Fact]
		public void NamesakeTalksNameTheDead()
		{
			List<string[]> talks = new List<string[]>(FallenSpeech.KnewNamesakeTalks);
			talks.AddRange(FallenSpeech.HeardNamesakeTalks);
			foreach (string[] talk in talks)
			{
				Assert.Contains(talk, (string line) => line.Contains(FallenSpeech.FallenToken));
				Assert.Contains(talk, (string line) => line.Contains("{name}"));
				foreach (string line in talk)
				{
					string said = FallenSpeech.WithPronouns(line, true).Replace(FallenSpeech.FallenToken, "Bjorn").Replace("{name}", "Kara");
					Assert.DoesNotContain("{", said);
				}
			}
		}

		/// <summary>
		/// Checks that a viking who knew one of the dead finds them by the other's first name, whatever either's byname,
		/// the last of them to die first - and not when the other knew them too or goes by another name
		/// </summary>
		[Fact]
		public void FindsTheDeadANewcomerIsNamedAfter()
		{
			List<FallenMemory.Dead> knew = new List<FallenMemory.Dead>
			{
				new FallenMemory.Dead { Name = "Bjorn", Woman = false },
				new FallenMemory.Dead { Name = "Astrid the Fair", Woman = true },
				new FallenMemory.Dead { Name = "Bjorn the Red", Woman = false }
			};
			Assert.True(FallenMemory.Namesake(knew, new List<string>(), "astrid", out FallenMemory.Dead dead));
			Assert.Equal("Astrid the Fair", dead.Name);
			Assert.True(dead.Woman);
			Assert.True(FallenMemory.Namesake(knew, new List<string>(), "Bjorn the Bold", out dead));
			Assert.Equal("Bjorn the Red", dead.Name);
			Assert.True(FallenMemory.Namesake(knew, new List<string> { "Bjorn the Red" }, "Bjorn", out dead));
			Assert.Equal("Bjorn", dead.Name);
			Assert.False(FallenMemory.Namesake(knew, new List<string> { "Astrid the Fair" }, "Astrid", out dead));
			Assert.False(FallenMemory.Namesake(knew, new List<string>(), "Ulf", out dead));
			Assert.False(FallenMemory.Namesake(knew, new List<string>(), "", out dead));
		}
	}
}
