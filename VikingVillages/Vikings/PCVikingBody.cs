namespace VikingVillages
{
	/// <summary>
	/// A PC viking's body - a viking of a village who lives the way a player does and fights for it, built on the body
	/// every such viking shares (see PlayerLikeVikingBody)
	/// </summary>
	internal class PCVikingBody : PlayerLikeVikingBody
	{
		/// <summary>
		/// Gives a PC Dvergr's corpse a Dvergr's look (see PCDvergr.DressCorpse)
		/// </summary>
		/// <param name="ragdoll">The corpse, just made by this client</param>
		public override void OnRagdollCreated(Ragdoll ragdoll)
		{
			base.OnRagdollCreated(ragdoll);
			PCDvergr.DressCorpse(this, ragdoll);
		}
	}
}
