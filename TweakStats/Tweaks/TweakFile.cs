using System;
using System.Collections.Generic;
using Kriona.Shared;

namespace TweakStats
{
	/// <summary>
	/// One "stat = value" line of the config file
	/// </summary>
	public class TweakLine
	{
		public int LineNumber;
		public string Path;
		public TweakValue Value;
	}

	/// <summary>
	/// A [section] of the config file and the lines under it
	/// </summary>
	public class TweakSection
	{
		public int LineNumber;

		/// <summary>
		/// The text between the brackets, for messages
		/// </summary>
		public string Header;

		/// <summary>
		/// The comma-separated parts of the header, e.g. SwordIron, Skill:Swords or Recipe:Sword*
		/// </summary>
		public List<string> Selectors = new List<string>();

		/// <summary>
		/// The worlds the section applies on, from the [Worlds: ...] group it is in, or null when it applies everywhere
		/// </summary>
		public List<string> Worlds;

		public List<TweakLine> Lines = new List<TweakLine>();
	}

	/// <summary>
	/// The config file, read into sections
	/// </summary>
	public class TweakFile
	{
		public List<TweakSection> Sections = new List<TweakSection>();

		/// <summary>
		/// The values set in the [Settings] section, by name ignoring case
		/// </summary>
		public Dictionary<string, string> Settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The settings the [Settings] section can hold, with the values each can be set to
		/// </summary>
		private static readonly Dictionary<string, string[]> settingValues = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			{ ModSwitch.Key, new string[] { "true", "false" } },
			{ "requireMod", new string[] { "auto", "true", "false" } }
		};

		/// <summary>
		/// The comment written after an Enabled line the plugin adds to the file
		/// </summary>
		internal const string EnabledNote = ModSwitch.Description + ", default true";

		/// <summary>
		/// Whether the file has the mod on - true unless its [Settings] section sets Enabled to false
		/// </summary>
		public bool Enabled
		{
			get
			{
				return(!Settings.TryGetValue(ModSwitch.Key, out string setting) || setting != "false");
			}
		}

		/// <summary>
		/// Lines that couldn't be read, as messages that start with the line number
		/// </summary>
		public List<string> Problems = new List<string>();

		/// <summary>
		/// Reads the config file's text
		/// </summary>
		/// <param name="text">The file's contents</param>
		/// <returns>The sections read, with a problem for each line that couldn't be read</returns>
		public static TweakFile Parse(string text)
		{
			TweakFile file = new TweakFile();
			TweakSection section = null;
			List<string> worlds = null;
			int worldsLine = 0;
			bool inSettings = false;
			string[] lines = text.Split('\n');
			for (int i = 0; i < lines.Length; i++)
			{
				int lineNumber = i + 1;
				string line = StripComment(lines[i]).Trim();
				if (line == "")
				{
					continue;
				}
				if (line.StartsWith("["))
				{
					inSettings = false;
					if (!line.EndsWith("]"))
					{
						file.AddProblem(lineNumber, "\"" + line + "\" starts with [ but doesn't end with ]");
						section = null;
						continue;
					}
					string header = line.Substring(1, line.Length - 2).Trim();
					if (IsWorldsEnd(header))
					{
						if (worlds == null)
						{
							file.AddProblem(lineNumber, "[" + header + "] doesn't have a [Worlds: ...] before it");
						}
						worlds = null;
						section = null;
					}
					else if (TryReadWorlds(header, out List<string> names))
					{
						if (worlds != null)
						{
							file.AddProblem(lineNumber, "[Worlds: ...] groups can't be inside each other - add [/Worlds] to end the group on line " + worldsLine + " first");
						}
						if (names.Count == 0)
						{
							file.AddProblem(lineNumber, "[" + header + "] doesn't name any worlds");
						}
						worlds = names;
						worldsLine = lineNumber;
						section = null;
					}
					else if (header.Equals("Settings", StringComparison.OrdinalIgnoreCase))
					{
						if (worlds != null)
						{
							file.AddProblem(lineNumber, "[Settings] can't be inside a [Worlds: ...] group, so its settings apply everywhere");
						}
						inSettings = true;
						section = null;
					}
					else
					{
						section = new TweakSection
						{
							LineNumber = lineNumber,
							Header = header,
							Selectors = SplitList(header),
							Worlds = worlds
						};
						if (section.Selectors.Count == 0)
						{
							file.AddProblem(lineNumber, "[] needs the name of what to change, e.g. [SwordIron]");
							section = null;
							continue;
						}
						file.Sections.Add(section);
					}
					continue;
				}
				int equals = line.IndexOf('=');
				if (equals < 0)
				{
					file.AddProblem(lineNumber, "\"" + line + "\" needs to be stat = value");
					continue;
				}
				if (inSettings)
				{
					file.ReadSetting(lineNumber, line.Substring(0, equals).Trim(), line.Substring(equals + 1).Trim());
					continue;
				}
				if (section == null)
				{
					file.AddProblem(lineNumber, "\"" + line + "\" needs a [section] above it saying what it changes, e.g. [SwordIron]");
					continue;
				}
				string path = line.Substring(0, equals).Trim();
				if (path == "")
				{
					file.AddProblem(lineNumber, "\"" + line + "\" needs the name of a stat before the =");
					continue;
				}
				if (!TweakValue.TryParse(line.Substring(equals + 1), out TweakValue value, out string error))
				{
					file.AddProblem(lineNumber, path + ": " + error);
					continue;
				}
				section.Lines.Add(new TweakLine
				{
					LineNumber = lineNumber,
					Path = path,
					Value = value
				});
			}
			if (worlds != null)
			{
				file.AddProblem(worldsLine, "[Worlds: ...] has no [/Worlds] to end it, so it runs to the end of the file");
			}
			return(file);
		}

