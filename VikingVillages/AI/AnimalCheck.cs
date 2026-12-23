namespace VikingVillages
{
	/// <summary>
	/// Tells animals, tamed or wild, from people and the monsters that walk on two legs like them, for who the vikings
	/// make way for at doors (see VikingDoors)
	/// </summary>
	/// <remarks>
	/// Neither the game's Humanoid component nor a creature's faction tells them apart - a boar, a hen, a wolf or a lox
	/// is a Humanoid and shares its faction with greydwarfs, fenrings or fulings. The way the body stands does: the game
	/// tilts an animal's body with the slope under it, while a player, a viking, a Dvergr or a greydwarf stays upright
	/// </remarks>
	internal static class AnimalCheck
	{
		/// <summary>
		/// The neck, an animal the game keeps upright on a slope
		/// </summary>
		private static readonly int NeckHash = "Neck".GetStableHashCode();

		/// <summary>
		/// The fuling carrying gems, which the game tilts with the slope like the deer
		/// </summary>
		private static readonly int GemFulingHash = "Goblin_Gem".GetStableHashCode();

		/// <summary>
		/// Checks whether a character is an animal rather than someone on two legs
		/// </summary>
		/// <param name="character">The character</param>
		/// <returns>True when it is</returns>
		public static bool IsAnimal(Character character)
		{
			ZNetView view = character.m_nview;
			int prefab = ((view != null && view.IsValid()) ? view.GetZDO().GetPrefab() : 0);
			return(IsAnimal(prefab, character.m_groundTilt, character.m_flying));
		}

		/// <summary>
		/// Works out whether a creature is an animal from the way its body stands - one that tilts with the slope under
		/// it or flies, like a bat or a drake
		/// </summary>
		/// <param name="prefab">The hash of its prefab name</param>
		/// <param name="tilt">How the game tilts its body with the ground</param>
		/// <param name="flying">Whether it flies</param>
		/// <returns>True when it is</returns>
		internal static bool IsAnimal(int prefab, Character.GroundTiltType tilt, bool flying)
		{
			if (prefab == NeckHash)
			{
				return(true);
			}
			if (prefab == GemFulingHash)
			{
				return(false);
			}
			return(flying || tilt != Character.GroundTiltType.None);
		}
	}
}
