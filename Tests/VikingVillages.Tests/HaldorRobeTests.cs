using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the robes of Dvergr in Haldor's model - which is picked, and how the plaid of his texture is recolored
	/// </summary>
	public class HaldorRobeTests
	{
		/// <summary>
		/// Haldor's plaid brown, a gray of the plaid as dark as his beard's, and the pale strip of his eyes
		/// </summary>
		private static readonly Color32 Brown = new Color32(80, 62, 48, 255);
		private static readonly Color32 Gray = new Color32(90, 90, 90, 255);
		private static readonly Color32 Pale = new Color32(200, 190, 180, 255);

		/// <summary>
		/// Gets a robe by its name
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>The robe</returns>
		private static HaldorRobe.Robe Named(string name)
		{
			return(System.Array.Find(HaldorRobe.Robes, (HaldorRobe.Robe robe) => robe.Name == name));
		}

		[Fact]
		public void HaldorsRobeComesFirst()
		{
			HashSet<string> names = new HashSet<string>();
			for (int i = 0; i < HaldorRobe.Robes.Length; i++)
			{
				Assert.Equal(i == 0, HaldorRobe.Robes[i].Haldors);
				Assert.True(names.Add(HaldorRobe.Robes[i].Name));
			}
		}

		[Fact]
		public void HalfWearHaldorsPlaid()
		{
			Assert.Equal(0, HaldorRobe.Pick(0f));
			Assert.Equal(0, HaldorRobe.Pick(0.49f));
			Assert.Equal(1, HaldorRobe.Pick(0.51f));
			Assert.Equal(HaldorRobe.Robes.Length - 1, HaldorRobe.Pick(1f));
		}

		[Fact]
		public void DyesThePlaidButNotHisEyesOrBeard()
		{
			Color32 blue = HaldorRobe.Recolor(Brown, Named("blue"), true);
			Assert.True(blue.b > blue.r);
			Color32 red = HaldorRobe.Recolor(Brown, Named("red"), false);
			Assert.True(red.r > red.b && red.r > red.g);
			Assert.Equal(Pale, HaldorRobe.Recolor(Pale, Named("blue"), false));
			Assert.Equal(Gray, HaldorRobe.Recolor(Gray, Named("blue"), true));
			Assert.NotEqual(Gray, HaldorRobe.Recolor(Gray, Named("blue"), false));
		}

		[Fact]
		public void DyesOnlyThePlaidsPartOfTheTexture()
		{
			Color32[] pixels = new Color32[128 * 128];
			for (int i = 0; i < pixels.Length; i++)
			{
				pixels[i] = Brown;
			}
			HaldorRobe.RecolorPixels(pixels, 128, 128, Named("green"));
			// Rows are counted from the bottom, so the robe at the texture's bottom left comes first and his skin at its top last
			Assert.NotEqual(Brown, pixels[0]);
			Assert.Equal(Brown, pixels[127 * 128]);
			Color32 once = HaldorRobe.Recolor(Brown, Named("green"), false);
			foreach (Color32 pixel in pixels)
			{
				Assert.True(pixel.Equals(Brown) || pixel.Equals(once));
			}
		}
	}
}