		/// <summary>
		/// Sets Enabled in the file's text, changing the value of each Enabled line in a [Settings] section, or adding the
		/// line under the first [Settings] header, or a [Settings] section holding it after the comments at the top of the
		/// file when there's no [Settings] section, leaving every other line as it is
		/// </summary>
		/// <param name="text">The file's contents</param>
		/// <param name="on">Whether the mod is to be on</param>
		/// <returns>The contents with the setting, in the file's own line endings</returns>
		public static string SetEnabled(string text, bool on)
		{
			bool crlf = text.Contains("\r\n");
			string value = (on ? "true" : "false");
			List<string> lines = new List<string>(text.Split('\n'));
			bool inSettings = false;
			bool found = false;
			int firstSettings = -1;
			for (int i = 0; i < lines.Count; i++)
			{
				string line = StripComment(lines[i]).Trim();
				if (line == "")
				{
					continue;
				}
				if (line.StartsWith("["))
				{
					inSettings = (line.EndsWith("]") && line.Substring(1, line.Length - 2).Trim().Equals("Settings", StringComparison.OrdinalIgnoreCase));
					if (inSettings && firstSettings < 0)
					{
						firstSettings = i;
					}
					continue;
				}
				int equals = line.IndexOf('=');
				if (inSettings && equals >= 0 && line.Substring(0, equals).Trim().Equals(ModSwitch.Key, StringComparison.OrdinalIgnoreCase))
				{
					lines[i] = ReplaceValue(lines[i], value);
					found = true;
				}
			}
			if (found)
			{
				return(string.Join("\n", lines));
			}
			string ending = (crlf ? "\r" : "");
			string entry = ModSwitch.Key + " = " + value + "  # " + EnabledNote + ending;
			if (firstSettings >= 0)
			{
				lines.Insert(firstSettings + 1, entry);
				return(string.Join("\n", lines));
			}
			int at = 0;
			while (at < lines.Count && IsCommentLine(lines[at]))
			{
				at++;
			}
			if (at == lines.Count)
			{
				lines[at - 1] += ending;
				lines.Add("");
			}
			List<string> block = new List<string>();
			if (at > 0)
			{
				block.Add(ending);
			}
			block.Add("[Settings]" + ending);
			block.Add(entry);
			if (lines[at].Trim() != "")
			{
				block.Add(ending);
			}
			lines.InsertRange(at, block);
			return(string.Join("\n", lines));
		}

