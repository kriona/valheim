namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's body - a living viking's, with the forsaken powers it knows and uses and its name as the local
	/// player knows it, but no village life to feed or rest it, so its health is its biome's and its stars', and no
	/// naming it - only talking to it and opening its inventory, which gives back only what came from players (see
	/// NoLoot.Locks)
	/// </summary>
	internal class DvergrVikingBody : LivingVikingBody
	{
		/// <summary>
		/// The viking's life with the dvergr, found the first time it's needed
		/// </summary>
		private DvergrLife life;

		/// <summary>
		/// The weather's effects on the viking
		/// </summary>
		private VikingWeather weather;

		/// <summary>
		/// Starts the weather getting to the viking as the body wakes
		/// </summary>
		public override void Awake()
		{
			base.Awake();
			weather = new VikingWeather(this);
		}

		/// <summary>
		/// Gives the viking the weather's effects once the game has healed it, and speeds what the game healed by its
		/// effects, like a trinket's, or slows it by being wet or cold, by as much as each does a player's healing
		/// </summary>
		/// <param name="before">The viking's health before the game healed it</param>
		public void AfterRegeneration(float before)
		{
			weather.Update();
			float multiplier = 1f;
			GetSEMan().ModifyHealthRegen(ref multiplier);
			float delta = VikingBodyRules.RegenDelta(GetHealth() - before, multiplier);
			if (delta > 0f)
			{
				Heal(delta, false);
			}
			else if (delta < 0f)
			{
				SetHealth(GetHealth() + delta);
			}
		}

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
		/// Puts the viking's name and the keys to talk to it and open its inventory ahead of the game's hover text, when
		/// the local player isn't its enemy - in debug mode, the key to open its inventory even then (see
		/// VikingInventory.MayOpen)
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
