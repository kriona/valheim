namespace LightColor
{
	/// <summary>
	/// Sums up the colors stored on the objects around a portal, so a change to any of them changes PortalPreview's
	/// fingerprint of the portal's surroundings
	/// </summary>
	/// <remarks>
	/// Each object's hash is added rather than chained, so the order the objects are found in doesn't matter
	/// </remarks>
	internal struct ColorFingerprint
	{
		private ulong sum;
		private int count;

		/// <summary>
		/// Adds an object's stored color
		/// </summary>
		/// <param name="userId">The user part of the object's ZDOID</param>
		/// <param name="id">The id part of the object's ZDOID</param>
		/// <param name="text">The color text stored on the object</param>
		public void Add(long userId, uint id, string text)
		{
			ulong hash = Mix((ulong)userId);
			hash = Mix(hash ^ id);
			hash = Mix(hash ^ (uint)text.GetStableHashCode());
			sum += hash;
			count++;
		}

		/// <summary>
		/// Mixes the colors added into a fingerprint
		/// </summary>
		/// <param name="fingerprint">PortalPreview's fingerprint of the objects around the portal</param>
		/// <returns>The fingerprint with the colors mixed in, or the fingerprint itself when no colors were added</returns>
		public ulong MixInto(ulong fingerprint)
		{
			if (count == 0)
			{
				return(fingerprint);
			}
			return(Mix(fingerprint ^ Mix(sum + (ulong)count)));
		}

		/// <summary>
		/// Scrambles a value so every bit of it affects every bit of the result (the SplitMix64 finalizer)
		/// </summary>
		/// <param name="value">The value</param>
		/// <returns>The scrambled value</returns>
		internal static ulong Mix(ulong value)
		{
			value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
			value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
			return(value ^ (value >> 31));
		}
	}
}
