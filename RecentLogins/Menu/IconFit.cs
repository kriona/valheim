namespace RecentLogins.Menu
{
	/// <summary>
	/// Sizes and places an inline icon in a card's text so it's centered on the line's capitals and digits, a little
	/// taller than them
	/// </summary>
	internal static class IconFit
	{
		/// <summary>
		/// How tall the icon stands, as a share of the font's capitals
		/// </summary>
		public const float CapShare = 1.15f;

		/// <summary>
		/// Height of a font's capitals as a share of its ascent, for a font that doesn't give its cap line
		/// </summary>
		public const float DefaultCapShare = 0.7f;

		/// <summary>
		/// Works out the scale TextMeshPro gives the icon's sprite character - it scales a sprite with no point size of
		/// its own to the font's ascent, so this brings it down to CapShare of the capitals
		/// </summary>
		/// <param name="capLine">The font's cap line, in its units, or 0 when it doesn't give one</param>
		/// <param name="ascentLine">The font's ascent line, in its units</param>
		/// <returns>The scale</returns>
		public static float CharacterScale(float capLine, float ascentLine)
		{
			if (ascentLine <= 0f)
			{
				return(1f);
			}
			float caps = ((capLine > 0f && capLine <= ascentLine) ? capLine / ascentLine : DefaultCapShare);
			return(CapShare * caps);
		}

		/// <summary>
		/// Works out how far above the baseline the top of the icon's glyph stands, in the glyph's own units, so the
		/// icon's middle is at the middle of the capitals - which holds for any font, as the glyph is scaled to the
		/// capitals' height times CapShare
		/// </summary>
		/// <param name="height">The glyph's height, in its own units</param>
		/// <returns>The glyph's top bearing</returns>
		public static float BearingY(float height)
		{
			return(height * (1f + CapShare) / (2f * CapShare));
		}
	}
}
