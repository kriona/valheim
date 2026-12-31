using System;
using System.Collections.Generic;

namespace Subtitles
{
	/// <summary>
	/// Reads the "key = text" lines of Sounds.txt
	/// </summary>
	internal static class TextLines
	{
		/// <summary>
		/// Reads the lines that have both a key and a text, leaving out comments - lines starting with #
		/// </summary>
		/// <param name="contents">The file's contents</param>
		/// <returns>The texts by key, ignoring case - the last one for a key given twice</returns>
		public static Dictionary<string, string> Parse(string contents)
		{
			Dictionary<string, string> lines = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string line in contents.Split('\n'))
			{
				string text = line.Trim().TrimStart('\uFEFF');
				int equals = text.IndexOf('=');
				if (equals < 1 || text[0] == '#')
				{
					continue;
				}
				string key = text.Substring(0, equals).Trim();
				string value = text.Substring(equals + 1).Trim();
				if (key.Length > 0 && value.Length > 0)
				{
					lines[key] = value;
				}
			}
			return(lines);
		}
	}
}
