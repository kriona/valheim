namespace VikingVillages
{
	/// <summary>
	/// The rules for when a living viking may start its next attack - worked out apart from the game so they can be
	/// tested
	/// </summary>
	internal static class SwingRules
	{
		/// <summary>
		/// The longest a viking waits for the animation of an attack it has started before it may start another, in
		/// seconds - a little longer than the longest move from one pose to another that holds an attack's animation up,
		/// into the water at 0.54 seconds. Lowering a shield takes 0.25
		/// </summary>
		internal const float AnimationWaitMost = 0.6f;

		/// <summary>
		/// Checks whether an attack a viking has started still waits for its animation to begin. The game counts a viking
		/// as attacking only once the animation has begun (see Humanoid.InAttack), so until then it would let another
		/// attack take the first one's place
		/// </summary>
		/// <param name="done">Whether the attack is over</param>
		/// <param name="begun">Whether its animation has begun</param>
		/// <param name="since">How long ago it started, in seconds</param>
		/// <returns>True while it waits, for AnimationWaitMost seconds at most</returns>
		internal static bool AwaitsAnimation(bool done, bool begun, float since)
		{
			return(!done && !begun && since < AnimationWaitMost);
		}
	}
}
