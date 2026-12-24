using System;
using Kriona.Vikings;

namespace RecentLogins.Logins
{
	/// <summary>
	/// Asks Kriona Dev Tools, through its Link class, which characters can use its zz_dev command
	/// </summary>
	internal static class DevTools
	{
		private static readonly ModLink link = new ModLink("kriona.KrionaDevTools", "KrionaDevTools.Link");

		/// <summary>
		/// Checks whether Kriona Dev Tools lets a character use zz_dev, by its settings as they are now
		/// </summary>
		/// <param name="characterName">The character's name</param>
		/// <returns>True when it does, or when it isn't installed or its version can't say</returns>
		public static bool Allows(string characterName)
		{
			Func<string, bool> canUse = link.Get<Func<string, bool>>("CanUse");
			return(canUse == null || canUse(characterName));
		}
	}
}
