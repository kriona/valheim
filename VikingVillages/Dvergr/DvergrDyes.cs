using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out the colors of the suits the game doesn't have - the Deep North's Dvergr in blue, purple or green with
	/// solid hems, white trim for rogues, gold trim for mages and brown hair, the Ashlands' mages in yellow and orange, and
	/// PC Dvergr rogues in the muted colors of Haldor's robes (see DvergrSuits)
	/// </summary>
	/// <remarks>
	/// Every texture here is 128x128, its pixels listed from the top left. The rogue's and the fire mage's suits are laid
	/// out alike, and so are the ice and support mages', so the trim of each pair is found in the one it's clearest in -
	/// the fire suit, trimmed in gold already, and the ice suit, whose tan trim stands out from its blue. Boxes are given
	/// as left, top, right and bottom, and rows of pixels as the row, the first column and the last, the last and the
	/// bottom left out
	/// </remarks>
	internal static class DvergrDyes
	{
		/// <summary>
		/// The size of the textures, across and down, in pixels
		/// </summary>
		internal const int Size = 128;

		/// <summary>
		/// A color cloth is dyed
		/// </summary>
		internal class Dye
		{
			/// <summary>
			/// Its name, for the material
			/// </summary>
			public string Name;

			/// <summary>
			/// Its hue in degrees, and the saturation and brightness of cloth of average brightness
			/// </summary>
			public float Hue;
			public float Saturation;
			public float Value;
		}

		/// <summary>
		/// The colors the Deep North's Dvergr wear
		/// </summary>
		internal static readonly Dye[] Dyes =
		{
			new Dye { Name = "blue", Hue = 216f, Saturation = 0.93f, Value = 0.66f },
			new Dye { Name = "royal purple", Hue = 261f, Saturation = 0.82f, Value = 0.6f },
			new Dye { Name = "forest green", Hue = 131f, Saturation = 0.74f, Value = 0.33f }
		};

		/// <summary>
		/// The colors of a mage's trim, a rogue's trim, the Deep North's hair and the Ashlands' hair, as red as the game's
		/// Dvergr's from there
		/// </summary>
		internal static readonly Color Gold = new Color(0.7f, 0.5f, 0.24f);
		internal static readonly Color White = new Color(0.8f, 0.83f, 0.87f);
		internal static readonly Color Brown = new Color(0.4f, 0.235f, 0.125f);
		internal static readonly Color Red = new Color(0.652f, 0.317f, 0.21f);

		/// <summary>
		/// How much brighter than Gold the edges of a mage's robe and hat are
		/// </summary>
		internal const float EdgeGlow = 1.064f;

		/// <summary>
		/// The share of its new color dyed cloth takes, keeping the rest of its own
		/// </summary>
		private const float DyeShare = 0.94f;

		/// <summary>
		/// The leather and metal of the rogue's and fire mage's suits, which keep their colors but for the red cloth beside
		/// them, and the parts of them that are never gold
		/// </summary>
		private static readonly int[][] CoatLeather = { new[] { 45, 37, 81, 66 }, new[] { 87, 34, 128, 82 }, new[] { 89, 82, 128, 92 }, new[] { 96, 77, 107, 128 }, new[] { 109, 109, 128, 125 } };
		private static readonly int[][] CoatNeverGold = { new[] { 45, 37, 81, 66 }, new[] { 110, 110, 128, 126 }, new[] { 64, 0, 128, 34 } };

		/// <summary>
		/// The lines crossing the rogue's hood above the trim around its face, which are dyed with the hood
		/// </summary>
		private static readonly int[][] HoodLines = { new[] { 0, 0, 64, 24 } };

		/// <summary>
		/// The belt of the ice and support mages' suits, and their buckle and cuffs, which are gold all over
		/// </summary>
		private static readonly int[][] RobeLeather = { new[] { 0, 27, 48, 62 } };
		private static readonly int[][] RobeGold = { new[] { 84, 72, 128, 80 } };

		/// <summary>
		/// The hem of the ice and support mages' robes, in rows of pixels
		/// </summary>
		private static readonly int[][] RobeHem =
		{
			new[] { 117, 20, 23 }, new[] { 118, 19, 24 }, new[] { 119, 18, 24 }, new[] { 120, 18, 25 }, new[] { 121, 17, 25 }, new[] { 122, 2, 11 },
			new[] { 122, 16, 18 }, new[] { 122, 24, 26 }, new[] { 122, 32, 41 }, new[] { 123, 4, 17 }, new[] { 123, 25, 40 }, new[] { 123, 44, 81 },
			new[] { 124, 13, 17 }, new[] { 124, 25, 30 }, new[] { 124, 56, 69 }, new[] { 125, 15, 16 }, new[] { 125, 26, 28 }
		};

		/// <summary>
		/// The ice mage's hat, in rows of pixels
		/// </summary>
		private static readonly int[][] IceHat =
		{
			new[] { 67, 54, 58 }, new[] { 68, 52, 57 }, new[] { 68, 70, 72 }, new[] { 69, 68, 72 }, new[] { 70, 66, 73 }, new[] { 71, 65, 73 },
			new[] { 72, 63, 74 }, new[] { 73, 61, 74 }, new[] { 74, 59, 75 }, new[] { 75, 56, 76 }, new[] { 76, 54, 77 }, new[] { 77, 52, 77 },
			new[] { 78, 47, 78 }, new[] { 79, 43, 78 }, new[] { 80, 39, 78 }, new[] { 81, 36, 79 }, new[] { 82, 36, 78 }, new[] { 83, 36, 78 },
			new[] { 84, 37, 78 }, new[] { 85, 41, 78 }, new[] { 86, 44, 77 }, new[] { 87, 47, 76 }, new[] { 88, 50, 76 }, new[] { 89, 52, 75 },
			new[] { 90, 54, 75 }, new[] { 91, 56, 74 }, new[] { 92, 58, 74 }, new[] { 93, 60, 73 }, new[] { 94, 62, 73 }, new[] { 95, 64, 69 },
			new[] { 96, 65, 68 }, new[] { 97, 66, 67 }
		};

		/// <summary>
		/// How the hues of the support mage's yellow cloth turn orange, in degrees - each of the first becomes the one in
		/// the same place in the second, with those between moving in step
		/// </summary>
		private static readonly float[] YellowHues = { 10f, 25f, 43f, 50f };
		private static readonly float[] OrangeHues = { 14f, 19f, 27f, 29f };

		/// <summary>
		/// Picks a color for a Dvergr of the Deep North, each as likely
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The color, by its place in Dyes</returns>
		internal static int Pick(float roll)
		{
			return(Mathf.Clamp((int)(roll * Dyes.Length), 0, Dyes.Length - 1));
		}

		/// <summary>
		/// Colors a Mistlands suit for the Deep North - its cloth dyed, its frayed ends filled in, and its trim white on a
		/// rogue's and gold on a mage's
		/// </summary>
		/// <param name="kind">The kind of mage whose suit it is, or None for a rogue's (see PCDvergrMage.Key)</param>
		/// <param name="own">The suit's pixels</param>
		/// <param name="fire">The fire mage's suit's pixels, for a rogue's or fire mage's suit</param>
		/// <param name="ice">The ice mage's suit's pixels, for an ice or support mage's suit</param>
		/// <param name="dye">The color</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] DeepNorth(int kind, Color32[] own, Color32[] fire, Color32[] ice, Dye dye)
		{
			bool robe = IsRobe(kind);
			Color32[] suit = Hemmed(own, robe);
			if (robe)
			{
				bool[] trim = RobeTrim(ice);
				DyeCloth(suit, RobeCloth(trim), dye);
				GildRobe(suit, trim, Filled(ice));
				return(suit);
			}
			Color32[] solidFire = Filled(fire);
			bool[] gold = CoatGold(solidFire, kind == PCDvergrMage.Fire);
			DyeCloth(suit, CoatCloth(suit, solidFire, gold, kind == PCDvergrMage.Fire), dye);
			float middle = Middle(solidFire, gold);
			for (int i = 0; i < suit.Length; i++)
			{
				if (gold[i])
				{
					suit[i] = ((kind == PCDvergrMage.Fire) ? solidFire[i] : Shaded(White, Mathf.Clamp(Mathf.Sqrt(Value(solidFire[i]) / middle), 0.85f, 1.1f)));
				}
			}
			return(suit);
		}

		/// <summary>
		/// Picks the color of a PC Dvergr's suit from the Mistlands or the Ashlands, each as likely - only a rogue wears it,
		/// a mage's suit going by its kind of magic
		/// </summary>
		/// <param name="biome">The biome it's from</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>0 for the game's own suit, or one more than the color's place in HaldorRobe.RoguesOf</returns>
		internal static int PickMuted(Heightmap.Biome biome, float roll)
		{
			int colors = HaldorRobe.RoguesOf(biome).Length + 1;
			return(Mathf.Clamp((int)(roll * colors), 0, colors - 1));
		}

		/// <summary>
		/// Colors a rogue's suit of the Mistlands or the Ashlands like one of Haldor's robes, frayed ends and all - its
		/// leather and metal keep their colors
		/// </summary>
		/// <param name="own">The suit's pixels</param>
		/// <param name="fire">The fire mage's suit's pixels, which is laid out alike</param>
		/// <param name="robe">The robe</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] Muted(Color32[] own, Color32[] fire, HaldorRobe.Robe robe)
		{
			Color32[] solidFire = Filled(fire);
			bool[] cloth = CoatCloth(own, solidFire, CoatGold(solidFire, false), false);
			float brightness = HaldorRobe.PlaidValue / Middle(own, cloth);
			Color32[] suit = (Color32[])own.Clone();
			for (int i = 0; i < suit.Length; i++)
			{
				if (cloth[i])
				{
					suit[i] = HaldorRobe.DyedRogue(own[i], robe, brightness);
				}
			}
			return(suit);
		}

		/// <summary>
		/// Colors the ice mage's suit yellow for the Ashlands - the support mage's suit, with the ice mage's hat in yellow
		/// where their hats differ
		/// </summary>
		/// <param name="support">The support mage's suit's pixels</param>
		/// <param name="ice">The ice mage's</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] Yellow(Color32[] support, Color32[] ice)
		{
			Color32[] suit = (Color32[])support.Clone();
			bool[] hat = Rows(IceHat);
			float middle = Middle(ice, hat);
			for (int i = 0; i < suit.Length; i++)
			{
				if (hat[i])
				{
					float value = Mathf.Clamp01(0.5255f * Mathf.Pow(Value(ice[i]) / middle, 0.6f));
					suit[i] = DvergrTraderDress.FromHsv(38.5f / 360f, 0.75f, value, support[i].a);
				}
			}
			return(suit);
		}

		/// <summary>
		/// Colors the support mage's suit orange for the Ashlands
		/// </summary>
		/// <param name="support">The support mage's suit's pixels</param>
		/// <param name="ice">The ice mage's</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] Orange(Color32[] support, Color32[] ice)
		{
			Color32[] suit = (Color32[])support.Clone();
			bool[] cloth = RobeCloth(RobeTrim(ice));
			for (int i = 0; i < suit.Length; i++)
			{
				if (cloth[i])
				{
					DvergrTraderDress.ToHsv(support[i], out float hue, out float saturation, out float value);
					suit[i] = DvergrTraderDress.FromHsv(OrangeHue(hue * 360f) / 360f, Mathf.Clamp(saturation * 1.2f + 0.1f, 0f, 0.95f), Mathf.Clamp01(value * 1.28f), support[i].a);
				}
			}
			return(suit);
		}

		/// <summary>
		/// Colors the gray hair, beard and eyebrows on the Mistlands' Dvergr's body
		/// </summary>
		/// <param name="body">The body's pixels</param>
		/// <param name="color">The new color</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] DyedHair(Color32[] body, Color color)
		{
			Color32[] dyed = (Color32[])body.Clone();
			for (int i = 0; i < dyed.Length; i++)
			{
				DvergrTraderDress.ToHsv(body[i], out float _, out float saturation, out float _);
				if (i % Size > 86 && i / Size > 25 && saturation < 0.22f)
				{
					dyed[i] = Hair(body[i], color);
				}
			}
			return(dyed);
		}

		/// <summary>
		/// Gets the color of the hair, beards and eyebrows of a biome's PC and NPC Dvergr
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>The color, or null for the game's gray</returns>
		internal static Color? HairOf(Heightmap.Biome biome)
		{
			if (biome == Heightmap.Biome.AshLands)
			{
				return(Red);
			}
			return((biome == Heightmap.Biome.DeepNorth) ? Brown : (Color?)null);
		}

		/// <summary>
		/// Turns a pixel of gray hair another color, keeping its shading
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="color">The color of the hair</param>
		/// <returns>The pixel in that color</returns>
		internal static Color32 Hair(Color32 pixel, Color color)
		{
			return(Shaded(color, Mathf.Clamp(Value(pixel) / 0.7f, 0f, 1.1f), pixel.a));
		}

		/// <summary>
		/// Turns pixels listed from the bottom left, as Unity lays them out, to ones listed from the top left, or back
		/// </summary>
		/// <param name="pixels">The pixels</param>
		/// <returns>The pixels, a row at a time the other way up</returns>
		internal static Color32[] Flipped(Color32[] pixels)
		{
			Color32[] flipped = new Color32[pixels.Length];
			for (int y = 0; y < Size; y++)
			{
				System.Array.Copy(pixels, y * Size, flipped, (Size - 1 - y) * Size, Size);
			}
			return(flipped);
		}

		/// <summary>
		/// Checks whether a kind of mage wears a robe, laid out like the ice mage's suit rather than the rogue's
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <returns>True when it does</returns>
		private static bool IsRobe(int kind)
		{
			return(kind == PCDvergrMage.Ice || kind == PCDvergrMage.Support);
		}

		/// <summary>
		/// Fills a suit's frayed holes with the nearest cloth
		/// </summary>
		/// <param name="own">The suit's pixels</param>
		/// <returns>The new pixels, with no holes</returns>
		internal static Color32[] Filled(Color32[] own)
		{
			Color32[] filled = new Color32[own.Length];
			for (int i = 0; i < own.Length; i++)
			{
				Color32 pixel = own[IsHole(own[i]) ? Nearest(own, i % Size, i / Size) : i];
				filled[i] = new Color32(pixel.r, pixel.g, pixel.b, 255);
			}
			return(filled);
		}

		/// <summary>
		/// Fills a suit's frayed ends in, evens out the cloth around them, and carries the clean half of the cape's hem
		/// across to the other
		/// </summary>
		/// <param name="own">The suit's pixels</param>
		/// <param name="robe">Whether it's laid out like the ice mage's</param>
		/// <returns>The new pixels</returns>
		private static Color32[] Hemmed(Color32[] own, bool robe)
		{
			Color32[] filled = Filled(own);
			Color32[] hemmed = (Color32[])filled.Clone();
			for (int i = 0; i < own.Length; i++)
			{
				int x = i % Size;
				int y = i / Size;
				bool frayed = (!robe || (y < 27 && x <= 73) || y > 100);
				if (frayed && ByHole(own, x, y))
				{
					hemmed[i] = Around(filled, x, y);
				}
			}
			int middle = (robe ? 52 : 104);
			int bottom = (robe ? 27 : 34);
			int right = (robe ? 74 : Size);
			for (int y = 0; y < bottom; y++)
			{
				for (int x = middle; x < right; x++)
				{
					hemmed[y * Size + x] = hemmed[y * Size + 2 * middle - x];
				}
			}
			return(hemmed);
		}

		/// <summary>
		/// Checks whether a pixel is one of the holes that make cloth look frayed
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		internal static bool IsHole(Color32 pixel)
		{
			return(pixel.a < 128);
		}

		/// <summary>
		/// Checks whether a pixel is a hole or within two steps of one
		/// </summary>
		/// <param name="own">The suit's pixels</param>
		/// <param name="x">The pixel's column</param>
		/// <param name="y">The pixel's row</param>
		/// <returns>True when it is</returns>
		private static bool ByHole(Color32[] own, int x, int y)
		{
			for (int down = -2; down <= 2; down++)
			{
				int reach = 2 - Mathf.Abs(down);
				for (int across = -reach; across <= reach; across++)
				{
					if (Inside(x + across, y + down) && IsHole(own[(y + down) * Size + x + across]))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a place is in the texture
		/// </summary>
		/// <param name="x">The column</param>
		/// <param name="y">The row</param>
		/// <returns>True when it is</returns>
		private static bool Inside(int x, int y)
		{
			return(x >= 0 && y >= 0 && x < Size && y < Size);
		}

		/// <summary>
		/// Finds the pixel nearest a hole that isn't one
		/// </summary>
		/// <param name="own">The suit's pixels</param>
		/// <param name="x">The hole's column</param>
		/// <param name="y">The hole's row</param>
		/// <returns>The pixel's index, or the hole's when there's nothing but holes</returns>
		private static int Nearest(Color32[] own, int x, int y)
		{
			return(Nearest(x, y, (int index) => !IsHole(own[index])));
		}

		/// <summary>
		/// Finds the nearest pixel around one that passes a check
		/// </summary>
		/// <param name="x">The pixel's column</param>
		/// <param name="y">The pixel's row</param>
		/// <param name="passes">Checks a pixel, by its index</param>
		/// <returns>The nearest's index, or the pixel's when none passes</returns>
		internal static int Nearest(int x, int y, System.Func<int, bool> passes)
		{
			int best = y * Size + x;
			int bestDistance = int.MaxValue;
			// A pixel on a square ring this many steps out is at least that far away
			for (int ring = 1; ring < Size && ring * ring < bestDistance; ring++)
			{
				for (int down = -ring; down <= ring; down++)
				{
					int step = ((Mathf.Abs(down) == ring) ? 1 : ring * 2);
					for (int across = -ring; across <= ring; across += step)
					{
						int distance = across * across + down * down;
						if (distance < bestDistance && Inside(x + across, y + down) && passes((y + down) * Size + x + across))
						{
							best = (y + down) * Size + x + across;
							bestDistance = distance;
						}
					}
				}
			}
			return(best);
		}

		/// <summary>
		/// Gets the middle color of the 9x9 pixels around one, the texture mirrored past its edges
		/// </summary>
		/// <param name="pixels">The pixels</param>
		/// <param name="x">The pixel's column</param>
		/// <param name="y">The pixel's row</param>
		/// <returns>The color</returns>
		private static Color32 Around(Color32[] pixels, int x, int y)
		{
			const int Reach = 4;
			const int Count = (Reach * 2 + 1) * (Reach * 2 + 1);
			byte[] reds = new byte[Count];
			byte[] greens = new byte[Count];
			byte[] blues = new byte[Count];
			int at = 0;
			for (int down = -Reach; down <= Reach; down++)
			{
				for (int across = -Reach; across <= Reach; across++)
				{
					Color32 pixel = pixels[Mirrored(y + down) * Size + Mirrored(x + across)];
					reds[at] = pixel.r;
					greens[at] = pixel.g;
					blues[at] = pixel.b;
					at++;
				}
			}
			System.Array.Sort(reds);
			System.Array.Sort(greens);
			System.Array.Sort(blues);
			return(new Color32(reds[Count / 2], greens[Count / 2], blues[Count / 2], 255));
		}

		/// <summary>
		/// Mirrors a column or row past the texture's edge back into it
		/// </summary>
		/// <param name="at">The column or row</param>
		/// <returns>The one it mirrors</returns>
		private static int Mirrored(int at)
		{
			if (at < 0)
			{
				return(-at - 1);
			}
			return((at >= Size) ? Size * 2 - 1 - at : at);
		}

		/// <summary>
		/// Finds the gold trim of the fire mage's suit, which is where the rogue's trim goes too, but for the lines
		/// crossing its hood
		/// </summary>
		/// <param name="solidFire">The fire mage's suit's pixels, its holes filled</param>
		/// <param name="ofFire">Whether it's for the fire mage's suit rather than the rogue's</param>
		/// <returns>Whether each pixel is trim</returns>
		private static bool[] CoatGold(Color32[] solidFire, bool ofFire)
		{
			bool[] gold = new bool[solidFire.Length];
			for (int i = 0; i < gold.Length; i++)
			{
				gold[i] = (IsGold(solidFire[i]) && !InBoxes(CoatNeverGold, i) && (ofFire || !InBoxes(HoodLines, i)));
			}
			return(gold);
		}

		/// <summary>
		/// Finds the cloth of the rogue's or the fire mage's suit
		/// </summary>
		/// <param name="suit">The suit's pixels</param>
		/// <param name="solidFire">The fire mage's suit's pixels, its holes filled, whose red shows the cloth among the
		/// leather</param>
		/// <param name="gold">Its trim (see CoatGold)</param>
		/// <param name="ofFire">Whether it's the fire mage's, whose gold isn't dyed</param>
		/// <returns>Whether each pixel is cloth</returns>
		private static bool[] CoatCloth(Color32[] suit, Color32[] solidFire, bool[] gold, bool ofFire)
		{
			bool[] cloth = new bool[suit.Length];
			for (int i = 0; i < cloth.Length; i++)
			{
				bool plain = (!InBoxes(CoatLeather, i) && !(ofFire && IsGold(suit[i])));
				cloth[i] = (plain || (IsRed(solidFire[i]) && !gold[i]));
			}
			return(cloth);
		}

		/// <summary>
		/// Finds the tan trim of the ice mage's suit, which is where the support mage's is too
		/// </summary>
		/// <param name="ice">The ice mage's suit's pixels</param>
		/// <returns>Whether each pixel is trim</returns>
		private static bool[] RobeTrim(Color32[] ice)
		{
			bool[] trim = new bool[ice.Length];
			for (int i = 0; i < trim.Length; i++)
			{
				DvergrTraderDress.ToHsv(ice[i], out float hue, out float _, out float value);
				trim[i] = (i / Size > 60 && hue * 360f < 100f && value > 0.3f);
			}
			return(trim);
		}

		/// <summary>
		/// Finds the cloth of the ice or support mage's suit
		/// </summary>
		/// <param name="trim">Its trim (see RobeTrim)</param>
		/// <returns>Whether each pixel is cloth</returns>
		private static bool[] RobeCloth(bool[] trim)
		{
			bool[] cloth = new bool[trim.Length];
			for (int i = 0; i < cloth.Length; i++)
			{
				cloth[i] = (!trim[i] && !InBoxes(RobeLeather, i));
			}
			return(cloth);
		}

		/// <summary>
		/// Turns the trim, buckle, cuffs and hem of an ice or support mage's suit gold
		/// </summary>
		/// <param name="suit">The suit's pixels, changed in place</param>
		/// <param name="trim">Its trim (see RobeTrim)</param>
		/// <param name="solidIce">The ice mage's suit's pixels, its holes filled, which the gold is shaded by</param>
		private static void GildRobe(Color32[] suit, bool[] trim, Color32[] solidIce)
		{
			bool[] gold = new bool[suit.Length];
			for (int i = 0; i < gold.Length; i++)
			{
				int x = i % Size;
				int y = i / Size;
				if (InBoxes(RobeGold, i))
				{
					gold[i] = true;
				}
				if (trim[i] && x < 92 && y > 62)
				{
					// The trim is a pixel wide in places, too thin to show from afar
					gold[i] = true;
					gold[i + 1] = true;
					if (y < Size - 1)
					{
						gold[i + Size] = true;
						gold[i + Size + 1] = true;
					}
				}
			}
			float middle = Middle(solidIce, gold);
			bool[] hem = Rows(RobeHem);
			for (int i = 0; i < suit.Length; i++)
			{
				if (hem[i])
				{
					suit[i] = Shaded(Gold, EdgeGlow);
				}
				else if (gold[i])
				{
					suit[i] = Shaded(Gold, Mathf.Clamp(Value(solidIce[i]) / middle, 0.85f, 1.15f));
				}
			}
		}

		/// <summary>
		/// Dyes a suit's cloth, as bright against the rest of the cloth as it was, with its palest parts staying pale
		/// </summary>
		/// <param name="suit">The suit's pixels, changed in place</param>
		/// <param name="cloth">Whether each pixel is cloth</param>
		/// <param name="dye">The color</param>
		private static void DyeCloth(Color32[] suit, bool[] cloth, Dye dye)
		{
			bool[] lit = new bool[suit.Length];
			for (int i = 0; i < lit.Length; i++)
			{
				lit[i] = (cloth[i] && Value(suit[i]) > 0.06f);
			}
			float middle = Middle(suit, lit);
			for (int i = 0; i < suit.Length; i++)
			{
				if (cloth[i])
				{
					float brightness = Value(suit[i]) / middle;
					float pale = 0.7f * Mathf.Clamp01((brightness - 2.1f) / 1.6f);
					Color32 dyed = DvergrTraderDress.FromHsv(dye.Hue / 360f, dye.Saturation * (1f - pale), Mathf.Clamp01(dye.Value * Mathf.Pow(brightness, 0.85f)), 255);
					suit[i] = new Color32(Mix(suit[i].r, dyed.r), Mix(suit[i].g, dyed.g), Mix(suit[i].b, dyed.b), 255);
				}
			}
		}

		/// <summary>
		/// Checks whether a pixel is the gold of the fire mage's trim
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		private static bool IsGold(Color32 pixel)
		{
			DvergrTraderDress.ToHsv(pixel, out float hue, out float saturation, out float value);
			return(hue * 360f > 22f && hue * 360f < 60f && saturation > 0.3f && value > 0.4f);
		}

		/// <summary>
		/// Checks whether a pixel is the red of the fire mage's cloth
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		private static bool IsRed(Color32 pixel)
		{
			DvergrTraderDress.ToHsv(pixel, out float hue, out float saturation, out float value);
			return((hue * 360f < 12f || hue * 360f > 348f) && saturation > 0.75f && value > 0.2f);
		}

		/// <summary>
		/// Checks whether a pixel is in any of some boxes
		/// </summary>
		/// <param name="boxes">The boxes</param>
		/// <param name="index">The pixel's index</param>
		/// <returns>True when it is</returns>
		internal static bool InBoxes(int[][] boxes, int index)
		{
			int x = index % Size;
			int y = index / Size;
			foreach (int[] box in boxes)
			{
				if (x >= box[0] && y >= box[1] && x < box[2] && y < box[3])
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Marks the pixels in some rows
		/// </summary>
		/// <param name="rows">The rows, each its row, first column and last, the last left out</param>
		/// <returns>Whether each pixel is in one</returns>
		internal static bool[] Rows(int[][] rows)
		{
			bool[] marked = new bool[Size * Size];
			foreach (int[] row in rows)
			{
				for (int x = row[1]; x < row[2]; x++)
				{
					marked[row[0] * Size + x] = true;
				}
			}
			return(marked);
		}

		/// <summary>
		/// Gets how bright a pixel is
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>Its brightness, from 0 to 1</returns>
		internal static float Value(Color32 pixel)
		{
			return(Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) / 255f);
		}

		/// <summary>
		/// Gets the middle brightness of some pixels
		/// </summary>
		/// <param name="pixels">The pixels</param>
		/// <param name="among">Whether each counts</param>
		/// <returns>The brightness, from 0 to 1, or 1 when none counts or they're black</returns>
		internal static float Middle(Color32[] pixels, bool[] among)
		{
			List<float> values = new List<float>();
			for (int i = 0; i < pixels.Length; i++)
			{
				if (among[i])
				{
					values.Add(Value(pixels[i]));
				}
			}
			if (values.Count == 0)
			{
				return(1f);
			}
			values.Sort();
			float middle = (values[(values.Count - 1) / 2] + values[values.Count / 2]) / 2f;
			return((middle > 0f) ? middle : 1f);
		}

		/// <summary>
		/// Gets the orange a hue of the support mage's yellow cloth becomes
		/// </summary>
		/// <param name="hue">The hue, in degrees</param>
		/// <returns>The orange's hue, in degrees</returns>
		internal static float OrangeHue(float hue)
		{
			for (int i = 1; i < YellowHues.Length; i++)
			{
				if (hue < YellowHues[i])
				{
					return(Mathf.Lerp(OrangeHues[i - 1], OrangeHues[i], (hue - YellowHues[i - 1]) / (YellowHues[i] - YellowHues[i - 1])));
				}
			}
			return(OrangeHues[OrangeHues.Length - 1]);
		}

		/// <summary>
		/// Makes a pixel of a color, brighter or darker
		/// </summary>
		/// <param name="color">The color</param>
		/// <param name="shade">How much brighter, 1 for as it is</param>
		/// <param name="alpha">The pixel's alpha</param>
		/// <returns>The pixel</returns>
		internal static Color32 Shaded(Color color, float shade, byte alpha = 255)
		{
			return(new Color32(Channel(color.r * shade), Channel(color.g * shade), Channel(color.b * shade), alpha));
		}

		/// <summary>
		/// Rounds a color channel to a byte
		/// </summary>
		/// <param name="value">The channel, from 0 to 1</param>
		/// <returns>The byte</returns>
		private static byte Channel(float value)
		{
			return((byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f));
		}

		/// <summary>
		/// Mixes a color channel's own value with the dye's by DyeShare
		/// </summary>
		/// <param name="own">Its own value</param>
		/// <param name="dyed">The dye's</param>
		/// <returns>The mix</returns>
		private static byte Mix(byte own, byte dyed)
		{
			return((byte)Mathf.RoundToInt(Mathf.Lerp(own, dyed, DyeShare)));
		}
	}
}
