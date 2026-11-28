using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace LockSigns.Locking
{
	/// <summary>
	/// Names locked signs by where they stand and reads and writes the list of names kept on the player
	/// </summary>
	/// <remarks>
	/// A sign's ZDOID is renumbered each time the world loads, but its position is saved exactly, so the position to
	/// the nearest centimeter names the same sign every time
	/// </remarks>
	internal static class LockList
	{
		/// <summary>
		/// The name of a sign standing at a position
		/// </summary>
		/// <param name="position">The sign's position</param>
		/// <returns>The position in centimeters, as "x,y,z"</returns>
		public static string Key(Vector3 position)
		{
			return(Centimeters(position.x) + "," + Centimeters(position.y) + "," + Centimeters(position.z));
		}

		/// <summary>
		/// A coordinate rounded to the nearest centimeter, written the same way in every language
		/// </summary>
		/// <param name="value">The coordinate in meters</param>
		/// <returns>The whole number of centimeters</returns>
		private static string Centimeters(float value)
		{
			return(Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture));
		}

		/// <summary>
		/// Reads a list of sign names written by Join
		/// </summary>
		/// <param name="text">The names separated by ";", or null</param>
		/// <returns>The names, empty when there are none</returns>
		public static HashSet<string> Parse(string text)
		{
			HashSet<string> keys = new HashSet<string>();
			if (string.IsNullOrEmpty(text))
			{
				return(keys);
			}
			foreach (string key in text.Split(';'))
			{
				string trimmed = key.Trim();
				if (trimmed.Length > 0)
				{
					keys.Add(trimmed);
				}
			}
			return(keys);
		}

		/// <summary>
		/// Writes a list of sign names, sorted so the same names always give the same text
		/// </summary>
		/// <param name="keys">The names to write</param>
		/// <returns>The names separated by ";"</returns>
		public static string Join(IEnumerable<string> keys)
		{
			return(string.Join(";", keys.OrderBy(key => key, System.StringComparer.Ordinal)));
		}
	}
}
