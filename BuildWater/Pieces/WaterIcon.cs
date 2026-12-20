using System.Collections.Generic;
using UnityEngine;

namespace BuildWater
{
	/// <summary>
	/// Makes a water piece's icon - its shape seen from above, filled with water's blue and rimmed darker, at the same
	/// scale for every piece, so the 1x1 shows half the size of the 2x2
	/// </summary>
	internal static class WaterIcon
	{
		/// <summary>
		/// How far the icon reaches from the middle of a 2x2 piece, in meters, leaving room around it
		/// </summary>
		private const float ViewHalf = 1.15f;

		/// <summary>
		/// How wide the rim is, in meters
		/// </summary>
		private const float RimWidth = 0.08f;

		/// <summary>
		/// How many points across each pixel is looked at in each direction, to smooth its edges
		/// </summary>
		private const int Oversample = 3;

		/// <summary>
		/// The fill's color at the shape's far corner and near corner, and the rim's
		/// </summary>
		private static readonly Color FarColor = new Color(0.45f, 0.74f, 0.93f, 1f);
		private static readonly Color NearColor = new Color(0.13f, 0.40f, 0.68f, 1f);
		private static readonly Color RimColor = new Color(0.06f, 0.20f, 0.38f, 1f);

		/// <summary>
		/// Makes a piece's icon the size of another icon
		/// </summary>
		/// <param name="shape">The piece's shape</param>
		/// <param name="like">An icon of the size and pixels per unit to make it, or null for 64 pixels at 100</param>
		/// <returns>The icon</returns>
		public static Sprite Make(WaterShape shape, Sprite like)
		{
			int width = ((like != null) ? Mathf.RoundToInt(like.rect.width) : 64);
			int height = ((like != null) ? Mathf.RoundToInt(like.rect.height) : 64);
			float pixelsPerUnit = ((like != null) ? like.pixelsPerUnit : 100f);
			Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
			texture.name = "BuildWater icon " + shape;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.SetPixels32(Pixels(shape, width, height));
			texture.Apply(false, true);
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
			sprite.name = texture.name;
			return(sprite);
		}

		/// <summary>
		/// The icon's pixels, row by row from the bottom - each the share of its points inside the shape, colored by
		/// whether they're on the rim and how far across the shape they are
		/// </summary>
		/// <param name="shape">The piece's shape</param>
		/// <param name="width">The icon's width in pixels</param>
		/// <param name="height">The icon's height in pixels</param>
		/// <returns>The pixels</returns>
		internal static Color32[] Pixels(WaterShape shape, int width, int height)
		{
			List<Vector2> outline = WaterShapes.Outline(shape);
			Color32[] pixels = new Color32[width * height];
			int points = Oversample * Oversample;
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					Color sum = new Color(0f, 0f, 0f, 0f);
					int inside = 0;
					for (int i = 0; i < Oversample; i++)
					{
						for (int j = 0; j < Oversample; j++)
						{
							Vector2 point = new Vector2(Across(x, i, width), Across(y, j, height));
							if (!WaterShapes.InPolygon(outline, point))
							{
								continue;
							}
							inside++;
							sum += Fill(outline, point);
						}
					}
					if (inside == 0)
					{
						continue;
					}
					Color color = sum / inside;
					color.a = (float)inside / points;
					pixels[(y * width) + x] = color;
				}
			}
			return(pixels);
		}

		/// <summary>
		/// Where one of a pixel's points is across the icon, in a 2x2 piece's space
		/// </summary>
		/// <param name="pixel">The pixel's column or row</param>
		/// <param name="point">Which of the pixel's points</param>
		/// <param name="size">The icon's width or height in pixels</param>
		/// <returns>The point's x or z, in meters</returns>
		private static float Across(int pixel, int point, int size)
		{
			float share = (pixel + ((point + 0.5f) / Oversample)) / size;
			return(-ViewHalf + (share * 2f * ViewHalf));
		}

		/// <summary>
		/// The color at a point inside the shape - the rim's near the outline, and otherwise lighter toward the far
		/// corner
		/// </summary>
		/// <param name="outline">The shape's outline</param>
		/// <param name="point">The point</param>
		/// <returns>The color</returns>
		private static Color Fill(List<Vector2> outline, Vector2 point)
		{
			if (WaterShapes.DistanceToOutline(outline, point) < RimWidth)
			{
				return(RimColor);
			}
			float across = Mathf.Clamp01(((point.x + point.y) / (4f * ViewHalf)) + 0.5f);
			return(Color.Lerp(NearColor, FarColor, across));
		}
	}
}
