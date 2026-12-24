namespace KrionaDevTools
{
	/// <summary>
	/// What Kriona Dev Tools tells Recent Logins about who can use it (see DevTools there), so its cards only say a
	/// character was in dev mode while they can use zz_dev
	/// </summary>
	/// <remarks>
	/// Recent Logins finds these methods by name and parameters, so each is kept for as long as the mod is released - a
	/// new version can add methods, but never remove one or change its name, parameters or return type, since an older
	/// version of Recent Logins still calls it
	/// </remarks>
	public static class Link
	{
		/// <summary>
		/// Checks whether a character can use the mod's commands, whether or not they're being played
		/// </summary>
		/// <param name="characterName">The character's name</param>
		/// <returns>True when the mod's Enabled setting is on and AllowedCharacters allows them</returns>
		public static bool CanUse(string characterName)
		{
			return(AllowedCharacters.CanUse(characterName));
		}
	}
}
