namespace VikingVillages
{
	/// <summary>
	/// Picks which of a kind of slow thing - slow lists or slow single updates - the test log writes: the first after a
	/// quiet stretch at once, then the slowest of those that fall in the next Quiet seconds, once they're up, so a long
	/// one in a busy stretch is the one named rather than whichever came first
	/// </summary>
	internal class SlowLines
	{
		/// <summary>
		/// What Note tells the caller to do with a slow thing - write it now, build its line and Keep it as the slowest
		/// so far, or only count it
		/// </summary>
		internal enum Outcome
		{
			Write,
			Keep,
			Count
		}

		/// <summary>
		/// How long after a line no other is written, in seconds
		/// </summary>
		private readonly float quiet;

		/// <summary>
		/// What the things are called in the note of how many there were, like "slow updates"
		/// </summary>
		private readonly string noun;

		/// <summary>
		/// When the last line was written, how many slow things came since, and the slowest of them - its time, in
		/// seconds, and its line, in the part before the note of how many there were and the part after
		/// </summary>
		private float writtenAt = float.MinValue;
		private int since;
		private double heldSeconds;
		private string heldHead;
		private string heldTail;

		/// <summary>
		/// Makes the picker for a kind of slow thing
		/// </summary>
		/// <param name="quiet">How long after a line no other is written, in seconds</param>
		/// <param name="noun">What the things are called, like "slow updates"</param>
		public SlowLines(float quiet, string noun)
		{
			this.quiet = quiet;
			this.noun = noun;
		}

		/// <summary>
		/// Notes a slow thing - to be written now when the quiet stretch is over and none is kept, kept as the slowest
		/// when it's slower than the one kept, or else only counted
		/// </summary>
		/// <param name="seconds">How long it took</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>What to do with it - after Write, the caller writes its line, and after Keep it calls Keep</returns>
		public Outcome Note(double seconds, float now)
		{
			if (heldHead == null && now - writtenAt >= quiet)
			{
				writtenAt = now;
				since = 0;
				return(Outcome.Write);
			}
			since++;
			return((seconds > heldSeconds) ? Outcome.Keep : Outcome.Count);
		}

		/// <summary>
		/// Keeps a slow thing's line as the slowest since the last line, after Note gave Keep
		/// </summary>
		/// <param name="seconds">How long it took</param>
		/// <param name="head">Its line up to the note of how many there were</param>
		/// <param name="tail">Its line after that note</param>
		public void Keep(double seconds, string head, string tail)
		{
			heldSeconds = seconds;
			heldHead = head;
			heldTail = tail;
		}

		/// <summary>
		/// Takes the line kept as the slowest once the quiet stretch is over, or at any time when forced - with how many
		/// slow things it was the slowest of - starting a new quiet stretch
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="force">Whether to take it before the quiet stretch is over, as the run ends</param>
		/// <returns>The line, or null when none is kept or the stretch isn't over</returns>
		public string Take(float now, bool force)
		{
			if (heldHead == null || (!force && now - writtenAt < quiet))
			{
				return(null);
			}
			string line = heldHead + ((since > 1) ? ", the slowest of " + since + " " + noun + " since the last line" : "") + heldTail;
			writtenAt = now;
			since = 0;
			heldSeconds = 0.0;
			heldHead = null;
			heldTail = null;
			return(line);
		}
	}
}
