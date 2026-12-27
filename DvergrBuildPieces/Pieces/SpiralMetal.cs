using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The Dvergr Wood spiral staircases' teal metal, with its patina over all of it. The game's patina has gaps that
	/// show the bronze under it, which look like the steps' wood, and lies only on faces that look upward, leaving the
	/// undersides bronze. The metal's shader also moves its surface by up to a few centimeters depending on where it
	/// stands, more than the band stands out from the steps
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
		/// The shader's setting for how far upward a face has to look to get the patina, as the height of its normal from
		/// -1 to 1, and a value below them all, so faces looking down get it too
		/// </summary>
		private const string PatinaFacing = "_MossNormal";
		private const float AnyFacing = -2f;

		/// <summary>
		/// The brightness of the filled patina where it's darkest and brightest, out of 255 - both as bright as the parts of
		/// the game's texture that get the patina, so its marks leave no gaps
		/// </summary>
		private const byte PatinaLeast = 204;
		private const byte PatinaMost = 250;

		/// <summary>
		/// One of the game's metals, its copy with the patina filled, and that copy's darker shade for between the band's
		/// rims (see InnerMetal)
		/// </summary>
		private struct Filled
		{
			public Material Game;
			public Material Rims;
			public Material Inner;
		}

		/// <summary>
		/// The game's metals with their copies, and the filled patina the copies share
		/// </summary>
		private static readonly List<Filled> filled = new List<Filled>();
		private static Texture2D patina;

		/// <summary>
		/// Finds the metals and makes their copies the first time
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		public static void Find(ZNetScene scene)
		{
			if (filled.Count > 0)
			{
				return;
			}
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
			if (patina == null)
			{
				patina = MetalMarks.Make(game, "dvergr_patina", PatinaLeast, PatinaMost, out float _);
			}
			copy.SetTexture(PatinaTexture, patina);
			// The game stretches its patina over several staircases, which would leave no marks to see on one
			copy.SetTextureScale(PatinaTexture, copy.mainTextureScale);
			copy.SetFloat(PatinaFacing, AnyFacing);
			filled.Add(new Filled { Game = game, Rims = copy, Inner = InnerMetal.Darker(copy) });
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
		/// Fills the patina of a Dvergr Wood spiral staircase's metal, darker between the band's rims
		/// </summary>
		/// <param name="staircase">The staircase</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void Fill(GameObject staircase, List<DvergrSkin.Swapped> before)
		{
			foreach (Filled metal in filled)
			{
				InnerMetal.Recolor(staircase, metal.Game, metal.Rims, metal.Inner, before);
			}
		}

		/// <summary>
		/// Draws a piece's icon, a Dvergr Wood spiral staircase's metal in the Dvergr Wood Gate's painted teal, and a Dvergr
		/// Town prop's in the bronze of the Dvergr Town Gate's icon, since their own come out nearly black without the
		/// surroundings they reflect in game
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="piece">The piece's copy</param>
		/// <param name="mirrored">Whether it's drawn as the mirror image (see DvergrProps.DrawIcon)</param>
		/// <returns>The icon, or null when it couldn't be drawn</returns>
		public static Sprite DrawIcon(ZNetScene scene, GameObject piece, bool mirrored)
		{
			List<DvergrSkin.Swapped> before = new List<DvergrSkin.Swapped>();
			Material[] painted = GateBands.PaintedTeal;
			if (painted != null)
			{
				foreach (Filled metal in filled)
				{
					DvergrSkin.Recolor(piece, painted[0], metal.Rims, before);
					DvergrSkin.Recolor(piece, painted[1], metal.Inner, before);
				}
			}
			if (GateBands.TownMetal != null)
			{
				DvergrSkin.Recolor(piece, GateBands.TownIconMetal, GateBands.TownMetal, before);
			}
			Sprite icon = DvergrProps.DrawIcon(scene, piece, mirrored);
			DvergrSkin.Restore(before);
			return(icon);
		}

		/// <summary>
		/// Fills the patina of a game prop's metal when it's the corner stair, leaving any other prop as it is
		/// </summary>
		/// <param name="prop">The prop</param>
		/// <param name="source">The name of the game's prefab</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void FillProp(GameObject prop, string source, List<DvergrSkin.Swapped> before)
		{
			if (source == CornerPrefab)
			{
				Fill(prop, before);
			}
		}
	}
}
