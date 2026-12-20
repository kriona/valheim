using System.Collections.Generic;
using RecentLogins.Logins;
using RecentLogins.Settings;
using UnityEngine;

namespace RecentLogins.Tests
{
	/// <summary>
	/// Tests reading the name colors from the config file's Name Colors section
	/// </summary>
	public class NameColorsTests
	{
		private static readonly Color Green = new Color32(0, 255, 0, 255);
		private static readonly Color White = new Color32(255, 255, 255, 255);
		private static readonly Color Red = new Color32(255, 0, 0, 255);

		/// <summary>
		/// Reads colors from a Name Colors section holding the given lines
		/// </summary>
		/// <param name="problems">Gets the lines that can't be read</param>
		/// <param name="lines">The section's lines, after its header</param>
		/// <returns>The colors</returns>
		private static NameColors Read(List<string> problems, params string[] lines)
		{
			List<string> file = new List<string> { "[General]", "Count = 4", "", "[Name Colors]" };
			file.AddRange(lines);
			return(NameColors.Parse(file, problems));
		}

		/// <summary>
		/// Checks that everything before the last space is the name, so a name can hold spaces, quotes, brackets and =
		/// </summary>
		[Fact]
		public void NameIsEverythingBeforeTheColor()
		{
			List<string> problems = new List<string>();
			NameColors colors = Read(problems, "Color = Alice's World #FFFFFF", "Color = [EU] Vikings = Best 00ff00", "Color =   Kriona    #FF0000  ");
			Assert.Empty(problems);
			Assert.Equal(White, colors.ColorFor("Alice's World"));
			Assert.Equal(Green, colors.ColorFor("[EU] Vikings = Best"));
			Assert.Equal(Red, colors.ColorFor("Kriona"));
		}

		[Fact]
		public void NamesMatchWhateverTheirCase()
		{
			NameColors colors = Read(new List<string>(), "Color = Kriona #00FF00");
			Assert.Equal(Green, colors.ColorFor("KRIONA"));
			Assert.Null(colors.ColorFor("Krion"));
			Assert.Null(colors.ColorFor(null, ""));
		}

		/// <summary>
		/// Checks that a card matching more than one line takes the color of the line further down the file, whichever
		/// name it's for
		/// </summary>
		[Fact]
		public void LineFurtherDownWins()
		{
			NameColors colors = Read(new List<string>(), "Color = Kriona #00FF00", "Color = Midgard #FFFFFF");
			Assert.Equal(White, colors.ColorFor("Kriona", "Midgard"));
			Assert.Equal(Green, colors.ColorFor("Kriona", "Asgard"));
			colors = Read(new List<string>(), "Color = Midgard #FFFFFF", "Color = Kriona #00FF00");
			Assert.Equal(Green, colors.ColorFor("Kriona", "Midgard"));
		}

		/// <summary>
		/// Checks that a line listing several names matches only a card with every one of them
		/// </summary>
		[Fact]
		public void ListedNamesMustAllMatch()
		{
			NameColors colors = Read(new List<string>(), "Color = Jane, Midgard #FF0000");
			Assert.Equal(Red, colors.ColorFor("jane", "MIDGARD"));
			Assert.Null(colors.ColorFor("Jane", "Asgard"));
			Assert.Null(colors.ColorFor("Kriona", "Midgard"));
		}

		/// <summary>
		/// Checks that a server's card matches by its character, its server's name and its address, but not by its
		/// world, which the card doesn't show
		/// </summary>
		[Fact]
		public void ServerCardMatchesByNameAndAddress()
		{
			NameColors colors = Read(new List<string>(), "Color = Jane, 127.0.0.1:2456 #FF0000", "Color = Kriona, Our Server #FFFFFF", "Color = Alice, Dedicated #00FF00");
			Login jane = new Login { CharacterName = "Jane", WorldName = "Dedicated", ServerKey = "Dedicated/127.0.0.1:2456", ServerName = "Our Server" };
			Assert.Equal(Red, colors.ColorFor(jane));
			Login kriona = new Login { CharacterName = "Kriona", WorldName = "Dedicated", ServerKey = "Dedicated/127.0.0.1:2456", ServerName = "Our Server" };
			Assert.Equal(White, colors.ColorFor(kriona));
			Login alice = new Login { CharacterName = "Alice", WorldName = "Dedicated", ServerKey = "Dedicated/127.0.0.1:2456", ServerName = "Our Server" };
			Assert.Null(colors.ColorFor(alice));
		}

