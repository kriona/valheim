using Xunit;

namespace Kriona.Vikings.Tests
{
	/// <summary>
	/// Tests writing the player's own Enabled into their BepInEx config file without touching the rest of it
	/// </summary>
	public class JoinSwitchTests
	{
		private const string File = "## Settings file was created by plugin Viking Villages v1.0.0\r\n\r\n[0 - Mod]\r\n\r\n## false turns off everything the mod does\r\n# Setting type: Boolean\r\n# Default value: true\r\nEnabled = false\r\n\r\n[Controls]\r\n\r\nEnabled = false\r\n";

		[Fact]
		public void ChangesOnlyTheSectionsLine()
		{
			string updated = JoinSwitch.SetValue(File, "0 - Mod", "Enabled", "true");
			Assert.Equal(File.Replace("[0 - Mod]\r\n\r\n## false turns off everything the mod does\r\n# Setting type: Boolean\r\n# Default value: true\r\nEnabled = false", "[0 - Mod]\r\n\r\n## false turns off everything the mod does\r\n# Setting type: Boolean\r\n# Default value: true\r\nEnabled = true"), updated);
			Assert.EndsWith("[Controls]\r\n\r\nEnabled = false\r\n", updated);
		}

		[Fact]
		public void KeepsLineFeedEndings()
		{
			string text = "[0 - Mod]\nEnabled = true\n";
			Assert.Equal("[0 - Mod]\nEnabled = false\n", JoinSwitch.SetValue(text, "0 - Mod", "Enabled", "false"));
		}

		[Fact]
		public void AddsTheSettingToItsSection()
		{
			string text = "[0 - Mod]\n\n[Controls]\nKey = U\n";
			Assert.Equal("[0 - Mod]\nEnabled = true\n\n[Controls]\nKey = U\n", JoinSwitch.SetValue(text, "0 - Mod", "Enabled", "true"));
		}

		[Fact]
		public void AddsTheSectionAtTheTop()
		{
			string text = "[Controls]\nKey = U\n";
			Assert.Equal("[0 - Mod]\nEnabled = true\n\n[Controls]\nKey = U\n", JoinSwitch.SetValue(text, "0 - Mod", "Enabled", "true"));
		}

		[Fact]
		public void SkipsCommentsThatLookLikeTheSetting()
		{
			string text = "[0 - Mod]\n# Enabled = true\nEnabled = true\n";
			Assert.Equal("[0 - Mod]\n# Enabled = true\nEnabled = false\n", JoinSwitch.SetValue(text, "0 - Mod", "Enabled", "false"));
		}
	}
}
