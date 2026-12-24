using System;
using System.Collections.Generic;
using System.IO;

namespace Subtitles
{
	/// <summary>
	/// Loads the subtitles' words for the game's language from the translation files embedded in the plugin and
	/// those of other mods
	/// </summary>
	internal class TranslationFiles : IDisposable
	{
		/// <summary>
		/// The template translations are made from, which holds the English texts
		/// </summary>
		internal const string Template = "Translations/Subtitles.pot";

		private const string English = "English";

		private const string ModTemplate = "Subtitles.pot";

		/// <summary>
		/// The English names of the languages whose names in the game aren't plain words
		/// </summary>
		private static readonly Dictionary<string, string> languageNames = new Dictionary<string, string>
		{
			{ "Chinese_Trad", "Traditional Chinese" },
			{ "Portuguese_Brazilian", "Brazilian Portuguese" },
			{ "Portuguese_European", "European Portuguese" }
		};

		private readonly Action changed;
		private IReadOnlyList<ModFile> modFiles = new ModFile[0];
		private SubtitleTexts texts;

		/// <summary>
		/// The English name of the game's language when the plugin has no translation for it, or null when it has one
		/// </summary>
		public string UnsupportedLanguage
		{
			get
			{
				string language = Localization.instance.GetSelectedLanguage();
				bool supported = (language == English || ReadTranslated(language).Count > 0);
				return(supported ? null : LanguageName(language));
			}
		}

		/// <summary>
		/// The words in the game's language, loaded the first time they're needed, since the game sets up its languages
		/// after plugins load
		/// </summary>
		public SubtitleTexts Texts
		{
			get
			{
				if (texts == null)
				{
					texts = Load();
				}
				return(texts);
			}
		}

		/// <summary>
		/// Starts following the game's language
		/// </summary>
		/// <param name="changed">Called when the language changes</param>
		public TranslationFiles(Action changed)
		{
			this.changed = changed;
			Localization.OnLanguageChange += OnLanguageChange;
		}

		/// <summary>
		/// Adds other mods' texts
		/// </summary>
		/// <param name="files">The mods' files</param>
		public void AddMods(IReadOnlyList<ModFile> files)
		{
			modFiles = files;
			OnLanguageChange();
		}

		/// <summary>
		/// Adds the texts of mods' files for the tokens that have none yet
		/// </summary>
		/// <param name="texts">The texts by token, to add to</param>
		/// <param name="files">The mods' files</param>
		/// <param name="name">The name of the files to read</param>
		/// <param name="read">Reads a file's texts by token</param>
		internal static void AddMissing(Dictionary<string, string> texts, IEnumerable<ModFile> files, string name, Func<string, Dictionary<string, string>> read)
		{
			foreach (ModFile file in files)
			{
				if (!string.Equals(file.Name, name, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				foreach (KeyValuePair<string, string> text in read(file.Contents))
				{
					texts.TryAdd(text.Key, text.Value);
				}
			}
		}

		/// <summary>
		/// Stops following the game's language
		/// </summary>
		public void Dispose()
		{
			Localization.OnLanguageChange -= OnLanguageChange;
		}

		/// <summary>
		/// Reads a text file embedded in the plugin
		/// </summary>
		/// <param name="name">The file's name, like Translations/German.po</param>
		/// <returns>Its contents, or an empty string when the plugin has no such file</returns>
		internal static string ReadEmbedded(string name)
		{
			using (Stream stream = typeof(TranslationFiles).Assembly.GetManifestResourceStream(name))
			{
				if (stream == null)
				{
					return("");
				}
				using (StreamReader reader = new StreamReader(stream))
				{
					return(reader.ReadToEnd());
				}
			}
		}

		/// <summary>
		/// Gets a language's name in English
		/// </summary>
		/// <param name="language">The language as the game names it, like German or Portuguese_Brazilian</param>
		/// <returns>The name, like German or Brazilian Portuguese</returns>
		internal static string LanguageName(string language)
		{
			return(languageNames.TryGetValue(language, out string name) ? name : language);
		}

		/// <summary>
		/// Reads the plugin's own translation for a language
		/// </summary>
		/// <param name="language">The language as the game names it</param>
		/// <returns>The translations by token, empty when the plugin has none for the language</returns>
		private static Dictionary<string, string> ReadTranslated(string language)
		{
			return(PoFile.ReadTranslations(ReadEmbedded("Translations/" + language + ".po")));
		}

		/// <summary>
		/// Drops the words of the language the game was in, so the next subtitle loads the new one's
		/// </summary>
		private void OnLanguageChange()
		{
			texts = null;
			changed();
		}

		/// <summary>
		/// Loads the words in the game's language
		/// </summary>
		/// <returns>The words, in English where the language has no translation</returns>
		private SubtitleTexts Load()
		{
			string language = Localization.instance.GetSelectedLanguage();
			Dictionary<string, string> translated = ReadTranslated(language);
			Dictionary<string, string> english = PoFile.ReadEnglish(ReadEmbedded(Template));
			AddMissing(translated, modFiles, language + ".po", PoFile.ReadTranslations);
			AddMissing(english, modFiles, ModTemplate, PoFile.ReadEnglish);
			Func<string, string> gameEnglish = null;
			if (language != English)
			{
				gameEnglish = (string token) => Localization.instance.TranslateSingleId(token, English);
			}
			return(new SubtitleTexts(translated, english, GameText, gameEnglish));
		}

		/// <summary>
		/// Gets the game's text for a token in its language, which is its English one when it has no translation
		/// </summary>
		/// <param name="token">The token, without its $</param>
		/// <returns>The text, or null when the game has none</returns>
		private static string GameText(string token)
		{
			string text = Localization.instance.Localize("$" + token);
			return((text == "[" + token + "]") ? null : text);
		}
	}
}
