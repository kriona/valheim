using System.Linq;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the colors of the Deep North's Dvergr and the Ashlands' mages - which is picked, and how a suit's cloth, trim
	/// and frayed ends are recolored
	/// </summary>
	public class DvergrDyesTests
	{
		private const int Size = DvergrDyes.Size;

		/// <summary>
		/// The fire mage's red cloth and gold trim, the ice mage's blue cloth and tan trim, and a frayed hole
		/// </summary>
		private static readonly Color32 Red = new Color32(120, 20, 15, 255);
		private static readonly Color32 Gold = new Color32(180, 130, 60, 255);
		private static readonly Color32 Blue = new Color32(40, 60, 110, 255);
		private static readonly Color32 Tan = new Color32(170, 150, 110, 255);
		private static readonly Color32 Hole = new Color32(0, 0, 0, 0);

		/// <summary>
		/// Makes a texture of one color
		/// </summary>
		/// <param name="color">The color</param>
		/// <returns>Its pixels</returns>
		private static Color32[] Plain(Color32 color)
		{
			return(Enumerable.Repeat(color, Size * Size).ToArray());
		}

		/// <summary>
		/// Gets a pixel's hue in degrees
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>The hue</returns>
		private static float Hue(Color32 pixel)
		{
			DvergrTraderDress.ToHsv(pixel, out float hue, out float _, out float _);
			return(hue * 360f);
		}

		/// <summary>
		/// Gets the index of a pixel
		/// </summary>
		/// <param name="x">Its column</param>
		/// <param name="y">Its row, from the top</param>
		/// <returns>The index</returns>
		private static int At(int x, int y)
		{
			return(y * Size + x);
		}

		[Theory]
		[InlineData(0f, 0)]
		[InlineData(0.34f, 1)]
		[InlineData(0.67f, 2)]
		[InlineData(1f, 2)]
		public void PicksEachColorAsOften(float roll, int color)
		{
			Assert.Equal(color, DvergrDyes.Pick(roll));
		}

		[Theory]
		[InlineData(Heightmap.Biome.Mistlands, "blue", "purple")]
		[InlineData(Heightmap.Biome.AshLands, "red", "orange")]
		public void RoguesWearTheGamesSuitOrHaldorsColorsAsOften(Heightmap.Biome biome, string first, string second)
		{
			Assert.Equal(new[] { first, second }, HaldorRobe.RoguesOf(biome).Select((HaldorRobe.Robe robe) => robe.Name));
			Assert.Equal(0, DvergrDyes.PickMuted(biome, 0f));
			Assert.Equal(0, DvergrDyes.PickMuted(biome, 0.33f));
			Assert.Equal(1, DvergrDyes.PickMuted(biome, 0.34f));
			Assert.Equal(2, DvergrDyes.PickMuted(biome, 0.67f));
			Assert.Equal(2, DvergrDyes.PickMuted(biome, 1f));
		}

		[Theory]
		[InlineData(Heightmap.Biome.Mistlands)]
		[InlineData(Heightmap.Biome.AshLands)]
		public void AMutedSuitKeepsItsLeatherAndFrayedEnds(Heightmap.Biome biome)
		{
			Color32 leather = new Color32(70, 50, 35, 255);
			Color32 pale = new Color32(250, 240, 230, 255);
			Color32[] own = Plain(new Color32(40, 38, 36, 255));
			Color32[] fire = Plain(Red);
			int belt = At(60, 50);
			own[belt] = leather;
			fire[belt] = leather;
			own[At(125, 10)] = Hole;
			own[At(120, 10)] = pale;
			foreach (HaldorRobe.Robe robe in HaldorRobe.RoguesOf(biome))
			{
				Color32[] suit = DvergrDyes.Muted(own, fire, robe);
				DvergrTraderDress.ToHsv(suit[At(20, 80)], out float hue, out float saturation, out float value);
				Assert.InRange(hue * 360f, robe.Hue - 8f, robe.Hue + 8f);
				Assert.InRange(saturation, robe.Saturation * 0.7f, robe.Saturation + 0.02f);
				// As bright as Haldor's plaid in the same color
				Assert.InRange(value, HaldorRobe.PlaidValue * robe.Value * 0.9f, HaldorRobe.PlaidValue * robe.Value * 1.1f);
				Assert.Equal(leather, suit[belt]);
				Assert.Equal(0, suit[At(125, 10)].a);
				Assert.InRange(DvergrDyes.Value(suit[At(120, 10)]), HaldorRobe.PaleValue, 0.9f);
			}
		}

		[Theory]
		[InlineData(PCDvergrMage.None)]
		[InlineData(PCDvergrMage.Fire)]
		[InlineData(PCDvergrMage.Ice)]
		[InlineData(PCDvergrMage.Support)]
		public void DyesTheClothAndLeavesTheLeather(int kind)
		{
			bool robe = (kind == PCDvergrMage.Ice || kind == PCDvergrMage.Support);
			// Leather is brown wherever the suit's cloth isn't
			Color32 leather = new Color32(70, 50, 35, 255);
			Color32[] fire = Plain(Red);
			Color32[] own = Plain(robe ? Blue : Red);
			int belt = (robe ? At(10, 40) : At(60, 50));
			own[belt] = leather;
			fire[belt] = leather;
			foreach (DvergrDyes.Dye dye in DvergrDyes.Dyes)
			{
				Color32[] suit = DvergrDyes.DeepNorth(kind, own, fire, Plain(Blue), dye);
				// Dyed cloth keeps a little of its own color, which shifts the hue
				Assert.InRange(Hue(suit[At(20, 80)]), dye.Hue - 8f, dye.Hue + 8f);
				Assert.Equal(leather, suit[belt]);
			}
		}

		[Fact]
		public void RoguesHaveWhiteTrimAndMagesGold()
		{
			Color32[] fire = Plain(Red);
			fire[At(20, 80)] = Gold;
			Color32[] ice = Plain(Blue);
			ice[At(20, 80)] = Tan;
			Color32 rogues = DvergrDyes.DeepNorth(PCDvergrMage.None, Plain(Red), fire, ice, DvergrDyes.Dyes[0])[At(20, 80)];
			Assert.Equal(DvergrDyes.Shaded(DvergrDyes.White, 1f), rogues);
			Assert.Equal(Gold, DvergrDyes.DeepNorth(PCDvergrMage.Fire, fire, fire, ice, DvergrDyes.Dyes[0])[At(20, 80)]);
			foreach (int kind in new[] { PCDvergrMage.Ice, PCDvergrMage.Support })
			{
				Assert.InRange(Hue(DvergrDyes.DeepNorth(kind, Plain(Blue), fire, ice, DvergrDyes.Dyes[0])[At(20, 80)]), 30f, 40f);
			}
		}

		[Fact]
		public void ARoguesHoodIsWhiteOnlyAroundTheFace()
		{
			int line = At(28, 15);
			int trim = At(28, 26);
			Color32[] fire = Plain(Red);
			fire[line] = Gold;
			fire[trim] = Gold;
			DvergrDyes.Dye dye = DvergrDyes.Dyes[0];
			Color32[] rogues = DvergrDyes.DeepNorth(PCDvergrMage.None, Plain(Red), fire, Plain(Blue), dye);
			Assert.InRange(Hue(rogues[line]), dye.Hue - 8f, dye.Hue + 8f);
			Assert.Equal(DvergrDyes.Shaded(DvergrDyes.White, 1f), rogues[trim]);
			Assert.Equal(Gold, DvergrDyes.DeepNorth(PCDvergrMage.Fire, fire, fire, Plain(Blue), dye)[line]);
		}

		[Theory]
		[InlineData(PCDvergrMage.None)]
		[InlineData(PCDvergrMage.Support)]
		public void LeavesNoFrayedEnds(int kind)
		{
			Color32[] own = Plain((kind == PCDvergrMage.None) ? Red : Blue);
			for (int x = 0; x < Size; x += 3)
			{
				own[At(x, 0)] = Hole;
				own[At(x, Size - 1)] = Hole;
			}
			Color32[] suit = DvergrDyes.DeepNorth(kind, own, Plain(Red), Plain(Blue), DvergrDyes.Dyes[2]);
			Assert.All(suit, (Color32 pixel) => Assert.Equal(255, pixel.a));
			Assert.InRange(Hue(suit[At(3, 0)]), 123f, 139f);
		}

		[Fact]
		public void FillsAHoleWithTheNearestCloth()
		{
			Color32[] own = Plain(Hole);
			own[At(10, 10)] = Red;
			own[At(40, 10)] = Blue;
			Color32[] filled = DvergrDyes.Filled(own);
			Assert.Equal(Red, filled[At(12, 14)]);
			Assert.Equal(Blue, filled[At(38, 14)]);
			Assert.Equal(Red, filled[At(0, Size - 1)]);
		}

		[Theory]
		[InlineData(0f, 14f)]
		[InlineData(25f, 19f)]
		[InlineData(34f, 23f)]
		[InlineData(50f, 29f)]
		[InlineData(200f, 29f)]
		public void TurnsYellowOrange(float yellow, float orange)
		{
			Assert.Equal(orange, DvergrDyes.OrangeHue(yellow), 3);
		}

		[Fact]
		public void TheAshlandsMagesWearYellowAndOrange()
		{
			Color32 yellow = new Color32(130, 100, 40, 255);
			Color32[] yellowed = DvergrDyes.Yellow(Plain(yellow), Plain(Blue));
			Assert.Equal(yellow, yellowed[At(0, 0)]);
			Assert.InRange(Hue(yellowed[At(60, 82)]), 37f, 40f);
			Assert.InRange(Hue(DvergrDyes.Orange(Plain(yellow), Plain(Blue))[At(60, 82)]), 18f, 28f);
		}

		[Theory]
		[InlineData(Heightmap.Biome.AshLands, 11f, 18f)]
		[InlineData(Heightmap.Biome.DeepNorth, 20f, 28f)]
		public void OnlyGrayHairIsDyed(Heightmap.Biome biome, float least, float most)
		{
			Color32 skin = new Color32(60, 140, 130, 255);
			Color32[] body = Plain(new Color32(150, 150, 150, 255));
			body[At(100, 60)] = skin;
			Color32[] dyed = DvergrDyes.DyedHair(body, DvergrDyes.HairOf(biome).Value);
			Assert.InRange(Hue(dyed[At(100, 50)]), least, most);
			Assert.Equal(skin, dyed[At(100, 60)]);
			Assert.Equal(body[At(20, 60)], dyed[At(20, 60)]);
		}

		[Fact]
		public void TurnsPixelsOverAndBack()
		{
			Color32[] pixels = Plain(Red);
			pixels[At(5, 0)] = Blue;
			Assert.Equal(Blue, DvergrDyes.Flipped(pixels)[At(5, Size - 1)]);
			Assert.Equal(pixels, DvergrDyes.Flipped(DvergrDyes.Flipped(pixels)));
		}
	}
}
