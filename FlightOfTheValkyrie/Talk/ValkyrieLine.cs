namespace FlightOfTheValkyrie
{
	/// <summary>
	/// When a valkyrie says a line, for the lines other mods add (see ValkyrieApi.AddLines)
	/// </summary>
	/// <remarks>
	/// Mods are built with these numbers, so each keeps its own and a new one goes last
	/// </remarks>
	public enum ValkyrieLine
	{
		/// <summary>
		/// Telling a player her name before she's befriended. The line needs {0} where her name goes
		/// </summary>
		WildIntroduction = 0,

		/// <summary>
		/// Telling a player her name once she's befriended. The line needs {0} where her name goes
		/// </summary>
		BefriendedIntroduction = 1,

		/// <summary>
		/// Answering a player who knows her name before she's befriended
		/// </summary>
		WildAnswer = 2,

		/// <summary>
		/// Answering a player who knows her name once she's befriended
		/// </summary>
		BefriendedAnswer = 3,

		/// <summary>
		/// Answering a player while she belongs to a Viking Villages traveler. The player can't ride her, so the line
		/// shouldn't offer to fly
		/// </summary>
		TravelerAnswer = 4,

		/// <summary>
		/// Answering a player while she's befriended and hungry
		/// </summary>
		HungryAnswer = 5,

		/// <summary>
		/// Catching her rider as they fall
		/// </summary>
		Catch = 6,

		/// <summary>
		/// Refusing to spin where it would hit buildings
		/// </summary>
		NotHere = 7,

		/// <summary>
		/// Answering a player who waves to her
		/// </summary>
		Wave = 8,

		/// <summary>
		/// Answering a player who calls her over
		/// </summary>
		ComeHere = 9,

		/// <summary>
		/// Answering a player who points out an enemy
		/// </summary>
		Point = 10
	}
}
