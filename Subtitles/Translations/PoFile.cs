using System;
using System.Collections.Generic;
using System.Text;

namespace Subtitles
{
	/// <summary>
	/// Reads gettext PO files, the format of the subtitles' translations and of the template they're made from
	/// </summary>
	/// <remarks>
	/// Each entry holds the token in its msgctxt, the English text in its msgid and the translation in its msgstr
	/// </remarks>
	internal static class PoFile
	{
		private const string Context = "msgctxt";
		private const string Source = "msgid";
		private const string Translation = "msgstr";

		/// <summary>
		/// Reads the translated texts, leaving out empty ones and those marked fuzzy, which need another look
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <returns>The translations by token, ignoring case</returns>
		public static Dictionary<string, string> ReadTranslations(string contents)
		{
			return(Read(contents, Translation, true));
		}

		/// <summary>
		/// Reads the English texts
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <returns>The English texts by token, ignoring case</returns>
		public static Dictionary<string, string> ReadEnglish(string contents)
		{
			return(Read(contents, Source, false));
		}

		/// <summary>
		/// Reads one of the texts of every entry that has a token
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <param name="wanted">The keyword of the text to read</param>
		/// <param name="skipFuzzy">Whether to leave out entries marked fuzzy</param>
		/// <returns>The texts by token, ignoring case</returns>
		private static Dictionary<string, string> Read(string contents, string wanted, bool skipFuzzy)
		{
			Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, string> entry = new Dictionary<string, string>();
			string keyword = null;
			bool fuzzy = false;
			foreach (string rawLine in contents.Split('\n'))
			{
				string line = rawLine.Trim().TrimStart('\uFEFF');
				bool startsEntry = (line.StartsWith("#") || line.StartsWith(Context) || line.StartsWith(Source));
				if (startsEntry && entry.ContainsKey(Translation))
				{
					Add(texts, entry, wanted, fuzzy && skipFuzzy);
					entry.Clear();
					keyword = null;
					fuzzy = false;
				}
				if (line.StartsWith("#"))
				{
					fuzzy |= (line.StartsWith("#,") && line.Contains("fuzzy"));
					continue;
				}
				int quote = line.IndexOf('"');
				int end = line.LastIndexOf('"');
				if (end <= quote)
				{
					continue;
				}
				if (quote > 0)
				{
					keyword = line.Substring(0, quote).Trim();
					entry[keyword] = "";
				}
				if (keyword != null)
				{
					entry[keyword] += Unescape(line.Substring(quote + 1, end - quote - 1));
				}
			}
			Add(texts, entry, wanted, fuzzy && skipFuzzy);
			return(texts);
		}

		/// <summary>
		/// Adds an entry's text, unless it's empty or the entry has no token, like the file's header
		/// </summary>
		/// <param name="texts">The texts by token</param>
		/// <param name="entry">The entry's texts by keyword</param>
		/// <param name="wanted">The keyword of the text to add</param>
		/// <param name="skip">Whether to leave the entry out</param>
		private static void Add(Dictionary<string, string> texts, Dictionary<string, string> entry, string wanted, bool skip)
		{
			if (!skip && entry.TryGetValue(Context, out string token) && entry.TryGetValue(wanted, out string text) && text.Trim().Length > 0)
			{
				texts[token] = text.Trim();
			}
		}

		/// <summary>
		/// Turns the escapes in a quoted text into the characters they stand for
		/// </summary>
		/// <param name="text">The text between the quotes</param>
		/// <returns>The text itself</returns>
		private static string Unescape(string text)
		{
			StringBuilder result = new StringBuilder(text.Length);
			for (int i = 0; i < text.Length; i++)
			{
				char letter = text[i];
				if (letter == '\\' && i + 1 < text.Length)
				{
					i++;
					letter = ((text[i] == 'n') ? '\n' : ((text[i] == 't') ? '\t' : text[i]));
				}
				result.Append(letter);
			}
			return(result.ToString());
		}
	}
}
