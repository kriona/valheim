using System.Collections.Generic;

namespace Subtitles.Tests
{
	/// <summary>
	/// Tests reading Sounds.txt's lines and putting subtitles into words from the translation files and the game's texts
	/// </summary>
	public class SubtitleTextsTests
	{
		private static readonly Dictionary<string, string> none = new Dictionary<string, string>();

		private static readonly Dictionary<string, string> english = TextLines.Parse("caption_howling = {name} howling\ncaption_ruminating = {name} chewing\ncaption_treefall = Tree falling\ncaption_roaring = {name} roaring");

		private static readonly Dictionary<string, string> gameEnglish = new Dictionary<string, string>
		{
			{ "enemy_wolf", "Wolf" },
			{ "caption_howling", "howling" },
			{ "caption_ruminating", "ruminating" },
			{ "caption_treefall", "Tree falling" },
			{ "caption_modded", "humming" }
		};

		/// <summary>
		/// Looks a text up as the game does, giving null when it has none
		/// </summary>
		/// <param name="token">The token</param>
		/// <returns>The game's English text</returns>
		private static string Game(string token)
		{
			return(gameEnglish.TryGetValue(token, out string text) ? text : null);
		}

		[Fact]
		public void ReadsLinesAndSkipsComments()
		{
			Dictionary<string, string> lines = TextLines.Parse("\uFEFF# a = b\r\nkey = one = two\r\n\r\nempty =\r\n = nothing\r\nother=x");
			Assert.Equal(2, lines.Count);
			Assert.Equal("one = two", lines["KEY"]);
			Assert.Equal("x", lines["other"]);
		}

		[Fact]
		public void JoinsNameAndPhrase()
		{
			SubtitleTexts texts = new SubtitleTexts(none, english, Game, null);
			Assert.Equal("Wolf howling", texts.Compose("enemy_wolf", "caption_howling"));
			Assert.Equal("Tree falling", texts.Compose(null, "caption_treefall"));
		}

		[Fact]
		public void APhraseWithoutANameStartsWithACapital()
		{
			Assert.Equal("Howling", new SubtitleTexts(none, english, Game, null).Compose(null, "caption_howling"));
		}

		[Fact]
		public void TheEnglishFileGoesBeforeTheGamesEnglishInAnyLanguage()
		{
			Assert.Equal("Wolf chewing", new SubtitleTexts(none, english, Game, null).Compose("enemy_wolf", "caption_ruminating"));
			Assert.Equal("Wolf chewing", new SubtitleTexts(none, english, Game, Game).Compose("enemy_wolf", "caption_ruminating"));
		}

		[Fact]
		public void ATranslationSetsTheWordOrder()
		{
			Dictionary<string, string> translated = TextLines.Parse("caption_howling = Geheul: {name}");
			Assert.Equal("Geheul: Wolf", new SubtitleTexts(translated, english, Game, Game).Compose("enemy_wolf", "caption_howling"));
		}

		[Fact]
		public void TheGamesTranslationGoesBeforeTheEnglishFile()
		{
			SubtitleTexts texts = new SubtitleTexts(none, english, (string token) => ((token == "caption_howling") ? "heult" : Game(token)), Game);
			Assert.Equal("Wolf heult", texts.Compose("enemy_wolf", "caption_howling"));
		}

		[Fact]
		public void AnotherModsPhraseGoesAfterTheName()
		{
			Assert.Equal("Wolf humming", new SubtitleTexts(none, english, Game, null).Compose("enemy_wolf", "caption_modded"));
		}

		[Fact]
		public void ShowsOnlyTheNameWithoutAPhraseAndNothingWithoutAName()
		{
			SubtitleTexts texts = new SubtitleTexts(none, english, Game, null);
			Assert.Equal("Wolf", texts.Compose("enemy_wolf", "caption_missing"));
			Assert.Null(texts.Compose("enemy_missing", "caption_howling"));
			Assert.Null(texts.Compose(null, "caption_missing"));
		}

		[Theory]
		[InlineData("German", "German")]
		[InlineData("Chinese", "Chinese")]
		[InlineData("Chinese_Trad", "Traditional Chinese")]
		[InlineData("Portuguese_Brazilian", "Brazilian Portuguese")]
		[InlineData("Portuguese_European", "European Portuguese")]
		public void NamesLanguagesInEnglish(string language, string name)
		{
			Assert.Equal(name, TranslationFiles.LanguageName(language));
		}

		[Fact]
		public void HiddenSubtitlesIgnoreCaseAndSpaces()
		{
			HashSet<string> hidden = Settings.ParseHidden(" Distant thunder, ,raven flapping");
			Assert.Equal(2, hidden.Count);
			Assert.Contains("distant Thunder", hidden);
			Assert.Contains("Raven flapping", hidden);
		}
	}
}
