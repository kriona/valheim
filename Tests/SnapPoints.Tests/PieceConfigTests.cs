using System;
using System.Collections.Generic;
using Xunit;

namespace SnapPoints.Tests
{
	/// <summary>
	/// Tests how the config file's Enabled line and piece lines are read and written
	/// </summary>
	public class PieceConfigTests
	{
		/// <summary>
		/// Splits file contents written with CRLF into lines and reads them the way PieceConfig reads the file
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <returns>Value text by key</returns>
		private static Dictionary<string, string> Read(string contents)
		{
			return(PieceConfig.ReadLines(contents.Split(new[] { "\r\n" }, StringSplitOptions.None)));
		}

		/// <summary>
		/// Builds a file with a chest and a rug under one tool and a piece no tool builds
		/// </summary>
		/// <param name="on">Whether the mod is on</param>
		/// <returns>The file's contents</returns>
		private static string BuildSample(bool on)
		{
			SortedDictionary<string, SortedDictionary<string, string>> groups = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
			{
				{ "Hammer", new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "piece_chest_wood", "Chest" }, { "rug_wolf", "Wolf rug" } } },
			};
			SortedDictionary<string, string> notLoaded = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				{ "modded_piece", "" },
			};
			Dictionary<string, bool?> lineStates = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase)
			{
				{ "piece_chest_wood", true },
				{ "rug_wolf", null },
				{ "modded_piece", false },
			};
			return(PieceConfig.Build(on, groups, notLoaded, lineStates));
		}

		[Fact]
		public void BuildWritesEnabledBeforeThePieces()
		{
			string contents = BuildSample(false);
			Assert.DoesNotContain("\n", contents.Replace("\r\n", ""));
			Dictionary<string, string> values = Read(contents);
			Assert.Equal("false", values["Enabled"]);
			Assert.Equal("true", values["piece_chest_wood"]);
			Assert.Equal("inherit", values["rug_wolf"]);
			Assert.Equal("false", values["modded_piece"]);
			Assert.True(contents.IndexOf("Enabled =") < contents.IndexOf("## Hammer"));
			Assert.Contains("\r\n\r\nEnabled = false ## false turns off everything the mod does, default true\r\n\r\n## Hammer\r\n", contents);
		}

		[Fact]
		public void ReadEnabledDefaultsToTrue()
		{
			Assert.True(PieceConfig.ReadEnabled(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)));
			Assert.False(PieceConfig.ReadEnabled(PieceConfig.ReadLines(new[] { "enabled = False" })));
			Assert.True(PieceConfig.ReadEnabled(PieceConfig.ReadLines(new[] { "Enabled = true ## on" })));
		}

		[Fact]
		public void SetEnabledLineChangesOnlyThatLine()
		{
			string contents = BuildSample(true);
			string changed = PieceConfig.SetEnabledLine(contents, false);
			Assert.Equal(BuildSample(false), changed);
			Assert.Equal(contents, PieceConfig.SetEnabledLine(changed, true));
		}

		[Fact]
		public void SetEnabledLineAddsTheLineAfterTheHeader()
		{
			string withLine = BuildSample(false);
			string withoutLine = withLine.Replace("\r\nEnabled = false ## false turns off everything the mod does, default true\r\n", "");
			Assert.DoesNotContain("Enabled", withoutLine);
			Assert.Equal(withLine, PieceConfig.SetEnabledLine(withoutLine, false));
		}

		[Fact]
		public void SetEnabledLineFillsAnEmptyFile()
		{
			string contents = PieceConfig.SetEnabledLine("", false);
			SortedDictionary<string, SortedDictionary<string, string>> groups = new SortedDictionary<string, SortedDictionary<string, string>>();
			SortedDictionary<string, string> notLoaded = new SortedDictionary<string, string>();
			Assert.Equal(PieceConfig.Build(false, groups, notLoaded, new Dictionary<string, bool?>()), contents);
		}

		[Fact]
		public void SetEnabledLinePutsTheLineFirstInAFileWithoutTheHeader()
		{
			string contents = PieceConfig.SetEnabledLine("piece_chest_wood = true ## Chest\r\n", true);
			Assert.Equal("Enabled = true ## false turns off everything the mod does, default true\r\npiece_chest_wood = true ## Chest\r\n", contents);
		}
	}
}
