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

		/// <summary>
		/// Checks that tinting gives the wood the plank's average color with its grain and see-through kept, and leaves
		/// the rest of the texture as it is
		/// </summary>
		[Fact]
		public void TintsOnlyTheWood()
		{
			Color32[] pixels = new Color32[]
			{
				new Color32(90, 60, 30, 255), new Color32(90, 60, 30, 255), new Color32(90, 60, 30, 255), new Color32(90, 60, 30, 255),
				new Color32(100, 80, 40, 255), new Color32(200, 160, 120, 255), new Color32(10, 10, 10, 0), new Color32(90, 60, 30, 255)
			};
			Color32[] plank = new Color32[] { new Color32(60, 60, 40, 255), new Color32(90, 60, 40, 255) };
			PlankMaterial.Tint(pixels, 4, 2, Rect.MinMaxRect(0f, 0.5f, 0.75f, 1f), plank);
			Assert.Equal(new Color32(50, 40, 20, 255), pixels[4]);
			Assert.Equal(new Color32(100, 80, 60, 255), pixels[5]);
			Assert.Equal(0, pixels[6].a);
			foreach (int metal in new[] { 0, 1, 2, 3, 7 })
			{
				Assert.Equal(new Color32(90, 60, 30, 255), pixels[metal]);
			}
		}

		/// <summary>
		/// Checks that tinting leaves the part that isn't wood as it is and out of the average
		/// </summary>
		[Fact]
		public void TintLeavesOtherPartsOut()
		{
			Color32[] pixels = { new Color32(100, 100, 100, 255), new Color32(200, 200, 200, 255), new Color32(250, 0, 0, 255), new Color32(250, 0, 0, 255) };
			PlankMaterial.TintTo(pixels, 4, 1, new Rect(0f, 0f, 1f, 1f), new[] { Rect.MinMaxRect(0.5f, 0f, 0.75f, 1f), Rect.MinMaxRect(0.75f, 0f, 1f, 1f) }, new Color(75f / 255f, 75f / 255f, 75f / 255f));
			Assert.Equal(new Color32(50, 50, 50, 255), pixels[0]);
			Assert.Equal(new Color32(100, 100, 100, 255), pixels[1]);
			Assert.Equal(new Color32(250, 0, 0, 255), pixels[2]);
			Assert.Equal(new Color32(250, 0, 0, 255), pixels[3]);
		}

		/// <summary>
		/// Checks that the wood the ends of the crate's braces are drawn from, on both sides of its cargo's patch, is
		/// painted and the cargo isn't - each pixel counted from the texture's top left
		/// </summary>
		/// <param name="x">The pixel's column</param>
		/// <param name="y">The pixel's row</param>
		/// <param name="cargo">Whether it's cargo</param>
		[Theory]
		[InlineData(29, 28, false)]
		[InlineData(32, 26, false)]
		[InlineData(53, 25, false)]
		[InlineData(59, 34, false)]
		[InlineData(27, 50, false)]
		[InlineData(40, 24, false)]
		[InlineData(40, 26, true)]
		[InlineData(30, 45, true)]
		[InlineData(60, 40, true)]
		public void PaintsTheCratesWoodAroundItsCargo(int x, int y, bool cargo)
		{
			Vector2 middle = new Vector2((x + 0.5f) / 64f, (63.5f - y) / 64f);
			Assert.Equal(cargo, System.Array.Exists(PropWoods.CrateCargo, (Rect part) => part.Contains(middle)));
		}

		/// <summary>
		/// Checks that wood whose alpha never reaches solid, as the crate's doesn't, is averaged from all its pixels and
		/// keeps its alpha
		/// </summary>
		[Fact]
		public void TintAveragesWoodWithoutSolidPixels()
		{
			Color32[] pixels = { new Color32(100, 100, 100, 0), new Color32(200, 200, 200, 74) };
			PlankMaterial.TintTo(pixels, 2, 1, new Rect(0f, 0f, 1f, 1f), new Rect[0], new Color(75f / 255f, 75f / 255f, 75f / 255f));
			Assert.Equal(new Color32(50, 50, 50, 0), pixels[0]);
			Assert.Equal(new Color32(100, 100, 100, 74), pixels[1]);
		}

		/// <summary>
		/// Checks that weathered wood is grayer and a little brighter, with its grain and see-through kept and nothing
		/// brightened past white
		/// </summary>
		[Fact]
		public void WeatheringGraysTheWood()
		{
			Color32[] pixels = { new Color32(80, 70, 40, 255), new Color32(40, 30, 20, 90), new Color32(250, 250, 250, 255) };
			PlankMaterial.Gray(pixels);
			Assert.Equal(new Color32(88, 83, 68, 255), pixels[0]);
			Assert.Equal(new Color32(44, 39, 34, 90), pixels[1]);
			Assert.Equal(new Color32(255, 255, 255, 255), pixels[2]);
		}

		/// <summary>
		/// Checks which pieces turn gray as they wear - those in the dark wood, but not the tan ones, those in the game's
		/// wood or the furniture, which has its own worn paint
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="gray">Whether it turns gray</param>
		[Theory]
		[InlineData("DvergrWoodBeam", true)]
		[InlineData("DvergrWoodWallCurvedInside", true)]
		[InlineData("DvergrWoodStairs", true)]
		[InlineData("DvergrWoodSpiralStairsLeft", true)]
		[InlineData("DvergrWoodSpiralStairsRight", true)]
		[InlineData("DvergrTownBeam", false)]
		[InlineData("DvergrTownStairs", false)]
		[InlineData("DvergrWoodBeamLarge", false)]
		[InlineData("CurvedWoodBeam", false)]
		[InlineData("DvergrWoodChair", false)]
		public void DarkWoodTurnsGray(string prefab, bool gray)
		{
			DvergrPieces.Kind kind = System.Linq.Enumerable.Single(DvergrPieces.Kinds, (DvergrPieces.Kind other) => other.PrefabName == prefab);
			Assert.Equal(gray, WornWood.IsShownOn(kind));
		}
	}
}
