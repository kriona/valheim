namespace VikingVillages
{
	/// <summary>
	/// What a viking says walking past a player's Skelett, raised with the Dead Raiser, that a player named after it (see
	/// VillageLifeSkeletonNamesake)
	/// </summary>
	internal static class SkeletonNamesakeSpeech
	{
		/// <summary>
		/// The prefab of the Skelett a player raises with the Dead Raiser
		/// </summary>
		internal const string SkeletonPrefab = "Skeleton_Friendly";

		/// <summary>
		/// What the viking says
		/// </summary>
		internal static readonly string[] Lines =
		{
			"...that's a little eerie.",
			"I hope I look that good when I'm dead.",
			"Someone named a skeleton after me. I'm choosing to be flattered.",
			"Same name as me. I hope it's not the same fate.",
			"Is that a warning or a compliment?",
			"If anyone asks, I'm the one with skin.",
			"That's me if I skip one more meal.",
			"Who's been naming the dead after me?",
			"It's got my name. Does it have my luck too?"
		};

		/// <summary>
		/// Checks whether a Skelett's name is a viking's - its whole name or its first name, without its byname (see
		/// VikingNames.CallName), ignoring case and the spaces around it
		/// </summary>
		/// <param name="vikingName">The viking's whole name, like "Rolf the Red"</param>
		/// <param name="skeletonName">The name a player gave the Skelett, or "" when it has none</param>
		/// <returns>True when it is</returns>
		internal static bool SameName(string vikingName, string skeletonName)
		{
			string named = (skeletonName ?? "").Trim();
			string whole = (vikingName ?? "").Trim();
			if (named.Length == 0 || whole.Length == 0)
			{
				return(false);
			}
			return(string.Equals(named, whole, System.StringComparison.OrdinalIgnoreCase) || string.Equals(named, VikingNames.CallName(whole).Trim(), System.StringComparison.OrdinalIgnoreCase));
		}
	}
}
