using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VikingVillages
{
	/// <summary>
	/// The parts the trade windows are built from, copied from Haldor's store - placing a part in its parent, finding
	/// one in a hierarchy, and making text and buttons that look like the store's (see TraderWindow and
	/// VillageTradeWindow)
	/// </summary>
	internal static class TradeWindowParts
	{
		/// <summary>
		/// Stretches a part over its parent, with margins
		/// </summary>
		/// <param name="rect">The part</param>
		/// <param name="left">The left margin</param>
		/// <param name="bottom">The bottom margin</param>
		/// <param name="right">The right margin</param>
		/// <param name="top">The top margin</param>
		internal static void Fill(RectTransform rect, float left, float bottom, float right, float top)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, -top);
		}

		/// <summary>
		/// How the player's coins sit in a trade window's top right corner - how far in from the corner, the coin pile's
		/// size, the gap between the count and the pile, and the widest the count gets
		/// </summary>
		private static readonly Vector2 CoinsInset = new Vector2(-24f, -14f);
		private const float CoinPileSize = 40f;
		private const float CoinGap = 6f;
		private const float CoinCountWidth = 140f;

		/// <summary>
		/// Lays out the player's coins, copied from Haldor's store, in a window's top right corner - the coin pile in the
		/// corner and the count right-aligned to its left, so a long count grows into the window rather than past its
		/// edge, as the store's own layout of them does
		/// </summary>
		/// <param name="coins">The store's coins, with the count as a child named "coins"</param>
		/// <returns>The count's text, or null when the store has none</returns>
		internal static TMP_Text PlaceCoins(Transform coins)
		{
			RectTransform box = (RectTransform)coins;
			Place(box, new Vector2(1f, 1f), CoinsInset, new Vector2(CoinPileSize, CoinPileSize));
			TMP_Text count = null;
			foreach (Transform child in box)
			{
				RectTransform part = child as RectTransform;
				if (part == null)
				{
					continue;
				}
				TMP_Text text = child.GetComponent<TMP_Text>();
				if (text != null)
				{
					// Pinned to the box's left edge and reaching left from it, so it stays clear of the pile
					Place(part, new Vector2(0f, 0.5f), new Vector2(-CoinGap, 0f), new Vector2(CoinCountWidth, CoinPileSize));
					part.pivot = new Vector2(1f, 0.5f);
					text.alignment = TextAlignmentOptions.MidlineRight;
					text.enableWordWrapping = false;
					text.overflowMode = TextOverflowModes.Overflow;
					if (child.name == "coins")
					{
						count = text;
					}
				}
				else if (child.GetComponent<Image>() != null)
				{
					Fill(part, 0f, 0f, 0f, 0f);
					child.GetComponent<Image>().preserveAspect = true;
				}
			}
			return(count);
		}

		/// <summary>
		/// Pins a part to a point of its parent, at an offset and a size
		/// </summary>
		/// <param name="rect">The part</param>
		/// <param name="point">The point, as a share of the parent's size, which is also the part's own pivot</param>
		/// <param name="offset">How far from the point</param>
		/// <param name="size">Its size</param>
		internal static void Place(RectTransform rect, Vector2 point, Vector2 offset, Vector2 size)
		{
			rect.anchorMin = point;
			rect.anchorMax = point;
			rect.pivot = point;
			rect.anchoredPosition = offset;
			rect.sizeDelta = size;
		}

		/// <summary>
		/// Finds a component on a part of a hierarchy by the part's name
		/// </summary>
		/// <typeparam name="T">The component's type</typeparam>
		/// <param name="root">The hierarchy</param>
		/// <param name="name">The part's name</param>
		/// <returns>The component, or null</returns>
		internal static T Child<T>(Transform root, string name) where T : Component
		{
			Transform found = Utils.FindChild(root, name);
			return((found != null) ? found.GetComponent<T>() : null);
		}

		/// <summary>
		/// Makes a text part like one of the store's
		/// </summary>
		/// <param name="parent">Where it goes</param>
		/// <param name="template">The store's text it looks like, or null</param>
		/// <param name="alignment">How it's aligned</param>
		/// <returns>The text</returns>
		internal static TMP_Text MakeText(Transform parent, TMP_Text template, TextAlignmentOptions alignment)
		{
			GameObject part = new GameObject("Text", typeof(RectTransform));
			part.transform.SetParent(parent, false);
			TextMeshProUGUI text = part.AddComponent<TextMeshProUGUI>();
			if (template != null)
			{
				text.font = template.font;
				text.fontSize = template.fontSize;
				text.color = template.color;
			}
			text.alignment = alignment;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			text.overflowMode = TextOverflowModes.Ellipsis;
			text.raycastTarget = false;
			text.richText = true;
			return(text);
		}

		/// <summary>
		/// Makes a button from a copy of the store's buy button - its gamepad binding and the store's own action taken off
		/// </summary>
		/// <param name="template">The store's buy button</param>
		/// <param name="parent">Where it goes</param>
		/// <param name="label">What it says</param>
		/// <returns>The button</returns>
		internal static Button MakeButton(GameObject template, Transform parent, string label)
		{
			GameObject made = Object.Instantiate(template, parent);
			made.SetActive(true);
			foreach (UIGamePad pad in made.GetComponentsInChildren<UIGamePad>(true))
			{
				Object.Destroy(pad);
			}
			Transform hint = Utils.FindChild(made.transform, "gamepad_hint");
			if (hint != null)
			{
				Object.Destroy(hint.gameObject);
			}
			TMP_Text text = Child<TMP_Text>(made.transform, "Text");
			if (text != null)
			{
				text.text = label;
			}
			Button button = made.GetComponent<Button>();
			button.onClick = new Button.ButtonClickedEvent();
			return(button);
		}
	}
}
