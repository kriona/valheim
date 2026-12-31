using System;
using System.Collections.Generic;

namespace Subtitles
{
	/// <summary>
	/// The rules in Sounds.txt - the subtitles of sounds the game has none for or the wrong one, and the tokens that
	/// stand in for ones the game has no text for - and those other mods add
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
		/// What a line that names a creature starts with, before its prefab's name
		/// </summary>
		private const string CreatureStart = "creature ";

		/// <summary>
		/// The tokens of creatures' names by their prefabs' names
		/// </summary>
		private readonly Dictionary<string, string> creatures = new Dictionary<string, string>();

		/// <summary>
		/// What a line for the creatures with a component starts with, before the component's full type name
		/// </summary>
		private const string ComponentStart = "component ";

		/// <summary>
		/// The kind and name of the creatures with a component, by its full type name, with the name as the rule's phrase
		/// </summary>
		private readonly Dictionary<string, SoundRule> components = new Dictionary<string, SoundRule>();

		/// <summary>
		/// Whether any creatures go by their components
		/// </summary>
		public bool HasComponents => components.Count > 0;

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
				Add(line.Key, line.Value);
			}
		}

		/// <summary>
		/// Adds another mod's rules, which go before those there are
		/// </summary>
		/// <param name="text">The contents of its Sounds.txt</param>
		/// <param name="complain">Called with what's wrong with each line that can't be read, which is left out</param>
		public void AddMod(string text, Action<string> complain)
		{
			foreach (KeyValuePair<string, string> line in TextLines.Parse(text))
			{
				try
				{
					Add(line.Key, line.Value);
				}
				catch (FormatException exception)
				{
					complain(exception.Message);
				}
			}
		}

		/// <summary>
		/// Gets the token of a creature's name
		/// </summary>
		/// <param name="prefab">Its prefab's name</param>
		/// <param name="name">Its name as the game has it, which is a token or plain words</param>
		/// <returns>The token without its $, plain words marked as such, or null when it has no name</returns>
		public string NameOf(string prefab, string name)
		{
			if (creatures.TryGetValue(prefab, out string token))
			{
				return(token);
			}
			if (string.IsNullOrEmpty(name))
			{
				return(null);
			}
			return((name[0] == '$') ? name.Substring(1) : SubtitleTexts.Plain + name);
		}

		/// <summary>
		/// Checks whether a line names a creature's prefab
		/// </summary>
		/// <param name="prefab">The prefab's name</param>
		/// <returns>True when one does</returns>
		public bool HasName(string prefab)
		{
			return(creatures.ContainsKey(prefab));
		}

		/// <summary>
		/// Finds the rule for the creatures with a component
		/// </summary>
		/// <param name="type">The component's full type name</param>
		/// <returns>The rule, or null when it has none</returns>
		public SoundRule FindComponent(string type)
		{
			return(components.TryGetValue(type, out SoundRule rule) ? rule : null);
		}

		/// <summary>
		/// Adds a line
		/// </summary>
		/// <param name="key">What's before the =</param>
		/// <param name="value">What's after it</param>
		/// <exception cref="FormatException">The line holds a word that isn't allowed</exception>
		private void Add(string key, string value)
		{
			if (key[0] == '$')
			{
				// A token stands in for the game's own, so the first to say what for keeps it
				tokens.TryAdd(key.Substring(1), value.TrimStart('$'));
			}
			else if (key.StartsWith(CreatureStart, StringComparison.OrdinalIgnoreCase))
			{
				creatures[key.Substring(CreatureStart.Length).Trim()] = value.TrimStart('$');
			}
			else if (key.StartsWith(ComponentStart, StringComparison.OrdinalIgnoreCase))
			{
				SoundRule rule = SoundRule.Parse(value);
				if (rule.Own || rule.Hidden || rule.FromInterface || rule.Name != null)
				{
					throw new FormatException("more than a kind and a name in \"" + value + "\"");
				}
				components[key.Substring(ComponentStart.Length).Trim()] = rule;
			}
			else if (key.EndsWith("*"))
			{
				prefixes[key.TrimEnd('*')] = SoundRule.Parse(value);
			}
			else
			{
				exact[key] = SoundRule.Parse(value);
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
