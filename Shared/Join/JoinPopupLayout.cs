using UnityEngine;

namespace Kriona.Join
{
	/// <summary>
	/// Spreads out the three buttons of the mod's question and widens the popup to hold them, putting the game's sizes
	/// back for every other popup
	/// </summary>
	/// <remarks>
	/// The game's popup is laid out for one or two buttons - No and Yes 120 wide either side of the middle, and the
	/// middle button over both - so all three shown at once overlap
	/// </remarks>
	internal static class JoinPopupLayout
	{
		/// <summary>
		/// The widths of No and Yes, of the middle button, of the gap between buttons and of the space between the
		/// outer buttons and the popup's sides
		/// </summary>
		internal const float SideWidth = 120f;
		internal const float CenterWidth = 240f;
		internal const float Gap = 12f;
		internal const float Margin = 24f;

		/// <summary>
		/// The popup window whose sizes are kept, its panel and the No, middle and Yes buttons, and the game's positions
		/// and sizes for each
		/// </summary>
		private static UnifiedPopup measured;
		private static RectTransform[] rects;
		private static Vector2[] positions;
		private static Vector2[] sizes;

		/// <summary>
		/// Widens the popup and spreads out its three buttons
		/// </summary>
		/// <param name="popup">The popup window</param>
		public static void Spread(UnifiedPopup popup)
		{
			if (!Measure(popup))
			{
				return;
			}
			RectTransform panel = rects[0];
			panel.sizeDelta = new Vector2(PanelWidth(), sizes[0].y);
			float side = SideOffset();
			Place(rects[1], -side, SideWidth);
			Place(rects[2], 0f, CenterWidth);
			Place(rects[3], side, SideWidth);
		}

		/// <summary>
		/// Puts back the game's positions and sizes, if the question changed them
		/// </summary>
		/// <param name="popup">The popup window</param>
		public static void Restore(UnifiedPopup popup)
		{
			if (measured == null || measured != popup)
			{
				return;
			}
			for (int i = 0; i < rects.Length; i++)
			{
				if (rects[i] != null)
				{
					rects[i].anchoredPosition = positions[i];
					rects[i].sizeDelta = sizes[i];
				}
			}
		}

		/// <summary>
		/// The popup's width with all three buttons in it
		/// </summary>
		/// <returns>The width</returns>
		internal static float PanelWidth()
		{
			return(Margin * 2f + SideWidth * 2f + CenterWidth + Gap * 2f);
		}

		/// <summary>
		/// How far No and Yes stand from the middle of the popup, to their own middles
		/// </summary>
		/// <returns>The distance</returns>
		internal static float SideOffset()
		{
			return(CenterWidth / 2f + Gap + SideWidth / 2f);
		}

		/// <summary>
		/// Notes the game's positions and sizes of the popup's panel and buttons the first time a popup window is seen
		/// </summary>
		/// <param name="popup">The popup window</param>
		/// <returns>True when its panel and buttons were found</returns>
		private static bool Measure(UnifiedPopup popup)
		{
			if (measured != null && measured == popup)
			{
				return(true);
			}
			if (popup.buttonLeft == null || popup.buttonCenter == null || popup.buttonRight == null)
			{
				return(false);
			}
			RectTransform panel = popup.buttonLeft.transform.parent as RectTransform;
			if (panel == null)
			{
				return(false);
			}
			rects = new[] { panel, (RectTransform)popup.buttonLeft.transform, (RectTransform)popup.buttonCenter.transform, (RectTransform)popup.buttonRight.transform };
			positions = new Vector2[rects.Length];
			sizes = new Vector2[rects.Length];
			for (int i = 0; i < rects.Length; i++)
			{
				positions[i] = rects[i].anchoredPosition;
				sizes[i] = rects[i].sizeDelta;
			}
			measured = popup;
			return(true);
		}

		/// <summary>
		/// Moves a button across the bottom of the popup and sets its width, keeping its height
		/// </summary>
		/// <param name="button">The button</param>
		/// <param name="x">Where its middle stands from the popup's middle</param>
		/// <param name="width">Its width</param>
		private static void Place(RectTransform button, float x, float width)
		{
			button.anchoredPosition = new Vector2(x, button.anchoredPosition.y);
			button.sizeDelta = new Vector2(width, button.sizeDelta.y);
		}
	}
}
