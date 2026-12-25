using System;
using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Paints the game's Dvergr furniture and chests to match the Dvergr wood pieces, with dark wood and the teal metal of
	/// the Dvergr Wood Gate, or the Dvergr Town pieces, with tan wood and the Dvergr Town Gate's bronze (see
	/// DvergrProps.Prop.BothWoods)
	/// </summary>
	internal static class PropWoods
	{
		/// <summary>
		/// One of the game's materials with wood in it - its name, where the wood lies in its texture, as texture
		/// coordinates, the parts of that which aren't wood, and how bright the wood is on a prop's worn and broken
		/// looks next to its new one
		/// </summary>
		internal class Wood
		{
			public string Material;
			public Rect Area = new Rect(0f, 0f, 1f, 1f);
			public Rect[] Other = new Rect[0];
			public float Worn = 0.8f;
		}

		/// <summary>
		/// Where the crate's cargo lies in its texture - a patch reaching up into the wood, which the ends of the crate's
		/// braces are drawn from on both sides of it, and the wider part below
		/// </summary>
		internal static readonly Rect[] CrateCargo = { Rect.MinMaxRect(34f / 64f, 0f, 52f / 64f, 39f / 64f), Rect.MinMaxRect(28f / 64f, 0f, 1f, 29f / 64f) };

		/// <summary>
		/// The materials with wood - the bed's has its bedding beside the wood, the furniture's a lamp's glow, the chests'
		/// some leather and the crate's its cargo. The crate's worn material darkens the wood itself
		/// </summary>
		internal static readonly Wood[] Woods =
		{
			new Wood { Material = "FurnitureDvergr_mat", Other = new[] { Rect.MinMaxRect(0.84f, 0.84f, 1f, 1f) } },
			new Wood { Material = "FurnitureDvergrWorn_mat", Other = new[] { Rect.MinMaxRect(0.84f, 0.84f, 1f, 1f) } },
			new Wood { Material = "dvergrbed_mat", Area = Rect.MinMaxRect(0.45f, 0f, 1f, 0.38f) },
			new Wood { Material = "dvergrbedWorn_mat", Area = Rect.MinMaxRect(0.45f, 0f, 1f, 0.38f) },
			new Wood { Material = "dvergrchest_mat", Other = new[] { Rect.MinMaxRect(0.63f, 0.58f, 1f, 1f) } },
			new Wood { Material = "Crate_mat", Other = CrateCargo },
			new Wood { Material = "Crate_worn_mat", Other = CrateCargo, Worn = 1f },
			new Wood { Material = "woodwall_lowlod" },
			new Wood { Material = "woodpole" }
		};

		/// <summary>
		/// The materials that are metal
		/// </summary>
		private static readonly string[] metals = { "dvergr_metal_furnmiture", "dvergr_metal_furnmiture_worn", "dvergr_metal", "dvergr_copper" };

		/// <summary>
		/// The colors of the Dvergr wood pieces' planks and the Dvergr Town pieces', and the painted materials, by the
		/// game's material's name, the wood and whether it's worn
		/// </summary>
		private static Color darkWood;
		private static Color townWood;
		private static readonly Dictionary<string, Material> painted = new Dictionary<string, Material>();

		/// <summary>
		/// Takes the colors of the planks the props match
		/// </summary>
		/// <param name="dark">The pixels of the Dvergr wood pieces' plank</param>
		/// <param name="town">The pixels of the Dvergr Town pieces' plank</param>
		public static void Find(Color32[] dark, Color32[] town)
		{
			darkWood = PlankMaterial.Average(dark);
			townWood = PlankMaterial.Average(town);
		}

		/// <summary>
		/// Paints a prop's wood and metal - its inactive parts included
		/// </summary>
		/// <param name="prop">The prop</param>
		/// <param name="town">Whether it matches the Dvergr Town pieces rather than the Dvergr wood ones</param>
		/// <param name="before">Gets each changed renderer with its materials and mesh before, or null to keep none</param>
		public static void Dress(GameObject prop, bool town, List<DvergrSkin.Swapped> before)
		{
			WearNTear wear = prop.GetComponent<WearNTear>();
			HashSet<Material> metalsFound = new HashSet<Material>();
			foreach (MeshRenderer renderer in prop.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] materials = renderer.sharedMaterials;
				Material[] changed = null;
				for (int i = 0; i < materials.Length; i++)
				{
					if (materials[i] == null)
					{
						continue;
					}
					string name = materials[i].name;
					if (Array.IndexOf(metals, name) >= 0)
					{
						metalsFound.Add(materials[i]);
						continue;
					}
					Wood wood = Array.Find(Woods, entry => entry.Material == name);
					if (wood == null)
					{
						continue;
					}
					if (changed == null)
					{
						changed = (Material[])materials.Clone();
					}
					changed[i] = Paint(materials[i], wood, town, IsWorn(renderer.transform, wear));
				}
				if (changed != null)
				{
					before?.Add(new DvergrSkin.Swapped { Renderer = renderer, Materials = materials });
					renderer.sharedMaterials = changed;
				}
			}
			foreach (Material metal in metalsFound)
			{
				if (!town && GateBands.PaintedTeal != null)
				{
					InnerMetal.Recolor(prop, metal, GateBands.PaintedTeal[0], GateBands.PaintedTeal[1], before);
				}
				else if (town && GateBands.TownMetal != null)
				{
					DvergrSkin.Recolor(prop, GateBands.TownMetal, metal, before);
				}
			}
		}

		/// <summary>
		/// Checks whether a part shows only on a prop that's worn or broken
		/// </summary>
		/// <param name="part">The part</param>
		/// <param name="wear">The prop's wear, or null when it has none</param>
		/// <returns>True when it does</returns>
		private static bool IsWorn(Transform part, WearNTear wear)
		{
			if (wear == null || wear.m_new == null || part.IsChildOf(wear.m_new.transform))
			{
				return(false);
			}
			return((wear.m_worn != null && part.IsChildOf(wear.m_worn.transform)) || (wear.m_broken != null && part.IsChildOf(wear.m_broken.transform)));
		}

		/// <summary>
		/// Gets a material with its wood painted, making it the first time
		/// </summary>
		/// <param name="game">The game's material</param>
		/// <param name="wood">Where its wood is</param>
		/// <param name="town">Whether it's painted tan rather than dark</param>
		/// <param name="worn">Whether it's on a worn or broken look</param>
		/// <returns>The painted material</returns>
		private static Material Paint(Material game, Wood wood, bool town, bool worn)
		{
			string key = wood.Material + (town ? "_town" : "_dark") + (worn ? "_worn" : "");
			if (!painted.TryGetValue(key, out Material material) || material == null)
			{
				Color color = (town ? townWood : darkWood) * (worn ? wood.Worn : 1f);
				material = PlankMaterial.Painted(game, wood.Area, wood.Other, color, key);
				painted[key] = material;
			}
			return(material);
		}
	}
}
