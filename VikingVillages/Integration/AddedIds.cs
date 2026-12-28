using System;
using System.Collections.Generic;
using System.Linq;

namespace VikingVillages
{
	/// <summary>
	/// The IDs of what other mods add, like events and jobs, which are saved and sent as the player's game joins a server
	/// </summary>
	internal static class AddedIds
	{
		/// <summary>
		/// Finds what's wrong with an ID
		/// </summary>
		/// <param name="id">The ID</param>
		/// <param name="taken">The IDs already added of the same thing</param>
		/// <param name="what">What it's the ID of, like "an event"</param>
		/// <param name="example">An ID it could be, like "mymod.feast"</param>
		/// <returns>What's wrong, or null when it can be used</returns>
		public static string Problem(string id, List<string> taken, string what, string example)
		{
			if (string.IsNullOrEmpty(id) || !id.All((char letter) => char.IsLetterOrDigit(letter) || letter == '.' || letter == '-' || letter == '_'))
			{
				return("its ID can only have letters, digits, dots, dashes and underscores");
			}
			if (id.IndexOf('.') <= 0)
			{
				// Nothing of the mod's own has a dot in its ID, and nor do the commands' words, so an added one is never taken
				// for them
				return("its ID needs your mod's name and a dot at the start, like " + example);
			}
			if (taken.Exists((string other) => string.Equals(other, id, StringComparison.OrdinalIgnoreCase)))
			{
				return("there's already " + what + " with its ID");
			}
			return(null);
		}
	}
}
