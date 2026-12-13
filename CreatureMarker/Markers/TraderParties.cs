namespace CreatureMarker
{
	/// <summary>
	/// Finds the members of a Viking Villages wandering trader's party - the trader and their guard, Vikings or the game's
	/// Dvergr - by the role Viking Villages keeps on their ZDOs, so their markers are never grouped: a Dvergr trader and
	/// a Dvergr guard can share a prefab, and grouping them would hide the trader behind the guard's marker. Without
	/// Viking Villages no creature has the role
	/// </summary>
	internal static class TraderParties
	{
		/// <summary>
		/// Viking Villages' ZDO key for a party member's role, which never changes
		/// </summary>
		private static readonly int RoleKey = "kriona.VikingVillages.merchantRole".GetStableHashCode();

		/// <summary>
		/// Checks whether a creature is of a wandering trader's party
		/// </summary>
		/// <param name="character">The creature</param>
		/// <returns>True when it is</returns>
		public static bool InParty(Character character)
		{
			if (character == null || character.m_nview == null || !character.m_nview.IsValid())
			{
				return(false);
			}
			return(character.m_nview.GetZDO().GetInt(RoleKey, 0) != 0);
		}
	}
}
