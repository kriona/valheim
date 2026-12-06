using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's AI, which fights like a zombie viking's and wanders around its post like the dvergr - it stays
	/// angry at a player who hurt it or a dvergr near it, the same as they do - turns the viking to a player it greets
	/// or answers (see DvergrLife), runs it out of a fire's flames in a village (see FireDodge) and lets its paths up
	/// and down ladders (see LadderLinks)
	/// </summary>
	internal class DvergrVikingAI : VikingAI
	{
		/// <summary>
		/// The viking's life with the dvergr, found the first time it's needed
		/// </summary>
		private DvergrLife life;

		/// <summary>
		/// Lets the viking's paths up and down ladders, which no other humanoid's take (see LadderLinks)
		/// </summary>
		protected override void StartPathing()
		{
			NavmeshRoofs.StartAvoiding(0, LadderLinks.AreaMask);
		}

		/// <summary>
		/// Leaves the ladders out of the paths of the creatures that come after it
		/// </summary>
		protected override void StopPathing()
		{
			NavmeshRoofs.StopAvoiding();
		}

		/// <summary>
		/// Has the viking run out of a fire's flames in a village (see FireDodge), or face a player it greeted or
		/// answered while it has nothing to fight, in place of the game's update
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True to skip the game's update</returns>
		protected override bool TakeOver(float dt)
		{
			if (FireDodge.Update(this))
			{
				return(true);
			}
			if (life == null)
			{
				life = GetComponent<DvergrLife>();
			}
			return(life != null && life.UpdateFacing());
		}
	}
}