		/// <summary>
		/// Puts a new value in a "name = value" line, keeping the spacing, any comment after it and its line ending
		/// </summary>
		/// <param name="line">The line, which has an =</param>
		/// <param name="value">The new value</param>
		/// <returns>The line with the new value</returns>
		private static string ReplaceValue(string line, string value)
		{
			int start = line.IndexOf('=') + 1;
			while (start < line.Length && (line[start] == ' ' || line[start] == '\t'))
			{
				start++;
			}
			int end = start;
			while (end < line.Length && line[end] != '\r' && !(line[end] == '#' && char.IsWhiteSpace(line[end - 1])))
			{
				end++;
			}
			while (end > start && (line[end - 1] == ' ' || line[end - 1] == '\t'))
			{
				end--;
			}
			return(line.Substring(0, start) + value + line.Substring(end));
		}

		/// <summary>
		/// Whether a line is a whole-line comment, starting with # or ;
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>True for a comment line</returns>
		private static bool IsCommentLine(string line)
		{
			string trimmed = line.TrimStart();
			return(trimmed.StartsWith("#") || trimmed.StartsWith(";"));
		}

		/// <summary>
		/// Stores a line of the [Settings] section, when it names a setting and one of its values
		/// </summary>
		/// <param name="lineNumber">The line's number</param>
		/// <param name="name">The setting's name</param>
		/// <param name="value">The setting's value</param>
		private void ReadSetting(int lineNumber, string name, string value)
		{
			if (!settingValues.TryGetValue(name, out string[] values))
			{
				AddProblem(lineNumber, "there's no setting \"" + name + "\" - use one of " + string.Join(", ", settingValues.Keys));
				return;
			}
			foreach (string allowed in values)
			{
				if (allowed.Equals(value, StringComparison.OrdinalIgnoreCase))
				{
					Settings[name] = allowed;
					return;
				}
			}
			AddProblem(lineNumber, name + " needs one of " + string.Join(", ", values) + ", not \"" + value + "\"");
		}

		/// <summary>
		/// Adds a message about a line that couldn't be read
		/// </summary>
		/// <param name="lineNumber">The line's number</param>
		/// <param name="message">What's wrong with it</param>
		private void AddProblem(int lineNumber, string message)
		{
			Problems.Add("line " + lineNumber + ": " + message);
		}

		/// <summary>
		/// Removes a comment from a line - a whole line starting with # or ;, or a # with a space before it
		/// </summary>
		/// <param name="line">The line</param>
		/// <returns>The line without its comment</returns>
		private static string StripComment(string line)
		{
			string trimmed = line.TrimStart();
			if (trimmed.StartsWith("#") || trimmed.StartsWith(";"))
			{
				return("");
			}
			for (int i = 1; i < line.Length; i++)
			{
				if (line[i] == '#' && char.IsWhiteSpace(line[i - 1]))
				{
					return(line.Substring(0, i));
				}
			}
			return(line);
		}

		/// <summary>
		/// Whether a header ends a group of worlds
		/// </summary>
		/// <param name="header">The text between the brackets</param>
		/// <returns>True for /Worlds or /World</returns>
		private static bool IsWorldsEnd(string header)
		{
			return(header.Equals("/Worlds", StringComparison.OrdinalIgnoreCase) || header.Equals("/World", StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Reads the world names from a header that starts a group of worlds
		/// </summary>
		/// <param name="header">The text between the brackets</param>
		/// <param name="names">The world names</param>
		/// <returns>True when the header starts with Worlds: or World:</returns>
		private static bool TryReadWorlds(string header, out List<string> names)
		{
			names = null;
			int colon = header.IndexOf(':');
			if (colon < 0)
			{
				return(false);
			}
			string kind = header.Substring(0, colon).Trim();
			if (!kind.Equals("Worlds", StringComparison.OrdinalIgnoreCase) && !kind.Equals("World", StringComparison.OrdinalIgnoreCase))
			{
				return(false);
			}
			names = SplitList(header.Substring(colon + 1));
			return(true);
		}

		/// <summary>
		/// Splits a comma-separated list, leaving out empty entries
		/// </summary>
		/// <param name="text">The list</param>
		/// <returns>The trimmed entries</returns>
		private static List<string> SplitList(string text)
		{
			List<string> entries = new List<string>();
			foreach (string entry in text.Split(','))
			{
				string trimmed = entry.Trim();
				if (trimmed != "")
				{
					entries.Add(trimmed);
				}
			}
			return(entries);
		}
	}
}
