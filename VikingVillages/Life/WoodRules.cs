namespace VikingVillages
{
	/// <summary>
	/// The rules for how much of a village's wood its vikings leave for the rest of its work, and when it's running low
	/// </summary>
	internal static class WoodRules
	{
		/// <summary>
		/// The wood a craft that can wait leaves the village, like arrows to train with (see VillageLife.HasArrowsToTrain)
		/// or those past the ones an archer needs (see VillageLife.MissingArrows)
		/// </summary>
		internal const int Kept = 40;

		/// <summary>
		/// Checks whether a village can spare the wood for a craft that can wait
		/// </summary>
		/// <param name="held">The wood the village has</param>
		/// <param name="takes">The wood the craft takes</param>
		/// <returns>True when the craft leaves it at least Kept</returns>
		internal static bool Spares(int held, int takes)
		{
			return(held - takes >= Kept);
		}

		/// <summary>
		/// Checks whether a village or city is running low on wood, so its quest for more goes ahead of its goal - holding
		/// less than CityBuying.LowShare of what it wants
		/// </summary>
		/// <param name="held">The wood it has</param>
		/// <param name="wanted">The wood it wants</param>
		/// <returns>True when it is</returns>
		internal static bool Low(int held, int wanted)
		{
			return(held < wanted * CityBuying.LowShare);
		}
	}
}
