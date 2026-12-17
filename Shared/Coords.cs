using System.Globalization;
using UnityEngine;

namespace Kriona.Shared
{
	/// <summary>
	/// Writes a position for the log in the order the game's goto command takes it - x, then z, then the height - so
	/// the first two numbers of "(2411 -2595 38)" go after "goto" as they are
	/// </summary>
	internal static class Coords
	{
		/// <summary>
		/// Writes a position as "(x z y)"
		/// </summary>
		/// <param name="position">The position</param>
		/// <param name="format">The number format for each coordinate, like "F0" or "F1"</param>
		/// <returns>The position's text</returns>
		public static string Of(Vector3 position, string format = "F0")
		{
			return("(" + position.x.ToString(format, CultureInfo.InvariantCulture) + " " + position.z.ToString(format, CultureInfo.InvariantCulture) + " " + position.y.ToString(format, CultureInfo.InvariantCulture) + ")");
		}
	}
}
