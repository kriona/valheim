using System.Collections.Generic;
using System.Text;

namespace CraftingSearch.Search
{
	/// <summary>
	/// Matches a recipe's names against the search text the way the game's build menu matches pieces
	/// (BuildUi.UpdateSearch) - ignoring case and spaces, and finding the text anywhere in a name
	/// </summary>
	internal static class RecipeFilter
	{
		/// <summary>
		/// Puts text in the form it's compared in - lower case, with its whitespace taken out
		/// </summary>
		/// <param name="text">The text, or null</param>
		/// <returns>The text to compare, empty for null</returns>
		public static string Normalize(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return("");
			}
			StringBuilder builder = new StringBuilder(text.Length);
			foreach (char c in text)
			{
				if (!char.IsWhiteSpace(c))
				{
					builder.Append(char.ToLowerInvariant(c));
				}
			}
			return(builder.ToString());
		}

		/// <summary>
		/// Checks whether any of a recipe's names holds the search text
		/// </summary>
		/// <param name="term">The search text, already normalized - empty matches every recipe</param>
		/// <param name="names">The recipe's localized names - the item it makes, and its materials when those are
		/// searched too</param>
		/// <returns>True when one does</returns>
		public static bool Matches(string term, IEnumerable<string> names)
		{
			if (term.Length == 0)
			{
				return(true);
			}
			foreach (string name in names)
			{
				if (Normalize(name).Contains(term))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
