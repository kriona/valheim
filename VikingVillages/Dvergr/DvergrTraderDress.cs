using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Gives a Dvergr trader wearing Hildir's model a dress of its own color, with beads to go with it - half of them
	/// keeping Hildir's red dress with its green and maroon beads, the rest in blue, green, purple, ochre or charcoal (see
	/// DvergrTraderLook). Each trader's dress is picked from its ZDO's id, so every client sees the same one without
	/// it being stored
	/// </summary>
	/// <remarks>
	/// Hildir's body and skirt share one 128x128 texture, HildirBody_d, which holds her dress - a white bodice fading
	/// into the red skirt - beside her teal skin, her hair and the two colored squares her beads are mapped onto. The
	/// recolored copy is made by drawing the game's texture into a render texture and reading it back, since the game's
	/// textures can't be read directly, and each dress's material is made once and shared by every trader wearing it.
	/// The areas below are given in pixels of the full-size texture, counted from its top left, and scaled to the size
	/// it's read at
	/// </remarks>
	internal static class DvergrTraderDress
	{
		/// <summary>
		/// The name of Hildir's material, and of the texture property her colors come from
		/// </summary>
		private const string MaterialName = "HildirBody_mat";
		private const string MainTexture = "_MainTex";

		/// <summary>
		/// The size of Hildir's texture in pixels, that the areas are given in
		/// </summary>
		internal const int TextureSize = 128;

		/// <summary>
		/// The area of the texture holding the dress - both shapes of the bodice fading into the skirt - as left, top,
		/// right and bottom, the right and bottom left out. It holds a gray strip for her bracelet too, which keeps its
		/// color since it has none to move
		/// </summary>
		internal static readonly int[] DressArea = { 0, 70, 102, 128 };

		/// <summary>
		/// The strip right of the dress area that the skirt's edge runs into, between a brown square above, a teal one
		/// beside it and a dark brown one below - only its red pixels are the skirt's (see IsSkirtRed)
		/// </summary>
		internal static readonly int[] SkirtEdgeArea = { 102, 74, 114, 100 };

		/// <summary>
		/// The hues the skirt's red runs between in the skirt's edge, in degrees going up from the first through 0 to the
		/// second, and how saturated a pixel there has to be to be part of it - the brown and teal squares beside it fall
		/// outside these
		/// </summary>
		internal const float SkirtHueFrom = 340f;
		internal const float SkirtHueTo = 30f;
		internal const float SkirtSaturation = 0.35f;

		/// <summary>
		/// The areas of the texture holding the green beads and the maroon ones, as left, top, right and bottom
		/// </summary>
		internal static readonly int[] FirstBeadArea = { 20, 60, 29, 70 };
		internal static readonly int[] SecondBeadArea = { 30, 60, 40, 70 };

		/// <summary>
		/// The hue of Hildir's red dress, in degrees, which a dress's hue moves it from
		/// </summary>
		internal const float HildirHue = 10f;

		/// <summary>
		/// How saturated a pixel is when it takes all of a dress's change in saturation and brightness - less saturated
		/// ones, like the white bodice, take a share of it, so the bodice stays white
		/// </summary>
		internal const float FullSaturation = 0.35f;

		/// <summary>
		/// How saturated a pixel of a bead's square has to be to be part of the bead - the white around the square stays
		/// </summary>
		internal const float BeadSaturation = 0.25f;

		/// <summary>
		/// A dress's color and its beads'
		/// </summary>
		internal class Dress
		{
			/// <summary>
			/// Its name, for the log
			/// </summary>
			public string Name;

			/// <summary>
			/// How likely it is, against the others
			/// </summary>
			public float Weight;

			/// <summary>
			/// Whether it's Hildir's own, which keeps her texture as it is
			/// </summary>
			public bool Hildirs;

			/// <summary>
			/// The hue the dress's red moves to, in degrees, and how far its saturation and brightness are scaled
			/// </summary>
			public float Hue;
			public float Saturation;
			public float Value;

			/// <summary>
			/// The colors the green beads and the maroon ones take
			/// </summary>
			public Color32 FirstBead;
			public Color32 SecondBead;
		}

		/// <summary>
		/// Every dress a trader can wear, Hildir's own first
		/// </summary>
		internal static readonly Dress[] Dresses =
		{
			new Dress { Name = "red", Weight = 50f, Hildirs = true },
			new Dress { Name = "blue", Weight = 10f, Hue = 215f, Saturation = 1f, Value = 0.85f, FirstBead = new Color32(200, 140, 40, 255), SecondBead = new Color32(220, 215, 200, 255) },
			new Dress { Name = "green", Weight = 10f, Hue = 130f, Saturation = 0.8f, Value = 0.8f, FirstBead = new Color32(200, 140, 40, 255), SecondBead = new Color32(85, 10, 31, 255) },
			new Dress { Name = "purple", Weight = 10f, Hue = 285f, Saturation = 0.8f, Value = 0.85f, FirstBead = new Color32(210, 170, 60, 255), SecondBead = new Color32(40, 120, 120, 255) },
			new Dress { Name = "ochre", Weight = 10f, Hue = 42f, Saturation = 1f, Value = 1.15f, FirstBead = new Color32(40, 70, 140, 255), SecondBead = new Color32(85, 10, 31, 255) },
			new Dress { Name = "charcoal", Weight = 10f, Hue = 220f, Saturation = 0.25f, Value = 0.45f, FirstBead = new Color32(150, 30, 30, 255), SecondBead = new Color32(190, 190, 195, 255) }
		};

		/// <summary>
		/// Each dress's material, made from Hildir's the first time a trader wears it, by the dress's place in Dresses
		/// </summary>
		private static readonly Dictionary<int, Material> Made = new Dictionary<int, Material>();

		/// <summary>
		/// Puts a trader's dress on Hildir's model, swapping her material on every renderer of the model for the dress's
		/// </summary>
		/// <param name="model">The copy of Hildir's model the trader wears</param>
		/// <param name="zdo">The trader's ZDO, which picks its dress</param>
		public static void Apply(GameObject model, ZDO zdo)
		{
			if (model == null || zdo == null)
			{
				return;
			}
			int dress = Pick(Roll(zdo.m_uid.UserID, zdo.m_uid.ID));
			if (Dresses[dress].Hildirs)
			{
				return;
			}
			foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				bool changed = false;
				for (int i = 0; i < materials.Length; i++)
				{
					if (materials[i] != null && materials[i].name.StartsWith(MaterialName))
					{
						Material made = MaterialFor(materials[i], dress);
						if (made != null)
						{
							materials[i] = made;
							changed = true;
						}
					}
				}
				if (changed)
				{
					renderer.sharedMaterials = materials;
				}
			}
		}

		/// <summary>
		/// Gets a dress's material, making it from Hildir's the first time it's asked for
		/// </summary>
		/// <param name="hildirs">Hildir's material</param>
		/// <param name="dress">The dress, by its place in Dresses</param>
		/// <returns>The material, or null when Hildir's texture couldn't be read</returns>
		private static Material MaterialFor(Material hildirs, int dress)
		{
			if (Made.TryGetValue(dress, out Material made) && made != null)
			{
				return(made);
			}
			Texture source = hildirs.GetTexture(MainTexture);
			Texture2D recolored = ((source != null) ? Recolor(source, Dresses[dress]) : null);
			if (recolored == null)
			{
				Plugin.Log.LogWarning("Couldn't read Hildir's texture for a Dvergr trader's " + Dresses[dress].Name + " dress - it wears Hildir's red");
				return(null);
			}
			made = new Material(hildirs);
			made.name = MaterialName + " (" + Dresses[dress].Name + ")";
			made.SetTexture(MainTexture, recolored);
			Made[dress] = made;
			return(made);
		}

		/// <summary>
		/// Copies Hildir's texture with a dress's colors - drawing it into a render texture and reading that back
		/// </summary>
		/// <param name="source">Hildir's texture</param>
		/// <param name="dress">The dress</param>
		/// <returns>The copy, or null when it couldn't be read</returns>
		private static Texture2D Recolor(Texture source, Dress dress)
		{
			int width = source.width;
			int height = source.height;
			if (width <= 0 || height <= 0)
			{
				return(null);
			}
			RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			RenderTexture before = RenderTexture.active;
			Graphics.Blit(source, target);
			RenderTexture.active = target;
			Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, true);
			copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			RenderTexture.active = before;
			RenderTexture.ReleaseTemporary(target);
			Color32[] pixels = copy.GetPixels32();
			RecolorPixels(pixels, width, height, dress);
			copy.SetPixels32(pixels);
			copy.filterMode = source.filterMode;
			copy.wrapMode = source.wrapMode;
			copy.anisoLevel = source.anisoLevel;
			copy.name = source.name + " (" + dress.Name + ")";
			copy.Apply(true, true);
			return(copy);
		}

		/// <summary>
		/// Recolors the dress and beads in a copy of Hildir's texture's pixels, read at any size - rows from the bottom,
		/// as Unity lays them out
		/// </summary>
		/// <param name="pixels">The pixels, recolored in place</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="dress">The dress</param>
		internal static void RecolorPixels(Color32[] pixels, int width, int height, Dress dress)
		{
			if (dress.Hildirs)
			{
				return;
			}
			ForEachIn(DressArea, width, height, (int index) =>
			{
				pixels[index] = RecolorDress(pixels[index], dress);
			});
			ForEachIn(SkirtEdgeArea, width, height, (int index) =>
			{
				if (IsSkirtRed(pixels[index]))
				{
					pixels[index] = RecolorDress(pixels[index], dress);
				}
			});
			RecolorBeads(pixels, width, height, FirstBeadArea, dress.FirstBead);
			RecolorBeads(pixels, width, height, SecondBeadArea, dress.SecondBead);
		}

		/// <summary>
		/// Recolors one bead's square - each of its pixels saturated enough to be part of the bead taking the bead's new
		/// color, as much brighter or darker as it was than the square's average, so the bead keeps its shading
		/// </summary>
		/// <param name="pixels">The pixels, recolored in place</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="area">The square, in pixels of the full-size texture</param>
		/// <param name="color">The bead's new color</param>
		private static void RecolorBeads(Color32[] pixels, int width, int height, int[] area, Color32 color)
		{
			float total = 0f;
			int count = 0;
			ForEachIn(area, width, height, (int index) =>
			{
				if (IsBead(pixels[index]))
				{
					total += Luminance(pixels[index]);
					count++;
				}
			});
			if (count == 0 || total <= 0f)
			{
				return;
			}
			float average = total / count;
			ForEachIn(area, width, height, (int index) =>
			{
				if (IsBead(pixels[index]))
				{
					pixels[index] = RecolorBead(pixels[index], color, average);
				}
			});
		}

		/// <summary>
		/// Runs an action for every pixel of an area given in pixels of the full-size texture, scaled to the size it's
		/// read at
		/// </summary>
		/// <param name="area">Left, top, right and bottom, from the top left, the right and bottom left out</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="action">What to do with each pixel's index in the pixels, whose rows go from the bottom</param>
		internal static void ForEachIn(int[] area, int width, int height, System.Action<int> action)
		{
			int left = Scaled(area[0], width);
			int top = Scaled(area[1], height);
			int right = Scaled(area[2], width);
			int bottom = Scaled(area[3], height);
			for (int fromTop = top; fromTop < bottom; fromTop++)
			{
				int row = height - 1 - fromTop;
				for (int column = left; column < right; column++)
				{
					action(row * width + column);
				}
			}
		}

		/// <summary>
		/// Scales a place given in pixels of the full-size texture to the size it's read at
		/// </summary>
		/// <param name="pixel">The place</param>
		/// <param name="size">The size it's read at, across or down</param>
		/// <returns>The place at that size</returns>
		private static int Scaled(int pixel, int size)
		{
			return(Mathf.Clamp(Mathf.RoundToInt(pixel * (float)size / TextureSize), 0, size));
		}

		/// <summary>
		/// Recolors a pixel of the dress - its hue moved as far as the dress's hue is from Hildir's red, and its
		/// saturation and brightness scaled by a share that grows with how saturated it is, so white stays white
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="dress">The dress</param>
		/// <returns>The pixel recolored</returns>
		internal static Color32 RecolorDress(Color32 pixel, Dress dress)
		{
			ToHsv(pixel, out float hue, out float saturation, out float value);
			float share = Mathf.Clamp01(saturation / FullSaturation);
			hue = Mathf.Repeat(hue + (dress.Hue - HildirHue) / 360f, 1f);
			saturation = Mathf.Clamp01(saturation * (1f + (dress.Saturation - 1f) * share));
			value = Mathf.Clamp01(value * (1f + (dress.Value - 1f) * share));
			return(FromHsv(hue, saturation, value, pixel.a));
		}

		/// <summary>
		/// Recolors a pixel of a bead - the bead's new color, as much brighter or darker as the pixel was than its
		/// square's average
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="color">The bead's new color</param>
		/// <param name="average">The average luminance of the bead's square</param>
		/// <returns>The pixel recolored</returns>
		internal static Color32 RecolorBead(Color32 pixel, Color32 color, float average)
		{
			float scale = ((average > 0f) ? Luminance(pixel) / average : 1f);
			return(new Color32(Channel(color.r * scale), Channel(color.g * scale), Channel(color.b * scale), pixel.a));
		}

		/// <summary>
		/// Checks whether a pixel of the skirt's edge is the skirt's red, not the brown or teal squares beside it
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		internal static bool IsSkirtRed(Color32 pixel)
		{
			ToHsv(pixel, out float hue, out float saturation, out float _);
			float degrees = hue * 360f;
			return(saturation >= SkirtSaturation && (degrees >= SkirtHueFrom || degrees <= SkirtHueTo));
		}

		/// <summary>
		/// Checks whether a pixel of a bead's square is part of the bead, saturated enough not to be the white around it
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		internal static bool IsBead(Color32 pixel)
		{
			ToHsv(pixel, out float _, out float saturation, out float _);
			return(saturation >= BeadSaturation);
		}

		/// <summary>
		/// Gets how bright a pixel looks, from 0 to 255
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>Its luminance</returns>
		internal static float Luminance(Color32 pixel)
		{
			return(0.299f * pixel.r + 0.587f * pixel.g + 0.114f * pixel.b);
		}

		/// <summary>
		/// Rounds a color channel to a byte, clamped to 0-255
		/// </summary>
		/// <param name="value">The channel, from 0 to 255</param>
		/// <returns>The byte</returns>
		private static byte Channel(float value)
		{
			return((byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255));
		}

		/// <summary>
		/// Splits a pixel into hue, saturation and brightness, each from 0 to 1
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="hue">Set to its hue</param>
		/// <param name="saturation">Set to its saturation</param>
		/// <param name="value">Set to its brightness</param>
		internal static void ToHsv(Color32 pixel, out float hue, out float saturation, out float value)
		{
			float r = pixel.r / 255f;
			float g = pixel.g / 255f;
			float b = pixel.b / 255f;
			float max = Mathf.Max(r, Mathf.Max(g, b));
			float min = Mathf.Min(r, Mathf.Min(g, b));
			float delta = max - min;
			value = max;
			saturation = ((max > 0f) ? delta / max : 0f);
			if (delta <= 0f)
			{
				hue = 0f;
			}
			else if (max == r)
			{
				hue = Mathf.Repeat((g - b) / delta / 6f, 1f);
			}
			else if (max == g)
			{
				hue = ((b - r) / delta + 2f) / 6f;
			}
			else
			{
				hue = ((r - g) / delta + 4f) / 6f;
			}
		}

		/// <summary>
		/// Makes a pixel from hue, saturation and brightness, each from 0 to 1
		/// </summary>
		/// <param name="hue">The hue</param>
		/// <param name="saturation">The saturation</param>
		/// <param name="value">The brightness</param>
		/// <param name="alpha">The pixel's alpha</param>
		/// <returns>The pixel</returns>
		internal static Color32 FromHsv(float hue, float saturation, float value, byte alpha)
		{
			float sector = Mathf.Repeat(hue, 1f) * 6f;
			int index = Mathf.FloorToInt(sector) % 6;
			float fraction = sector - Mathf.Floor(sector);
			float p = value * (1f - saturation);
			float q = value * (1f - saturation * fraction);
			float t = value * (1f - saturation * (1f - fraction));
			float r;
			float g;
			float b;
			switch (index)
			{
				case 0:
					r = value;
					g = t;
					b = p;
					break;
				case 1:
					r = q;
					g = value;
					b = p;
					break;
				case 2:
					r = p;
					g = value;
					b = t;
					break;
				case 3:
					r = p;
					g = q;
					b = value;
					break;
				case 4:
					r = t;
					g = p;
					b = value;
					break;
				default:
					r = value;
					g = p;
					b = q;
					break;
			}
			return(new Color32(Channel(r * 255f), Channel(g * 255f), Channel(b * 255f), alpha));
		}

		/// <summary>
		/// Picks a dress by a roll, each as likely as its weight against the others'
		/// </summary>
		/// <param name="roll">A number from 0 to 1</param>
		/// <returns>The dress, by its place in Dresses</returns>
		internal static int Pick(float roll)
		{
			float total = 0f;
			foreach (Dress dress in Dresses)
			{
				total += dress.Weight;
			}
			float at = Mathf.Clamp01(roll) * total;
			for (int i = 0; i < Dresses.Length; i++)
			{
				at -= Dresses[i].Weight;
				if (at < 0f)
				{
					return(i);
				}
			}
			return(Dresses.Length - 1);
		}

		/// <summary>
		/// Works out a trader's roll for its dress from its ZDO's id, the same on every client
		/// </summary>
		/// <param name="userId">The id's user part</param>
		/// <param name="id">The id's number part</param>
		/// <returns>A number from 0 up to 1</returns>
		internal static float Roll(long userId, uint id)
		{
			unchecked
			{
				ulong mixed = (ulong)userId * 0x9E3779B97F4A7C15UL ^ (ulong)id * 0xC2B2AE3D27D4EB4FUL ^ 0xD1E55UL;
				mixed ^= mixed >> 30;
				mixed *= 0xBF58476D1CE4E5B9UL;
				mixed ^= mixed >> 27;
				mixed *= 0x94D049BB133111EBUL;
				mixed ^= mixed >> 31;
				return((float)((mixed >> 40) / (double)(1UL << 24)));
			}
		}
	}
}
