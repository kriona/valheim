using System;
using System.Collections.Generic;

namespace RecentLogins.Settings
{
	/// <summary>
	/// The colors given to names on the login cards in the config file's Name Colors section, one
	/// "Color = Name RRGGBB" line each - a name matches a character, a world or a server, whatever its case
	/// </summary>
	/// <remarks>
	/// Every line has the same key, so any name can go in the file - BepInEx reads the file first and refuses a key
	/// with a quote, a bracket, a backslash or an =. BepInEx keeps only one value for a key, so the lines are read here.
	/// A later line for the same name wins
	/// </remarks>
	internal class NameColors
	{
		public const string Section = "Name Colors";
		public const string Key = "Color";

		/// <summary>
		/// No colors
		/// </summary>
		public static readonly NameColors None = new NameColors();

		/// <summary>
		/// The section written into a config file that doesn't have one
		/// </summary>
		public static readonly string[] DefaultLines =
		{
			"[" + Section + "]",
			"",
			"## Colors for names on the login cards, one line each: Color = Name RRGGBB",
			"## The name is a character's, a world's or a server's, whatever its case",
			"## The color is in hex, with or without a #, and can end with two more digits for its alpha",
			"# " + Key + " = Kriona #00FF00",
			"# " + Key + " = Alice's World #FFFFFF",
		};

		/// <summary>
		/// The color of each name, as #RRGGBB or #RRGGBBAA
		/// </summary>
		private readonly Dictionary<string, string> colors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Reads the Color lines of a config file's Name Colors section
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="problems">Gets a message for each Color line that can't be read</param>
		/// <returns>The colors</returns>
		public static NameColors Parse(IList<string> lines, List<string> problems)
		{
			NameColors result = new NameColors();
			string section = "";
			for (int i = 0; i < lines.Count; i++)
			{
				if (SettingLines.IsHeader(lines[i], out string header))
				{
					section = header;
					continue;
				}
				if (!string.Equals(section, Section, StringComparison.OrdinalIgnoreCase) || !SettingLines.Split(lines[i], out string key, out string value) || !string.Equals(key, Key, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (!result.Add(value))
				{
					problems.Add("Line " + (i + 1) + " needs a name, then a color like #00FF00: " + lines[i].Trim());
				}
			}
			return(result);
		}

		/// <summary>
		/// Adds a name's color from a Color line's value - the name, then the color after the last space
		/// </summary>
		/// <param name="value">The line's value, trimmed</param>
		/// <returns>Whether the value has a name and a color</returns>
		private bool Add(string value)
		{
			int space = value.LastIndexOfAny(new[] { ' ', '\t' });
			if (space < 0)
			{
				return(false);
			}
			string color = ReadColor(value.Substring(space + 1));
			if (color == null)
			{
				return(false);
			}
			colors[value.Substring(0, space).Trim()] = color;
			return(true);
		}

		/// <summary>
		/// Reads a color in hex - six digits, or eight with its alpha, with or without a # in front
		/// </summary>
		/// <param name="text">The color's text</param>
		/// <returns>The color as rich text takes it, #RRGGBB or #RRGGBBAA, or null when the text isn't one</returns>
		internal static string ReadColor(string text)
		{
			string digits = (text.StartsWith("#") ? text.Substring(1) : text);
			if (digits.Length != 6 && digits.Length != 8)
			{
				return(null);
			}
			foreach (char c in digits)
			{
				if (!Uri.IsHexDigit(c))
				{
					return(null);
				}
			}
			return("#" + digits.ToUpperInvariant());
		}

		/// <summary>
		/// The color given to a name
		/// </summary>
		/// <param name="name">A character's, world's or server's name, or null</param>
		/// <returns>The color as #RRGGBB or #RRGGBBAA, or null when the name has none</returns>
		public string ColorOf(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return(null);
			}
			return(colors.TryGetValue(name.Trim(), out string color) ? color : null);
		}
	}
}
