using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// The list beside a village's stock window, with Chest Peek installed (see ChestPeek) - everything in the village's
	/// chests the way Chest Peek lists a chest's contents, stacks of the same item added together and sorted by name, in
	/// the font of the game's hover text, on a see-through black panel to the right of the window with its top level
	/// with the window's. It runs down to the key hints at the bottom of the screen, then on in more columns to the
	/// right, saying how many more items there are only once there's no room for another column
	/// </summary>
	internal static class VillageStockSummary
	{
		/// <summary>
		/// The panel's spacing on a 1080 pixel tall screen, in pixels - its gap from the window, from the screen's right
		/// edge and from the key hints, the padding around its text and the gap between its columns - the room kept for
		/// the key hints when they can't be measured, and the text's size
		/// </summary>
		private const float Gap = 12f;
		private const float Padding = 10f;
		private const float ColumnGap = 24f;
		private const float HintsRoom = 160f;
		private const float FontSize = 18f;

		/// <summary>
		/// The panel's color, and its canvas's place among the game's windows
		/// </summary>
		private static readonly Color Background = new Color(0f, 0f, 0f, 0.6f);
		private const int SortingOrder = 999;

		/// <summary>
		/// Whether the list is to show, while the stock's window does, its lines, and the screen and window it was last
		/// laid out for, so it's only laid out again when one of them changes
		/// </summary>
		private static bool wanted;
		private static List<string> entries = new List<string>();
		private static bool dirty;
		private static Rect laidOutFor;

		/// <summary>
		/// The canvas, the panel, its columns, the font they're in, and the corners of what's measured, reused as they're
		/// measured
		/// </summary>
		private static RectTransform layer;
		private static Image panel;
		private static readonly List<TextMeshProUGUI> columns = new List<TextMeshProUGUI>();
		private static TMP_FontAsset font;
		private static Material fontMaterial;
		private static readonly Vector3[] corners = new Vector3[4];

		/// <summary>
		/// Lists what the stock holds, when Chest Peek is installed - call it each time the stock is gathered
		/// </summary>
		/// <param name="stock">The stock</param>
		/// <param name="gui">The game's inventory window, whose chest's name gives the font when the hover text has none,
		/// or null</param>
		public static void Show(Inventory stock, InventoryGui gui)
		{
			if (!ChestPeek.Installed() || stock == null)
			{
				return;
			}
			Dictionary<string, int> totals = new Dictionary<string, int>();
			foreach (ItemDrop.ItemData item in stock.GetAllItems())
			{
				string name = Localization.instance.Localize(item.m_shared.m_name);
				totals[name] = (totals.TryGetValue(name, out int count) ? count : 0) + item.m_stack;
			}
			List<string> lines = Entries(totals);
			if (lines.Count == 0)
			{
				Hide();
				return;
			}
			Ensure(gui);
			if (!lines.SequenceEqual(entries))
			{
				entries = lines;
				dirty = true;
			}
			wanted = true;
		}

		/// <summary>
		/// Puts the panel to the right of the stock's window, its top level with the window's, laying the list out again
		/// when the screen, the window or the list has changed - call it each frame the window shows
		/// </summary>
		/// <param name="gui">The game's inventory window</param>
		public static void Place(InventoryGui gui)
		{
			if (panel == null)
			{
				return;
			}
			bool showing = (wanted && gui != null && gui.m_container != null && gui.m_container.gameObject.activeInHierarchy);
			if (panel.gameObject.activeSelf != showing)
			{
				panel.gameObject.SetActive(showing);
			}
			if (!showing)
			{
				return;
			}
			float scale = Screen.height / 1080f;
			gui.m_container.GetWorldCorners(corners);
			float left = corners[2].x + Gap * scale;
			float top = corners[2].y;
			float bottom = Bottom(scale);
			Rect area = Rect.MinMaxRect(left, bottom, Screen.width - Gap * scale, top);
			if (dirty || area != laidOutFor)
			{
				dirty = false;
				laidOutFor = area;
				LayOut(area, scale);
			}
			panel.rectTransform.position = new Vector3(left, top, 0f);
		}

		/// <summary>
		/// Hides the panel
		/// </summary>
		public static void Hide()
		{
			wanted = false;
			if (panel != null)
			{
				panel.gameObject.SetActive(false);
			}
		}

		/// <summary>
		/// Writes a line for each item with its total, the way Chest Peek writes a chest's, sorted by name
		/// </summary>
		/// <param name="totals">How many of each item there are, by name</param>
		/// <returns>The lines</returns>
		internal static List<string> Entries(Dictionary<string, int> totals)
		{
			return(totals.OrderBy((KeyValuePair<string, int> pair) => pair.Key, StringComparer.CurrentCultureIgnoreCase).Select((KeyValuePair<string, int> pair) => pair.Key + " <color=orange>x" + pair.Value + "</color>").ToList());
		}

		/// <summary>
		/// Writes the line saying how many more items there are than the list has room for
		/// </summary>
		/// <param name="count">How many more</param>
		/// <returns>The line</returns>
		internal static string MoreLine(int count)
		{
			return("<color=#a0a0a0>+" + count + " more</color>");
		}

		/// <summary>
		/// Splits the lines into columns of so many rows, side by side, adding columns while there's room for them, and
		/// once there's none, ending the last column with a line saying how many more there are. The first column is
		/// always kept, however wide
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <param name="rows">How many lines a column holds</param>
		/// <param name="widthOf">How wide a column of lines is</param>
		/// <param name="room">How wide the columns can be between them</param>
		/// <param name="gap">The gap between two columns</param>
		/// <returns>The columns, each its lines</returns>
		internal static List<List<string>> Arrange(IList<string> lines, int rows, Func<List<string>, float> widthOf, float room, float gap)
		{
			rows = Mathf.Max(1, rows);
			List<List<string>> laid = new List<List<string>>();
			float used = 0f;
			int next = 0;
			while (next < lines.Count)
			{
				List<string> column = new List<string>();
				for (int i = next; i < lines.Count && column.Count < rows; i++)
				{
					column.Add(lines[i]);
				}
				float width = used + ((laid.Count > 0) ? gap : 0f) + widthOf(column);
				if (laid.Count > 0 && width > room)
				{
					break;
				}
				laid.Add(column);
				used = width;
				next += column.Count;
			}
			if (next < lines.Count)
			{
				List<string> last = laid[laid.Count - 1];
				last[last.Count - 1] = MoreLine(lines.Count - next + 1);
			}
			return(laid);
		}

		/// <summary>
		/// Finds how far up from the screen's bottom the list can run - to just above the key hints the window shows with
		/// a chest open, or HintsRoom when they can't be measured
		/// </summary>
		/// <param name="scale">The screen's height over 1080 pixels</param>
		/// <returns>The height, in pixels</returns>
		private static float Bottom(float scale)
		{
			float fallback = HintsRoom * scale;
			GameObject hints = ((KeyHints.instance != null) ? KeyHints.instance.m_inventoryWithContainerHints : null);
			RectTransform rect = ((hints != null && hints.activeInHierarchy) ? hints.transform as RectTransform : null);
			if (rect == null)
			{
				return(fallback);
			}
			rect.GetWorldCorners(corners);
			float hintsTop = Mathf.Max(corners[1].y, corners[2].y);
			return(((hintsTop > 0f && hintsTop < Screen.height * 0.5f) ? hintsTop + Gap * scale : fallback));
		}

		/// <summary>
		/// Lays the list out in an area - as many lines a column as fit its height, as many columns as fit its width (see
		/// Arrange) - and sizes the panel around them
		/// </summary>
		/// <param name="area">Where the panel can go, in pixels</param>
		/// <param name="scale">The screen's height over 1080 pixels</param>
		private static void LayOut(Rect area, float scale)
		{
			float padding = Padding * scale;
			float size = FontSize * scale;
			TextMeshProUGUI measure = Column(0);
			measure.fontSize = size;
			float lineHeight = Mathf.Max(1f, measure.GetPreferredValues("A\nA").y - measure.GetPreferredValues("A").y);
			int rows = Mathf.FloorToInt((area.height - padding * 2f - measure.GetPreferredValues("A").y) / lineHeight) + 1;
			float gap = ColumnGap * scale;
			List<List<string>> laid = Arrange(entries, rows, (List<string> lines) => measure.GetPreferredValues(string.Join("\n", lines)).x, area.width - padding * 2f, gap);
			float x = padding;
			float height = 0f;
			for (int i = 0; i < laid.Count; i++)
			{
				TextMeshProUGUI column = Column(i);
				column.fontSize = size;
				column.text = string.Join("\n", laid[i]);
				Vector2 preferred = column.GetPreferredValues();
				column.rectTransform.sizeDelta = preferred;
				column.rectTransform.anchoredPosition = new Vector2(x, -padding);
				if (!column.gameObject.activeSelf)
				{
					column.gameObject.SetActive(true);
				}
				x += preferred.x + gap;
				height = Mathf.Max(height, preferred.y);
			}
			for (int i = laid.Count; i < columns.Count; i++)
			{
				columns[i].gameObject.SetActive(false);
			}
			panel.rectTransform.sizeDelta = new Vector2(x - gap + padding, height + padding * 2f);
		}

		/// <summary>
		/// Gets the column at an index, making it when there isn't one yet
		/// </summary>
		/// <param name="index">Its place, from the left</param>
		/// <returns>The column</returns>
		private static TextMeshProUGUI Column(int index)
		{
			while (columns.Count <= index)
			{
				GameObject textObject = new GameObject("VillageStockSummaryColumn", typeof(RectTransform));
				textObject.transform.SetParent(panel.transform, false);
				TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
				if (font != null)
				{
					text.font = font;
					text.fontSharedMaterial = fontMaterial;
				}
				text.color = Color.white;
				text.alignment = TextAlignmentOptions.TopLeft;
				text.textWrappingMode = TextWrappingModes.NoWrap;
				text.raycastTarget = false;
				text.rectTransform.anchorMin = new Vector2(0f, 1f);
				text.rectTransform.anchorMax = new Vector2(0f, 1f);
				text.rectTransform.pivot = new Vector2(0f, 1f);
				columns.Add(text);
			}
			return(columns[index]);
		}

		/// <summary>
		/// Makes the canvas the panel is drawn on, among the game's windows, and the panel, the first time they're wanted,
		/// noting the font of the game's hover text for its columns
		/// </summary>
		/// <param name="gui">The game's inventory window, whose chest's name gives the font when the hover text has none,
		/// or null</param>
		private static void Ensure(InventoryGui gui)
		{
			if (font == null)
			{
				TMP_Text template = ((Hud.instance != null && Hud.instance.m_hoverName != null) ? (TMP_Text)Hud.instance.m_hoverName : ((gui != null) ? gui.m_containerName : null));
				if (template != null)
				{
					font = template.font;
					fontMaterial = template.fontSharedMaterial;
				}
			}
			if (layer == null)
			{
				GameObject canvasObject = new GameObject("VillageStockSummary", typeof(RectTransform));
				UnityEngine.Object.DontDestroyOnLoad(canvasObject);
				Canvas canvas = canvasObject.AddComponent<Canvas>();
				canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				canvas.sortingOrder = SortingOrder;
				layer = (RectTransform)canvasObject.transform;
				panel = null;
				columns.Clear();
			}
			if (panel != null)
			{
				return;
			}
			GameObject panelObject = new GameObject("VillageStockSummaryPanel", typeof(RectTransform));
			panelObject.SetActive(false);
			panelObject.transform.SetParent(layer, false);
			panel = panelObject.AddComponent<Image>();
			panel.color = Background;
			panel.raycastTarget = false;
			panel.rectTransform.pivot = new Vector2(0f, 1f);
			dirty = true;
		}
	}
}
