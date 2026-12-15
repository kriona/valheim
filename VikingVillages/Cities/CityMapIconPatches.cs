using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Moves a city pin's name down below its picture, which the map draws at double size (see CityMapIcon) - the game
	/// puts every pin's name where a pin of the usual size ends, so it would cover the bottom of the city's picture
	/// </summary>
	[HarmonyPatch(typeof(Minimap), nameof(Minimap.UpdatePins))]
	public static class CityMapIconNamePatch
	{
		/// <summary>
		/// Moves the name of each pin with the city's icon down to sit as far under its picture as a village's does
		/// under the house (see CityMapIcon.NameDrop) - after the game has put every name at its pin, which it does
		/// afresh each time
		/// </summary>
		/// <param name="__instance">The map</param>
		private static void Postfix(Minimap __instance)
		{
			Sprite sprite = CityMapIcon.Sprite;
			if (sprite == null)
			{
				return;
			}
			float size = ((__instance.m_mode == Minimap.MapMode.Large) ? __instance.m_pinSizeLarge : __instance.m_pinSizeSmall);
			Vector2 drop = new Vector2(0f, CityMapIcon.NameDrop(size));
			foreach (Minimap.PinData pin in __instance.m_pins)
			{
				if (pin.m_icon != sprite || !pin.m_doubleSize || pin.m_NamePinData == null || pin.m_NamePinData.PinNameRectTransform == null)
				{
					continue;
				}
				pin.m_NamePinData.PinNameRectTransform.anchoredPosition -= drop;
			}
		}
	}
}
