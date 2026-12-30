using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts the colors of the Deep North's Dvergr, the Ashlands' mages and the PC Dvergr rogues on the game's Dvergr suits
	/// (see DvergrDyes), which it only has for the Mistlands and the Ashlands' rogues. Each color's texture is made once and shared by
	/// everyone wearing it
	/// </summary>
	internal static class DvergrSuits
	{
		/// <summary>
		/// The child of a piece of a Dvergr's gear that it wears
		/// </summary>
		internal const string SkinChild = "attach_skin";

		/// <summary>
		/// The names of the materials of the Mistlands' suits, by kind of mage (see PCDvergrMage.Key), the rogue's first
		/// </summary>
		private static readonly string[] SuitMaterials = { "dvergerArbalest_mat", "dvergermage_mat", "DvergerMageICe_mat", "DvergerMageSupport_mat" };

		/// <summary>
		/// The name of the material of the Ashlands' rogue's suit
		/// </summary>
		private const string AshlandsRogueMaterial = "RangerAshlands_mat";

		/// <summary>
		/// The name of the material of a Mistlands Dvergr's skin and gray hair
		/// </summary>
		private const string BodyMaterial = "DvergerBody";

		/// <summary>
		/// Dyes a Mistlands suit a PC Dvergr of the Deep North wears
		/// </summary>
		/// <param name="worn">The suit, on the Dvergr</param>
		/// <param name="kind">Its kind of mage, None for a rogue (see PCDvergrMage.Key)</param>
		/// <param name="color">The color, by its place in DvergrDyes.Dyes</param>
		public static void DyeDeepNorth(GameObject worn, int kind, int color)
		{
			DvergrDyes.Dye dye = DvergrDyes.Dyes[Mathf.Clamp(color, 0, DvergrDyes.Dyes.Length - 1)];
			Recolor(worn, SuitMaterials[kind], dye.Name, (Color32[] own) =>
			{
				Color32[] fire = ReadSuit(FindSuit(PCDvergrMage.Fire));
				Color32[] ice = ReadSuit(FindSuit(PCDvergrMage.Ice));
				return((fire != null && ice != null) ? DvergrDyes.DeepNorth(kind, own, fire, ice, dye) : null);
			});
		}

		/// <summary>
		/// Dyes the suit of a PC Dvergr rogue of the Mistlands or the Ashlands in a muted color of Haldor's robes, unless it
		/// wears the game's own
		/// </summary>
		/// <param name="worn">The suit, on the Dvergr</param>
		/// <param name="biome">The biome it's from</param>
		/// <param name="color">The color (see DvergrDyes.PickMuted)</param>
		public static void DyeRogue(GameObject worn, Heightmap.Biome biome, int color)
		{
			HaldorRobe.Robe[] robes = HaldorRobe.RoguesOf(biome);
			if (color <= 0 || color > robes.Length)
			{
				return;
			}
			HaldorRobe.Robe robe = robes[color - 1];
			string material = ((biome == Heightmap.Biome.AshLands) ? AshlandsRogueMaterial : SuitMaterials[PCDvergrMage.None]);
			// The Deep North dyes the same material its own blue, so the name has to differ
			Recolor(worn, material, "muted " + robe.Name, (Color32[] own) =>
			{
				Color32[] fire = ReadSuit(FindSuit(PCDvergrMage.Fire));
				return((fire != null) ? DvergrDyes.Muted(own, fire, robe) : null);
			});
		}

		/// <summary>
		/// Dyes the gray on a PC Dvergr's body in its biome's color - its eyebrows, and the Mistlands' hair and beard one
		/// from the Deep North wears. The Ashlands' own hair and beard are red already
		/// </summary>
		/// <param name="model">The Dvergr's model, with its hair on</param>
		/// <param name="biome">The biome it's from</param>
		/// <param name="color">The color</param>
		public static void DyeHair(GameObject model, Heightmap.Biome biome, Color color)
		{
			Recolor(model, BodyMaterial, biome + " hair", (Color32[] body) => DvergrDyes.DyedHair(body, color));
		}

		/// <summary>
		/// Turns a copy of the ice mage's suit yellow for the Ashlands
		/// </summary>
		/// <param name="copy">The copy of the suit's item</param>
		/// <param name="support">The support mage's suit's item</param>
		public static void Yellow(GameObject copy, GameObject support)
		{
			Recolor(copy, SuitMaterials[PCDvergrMage.Ice], "yellow", (Color32[] ice) =>
			{
				Color32[] yellow = ReadSuit(support);
				return((yellow != null) ? DvergrDyes.Yellow(yellow, ice) : null);
			});
		}

		/// <summary>
		/// Turns a copy of the support mage's suit orange for the Ashlands
		/// </summary>
		/// <param name="copy">The copy of the suit's item</param>
		/// <param name="ice">The ice mage's suit's item</param>
		public static void Orange(GameObject copy, GameObject ice)
		{
			Recolor(copy, SuitMaterials[PCDvergrMage.Support], "orange", (Color32[] support) =>
			{
				Color32[] blue = ReadSuit(ice);
				return((blue != null) ? DvergrDyes.Orange(support, blue) : null);
			});
		}

		/// <summary>
		/// Swaps a material on everything under an object for a recolored copy
		/// </summary>
		/// <param name="worn">The object</param>
		/// <param name="material">The game's material's name</param>
		/// <param name="color">The color's name</param>
		/// <param name="recolor">Gets the new pixels from the material's own, both listed from the top left, or null to keep
		/// them</param>
		internal static void Recolor(GameObject worn, string material, string color, System.Func<Color32[], Color32[]> recolor)
		{
			DvergrTraderDress.Swap(worn, material, color, (Color32[] pixels, int width, int height) =>
			{
				Color32[] made = ((width == DvergrDyes.Size && height == DvergrDyes.Size) ? recolor(DvergrDyes.Flipped(pixels)) : null);
				if (made == null)
				{
					Plugin.Log.LogWarning("Couldn't make " + material + " " + color + " - it keeps its own color");
					return;
				}
				DvergrDyes.Flipped(made).CopyTo(pixels, 0);
			});
		}

		/// <summary>
		/// Finds the Mistlands suit of a kind of mage
		/// </summary>
		/// <param name="kind">The kind</param>
		/// <returns>The suit's item, or null</returns>
		private static GameObject FindSuit(int kind)
		{
			return((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(PCDvergrMage.MistlandsSuit(kind)) : null);
		}

		/// <summary>
		/// Reads the pixels of a suit's texture
		/// </summary>
		/// <param name="suit">The suit's item, or null</param>
		/// <returns>The pixels, listed from the top left, or null when they couldn't be read</returns>
		private static Color32[] ReadSuit(GameObject suit)
		{
			Transform skin = ((suit != null) ? suit.transform.Find(SkinChild) : null);
			Renderer renderer = ((skin != null) ? skin.GetComponentInChildren<Renderer>(true) : null);
			Color32[] pixels = ((renderer != null && renderer.sharedMaterial != null) ? DvergrTraderDress.Read(renderer.sharedMaterial.GetTexture(DvergrTraderDress.MainTexture)) : null);
			return((pixels != null && pixels.Length == DvergrDyes.Size * DvergrDyes.Size) ? DvergrDyes.Flipped(pixels) : null);
		}
	}
}
