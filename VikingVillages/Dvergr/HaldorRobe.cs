using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Gives a Dvergr in Haldor's model a hood, robe and cape of its own color, half of them keeping Haldor's brown and
	/// gray plaid (see PCDvergrLook) - as DvergrTraderDress does Hildir's dress
	/// </summary>
	/// <remarks>
	/// Haldor's body has one 128x128 texture, Haldor_d, with his skin, beard, boots, belt and gold beside the plaid. The
	/// areas below are given in pixels of it, counted from its top left
	/// </remarks>
	internal static class HaldorRobe
	{
		/// <summary>
		/// The name of Haldor's material
		/// </summary>
		private const string MaterialName = "Haldor_mat";

		/// <summary>
		/// The areas of the texture holding nothing but plaid, but for the pale strip of his eyes (see IsPlaid), as left,
		/// top, right and bottom, the right and bottom left out
		/// </summary>
		internal static readonly int[][] PlaidAreas = { new[] { 0, 86, 47, 128 }, new[] { 47, 108, 102, 128 }, new[] { 102, 64, 128, 128 } };

		/// <summary>
		/// The areas holding both plaid and the tips of his beard, whose pixels are pure gray
		/// </summary>
		internal static readonly int[][] BeardAreas = { new[] { 47, 86, 102, 108 }, new[] { 80, 70, 102, 86 } };

		/// <summary>
		/// How bright a pixel is at most, and how saturated at least beside the beard, to be plaid
		/// </summary>
		internal const float MostValue = 0.6f;
		internal const float LeastSaturation = 0.03f;

		/// <summary>
		/// The share of a robe's color each pixel takes, keeping the rest of its own, so the plaid still shows
		/// </summary>
		internal const float Share = 0.8f;

		/// <summary>
		/// A robe's color
		/// </summary>
		internal class Robe
		{
			/// <summary>
			/// Its name, for the log
			/// </summary>
			public string Name;

			/// <summary>
			/// How likely it is, against the others
			/// </summary>
			public float Weight;

			/// <summary>
			/// Whether it's Haldor's own, which keeps his texture as it is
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
		/// Every robe, Haldor's own first
		/// </summary>
		internal static readonly Robe[] Robes =
		{
			new Robe { Name = "plaid", Weight = 50f, Haldors = true },
			new Robe { Name = "blue", Weight = 10f, Hue = 215f, Saturation = 0.45f, Value = 1.05f },
			new Robe { Name = "green", Weight = 10f, Hue = 130f, Saturation = 0.35f, Value = 1f },
			new Robe { Name = "purple", Weight = 10f, Hue = 285f, Saturation = 0.35f, Value = 1f },
			new Robe { Name = "red", Weight = 10f, Hue = 5f, Saturation = 0.5f, Value = 1.05f },
			new Robe { Name = "ochre", Weight = 10f, Hue = 40f, Saturation = 0.5f, Value = 1.2f }
		};

		/// <summary>
		/// Puts a robe on Haldor's model, swapping his material on every renderer of the model for the robe's
		/// </summary>
		/// <param name="model">The copy of Haldor's model</param>
		/// <param name="index">The robe, by its place in Robes</param>
		public static void Apply(GameObject model, int index)
		{
			Robe robe = Robes[Mathf.Clamp(index, 0, Robes.Length - 1)];
			if (!robe.Haldors)
			{
				DvergrTraderDress.Swap(model, MaterialName, robe.Name, (Color32[] pixels, int width, int height) => RecolorPixels(pixels, width, height, robe));
			}
		}

		/// <summary>
		/// Picks a robe by a roll, each as likely as its weight against the others'
		/// </summary>
		/// <param name="roll">A number from 0 to 1</param>
		/// <returns>The robe, by its place in Robes</returns>
		internal static int Pick(float roll)
		{
			return(DvergrTraderDress.PickWeighted(System.Array.ConvertAll(Robes, (Robe robe) => robe.Weight), roll));
		}

		/// <summary>
		/// Recolors the plaid in a copy of Haldor's texture's pixels, read at any size - rows from the bottom, as Unity
		/// lays them out
		/// </summary>
		/// <param name="pixels">The pixels, recolored in place</param>
		/// <param name="width">The texture's width in pixels</param>
		/// <param name="height">The texture's height in pixels</param>
		/// <param name="robe">The robe</param>
		internal static void RecolorPixels(Color32[] pixels, int width, int height, Robe robe)
		{
			foreach (int[] area in PlaidAreas)
			{
				DvergrTraderDress.ForEachIn(area, width, height, (int index) => pixels[index] = Recolor(pixels[index], robe, false));
			}
			foreach (int[] area in BeardAreas)
			{
				DvergrTraderDress.ForEachIn(area, width, height, (int index) => pixels[index] = Recolor(pixels[index], robe, true));
			}
		}

		/// <summary>
		/// Recolors a pixel when it's part of the plaid, as bright as it was, to the robe's scale
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="robe">The robe</param>
		/// <param name="byBeard">Whether it's in an area that holds some of the beard too</param>
		/// <returns>The pixel, recolored or as it was</returns>
		internal static Color32 Recolor(Color32 pixel, Robe robe, bool byBeard)
		{
			if (!IsPlaid(pixel, byBeard))
			{
				return(pixel);
			}
			DvergrTraderDress.ToHsv(pixel, out float _, out float _, out float value);
			Color32 dyed = DvergrTraderDress.FromHsv(robe.Hue / 360f, robe.Saturation, Mathf.Clamp01(value * robe.Value), pixel.a);
			return(new Color32(Mix(pixel.r, dyed.r), Mix(pixel.g, dyed.g), Mix(pixel.b, dyed.b), pixel.a));
		}

		/// <summary>
		/// Checks whether a pixel is part of the plaid, not the pale strip of his eyes or his beard
		/// </summary>
		/// <param name="pixel">The pixel</param>
		/// <param name="byBeard">Whether it's in an area that holds some of the beard too</param>
		/// <returns>True when it is</returns>
		internal static bool IsPlaid(Color32 pixel, bool byBeard)
		{
			DvergrTraderDress.ToHsv(pixel, out float _, out float saturation, out float value);
			return(value < MostValue && (!byBeard || saturation >= LeastSaturation));
		}

		/// <summary>
		/// Mixes a color channel's own value with the robe's by Share
		/// </summary>
		/// <param name="own">Its own value</param>
		/// <param name="dyed">The robe's</param>
		/// <returns>The mix</returns>
		private static byte Mix(byte own, byte dyed)
		{
			return((byte)Mathf.RoundToInt(Mathf.Lerp(own, dyed, Share)));
		}
	}
}
