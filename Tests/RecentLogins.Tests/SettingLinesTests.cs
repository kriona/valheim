using System.Collections.Generic;
using RecentLogins.Settings;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests reading and changing a config file's lines while leaving the rest of the file as it is
	/// </summary>
	public class SettingLinesTests
	{
		/// <summary>
		/// A config file with two sections, comments and name colors
		/// </summary>
		/// <returns>The file's lines</returns>
		private static List<string> File()
		{
			return(new List<string>
			{
				"[Display]",
				"",
				"## Size of the text",
				"FontSize = 20",
				"",
				"[General]",
				"",
				"# My own note",
				"Count = 4",
				"",
				"[Name Colors]",
				"Color = Kriona #006600",
				"Color = Alice's World #FFFFFF",
			});
		}

		/// <summary>
		/// Checks that changing a setting rewrites only its line, keeping comments and every Color line
		/// </summary>
		[Fact]
		public void SetChangesOnlyTheSettingsLine()
		{
			List<string> lines = File();
			Assert.True(SettingLines.Set(lines, "General", "Count", "6", new string[0]));
			List<string> expected = File();
			expected[8] = "Count = 6";
			Assert.Equal(expected, lines);
		}

		[Fact]
		public void SetLeavesTheSameValueAlone()
		{
			List<string> lines = File();
			Assert.False(SettingLines.Set(lines, "General", "Count", "4", new string[0]));
			Assert.Equal(File(), lines);
		}

		/// <summary>
		/// Checks that a setting is found only in its own section
		/// </summary>
		[Fact]
		public void FindLooksInTheSettingsSection()
		{
			Assert.Equal(3, SettingLines.Find(File(), "Display", "FontSize"));
			Assert.Equal(-1, SettingLines.Find(File(), "General", "FontSize"));
		}

		/// <summary>
		/// Checks that a missing setting goes after its description at the end of its section, before the next header
		/// </summary>
		[Fact]
		public void MissingSettingGoesAtTheEndOfItsSection()
		{
			List<string> lines = File();
			Assert.True(SettingLines.Set(lines, "Display", "Margin", "20", new[] { "## Gap" }));
			Assert.Equal(new[] { "FontSize = 20", "", "## Gap", "Margin = 20", "", "[General]" }, lines.GetRange(3, 6));
		}

		[Fact]
		public void MissingSectionGoesAtTheEnd()
		{
			List<string> lines = File();
			Assert.True(SettingLines.Set(lines, "0 - Mod", "Enabled", "true", new[] { "## On" }));
			Assert.Equal(new[] { "Color = Alice's World #FFFFFF", "", "[0 - Mod]", "", "## On", "Enabled = true" }, lines.GetRange(12, 6));
		}

		/// <summary>
		/// Checks that the text keeps its line breaks when split into lines and joined again
		/// </summary>
		[Theory]
		[InlineData("[General]\r\nCount = 4\r\n", "\r\n")]
		[InlineData("[General]\nCount = 4\n", "\n")]
		public void TextKeepsItsLineBreaks(string text, string lineBreak)
		{
			Assert.Equal(lineBreak, SettingLines.LineBreak(text));
			List<string> lines = SettingLines.ToLines(text);
			Assert.Equal(new[] { "[General]", "Count = 4" }, lines);
			Assert.Equal(text, SettingLines.ToText(lines, lineBreak));
		}

		[Fact]
		public void HeadersAndCommentsAreNotSettings()
		{
			Assert.True(SettingLines.IsHeader("  [Name Colors] ", out string section));
			Assert.Equal("Name Colors", section);
			Assert.False(SettingLines.IsHeader("# [Name Colors]", out _));
			Assert.False(SettingLines.Split("# Color = Kriona #006600", out _, out _));
			Assert.True(SettingLines.Split("Color = Kriona = Me #006600", out string key, out string value));
			Assert.Equal("Color", key);
			Assert.Equal("Kriona = Me #006600", value);
		}
	}
}
