using UnityEngine;

namespace RecentLogins.Menu
{
	/// <summary>
	/// Swaps the places of the game's popup buttons, so a yes/no popup shows Yes on the left and No on the right
	/// </summary>
	/// <remarks>
	/// The game puts No on the left button and Yes on the right. Each button keeps its own keys - Enter for Yes and
	/// Escape for No - since only where the buttons sit is swapped. The popup is shared by every popup the game shows,
	/// so the buttons are put back before the popup closes
	/// </remarks>
	internal static class PopupSides
	{
		/// <summary>
		/// The popup whose buttons are swapped, or null when none are
		/// </summary>
		private static UnifiedPopup swapped;

		/// <summary>
		/// Puts Yes on the left and No on the right of the popup now showing
		/// </summary>
		public static void YesOnLeft()
		{
			UnifiedPopup popup = UnifiedPopup.instance;
			if (popup == null || popup == swapped)
			{
				return;
			}
			if (Swap(popup))
			{
				swapped = popup;
			}
		}

		/// <summary>
		/// Puts the popup's buttons back where the game has them
		/// </summary>
		public static void Restore()
		{
			if (swapped != null)
			{
				Swap(swapped);
			}
			swapped = null;
		}

		/// <summary>
		/// Swaps the places of a popup's left and right buttons - their order under a shared parent, which a layout
		/// group places them by, and their anchors and positions
		/// </summary>
		/// <param name="popup">The popup</param>
		/// <returns>Whether the popup has both buttons</returns>
		private static bool Swap(UnifiedPopup popup)
		{
			if (popup.buttonLeft == null || popup.buttonRight == null)
			{
				return(false);
			}
			RectTransform left = popup.buttonLeft.transform as RectTransform;
			RectTransform right = popup.buttonRight.transform as RectTransform;
			if (left == null || right == null)
			{
				return(false);
			}
			if (left.parent == right.parent)
			{
				int leftIndex = left.GetSiblingIndex();
				int rightIndex = right.GetSiblingIndex();
				// The one moved first goes to the lower index, so the other's index hasn't shifted when it moves
				if (leftIndex < rightIndex)
				{
					right.SetSiblingIndex(leftIndex);
					left.SetSiblingIndex(rightIndex);
				}
				else
				{
					left.SetSiblingIndex(rightIndex);
					right.SetSiblingIndex(leftIndex);
				}
			}
			Vector2 anchorMin = left.anchorMin;
			Vector2 anchorMax = left.anchorMax;
			Vector2 pivot = left.pivot;
			Vector2 position = left.anchoredPosition;
			left.anchorMin = right.anchorMin;
			left.anchorMax = right.anchorMax;
			left.pivot = right.pivot;
			left.anchoredPosition = right.anchoredPosition;
			right.anchorMin = anchorMin;
			right.anchorMax = anchorMax;
			right.pivot = pivot;
			right.anchoredPosition = position;
			return(true);
		}
	}
}
