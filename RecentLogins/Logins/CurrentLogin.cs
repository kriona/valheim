namespace RecentLogins.Logins
{
	/// <summary>
	/// Works out the login of the game being played, from its character and world
	/// </summary>
	internal static class CurrentLogin
	{
		/// <summary>
		/// Makes a login of the character and the world they're in, with the server it's on when it isn't the player's own
		/// </summary>
		/// <param name="game">The game</param>
		/// <returns>The login, with the latest boss the character has killed, or null while the character or world isn't
		/// known</returns>
		public static Login Make(Game game)
		{
			PlayerProfile profile = game.GetPlayerProfile();
			ZNet net = ZNet.instance;
			if (profile == null || net == null)
			{
				return(null);
			}
			Login login = new Login
			{
				CharacterFile = profile.GetFilename(),
				CharacterName = profile.GetName(),
				Boss = BossReader.Killed(profile)
			};
			if (net.IsServer())
			{
				World world = net.GetWorld();
				if (world == null)
				{
					return(null);
				}
				login.WorldFile = world.m_worldName;
				login.WorldName = world.m_name;
			}
			else
			{
				login.WorldName = net.GetWorldName() ?? "";
				JoiningServer.Current(out login.ServerKey, out login.ServerName);
			}
			return(login);
		}
	}
}
