using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Reads the game's own texts in a language other than the one the game is in
	/// </summary>
	internal static class GameTexts
	{
		/// <summary>
		/// Reads all of the game's texts in a language
		/// </summary>
		/// <param name="language">The language as the game names it</param>
		/// <returns>The texts by token, in English where the game has no translation, or empty when the game doesn't have
		/// the language</returns>
		public static Dictionary<string, string> Read(string language)
		{
			Localization localization = Localization.instance;
			Dictionary<string, string> texts = new Dictionary<string, string>();
			foreach (TextAsset file in Localization.m_localizationSettings.Localizations)
			{
				if (file != null)
				{
					AddRows(texts, localization.DoQuoteLineSplit(new StringReader(file.text)), language);
				}
			}
			return(texts);
		}

		/// <summary>
		/// Adds a language's texts from the rows of one of the game's files, replacing those of earlier files as the game
		/// does
		/// </summary>
		/// <param name="texts">The texts by token, to add to</param>
		/// <param name="rows">The file's rows - the languages, then a token and its text in each language per row</param>
		/// <param name="language">The language as the game names it</param>
		internal static void AddRows(Dictionary<string, string> texts, List<List<string>> rows, string language)
		{
			int column = rows[0].FindIndex((string name) => name.Trim() == language);
			if (column < 1)
			{
				return;
			}
			for (int i = 1; i < rows.Count; i++)
			{
				List<string> row = rows[i];
				if (row.Count <= column || row[0].Length == 0 || row[0].StartsWith("//"))
				{
					continue;
				}
				string text = row[column].Trim();
				texts[row[0]] = ((text.Length > 0) ? text : row[1].Trim());
			}
		}
	}
}
