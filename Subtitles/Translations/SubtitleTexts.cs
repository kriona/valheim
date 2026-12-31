using System;
using System.Collections.Generic;
using System.Globalization;

namespace Subtitles
{
	/// <summary>
	/// Puts subtitles into words in the player's language, from the translation files and the game's own texts
	/// </summary>
	/// <remarks>
	/// A text comes from the first of these that has it: the language's translation file, the game's translation, the
	/// English file, and the game's English. The game falls back to English itself, so a text of its counts as a
	/// translation only when it differs from its English one
	/// </remarks>
	internal class SubtitleTexts
	{
		public const string NamePlace = "{name}";

		/// <summary>
		/// Where what a creature is doing goes in the text of CreatureAction
		/// </summary>
		private const string ActionPlace = "{action}";

		/// <summary>
		/// The token of the text for a creature doing what players do too
		/// </summary>
		private const string CreatureAction = "caption_creatureaction";

		/// <summary>
		/// What plain words start with where a token goes, for a mod that names its creature or sound without one
		/// </summary>
		public const string Plain = "=";

		/// <summary>
		/// What goes between the token of a text that holds {name} and the token of the name to put there, for a name made
		/// from another, like "Giant Wolf"
		/// </summary>
		public const string Around = "<";

		private readonly Dictionary<string, string> translated;
		private readonly Dictionary<string, string> english;
		private readonly Func<string, string> gameText;
		private readonly Func<string, string> gameEnglish;

		/// <summary>
		/// Creates the texts for a language
		/// </summary>
		/// <param name="translated">The language's texts by token, from its translation file</param>
		/// <param name="english">The English file's texts by token</param>
		/// <param name="gameText">Gets the game's text for a token, or null when it has none</param>
		/// <param name="gameEnglish">Gets the game's English text for a token, or null when the player's language is
		/// English</param>
		public SubtitleTexts(Dictionary<string, string> translated, Dictionary<string, string> english, Func<string, string> gameText, Func<string, string> gameEnglish)
		{
			this.translated = translated;
			this.english = english;
			this.gameText = gameText;
			this.gameEnglish = gameEnglish;
		}

		/// <summary>
		/// Puts a subtitle into words
		/// </summary>
		/// <param name="name">The token of who or what made the sound, or null when the phrase stands alone</param>
		/// <param name="phrase">The token of what it's doing, or of the whole subtitle</param>
		/// <returns>The subtitle, starting with a capital, or null when there's no text for it</returns>
		public string Compose(string name, string phrase)
		{
			string pattern = Find(phrase);
			if (name != null && phrase.StartsWith(Plain))
			{
				pattern = NamePlace + " " + pattern;
			}
			string nameText = ((name == null) ? "" : Find(name));
			if (nameText == null)
			{
				return(null);
			}
			if (pattern == null)
			{
				return((nameText.Length > 0) ? Capitalize(nameText) : null);
			}
			string text = pattern.Replace(NamePlace, nameText).Trim();
			return((text.Length > 0) ? Capitalize(text) : null);
		}

		/// <summary>
		/// Puts a subtitle for a creature doing what players do too into words, like "Skeleton: bow firing"
		/// </summary>
		/// <param name="creature">The token of the creature's name</param>
		/// <param name="name">The token of what it's using, or null when the phrase stands alone</param>
		/// <param name="phrase">The token of what it's doing</param>
		/// <returns>The subtitle, starting with a capital, or null when there's no text for what it's doing</returns>
		public string ComposeFor(string creature, string name, string phrase)
		{
			string action = Compose(name, phrase);
			string creatureText = Find(creature);
			string pattern = Find(CreatureAction);
			if (action == null || string.IsNullOrEmpty(creatureText) || pattern == null)
			{
				return(action);
			}
			// Other languages can have a capital there, as German has for its nouns
			if (gameEnglish == null)
			{
				action = char.ToLower(action[0], CultureInfo.InvariantCulture) + action.Substring(1);
			}
			return(Capitalize(pattern.Replace(NamePlace, creatureText).Replace(ActionPlace, action)));
		}

		/// <summary>
		/// Finds a token's text
		/// </summary>
		/// <param name="token">The token, without its $</param>
		/// <returns>The text, holding {name} where a phrase takes a name, or null when there's none</returns>
		private string Find(string token)
		{
			if (token.StartsWith(Plain))
			{
				return(token.Substring(Plain.Length));
			}
			int around = token.IndexOf(Around);
			if (around >= 0)
			{
				string pattern = Find(token.Substring(0, around));
				string inside = Find(token.Substring(around + Around.Length));
				return((string.IsNullOrEmpty(inside) || pattern == null) ? inside : pattern.Replace(NamePlace, inside));
			}
			if (translated.TryGetValue(token, out string text))
			{
				return(text);
			}
			string game = gameText(token);
			if (!english.TryGetValue(token, out string englishText))
			{
				// The game's phrases go after the name, and it's only its phrases that start with a small letter
				return((game != null && game.Length > 0 && char.IsLower(game[0])) ? NamePlace + " " + game : game);
			}
			bool takesName = englishText.Contains(NamePlace);
			string englishWords = englishText.Replace(NamePlace, "").Trim();
			if (string.IsNullOrEmpty(game) || !IsTranslation(token, game, englishWords))
			{
				return(englishText);
			}
			return(takesName ? NamePlace + " " + game : game);
		}

		/// <summary>
		/// Checks whether the game's text for a token is in the player's language rather than its English
		/// </summary>
		/// <remarks>
		/// Looking up the game's English reads through all of its texts, so it's left for the few whose wording differs
		/// from the English file's
		/// </remarks>
		/// <param name="token">The token, without its $</param>
		/// <param name="game">The game's text</param>
		/// <param name="englishWords">The English file's text, without {name}</param>
		/// <returns>True when it's a translation</returns>
		private bool IsTranslation(string token, string game, string englishWords)
		{
			return(gameEnglish != null && !string.Equals(game, englishWords, StringComparison.OrdinalIgnoreCase) && game.Trim() != gameEnglish(token)?.Trim());
		}

		/// <summary>
		/// Starts a text with a capital
		/// </summary>
		/// <param name="text">The text, not empty</param>
		/// <returns>The text with its first letter a capital</returns>
		private static string Capitalize(string text)
		{
			return(char.ToUpper(text[0], CultureInfo.InvariantCulture) + text.Substring(1));
		}
	}
}
