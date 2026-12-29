namespace VikingVillages
{
	/// <summary>
	/// Which crops a viking tending the fields works, and in what order - in a city the flax waits until a farm's other
	/// crops are done, for all but the Weaver, who tends only the flax (see PLAINS_CITIES.md's Farmer)
	/// </summary>
	internal static class CityFieldWork
	{
		/// <summary>
		/// The flax's prefab name - it's the crop, what a harvest gives and what its spots are planted with
		/// </summary>
		internal const string Flax = "Flax";

		/// <summary>
		/// Which crops of the fields count
		/// </summary>
		internal enum Part
		{
			All,
			AllButFlax,
			Flax
		}

		private static readonly Part[] FlaxLast = { Part.AllButFlax, Part.Flax };

		/// <summary>
		/// Works out which crops a viking works in the fields - the Weaver only the flax, one working late all but the
		/// flax, which no one is kept from their evening for, and anyone else all of them
		/// </summary>
		/// <param name="flaxOnly">Whether it only tends the flax, as a city's Weaver</param>
		/// <param name="late">Whether it's working late</param>
		/// <returns>The crops</returns>
		internal static Part Works(bool flaxOnly, bool late)
		{
			if (flaxOnly)
			{
				return(Part.Flax);
			}
			return(late ? Part.AllButFlax : Part.All);
		}

		/// <summary>
		/// Splits the crops a viking works into turns, each harvested and planted before the next - in a city the flax
		/// after the rest, and in a village all of them together
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="works">The crops it works (see Works)</param>
		/// <returns>The turns, in order - not to be changed</returns>
		internal static Part[] Turns(bool city, Part works)
		{
			return((city && works == Part.All) ? FlaxLast : new[] { works });
		}

		/// <summary>
		/// Checks whether a crop is among some crops
		/// </summary>
		/// <param name="crops">The crops</param>
		/// <param name="crop">The crop's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Takes(Part crops, string crop)
		{
			return(crops == Part.All || (crop == Flax) == (crops == Part.Flax));
		}

		/// <summary>
		/// Checks whether a viking who has turned to a farm's flax finishes it before looking at the other crops again,
		/// so a spot another viking frees up elsewhere doesn't send it back and forth between the fields - not the
		/// Weaver, who has no other crop to go back to, nor one working late, who leaves the flax
		/// </summary>
		/// <param name="works">The crops it works (see Works)</param>
		/// <param name="flaxFarm">The farm whose flax it turned to, or -1 for none</param>
		/// <returns>True when it does</returns>
		internal static bool FinishesFlax(Part works, int flaxFarm)
		{
			return(works == Part.All && flaxFarm >= 0);
		}
	}
}
