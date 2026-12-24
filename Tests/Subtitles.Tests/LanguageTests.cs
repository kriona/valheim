namespace Subtitles.Tests
{
	/// <summary>
	/// Tests which languages count as supported and how the option in the game's settings warns about one that isn't
	/// </summary>
	public class LanguageTests
	{
		[Fact]
		public void EveryLanguageOfferedIsSupported()
		{
			foreach (string language in TranslationFiles.Languages())
			{
				Assert.Null(TranslationFiles.Unsupported(language));
			}
		}

		[Fact]
		public void ALanguageWithoutATranslationIsNamed()
		{
			Assert.Equal("Klingon", TranslationFiles.Unsupported("Klingon"));
		}

		[Fact]
		public void TheOptionWarnsOnlyAboutAnUnsupportedLanguage()
		{
			Assert.Equal("Subtitles", MenuToggles.Label("Subtitles", null));
			Assert.Equal("Subtitles\n<size=85%>(English - German is not supported)</size>", MenuToggles.Label("Subtitles", "German"));
		}
	}
}
