using System.Collections.Generic;
using System.Linq;
using Kriona.Vikings;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the dresses of NPC Dvergr wearing Hildir's model - which is picked, and how the dress and beads of her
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
				Assert.True(names.Add(DvergrTraderDress.Dresses[i].Name));
			}
		}

		/// <summary>
		/// Checks that rolls spread evenly from 0 to 1 pick each of a biome's dresses as often, and no others
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <param name="names">Its dresses' names, separated by commas</param>
		[Theory]
		[InlineData(Heightmap.Biome.Meadows, "green,charcoal")]
		[InlineData(Heightmap.Biome.BlackForest, "green,charcoal")]
		[InlineData(Heightmap.Biome.Swamp, "green,charcoal")]
		[InlineData(Heightmap.Biome.Mountain, "green,charcoal")]
		[InlineData(Heightmap.Biome.Plains, "green,charcoal")]
		[InlineData(Heightmap.Biome.Mistlands, "blue,purple")]
		[InlineData(Heightmap.Biome.AshLands, "red,yellow,orange")]
		[InlineData(Heightmap.Biome.DeepNorth, "blue,purple,green")]
		public void EachBiomeWearsItsOwnColorsAsOften(Heightmap.Biome biome, string names)
		{
			const int Rolls = 600;
			Dictionary<string, int> counts = new Dictionary<string, int>();
			for (int i = 0; i < Rolls; i++)
			{
				string name = DvergrTraderDress.Dresses[DvergrTraderDress.Pick(VikingGear.IndexOf(biome), (i + 0.5f) / Rolls)].Name;
				counts[name] = counts.GetValueOrDefault(name) + 1;
			}
			string[] expected = names.Split(',');
			Assert.Equal(expected.OrderBy((string name) => name), counts.Keys.OrderBy((string name) => name));
			Assert.All(counts.Values, (int count) => Assert.Equal(Rolls / expected.Length, count));
			Assert.Contains(DvergrTraderDress.Dresses[DvergrTraderDress.Pick(VikingGear.IndexOf(biome), 1f)].Name, expected);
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
		/// Checks that only the Ashlands' dresses have a charcoal top, on Hildir's own red one too, with the skirt and the
		/// armbands as they'd be otherwise
		/// </summary>
		[Fact]
		public void OnlyTheAshlandsTopIsCharcoal()
		{
			int size = DvergrTraderDress.TextureSize;
			Color32 white = new Color32(214, 209, 208, 255);
			Color32 gray = new Color32(90, 90, 90, 255);
			// Red with too little blue in it to count as any part white
			Color32 skirt = new Color32(129, 30, 13, 255);
			Color32[] own = Enumerable.Repeat(skirt, size * size).ToArray();
			// Rows are counted from the bottom
			int collar = (size - 1 - 40) * size + 60;
			int bodice = (size - 1 - 75) * size + 30;
			int armband = (size - 1 - 80) * size + 5;
			int hem = (size - 1 - 120) * size + 30;
			own[collar] = white;
			own[bodice] = white;
			own[armband] = gray;
			foreach (string name in new[] { "red", "yellow", "orange" })
			{
				Color32[] ashlands = (Color32[])own.Clone();
				DvergrTraderDress.RecolorPixels(ashlands, size, size, Named(name), Heightmap.Biome.AshLands);
				Assert.True(DvergrDyes.Value(ashlands[collar]) < 0.25f);
				Assert.True(DvergrDyes.Value(ashlands[bodice]) < 0.25f);
				Assert.Equal(gray, ashlands[armband]);
				Assert.Equal((name == "red") ? skirt : DvergrTraderDress.RecolorDress(skirt, Named(name)), ashlands[hem]);
			}
			Color32[] mistlands = (Color32[])own.Clone();
			DvergrTraderDress.RecolorPixels(mistlands, size, size, Named("blue"), Heightmap.Biome.Mistlands);
			Assert.True(DvergrDyes.Value(mistlands[collar]) > 0.75f);
			Assert.True(DvergrDyes.Value(mistlands[bodice]) > 0.75f);
		}

		/// <summary>
		/// Checks that her hair is red from the Ashlands and brown from the Deep North, her armbands gold only from the Deep
		/// North, and her skin beside them as it was
		/// </summary>
		/// <param name="biome">The biome she's from</param>
		[Theory]
		[InlineData(Heightmap.Biome.Mistlands)]
		[InlineData(Heightmap.Biome.AshLands)]
		[InlineData(Heightmap.Biome.DeepNorth)]
		public void HairAndArmbandsGoByTheBiome(Heightmap.Biome biome)
		{
			int size = DvergrTraderDress.TextureSize;
			Color32 gray = new Color32(90, 90, 90, 255);
			Color32 skin = new Color32(49, 105, 107, 255);
			Color32[] pixels = Enumerable.Repeat(skin, size * size).ToArray();
			// Rows are counted from the bottom
			int hair = (size - 1 - 30) * size + 100;
			int armband = (size - 1 - 80) * size + 5;
			int beside = (size - 1 - 30) * size + 101;
			pixels[hair] = gray;
			pixels[armband] = gray;
			DvergrTraderDress.RecolorPixels(pixels, size, size, DvergrTraderDress.Dresses[0], biome);
			Color? color = DvergrDyes.HairOf(biome);
			Assert.Equal(biome != Heightmap.Biome.Mistlands, color.HasValue);
			Assert.Equal((color.HasValue ? DvergrDyes.Hair(gray, color.Value) : gray), pixels[hair]);
			Assert.Equal(biome != Heightmap.Biome.DeepNorth, pixels[armband].Equals(gray));
			Assert.Equal(skin, pixels[beside]);
			if (biome == Heightmap.Biome.DeepNorth)
			{
				Assert.True(pixels[armband].r > pixels[armband].g && pixels[armband].g > pixels[armband].b);
			}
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
			DvergrTraderDress.RecolorPixels(hildirs, size, size, DvergrTraderDress.Dresses[0], Heightmap.Biome.Mistlands);
			Assert.Equal(original, hildirs);
			Color32[] purple = (Color32[])original.Clone();
			DvergrTraderDress.RecolorPixels(purple, size, size, Named("purple"), Heightmap.Biome.Mistlands);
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
