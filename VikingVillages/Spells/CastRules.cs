namespace VikingVillages
{
	/// <summary>
	/// What a mage's cast would do to the village's building pieces, from best to worst
	/// </summary>
	internal enum CastHarm
	{
		/// <summary>
		/// It hits none of them
		/// </summary>
		None,

		/// <summary>
		/// It hits some, none of them below CastRules.WornShare of its health
		/// </summary>
		Sound,

		/// <summary>
		/// It hits one below CastRules.WornShare of its health
		/// </summary>
		Worn
	}

	/// <summary>
	/// When a mage casts its attack staff and when it fights with its knife instead, to spare the village's building
	/// pieces
	/// </summary>
	internal static class CastRules
	{
		/// <summary>
		/// The share of its health below which a piece is too worn for a mage to cast where it would be hit
		/// </summary>
		public const float WornShare = 0.5f;

		/// <summary>
		/// Adds a piece a cast would hit to what the cast would do
		/// </summary>
		/// <param name="harm">What it would do to the pieces before this one</param>
		/// <param name="health">The share of its health the piece has</param>
		/// <returns>What it would do to all of them</returns>
		internal static CastHarm With(CastHarm harm, float health)
		{
			if (harm == CastHarm.Worn || health < WornShare)
			{
				return(CastHarm.Worn);
			}
			return(CastHarm.Sound);
		}

		/// <summary>
		/// Checks whether a mage may cast - whenever the cast hits no worn piece, or its life depends on it
		/// </summary>
		/// <param name="harm">What the cast would do to the village's pieces</param>
		/// <param name="forLife">Whether it's near death and the cast hits an enemy after it</param>
		/// <returns>True when it may</returns>
		internal static bool MayCast(CastHarm harm, bool forLife)
		{
			return(forLife || harm != CastHarm.Worn);
		}

		/// <summary>
		/// Checks whether a mage takes its knife to an enemy until a shot opens up - when its cast would hit a worn piece,
		/// or too few of its shots would hit an enemy that's right up close
		/// </summary>
		/// <param name="harm">What the cast would do to the village's pieces</param>
		/// <param name="clear">Whether enough of its shots would hit the enemy</param>
		/// <param name="close">Whether the enemy is close enough to fight hand to hand</param>
		/// <param name="forLife">Whether it's near death and the enemy is after it</param>
		/// <returns>True when it does</returns>
		internal static bool TakesKnife(CastHarm harm, bool clear, bool close, bool forLife)
		{
			return(!MayCast(harm, forLife) || (!clear && close));
		}
	}
}
