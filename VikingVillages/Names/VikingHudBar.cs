using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A short bar under a viking's health bar, like its adrenaline's (see VikingAdrenalineBar) and its stamina's (see
	/// VikingStaminaBar) - a copy of the game's health bar, colored like one of the player's own bars
	/// </summary>
	internal class VikingHudBar
	{
		/// <summary>
		/// The parts of the health bar a bar doesn't copy - the bar for a friend and the health text a mount shows
		/// </summary>
		private static readonly string[] Unused = { "health_fast_friendly", "HealthText" };

		/// <summary>
		/// How tall the bar is next to the health bar, and the gap over it
		/// </summary>
		internal const float HeightScale = 0.6f;
		internal const float Gap = 2f;

		private GameObject root;
		private RectTransform health;
		private GuiBar fast;
		private GuiBar slow;

		/// <summary>
		/// Makes a bar under a viking's health bar, copied from the health bar the game makes each creature's from, whose
		/// fill is at its full width whatever the viking's health
		/// </summary>
		/// <param name="hud">The game's health bars</param>
		/// <param name="gui">The viking's health bar's object</param>
		/// <param name="name">What to name the bar's object</param>
		/// <param name="fastColor">The color of the fill that moves at once</param>
		/// <param name="slowColor">The color of the fill that follows it</param>
		/// <returns>The bar, or null when the health bar isn't built the way the game's is</returns>
		public static VikingHudBar Make(EnemyHud hud, GameObject gui, string name, Color fastColor, Color slowColor)
		{
			RectTransform health = gui.transform.Find("Health") as RectTransform;
			Transform template = hud.m_baseHud.transform.Find("Health");
			if (health == null || template == null)
			{
				return(null);
			}
			GameObject copy = Object.Instantiate(template.gameObject, health.parent);
			copy.name = name;
			foreach (string unused in Unused)
			{
				Transform part = copy.transform.Find(unused);
				if (part != null)
				{
					Object.Destroy(part.gameObject);
				}
			}
			Transform fast = copy.transform.Find("health_fast");
			Transform slow = copy.transform.Find("health_slow");
			VikingHudBar bar = new VikingHudBar { root = copy, health = health };
			bar.fast = ((fast != null) ? fast.GetComponent<GuiBar>() : null);
			bar.slow = ((slow != null) ? slow.GetComponent<GuiBar>() : null);
			if (bar.fast == null || bar.slow == null)
			{
				Object.Destroy(copy);
				return(null);
			}
			copy.transform.localScale = new Vector3(health.localScale.x, health.localScale.y * HeightScale, health.localScale.z);
			bar.fast.gameObject.SetActive(true);
			bar.fast.SetColor(fastColor);
			bar.slow.SetColor(slowColor);
			return(bar);
		}

		/// <summary>
		/// Shows the bar
		/// </summary>
		/// <param name="value">How full it is, from 0 to 1</param>
		/// <param name="above">How many other bars show between it and the health bar</param>
		public void Show(float value, int above)
		{
			if (!root.activeSelf)
			{
				root.SetActive(true);
			}
			((RectTransform)root.transform).anchoredPosition = health.anchoredPosition - new Vector2(0f, Offset(health.rect.height * health.localScale.y, above));
			fast.SetValue(Mathf.Clamp01(value));
			slow.SetValue(Mathf.Clamp01(value));
		}

		/// <summary>
		/// Hides the bar
		/// </summary>
		public void Hide()
		{
			if (root.activeSelf)
			{
				root.SetActive(false);
			}
		}

		/// <summary>
		/// Works out how far under the health bar's middle a bar's middle is
		/// </summary>
		/// <param name="healthHeight">How tall the health bar is</param>
		/// <param name="above">How many other bars show between them</param>
		/// <returns>The distance</returns>
		internal static float Offset(float healthHeight, int above)
		{
			return(healthHeight * (1f + HeightScale) * 0.5f + Gap + above * (healthHeight * HeightScale + Gap));
		}

		/// <summary>
		/// Gets the color of one of the player's own bars
		/// </summary>
		/// <param name="own">The player's bar, or null when it can't be found</param>
		/// <param name="fallback">The color to use when the bar can't be found or has none</param>
		/// <returns>The color</returns>
		public static Color ColorOf(GuiBar own, Color fallback)
		{
			Color color = ((own != null) ? own.GetColor() : Color.white);
			return((color == Color.white) ? fallback : color);
		}
	}
}
