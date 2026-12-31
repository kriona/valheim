using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// The mod's settings
	/// </summary>
	internal class Settings
	{
		/// <summary>
		/// The value of ForceLanguage that leaves the subtitles in the game's language
		/// </summary>
		private const string AutoLanguage = "Auto";

		public ConfigEntry<bool> ShowSubtitles { get; }
		public ConfigEntry<string> ForceLanguage { get; }
		public ConfigEntry<int> FontSize { get; }
		public ConfigEntry<int> MaxLines { get; }
		public ConfigEntry<float> Duration { get; }
		public ConfigEntry<SubtitleLocation> Location { get; }
		public ConfigEntry<int> OffsetX { get; }
		public ConfigEntry<int> OffsetY { get; }
		public ConfigEntry<float> BackgroundOpacity { get; }
		public ConfigEntry<bool> ShowOwnActions { get; }
		public ConfigEntry<bool> ShowFootsteps { get; }
		public ConfigEntry<float> MinimumVolume { get; }

		private readonly Dictionary<SubtitleKind, ConfigEntry<bool>> shown = new Dictionary<SubtitleKind, ConfigEntry<bool>>();
		private readonly Dictionary<SubtitleKind, ConfigEntry<string>> colors = new Dictionary<SubtitleKind, ConfigEntry<string>>();
		private readonly ConfigEntry<string> hiddenSubtitles;

		/// <summary>
		/// The entries of hiddenSubtitles, and the setting they were read from
		/// </summary>
		private HashSet<string> hidden;
		private string hiddenFrom;

		/// <summary>
		/// The language to show the subtitles in, as the game names it, or null for the game's language
		/// </summary>
		public string ForcedLanguage => ((ForceLanguage.Value == AutoLanguage) ? null : ForceLanguage.Value);

		/// <summary>
		/// Binds the settings
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		/// <param name="languages">The languages the subtitles can be shown in</param>
		public Settings(ConfigFile config, IEnumerable<string> languages)
		{
			List<string> choices = new List<string> { AutoLanguage };
			choices.AddRange(languages);
			ShowSubtitles = config.Bind("Display", "ShowSubtitles", true, "Show subtitles - also in the game's audio and accessibility settings");
			ForceLanguage = config.Bind("Display", "ForceLanguage", AutoLanguage, new ConfigDescription("Language to show subtitles in, whatever language the game is in - Auto uses the game's language", new AcceptableValueList<string>(choices.ToArray())));
			FontSize = config.Bind("Display", "FontSize", 18, new ConfigDescription("Size of the text", new AcceptableValueRange<int>(8, 60)));
			MaxLines = config.Bind("Display", "MaxLines", 6, new ConfigDescription("Most subtitles to show at once", new AcceptableValueRange<int>(1, 20)));
			Duration = config.Bind("Display", "Duration", 4f, new ConfigDescription("Seconds a subtitle stays after its sound", new AcceptableValueRange<float>(1f, 30f)));
			Location = config.Bind("Display", "Location", SubtitleLocation.BottomRight, "Where to show the subtitles in a world - BottomLeft is to the right of your food and health, TopLeft is under the inventory, UnderMap is under the minimap and UnderEffects is under your status effects");
			OffsetX = config.Bind("Display", "OffsetX", 0, "Moves the subtitles toward the middle of the screen from the left or right, or toward the edge when negative");
			OffsetY = config.Bind("Display", "OffsetY", 0, "Moves the subtitles toward the middle of the screen from the top or bottom, or toward the edge when negative");
			BackgroundOpacity = config.Bind("Display", "BackgroundOpacity", 0.75f, new ConfigDescription("How dark the background is, from 0 for none to 1 for black", new AcceptableValueRange<float>(0f, 1f)));

			shown[SubtitleKind.General] = BindShown(config, "ShowGeneral", "general sounds, like doors and falling trees");
			shown[SubtitleKind.Wildlife] = BindShown(config, "ShowWildlife", "animals and calm creatures");
			shown[SubtitleKind.Enemy] = BindShown(config, "ShowEnemies", "enemies");
			shown[SubtitleKind.Boss] = shown[SubtitleKind.Enemy];

			colors[SubtitleKind.General] = BindColor(config, "GeneralColor", "#FFFFFF", "general sounds, like doors and falling trees");
			colors[SubtitleKind.Wildlife] = BindColor(config, "WildlifeColor", "#A8E0A0", "animals and calm creatures");
			colors[SubtitleKind.Enemy] = BindColor(config, "EnemyColor", "#FFA070", "enemies");
			colors[SubtitleKind.Boss] = colors[SubtitleKind.Enemy];

			ShowOwnActions = config.Bind("Sounds", "ShowOwnActions", true, "Show subtitles for your own actions, like swinging an axe or eating");
			ShowFootsteps = config.Bind("Sounds", "ShowFootsteps", true, "Show subtitles for creatures walking, wading and swimming");
			MinimumVolume = config.Bind("Sounds", "MinimumVolume", 0.1f, new ConfigDescription("How loud a sound has to be where you are, from 0 to 1 - raise it to only show closer sounds", new AcceptableValueRange<float>(0f, 1f)));
			hiddenSubtitles = config.Bind("Sounds", "HiddenSubtitles", "", "Subtitles to never show, as they read on screen, separated by commas - e.g. Distant thunder, Raven flapping");
		}

		/// <summary>
		/// Checks whether a kind of subtitle is shown
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <returns>True when it is</returns>
		public bool Shows(SubtitleKind kind)
		{
			return(!shown.TryGetValue(kind, out ConfigEntry<bool> entry) || entry.Value);
		}

		/// <summary>
		/// Gets the color of a kind of subtitle
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <returns>Its color, white when the setting isn't one</returns>
		public Color ColorOf(SubtitleKind kind)
		{
			if (colors.TryGetValue(kind, out ConfigEntry<string> entry) && ColorUtility.TryParseHtmlString(entry.Value.Trim(), out Color color))
			{
				return(color);
			}
			return(Color.white);
		}

		/// <summary>
		/// Checks whether the player has hidden a subtitle, by its text or its sound's name
		/// </summary>
		/// <param name="text">The subtitle</param>
		/// <param name="sound">The sound's name</param>
		/// <returns>True when it's hidden</returns>
		public bool IsHidden(string text, string sound)
		{
			if (hidden == null || hiddenFrom != hiddenSubtitles.Value)
			{
				hiddenFrom = hiddenSubtitles.Value;
				hidden = ParseHidden(hiddenFrom);
			}
			return(hidden.Contains(text) || hidden.Contains(sound));
		}

		/// <summary>
		/// Splits the HiddenSubtitles setting into its entries
		/// </summary>
		/// <param name="value">The setting</param>
		/// <returns>The entries, ignoring case</returns>
		internal static HashSet<string> ParseHidden(string value)
		{
			HashSet<string> entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string entry in value.Split(','))
			{
				string trimmed = entry.Trim();
				if (trimmed.Length > 0)
				{
					entries.Add(trimmed);
				}
			}
			return(entries);
		}

		/// <summary>
		/// Binds a setting for whether some subtitles are shown
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		/// <param name="key">The setting's name</param>
		/// <param name="about">What the subtitles are about, for the description</param>
		/// <returns>The setting's entry</returns>
		private static ConfigEntry<bool> BindShown(ConfigFile config, string key, string about)
		{
			return(config.Bind("Sounds", key, true, "Show subtitles for " + about));
		}

		/// <summary>
		/// Binds a setting for the color of some subtitles
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		/// <param name="key">The setting's name</param>
		/// <param name="color">The default color</param>
		/// <param name="about">What the subtitles are about, for the description</param>
		/// <returns>The setting's entry</returns>
		private static ConfigEntry<string> BindColor(ConfigFile config, string key, string color, string about)
		{
			return(config.Bind("Colors", key, color, "Color of subtitles for " + about + " - a name like yellow or a #RRGGBB value"));
		}
	}
}
