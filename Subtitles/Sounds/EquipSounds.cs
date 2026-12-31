namespace Subtitles
{
	/// <summary>
	/// Remembers whether the player last put something on or took it off, since both play the same sound
	/// </summary>
	internal static class EquipSounds
	{
		/// <summary>
		/// The phrase of the sound's rule, shown for other players, whose game doesn't say which it was
		/// </summary>
		public const string AnyPhrase = "caption_changinggear";

		/// <summary>
		/// The phrase for what the player last did, from the game's texts
		/// </summary>
		public static string OwnPhrase { get; private set; } = AnyPhrase;

		/// <summary>
		/// Notes what the player did - putting on an item takes off the one in its place first, so the last one counts
		/// </summary>
		/// <param name="equipped">Whether an item was put on rather than taken off</param>
		public static void Note(bool equipped)
		{
			OwnPhrase = (equipped ? "hud_equipping" : "hud_unequipping");
		}
	}
}
