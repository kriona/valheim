using Xunit;

namespace LightColor.Tests
{
	/// <summary>
	/// Tests how a light's setting is shown after its key in the hover text
	/// </summary>
	public class HoverSettingTests
	{
		/// <summary>
		/// Checks that a setting shows in ()s as plain text, trimmed, and that a light with none shows nothing
		/// </summary>
		[Fact]
		public void ShowsTheSettingInParentheses()
		{
			Assert.Equal(" (<noparse>blue 150%</noparse>)", HudUpdateCrosshairPatch.SettingNote("blue 150%"));
			Assert.Equal(" (<noparse>200%</noparse>)", HudUpdateCrosshairPatch.SettingNote("  200% "));
			Assert.Equal("", HudUpdateCrosshairPatch.SettingNote(""));
			Assert.Equal("", HudUpdateCrosshairPatch.SettingNote("   "));
			Assert.Equal("", HudUpdateCrosshairPatch.SettingNote(null));
		}

		/// <summary>
		/// Checks that a setting can't end the plain text early and have the rest read as formatting
		/// </summary>
		[Fact]
		public void KeepsTheSettingPlainText()
		{
			Assert.Equal(" (<noparse>red<b></noparse>)", HudUpdateCrosshairPatch.SettingNote("red</noparse><b>"));
		}
	}
}
