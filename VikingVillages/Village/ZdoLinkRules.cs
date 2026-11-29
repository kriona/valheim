namespace VikingVillages
{
	/// <summary>
	/// The rules of a link from one ZDO to another (see ZdoLink) - which ZDO it points at, and the tags that tell them
	/// apart - worked out apart from the game so they can be tested
	/// </summary>
	internal static class ZdoLinkRules
	{
		/// <summary>
		/// Checks whether a ZDO is the one a link points at - when the link notes a tag and the ZDO carries the same
		/// </summary>
		/// <param name="linkTag">The tag the link notes, or 0 when it points at nothing</param>
		/// <param name="targetTag">The tag the ZDO carries, or 0 when it has none</param>
		/// <returns>True when it is</returns>
		internal static bool Matches(long linkTag, long targetTag)
		{
			return(linkTag != 0L && targetTag == linkTag);
		}

		/// <summary>
		/// Makes a new tag for a ZDO a link points at - a random number, never 0, which stands for no tag
		/// </summary>
		/// <param name="random">Where the number comes from</param>
		/// <returns>The tag</returns>
		internal static long NewTag(System.Random random)
		{
			byte[] bytes = new byte[8];
			long tag = 0L;
			while (tag == 0L)
			{
				random.NextBytes(bytes);
				tag = System.BitConverter.ToInt64(bytes, 0);
			}
			return(tag);
		}
	}
}
