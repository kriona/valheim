using UnityEngine;
using UnityEngine.EventSystems;

namespace RecentLogins.Menu
{
	/// <summary>
	/// Shows an object while the mouse is over the object this sits on or anything beneath it, like a card's remove
	/// button that only shows while the card is under the mouse
	/// </summary>
	internal class HoverShow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
	{
		/// <summary>
		/// The object to show, hidden while the mouse is elsewhere
		/// </summary>
		public GameObject Target;

		/// <summary>
		/// Shows the object as the mouse comes over
		/// </summary>
		/// <param name="eventData">The pointer's event</param>
		public void OnPointerEnter(PointerEventData eventData)
		{
			SetShown(true);
		}

		/// <summary>
		/// Hides the object as the mouse leaves
		/// </summary>
		/// <param name="eventData">The pointer's event</param>
		public void OnPointerExit(PointerEventData eventData)
		{
			SetShown(false);
		}

		/// <summary>
		/// Hides the object while this is hidden, as when a popup hides the list, since the mouse may be elsewhere by
		/// the time it shows again
		/// </summary>
		private void OnDisable()
		{
			SetShown(false);
		}

		/// <summary>
		/// Shows or hides the object
		/// </summary>
		/// <param name="shown">Whether to show it</param>
		private void SetShown(bool shown)
		{
			if (Target != null && Target.activeSelf != shown)
			{
				Target.SetActive(shown);
			}
		}
	}
}
