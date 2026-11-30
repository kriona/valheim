using System.IO;
using Xunit;

namespace TweakStats.Tests
{
	/// <summary>
	/// Tests how the config file's Enabled setting is read and written
	/// </summary>
	public class EnabledSettingTests
	{
		/// <summary>
		/// Reads the default config file out of the plugin
		/// </summary>
		/// <returns>The file's contents</returns>
		private static string DefaultConfig()
		{
			using (Stream stream = typeof(TweakFile).Assembly.GetManifestResourceStream("DefaultConfig.cfg"))
			using (StreamReader reader = new StreamReader(stream))
			{
				return(reader.ReadToEnd());
			}
		}

		/// <summary>
		/// A file without Enabled has the mod on
		/// </summary>
		[Fact]
		public void IsOnWithoutTheSetting()
		{
			TweakFile file = TweakFile.Parse("[SwordIron]\nweight = 1\n");
			Assert.True(file.Enabled);
			Assert.Empty(file.Problems);
		}

		/// <summary>
		/// Enabled is read from [Settings] without case, and an unknown value is a problem that leaves the mod on
		/// </summary>
		[Fact]
		public void ReadsTheSetting()
		{
			Assert.False(TweakFile.Parse("[Settings]\nenabled = FALSE\n").Enabled);
			Assert.True(TweakFile.Parse("[Settings]\nEnabled = true  # on\n").Enabled);
			TweakFile wrong = TweakFile.Parse("[Settings]\nEnabled = off\n");
			Assert.True(wrong.Enabled);
			Assert.Single(wrong.Problems);
		}

		/// <summary>
		/// The default config has Enabled on in a [Settings] section before anything else, and no problems
		/// </summary>
		[Fact]
		public void DefaultConfigStartsWithEnabled()
		{
			string text = DefaultConfig();
			TweakFile file = TweakFile.Parse(text);
			Assert.True(file.Enabled);
			Assert.Empty(file.Problems);
			Assert.Equal(text.IndexOf("\n[") + 1, text.IndexOf("[Settings]\nEnabled = true"));
			Assert.False(TweakFile.Parse(TweakFile.SetEnabled(text, false)).Enabled);
		}

		/// <summary>
		/// Changing Enabled keeps the spacing and comment of its line and every other line
		/// </summary>
		[Fact]
		public void ChangesTheValueInPlace()
		{
			string text = "# Tweak Stats\n\n[Settings]\nEnabled =  true   # on or off\nrequireMod = auto\n\n[SwordIron]\nweight = 1\n";
			string expected = "# Tweak Stats\n\n[Settings]\nEnabled =  false   # on or off\nrequireMod = auto\n\n[SwordIron]\nweight = 1\n";
			Assert.Equal(expected, TweakFile.SetEnabled(text, false));
			Assert.Equal(text, TweakFile.SetEnabled(expected, true));
		}

		/// <summary>
		/// An Enabled line outside [Settings] or commented out isn't the setting, so one is added
		/// </summary>
		[Fact]
		public void LeavesEnabledOutsideSettingsAlone()
		{
			string text = "#Enabled = true\n[SwordIron]\nEnabled = true\n";
			string updated = TweakFile.SetEnabled(text, false);
			Assert.Contains("[SwordIron]\nEnabled = true\n", updated);
			Assert.False(TweakFile.Parse(updated).Enabled);
		}

		/// <summary>
		/// Without Enabled, the line goes under the first [Settings] header
		/// </summary>
		[Fact]
		public void AddsUnderTheSettingsHeader()
		{
			string text = "[SwordIron]\nweight = 1\n[Settings]\nrequireMod = true\n";
			string updated = TweakFile.SetEnabled(text, false);
			Assert.StartsWith("[SwordIron]\nweight = 1\n[Settings]\nEnabled = false  # " + TweakFile.EnabledNote + "\nrequireMod = true\n", updated);
			Assert.False(TweakFile.Parse(updated).Enabled);
		}

		/// <summary>
		/// Without a [Settings] section, one is added after the comments at the top of the file
		/// </summary>
		[Fact]
		public void AddsASettingsSectionAfterTheHeaderComments()
		{
			string text = "# Tweak Stats\n# notes\n[SwordIron]\nweight = 1\n";
			string expected = "# Tweak Stats\n# notes\n\n[Settings]\nEnabled = false  # " + TweakFile.EnabledNote + "\n\n[SwordIron]\nweight = 1\n";
			Assert.Equal(expected, TweakFile.SetEnabled(text, false));
		}

		/// <summary>
		/// An empty file, or one holding only comments, gets a [Settings] section with Enabled
		/// </summary>
		[Fact]
		public void AddsToAnEmptyOrCommentOnlyFile()
		{
			Assert.Equal("[Settings]\nEnabled = true  # " + TweakFile.EnabledNote + "\n", TweakFile.SetEnabled("", true));
			Assert.Equal("# a\n\n[Settings]\nEnabled = true  # " + TweakFile.EnabledNote + "\n", TweakFile.SetEnabled("# a", true));
		}

		/// <summary>
		/// A file with CRLF line endings keeps them, including on the lines added
		/// </summary>
		[Fact]
		public void KeepsCrlfLineEndings()
		{
			string added = TweakFile.SetEnabled("# Tweak Stats\r\n[SwordIron]\r\nweight = 1\r\n", false);
			Assert.DoesNotContain("\n", added.Replace("\r\n", ""));
			Assert.False(TweakFile.Parse(added).Enabled);
			string changed = TweakFile.SetEnabled("[Settings]\r\nEnabled = true\r\n", false);
			Assert.Equal("[Settings]\r\nEnabled = false\r\n", changed);
		}
	}
}
