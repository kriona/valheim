using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's Viking now and then says to a player it knows who talks to it wearing the city's colors - a linen
	/// cape of a style the city's Vikings wear (see CityColors.Scheme.Capes), or one of Hildir's tunics, dresses or caps
	/// in the city's color - telling them it looks good on them. The lines are in DIALOG.md too
	/// </summary>
	internal static class CityColorSpeech
	{
		/// <summary>
		/// How likely a viking talks about it when a player it knows talks to it in the city's colors
		/// </summary>
		internal const float ChatChance = 0.2f;

		/// <summary>
		/// The color of each linen cape style, by its index (see CityColors.CapeRed)
		/// </summary>
		private static readonly string[] CapeColors = { "red", "blue", "green", "yellow" };

		/// <summary>
		/// Hildir's dyed clothes, by prefab - each one's color and what it is
		/// </summary>
		private static readonly Dictionary<string, KeyValuePair<string, string>> Clothes = new Dictionary<string, KeyValuePair<string, string>>
		{
			{ "ArmorTunic1", Worn("blue", "tunic") },
			{ "ArmorTunic2", Worn("blue", "tunic") },
			{ "ArmorTunic3", Worn("blue", "tunic") },
			{ "ArmorTunic4", Worn("red", "tunic") },
			{ "ArmorTunic5", Worn("red", "tunic") },
			{ "ArmorTunic6", Worn("red", "tunic") },
			{ "ArmorTunic7", Worn("yellow", "tunic") },
			{ "ArmorTunic8", Worn("yellow", "tunic") },
			{ "ArmorTunic9", Worn("yellow", "tunic") },
			{ "ArmorDress4", Worn("blue", "dress") },
			{ "ArmorDress5", Worn("blue", "dress") },
			{ "ArmorDress6", Worn("blue", "dress") },
			{ "ArmorDress7", Worn("yellow", "dress") },
			{ "ArmorDress8", Worn("yellow", "dress") },
			{ "ArmorDress9", Worn("yellow", "dress") },
			{ "HelmetHat1", Worn("blue", "headscarf") },
			{ "HelmetHat2", Worn("green", "headscarf") },
			{ "HelmetHat4", Worn("green", "cap") },
			{ "HelmetHat5", Worn("red", "cap") },
			{ "HelmetHat6", Worn("yellow", "headscarf") },
			{ "HelmetHat7", Worn("red", "headscarf") },
			{ "HelmetHat9", Worn("orange", "cap") },
			{ "HelmetHat10", Worn("purple", "cap") }
		};

		/// <summary>
		/// What a viking says, with {0} for the player's name, {1} for the color they're wearing, {2} for what it is,
		/// like "cape", and {3} for the color starting with a capital
		/// </summary>
		internal static readonly string[] Lines =
		{
			"{3} looks good on you, {0}.",
			"That {1} {2} suits you, {0}.",
			"In that {1} {2}, {0}, you'd pass for one of us.",
			"Where did you get that {2}, {0}? {3} looks good on you.",
			"Wearing our colors, {0}? You'll fit right in here.",
			"{3} suits you, {0}. You should wear it more often."
		};

		/// <summary>
		/// Pairs a piece of clothing's color with what it is, for Clothes
		/// </summary>
		/// <param name="color">Its color</param>
		/// <param name="item">What it is, like "tunic"</param>
		/// <returns>The pair</returns>
		private static KeyValuePair<string, string> Worn(string color, string item)
		{
			return(new KeyValuePair<string, string>(color, item));
		}

		/// <summary>
		/// Checks whether a piece of clothing is in a city's colors - a linen cape of a style its Vikings wear, or one of
		/// Hildir's dyed clothes of the scheme's color - and finds its color and what it is
		/// </summary>
		/// <param name="prefab">The clothing's prefab name</param>
		/// <param name="variant">Its style</param>
		/// <param name="scheme">The city's scheme</param>
		/// <param name="color">Set to its color</param>
		/// <param name="item">Set to what it is, like "cape"</param>
		/// <returns>True when it's in the city's colors</returns>
		internal static bool Matches(string prefab, int variant, CityColors.Scheme scheme, out string color, out string item)
		{
			color = null;
			item = null;
			if (prefab == CityColors.CapePrefab)
			{
				if (scheme.Capes == null || System.Array.IndexOf(scheme.Capes, variant) < 0 || variant < 0 || variant >= CapeColors.Length)
				{
					return(false);
				}
				color = CapeColors[variant];
				item = "cape";
				return(true);
			}
			if (prefab == null || !Clothes.TryGetValue(prefab, out KeyValuePair<string, string> worn) || worn.Key != scheme.Name)
			{
				return(false);
			}
			color = worn.Key;
			item = worn.Value;
			return(true);
		}

		/// <summary>
		/// Fills in a line for a player wearing a piece of clothing of a color
		/// </summary>
		/// <param name="line">The line (see Lines)</param>
		/// <param name="name">The player's name</param>
		/// <param name="color">The clothing's color</param>
		/// <param name="item">What it is, like "cape"</param>
		/// <returns>The line filled in</returns>
		internal static string Fill(string line, string name, string color, string item)
		{
			string capital = char.ToUpperInvariant(color[0]) + color.Substring(1);
			return(string.Format(line, name, color, item, capital));
		}

		/// <summary>
		/// Picks what a city's viking says to a player it knows who talks to it in the city's colors, now and then - about
		/// one of the pieces they wear that's in them, at random, their cape, tunic or dress, or cap
		/// </summary>
		/// <param name="village">The viking's village</param>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string Chat(Village village, Player player)
		{
			if (village == null || !village.IsCity() || village.Zdo == null || Random.value >= ChatChance)
			{
				return(null);
			}
			CityColors.Scheme scheme = CityColors.Of(village.Zdo);
			List<KeyValuePair<string, string>> matches = new List<KeyValuePair<string, string>>();
			foreach (int slot in new[] { ZDOVars.s_shoulderItem, ZDOVars.s_chestItem, ZDOVars.s_helmetItem })
			{
				GameObject worn = WornGear.Item(player, slot);
				int variant = ((slot == ZDOVars.s_shoulderItem) ? WornGear.ShoulderVariant(player) : 0);
				if (worn != null && Matches(worn.name, variant, scheme, out string color, out string item))
				{
					matches.Add(new KeyValuePair<string, string>(color, item));
				}
			}
			if (matches.Count == 0)
			{
				return(null);
			}
			KeyValuePair<string, string> pick = matches[Random.Range(0, matches.Count)];
			return(Fill(LineMemory.Choose(Lines), player.GetPlayerName(), pick.Key, pick.Value));
		}
	}
}
