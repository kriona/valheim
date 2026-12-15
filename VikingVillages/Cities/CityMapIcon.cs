using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The icon a city's pin has on the map - when the player finds it, buys its map from a Merchant or pins it with
	/// vv_villagemap - and the city map has in a Merchant's shop. The pin stays the game's Home pin, so the map's filter
	/// for Home pins shows and hides it, with this icon in place of the house
	/// </summary>
	internal static class CityMapIcon
	{
		/// <summary>
		/// The icon's name in the DLL (see VikingVillages.csproj)
		/// </summary>
		private const string IconName = "Cities/Icons/map_icon.png";

		/// <summary>
		/// How much of the game's Home pin's height is clear under its house - 3 rows of its 60
		/// </summary>
		internal const float HouseClearBelow = 3f / 60f;

		/// <summary>
		/// How opaque a pixel has to be to count as part of the icon's picture rather than the clear space around it,
		/// out of 255
		/// </summary>
		internal const byte SolidAlpha = 20;

		/// <summary>
		/// How much of the icon's height is clear under its picture, worked out once it's made, or -1 before
		/// </summary>
		private static float clearBelow = -1f;

		/// <summary>
		/// The icon, square the way the map draws a pin, or null when it can't be read
		/// </summary>
		internal static Sprite Sprite
		{
			get
			{
				return(EmbeddedSprites.Get(IconName));
			}
		}

		/// <summary>
		/// Works out how far below a pin's middle the map puts its name, for a city's pin drawn at double size, so the
		/// name sits as far under the city's picture as a village's name does under the house - the half of a pin the
		/// icon grows below where the game puts a name, less the clear space under the picture beyond the house's
		/// </summary>
		/// <param name="size">The size the map draws a pin at, in pixels</param>
		/// <returns>How far to move the name down, in pixels</returns>
		internal static float NameDrop(float size)
		{
			if (clearBelow < 0f)
			{
				Sprite sprite = Sprite;
				clearBelow = ((sprite != null) ? ClearBelow(sprite.texture.GetPixels32(), sprite.texture.width, sprite.texture.height) : 0f);
			}
			return(NameDrop(size, clearBelow));
		}

		/// <summary>
		/// Works out how far below a pin's middle the map puts its name, for a city's pin drawn at double size (see
		/// NameDrop)
		/// </summary>
		/// <param name="size">The size the map draws a pin at, in pixels</param>
		/// <param name="clear">How much of the icon's height is clear under its picture, from 0 to 1</param>
		/// <returns>How far to move the name down, in pixels</returns>
		internal static float NameDrop(float size, float clear)
		{
			return(size / 2f - (clear * size * 2f - HouseClearBelow * size));
		}

		/// <summary>
		/// Works out how much of an image's height is clear under its picture - the rows at its bottom with no pixel
		/// opaque enough to count (see SolidAlpha)
		/// </summary>
		/// <param name="pixels">The image's pixels, row by row from the bottom</param>
		/// <param name="width">Its width, in pixels</param>
		/// <param name="height">Its height, in pixels</param>
		/// <returns>The clear part of its height, from 0 to 1 - 0 for an image with nothing clear under it, or none at
		/// all</returns>
		internal static float ClearBelow(Color32[] pixels, int width, int height)
		{
			for (int row = 0; row < height; row++)
			{
				for (int x = 0; x < width; x++)
				{
					if (pixels[row * width + x].a > SolidAlpha)
					{
						return((float)row / height);
					}
				}
			}
			return(0f);
		}

		/// <summary>
		/// Gives a pin the city's icon at double size, the way the game draws a trader's camp, so it stands out from the
		/// villages' houses - taking down the marker the map shows for it, so the map makes it again at that size
		/// </summary>
		/// <param name="pin">The pin, or null</param>
		internal static void Apply(Minimap.PinData pin)
		{
			Sprite sprite = Sprite;
			if (pin == null || sprite == null || (pin.m_icon == sprite && pin.m_doubleSize))
			{
				return;
			}
			pin.m_icon = sprite;
			pin.m_doubleSize = true;
			if (pin.m_uiElement != null && Minimap.instance != null)
			{
				Minimap.instance.DestroyPinMarker(pin);
				Minimap.instance.m_pinUpdateRequired = true;
			}
		}
	}
}
