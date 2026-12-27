using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Shows a viking's adrenaline in a bar under its health bar while it wears a trinket that holds it (see
	/// VikingAdrenaline), colored like the player's own adrenaline bar, and shown the way the player's is - while it
	/// has any, and for a moment after it empties
	/// </summary>
	/// <remarks>
	/// The bar (see VikingHudBar) is made the first time a viking's adrenaline shows, and reads the adrenaline the
	/// viking's owner keeps in its ZDO, so every client sees it. In debug mode it goes under the viking's stamina bar (see
	/// VikingStaminaBar)
	/// </remarks>
	internal static class VikingAdrenalineBar
	{
		/// <summary>
		/// A health bar's adrenaline bar, once made, and how long the viking has had no adrenaline, in seconds
		/// </summary>
		private class Bar
		{
			public VikingHudBar Shown;
			public float Empty = float.MaxValue;
		}

		/// <summary>
		/// The adrenaline bars of the vikings' health bars the game has shown, by the health bar's object
		/// </summary>
		private static readonly Dictionary<GameObject, Bar> bars = new Dictionary<GameObject, Bar>();

		/// <summary>
		/// The name of the adrenaline bar's object
		/// </summary>
		internal const string BarName = "kriona_adrenaline";

		/// <summary>
		/// How long the bar stays after the viking's adrenaline empties, in seconds, the same as the player's own bar
		/// </summary>
		private const float StayAfterEmpty = 1f;

		/// <summary>
		/// The colors the bars take when the player's own adrenaline bar can't be found
		/// </summary>
		private static readonly Color FastColor = new Color(1f, 0.75f, 0.1f, 1f);
		private static readonly Color SlowColor = new Color(1f, 0.95f, 0.6f, 1f);

		/// <summary>
		/// Shows each viking's adrenaline under its health bar while it has any - call it after the game updates its
		/// health bars
		/// </summary>
		/// <param name="hud">The game's health bars</param>
		/// <param name="dt">Seconds since the last update</param>
		public static void AfterUpdate(EnemyHud hud, float dt)
		{
			foreach (KeyValuePair<Character, EnemyHud.HudData> entry in hud.m_huds)
			{
				EnemyHud.HudData data = entry.Value;
				Character viking = entry.Key;
				if (!(viking is LivingVikingBody) || data.m_gui == null || viking.m_nview == null || !viking.m_nview.IsValid())
				{
					continue;
				}
				float adrenaline = VikingAdrenaline.Read(viking.m_nview.GetZDO(), out float max);
				if (!bars.TryGetValue(data.m_gui, out Bar bar))
				{
					if (max <= 0f)
					{
						continue;
					}
					bar = new Bar();
					bars[data.m_gui] = bar;
				}
				bar.Empty = ((adrenaline > 0f) ? 0f : bar.Empty + dt);
				bool shown = (max > 0f && bar.Empty < StayAfterEmpty);
				if (shown && bar.Shown == null)
				{
					Hud own = Hud.instance;
					Color fast = VikingHudBar.ColorOf((own != null) ? own.m_adrenalineBarFast : null, FastColor);
					Color slow = VikingHudBar.ColorOf((own != null) ? own.m_adrenalineBarSlow : null, SlowColor);
					bar.Shown = VikingHudBar.Make(hud, data.m_gui, BarName, fast, slow);
				}
				if (shown)
				{
					bar.Shown?.Show(adrenaline / max, VikingStaminaBar.Shows((LivingVikingBody)viking) ? 1 : 0);
				}
				else
				{
					bar.Shown?.Hide();
				}
			}
			CleanUp();
		}

		/// <summary>
		/// Forgets the adrenaline bars of health bars the game has taken down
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