		[Fact]
		public void LocalCardMatchesByItsWorldsFileWhenUnnamed()
		{
			NameColors colors = Read(new List<string>(), "Color = Kriona, midgard #FFFFFF");
			Assert.Equal(White, colors.ColorFor(new Login { CharacterName = "Kriona", WorldFile = "midgard" }));
		}

		/// <summary>
		/// Checks that names joined by commas can be one name with commas in it, whatever the spaces around them
		/// </summary>
		[Fact]
		public void NameCanHoldCommas()
		{
			NameColors colors = Read(new List<string>(), "Color = Jane, Alice,Bob's World #FF0000", "Color = Us, Them #FFFFFF");
			Assert.Equal(Red, colors.ColorFor("Jane", "Alice, Bob's World"));
			Assert.Null(colors.ColorFor("Jane", "Alice"));
			Assert.Equal(White, colors.ColorFor("Us,  Them"));
			Assert.Equal(White, colors.ColorFor("Us", "Them"));
		}

		[Fact]
		public void LaterLineForANameWins()
		{
			NameColors colors = Read(new List<string>(), "Color = Kriona #00FF00", "Color = kriona #FF0000");
			Assert.Equal(Red, colors.ColorFor("Kriona"));
		}

		/// <summary>
		/// Checks that only the Color lines of the Name Colors section count, and that comments are skipped
		/// </summary>
		[Fact]
		public void OnlyColorLinesInTheSectionCount()
		{
			List<string> file = new List<string> { "[General]", "Color = Kriona #00FF00", "[Name Colors]", "# Color = Midgard #FFFFFF", "Other = Asgard #FFFFFF", "color = Valhalla #FFFFFF" };
			List<string> problems = new List<string>();
			NameColors colors = NameColors.Parse(file, problems);
			Assert.Empty(problems);
			Assert.Null(colors.ColorFor("Kriona"));
			Assert.Null(colors.ColorFor("Midgard"));
			Assert.Null(colors.ColorFor("Asgard"));
			Assert.Equal(White, colors.ColorFor("Valhalla"));
		}

		/// <summary>
		/// Checks that a line without a name or a color is reported with its line number in the file
		/// </summary>
		[Fact]
		public void BadLinesAreReported()
		{
			List<string> problems = new List<string>();
			NameColors colors = Read(problems, "Color = Kriona", "Color = #00FF00", "Color = Midgard green", "Color = Asgard #12345");
			Assert.Equal(4, problems.Count);
			Assert.StartsWith("Line 5 ", problems[0]);
			Assert.EndsWith("Color = Kriona", problems[0]);
			Assert.Null(colors.ColorFor("Midgard"));
		}

		[Fact]
		public void ReadsSixOrEightHexDigits()
		{
			Assert.Equal((Color)new Color32(0x12, 0x34, 0xAB, 255), NameColors.ReadColor("#1234ab"));
			Assert.Equal((Color)new Color32(0x12, 0x34, 0xAB, 255), NameColors.ReadColor("1234AB"));
			Assert.Equal((Color)new Color32(0x12, 0x34, 0xAB, 0x80), NameColors.ReadColor("#1234AB80"));
		}

		[Theory]
		[InlineData("#0F0")]
		[InlineData("#00FF0")]
		[InlineData("#00GG00")]
		[InlineData("##00FF00")]
		public void RejectsOtherText(string text)
		{
			Assert.Null(NameColors.ReadColor(text));
		}
	}
}
