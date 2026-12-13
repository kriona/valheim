using System;
using System.Collections.Generic;

namespace RecentLogins.Logins
{
	/// <summary>
	/// The bosses, in the order they're fought from the Meadows to the Ashlands, by the names the game records a
	/// character's kills of them under
	/// </summary>
	internal static class Bosses
	{
		public const string Eikthyr = "$enemy_eikthyr";
		public const string Elder = "$enemy_gdking";
		public const string Bonemass = "$enemy_bonemass";
		public const string Moder = "$enemy_dragon";
		public const string Yagluth = "$enemy_goblinking";
		public const string Queen = "$enemy_seekerqueen";
		public const string Fader = "$enemy_fader";

		/// <summary>
		/// Every boss, first fought first
		/// </summary>
		public static readonly string[] Order = { Eikthyr, Elder, Bonemass, Moder, Yagluth, Queen, Fader };

		/// <summary>
		/// How far along a boss is - matched ignoring case and spaces around it, as the game's main menu matches a
		/// character's kills
		/// </summary>
		/// <param name="boss">The boss's name, or null or empty for none</param>
		/// <returns>1 for Eikthyr up to Order's length for Fader, or 0 for none or a creature that isn't one of them</returns>
		public static int Rank(string boss)
		{
			if (string.IsNullOrEmpty(boss))
			{
				return(0);
			}
			string name = boss.Trim();
			return(Array.FindIndex(Order, b => string.Equals(b, name, StringComparison.OrdinalIgnoreCase)) + 1);
		}

		/// <summary>
		/// The later of two bosses
		/// </summary>
		/// <param name="a">One boss, or empty for none</param>
		/// <param name="b">The other boss, or empty for none</param>
		/// <returns>The later one, as Order names it, or empty when neither is a boss</returns>
		public static string Strongest(string a, string b)
		{
			int rank = Math.Max(Rank(a), Rank(b));
			return((rank > 0) ? Order[rank - 1] : "");
		}

		/// <summary>
		/// The latest boss among a character's kills
		/// </summary>
		/// <param name="kills">How many of each creature the character has killed, by its name</param>
		/// <returns>The boss, or empty when they've killed none</returns>
		public static string Latest(IEnumerable<KeyValuePair<string, float>> kills)
		{
			string latest = "";
			foreach (KeyValuePair<string, float> kill in kills)
			{
				if (kill.Value > 0f)
				{
					latest = Strongest(latest, kill.Key);
				}
			}
			return(latest);
		}
	}
}
