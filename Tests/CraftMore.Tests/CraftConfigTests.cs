using System.Collections.Generic;
using Kriona.Shared;
using Xunit;

namespace CraftMore.Tests
{
	/// <summary>
	/// Tests how the config file's Enabled line is read and where it's added to a file that has none
	/// </summary>
	public class CraftConfigTests
	{
		[Fact]
		public void DefaultContentsHaveEnabledAsTheFirstSetting()
		{
			List<string> lines = new List<string>(CraftConfig.defaultContents);
			int enabled = lines.FindIndex(line => line.StartsWith("Enabled = true ##"));
			int showHints = lines.FindIndex(line => line.StartsWith("Show Hints ="));
			Assert.True(enabled > 0);
			Assert.True(enabled < showHints);
			Assert.False(CraftConfig.AddEnabledLine(lines, true));
		}

		[Fact]
		public void EnabledLineGoesAfterTheHeader()
		{
			List<string> lines = new List<string>
			{
				"## Craft More",
				"## A header",
				"",
				"Show Hints = true",
				"LeftControl = Stack",
			};
			Assert.True(CraftConfig.AddEnabledLine(lines, false));
			Assert.Equal("## A header", lines[1]);
			Assert.Equal("", lines[2]);
			Assert.StartsWith("Enabled = false ##", lines[3]);
			Assert.Equal("", lines[4]);
			Assert.Equal("Show Hints = true", lines[5]);
		}

		[Fact]
		public void EnabledLineGoesFirstInAFileWithNoHeader()
		{
			List<string> lines = new List<string> { "LeftControl = Stack" };
			Assert.True(CraftConfig.AddEnabledLine(lines, true));
			Assert.StartsWith("Enabled = true ##", lines[0]);
			Assert.Equal("", lines[1]);
			Assert.Equal("LeftControl = Stack", lines[2]);
		}

		[Fact]
		public void EnabledLineIsNotAddedTwice()
		{
			List<string> lines = new List<string> { "LeftControl = Stack", "enabled = false" };
			Assert.False(CraftConfig.AddEnabledLine(lines, true));
			Assert.Equal(2, lines.Count);
		}

		[Fact]
		public void ParseReadsEnabledAndTheKeys()
		{
			try
			{
				CraftConfig.Parse(new[] { "Enabled = false ## off", "LeftAlt = All" });
				Assert.False(ModSwitch.IsOn);
				Assert.Single(CraftConfig.Keys);
				CraftConfig.Parse(new[] { "LeftAlt = All" });
				Assert.True(ModSwitch.IsOn);
			}
			finally
			{
				ModSwitch.Set(true);
			}
		}
	}
}
