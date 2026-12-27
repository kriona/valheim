namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests which parts of debug mode's text about vikings and villages show as headers, taking its tags out, and
	/// escaping backslashes
	/// </summary>
	public class DebugTextTests
	{
		/// <summary>
		/// Checks that each line's label up to its colon is a header, indented or not
		/// </summary>
		[Fact]
		public void GraysEachLinesHeader()
		{
			string text = "Pieces: 120 noted, 3 missing\nGoal: Bronze at quality 2 - smelting\n  Where they are: at work";
			string expected = "<color=#8C8C8C>Pieces:</color> 120 noted, 3 missing\n<color=#8C8C8C>Goal:</color> Bronze at quality 2 - smelting\n  <color=#8C8C8C>Where they are:</color> at work";
			Assert.Equal(expected, DebugText.GrayHeaders(text));
		}

		/// <summary>
		/// Checks that a line with no label at its start is left as it is - one whose first colon comes after a comma, one
		/// with none, and one that starts with a count
		/// </summary>
		[Fact]
		public void LeavesLinesWithNoHeaderAlone()
		{
			string text = "Village at (100, 30, -200), 40m around all of it - 3 zones\nEnemies within 60m\n  3 vikings on the road, due in 6m 32s\nNPC viking, Black Forest, 75/75 health";
			Assert.Equal(text, DebugText.GrayHeaders(text));
		}

		/// <summary>
		/// Checks that a colon in the middle of a word, like a time, doesn't make a header
		/// </summary>
		[Fact]
		public void NeedsASpaceOrTheLineEndAfterTheColon()
		{
			Assert.Equal("Due at 12:30", DebugText.GrayHeaders("Due at 12:30"));
			Assert.Equal("<color=#8C8C8C>Setup:</color>", DebugText.GrayHeaders("Setup:"));
		}

		/// <summary>
		/// Checks that the whole text is gray, around its darker headers
		/// </summary>
		[Fact]
		public void GraysTheWholeText()
		{
			Assert.Equal("<color=#C0C0C0><color=#8C8C8C>Owner:</color> Astrid</color>", DebugText.Gray("Owner: Astrid"));
		}

		/// <summary>
		/// Checks that plain text loses the gray's tags and any other rich text tags, giving back what was grayed
		/// </summary>
		[Fact]
		public void PlainTakesOutTheTags()
		{
			Assert.Equal("Owner: Astrid\nJob: Cook", DebugText.Plain(DebugText.Gray("Owner: Astrid\nJob: Cook")));
			Assert.Equal("Hallveig (NPC) 80%", DebugText.Plain("<b>Hallveig</b> <color=#ADD8E6>(NPC)</color> <size=80%>80%</size>"));
		}

		/// <summary>
		/// Checks that angle brackets that aren't tags, like a comparison, are left in, and nothing gives back nothing
		/// </summary>
		[Fact]
		public void PlainLeavesOtherBracketsAlone()
		{
			Assert.Equal("health < 50% and stamina > 10", DebugText.Plain("health < 50% and stamina > 10"));
			Assert.Equal("<bed>", DebugText.Plain("<bed>"));
			Assert.Equal("", DebugText.Plain(null));
		}

		/// <summary>
		/// Checks that a path's backslashes are doubled, so "\t" in it isn't shown as a tab, and nothing gives back nothing
		/// </summary>
		[Fact]
		public void EscapeBackslashesDoublesThem()
		{
			Assert.Equal(@"C:\\Logs\\testlog-1.log", DebugText.EscapeBackslashes(@"C:\Logs\testlog-1.log"));
			Assert.Equal("", DebugText.EscapeBackslashes(null));
		}
	}
}
