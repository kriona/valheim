namespace VikingVillages
{
	/// <summary>
	/// A PC Dvergr's body - one who lives, works and fights as a PC viking does, but with a Dvergr's looks and set health
	/// (see LivingVikingBody.IsVillageDvergr and PCDvergr)
	/// </summary>
	internal class PCDvergrBody : PCVikingBody
	{
		/// <summary>
		/// Decides what a new one looks like as it wakes, before anything reads it (see PCDvergr.MakeIfNew)
		/// </summary>
		public override void Awake()
		{
			base.Awake();
			PCDvergr.MakeIfNew(m_nview, false);
		}

		/// <summary>
		/// Checks whether this is a PC or NPC Dvergr's body, which it is
		/// </summary>
		/// <returns>True</returns>
		public override bool IsVillageDvergr()
		{
			return(true);
		}
	}
}
