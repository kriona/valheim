using System.Collections.Generic;
using TorchChores.Config;
using UnityEngine;
using Xunit;

namespace TorchChores.Tests
{
	/// <summary>
	/// Tests how the config file's lines are read and written
	/// </summary>
	public class ConfigTextTests
	{
		/// <summary>
		/// Reads lines into new value and note dictionaries matched without case, like FuelConfig reads them
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="notes">Set to the notes read</param>
		/// <returns>The values read</returns>
		private static Dictionary<string, string> Read(string[] lines, out Dictionary<string, string> notes)
		{
			Dictionary<string, string> values = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
			notes = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
			ConfigText.Read(lines, values, notes);
			return(values);
		}

		[Fact]
		public void ReadsValuesAndNotes()
		{
			Dictionary<string, string> values = Read(new[] { "fire_pit = false ## Campfire", "Range = 30" }, out Dictionary<string, string> notes);
			Assert.Equal("false", values["fire_pit"]);
			Assert.Equal("Campfire", notes["fire_pit"]);
			Assert.Equal("30", values["range"]);
			Assert.False(notes.ContainsKey("Range"));
		}

		[Fact]
		public void SkipsCommentsBlankLinesAndLinesWithoutAKey()
		{
			Dictionary<string, string> values = Read(new[] { "## Torch Chores", "", "## a = b", "= true", "[General]" }, out _);
			Assert.Empty(values);
		}

		[Fact]
		public void BlankValueIsRead()
		{
			Dictionary<string, string> values = Read(new[] { "Fuel Chest Key =" }, out _);
			Assert.Equal("", values["Fuel Chest Key"]);
		}

		[Fact]
		public void FloatIsReadInEveryLanguageAndKeptInRange()
		{
			Assert.True(ConfigText.TryParseFloat("12.5", 0f, 100f, out float value));
			Assert.Equal(12.5f, value);
			Assert.True(ConfigText.TryParseFloat("5000", 0f, 1000f, out value));
			Assert.Equal(1000f, value);
			Assert.True(ConfigText.TryParseFloat("-3", 1f, 600f, out value));
			Assert.Equal(1f, value);
			Assert.False(ConfigText.TryParseFloat("12,5", 0f, 100f, out _));
			Assert.False(ConfigText.TryParseFloat("far", 0f, 100f, out _));
			Assert.False(ConfigText.TryParseFloat("NaN", 0f, 100f, out _));
		}

		[Fact]
		public void KeyWithModifiersIsRead()
		{
			Assert.True(ConfigText.TryParseKey("leftcontrol + U", out KeyCode mainKey, out KeyCode[] modifiers));
			Assert.Equal(KeyCode.U, mainKey);
			Assert.Equal(new[] { KeyCode.LeftControl }, modifiers);
		}

		[Fact]
		public void NoneOrBlankIsNoKey()
		{
			Assert.True(ConfigText.TryParseKey("None", out KeyCode mainKey, out KeyCode[] modifiers));
			Assert.Equal(KeyCode.None, mainKey);
			Assert.Empty(modifiers);
			Assert.True(ConfigText.TryParseKey("  ", out mainKey, out _));
			Assert.Equal(KeyCode.None, mainKey);
		}

		[Fact]
		public void NumbersAndUnknownNamesAreNotKeys()
		{
			Assert.False(ConfigText.TryParseKey("8", out _, out _));
			Assert.False(ConfigText.TryParseKey("Hyperspace", out _, out _));
			Assert.False(ConfigText.TryParseKey("LeftControl +", out _, out _));
		}

		[Fact]
		public void FormattedKeyReadsBack()
		{
			string text = ConfigText.FormatKey(KeyCode.U, new[] { KeyCode.LeftControl, KeyCode.LeftShift });
			Assert.Equal("LeftControl + LeftShift + U", text);
			Assert.True(ConfigText.TryParseKey(text, out KeyCode mainKey, out KeyCode[] modifiers));
			Assert.Equal(KeyCode.U, mainKey);
			Assert.Equal(new[] { KeyCode.LeftControl, KeyCode.LeftShift }, modifiers);
			Assert.Equal("None", ConfigText.FormatKey(KeyCode.None, new KeyCode[0]));
		}

		[Fact]
		public void NamesLoseWhatWouldBreakALine()
		{
			Assert.Equal("Torch two", ConfigText.Clean(" Torch\r\n#two "));
		}

		[Fact]
		public void BuiltFileReadsBack()
		{
			SortedDictionary<string, string> names = new SortedDictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
			{
				{ "piece_groundtorch_wood", "Standing wood torch" },
				{ "fire_pit", "Campfire" },
				{ "modded_fire", "" },
			};
			Dictionary<string, bool> lines = new Dictionary<string, bool>(System.StringComparer.OrdinalIgnoreCase)
			{
				{ "piece_groundtorch_wood", true },
				{ "fire_pit", false },
				{ "modded_fire", true },
			};
			string contents = FuelConfig.Build(false, "LeftControl + U", 12.5f, 0f, false, true, false, true, false, true, names, lines);
			Assert.DoesNotContain("\n", contents.Replace("\r\n", ""));
			Dictionary<string, string> values = Read(contents.Split(new[] { "\r\n" }, System.StringSplitOptions.None), out Dictionary<string, string> notes);
			Assert.Equal("false", values["Enabled"]);
			Assert.True(contents.IndexOf("Enabled =") < contents.IndexOf("Fuel Chest Key ="));
			Assert.Equal("LeftControl + U", values["Fuel Chest Key"]);
			Assert.Equal("12.5", values["Interval"]);
			Assert.Equal("0", values["Range"]);
			Assert.Equal("false", values["Fill Messages"]);
			Assert.Equal("true", values["Fill Effects"]);
			Assert.Equal("false", values["Refill Candles"]);
			Assert.Equal("true", values["Fill Shield Generators"]);
			Assert.Equal("false", values["Fill Ballistas"]);
			Assert.Equal("true", values["Fill Hot Tubs"]);
			Assert.Equal("false", values["fire_pit"]);
			Assert.Equal("Campfire", notes["fire_pit"]);
			Assert.Equal("true", values["modded_fire"]);
			Assert.False(notes.ContainsKey("modded_fire"));
			Assert.True(contents.IndexOf("Refill Candles =") < contents.IndexOf("fire_pit ="));
			Assert.True(contents.IndexOf("fire_pit =") < contents.IndexOf("piece_groundtorch_wood ="));
		}

		[Fact]
		public void LowerPeerKeepsACrossedClaimOnBothSides()
		{
			Assert.True(Fuel.FireClaims.KeepsClaim(5, 9));
			Assert.False(Fuel.FireClaims.KeepsClaim(9, 5));
		}
	}
}
