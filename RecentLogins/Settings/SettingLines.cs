using System;
using System.Collections.Generic;

namespace RecentLogins.Settings
{
	/// <summary>
	/// Reads and changes the lines of a file in BepInEx's config format - "[Section]" headers, "Key = Value" lines and
	/// comments starting with # - leaving every other line as it is
	/// </summary>
	internal static class SettingLines
	{
		/// <summary>
		/// Splits a file's text into its lines, dropping the empty one after a final line break
		/// </summary>
		/// <param name="text">The file's text</param>
		/// <returns>The lines, without their line breaks</returns>
		public static List<string> ToLines(string text)
		{
			List<string> lines = new List<string>(text.Split('\n'));
			if (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
			{
				lines.RemoveAt(lines.Count - 1);
			}
			for (int i = 0; i < lines.Count; i++)
			{
				lines[i] = lines[i].TrimEnd('\r');
			}
			return(lines);
		}

		/// <summary>
		/// The line break a file's text uses - CRLF or LF, or the system's, which BepInEx writes, when it has none
		/// </summary>
		/// <param name="text">The file's text</param>
		/// <returns>The line break</returns>
		public static string LineBreak(string text)
		{
			if (text.Contains("\r\n"))
			{
				return("\r\n");
			}
			return(text.Contains("\n") ? "\n" : Environment.NewLine);
		}

		/// <summary>
		/// Joins lines into a file's text, each ending in a line break
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="lineBreak">The line break to use</param>
		/// <returns>The file's text</returns>
		public static string ToText(IList<string> lines, string lineBreak)
		{
			return(string.Join(lineBreak, lines) + lineBreak);
		}

		/// <summary>
		/// Reads a section header the way BepInEx does - a trimmed line starting with [ and ending with ]
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="section">Set to the section's name, or empty when the line isn't a header</param>
		/// <returns>Whether the line is a section header</returns>
		public static bool IsHeader(string line, out string section)
		{
			string text = line.Trim();
			section = "";
			if (text.StartsWith("#") || text.Length < 2 || !text.StartsWith("[") || !text.EndsWith("]"))
			{
				return(false);
			}
			section = text.Substring(1, text.Length - 2);
			return(true);
		}

		/// <summary>
		/// Splits a "Key = Value" line at its first =, the way BepInEx does
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="key">Set to the key, trimmed</param>
		/// <param name="value">Set to the value, trimmed</param>
		/// <returns>Whether the line is a setting - not a comment, and with a key before an =</returns>
		public static bool Split(string line, out string key, out string value)
		{
			string text = line.Trim();
			key = "";
			value = "";
			int equals = text.IndexOf('=');
			if (text.StartsWith("#") || equals <= 0)
			{
				return(false);
			}
			key = text.Substring(0, equals).Trim();
			value = text.Substring(equals + 1).Trim();
			return(key.Length > 0);
		}

		/// <summary>
		/// Finds the line of a setting in a section
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="section">The section's name</param>
		/// <param name="key">The setting's key</param>
		/// <returns>The line's index, or -1 when the section doesn't have the setting</returns>
		public static int Find(IList<string> lines, string section, string key)
		{
			string current = "";
			for (int i = 0; i < lines.Count; i++)
			{
				if (IsHeader(lines[i], out string header))
				{
					current = header;
				}
				else if (current == section && Split(lines[i], out string lineKey, out _) && lineKey == key)
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Whether a file has a section's header
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="section">The section's name</param>
		/// <returns>True when the header is there</returns>
		public static bool HasSection(IList<string> lines, string section)
		{
			foreach (string line in lines)
			{
				if (IsHeader(line, out string header) && header == section)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gives a setting a value - on its line when the file has one, keeping the key as it's written, and otherwise
		/// on a new line after its description, at the end of its section, or of the file under a new header when the
		/// section isn't there
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="section">The section's name</param>
		/// <param name="key">The setting's key</param>
		/// <param name="value">The value's text</param>
		/// <param name="description">The comment lines that go before a new line</param>
		/// <returns>Whether the lines changed</returns>
		public static bool Set(List<string> lines, string section, string key, string value, IList<string> description)
		{
			int index = Find(lines, section, key);
			if (index >= 0)
			{
				Split(lines[index], out string lineKey, out string lineValue);
				if (lineValue == value)
				{
					return(false);
				}
				lines[index] = lineKey + " = " + value;
				return(true);
			}
			List<string> added = new List<string>();
			added.Add("");
			added.AddRange(description);
			added.Add(key + " = " + value);
			int end = SectionEnd(lines, section);
			if (end < 0)
			{
				added.Insert(0, "[" + section + "]");
				Append(lines, added);
			}
			else
			{
				lines.InsertRange(end, added);
			}
			return(true);
		}

		/// <summary>
		/// Adds lines at the end of a file, after a blank line when the file doesn't end with one
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="added">The lines to add</param>
		public static void Append(List<string> lines, IList<string> added)
		{
			if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0)
			{
				lines.Add("");
			}
			lines.AddRange(added);
		}

		/// <summary>
		/// Where a line added to a section goes - just after its last line that isn't blank
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="section">The section's name</param>
		/// <returns>The index, or -1 when the file doesn't have the section</returns>
		private static int SectionEnd(IList<string> lines, string section)
		{
			int end = -1;
			string current = null;
			for (int i = 0; i < lines.Count; i++)
			{
				if (IsHeader(lines[i], out string header))
				{
					current = header;
					if (header == section)
					{
						end = i + 1;
					}
				}
				else if (current == section && lines[i].Trim().Length > 0)
				{
					end = i + 1;
				}
			}
			return(end);
		}
	}
}
