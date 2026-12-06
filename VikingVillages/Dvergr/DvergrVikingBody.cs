namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's body - a living viking's, with the forsaken powers it knows and uses and its name as the local
	/// player knows it, but no village life to feed or rest it, so its health is its biome's and its stars', and no
	/// naming it or opening its inventory - only talking to it
	/// </summary>
	internal class DvergrVikingBody : LivingVikingBody
	{
		/// <summary>
		/// The viking's life with the dvergr, found the first time it's needed
		/// </summary>
		private DvergrLife life;

		/// <summary>
		/// Keeps the viking from taking fall damage, the same as the dvergr it lives with
		/// </summary>
		/// <returns>False</returns>
		public override bool TakesFallDamage()
		{
			return(false);
		}

		/// <summary>
		/// Lets the viking swim as long as it likes without tiring or drowning, the same as the dvergr it lives with
		/// </summary>
		/// <returns>False</returns>
		public override bool TiresSwimming()
		{
			return(false);
		}

		/// <summary>
		/// Puts the viking's name and the key to talk to it ahead of the game's hover text, when the local player isn't
		/// its enemy, and in debug mode the key to open its inventory (see VikingInventory.MayOpen)
		/// </summary>
		/// <param name="text">The game's hover text</param>
		/// <returns>The hover text</returns>
		protected override string HoverText(string text)
		{
			if (life == null)
			{
				life = GetComponent<DvergrLife>();
			}
			bool talks = (life != null && life.CanTalkTo(Player.m_localPlayer));
			string inventory = VikingInventory.Prompt(this, Player.m_localPlayer);
			if (!talks && inventory.Length == 0)
			{
				return(text);
			}
			string lines = GetHoverName() + (talks ? "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Talk") : "") + ((inventory.Length > 0) ? "\n" + inventory : "") + DebugCopy.HoverLine();
			return(string.IsNullOrEmpty(text) ? lines : lines + "\n" + text);
		}
	}
}
