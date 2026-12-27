using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's AI, which fights like a zombie viking's and wanders around its post like the dvergr - it stays
	/// angry at a player who hurt it or a dvergr near it, the same as they do - turns the viking to a player it greets
	/// or answers and has it pick up better gear (see DvergrLife), runs it out of a fire's flames in a village (see
	/// FireDodge) and lets its paths up and down ladders (see LadderLinks) and over the jumps it can make (see JumpLinks)
	/// </summary>
	internal class DvergrVikingAI : VikingAI
	{
		/// <summary>
		/// The viking's life with the dvergr, found the first time it's needed
		/// </summary>
		private DvergrLife life;

		/// <summary>
		/// Lets the viking's paths up and down ladders (see LadderLinks) and over the jumps it can make (see JumpLinks),
		/// which only the living vikings' take
		/// </summary>
		protected override void StartPathing()
		{
			NavmeshRoofs.StartAvoiding(0, LadderLinks.AreaMask | JumpLinks.AreaMask);
		}

		/// <summary>
		/// Leaves the ladders and jumps out of the paths of the creatures that come after it
		/// </summary>
		protected override void StopPathing()
		{
			NavmeshRoofs.StopAvoiding();
		}

		/// <summary>
		/// Has the viking jump where its path does (see DvergrLife.UpdateLinkJump), run out of a fire's flames in a village
		/// (see FireDodge), or while it has nothing to fight, face a player it greeted or answered or fetch better gear
		/// lying near it (see DvergrLife.UpdateGear), in place of the game's update
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True to skip the game's update</returns>
		protected override bool TakeOver(float dt)
		{
			if (life == null)
			{
				life = GetComponent<DvergrLife>();
			}
			// Only the owner moves it, while this runs on every client
			bool owned = (life != null && m_nview.IsValid() && m_nview.IsOwner());
			if (owned && life.UpdateLinkJump())
			{
				return(true);
			}
			if (FireDodge.Update(this))
			{
				return(true);
			}
			return((life != null && life.UpdateFacing()) || (owned && life.UpdateGear(dt)));
		}
	}
}
