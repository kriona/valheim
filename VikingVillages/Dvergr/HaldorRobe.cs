using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Gives a Dvergr in Haldor's model a hood, robe and cape in one of the colors of the biome he comes from - Haldor's
	/// brown and gray plaid is one of the Ashlands' - with a red beard for the Ashlands, and a brown one and solid hems for
	/// the Deep North (see PCDvergrLook)
	/// </summary>
	/// <remarks>
	/// Haldor's body has one 128x128 texture, Haldor_d, with his skin, beard, boots, belt and gold beside the plaid. The
	/// pixels are listed from its top left, boxes are given as left, top, right and bottom, and rows of pixels as the row,
	/// the first column and the last, the last and the bottom left out
	/// </remarks>
	internal static class HaldorRobe
	{
		/// <summary>
		/// The name of Haldor's material
		/// </summary>
		private const string MaterialName = "Haldor_mat";

		/// <summary>
		/// The areas of the texture holding the plaid, along with the tips of his beard (see BeardTips) and the pale strip of
		/// his eyes (see MostValue)
		/// </summary>
		private static readonly int[][] PlaidAreas = { new[] { 0, 86, 47, 128 }, new[] { 47, 108, 102, 128 }, new[] { 102, 64, 128, 128 }, new[] { 47, 86, 102, 108 }, new[] { 80, 70, 102, 86 } };

		/// <summary>
		/// The tips of his beard in those areas, in rows of pixels - as gray as parts of the plaid, so only their place tells
		/// them apart
		/// </summary>
		private static readonly int[][] BeardTips =
		{
			new[] { 86, 52, 66 }, new[] { 86, 68, 78 }, new[] { 87, 53, 66 }, new[] { 87, 68, 79 }, new[] { 88, 53, 66 }, new[] { 88, 68, 79 },
			new[] { 89, 54, 67 }, new[] { 89, 68, 80 }, new[] { 90, 54, 67 }, new[] { 90, 68, 80 }, new[] { 91, 55, 67 }, new[] { 91, 68, 81 },
			new[] { 92, 56, 66 }, new[] { 92, 68, 83 }, new[] { 93, 56, 65 }, new[] { 93, 68, 86 }, new[] { 94, 57, 62 }, new[] { 94, 68, 87 },
			new[] { 95, 68, 88 }, new[] { 96, 68, 88 }, new[] { 97, 69, 88 }, new[] { 98, 70, 88 }, new[] { 99, 72, 88 }, new[] { 100, 73, 88 },
			new[] { 101, 75, 87 }, new[] { 102, 77, 87 }, new[] { 103, 79, 87 }, new[] { 104, 80, 86 }, new[] { 105, 82, 85 }
		};

		/// <summary>
		/// The area holding his beard and eyebrows, and how saturated a pixel there is at most to be part of them
		/// </summary>
		private static readonly int[][] HairArea = { new[] { 30, 22, 90, 108 } };
		private const float MostHairSaturation = 0.22f;

		/// <summary>
		/// How bright a pixel of the plaid is at most, darker than the pale strip of his eyes
		/// </summary>
		private const float MostValue = 0.6f;

		/// <summary>
		/// How bright a pixel of the plaid is at least to be cloth rather than the black of a frayed hem
		/// </summary>
		private const float LeastValue = 0.1f;

		/// <summary>
		/// How bright the plaid is in the middle, which a rogue's darker cloth is brought up to (see DvergrDyes.Muted)
		/// </summary>
		internal const float PlaidValue = 0.231f;

		/// <summary>
		/// How bright a rogue's cloth gets before the rest of its brightness counts for less, and the share that counts -
		/// the pale frayed ends of the Ashlands' suit would be glaring in a muted color
		/// </summary>
		internal const float PaleValue = 0.3f;
		private const float PaleShare = 0.3f;

		/// <summary>
		/// The share of a robe's color each pixel takes, keeping the rest of its own so the plaid still shows, and the share
		/// it takes of the Deep North's more vibrant ones
		/// </summary>
		private const float Share = 0.8f;
		private const float DeepNorthShare = 0.88f;

		/// <summary>
		/// A robe's color
		/// </summary>
		internal class Robe
		{
			/// <summary>
			/// Its name, for the material
			/// </summary>
			public string Name;

			/// <summary>
			/// The biome of the Dvergr who wear it, with every biome easier than the Mistlands counting as the Meadows (see
			/// DvergrTraderDress.PickFor)
			/// </summary>
			public Heightmap.Biome Biome;

			/// <summary>
			/// Whether it's Haldor's own, which keeps the plaid as it is
			/// </summary>
			public bool Haldors;

			/// <summary>
			/// Its hue in degrees, how saturated it is, and how far the plaid's brightness is scaled
			/// </summary>
			public float Hue;
			public float Saturation;
			public float Value;
		}

		/// <summary>
		/// Every robe
		/// </summary>
		internal static readonly Robe[] Robes =
		{
			new Robe { Name = "green", Biome = Heightmap.Biome.Meadows, Hue = 130f, Saturation = 0.35f, Value = 1f },
			new Robe { Name = "ochre", Biome = Heightmap.Biome.Meadows, Hue = 40f, Saturation = 0.5f, Value = 1.2f },
			new Robe { Name = "blue", Biome = Heightmap.Biome.Mistlands, Hue = 215f, Saturation = 0.45f, Value = 1.05f },
			new Robe { Name = "purple", Biome = Heightmap.Biome.Mistlands, Hue = 285f, Saturation = 0.35f, Value = 1f },
			new Robe { Name = "plaid", Biome = Heightmap.Biome.AshLands, Haldors = true },
			new Robe { Name = "red", Biome = Heightmap.Biome.AshLands, Hue = 5f, Saturation = 0.5f, Value = 1.05f },
			new Robe { Name = "orange", Biome = Heightmap.Biome.AshLands, Hue = 24f, Saturation = 0.62f, Value = 1.3f },
			new Robe { Name = "Deep North blue", Biome = Heightmap.Biome.DeepNorth, Hue = 216f, Saturation = 0.72f, Value = 1.5f },
			new Robe { Name = "royal purple", Biome = Heightmap.Biome.DeepNorth, Hue = 261f, Saturation = 0.62f, Value = 1.5f },
			new Robe { Name = "forest green", Biome = Heightmap.Biome.DeepNorth, Hue = 131f, Saturation = 0.58f, Value = 1.2f }
		};

		/// <summary>
		/// Puts a robe on Haldor's model, swapping his material on every renderer of the model for the robe's
		/// </summary>
		/// <param name="model">The copy of Haldor's model</param>
		/// <param name="index">The robe, by its place in Robes</param>
		public static void Apply(GameObject model, int index)
		{
			Robe robe = Robes[Mathf.Clamp(index, 0, Robes.Length - 1)];
			DvergrSuits.Recolor(model, MaterialName, robe.Name, (Color32[] pixels) => Recolored(pixels, robe));
		}

		/// <summary>
		/// Picks a robe for a Dvergr by the biome he comes from, each of the biome's as likely
		/// </summary>
		/// <param name="origin">The index of the biome (see VikingGear.Biomes)</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The robe, by its place in Robes</returns>
		internal static int Pick(int origin, float roll)
		{
			return(DvergrTraderDress.PickFor(System.Array.ConvertAll(Robes, (Robe robe) => robe.Biome), origin, roll));
		}

		/// <summary>
		/// Lists the robes of a biome whose colors its PC Dvergr rogues wear too - all but Haldor's own plaid, which is no
		/// dye
		/// </summary>
		/// <param name="biome">The biome</param>
		/// <returns>The robes</returns>
		internal static Robe[] RoguesOf(Heightmap.Biome biome)
		{
			return(System.Array.FindAll(Robes, (Robe robe) => robe.Biome == biome && !robe.Haldors));
		}

		/// <summary>
		/// Dyes a pixel of a rogue's cloth a robe's color, with pale cloth toned down (see PaleValue)
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="robe">The robe</param>
		/// <param name="brightness">How far the cloth's brightness is scaled to match the plaid's</param>
		/// <returns>The pixel dyed</returns>
		internal static Color32 DyedRogue(Color32 pixel, Robe robe, float brightness)
		{
			float value = DvergrDyes.Value(pixel) * brightness;
			if (value > PaleValue)
			{
				brightness *= (PaleValue + (value - PaleValue) * PaleShare) / value;
			}
			return(Dyed(DvergrDyes.Shaded(pixel, brightness, pixel.a), robe, Share));
		}

		/// <summary>
		/// Colors Haldor's texture for a robe - the plaid dyed unless it's Haldor's own, its frayed ends filled in for the
		/// Deep North, and his beard and eyebrows in its biome's color (see DvergrDyes.HairOf)
		/// </summary>
		/// <param name="own">The texture's pixels</param>
		/// <param name="robe">The robe</param>
		/// <returns>The new pixels</returns>
		internal static Color32[] Recolored(Color32[] own, Robe robe)
		{
			bool deepNorth = (robe.Biome == Heightmap.Biome.DeepNorth);
			Color? hair = DvergrDyes.HairOf(robe.Biome);
			bool[] tips = DvergrDyes.Rows(BeardTips);
			bool[] plaid = new bool[own.Length];
			for (int i = 0; i < own.Length; i++)
			{
				plaid[i] = (DvergrDyes.InBoxes(PlaidAreas, i) && !tips[i] && DvergrDyes.Value(own[i]) < MostValue);
			}
			Color32[] recolored = (Color32[])own.Clone();
			for (int i = 0; i < own.Length; i++)
			{
				if (plaid[i])
				{
					if (!robe.Haldors)
					{
						Color32 cloth = (deepNorth ? Solid(own, plaid, i) : own[i]);
						recolored[i] = Dyed(cloth, robe, (deepNorth ? DeepNorthShare : Share));
					}
				}
				else if (hair.HasValue && IsHair(own[i], i))
				{
					recolored[i] = DvergrDyes.Hair(own[i], hair.Value);
				}
			}
			return(recolored);
		}

		/// <summary>
		/// Gets the cloth at a pixel of the plaid with no frayed ends
		/// </summary>
		/// <param name="own">The texture's pixels</param>
		/// <param name="plaid">Whether each pixel is part of the plaid</param>
		/// <param name="index">The pixel's index</param>
		/// <returns>The pixel, or the nearest that's cloth when it's a hole or the black of a hem</returns>
		private static Color32 Solid(Color32[] own, bool[] plaid, int index)
		{
			if (IsCloth(own[index]))
			{
				return(own[index]);
			}
			Color32 cloth = own[DvergrDyes.Nearest(index % DvergrDyes.Size, index / DvergrDyes.Size, (int other) => plaid[other] && IsCloth(own[other]))];
			return(new Color32(cloth.r, cloth.g, cloth.b, 255));
		}

		/// <summary>
		/// Checks whether a pixel of the plaid is cloth, not a hole or the black of a frayed hem
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <returns>True when it is</returns>
		private static bool IsCloth(Color32 pixel)
		{
			return(!DvergrDyes.IsHole(pixel) && DvergrDyes.Value(pixel) >= LeastValue);
		}

		/// <summary>
		/// Checks whether a pixel outside the plaid is part of his beard or eyebrows
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="index">Its index</param>
		/// <returns>True when it is</returns>
		private static bool IsHair(Color32 pixel, int index)
		{
			DvergrTraderDress.ToHsv(pixel, out float _, out float saturation, out float _);
			return(saturation < MostHairSaturation && DvergrDyes.InBoxes(HairArea, index));
		}

		/// <summary>
		/// Dyes a pixel of the plaid, as bright as it was, to the robe's scale
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="robe">The robe</param>
		/// <param name="share">The share of the robe's color it takes, keeping the rest of its own</param>
		/// <returns>The pixel dyed</returns>
		private static Color32 Dyed(Color32 pixel, Robe robe, float share)
		{
			Color32 dyed = DvergrTraderDress.FromHsv(robe.Hue / 360f, robe.Saturation, Mathf.Clamp01(DvergrDyes.Value(pixel) * robe.Value), pixel.a);
			return(new Color32(Mix(pixel.r, dyed.r, share), Mix(pixel.g, dyed.g, share), Mix(pixel.b, dyed.b, share), pixel.a));
		}

		/// <summary>
		/// Mixes a color channel's own value with the robe's
		/// </summary>
		/// <param name="own">Its own value</param>
		/// <param name="dyed">The robe's</param>
		/// <param name="share">The share of the robe's</param>
		/// <returns>The mix</returns>
		private static byte Mix(byte own, byte dyed, float share)
		{
			return((byte)Mathf.RoundToInt(Mathf.Lerp(own, dyed, share)));
		}
	}
}
