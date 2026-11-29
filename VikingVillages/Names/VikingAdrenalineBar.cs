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
	/// The bar is a copy of the health bar's, made the first time a viking with room for adrenaline shows its health
	/// bar, and reads the adrenaline the viking's owner keeps in its ZDO, so every client sees it
	/// </remarks>
	internal static class VikingAdrenalineBar
	{
		/// <summary>
		/// A health bar's adrenaline bar - its object and the two bars in it, once made, and how long the viking has
		/// had no adrenaline, in seconds
		/// </summary>
		private class Bar
		{
			public GameObject Root;
			public GuiBar Fast;
			public GuiBar Slow;
			public float Empty = float.MaxValue;
		}

		/// <summary>
		/// The adrenaline bars of the vikings' health bars the game has shown, by the health bar's object
		/// </summary>
		private static readonly Dictionary<GameObject, Bar> bars = new Dictionary<GameObject, Bar>();

		/// <summary>
		/// The name of the adrenaline bar's object, and of the parts of the health bar it doesn't copy - the bar for a
		/// friend and the health text a mount shows
		/// </summary>
		internal const string BarName = "kriona_adrenaline";
		private static readonly string[] Unused = { "health_fast_friendly", "HealthText" };

		/// <summary>
		/// How tall the adrenaline bar is next to the health bar, the gap between them, and how long it stays after the
		/// viking's adrenaline empties, in seconds, the same as the player's own bar
		/// </summary>
		private const float HeightScale = 0.6f;
		private const float Gap = 2f;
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
				if (shown && bar.Root == null)
				{
					Make(data.m_gui, bar);
				}
				if (bar.Root == null)
				{
					continue;
				}
				if (bar.Root.activeSelf != shown)
				{
					bar.Root.SetActive(shown);
				}
				if (shown)
				{
					float value = Mathf.Clamp01(adrenaline / max);
					bar.Fast.SetValue(value);
					bar.Slow.SetValue(value);
				}
			}
			CleanUp();
		}

		/// <summary>
		/// Makes a health bar's adrenaline bar - a copy of its health bar, shorter, under it, without its friend's bar
		/// and health text, in the player's adrenaline colors
		/// </summary>
		/// <param name="gui">The health bar's object</param>
		/// <param name="bar">Its adrenaline bar, given its object and bars here</param>
		private static void Make(GameObject gui, Bar bar)
		{
			RectTransform health = gui.transform.Find("Health") as RectTransform;
			if (health == null)
			{
				return;
			}
			GameObject copy = Object.Instantiate(health.gameObject, health.parent);
			copy.name = BarName;
			foreach (string unused in Unused)
			{
				Transform part = copy.transform.Find(unused);
				if (part != null)
				{
					Object.Destroy(part.gameObject);
				}
			}
			RectTransform rect = copy.transform as RectTransform;
			rect.localScale = new Vector3(health.localScale.x, health.localScale.y * HeightScale, health.localScale.z);
			rect.anchoredPosition = health.anchoredPosition - new Vector2(0f, health.rect.height * health.localScale.y * (1f + HeightScale) * 0.5f + Gap);
			Transform fast = copy.transform.Find("health_fast");
			Transform slow = copy.transform.Find("health_slow");
			bar.Fast = ((fast != null) ? fast.GetComponent<GuiBar>() : null);
			bar.Slow = ((slow != null) ? slow.GetComponent<GuiBar>() : null);
			if (bar.Fast == null || bar.Slow == null)
			{
				Object.Destroy(copy);
				return;
			}
			bar.Fast.gameObject.SetActive(true);
			bar.Fast.SetColor(PlayerColor(true));
			bar.Slow.SetColor(PlayerColor(false));
			bar.Root = copy;
		}

		/// <summary>
		/// Gets the color of the player's own adrenaline bar
		/// </summary>
		/// <param name="fast">True for the bar that moves at once, false for the one that follows it</param>
		/// <returns>The color, or FastColor or SlowColor when the player's bar can't be found</returns>
		private static Color PlayerColor(bool fast)
		{
			GuiBar own = ((Hud.instance != null) ? (fast ? Hud.instance.m_adrenalineBarFast : Hud.instance.m_adrenalineBarSlow) : null);
			Color color = ((own != null) ? own.GetColor() : Color.white);
			if (color == Color.white)
			{
				return(fast ? FastColor : SlowColor);
			}
			return(color);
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
