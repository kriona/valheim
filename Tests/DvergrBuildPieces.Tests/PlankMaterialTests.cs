using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests of how the floor's texture is cut down to its planks and stretched for the pieces
	/// </summary>
	public class PlankMaterialTests
	{
		/// <summary>
		/// Builds a texture whose given columns are solid and the rest see-through, each pixel's red its column
		/// </summary>
		/// <param name="width">The texture's width</param>
		/// <param name="height">The texture's height</param>
		/// <param name="solid">How many columns on the left are solid</param>
		/// <returns>The pixels, a row at a time</returns>
		private static Color32[] Texture(int width, int height, int solid)
		{
			Color32[] pixels = new Color32[width * height];
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					pixels[y * width + x] = new Color32((byte)x, 0, 0, (byte)((x < solid) ? 255 : 0));
				}
			}
			return(pixels);
		}

		/// <summary>
		/// Checks that the solid width stops at the first column with a see-through pixel anywhere down it
		/// </summary>
		[Fact]
		public void FindsTheSolidColumns()
		{
			Assert.Equal(82, PlankMaterial.SolidWidth(Texture(128, 4, 82), 128, 4));
			Assert.Equal(128, PlankMaterial.SolidWidth(Texture(128, 4, 128), 128, 4));
			Assert.Equal(0, PlankMaterial.SolidWidth(Texture(128, 4, 0), 128, 4));
			Color32[] holed = Texture(8, 3, 8);
			holed[2 * 8 + 5].a = 0;
			Assert.Equal(5, PlankMaterial.SolidWidth(holed, 8, 3));
		}

		/// <summary>
		/// Checks that the stretched texture runs from the first solid column to the last, blending between them, with
		/// nothing left see-through
		/// </summary>
		[Fact]
		public void StretchesTheSolidColumnsAcross()
		{
			Color32[] stretched = PlankMaterial.Stretch(Texture(5, 2, 3), 5, 2, 3, true);
			Assert.Equal(new byte[] { 0, 0, 1, 1, 2 }, new[] { stretched[0].r, stretched[1].r, stretched[2].r, stretched[3].r, stretched[4].r });
			foreach (Color32 pixel in stretched)
			{
				Assert.Equal(255, pixel.a);
			}
			Assert.Equal(stretched[4].r, stretched[5 + 4].r);
		}

		/// <summary>
		/// Checks that a normal map's alpha, which holds part of each normal, is stretched with the rest rather than made
		/// solid
		/// </summary>
		[Fact]
		public void KeepsANormalMapsAlpha()
		{
			Color32[] pixels = new Color32[4];
			pixels[0] = new Color32(255, 100, 0, 40);
			pixels[1] = new Color32(255, 200, 0, 80);
			pixels[2] = new Color32(255, 128, 0, 128);
			pixels[3] = new Color32(255, 128, 0, 128);
			Color32[] stretched = PlankMaterial.Stretch(pixels, 4, 1, 2, false);
			Assert.Equal(40, stretched[0].a);
			Assert.Equal(80, stretched[3].a);
			Assert.Equal(200, stretched[3].g);
		}
	}
}
