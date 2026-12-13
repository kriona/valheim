namespace RecentLogins.Logins
{
	/// <summary>
	/// Finds the latest boss a character has killed, from the kills their profile's stats count - every player who hurt
	/// a boss gets its kill, alone or with others
	/// </summary>
	internal static class BossReader
	{
		/// <summary>
		/// The latest boss a profile counts its character as having killed
		/// </summary>
		/// <param name="profile">The profile, or null</param>
		/// <returns>The boss's name (see Bosses), or empty for none</returns>
		public static string Killed(PlayerProfile profile)
		{
			PlayerProfile.PlayerStats stats = ((profile != null && profile.m_playerStats.Length > 0) ? profile.m_playerStats[0] : null);
			if (stats == null || stats.m_enemyStats.Length == 0 || stats.m_enemyStats[0] == null)
			{
				return("");
			}
			return(Bosses.Latest(stats.m_enemyStats[0]));
		}
	}
}
