using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The material the Dvergr pieces are drawn in - a copy of the Dvergr wood floor's, its texture cut down to the planks
	/// and stretched across the whole width
	/// </summary>
	/// <remarks>
	/// The floor's texture is the planks on the left and nothing past them, and the piece shader leaves out what's see-through,
	/// so any face reaching past the planks would go unseen. The floor's material is left as it is
	/// </remarks>
	internal static class PlankMaterial
	{
		/// <summary>
		/// How solid a pixel has to be to count as part of the planks, out of 255
		/// </summary>
		internal const byte SolidAlpha = 128;

		/// <summary>
		/// How much of its color weathered wood keeps, how many times as bright it is and as deep its bumps are, and how
		/// glossy it is at most (see Weathered)
		/// </summary>
		private const float WeatheredColor = 0.45f;
		private const float WeatheredBrightness = 1.1f;
		private const float WeatheredBumps = 1.5f;
		private const float WeatheredGloss = 0.1f;

		/// <summary>
		/// Makes the pieces' material from the floor's
		/// </summary>
		/// <param name="floor">The floor's material</param>
		/// <param name="plank">Where the plank the floor shows lies in its texture, as texture coordinates</param>
		/// <param name="kept">Set to how much of the floor's texture's width the pieces' texture holds, stretched across
		/// its own - 1 when it's the floor's</param>
		/// <param name="plankColors">Set to the plank's pixels, a row at a time with its grain along the rows, or none when
		/// the texture couldn't be read</param>
		/// <param name="plankWidth">Set to how many pixels long each row of the plank is</param>
		/// <returns>The pieces' material, or the floor's own without a screen to draw on, like on a dedicated server, where
		/// nothing's drawn anyway</returns>
		public static Material Make(Material floor, Rect plank, out float kept, out Color32[] plankColors, out int plankWidth)
		{
			kept = 1f;
			plankColors = new Color32[0];
			plankWidth = 0;
			Texture source = floor.mainTexture;
			if (source == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(floor);
			}
			int width = source.width;
			int height = source.height;
			Color32[] pixels = ReadPixels(source, width, height, false);
			plankColors = Region(pixels, width, height, plank, out plankWidth);
			int solid = SolidWidth(pixels, width, height);
			if (solid <= 0)
			{
				Plugin.Log.LogWarning("The Dvergr wood texture " + source.name + " has no planks down its left side - the pieces drawn in it keep the game's material");
				return(floor);
			}
			kept = (float)solid / width;
			Material material = new Material(floor);
			material.name = floor.name + "_planks";
			material.mainTexture = Stretched(source, pixels, solid, false);
			// The piece shader reads its normal map where it reads its texture, so the normal map is stretched the same way,
			// or the pieces would show the flat part past the planks' bumps
			Texture bump = (material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null);
			if (bump != null)
			{
				Color32[] bumpPixels = ReadPixels(bump, bump.width, bump.height, true);
				int bumpSolid = Mathf.Clamp(Mathf.RoundToInt(kept * bump.width), 1, bump.width);
				material.SetTexture("_BumpMap", Stretched(bump, bumpPixels, bumpSolid, true));
			}
			return(material);
		}

		/// <summary>
		/// Makes a copy of a material whose texture has wood in one part, with that wood's color changed to a plank's
		/// </summary>
		/// <param name="game">The material</param>
		/// <param name="wood">Where the wood lies in its texture, as texture coordinates</param>
		/// <param name="plank">The plank's pixels</param>
		/// <param name="scale">Set to what each of the wood's channels was multiplied by</param>
		/// <returns>The copy, or the material itself without a screen to draw on, like on a dedicated server</returns>
		public static Material Tinted(Material game, Rect wood, Color32[] plank, out Color scale)
		{
			scale = Color.white;
			Texture source = game.mainTexture;
			if (source == null || plank.Length == 0 || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(game);
			}
			Color32[] pixels = ReadPixels(source, source.width, source.height, false);
			scale = Tint(pixels, source.width, source.height, wood, plank);
			return(Retextured(game, source, pixels, game.name + "_dark"));
		}

		/// <summary>
		/// Makes a copy of a material whose texture has wood in one part, with that wood's average color changed
		/// </summary>
		/// <param name="game">The material</param>
		/// <param name="wood">Where the wood lies in its texture, as texture coordinates</param>
		/// <param name="other">The parts of that which aren't wood</param>
		/// <param name="color">The wood's new average color</param>
		/// <param name="name">The copy's name</param>
		/// <returns>The copy, or the material itself without a screen to draw on, like on a dedicated server</returns>
		public static Material Painted(Material game, Rect wood, Rect[] other, Color color, string name)
		{
			Texture source = game.mainTexture;
			if (source == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(game);
			}
			Color32[] pixels = ReadPixels(source, source.width, source.height, false);
			TintTo(pixels, source.width, source.height, wood, other, color);
			return(Retextured(game, source, pixels, name));
		}

		/// <summary>
		/// Makes a weathered copy of a wood material - grayer (see Gray), rougher and duller, the way the game's worn dark
		/// wood differs from its new one
		/// </summary>
		/// <param name="wood">The material</param>
		/// <returns>The copy, or the material itself without a screen to draw on, like on a dedicated server</returns>
		public static Material Weathered(Material wood)
		{
			Texture source = wood.mainTexture;
			if (source == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(wood);
			}
			Color32[] pixels = ReadPixels(source, source.width, source.height, false);
			Gray(pixels);
			Material material = Retextured(wood, source, pixels, wood.name + "_weathered");
			if (material.HasProperty("_BumpScale"))
			{
				material.SetFloat("_BumpScale", material.GetFloat("_BumpScale") * WeatheredBumps);
			}
			if (material.HasProperty("_Glossiness"))
			{
				material.SetFloat("_Glossiness", Mathf.Min(material.GetFloat("_Glossiness"), WeatheredGloss));
			}
			return(material);
		}

		/// <summary>
		/// Grays a wood's colors and brightens them a little, keeping its grain and see-through
		/// </summary>
		/// <param name="pixels">The wood's pixels, changed in place</param>
		internal static void Gray(Color32[] pixels)
		{
			for (int i = 0; i < pixels.Length; i++)
			{
				Color32 pixel = pixels[i];
				float top = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
				pixel.r = Grayed(pixel.r, top);
				pixel.g = Grayed(pixel.g, top);
				pixel.b = Grayed(pixel.b, top);
				pixels[i] = pixel;
			}
		}

		/// <summary>
		/// Grays one channel of a pixel (see Gray)
		/// </summary>
		/// <param name="channel">The channel</param>
		/// <param name="top">The pixel's brightest channel</param>
		/// <returns>The channel, closer to the brightest and brightened</returns>
		private static byte Grayed(byte channel, float top)
		{
			return((byte)Mathf.Clamp(Mathf.RoundToInt((top - ((top - channel) * WeatheredColor)) * WeatheredBrightness), 0, 255));
		}

		/// <summary>
		/// Makes a copy of a material with other pixels in its texture
		/// </summary>
		/// <param name="game">The material</param>
		/// <param name="source">Its texture</param>
		/// <param name="pixels">The pixels, as many as the texture has</param>
		/// <param name="name">The copy's name, and its texture's</param>
		/// <returns>The copy</returns>
		private static Material Retextured(Material game, Texture source, Color32[] pixels, string name)
		{
			Texture2D texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, false);
			texture.name = name;
			texture.wrapMode = source.wrapMode;
			texture.filterMode = source.filterMode;
			texture.anisoLevel = source.anisoLevel;
			texture.SetPixels32(pixels);
			texture.Apply(true, true);
			Material material = new Material(game);
			material.name = name;
			material.mainTexture = texture;
			return(material);
		}

		/// <summary>
		/// Scales the colors of part of a texture so their average is a plank's, keeping its grain and see-through
		/// </summary>
		/// <param name="pixels">The texture's pixels, a row at a time from the bottom, changed in place</param>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <param name="area">The part, as texture coordinates</param>
		/// <param name="plank">The plank's pixels</param>
		/// <returns>What each channel was multiplied by</returns>
		internal static Color Tint(Color32[] pixels, int width, int height, Rect area, Color32[] plank)
		{
			return(TintTo(pixels, width, height, area, new Rect[0], Average(plank)));
		}

		/// <summary>
		/// Scales the colors of part of a texture so their average is a color, keeping its grain and see-through. The
		/// average is of its solid pixels, or of all of them when none is, as in a texture that keeps something else than
		/// see-through in its alpha
		/// </summary>
		/// <param name="pixels">The texture's pixels, a row at a time from the bottom, changed in place</param>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <param name="area">The part, as texture coordinates</param>
		/// <param name="other">The parts of that left as they are</param>
		/// <param name="color">The color</param>
		/// <returns>What each channel was multiplied by</returns>
		internal static Color TintTo(Color32[] pixels, int width, int height, Rect area, Rect[] other, Color color)
		{
			int x0 = Mathf.Clamp(Mathf.FloorToInt(area.xMin * width), 0, width - 1);
			int x1 = Mathf.Clamp(Mathf.CeilToInt(area.xMax * width), x0 + 1, width);
			int y0 = Mathf.Clamp(Mathf.FloorToInt(area.yMin * height), 0, height - 1);
			int y1 = Mathf.Clamp(Mathf.CeilToInt(area.yMax * height), y0 + 1, height);
			List<int> tinted = new List<int>();
			List<Color32> wood = new List<Color32>();
			for (int y = y0; y < y1; y++)
			{
				for (int x = x0; x < x1; x++)
				{
					Vector2 middle = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
					if (!System.Array.Exists(other, (Rect part) => part.Contains(middle)))
					{
						tinted.Add(y * width + x);
						wood.Add(pixels[y * width + x]);
					}
				}
			}
			if (!wood.Exists((Color32 pixel) => pixel.a >= SolidAlpha))
			{
				wood = wood.ConvertAll((Color32 pixel) => new Color32(pixel.r, pixel.g, pixel.b, 255));
			}
			Color from = Average(wood.ToArray());
			float red = color.r / Mathf.Max(from.r, 0.001f);
			float green = color.g / Mathf.Max(from.g, 0.001f);
			float blue = color.b / Mathf.Max(from.b, 0.001f);
			foreach (int at in tinted)
			{
				Color32 pixel = pixels[at];
				pixel.r = (byte)Mathf.Clamp(Mathf.RoundToInt(pixel.r * red), 0, 255);
				pixel.g = (byte)Mathf.Clamp(Mathf.RoundToInt(pixel.g * green), 0, 255);
				pixel.b = (byte)Mathf.Clamp(Mathf.RoundToInt(pixel.b * blue), 0, 255);
				pixels[at] = pixel;
			}
			return(new Color(red, green, blue));
		}

		/// <summary>
		/// Averages the solid pixels among some
		/// </summary>
		/// <param name="pixels">The pixels</param>
		/// <returns>Their average color, black when none is solid</returns>
		internal static Color Average(Color32[] pixels)
		{
			float red = 0f;
			float green = 0f;
			float blue = 0f;
			int count = 0;
			foreach (Color32 pixel in pixels)
			{
				if (pixel.a >= SolidAlpha)
				{
					red += pixel.r;
					green += pixel.g;
					blue += pixel.b;
					count++;
				}
			}
			float scale = 1f / (Mathf.Max(count, 1) * 255f);
			return(new Color(red * scale, green * scale, blue * scale));
		}

		/// <summary>
		/// Makes a texture from another's columns on the left, stretched across its whole width (see Stretch)
		/// </summary>
		/// <param name="source">The texture</param>
		/// <param name="pixels">Its pixels</param>
		/// <param name="solid">How many columns on the left to stretch</param>
		/// <param name="data">True for data like a normal map, whose channels are kept as they are, its alpha included, and
		/// false for a color texture, made solid</param>
		/// <returns>The stretched texture</returns>
		private static Texture2D Stretched(Texture source, Color32[] pixels, int solid, bool data)
		{
			Texture2D texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, data);
			texture.name = source.name + "_planks";
			texture.wrapMode = TextureWrapMode.Repeat;
			texture.filterMode = source.filterMode;
			texture.anisoLevel = source.anisoLevel;
			texture.SetPixels32(Stretch(pixels, source.width, source.height, solid, !data));
			texture.Apply(true, true);
			return(texture);
		}

		/// <summary>
		/// Reads a texture's pixels through a render texture, since the game's textures can't be read directly
		/// </summary>
		/// <param name="source">The texture</param>
		/// <param name="width">Its width</param>
		/// <param name="height">Its height</param>
		/// <param name="linear">True for data like a normal map, read as it's stored, false for a color texture</param>
		/// <returns>The pixels, bottom row first</returns>
		internal static Color32[] ReadPixels(Texture source, int width, int height, bool linear)
		{
			RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, (linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB));
			RenderTexture previous = RenderTexture.active;
			Graphics.Blit(source, target);
			RenderTexture.active = target;
			Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false, linear);
			copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(target);
			Color32[] pixels = copy.GetPixels32();
			Object.Destroy(copy);
			return(pixels);
		}

		/// <summary>
		/// Takes the pixels of part of a texture
		/// </summary>
		/// <param name="pixels">The texture's pixels, a row at a time from the bottom</param>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <param name="area">The part, as texture coordinates</param>
		/// <param name="regionWidth">Set to the part's width in pixels</param>
		/// <returns>Its pixels, a row at a time from the bottom</returns>
		internal static Color32[] Region(Color32[] pixels, int width, int height, Rect area, out int regionWidth)
		{
			int x0 = Mathf.Clamp(Mathf.FloorToInt(area.xMin * width), 0, width - 1);
			int x1 = Mathf.Clamp(Mathf.CeilToInt(area.xMax * width), x0 + 1, width);
			int y0 = Mathf.Clamp(Mathf.FloorToInt(area.yMin * height), 0, height - 1);
			int y1 = Mathf.Clamp(Mathf.CeilToInt(area.yMax * height), y0 + 1, height);
			regionWidth = x1 - x0;
			Color32[] region = new Color32[(x1 - x0) * (y1 - y0)];
			int at = 0;
			for (int y = y0; y < y1; y++)
			{
				for (int x = x0; x < x1; x++)
				{
					region[at] = pixels[y * width + x];
					at++;
				}
			}
			return(region);
		}

		/// <summary>
		/// Counts the columns from the left of a texture that are solid all the way down
		/// </summary>
		/// <param name="pixels">The pixels, a row at a time</param>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <returns>How many columns</returns>
		internal static int SolidWidth(Color32[] pixels, int width, int height)
		{
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					if (pixels[y * width + x].a < SolidAlpha)
					{
						return(x);
					}
				}
			}
			return(width);
		}

		/// <summary>
		/// Stretches a texture's solid columns on the left across its whole width, blending between neighboring columns
		/// </summary>
		/// <param name="pixels">The pixels, a row at a time</param>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <param name="solid">How many columns on the left are solid</param>
		/// <param name="makeSolid">True to make every pixel solid, false to keep each pixel's alpha</param>
		/// <returns>The stretched pixels, the same size</returns>
		internal static Color32[] Stretch(Color32[] pixels, int width, int height, int solid, bool makeSolid)
		{
			Color32[] stretched = new Color32[width * height];
			for (int x = 0; x < width; x++)
			{
				// Each column's middle lands on the same share of the way across the solid columns' middles
				float from = ((width > 1) ? x * (solid - 1) / (float)(width - 1) : 0f);
				int left = Mathf.FloorToInt(from);
				int right = Mathf.Min(left + 1, solid - 1);
				float blend = from - left;
				for (int y = 0; y < height; y++)
				{
					Color32 color = Color32.Lerp(pixels[y * width + left], pixels[y * width + right], blend);
					if (makeSolid)
					{
						color.a = 255;
					}
					stretched[y * width + x] = color;
				}
			}
			return(stretched);
		}
	}
}
