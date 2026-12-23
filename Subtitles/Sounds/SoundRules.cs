using System;
using System.Collections.Generic;

namespace Subtitles
{
	/// <summary>
	/// The rules in Sounds.txt - the subtitles of sounds the game has none for or the wrong one, and the tokens that
	/// stand in for ones the game has no text for
	/// </summary>
	internal class SoundRules
	{
		private readonly Dictionary<string, SoundRule> exact = new Dictionary<string, SoundRule>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The rules of sounds ending in *, by what's before it
		/// </summary>
		private readonly Dictionary<string, SoundRule> prefixes = new Dictionary<string, SoundRule>(StringComparer.OrdinalIgnoreCase);

		private readonly Dictionary<string, string> tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Every rule, for checking them
		/// </summary>
		public IEnumerable<SoundRule> All
		{
			get
			{
				foreach (SoundRule rule in exact.Values)
				{
					yield return(rule);
				}
				foreach (SoundRule rule in prefixes.Values)
				{
					yield return(rule);
				}
			}
		}

		/// <summary>
		/// Reads the rules
		/// </summary>
		/// <param name="text">The contents of Sounds.txt</param>
		/// <exception cref="FormatException">A line holds a word that isn't allowed</exception>
		public SoundRules(string text)
		{
			foreach (KeyValuePair<string, string> line in TextLines.Parse(text))
			{
				if (line.Key[0] == '$')
				{
					tokens[line.Key.Substring(1)] = line.Value.TrimStart('$');
				}
				else if (line.Key.EndsWith("*"))
				{
					prefixes[line.Key.TrimEnd('*')] = SoundRule.Parse(line.Value);
				}
				else
				{
					exact[line.Key] = SoundRule.Parse(line.Value);
				}
			}
		}

		/// <summary>
		/// Finds a sound's rule - its own, or that of the longest start of its name given with a *
		/// </summary>
		/// <param name="sound">The sound's name, or an effect's and the sound's with a / between them</param>
		/// <returns>The rule, or null when it has none</returns>
		public SoundRule Find(string sound)
		{
			if (exact.TryGetValue(sound, out SoundRule rule))
			{
				return(rule);
			}
			int length = -1;
			foreach (KeyValuePair<string, SoundRule> prefix in prefixes)
			{
				if (prefix.Key.Length > length && sound.StartsWith(prefix.Key, StringComparison.OrdinalIgnoreCase))
				{
					length = prefix.Key.Length;
					rule = prefix.Value;
				}
			}
			return(rule);
		}

		/// <summary>
		/// Gets the token to look a text up by, which is another one for those the game has no text for
		/// </summary>
		/// <param name="token">The token, without its $</param>
		/// <returns>The token to use</returns>
		public string Resolve(string token)
		{
			return(tokens.TryGetValue(token, out string other) ? other : token);
		}
	}
}
