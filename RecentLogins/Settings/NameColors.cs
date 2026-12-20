using System;
using System.Collections.Generic;
using System.Globalization;
using RecentLogins.Logins;
using RecentLogins.Menu;
using UnityEngine;

namespace RecentLogins.Settings
{
	/// <summary>
	/// The border colors given to cards in the config file's Name Colors section, one "Color = Names RRGGBB" line
	/// each - a line lists one or more names, split by commas, and matches a card that has every one of them as its
	/// character, its world, or its server's name or address, whatever their case. Its color takes the place of the
	/// boss border's (see BossBorders)
	/// </summary>
	/// <remarks>
	/// Every line has the same key, so any name can go in the file - BepInEx reads the file first and refuses a key
	/// with a quote, a bracket, a backslash or an =. BepInEx keeps only one value for a key, so the lines are read here.
	/// When more than one line matches a card, as for its character and its world, the one further down the file wins.
	/// Names split at a comma can be one name with commas in it, so "Kriona, Alice, Bob's World" matches Kriona in the
	/// world "Alice, Bob's World", whatever spaces are around the commas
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
			"## Border colors for login cards, one line each: Color = Names RRGGBB",
			"## A line lists a character, world, server name or server address, or several split by commas to match only cards",
			"## with all of them. Names match whatever their case, and a card matching more than one line takes the color further down",
			"## The color is in hex, with or without a #, and can end with two more digits for its alpha",
			"# " + Key + " = Kriona #00FF00",
			"# " + Key + " = Alice's World #FFFFFF",
			"# " + Key + " = Kriona, 127.0.0.1:2456 #C896FF",
		};

		/// <summary>
		/// A line's names and color
		/// </summary>
		private class Entry
		{
			/// <summary>
			/// The names split at commas, trimmed, leaving out empty ones
			/// </summary>
			public string[] Names;
			public Color Color;
		}

		/// <summary>
		/// The lines read, in the file's order
		/// </summary>
		private readonly List<Entry> entries = new List<Entry>();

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
					problems.Add("Line " + (i + 1) + " needs one or more names, then a color like #00FF00: " + lines[i].Trim());
				}
			}
			return(result);
		}

		/// <summary>
		/// Adds a Color line from its value - the names, then the color after the last space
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
			Color? color = ReadColor(value.Substring(space + 1));
			if (!color.HasValue)
			{
				return(false);
			}
			string[] names = SplitNames(value.Substring(0, space));
			if (names.Length == 0)
			{
				return(false);
			}
			entries.Add(new Entry { Names = names, Color = color.Value });
			return(true);
		}

		/// <summary>
		/// Splits text at its commas
		/// </summary>
		/// <param name="text">The text</param>
		/// <returns>The pieces, trimmed, leaving out empty ones</returns>
		private static string[] SplitNames(string text)
		{
			List<string> names = new List<string>();
			foreach (string part in text.Split(','))
			{
				if (part.Trim().Length > 0)
				{
					names.Add(part.Trim());
				}
			}
			return(names.ToArray());
		}

		/// <summary>
		/// Reads a color in hex - six digits, or eight with its alpha, with or without a # in front
		/// </summary>
		/// <param name="text">The color's text</param>
		/// <returns>The color, or null when the text isn't one</returns>
		internal static Color? ReadColor(string text)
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
			byte alpha = (digits.Length == 8 ? Channel(digits, 6) : (byte)255);
			return(new Color32(Channel(digits, 0), Channel(digits, 2), Channel(digits, 4), alpha));
		}

		/// <summary>
		/// Reads one channel of a color in hex
		/// </summary>
		/// <param name="digits">The color's hex digits</param>
		/// <param name="index">Where the channel's two digits start</param>
		/// <returns>The channel's value</returns>
		private static byte Channel(string digits, int index)
		{
			return(byte.Parse(digits.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// The border color of a login's card - matched by its character, and its world's name for a world of the
		/// player's own or its server's name and address on a server
		/// </summary>
		/// <param name="login">The login</param>
		/// <returns>The color, or null when no line matches the card</returns>
		public Color? ColorFor(Login login)
		{
			if (login.IsLocal)
			{
				return(ColorFor(login.CharacterName, LoginText.WorldShown(login)));
			}
			ServerKey.Split(login.ServerKey, out _, out string address);
			return(ColorFor(login.CharacterName, login.ServerName, address));
		}

		/// <summary>
		/// The border color of a card with the given names - that of the line furthest down the file whose names the
		/// card all has
		/// </summary>
		/// <param name="cardNames">The card's names - null or empty for one it doesn't have</param>
		/// <returns>The color, or null when no line matches the card</returns>
		public Color? ColorFor(params string[] cardNames)
		{
			string[] keys = new string[cardNames.Length];
			for (int i = 0; i < cardNames.Length; i++)
			{
				keys[i] = string.Join(",", SplitNames(cardNames[i] ?? ""));
			}
			for (int i = entries.Count - 1; i >= 0; i--)
			{
				if (Matches(entries[i].Names, 0, keys))
				{
					return(entries[i].Color);
				}
			}
			return(null);
		}

		/// <summary>
		/// Whether a line's names from a given one on are all the card's, trying each run of them joined by commas as a
		/// single name, for a name with commas in it
		/// </summary>
		/// <param name="names">The line's names</param>
		/// <param name="start">The first name to match</param>
		/// <param name="keys">The card's names, each split at its commas and joined by bare commas</param>
		/// <returns>True when every name from start on is one of the card's</returns>
		private static bool Matches(string[] names, int start, string[] keys)
		{
			if (start == names.Length)
			{
				return(true);
			}
			string joined = "";
			for (int end = start; end < names.Length; end++)
			{
				joined = (end == start ? names[end] : joined + "," + names[end]);
				if (Has(keys, joined) && Matches(names, end + 1, keys))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Whether a card has a name, whatever its case
		/// </summary>
		/// <param name="keys">The card's names, each split at its commas and joined by bare commas</param>
		/// <param name="name">The name, in the same form</param>
		/// <returns>True when one of the card's names is the name</returns>
		private static bool Has(string[] keys, string name)
		{
			foreach (string key in keys)
			{
				if (key.Length > 0 && string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
