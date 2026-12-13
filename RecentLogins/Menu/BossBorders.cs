using BepInEx.Configuration;
using RecentLogins.Logins;
using UnityEngine;

namespace RecentLogins.Menu
{
	/// <summary>
	/// The settings for the border around each card that shows the latest boss its character has killed, and so how
	/// far through the biomes they've come - whether it shows, and its color for each boss
	/// </summary>
	internal class BossBorders
	{
		private const string Section = "Boss Border";

		private readonly ConfigEntry<bool> show;

		/// <summary>
		/// The border's colors, by Bosses.Rank less one - none and Eikthyr sharing the first
		/// </summary>
		private readonly ConfigEntry<Color>[] colors;

		/// <summary>
		/// Goes up each time a setting changes, so the menu knows to color the borders again
		/// </summary>
		public int Version { get; private set; }

		/// <summary>
		/// Binds the settings
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		public BossBorders(ConfigFile config)
		{
			show = config.Bind(Section, "ShowBossBorder", true, "Put a border around each card in a color showing the latest boss the character has killed, so how far through the biomes they've come");
			colors = new[]
			{
				BindColor(config, "NoneOrEikthyrColor", new Color32(144, 238, 144, 255), "a character who has killed no boss, or only Eikthyr in the Meadows"),
				BindColor(config, "ElderColor", new Color32(139, 90, 43, 255), "a character whose latest boss killed is The Elder, in the Black Forest"),
				BindColor(config, "BonemassColor", new Color32(46, 158, 62, 255), "a character whose latest boss killed is Bonemass, in the Swamp"),
				BindColor(config, "ModerColor", new Color32(255, 255, 255, 255), "a character whose latest boss killed is Moder, in the Mountains"),
				BindColor(config, "YagluthColor", new Color32(217, 192, 154, 255), "a character whose latest boss killed is Yagluth, in the Plains"),
				BindColor(config, "QueenColor", new Color32(155, 89, 208, 255), "a character whose latest boss killed is The Queen, in the Mistlands"),
				BindColor(config, "FaderColor", new Color32(211, 58, 44, 255), "a character who has killed Fader, in the Ashlands")
			};
			show.SettingChanged += (sender, args) => Version++;
			foreach (ConfigEntry<Color> color in colors)
			{
				color.SettingChanged += (sender, args) => Version++;
			}
		}

		/// <summary>
		/// Binds the border's color for a boss
		/// </summary>
		/// <param name="config">The plugin's config file</param>
		/// <param name="key">The setting's name</param>
		/// <param name="color">Its default color</param>
		/// <param name="who">Whose border it colors, like "a character whose latest boss killed is Moder"</param>
		/// <returns>The setting</returns>
		private static ConfigEntry<Color> BindColor(ConfigFile config, string key, Color color, string who)
		{
			return(config.Bind(Section, key, color, "Color of the border for " + who + ", as RRGGBBAA in hex"));
		}

		/// <summary>
		/// The border's color for the latest boss a character has killed
		/// </summary>
		/// <param name="boss">The boss's name (see Bosses), or empty for none</param>
		/// <returns>The color, or null when the border doesn't show</returns>
		public Color? ColorFor(string boss)
		{
			if (!show.Value)
			{
				return(null);
			}
			int index = Mathf.Clamp(Bosses.Rank(boss) - 1, 0, colors.Length - 1);
			return(colors[index].Value);
		}
	}
}
