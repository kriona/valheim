namespace VikingVillages
{
	/// <summary>
	/// An NPC Dvergr's body - a peaceful villager who lives as an NPC viking does, but in Haldor's or Hildir's model and
	/// with set health (see LivingVikingBody.IsVillageDvergr and PCDvergr)
	/// </summary>
	internal class NPCDvergrBody : NPCVikingBody
	{
		/// <summary>
		/// Decides what a new one looks like as it wakes, before anything reads it (see PCDvergr.MakeIfNew)
		/// </summary>
		public override void Awake()
		{
			base.Awake();
			PCDvergr.MakeIfNew(m_nview, true);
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
