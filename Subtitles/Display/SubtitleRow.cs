using Kriona.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Subtitles
{
	/// <summary>
	/// One line of the subtitles - its text on a dark background, with an arrow to its left
	/// </summary>
	internal class SubtitleRow
	{
		private const float Padding = 6f;

		private readonly GameObject root;
		private readonly CanvasGroup group;
		private readonly Image background;
		private readonly Image arrow;
		private readonly TextMeshProUGUI text;

		/// <summary>
		/// Creates the row, hidden until it's given a line
		/// </summary>
		/// <param name="parent">The panel to put it in</param>
		/// <param name="sample">A text of the game's, whose font it uses</param>
		/// <param name="arrowSprite">The arrow, pointing down</param>
		public SubtitleRow(Transform parent, TMP_Text sample, Sprite arrowSprite)
		{
			root = new GameObject("Subtitle", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			root.SetActive(false);
			group = root.AddComponent<CanvasGroup>();
			group.blocksRaycasts = false;
			group.interactable = false;
			background = root.AddComponent<Image>();
			background.raycastTarget = false;

			GameObject arrowObject = new GameObject("Arrow", typeof(RectTransform));
			arrowObject.transform.SetParent(root.transform, false);
			arrow = arrowObject.AddComponent<Image>();
			arrow.sprite = arrowSprite;
			arrow.preserveAspect = true;
			arrow.raycastTarget = false;
			RectTransform arrowRect = arrow.rectTransform;
			arrowRect.anchorMin = new Vector2(0f, 0.5f);
			arrowRect.anchorMax = new Vector2(0f, 0.5f);
			arrowRect.pivot = new Vector2(0.5f, 0.5f);

			GameObject textObject = new GameObject("Text", typeof(RectTransform));
			textObject.transform.SetParent(root.transform, false);
			text = textObject.AddComponent<TextMeshProUGUI>();
			text.font = sample.font;
			text.fontSharedMaterial = sample.fontSharedMaterial;
			text.alignment = TextAlignmentOptions.MidlineLeft;
			text.textWrappingMode = TextWrappingModes.NoWrap;
			text.richText = false;
			text.raycastTarget = false;
			RectTransform textRect = text.rectTransform;
			textRect.anchorMin = Vector2.zero;
			textRect.anchorMax = Vector2.one;
		}

		/// <summary>
		/// The height of a row
		/// </summary>
		/// <param name="fontSize">The size of its text</param>
		/// <returns>The height</returns>
		public static float Height(float fontSize)
		{
			return(fontSize * 1.5f);
		}

		/// <summary>
		/// Shows a line's text, for its width to be measured
		/// </summary>
		/// <param name="line">The line</param>
		/// <param name="fontSize">The size of the text</param>
		/// <param name="color">The color of the text and arrow</param>
		/// <param name="arrowRoom">Whether to leave room for an arrow</param>
		/// <returns>The width the row needs</returns>
		public float SetLine(Subtitle line, float fontSize, Color color, bool arrowRoom)
		{
			if (!root.activeSelf)
			{
				root.SetActive(true);
			}
			text.fontSize = fontSize;
			text.color = color;
			arrow.color = color;
			if (text.text != line.Text)
			{
				text.text = line.Text;
			}
			return(TextStart(fontSize, arrowRoom) + text.preferredWidth + Padding);
		}

		/// <summary>
		/// Places the row and turns its arrow
		/// </summary>
		/// <param name="corner">The panel's corner to line the row up on, as an anchor</param>
		/// <param name="width">The row's width</param>
		/// <param name="fontSize">The size of the text</param>
		/// <param name="offset">How far up from that corner it is, negative for down</param>
		/// <param name="alpha">Its opacity, from 0 to 1</param>
		/// <param name="backgroundOpacity">The background's opacity, from 0 to 1</param>
		/// <param name="direction">The way the arrow points as a unit vector, or null for no arrow</param>
		/// <param name="arrowSize">The size of the arrow, 1 for full size</param>
		/// <param name="arrowRoom">Whether to leave room for an arrow</param>
		public void Place(Vector2 corner, float width, float fontSize, float offset, float alpha, float backgroundOpacity, Vector2? direction, float arrowSize, bool arrowRoom)
		{
			RectTransform rect = (RectTransform)root.transform;
			rect.anchorMin = corner;
			rect.anchorMax = corner;
			rect.pivot = corner;
			rect.sizeDelta = new Vector2(width, Height(fontSize));
			rect.anchoredPosition = new Vector2(0f, offset);
			group.alpha = alpha;
			background.color = new Color(0f, 0f, 0f, backgroundOpacity);
			text.rectTransform.offsetMin = new Vector2(TextStart(fontSize, arrowRoom), 0f);
			text.rectTransform.offsetMax = new Vector2(-Padding, 0f);
			if (arrow.enabled != direction.HasValue)
			{
				arrow.enabled = direction.HasValue;
			}
			if (direction.HasValue)
			{
				RectTransform arrowRect = arrow.rectTransform;
				arrowRect.sizeDelta = new Vector2(fontSize, fontSize * 1.1f) * arrowSize;
				arrowRect.anchoredPosition = new Vector2(ArrowSpace(fontSize) * 0.5f, 0f);
				arrowRect.localEulerAngles = new Vector3(0f, 0f, ScreenEdge.Angle(direction.Value));
			}
		}

		/// <summary>
		/// Hides the row
		/// </summary>
		public void Hide()
		{
			if (root.activeSelf)
			{
				root.SetActive(false);
			}
		}

		/// <summary>
		/// How far into the row its text starts
		/// </summary>
		/// <param name="fontSize">The size of the text</param>
		/// <param name="arrowRoom">Whether to leave room for an arrow</param>
		/// <returns>The distance</returns>
		private static float TextStart(float fontSize, bool arrowRoom)
		{
			return(arrowRoom ? ArrowSpace(fontSize) : Padding);
		}

		/// <summary>
		/// The room left of the text for the arrow
		/// </summary>
		/// <param name="fontSize">The size of the text</param>
		/// <returns>The width</returns>
		private static float ArrowSpace(float fontSize)
		{
			return(fontSize + Padding * 2f);
		}
	}
}
