namespace VikingVillages
{
	/// <summary>
	/// What the Vikings of a Sailing ship say (see SailingShip and DIALOG.md) - all of them PC Vikings, so none of it
	/// goes for NPC Vikings
	/// </summary>
	internal static class SailingSpeech
	{
		/// <summary>
		/// What a Viking on a ship sailing past shouts to a player near it - about the sea serpents they hunt, the
		/// leviathans they look for and the edge of the world they sail to
		/// </summary>
		internal static readonly string[] PassingLines =
		{
			"Ho there! Seen any sea serpents about? We're hunting one!",
			"We're after serpents! Have you seen one break the water hereabouts?",
			"A serpent's scale for every one of us, that's the plan!",
			"Keep to the shallows, friend - we're baiting serpents out here!",
			"We're looking for a leviathan! Have you seen one?",
			"Somewhere out here a leviathan sleeps, and we mean to find it!",
			"Ever stood on a leviathan's back? We aim to!",
			"We're sailing to the edge of the world!",
			"Off to see where the sea falls away! Farewell!",
			"They say the world ends past the last shore. We're going to see it for ourselves!",
			"Valhalla waits past the edge of the world, and so do we!",
			"Hail, friend! Fair winds to you!",
			"Hail! A fine day to be out on the water!"
		};

		/// <summary>
		/// Picks what a Viking on a ship sailing past shouts to a player near it
		/// </summary>
		/// <returns>The line</returns>
		public static string Passing()
		{
			return(VikingSpeech.Pick(PassingLines, ""));
		}
	}
}
