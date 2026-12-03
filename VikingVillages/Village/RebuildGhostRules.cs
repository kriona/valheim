namespace VikingVillages
{
	/// <summary>
	/// When a player's placement ghost snaps onto the see-through copy of a village piece waiting to be built back (see
	/// RebuildGhosts)
	/// </summary>
	internal static class RebuildGhostRules
	{
		/// <summary>
		/// How near where the piece stood the placement ghost has to come, by the game's own placing, to snap onto it, in
		/// meters
		/// </summary>
		internal const float SnapReach = 1f;

		/// <summary>
		/// How far past the first thing the player's aim hits the copy can still be, for a copy whose edge lies just
		/// inside a wall or the ground beside it, in meters
		/// </summary>
		internal const float BehindSlack = 0.25f;

		/// <summary>
		/// Checks whether the player aims at a copy - the camera's ray reaching it before anything solid, or no more than
		/// BehindSlack past, and where the ray meets it within the player's building reach of their eye, as the game
		/// measures where they place a piece (Player.PieceRayTest)
		/// </summary>
		/// <param name="toCopy">How far along the camera's ray it meets the copy, in meters</param>
		/// <param name="solidHit">Whether the ray hits anything solid</param>
		/// <param name="toSolid">How far along the ray it does, in meters</param>
		/// <param name="eyeToCopy">How far from the player's eye the ray meets the copy, in meters</param>
		/// <param name="reach">How far the player can place the piece from their eye, in meters</param>
		/// <returns>True when they aim at it</returns>
		internal static bool Aimed(float toCopy, bool solidHit, float toSolid, float eyeToCopy, float reach)
		{
			return(eyeToCopy < reach && (!solidHit || toCopy <= toSolid + BehindSlack));
		}

		/// <summary>
		/// Checks whether a copy the player aims at is a better pick than the best so far - nearer along the camera's ray
		/// </summary>
		/// <param name="toCopy">How far along the ray it meets this copy, in meters</param>
		/// <param name="best">How far along the ray it meets the best so far, in meters, or below 0 when there's none</param>
		/// <returns>True when it is</returns>
		internal static bool Better(float toCopy, float best)
		{
			return(best < 0f || toCopy < best);
		}
	}
}
