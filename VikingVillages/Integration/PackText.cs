using System;
using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Reads a content pack's text files (see ContentPacks) - lines under headings in square brackets, like [ChatDay] or
	/// [ChatDay: PC, NPC] for who says them, with "#" starting a comment
	/// </summary>
	internal static class PackText
	{
		/// <summary>
		/// What's under a heading
		/// </summary>
		internal class Section
		{
			/// <summary>
			/// The heading, without who it's for
			/// </summary>
			public string Title = "";

			/// <summary>
			/// Who it's for, as it's written after the colon, or "" when it doesn't say
			/// </summary>
			public string Who = "";

			/// <summary>
			/// The lines under it, in groups with blank lines between them
			/// </summary>
			public readonly List<List<string>> Groups = new List<List<string>>();

			/// <summary>
			/// Lists its lines, whichever group they're in
			/// </summary>
			/// <returns>The lines</returns>
			public List<string> Lines()
			{
				List<string> lines = new List<string>();
				foreach (List<string> group in Groups)
				{
					lines.AddRange(group);
				}
				return(lines);
			}
		}

		/// <summary>
		/// Reads a file's sections
		/// </summary>
		/// <param name="lines">The file's lines</param>
		/// <returns>The sections in order, the first with no title when there are lines before any heading</returns>
		internal static List<Section> Read(IEnumerable<string> lines)
		{
			List<Section> sections = new List<Section>();
			List<string> group = null;
			foreach (string raw in lines)
			{
				string line = raw.Trim();
				if (line.StartsWith("#"))
				{
					continue;
				}
				if (line.Length == 0)
				{
					group = null;
					continue;
				}
				if (line.StartsWith("[") && line.EndsWith("]"))
				{
					string heading = line.Substring(1, line.Length - 2);
					int colon = heading.IndexOf(':');
					sections.Add(new Section { Title = ((colon < 0) ? heading : heading.Substring(0, colon)).Trim(), Who = ((colon < 0) ? "" : heading.Substring(colon + 1)).Trim() });
					group = null;
					continue;
				}
				if (sections.Count == 0)
				{
					sections.Add(new Section());
				}
				if (group == null)
				{
					group = new List<string>();
					sections[sections.Count - 1].Groups.Add(group);
				}
				group.Add(line);
			}
			return(sections);
		}

		/// <summary>
		/// Reads a word as one of an enum's names, whatever its case, and never as a number
		/// </summary>
		/// <typeparam name="T">The enum</typeparam>
		/// <param name="word">The word</param>
		/// <param name="value">Set to the value</param>
		/// <returns>True when it's one of them</returns>
		internal static bool TryName<T>(string word, out T value) where T : struct
		{
			foreach (string name in Enum.GetNames(typeof(T)))
			{
				if (string.Equals(name, word, StringComparison.OrdinalIgnoreCase))
				{
					value = (T)Enum.Parse(typeof(T), name);
					return(true);
				}
			}
			value = default(T);
			return(false);
		}

		/// <summary>
		/// Reads who a section is for
		/// </summary>
		/// <param name="who">What it says, like "PC, Dvergr", or "" for every viking who isn't a Dvergr</param>
		/// <param name="speakers">Set to who it's for</param>
		/// <returns>True when every word of it is known</returns>
		internal static bool TrySpeakers(string who, out VikingSpeakers speakers)
		{
			speakers = 0;
			if (who.Length == 0)
			{
				speakers = VikingSpeakers.Vikings;
				return(true);
			}
			foreach (string word in who.Split(','))
			{
				if (!TryName(word.Trim(), out VikingSpeakers one))
				{
					return(false);
				}
				speakers |= one;
			}
			return(true);
		}
	}
}
