namespace VikingVillages
{
	/// <summary>
	/// Works out when a village waiting for the objects around it to load can go on - once none are missing, or once
	/// none more have loaded for StallMax seconds, so an object that never loads can't hold it up for good
	/// </summary>
	internal class AreaWait
	{
		/// <summary>
		/// How many seconds can go by with no more of the objects loading before the village goes on without the rest
		/// </summary>
		internal const float StallMax = 30f;

		/// <summary>
		/// How many seconds can go by between looks before the wait starts over, as when the player left and came back
		/// </summary>
		internal const float LookGapMax = 5f;

		private int fewest = int.MaxValue;
		private float progressAt;
		private float lookedAt = float.NegativeInfinity;

		/// <summary>
		/// Whether the village goes on without the objects still missing
		/// </summary>
		public bool GaveUp { get; private set; }

		/// <summary>
		/// Takes a look at how many objects are missing. Only a new fewest counts as progress, so creatures coming and
		/// going don't draw the wait out
		/// </summary>
		/// <param name="missing">How many objects haven't loaded</param>
		/// <param name="making">Whether the game is loading objects, which it only does once the ground around the player
		/// has loaded</param>
		/// <param name="now">The time, in seconds</param>
		/// <returns>True when the village can go on</returns>
		public bool Look(int missing, bool making, float now)
		{
			if (now - lookedAt > LookGapMax)
			{
				fewest = int.MaxValue;
				GaveUp = false;
			}
			lookedAt = now;
			if (missing == 0 || GaveUp)
			{
				return(true);
			}
			if (missing < fewest || !making)
			{
				fewest = System.Math.Min(fewest, missing);
				progressAt = now;
				return(false);
			}
			GaveUp = (now - progressAt >= StallMax);
			return(GaveUp);
		}
	}
}
