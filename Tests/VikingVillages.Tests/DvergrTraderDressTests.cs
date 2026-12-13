using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the dresses of Dvergr traders wearing Hildir's model - which is picked, and how the dress and beads of her
	/// texture are recolored
	/// </summary>
	public class DvergrTraderDressTests
	{
		/// <summary>
		/// Hildir's dress red, green bead and maroon bead, as her texture averages them
		/// </summary>
		private static readonly Color32 DressRed = new Color32(132, 45, 28, 255);
		private static readonly Color32 BeadGreen = new Color32(42, 84, 58, 255);
		private static readonly Color32 BeadMaroon = new Color32(85, 10, 31, 255);

		/// <summary>
		/// Gets a dress by its name
		/// </summary>
		/// <param name="name">The name</param>
		/// <returns>The dress</returns>
		private static DvergrTraderDress.Dress Named(string name)
		{
			return(System.Array.Find(DvergrTraderDress.Dresses, (DvergrTraderDress.Dress dress) => dress.Name == name));
		}

		/// <summary>
		/// Checks that Hildir's own dress comes first and is the only one that keeps her texture, and the names are
		/// each used once
		/// </summary>
		[Fact]
		public void HildirsDressComesFirst()
		{
			Assert.True(DvergrTraderDress.Dresses[0].Hildirs);
			HashSet<string> names = new HashSet<string>();
			for (int i = 0; i < DvergrTraderDress.Dresses.Length; i++)
			{
				Assert.Equal(i == 0, DvergrTraderDress.Dresses[i].Hildirs);
				Assert.True(DvergrTraderDress.Dresses[i].Weight > 0f);
				Assert.True(names.Add(DvergrTraderDress.Dresses[i].Name));
			}
		}

		/// <summary>
		/// Checks that rolls pick each dress by its weight, Hildir's red for the first half and the rest after, and the
		/// ends of the roll pick the first and last
		/// </summary>
		[Fact]
		public void PickFollowsTheWeights()
		{
			Assert.Equal(0, DvergrTraderDress.Pick(0f));
			Assert.Equal(0, DvergrTraderDress.Pick(0.49f));
			Assert.Equal(1, DvergrTraderDress.Pick(0.51f));
			Assert.Equal(DvergrTraderDress.Dresses.Length - 1, DvergrTraderDress.Pick(1f));
			Assert.Equal(DvergrTraderDress.Dresses.Length - 1, DvergrTraderDress.Pick(0.999f));
		}

		/// <summary>
		/// Checks that a trader's roll stays the same for its id, falls from 0 up to 1, and spreads ids that follow one
		/// another across every dress about as often as their weights say
		/// </summary>
		[Fact]
		public void RollsSpreadAcrossTheDresses()
		{
			Assert.Equal(DvergrTraderDress.Roll(123456789L, 42u), DvergrTraderDress.Roll(123456789L, 42u));
			int[] counts = new int[DvergrTraderDress.Dresses.Length];
			int total = 20000;
			for (uint id = 1; id <= total; id++)
			{
				float roll = DvergrTraderDress.Roll(987654321L, id);
				Assert.InRange(roll, 0f, 0.99999999f);
				counts[DvergrTraderDress.Pick(roll)]++;
			}
			Assert.InRange(counts[0] / (float)total, 0.47f, 0.53f);
			for (int i = 1; i < counts.Length; i++)
			{
				Assert.InRange(counts[i] / (float)total, 0.08f, 0.12f);
			}
		}

		/// <summary>
		/// Checks that turning a color into hue, saturation and brightness and back gives the same color
		/// </summary>
		[Fact]
		public void HsvRoundTrips()
		{
			foreach (Color32 color in new[] { DressRed, BeadGreen, BeadMaroon, new Color32(255, 255, 255, 255), new Color32(0, 0, 0, 255), new Color32(10, 200, 240, 128) })
			{
				DvergrTraderDress.ToHsv(color, out float hue, out float saturation, out float value);
				Color32 back = DvergrTraderDress.FromHsv(hue, saturation, value, color.a);
				Assert.InRange(back.r, color.r - 1, color.r + 1);
				Assert.InRange(back.g, color.g - 1, color.g + 1);
				Assert.InRange(back.b, color.b - 1, color.b + 1);
				Assert.Equal(color.a, back.a);
			}
		}

		/// <summary>
		/// Checks that the dress's red takes a dress's hue, while the white of the bodice stays white
		/// </summary>
		[Fact]
		public void RecolorMovesTheRedAndKeepsTheWhite()
		{
			DvergrTraderDress.Dress blue = Named("blue");
			Color32 recolored = DvergrTraderDress.RecolorDress(DressRed, blue);
			DvergrTraderDress.ToHsv(recolored, out float hue, out float _, out float _);
			Assert.InRange(hue * 360f, blue.Hue - 10f, blue.Hue + 10f);
			Assert.True(recolored.b > recolored.r);
			Color32 white = new Color32(235, 230, 228, 255);
			Color32 still = DvergrTraderDress.RecolorDress(white, blue);
			Assert.InRange(still.r, 220, 245);
			Assert.InRange(still.g, 220, 245);
			Assert.InRange(still.b, 220, 245);
		}

		/// <summary>
		/// Checks that the charcoal dress comes out darker and grayer than Hildir's red
		/// </summary>
		[Fact]
		public void CharcoalIsDarkAndGray()
		{
			Color32 charcoal = DvergrTraderDress.RecolorDress(DressRed, Named("charcoal"));
			DvergrTraderDress.ToHsv(DressRed, out float _, out float redSaturation, out float redValue);
			DvergrTraderDress.ToHsv(charcoal, out float _, out float saturation, out float value);
			Assert.True(saturation < redSaturation * 0.5f);
			Assert.True(value < redValue * 0.6f);
		}

		/// <summary>
		/// Checks that the skirt's edge takes in the skirt's reds, from bright to the dark red at its rim, and leaves out
		/// the teal, brown and black of the squares beside it - pixels as Hildir's texture has them there
		/// </summary>
		[Fact]
		public void SkirtEdgeTakesOnlyTheRed()
		{
			Assert.True(DvergrTraderDress.IsSkirtRed(new Color32(0x7b, 0x1c, 0x08, 255)));
			Assert.True(DvergrTraderDress.IsSkirtRed(new Color32(0x8c, 0x24, 0x10, 255)));
			Assert.True(DvergrTraderDress.IsSkirtRed(new Color32(0x23, 0x0d, 0x05, 255)));
			Assert.False(DvergrTraderDress.IsSkirtRed(new Color32(0x31, 0x69, 0x6b, 255)));
			Assert.False(DvergrTraderDress.IsSkirtRed(new Color32(0x42, 0x38, 0x21, 255)));
			Assert.False(DvergrTraderDress.IsSkirtRed(new Color32(0x5a, 0x4d, 0x31, 255)));
			Assert.False(DvergrTraderDress.IsSkirtRed(new Color32(0x08, 0x08, 0x00, 255)));
			Assert.False(DvergrTraderDress.IsSkirtRed(new Color32(0x00, 0x04, 0x08, 255)));
		}

		/// <summary>
		/// Checks that a bead takes its new color, brighter or darker as it was against its square's average
		/// </summary>
		[Fact]
		public void BeadsTakeTheirColorWithTheirShading()
		{
			Color32 gold = new Color32(200, 140, 40, 255);
			float average = DvergrTraderDress.Luminance(BeadGreen);
			Assert.Equal(gold, DvergrTraderDress.RecolorBead(BeadGreen, gold, average));
			Color32 darker = DvergrTraderDress.RecolorBead(new Color32(21, 42, 29, 255), gold, average);
			Assert.InRange(darker.r, 98, 102);
			Assert.InRange(darker.g, 68, 72);
			Assert.True(DvergrTraderDress.IsBead(BeadGreen));
			Assert.True(DvergrTraderDress.IsBead(BeadMaroon));
			Assert.False(DvergrTraderDress.IsBead(new Color32(240, 238, 235, 255)));
		}

		/// <summary>
		/// Checks that an area given in pixels of the full-size texture is found at the size it's read at - the rows
		/// counted from the bottom, as Unity lays them out - and that a texture read at half size gets half the area
		/// </summary>
		[Fact]
		public void AreasScaleAndCountRowsFromTheBottom()
		{
			List<int> full = new List<int>();
			DvergrTraderDress.ForEachIn(new[] { 0, 0, 2, 1 }, 128, 128, (int index) => full.Add(index));
			Assert.Equal(new List<int> { 127 * 128, 127 * 128 + 1 }, full);
			List<int> half = new List<int>();
			DvergrTraderDress.ForEachIn(DvergrTraderDress.DressArea, 64, 64, (int index) => half.Add(index));
			List<int> whole = new List<int>();
			DvergrTraderDress.ForEachIn(DvergrTraderDress.DressArea, 128, 128, (int index) => whole.Add(index));
			Assert.Equal(whole.Count / 4, half.Count);
		}

		/// <summary>
		/// Checks that recoloring a whole texture leaves Hildir's own dress as it is, and for another changes the
		/// dress and beads but nothing outside them
		/// </summary>
		[Fact]
		public void RecolorTouchesOnlyTheDressAndBeads()
		{
			int size = DvergrTraderDress.TextureSize;
			Color32[] original = new Color32[size * size];
			for (int i = 0; i < original.Length; i++)
			{
				original[i] = DressRed;
			}
			DvergrTraderDress.ForEachIn(DvergrTraderDress.FirstBeadArea, size, size, (int index) => original[index] = BeadGreen);
			DvergrTraderDress.ForEachIn(DvergrTraderDress.SecondBeadArea, size, size, (int index) => original[index] = BeadMaroon);
			Color32[] hildirs = (Color32[])original.Clone();
			DvergrTraderDress.RecolorPixels(hildirs, size, size, DvergrTraderDress.Dresses[0]);
			Assert.Equal(original, hildirs);
			Color32[] purple = (Color32[])original.Clone();
			DvergrTraderDress.RecolorPixels(purple, size, size, Named("purple"));
			HashSet<int> inside = new HashSet<int>();
			DvergrTraderDress.ForEachIn(DvergrTraderDress.DressArea, size, size, (int index) => inside.Add(index));
			DvergrTraderDress.ForEachIn(DvergrTraderDress.SkirtEdgeArea, size, size, (int index) => inside.Add(index));
			DvergrTraderDress.ForEachIn(DvergrTraderDress.FirstBeadArea, size, size, (int index) => inside.Add(index));
			DvergrTraderDress.ForEachIn(DvergrTraderDress.SecondBeadArea, size, size, (int index) => inside.Add(index));
			for (int i = 0; i < original.Length; i++)
			{
				if (inside.Contains(i))
				{
					Assert.NotEqual(original[i], purple[i]);
				}
				else
				{
					Assert.Equal(original[i], purple[i]);
				}
			}
		}
	}
}
