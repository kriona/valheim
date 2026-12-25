using System.Linq;
using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests how the teal metal is shaded by the marks on the game's metal
	/// </summary>
	public class MetalMarksTests
	{
		/// <summary>
		/// A normal map's pixel that's level
		/// </summary>
		private static readonly Color32 Level = new Color32(255, 128, 128, 128);

		/// <summary>
		/// Checks that level metal is darker in the patina's dark blotches than its bright ones, which keep its full
		/// brightness, and never as dark as the darkest it can get
		/// </summary>
		[Fact]
		public void DarkBlotchesAreALittleDarker()
		{
			Color32[] blotches = { new Color32(255, 255, 255, 255), new Color32(150, 150, 150, 255), new Color32(20, 20, 20, 255) };
			float[] shades = MetalMarks.Shades(blotches, 3, new[] { Level }, 1);
			Assert.Equal(1f, shades[0], 4);
			Assert.True(shades[1] < shades[0]);
			Assert.True(shades[2] < shades[1]);
			Assert.True(shades[2] > MetalMarks.Darkest);
		}

		/// <summary>
		/// Checks that the bumps shade the metal by which way they slope, and repeat across it in both directions
		/// </summary>
		[Fact]
		public void BumpsShadeAndRepeat()
		{
			Color32[] blotches = Enumerable.Repeat(new Color32(150, 150, 150, 255), 16).ToArray();
			Color32[] bumps = { new Color32(255, 168, 168, 168), new Color32(255, 88, 88, 88), Level, Level };
			float[] shades = MetalMarks.Shades(blotches, 4, bumps, 2);
			Assert.True(shades[0] > shades[4]);
			Assert.True(shades[1] < shades[4]);
			for (int i = 0; i < shades.Length; i++)
			{
				Assert.Equal(shades[(i / 4) % 2 * 4 + (i % 4) % 2], shades[i], 4);
			}
		}

		/// <summary>
		/// Checks that the steepest bumps in the darkest blotches stop at the darkest the metal can get
		/// </summary>
		[Fact]
		public void NeverDarkerThanTheDarkest()
		{
			Color32[] blotches = Enumerable.Repeat(new Color32(0, 0, 0, 255), 2).ToArray();
			float[] shades = MetalMarks.Shades(blotches, 2, new[] { new Color32(255, 0, 0, 0), new Color32(255, 255, 255, 255) }, 2);
			Assert.Equal(MetalMarks.Darkest, shades[0], 4);
			Assert.InRange(shades[1], MetalMarks.Darkest, 1f);
		}
	}
}
