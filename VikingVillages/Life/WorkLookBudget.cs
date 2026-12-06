namespace VikingVillages
{
	/// <summary>
	/// Spreads the vikings' looks for work over frames, so many vikings looking in the same frame don't hold it up -
	/// the first look in a frame always goes ahead, and the rest only while the frame's looks have taken less than its
	/// budget, or once the viking has waited long enough (see VillageLife.MayLookForWork)
	/// </summary>
	internal class WorkLookBudget
	{
		private readonly double frameMs;
		private readonly float maxWait;
		private int frame = -1;
		private double spentMs;
		private int looks;

		/// <summary>
		/// Makes the budget
		/// </summary>
		/// <param name="frameMs">How long the looks in one frame may take before the rest wait, in milliseconds</param>
		/// <param name="maxWait">How long a viking waits at most before it looks anyway, in seconds</param>
		internal WorkLookBudget(double frameMs, float maxWait)
		{
			this.frameMs = frameMs;
			this.maxWait = maxWait;
		}

		/// <summary>
		/// Checks whether a viking may look for work now
		/// </summary>
		/// <param name="now">The frame it's in</param>
		/// <param name="waited">How long it has waited to look, in seconds, or 0 when it hasn't</param>
		/// <returns>True when it may</returns>
		internal bool Allows(int now, float waited)
		{
			StartFrame(now);
			return(looks == 0 || spentMs < frameMs || waited >= maxWait);
		}

		/// <summary>
		/// Adds a look that went ahead to the frame's
		/// </summary>
		/// <param name="now">The frame it's in</param>
		/// <param name="ms">How long it took, in milliseconds</param>
		internal void Spend(int now, double ms)
		{
			StartFrame(now);
			looks++;
			spentMs += ms;
		}

		/// <summary>
		/// Starts counting afresh once a new frame has begun
		/// </summary>
		/// <param name="now">The frame it's in</param>
		private void StartFrame(int now)
		{
			if (now == frame)
			{
				return;
			}
			frame = now;
			spentMs = 0d;
			looks = 0;
		}
	}
}
