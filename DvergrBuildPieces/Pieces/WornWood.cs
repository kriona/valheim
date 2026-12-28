using System.Collections.Generic;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The weathered gray the Dvergr wood pieces' dark wood takes on their worn and broken looks. The wood is the game's
	/// worn Dvergr wood, which has no more worn version in the game
	/// </summary>
	internal static class WornWood
	{
		/// <summary>
		/// The weathered copies, by the dark wood each is of
		/// </summary>
		private static readonly Dictionary<Material, Material> weathered = new Dictionary<Material, Material>();

		/// <summary>
		/// Makes the weathered copy of a dark wood
		/// </summary>
		/// <param name="wood">The wood</param>
		public static void Add(Material wood)
		{
			Material copy = PlankMaterial.Weathered(wood);
			if (copy != wood)
			{
				weathered[wood] = copy;
			}
		}

		/// <summary>
		/// Checks whether a piece turns gray as it wears - one in the dark wood, and not one of the furniture, whose worn
		/// look PropWoods paints
		/// </summary>
		/// <param name="kind">The piece</param>
		/// <returns>True when it does</returns>
		internal static bool IsShownOn(DvergrPieces.Kind kind)
		{
			return(!kind.Town && !kind.Wood && kind.Group != DvergrPieces.TanGroup && (kind.Prop == null || !kind.Prop.BothWoods));
		}

		/// <summary>
		/// Swaps the dark wood on a piece's worn and broken looks for its weathered copy, leaving a look that's its new one
		/// too as it is
		/// </summary>
		/// <param name="gameObject">The piece, already in the dark wood</param>
		/// <param name="before">Gets each changed renderer with its materials before, or null to keep none</param>
		public static void Show(GameObject gameObject, List<DvergrSkin.Swapped> before)
		{
			WearNTear wear = gameObject.GetComponent<WearNTear>();
			if (wear == null)
			{
				return;
			}
			foreach (GameObject look in new GameObject[] { wear.m_worn, wear.m_broken })
			{
				if (look == null || look == wear.m_new)
				{
					continue;
				}
				foreach (KeyValuePair<Material, Material> wood in weathered)
				{
					DvergrSkin.Recolor(look, wood.Value, wood.Key, before);
				}
			}
		}
	}
}
