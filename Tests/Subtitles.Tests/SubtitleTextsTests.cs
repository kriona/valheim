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
		public void TheLastOfTwoLinesWithAKeyWins()
		{
			Assert.Equal("second", Assert.Single(TextLines.Parse("key = first\nKEY = second")).Value);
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
		public void SaysWhichCreatureUsesAPlayersWeapon()
		{
			Dictionary<string, string> words = TextLines.Parse("caption_firing = {name} firing\ncaption_creatureaction = {name}: {action}\ncaption_bow = Bow\nenemy_skeleton = Skeleton");
			Assert.Equal("Skeleton: bow firing", new SubtitleTexts(none, words, Game, null).ComposeFor("enemy_skeleton", "caption_bow", "caption_firing"));
			Assert.Equal("Bow firing", new SubtitleTexts(none, words, Game, null).ComposeFor("enemy_missing", "caption_bow", "caption_firing"));
			Assert.Null(new SubtitleTexts(none, words, Game, null).ComposeFor("enemy_skeleton", "enemy_missing", "caption_firing"));
			Dictionary<string, string> translated = TextLines.Parse("caption_firing = {name} schießt\ncaption_bow = Bogen\nenemy_skeleton = Skelett");
			Assert.Equal("Skelett: Bogen schießt", new SubtitleTexts(translated, words, Game, Game).ComposeFor("enemy_skeleton", "caption_bow", "caption_firing"));
		}

		[Fact]
		public void PutsANameInAnother()
		{
			Dictionary<string, string> words = TextLines.Parse("caption_howling = {name} howling\nmy_giant = Giant {name}");
			SubtitleTexts texts = new SubtitleTexts(none, words, Game, null);
			Assert.Equal("Giant Wolf howling", texts.Compose("my_giant" + SubtitleTexts.Around + "enemy_wolf", "caption_howling"));
			Assert.Equal("Giant My Troll howling", texts.Compose("my_giant" + SubtitleTexts.Around + SubtitleTexts.Plain + "My Troll", "caption_howling"));
			Assert.Equal("Wolf howling", texts.Compose("my_missing" + SubtitleTexts.Around + "enemy_wolf", "caption_howling"));
			Assert.Null(texts.Compose("my_giant" + SubtitleTexts.Around + "enemy_missing", "caption_howling"));
			Assert.Equal("A<b howling", texts.Compose(SubtitleTexts.Plain + "a<b", "caption_howling"));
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
		public void ListsEnglishFirstThenEachTranslation()
		{
			List<string> languages = TranslationFiles.Languages();
			Assert.Equal("English", languages[0]);
			foreach (string language in languages.GetRange(1, languages.Count - 1))
			{
				Assert.NotEqual("", TranslationFiles.ReadEmbedded("Translations/" + language + ".po"));
			}
		}

		[Fact]
		public void ReadsALanguagesColumnOfTheGamesTexts()
		{
			List<List<string>> rows = new List<List<string>>
			{
				new List<string> { "", "English", "Swedish", "German\r" },
				new List<string> { "enemy_wolf", "Wolf", "Varg", "Der Wolf\r" },
				new List<string> { "enemy_troll", "Troll", "Troll", "\r" },
				new List<string> { "//comment", "a", "b", "c" },
				new List<string> { "enemy_short", "Short" },
				new List<string> { "" }
			};
			Dictionary<string, string> texts = new Dictionary<string, string> { { "enemy_wolf", "earlier" } };
			GameTexts.AddRows(texts, rows, "German");
			Assert.Equal(2, texts.Count);
			Assert.Equal("Der Wolf", texts["enemy_wolf"]);
			Assert.Equal("Troll", texts["enemy_troll"]);
			Dictionary<string, string> unknown = new Dictionary<string, string>();
			GameTexts.AddRows(unknown, rows, "Klingon");
			Assert.Empty(unknown);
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
