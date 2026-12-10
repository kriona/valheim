namespace VikingVillages
{
	/// <summary>
	/// A viking dropping everything it's doing for a debug command that takes it over (see ForcedShake)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Drops everything the viking is doing - its job, its seat or bed, its fight, the player it faces, and any walk
		/// back into its village, out of a pen or back to where its profession keeps it - so it picks its day up afresh
		/// once the command lets go of it
		/// </summary>
		/// <param name="why">Why, for the log</param>
		internal void DropEverything(string why)
		{
			Interrupt(why);
			Detach();
			ai.m_targetCreature = null;
			ai.m_targetStatic = null;
			greeting = null;
			shakenBy = null;
			pointLookUntil = 0f;
			returning = false;
			walkingIn = false;
			gettingOutOfPen = false;
			cityReturning = false;
		}
	}
}
