using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// In debug mode, shows a viking's stamina in a bar under its health bar and over its adrenaline bar (see
	/// VikingAdrenalineBar), colored like the player's own stamina bar - full or not, for every viking that uses
	/// stamina, so not a PC or NPC Dvergr
	/// </summary>
	internal static class VikingStaminaBar
	{
		/// <summary>
		/// The name of the stamina bar's object
		/// </summary>
		internal const string BarName = "kriona_stamina";

		/// <summary>
		/// The colors the bar takes when the player's own stamina bar can't be found
		/// </summary>
		private static readonly Color FastColor = new Color(1f, 0.85f, 0.3f, 1f);
		private static readonly Color SlowColor = new Color(1f, 0.95f, 0.7f, 1f);

		/// <summary>
		/// The stamina bars made, by the health bar's object
		/// </summary>
		private static readonly Dictionary<GameObject, VikingHudBar> bars = new Dictionary<GameObject, VikingHudBar>();

		/// <summary>
		/// Checks whether a viking's stamina shows
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <returns>True when it does</returns>
		public static bool Shows(LivingVikingBody viking)
		{
			return(Player.m_debugMode && !viking.IsVillageDvergr());
		}

		/// <summary>
		/// Shows each viking's stamina under its health bar in debug mode - call it after the game updates its health bars
		/// </summary>
		/// <param name="hud">The game's health bars</param>
		public static void AfterUpdate(EnemyHud hud)
		{
			foreach (KeyValuePair<Character, EnemyHud.HudData> entry in hud.m_huds)
			{
				GameObject gui = entry.Value.m_gui;
				if (!(entry.Key is LivingVikingBody viking) || gui == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				bars.TryGetValue(gui, out VikingHudBar bar);
				if (!Shows(viking))
				{
					bar?.Hide();
					continue;
				}
				if (bar == null)
				{
					Hud own = Hud.instance;
					Color fast = VikingHudBar.ColorOf((own != null) ? own.m_staminaBar2Fast : null, FastColor);
					Color slow = VikingHudBar.ColorOf((own != null) ? own.m_staminaBar2Slow : null, SlowColor);
					bar = VikingHudBar.Make(hud, gui, BarName, fast, slow);
					if (bar == null)
					{
						continue;
					}
					bars[gui] = bar;
				}
				bar.Show(viking.KnownStamina() / Mathf.Max(1f, viking.MaxStamina()), 0);
			}
			CleanUp();
		}

		/// <summary>
		/// Forgets the stamina bars of health bars the game has taken down
		/// </summary>
		private static void CleanUp()
		{
			List<GameObject> gone = null;
			foreach (GameObject gui in bars.Keys)
			{
				if (gui == null)
				{
					gone = (gone ?? new List<GameObject>());
					gone.Add(gui);
				}
			}
			if (gone == null)
			{
				return;
			}
			foreach (GameObject gui in gone)
			{
				bars.Remove(gui);
			}
		}
	}
}
