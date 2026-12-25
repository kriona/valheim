using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The Dvergr Wood spiral staircases' teal metal, with its patina over all of it. The game's patina has gaps that
	/// show the bronze under it, which look like the steps' wood, and the metal's shader moves its surface by up to a
	/// few centimeters depending on where it stands, more than the band stands out from the steps
	/// </summary>
	internal static class SpiralMetal
	{
		/// <summary>
		/// The staircases with the metal and its name on each - the Dvergr towns' corner stair, and the game's spiral
		/// staircase when worn
		/// </summary>
		private const string CornerPrefab = "dvergrtown_stair_corner_wood_left";
		private const string CornerMetal = "dvergr_metal";
		private const string SpiralPrefab = "piece_dvergr_spiralstair";
		private const string SpiralWornMetal = "dvergr_metal_furnmiture_worn";

		/// <summary>
		/// The shader's settings for how far the surface moves, in meters, and the texture whose bright parts get the patina
		/// </summary>
		private const string RippleDistance = "_RippleDistance";
		private const string PatinaTexture = "_MossTex";

		/// <summary>
		/// The brightness of the patina texture's bright parts, which the filled patina has all over
		/// </summary>
		private static readonly Color32 PatinaBright = new Color32(232, 232, 232, 255);

		/// <summary>
		/// The game's metals, each with its copy with the patina filled, and the texture the copies share
		/// </summary>
		private static readonly List<KeyValuePair<Material, Material>> filled = new List<KeyValuePair<Material, Material>>();
		private static Texture2D patina;

		/// <summary>
		/// Finds the metals and makes their copies the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Find(ZNetScene scene)
		{
			if (patina != null)
			{
				return;
			}
			patina = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			patina.name = "dvergr_patina";
			patina.SetPixels32(new[] { PatinaBright });
			patina.Apply();
			AddFilled(scene, CornerPrefab, CornerMetal);
			AddFilled(scene, SpiralPrefab, SpiralWornMetal);
		}

		/// <summary>
		/// Makes a metal's copy with its patina filled
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="prefabName">The name of a prefab drawn in the metal</param>
		/// <param name="metalName">The metal's name</param>
		private static void AddFilled(ZNetScene scene, string prefabName, string metalName)
		{
			Material game = DvergrPieces.FindMaterial(scene, prefabName, metalName);
			if (game == null)
			{
				Plugin.Log.LogWarning("A Dvergr Wood spiral staircase keeps the gaps in its teal - " + prefabName + " has no " + metalName);
				return;
			}
			Material copy = Still(game);
			copy.name = game.name + "_teal";
			copy.SetTexture(PatinaTexture, patina);
			filled.Add(new KeyValuePair<Material, Material>(game, copy));
		}

		/// <summary>
		/// Copies a metal so its surface stays still
		/// </summary>
		/// <param name="metal">The metal</param>
		/// <returns>The copy</returns>
		public static Material Still(Material metal)
		{
			Material copy = new Material(metal);
			copy.name = metal.name + "_still";
			copy.SetFloat(RippleDistance, 0f);
			return(copy);
		}

		/// <summary>
		/// Fills the patina of a Dvergr Wood spiral staircase's metal
		/// </summary>
		/// <param name="staircase">The staircase</param>
		/// <param name="before">Gets each changed renderer with its materials before, or null to keep none</param>
		public static void Fill(GameObject staircase, List<DvergrSkin.Swapped> before)
		{
			foreach (KeyValuePair<Material, Material> metal in filled)
			{
				DvergrSkin.Recolor(staircase, metal.Value, metal.Key, before);
			}
		}

		/// <summary>
		/// Fills the patina of a game prop's metal when it's the corner stair, leaving any other prop as it is
		/// </summary>
		/// <param name="prop">The prop</param>
		/// <param name="source">The name of the game's prefab</param>
		/// <param name="before">Gets each changed renderer with its materials before, or null to keep none</param>
		public static void FillProp(GameObject prop, string source, List<DvergrSkin.Swapped> before)
		{
			if (source == CornerPrefab)
			{
				Fill(prop, before);
			}
		}
	}
}
