using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests where a city pin's name goes under its icon, and how the clear space under the icon's picture is measured
	/// </summary>
	public class CityMapIconTests
	{
		/// <summary>
		/// Makes an image's pixels, clear but for the rows given, which are solid
		/// </summary>
		/// <param name="width">Its width, in pixels</param>
		/// <param name="height">Its height, in pixels</param>
		/// <param name="from">The lowest solid row, counted from the bottom</param>
		/// <param name="to">The highest solid row</param>
		/// <returns>The pixels, row by row from the bottom</returns>
		private static Color32[] Image(int width, int height, int from, int to)
		{
			Color32[] pixels = new Color32[width * height];
			for (int row = from; row <= to; row++)
			{
				for (int x = 0; x < width; x++)
				{
					pixels[row * width + x] = new Color32(255, 255, 255, 255);
				}
			}
			return(pixels);
		}

		/// <summary>
		/// Checks that the clear space under a picture is the rows below its lowest solid one, as a part of the height
		/// </summary>
		[Fact]
		public void MeasuresTheClearSpaceUnderThePicture()
		{
			Assert.Equal(17f / 119f, CityMapIcon.ClearBelow(Image(4, 119, 17, 102), 4, 119), 5);
			Assert.Equal(0f, CityMapIcon.ClearBelow(Image(4, 10, 0, 9), 4, 10));
		}

		/// <summary>
		/// Checks that pixels faint enough to be the edge's fading don't count as the picture, and an image with nothing
		/// in it counts as having no clear space
		/// </summary>
		[Fact]
		public void IgnoresFaintPixels()
		{
			Color32[] pixels = Image(4, 10, 5, 9);
			pixels[1 * 4 + 2] = new Color32(255, 255, 255, CityMapIcon.SolidAlpha);
			Assert.Equal(0.5f, CityMapIcon.ClearBelow(pixels, 4, 10), 5);
			Assert.Equal(0f, CityMapIcon.ClearBelow(new Color32[40], 4, 10));
		}

		/// <summary>
		/// Checks that a picture with as little clear space under it as the house, at double size, drops its name by
		/// the half a pin the icon grows, and one with more clear space drops it less
		/// </summary>
		[Fact]
		public void DropsTheNameToMatchTheHouse()
		{
			Assert.Equal(24f, CityMapIcon.NameDrop(48f, CityMapIcon.HouseClearBelow / 2f), 3);
			Assert.Equal(24f - (17f / 119f * 96f - 2.4f), CityMapIcon.NameDrop(48f, 17f / 119f), 3);
			Assert.True(CityMapIcon.NameDrop(48f, 0.2f) < CityMapIcon.NameDrop(48f, 0.1f));
		}
	}
}
