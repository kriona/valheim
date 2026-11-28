using Kriona.Vikings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// Shows what a viking's debug hover text shows - its name with what it's doing, and its debug summary (see
	/// VikingCore.DebugSummary) - in a panel under its inventory while the window shows it in debug mode, below the
	/// status effects under it (see VikingInventoryStatus) and as wide as it, down to near the bottom of the screen, so
	/// it can be read while moving its things about
	/// </summary>
	/// <remarks>
	/// The panel is a child of the viking's inventory panel, so it moves along with it as the window animates, and is
	/// placed again as the status effects above it come and go. It lets the mouse through, so it never gets in the way
	/// of dragging items. This client runs the viking while its inventory is open, so the whole summary is its own
	/// </remarks>
	internal static class VikingInventoryDebug
	{
		/// <summary>
		/// How far the panel stands below what's above it, how far it stays from the bottom of the screen, the least it's
		/// ever made tall, and how far its text stands in from its edges, in the window's units
		/// </summary>
		private const float Gap = 8f;
		private const float BottomMargin = 16f;
		private const float MinHeight = 120f;
		private const float Padding = 10f;

		/// <summary>
		/// The largest and smallest the text is drawn at, shrinking so it all fits
		/// </summary>
		private const float MaxFontSize = 14f;
		private const float MinFontSize = 8f;

		/// <summary>
		/// How often the text is worked out again, in seconds
		/// </summary>
		private const float RefreshInterval = 0.5f;

		/// <summary>
		/// The panel's background, a see-through black like the village's debug sidebar's
		/// </summary>
		private static readonly Color Background = new Color(0f, 0f, 0f, 0.7f);

		/// <summary>
		/// The panel, the inventory panel it's under and its text, or null while none shows, and when the text is next
		/// worked out
		/// </summary>
		private static GameObject panel;
		private static RectTransform under;
		private static TextMeshProUGUI text;
		private static float nextRefresh;

		/// <summary>
		/// The corners of a panel, as Unity gives them - bottom left first
		/// </summary>
		private static readonly Vector3[] corners = new Vector3[4];

		/// <summary>
		/// Makes the panel under the viking's inventory, shown while debug mode is on (see Update)
		/// </summary>
		/// <param name="container">The viking's inventory panel</param>
		/// <param name="font">Text whose font the panel's text is drawn in, or null</param>
		public static void Show(RectTransform container, TMP_Text font)
		{
			Hide();
			if (container == null)
			{
				return;
			}
			under = container;
			panel = new GameObject("VikingDebug", typeof(RectTransform));
			RectTransform rect = panel.transform as RectTransform;
			rect.SetParent(container, false);
			// The inventory panel's own layout would place it among its parts
			panel.AddComponent<LayoutElement>().ignoreLayout = true;
			// Across the inventory's width, hanging down from its bottom edge
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = new Vector2(1f, 0f);
			rect.pivot = new Vector2(0f, 1f);
			Place(rect);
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
			if (font != null)
			{
				text.font = font.font;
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
		/// Shows the panel while debug mode is on, with the viking's debug hover text worked out again every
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
		/// Places the panel under the status effects under the inventory, as tall as the room down to BottomMargin above
		/// the bottom of the screen, and MinHeight at least
		/// </summary>
		/// <param name="rect">The panel</param>
		private static void Place(RectTransform rect)
		{
			if (rect == null || under == null)
			{
				return;
			}
			float top = Gap + VikingInventoryStatus.VikingRowsHeight();
			float room = MinHeight;
			Canvas canvas = under.GetComponentInParent<Canvas>();
			RectTransform screen = ((canvas != null) ? canvas.rootCanvas.transform as RectTransform : null);
			float scale = under.lossyScale.y;
			if (screen != null && scale > 0f)
			{
				under.GetWorldCorners(corners);
				float bottom = corners[0].y;
				screen.GetWorldCorners(corners);
				room = (bottom - corners[0].y) / scale - top - BottomMargin;
			}
			rect.anchoredPosition = new Vector2(0f, -top);
			rect.sizeDelta = new Vector2(0f, Mathf.Max(MinHeight, room));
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
			text = null;
		}
	}
}
