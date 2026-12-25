using UnityEngine;
using UnityEngine.Rendering;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Makes a gray texture of the marks on the game's Dvergr metal, which the teal metal is shaded by - the blotches of
	/// its patina, and the hammered grain of its bumps
	/// </summary>
	internal static class MetalMarks
	{
		/// <summary>
		/// The metal's textures with its patina's blotches and its bumps
		/// </summary>
		private const string BlotchTexture = "_MossTex";
		private const string BumpTexture = "_BumpMap";

		/// <summary>
		/// The brightness of the patina texture's dark and bright blotches, out of 255
		/// </summary>
		private const float DarkBlotch = 63f;
		private const float BrightBlotch = 243f;

		/// <summary>
		/// How much a dark blotch darkens the metal, how much its grain does either way, and the darkest any of it gets,
		/// as shares of its brightness
		/// </summary>
		private const float BlotchDepth = 0.2f;
		private const float GrainDepth = 0.35f;
		internal const float Darkest = 0.7f;

		/// <summary>
		/// Makes the texture
		/// </summary>
		/// <param name="metal">The game's metal</param>
		/// <param name="name">The texture's name</param>
		/// <param name="least">The brightness the darkest marks get, out of 255</param>
		/// <param name="most">The brightness the metal has without marks, out of 255</param>
		/// <param name="average">Set to its average brightness, from 0 to 1</param>
		/// <returns>The texture, plain white without a screen to draw on, like on a dedicated server, or when the metal has
		/// no such textures</returns>
		public static Texture2D Make(Material metal, string name, byte least, byte most, out float average)
		{
			average = 1f;
			Texture blotches = (metal.HasProperty(BlotchTexture) ? metal.GetTexture(BlotchTexture) : null);
			Texture bumps = (metal.HasProperty(BumpTexture) ? metal.GetTexture(BumpTexture) : null);
			if (blotches == null || bumps == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
			{
				return(Texture2D.whiteTexture);
			}
			Color32[] blotchPixels = PlankMaterial.ReadPixels(blotches, blotches.width, blotches.height, false);
			Color32[] bumpPixels = PlankMaterial.ReadPixels(bumps, bumps.width, bumps.height, true);
			float[] shades = Shades(blotchPixels, blotches.width, bumpPixels, bumps.width);
			Color32[] pixels = new Color32[shades.Length];
			float total = 0f;
			for (int i = 0; i < pixels.Length; i++)
			{
				byte gray = (byte)Mathf.RoundToInt(Mathf.Lerp(least, most, Mathf.InverseLerp(Darkest, 1f, shades[i])));
				pixels[i] = new Color32(gray, gray, gray, 255);
				total += gray / 255f;
			}
			average = total / pixels.Length;
			Texture2D texture = new Texture2D(blotches.width, blotches.height, TextureFormat.RGBA32, true, false);
			texture.name = name;
			texture.wrapMode = TextureWrapMode.Repeat;
			texture.filterMode = blotches.filterMode;
			texture.anisoLevel = blotches.anisoLevel;
			texture.SetPixels32(pixels);
			texture.Apply(true, true);
			return(texture);
		}

		/// <summary>
		/// Works out how bright each pixel of the metal is - darker in the patina's dark blotches, and lighter or darker
		/// by which way its bumps slope, which repeat across the blotches pixel for pixel
		/// </summary>
		/// <param name="blotches">The patina texture's pixels, a row at a time</param>
		/// <param name="width">Its width</param>
		/// <param name="bumps">The normal map's pixels, a row at a time, its slopes in the green and alpha channels</param>
		/// <param name="bumpWidth">Its width</param>
		/// <returns>The brightness of each of the patina texture's pixels, from Darkest to 1</returns>
		internal static float[] Shades(Color32[] blotches, int width, Color32[] bumps, int bumpWidth)
		{
			float level = 0f;
			foreach (Color32 bump in bumps)
			{
				level += bump.g + bump.a;
			}
			level /= bumps.Length;
			int bumpHeight = bumps.Length / bumpWidth;
			float[] shades = new float[blotches.Length];
			for (int i = 0; i < shades.Length; i++)
			{
				float bright = Mathf.InverseLerp(DarkBlotch, BrightBlotch, (blotches[i].r + blotches[i].g + blotches[i].b) / 3f);
				Color32 bump = bumps[(i / width) % bumpHeight * bumpWidth + (i % width) % bumpWidth];
				float grain = (bump.g + bump.a - level) / 510f;
				shades[i] = Mathf.Clamp(1f - BlotchDepth * (1f - bright) + GrainDepth * grain, Darkest, 1f);
			}
			return(shades);
		}
	}
}
