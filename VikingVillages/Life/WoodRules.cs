namespace VikingVillages
{
	/// <summary>
	/// The rules for how much of a village's wood its vikings leave for the rest of its work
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
	}
}
