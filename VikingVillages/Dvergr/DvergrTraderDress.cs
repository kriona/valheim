using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Gives an NPC Dvergr wearing Hildir's model a dress in one of the colors of the biome she comes from, with beads to go
	/// with it - Hildir's red dress with its green and maroon beads is one of the Ashlands' (see PCDvergr.ColorKey) - and
	/// red hair and a charcoal top for the Ashlands, and brown hair and gold armbands for the Deep North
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
		internal const string MainTexture = "_MainTex";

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
		/// The areas of the texture holding her hair and eyebrows, and her gray armbands, as left, top, right and bottom, and
		/// how saturated a pixel there is at most to be part of them
		/// </summary>
		internal static readonly int[] HairArea = { 84, 0, 128, 74 };
		internal static readonly int[] ArmbandArea = { 0, 64, 9, 104 };
		internal const float MostGraySaturation = 0.22f;

		/// <summary>
		/// How bright the gray of her armbands is, which becomes the gold of the Deep North's
		/// </summary>
		internal const float ArmbandValue = 0.35f;

		/// <summary>
		/// The areas of the texture holding the dress's white top - its collar, and the bodice fading into the skirt, leaving
		/// out the armbands' gray strip - and the charcoal it is on the Ashlands' dresses
		/// </summary>
		internal static readonly int[][] TopAreas = { new[] { 46, 12, 84, 78 }, new[] { 11, 78, 102, 128 }, new[] { 11, 70, 46, 78 }, new[] { 84, 70, 102, 78 } };
		private static readonly Color Charcoal = new Color(0.17f, 0.175f, 0.195f);

		/// <summary>
		/// How bright the white top is, and a pixel is at least to be part of it, and the least of the red, green and blue in
		/// the skirt's red and in the top's white, which tell how white a pixel between them is
		/// </summary>
		private const float TopValue = 0.86f;
		private const float LeastTopValue = 0.3f;
		private const float SkirtLeast = 0.12f;
		private const float TopLeast = 0.78f;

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
			/// The biomes of the Dvergr who wear it, with every biome easier than the Mistlands counting as the Meadows (see
			/// PickFor)
			/// </summary>
			public Heightmap.Biome Biomes;

			/// <summary>
			/// Whether it's Hildir's own, which keeps its color and beads as they are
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
		/// Every dress, Hildir's own first
		/// </summary>
		internal static readonly Dress[] Dresses =
		{
			new Dress { Name = "red", Biomes = Heightmap.Biome.AshLands, Hildirs = true },
			new Dress { Name = "blue", Biomes = Heightmap.Biome.Mistlands | Heightmap.Biome.DeepNorth, Hue = 215f, Saturation = 1f, Value = 0.85f, FirstBead = new Color32(200, 140, 40, 255), SecondBead = new Color32(220, 215, 200, 255) },
			new Dress { Name = "green", Biomes = Heightmap.Biome.Meadows | Heightmap.Biome.DeepNorth, Hue = 130f, Saturation = 0.8f, Value = 0.8f, FirstBead = new Color32(200, 140, 40, 255), SecondBead = new Color32(85, 10, 31, 255) },
			new Dress { Name = "purple", Biomes = Heightmap.Biome.Mistlands | Heightmap.Biome.DeepNorth, Hue = 285f, Saturation = 0.8f, Value = 0.85f, FirstBead = new Color32(210, 170, 60, 255), SecondBead = new Color32(40, 120, 120, 255) },
			new Dress { Name = "yellow", Biomes = Heightmap.Biome.AshLands, Hue = 47f, Saturation = 0.95f, Value = 1.5f, FirstBead = new Color32(40, 70, 140, 255), SecondBead = new Color32(85, 10, 31, 255) },
			new Dress { Name = "orange", Biomes = Heightmap.Biome.AshLands, Hue = 27f, Saturation = 1f, Value = 1.4f, FirstBead = new Color32(40, 120, 120, 255), SecondBead = new Color32(220, 215, 200, 255) },
			new Dress { Name = "charcoal", Biomes = Heightmap.Biome.Meadows, Hue = 220f, Saturation = 0.25f, Value = 0.45f, FirstBead = new Color32(150, 30, 30, 255), SecondBead = new Color32(190, 190, 195, 255) }
		};

		/// <summary>
		/// Each recolored material, made from the game's the first time it's worn, by the name of the game's and the color
		/// </summary>
		private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();

		/// <summary>
		/// Puts a dress on Hildir's model, swapping her material on every renderer of the model for the dress's
		/// </summary>
		/// <param name="model">The copy of Hildir's model</param>
		/// <param name="index">The dress, by its place in Dresses</param>
		/// <param name="home">The biome of the Dvergr wearing it, which her hair, armbands and the dress's top go by</param>
		public static void Apply(GameObject model, int index, Heightmap.Biome home)
		{
			Dress dress = Dresses[Mathf.Clamp(index, 0, Dresses.Length - 1)];
			Swap(model, MaterialName, dress.Name + " " + home, (Color32[] pixels, int width, int height) => RecolorPixels(pixels, width, height, dress, home));
		}

		/// <summary>
		/// Swaps one of the game's materials on every renderer of a model for a recolored copy
		/// </summary>
		/// <param name="model">The model</param>
		/// <param name="materialName">The game's material's name</param>
		/// <param name="color">The color's name</param>
		/// <param name="recolor">Recolors its texture's pixels in place, given them and its width and height</param>
		internal static void Swap(GameObject model, string materialName, string color, System.Action<Color32[], int, int> recolor)
		{
			foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				bool changed = false;
				for (int i = 0; i < materials.Length; i++)
				{
					if (materials[i] != null && materials[i].name.StartsWith(materialName))
					{
						Material made = MaterialFor(materials[i], materialName, color, recolor);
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
		/// Gets a recolored material, making it from the game's the first time it's asked for
		/// </summary>
		/// <param name="own">The game's material</param>
		/// <param name="materialName">Its name</param>
		/// <param name="color">The color's name</param>
		/// <param name="recolor">Recolors its texture's pixels in place, given them and its width and height</param>
		/// <returns>The material, or null when the game's texture couldn't be read</returns>
		private static Material MaterialFor(Material own, string materialName, string color, System.Action<Color32[], int, int> recolor)
		{
			string name = materialName + " (" + color + ")";
			if (Made.TryGetValue(name, out Material made) && made != null)
			{
				return(made);
			}
			Texture source = own.GetTexture(MainTexture);
			Texture2D recolored = ((source != null) ? Recolor(source, color, recolor) : null);
			if (recolored == null)
			{
				Plugin.Log.LogWarning("Couldn't read the texture of " + materialName + " to make it " + color + " - it keeps its own color");
				return(null);
			}
			made = new Material(own);
			made.name = name;
			made.SetTexture(MainTexture, recolored);
			Made[name] = made;
			return(made);
		}

		/// <summary>
		/// Copies a texture in another color
		/// </summary>
		/// <param name="source">The texture</param>
		/// <param name="color">The color's name</param>
		/// <param name="recolor">Recolors its pixels in place, given them and its width and height</param>
		/// <returns>The copy, or null when it couldn't be read</returns>
		private static Texture2D Recolor(Texture source, string color, System.Action<Color32[], int, int> recolor)
		{
			Texture2D copy = Copy(source);
			if (copy == null)
			{
				return(null);
			}
			Color32[] pixels = copy.GetPixels32();
			recolor(pixels, copy.width, copy.height);
			copy.SetPixels32(pixels);
			copy.filterMode = source.filterMode;
			copy.wrapMode = source.wrapMode;
			copy.anisoLevel = source.anisoLevel;
			copy.name = source.name + " (" + color + ")";
			copy.Apply(true, true);
			return(copy);
		}

		/// <summary>
		/// Reads the pixels of one of the game's textures
		/// </summary>
		/// <param name="source">The texture, or null</param>
		/// <returns>The pixels, rows from the bottom, or null when it couldn't be read</returns>
		internal static Color32[] Read(Texture source)
		{
			Texture2D copy = ((source != null) ? Copy(source) : null);
			if (copy == null)
			{
				return(null);
			}
			Color32[] pixels = copy.GetPixels32();
			Object.Destroy(copy);
			return(pixels);
		}

		/// <summary>
		/// Copies a texture into one that can be read, by drawing it into a render texture and reading that back
		/// </summary>
		/// <param name="source">The texture</param>
		/// <returns>The copy, or null when it has no size</returns>
		private static Texture2D Copy(Texture source)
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
			return(copy);
		}

		/// <summary>
		/// Recolors the dress, its top and beads, the hair and the armbands in a copy of Hildir's texture's pixels, read at any size -
		/// rows from the bottom, as Unity lays them out
		/// </summary>
		/// <param name="pixels">The pixels, recolored in place</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="dress">The dress</param>
		/// <param name="home">The biome of the Dvergr wearing it</param>
		internal static void RecolorPixels(Color32[] pixels, int width, int height, Dress dress, Heightmap.Biome home)
		{
			Color32[] own = (Color32[])pixels.Clone();
			if (!dress.Hildirs)
			{
				RecolorClothes(pixels, width, height, dress);
			}
			if (home == Heightmap.Biome.AshLands)
			{
				foreach (int[] area in TopAreas)
				{
					ForEachIn(area, width, height, (int index) => pixels[index] = CharcoalTop(pixels[index], own[index]));
				}
			}
			Color? hair = DvergrDyes.HairOf(home);
			if (hair.HasValue)
			{
				ForEachIn(HairArea, width, height, (int index) =>
				{
					if (IsGray(pixels[index]))
					{
						pixels[index] = DvergrDyes.Hair(pixels[index], hair.Value);
					}
				});
			}
			if (home == Heightmap.Biome.DeepNorth)
			{
				ForEachIn(ArmbandArea, width, height, (int index) =>
				{
					if (IsGray(pixels[index]))
					{
						pixels[index] = DvergrDyes.Shaded(DvergrDyes.Gold, Mathf.Min(DvergrDyes.Value(pixels[index]) / ArmbandValue, 1.1f), pixels[index].a);
					}
				});
			}
		}

		/// <summary>
		/// Turns a pixel of the dress charcoal by how white it is in Hildir's own, so the top fades into the skirt as hers
		/// does
		/// </summary>
		/// <param name="dyed">The pixel in the dress's color</param>
		/// <param name="own">The pixel in Hildir's texture</param>
		/// <returns>The new pixel</returns>
		internal static Color32 CharcoalTop(Color32 dyed, Color32 own)
		{
			ToHsv(own, out float _, out float saturation, out float value);
			bool skirt = (own.r >= own.g && own.r >= own.b);
			if (value < LeastTopValue || (saturation > MostGraySaturation && !skirt))
			{
				return(dyed);
			}
			float least = Mathf.Min(own.r, Mathf.Min(own.g, own.b)) / 255f;
			float white = Mathf.Clamp01((least - SkirtLeast) / (TopLeast - SkirtLeast));
			Color32 charcoal = DvergrDyes.Shaded(Charcoal, value / TopValue, dyed.a);
			return(Color32.Lerp(dyed, charcoal, white));
		}

		/// <summary>
		/// Checks whether a pixel of the hair's or armbands' area is part of them, not skin or cloth beside them
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		private static bool IsGray(Color32 pixel)
		{
			ToHsv(pixel, out float _, out float saturation, out float _);
			return(saturation < MostGraySaturation);
		}

		/// <summary>
		/// Recolors the dress and beads in a copy of Hildir's texture's pixels
		/// </summary>
		/// <param name="pixels">The pixels, recolored in place</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="dress">The dress</param>
		private static void RecolorClothes(Color32[] pixels, int width, int height, Dress dress)
		{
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
		/// Picks a dress for a Dvergr by the biome she comes from, each of the biome's as likely
		/// </summary>
		/// <param name="origin">The index of the biome (see VikingGear.Biomes)</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The dress, by its place in Dresses</returns>
		internal static int Pick(int origin, float roll)
		{
			return(PickFor(System.Array.ConvertAll(Dresses, (Dress dress) => dress.Biomes), origin, roll));
		}

		/// <summary>
		/// Picks one of several colors for a Dvergr by the biome it comes from, each of the biome's as likely
		/// </summary>
		/// <param name="biomes">The biomes of each color, with every biome easier than the Mistlands counting as the
		/// Meadows</param>
		/// <param name="origin">The index of the biome the Dvergr comes from (see VikingGear.Biomes)</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The color, by its place in the biomes</returns>
		internal static int PickFor(Heightmap.Biome[] biomes, int origin, float roll)
		{
			Heightmap.Biome from = Heightmap.Biome.Meadows;
			if (origin >= VikingGear.IndexOf(Heightmap.Biome.Mistlands))
			{
				from = VikingGear.Biomes[Mathf.Min(origin, VikingGear.Biomes.Length - 1)].Biome;
			}
			List<int> choices = new List<int>();
			for (int i = 0; i < biomes.Length; i++)
			{
				if ((biomes[i] & from) != 0)
				{
					choices.Add(i);
				}
			}
			return(choices[Mathf.Clamp((int)(roll * choices.Count), 0, choices.Count - 1)]);
		}
	}
}
