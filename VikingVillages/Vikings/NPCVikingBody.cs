namespace VikingVillages
{
	/// <summary>
	/// An NPC viking's body - a peaceful villager who lives the way a player does, built on the body every such viking
	/// shares (see PlayerLikeVikingBody), but never takes up a weapon and keeps out of fights (see VillageLife.Peaceful)
	/// </summary>
	internal class NPCVikingBody : PlayerLikeVikingBody
	{
		/// <summary>
		/// Leaves dodging to those who fight, as an NPC viking runs from fights
		/// </summary>
		/// <returns>False</returns>
		public override bool Dodges()
		{
			return(false);
		}

		/// <summary>
		/// Leaves power attacks to those who fight, as an NPC viking only strikes back with its knife's normal blows when
		/// it's caught
		/// </summary>
		/// <returns>False</returns>
		protected override bool MayPowerAttack()
		{
			return(false);
		}
	}
}
