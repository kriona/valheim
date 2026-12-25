using UnityEngine;
using Xunit;

namespace DvergrBuildPieces.Tests
{
	/// <summary>
	/// Tests of how the Dvergr floor's plank is laid over a game piece's icon
	/// </summary>
	public class IconReskinTests
	{
		/// <summary>
		/// A plank whose red runs from 0 at one end to 255 at the other and whose green runs from 0 on one side to 255 on
		/// the other, so where a pixel took its color from shows in it
		/// </summary>
		/// <param name="width">How long each row is</param>
		/// <param name="height">How many rows there are</param>
		/// <returns>The plank's pixels</returns>
		private static Color32[] GradientPlank(int width, int height)
		{
			Color32[] plank = new Color32[width * height];
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					plank[y * width + x] = new Color32((byte)(x * 255 / (width - 1)), (byte)(y * 255 / (height - 1)), 128, 255);
				}
			}
			return(plank);
		}

		/// <summary>
		/// An icon of a lit bar three pixels thick through its middle, on a see-through background
		/// </summary>
		/// <param name="size">The icon's width and height</param>
		/// <param name="vertical">True for a bar running up the icon, false for one running across it</param>
		/// <returns>The icon's pixels</returns>
		private static Color32[] Bar(int size, bool vertical)
		{
			Color32[] icon = new Color32[size * size];
			int middle = size / 2;
			for (int along = 2; along < size - 2; along++)
			{
				for (int across = middle - 1; across <= middle + 1; across++)
				{
					int x = (vertical ? across : along);
					int y = (vertical ? along : across);
					icon[y * size + x] = new Color32(160, 120, 80, 255);
				}
			}
			return(icon);
		}

		/// <summary>
		/// Checks that the plank runs end to end along a bar lying across the icon
		/// </summary>
		[Fact]
		public void RunsThePlankAlongTheBar()
		{
			const int size = 20;
			Color32[] made = IconReskin.Retexture(Bar(size, false), size, size, GradientPlank(32, 8), 32);
			int middle = size / 2;
			Color32 start = made[middle * size + 2];
			Color32 end = made[middle * size + size - 3];
			// The plank's red, its length, changes from one end of the bar to the other
			Assert.True(System.Math.Abs(end.r - start.r) > 100);
		}

		/// <summary>
		/// Checks that the plank turns with a bar running up the icon, so its grain still runs the bar's length
		/// </summary>
		[Fact]
		public void TurnsThePlankWithTheBar()
		{
			const int size = 20;
			Color32[] made = IconReskin.Retexture(Bar(size, true), size, size, GradientPlank(32, 8), 32);
			int middle = size / 2;
			Color32 bottom = made[2 * size + middle];
			Color32 top = made[(size - 3) * size + middle];
			Assert.True(System.Math.Abs(top.r - bottom.r) > 100);
		}

		/// <summary>
		/// Checks that see-through pixels are left as they are and drawn ones keep their see-through
		/// </summary>
		[Fact]
		public void KeepsTheBackgroundAndSeeThrough()
		{
			const int size = 20;
			Color32[] icon = Bar(size, false);
			icon[0] = new Color32(12, 34, 56, 0);
			int half = (size / 2) * size + 5;
			icon[half].a = 200;
			Color32[] made = IconReskin.Retexture(icon, size, size, GradientPlank(32, 8), 32);
			Assert.Equal(icon[0], made[0]);
			Assert.Equal(200, made[half].a);
		}

		/// <summary>
		/// Checks that the icon's shading carries over - a darker end of the bar stays darker
		/// </summary>
		[Fact]
		public void KeepsTheShading()
		{
			const int size = 20;
			Color32[] icon = Bar(size, false);
			Color32[] plank = new Color32[32 * 8];
			for (int i = 0; i < plank.Length; i++)
			{
				plank[i] = new Color32(120, 90, 60, 255);
			}
			int middle = size / 2;
			for (int x = 2; x < 8; x++)
			{
				for (int y = middle - 1; y <= middle + 1; y++)
				{
					icon[y * size + x] = new Color32(80, 60, 40, 255);
				}
			}
			Color32[] made = IconReskin.Retexture(icon, size, size, plank, 32);
			Assert.True(IconReskin.Luma(made[middle * size + 3]) < IconReskin.Luma(made[middle * size + size - 4]));
		}

		/// <summary>
		/// Checks that the plank's darker grain is drawn darker still and its lighter wood is left as it is
		/// </summary>
		[Fact]
		public void DarkensTheDarkerGrain()
		{
			Assert.Equal(1f, IconReskin.GrainScale(0.6f, 0.5f));
			float scale = IconReskin.GrainScale(0.4f, 0.5f);
			Assert.True(scale < 1f);
			Assert.True(0.4f * scale < 0.4f - 0.05f);
			Assert.True(IconReskin.GrainScale(0.01f, 0.5f) >= 0f);
		}

		/// <summary>
		/// Checks that the grain runs square to the way the brightness changes, rounded to one of its ways
		/// </summary>
		[Fact]
		public void RunsTheGrainAlongTheStripes()
		{
			// Brightness changing across, as with boards standing up side by side - the grain runs up
			Assert.Equal(Mathf.PI / 2f, IconReskin.GrainAngle(1f, 0f, 0f), 4);
			// Changing up - the grain runs across
			float across = IconReskin.GrainAngle(0f, 0f, 1f);
			Assert.Equal(0f, Mathf.Abs(Mathf.Sin(across)), 4);
		}

		/// <summary>
		/// Checks that metal, bluer than it is red, is left as it is in an icon of several boards, and wood isn't
		/// </summary>
		[Fact]
		public void LeavesMetalAlone()
		{
			Assert.True(IconReskin.IsMetal(new Color32(90, 100, 110, 255)));
			Assert.False(IconReskin.IsMetal(new Color32(160, 120, 80, 255)));
			const int size = 20;
			Color32[] icon = Bar(size, false);
			int handle = (size / 2) * size + 10;
			icon[handle] = new Color32(90, 100, 110, 255);
			Color32[] made = IconReskin.RetextureBoards(icon, size, size, GradientPlank(32, 8), 32);
			Assert.Equal(icon[handle], made[handle]);
			Assert.Equal(icon[0], made[0]);
		}

		/// <summary>
		/// Checks that in an icon of boards standing side by side, the plank's length runs up each board
		/// </summary>
		[Fact]
		public void RunsThePlankUpStandingBoards()
		{
			const int size = 32;
			Color32[] icon = new Color32[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					// Boards 8 pixels wide with a dark seam between each
					byte light = (byte)((x % 8 == 0) ? 60 : 160);
					icon[y * size + x] = new Color32(light, (byte)(light * 3 / 4), (byte)(light / 2), 255);
				}
			}
			Color32[] made = IconReskin.RetextureBoards(icon, size, size, GradientPlank(32, 8), 32);
			// The plank's red, its length, changes going up a board and stays put going across it
			int x0 = 12;
			int bottom = 4 * size + x0;
			int top = 12 * size + x0;
			int side = 4 * size + x0 + 2;
			Assert.True(System.Math.Abs(made[top].r - made[bottom].r) > System.Math.Abs(made[side].r - made[bottom].r));
		}

		/// <summary>
		/// Checks that the way a bar's pixels spread farthest is found for a slanted bar
		/// </summary>
		[Fact]
		public void FindsASlantedBarsLength()
		{
			const int size = 20;
			bool[] piece = new bool[size * size];
			float sumX = 0f;
			float sumY = 0f;
			float count = 0f;
			for (int i = 2; i < size - 2; i++)
			{
				piece[i * size + i] = true;
				sumX += i;
				sumY += i;
				count++;
			}
			Vector2 along = IconReskin.LongAxis(piece, size, sumX / count, sumY / count);
			Assert.InRange(Mathf.Abs(along.x), 0.70f, 0.72f);
			Assert.InRange(Mathf.Abs(along.y), 0.70f, 0.72f);
		}

		/// <summary>
		/// Checks that the hexagonal gate's icon has its planks darkened and its frame left as it is, by colors from it -
		/// a light plank, a plank's dark grain, the frame, the frame's orange glint and the see-through background
		/// </summary>
		[Fact]
		public void DarkensThePlanksButNotTheFrame()
		{
			Color32[] icon = new Color32[]
			{
				new Color32(200, 160, 120, 255), new Color32(84, 64, 52, 255), new Color32(28, 16, 8, 255), new Color32(190, 110, 40, 255), new Color32(0, 0, 0, 0)
			};
			Color32[] made = IconReskin.TintWood(icon, new Color(0.5f, 0.75f, 0.5f));
			Assert.Equal(new Color32(100, 120, 60, 255), made[0]);
			Assert.Equal(new Color32(42, 48, 26, 255), made[1]);
			Assert.Equal(icon[2], made[2]);
			Assert.Equal(icon[3], made[3]);
			Assert.Equal(icon[4], made[4]);
		}

		/// <summary>
		/// Checks that a dim icon and a bright one end up the same shade, with their metal and see-through pixels left as
		/// they are
		/// </summary>
		[Fact]
		public void GivesEveryIconTheSameShade()
		{
			Color32 metal = new Color32(60, 70, 80, 255);
			Color32[] dim = new Color32[] { new Color32(80, 50, 30, 255), new Color32(120, 70, 50, 255), metal, new Color32(0, 0, 0, 0) };
			Color32[] bright = new Color32[] { new Color32(160, 100, 60, 255), new Color32(240, 140, 100, 255), metal, new Color32(0, 0, 0, 0) };
			Color shade = new Color(150f / 255f, 90f / 255f, 60f / 255f);
			foreach (Color32[] icon in new[] { dim, bright })
			{
				Color32[] made = IconReskin.MatchShade(icon, icon, shade);
				Assert.Equal(new Color32(120, 75, 45, 255), made[0]);
				Assert.Equal(new Color32(180, 105, 75, 255), made[1]);
				Assert.Equal(metal, made[2]);
				Assert.Equal(0, made[3].a);
			}
		}

		/// <summary>
		/// Checks that the part of a texture taken is the one asked for, a row at a time from the bottom
		/// </summary>
		[Fact]
		public void TakesPartOfATexture()
		{
			Color32[] pixels = new Color32[4 * 4];
			for (int y = 0; y < 4; y++)
			{
				for (int x = 0; x < 4; x++)
				{
					pixels[y * 4 + x] = new Color32((byte)x, (byte)y, 0, 255);
				}
			}
			Color32[] region = PlankMaterial.Region(pixels, 4, 4, Rect.MinMaxRect(0.25f, 0.5f, 0.75f, 1f), out int regionWidth);
			Assert.Equal(2, regionWidth);
			Assert.Equal(4, region.Length);
			Assert.Equal(new Color32(1, 2, 0, 255), region[0]);
			Assert.Equal(new Color32(2, 3, 0, 255), region[3]);
		}
	}
}
