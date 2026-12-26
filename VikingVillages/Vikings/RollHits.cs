using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The attacks finding what they hit now, of the kinds that tell a player they were dodged, so a viking one passes
	/// over for rolling is told too (see LivingVikingBody.IsDodgeInvincible)
	/// </summary>
	internal static class RollHits
	{
		/// <summary>
		/// Whose attacks they are, and whether each is a shot - the last is the one looking now, since one can start another
		/// </summary>
		private static readonly List<KeyValuePair<Character, bool>> finding = new List<KeyValuePair<Character, bool>>();

		/// <summary>
		/// Checks whether an attack is finding what it hits
		/// </summary>
		/// <param name="attacker">Set to whose it is, which may be null</param>
		/// <param name="shot">Set to whether it's a shot</param>
		/// <returns>True when one is</returns>
		public static bool Finding(out Character attacker, out bool shot)
		{
			bool any = (finding.Count > 0);
			attacker = (any ? finding[finding.Count - 1].Key : null);
			shot = (any && finding[finding.Count - 1].Value);
			return(any);
		}

		/// <summary>
		/// Notes that an attack starts finding what it hits
		/// </summary>
		/// <param name="attacker">Whose it is, or null when they're gone</param>
		/// <param name="shot">Whether it's a shot</param>
		public static void Begin(Character attacker, bool shot)
		{
			finding.Add(new KeyValuePair<Character, bool>(attacker, shot));
		}

		/// <summary>
		/// Notes that the last attack to start is done finding what it hits
		/// </summary>
		public static void End()
		{
			if (finding.Count > 0)
			{
				finding.RemoveAt(finding.Count - 1);
			}
		}
	}
}
