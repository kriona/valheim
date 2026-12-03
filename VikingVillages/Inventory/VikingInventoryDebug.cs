using Kriona.Vikings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// Shows what a viking's debug hover text shows - its name with what it's doing, and its debug summary (see
	/// VikingCore.DebugSummary) - in a panel beside its inventory while the window shows it in debug mode, so it can be
	/// read while moving its things about: between the player's inventory and the viking's, from the top of the viking's
	/// down to near the bottom of the screen, when the room between them and the tabs on their sides is at least
	/// MinSideWidth, or else under the viking's inventory, below the status effects under it (see VikingInventoryStatus)
	/// and as wide as it
	/// </summary>
	/// <remarks>
	/// The panel stands beside the viking's inventory panel in the window, so it moves along with it as the window
	/// animates, and is placed again every RefreshInterval seconds as what's around it changes. It lets the mouse
	/// through, so it never gets in the way of dragging items. This client runs the viking while its inventory is open,
	/// so the whole summary is its own
	/// </remarks>
	internal static class VikingInventoryDebug
	{
		/// <summary>
		/// How far the panel stands from what's beside or above it, how far it stays from the bottom of the screen, the
		/// least it's ever made tall, and how far its text stands in from its edges, in the window's units
		/// </summary>
		private const float Gap = 8f;
		private const float BottomMargin = 16f;
		private const float MinHeight = 120f;
		private const float Padding = 10f;

		/// <summary>
		/// How wide the room between the two inventories has to be for the panel to stand there, in the window's units
		/// </summary>
		internal const float MinSideWidth = 250f;

		/// <summary>
		/// The largest and smallest the text is drawn at, shrinking so it all fits
		/// </summary>
		private const float MaxFontSize = 14f;
		private const float MinFontSize = 8f;

		/// <summary>
		/// How often the text is worked out again and the panel placed again, in seconds
		/// </summary>
		private const float RefreshInterval = 0.5f;

		/// <summary>
		/// The panel's background, a see-through black like the village's debug sidebar's
		/// </summary>
		private static readonly Color Background = new Color(0f, 0f, 0f, 0.7f);

		/// <summary>
		/// The panel, the viking's inventory panel and the player's it stands by and its text, or null while none shows,
		/// and when the text is next worked out
		/// </summary>
		private static GameObject panel;
		private static RectTransform under;
		private static RectTransform beside;
		private static TextMeshProUGUI text;
		private static float nextRefresh;

		/// <summary>
		/// The corners of a panel, as Unity gives them - bottom left first
		/// </summary>
		private static readonly Vector3[] corners = new Vector3[4];

		/// <summary>
		/// Makes the panel by the viking's inventory, shown while debug mode is on (see Update), its text in the hover
		/// text's font, as the village's debug sidebar's is
		/// </summary>
		/// <param name="container">The viking's inventory panel</param>
		/// <param name="player">The player's inventory panel, or null</param>
		public static void Show(RectTransform container, RectTransform player)
		{
			Hide();
			RectTransform parent = ((container != null) ? container.parent as RectTransform : null);
			if (parent == null)
			{
				return;
			}
			under = container;
			beside = player;
			panel = new GameObject("VikingDebug", typeof(RectTransform));
			RectTransform rect = panel.transform as RectTransform;
			rect.SetParent(parent, false);
			// Drawn just after the viking's inventory, over the window's background
			rect.SetSiblingIndex(container.GetSiblingIndex() + 1);
			// The window's own layout would place it among its panels
			panel.AddComponent<LayoutElement>().ignoreLayout = true;
			// Placed by its top left corner, from the window's middle - where its own position counts from
			rect.anchorMin = parent.pivot;
			rect.anchorMax = parent.pivot;
			rect.pivot = new Vector2(0f, 1f);
			Image background = panel.AddComponent<Image>();
			background.color = Background;
			background.raycastTarget = false;
			GameObject textObject = new GameObject("Text", typeof(RectTransform));
			RectTransform textRect = textObject.transform as RectTransform;
			textRect.SetParent(rect, false);
			textRect.anchorMin = Vector2.zero;
			textRect.anchorMax = Vector2.one;
			textRect.offsetMin = new Vector2(Padding, Padding);
			textRect.offsetMax = new Vector2(-Padding, -Padding);
			text = textObject.AddComponent<TextMeshProUGUI>();
			TMP_Text template = ((Hud.instance != null) ? Hud.instance.m_hoverName : null);
			if (template != null)
			{
				text.font = template.font;
				text.fontSharedMaterial = template.fontSharedMaterial;
			}
			text.richText = true;
			text.raycastTarget = false;
			text.alignment = TextAlignmentOptions.TopLeft;
			text.enableAutoSizing = true;
			text.fontSizeMax = MaxFontSize;
			text.fontSizeMin = MinFontSize;
			text.color = Color.white;
			nextRefresh = 0f;
			panel.SetActive(false);
		}

		/// <summary>
		/// Shows the panel while debug mode is on, placed and with the viking's debug hover text worked out again every
		/// RefreshInterval seconds, and hides it while it's off - call it every frame while the window shows the viking's
		/// inventory
		/// </summary>
		/// <param name="viking">The viking</param>
		public static void Update(Humanoid viking)
		{
			if (panel == null || text == null)
			{
				return;
			}
			if (!Player.m_debugMode || viking == null)
			{
				if (panel.activeSelf)
				{
					panel.SetActive(false);
				}
				return;
			}
			if (!panel.activeSelf)
			{
				panel.SetActive(true);
				nextRefresh = 0f;
			}
			if (Time.unscaledTime < nextRefresh)
			{
				return;
			}
			nextRefresh = Time.unscaledTime + RefreshInterval;
			Place(panel.transform as RectTransform);
			VikingCore core = viking.GetComponent<VikingCore>();
			string summary = ((core != null) ? core.DebugSummary() : "");
			string shown = viking.GetHoverName() + ((summary.Length > 0) ? "\n" + summary : "");
			if (text.text != shown)
			{
				text.text = shown;
			}
		}

		/// <summary>
		/// Places the panel between the two inventories when there's room for it (see Between), from the top of the
		/// viking's, or else under the status effects under the viking's inventory and as wide as it - as tall as the room
		/// down to BottomMargin above the bottom of the screen either way, and MinHeight at least
		/// </summary>
		/// <param name="rect">The panel</param>
		private static void Place(RectTransform rect)
		{
			RectTransform parent = ((rect != null) ? rect.parent as RectTransform : null);
			if (parent == null || under == null)
			{
				return;
			}
			Rect inventory = Bounds(parent, under, false);
			float? bottom = ScreenBottom(parent);
			float left;
			float right;
			float top;
			if (beside != null && Between(Bounds(parent, beside, true), Bounds(parent, under, true), out left, out right))
			{
				top = inventory.yMax;
			}
			else
			{
				// The effects' height is in the inventory panel's units
				float units = ((parent.lossyScale.y > 0f) ? under.lossyScale.y / parent.lossyScale.y : 1f);
				left = inventory.xMin;
				right = inventory.xMax;
				top = inventory.yMin - (Gap + VikingInventoryStatus.VikingRowsHeight()) * units;
			}
			rect.anchoredPosition = new Vector2(left, top);
			float height = (bottom.HasValue ? Mathf.Max(MinHeight, top - bottom.Value - BottomMargin) : MinHeight);
			rect.sizeDelta = new Vector2(right - left, height);
		}

		/// <summary>
		/// Works out the room between two panels standing side by side, Gap in from each - when it's at least
		/// MinSideWidth across
		/// </summary>
		/// <param name="a">One panel, with everything showing on it</param>
		/// <param name="b">The other</param>
		/// <param name="left">Set to the room's left edge</param>
		/// <param name="right">Set to its right edge</param>
		/// <returns>True when there's that much room between them, and false when there isn't or they overlap across</returns>
		internal static bool Between(Rect a, Rect b, out float left, out float right)
		{
			if (a.xMax <= b.xMin)
			{
				left = a.xMax + Gap;
				right = b.xMin - Gap;
			}
			else if (b.xMax <= a.xMin)
			{
				left = b.xMax + Gap;
				right = a.xMin - Gap;
			}
			else
			{
				left = 0f;
				right = 0f;
				return(false);
			}
			return(right - left >= MinSideWidth);
		}

		/// <summary>
		/// Measures a panel in its parent's space - the panel alone, or with everything showing on it, like the tabs
		/// sticking out of its sides, but for the status effects under it (see VikingInventoryStatus), whose names and
		/// times reach past its edges by as much as their text, which changes as their time runs down
		/// </summary>
		/// <param name="parent">The space to measure it in</param>
		/// <param name="target">The panel</param>
		/// <param name="showing">True to take in everything showing on it</param>
		/// <returns>Its bounds</returns>
		private static Rect Bounds(RectTransform parent, RectTransform target, bool showing)
		{
			Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
			Vector2 max = new Vector2(float.MinValue, float.MinValue);
			Take(parent, target, ref min, ref max);
			if (showing)
			{
				foreach (Graphic graphic in target.GetComponentsInChildren<Graphic>(false))
				{
					if (graphic.enabled && graphic.color.a > 0f && !VikingInventoryStatus.InRows(graphic.transform))
					{
						Take(parent, graphic.rectTransform, ref min, ref max);
					}
				}
			}
			return(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
		}

		/// <summary>
		/// Widens bounds to take in a part's corners, in its parent's space
		/// </summary>
		/// <param name="parent">The space the bounds are in</param>
		/// <param name="part">The part</param>
		/// <param name="min">The bounds' lower corner</param>
		/// <param name="max">The bounds' upper corner</param>
		private static void Take(RectTransform parent, RectTransform part, ref Vector2 min, ref Vector2 max)
		{
			part.GetWorldCorners(corners);
			foreach (Vector3 corner in corners)
			{
				Vector3 local = parent.InverseTransformPoint(corner);
				min = Vector2.Min(min, local);
				max = Vector2.Max(max, local);
			}
		}

		/// <summary>
		/// Finds the bottom of the screen in a panel's space
		/// </summary>
		/// <param name="parent">The panel</param>
		/// <returns>The bottom, or null when the screen can't be found</returns>
		private static float? ScreenBottom(RectTransform parent)
		{
			Canvas canvas = parent.GetComponentInParent<Canvas>();
			RectTransform screen = ((canvas != null) ? canvas.rootCanvas.transform as RectTransform : null);
			if (screen == null)
			{
				return(null);
			}
			screen.GetWorldCorners(corners);
			return(parent.InverseTransformPoint(corners[0]).y);
		}

		/// <summary>
		/// Takes the panel away
		/// </summary>
		public static void Hide()
		{
			if (panel != null)
			{
				Object.Destroy(panel);
			}
			panel = null;
			under = null;
			beside = null;
			text = null;
		}
	}
}
