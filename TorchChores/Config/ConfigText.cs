using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TorchChores.Config
{
	/// <summary>
	/// Reads and writes the text of the config file's "Key = value ## note" lines
	/// </summary>
	internal static class ConfigText
	{
		public const string Comment = "##";

		/// <summary>
		/// Reads the key, value and note of every "Key = value ## note" line, ignoring blank lines, lines without a key
		/// and lines that are only a comment
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <param name="values">Filled with the value text by key, keys matched without case</param>
		/// <param name="notes">Filled with the text after ## by key, for the lines that have one</param>
		public static void Read(IEnumerable<string> lines, Dictionary<string, string> values, Dictionary<string, string> notes)
		{
			foreach (string line in lines)
			{
				string text = line;
				string note = null;
				int comment = text.IndexOf(Comment, StringComparison.Ordinal);
				if (comment >= 0)
				{
					note = text.Substring(comment + Comment.Length).Trim();
					text = text.Substring(0, comment);
				}
				int equals = text.IndexOf('=');
				if (equals <= 0)
				{
					continue;
				}
				string key = text.Substring(0, equals).Trim();
				if (key.Length == 0)
				{
					continue;
				}
				values[key] = text.Substring(equals + 1).Trim();
				if (!string.IsNullOrEmpty(note))
				{
					notes[key] = note;
				}
				else
				{
					notes.Remove(key);
				}
			}
		}

		/// <summary>
		/// Reads a number written the same way in every language, keeping it within its range
		/// </summary>
		/// <param name="text">The value text</param>
		/// <param name="min">The lowest the number can be</param>
		/// <param name="max">The highest the number can be</param>
		/// <param name="value">Set to the number, moved into its range when it was outside it</param>
		/// <returns>Whether the text was a number</returns>
		public static bool TryParseFloat(string text, float min, float max, out float value)
		{
			if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || float.IsNaN(value) || float.IsInfinity(value))
			{
				value = 0f;
				return(false);
			}
			value = Mathf.Clamp(value, min, max);
			return(true);
		}

		/// <summary>
		/// Reads true or false, without case
		/// </summary>
		/// <param name="text">The value text</param>
		/// <param name="value">Set to the value read</param>
		/// <returns>Whether the text was true or false</returns>
		public static bool TryParseBool(string text, out bool value)
		{
			return(bool.TryParse(text, out value));
		}

		/// <summary>
		/// Reads a key with its modifiers, like "U" or "LeftControl + U", the last one being the key pressed - "None" or
		/// blank is no key
		/// </summary>
		/// <param name="text">The value text</param>
		/// <param name="mainKey">Set to the key pressed, KeyCode.None for no key</param>
		/// <param name="modifiers">Set to the keys held with it</param>
		/// <returns>Whether every part was a Unity KeyCode name</returns>
		public static bool TryParseKey(string text, out KeyCode mainKey, out KeyCode[] modifiers)
		{
			mainKey = KeyCode.None;
			modifiers = new KeyCode[0];
			if (string.IsNullOrWhiteSpace(text))
			{
				return(true);
			}
			string[] parts = text.Split('+');
			KeyCode[] keys = new KeyCode[parts.Length];
			for (int i = 0; i < parts.Length; i++)
			{
				string part = parts[i].Trim();
				// A number would parse as whichever KeyCode has that value, so a name has to start with a letter
				if (part.Length == 0 || !char.IsLetter(part[0]) || !Enum.TryParse(part, true, out keys[i]) || !Enum.IsDefined(typeof(KeyCode), keys[i]))
				{
					return(false);
				}
			}
			mainKey = keys[keys.Length - 1];
			modifiers = new KeyCode[keys.Length - 1];
			Array.Copy(keys, modifiers, modifiers.Length);
			return(true);
		}

		/// <summary>
		/// Writes a key with its modifiers the way TryParseKey reads them
		/// </summary>
		/// <param name="mainKey">The key pressed, KeyCode.None for no key</param>
		/// <param name="modifiers">The keys held with it</param>
		/// <returns>The text, like "LeftControl + U", or "None"</returns>
		public static string FormatKey(KeyCode mainKey, IEnumerable<KeyCode> modifiers)
		{
			if (mainKey == KeyCode.None)
			{
				return(KeyCode.None.ToString());
			}
			List<string> parts = new List<string>();
			foreach (KeyCode modifier in modifiers)
			{
				parts.Add(modifier.ToString());
			}
			parts.Add(mainKey.ToString());
			return(string.Join(" + ", parts));
		}

		/// <summary>
		/// Writes a number the same way in every language
		/// </summary>
		/// <param name="value">The number</param>
		/// <returns>The text</returns>
		public static string FormatFloat(float value)
		{
			return(value.ToString(CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Appends a "Key = value ## note" line, leaving off the note when it is blank
		/// </summary>
		/// <param name="builder">The file contents being built</param>
		/// <param name="key">The key</param>
		/// <param name="value">The value text</param>
		/// <param name="note">Comment after the value, or blank for none</param>
		public static void AppendLine(StringBuilder builder, string key, string value, string note)
		{
			builder.Append(key).Append(" =");
			if (value.Length > 0)
			{
				builder.Append(" ").Append(value);
			}
			if (note.Length > 0)
			{
				builder.Append(" ").Append(Comment).Append(" ").Append(note);
			}
			builder.Append("\r\n");
		}

		/// <summary>
		/// Strips what would break a line of the file from a name
		/// </summary>
		/// <param name="name">A display name</param>
		/// <returns>The name on one line without #</returns>
		public static string Clean(string name)
		{
			// A line break or # would split the name across lines or into the comment parser
			return(name.Replace("\r", "").Replace("\n", " ").Replace("#", "").Trim());
		}
	}
}
