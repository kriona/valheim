using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The beds each viking a client runs couldn't get to, which it passes over for a game day from then - so a viking
	/// whose bed stands on a floor cut off from the rest of the house, like one up stairs the navmesh doesn't cover,
	/// sleeps in another bed rather than losing its bed and sitting on the floor every night, and tries its own again
	/// the next night in case the way there is open by then
	/// </summary>
	/// <remarks>
	/// The times are passed in, so the rule can be tested outside the game
	/// </remarks>
	internal class UnreachableBeds
	{
		/// <summary>
		/// Until when each viking passes over each bed it couldn't get to, in the game's seconds
		/// </summary>
		private readonly Dictionary<ZDOID, Dictionary<ZDOID, double>> passedOver = new Dictionary<ZDOID, Dictionary<ZDOID, double>>();

		/// <summary>
		/// Notes that a viking couldn't get to a bed, so it passes the bed over for a day from now, and forgets every
		/// bed whose day is over
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="bed">The bed</param>
		/// <param name="now">The game's time now, in seconds</param>
		/// <param name="day">How long a game day lasts, in seconds</param>
		public void Note(ZDOID viking, ZDOID bed, double now, double day)
		{
			Prune(now);
			if (!passedOver.TryGetValue(viking, out Dictionary<ZDOID, double> beds))
			{
				beds = new Dictionary<ZDOID, double>();
				passedOver[viking] = beds;
			}
			beds[bed] = now + day;
		}

		/// <summary>
		/// Checks whether a viking passes over a bed, since it couldn't get to it less than a day ago
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="bed">The bed</param>
		/// <param name="now">The game's time now, in seconds</param>
		/// <returns>True when it does</returns>
		public bool PassesOver(ZDOID viking, ZDOID bed, double now)
		{
			return(passedOver.TryGetValue(viking, out Dictionary<ZDOID, double> beds) && beds.TryGetValue(bed, out double until) && now < until);
		}

		/// <summary>
		/// Forgets every bed whose day is over, and every viking with none left
		/// </summary>
		/// <param name="now">The game's time now, in seconds</param>
		private void Prune(double now)
		{
			List<ZDOID> done = new List<ZDOID>();
			foreach (KeyValuePair<ZDOID, Dictionary<ZDOID, double>> viking in passedOver)
			{
				List<ZDOID> over = new List<ZDOID>();
				foreach (KeyValuePair<ZDOID, double> bed in viking.Value)
				{
					if (now >= bed.Value)
					{
						over.Add(bed.Key);
					}
				}
				foreach (ZDOID bed in over)
				{
					viking.Value.Remove(bed);
				}
				if (viking.Value.Count == 0)
				{
					done.Add(viking.Key);
				}
			}
			foreach (ZDOID viking in done)
			{
				passedOver.Remove(viking);
			}
		}

		/// <summary>
		/// Counts the vikings with a bed noted, whether or not its day is over, for the tests
		/// </summary>
		/// <returns>How many there are</returns>
		internal int VikingsNoted()
		{
			return(passedOver.Count);
		}
	}
}
