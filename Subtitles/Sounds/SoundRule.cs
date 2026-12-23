using System;

namespace Subtitles
{
	/// <summary>
	/// What Sounds.txt says about a sound's subtitle
	/// </summary>
	internal class SoundRule
	{
		/// <summary>
		/// Whether the sound never has a subtitle
		/// </summary>
		public bool Hidden { get; private set; }

		/// <summary>
		/// Whether the sound is a player's own action, like swinging an axe
		/// </summary>
		public bool Own { get; private set; }

		/// <summary>
		/// Whether the sound is an own action that's always created by the game of the player doing it
		/// </summary>
		public bool FromOwnGame { get; private set; }

		/// <summary>
		/// Whether an action from the player's own game is theirs however far away it sounds, like a fishing line snapping
		/// </summary>
		public bool Anywhere { get; private set; }

		/// <summary>
		/// Whether the sound is the interface's, like a button's click, which comes from nowhere in the world and also has its
		/// subtitle on the main screen
		/// </summary>
		public bool FromInterface { get; private set; }

		/// <summary>
		/// The subtitle's kind, or null to keep the game's
		/// </summary>
		public SubtitleKind? Kind { get; private set; }

		/// <summary>
		/// The token of the creature or object that made the sound, or null when the phrase stands alone
		/// </summary>
		public string Name { get; private set; }

		/// <summary>
		/// The token of the subtitle's phrase, or null to keep the game's name and phrase
		/// </summary>
		public string Phrase { get; private set; }

		/// <summary>
		/// Reads the words after a sound's = in Sounds.txt
		/// </summary>
		/// <param name="text">The words, like "enemy $enemy_troll $caption_footsteps"</param>
		/// <returns>The rule</returns>
		/// <exception cref="FormatException">The words aren't ones Sounds.txt can hold</exception>
		public static SoundRule Parse(string text)
		{
			SoundRule rule = new SoundRule();
			foreach (string word in text.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
			{
				if (word[0] == '$')
				{
					if (rule.Name != null)
					{
						throw new FormatException("more than two $ words in \"" + text + "\"");
					}
					// The phrase is the last token, so one before it is the name
					rule.Name = rule.Phrase;
					rule.Phrase = word.Substring(1);
				}
				else if (word == "own")
				{
					rule.Own = true;
				}
				else if (word == "owngame")
				{
					rule.Own = true;
					rule.FromOwnGame = true;
				}
				else if (word == "anywhere")
				{
					rule.Anywhere = true;
				}
				else if (word == "interface")
				{
					rule.FromInterface = true;
				}
				else if (word == "hidden")
				{
					rule.Hidden = true;
				}
				else if (Enum.TryParse(word, true, out SubtitleKind kind) && Enum.IsDefined(typeof(SubtitleKind), kind))
				{
					rule.Kind = kind;
				}
				else
				{
					throw new FormatException("unknown word \"" + word + "\"");
				}
			}
			if (rule.Anywhere && !rule.FromOwnGame)
			{
				throw new FormatException("anywhere without owngame in \"" + text + "\"");
			}
			return(rule);
		}
	}
}
