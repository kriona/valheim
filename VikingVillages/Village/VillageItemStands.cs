using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The item and armor stands of a village or city that are the Vikings' own - one no player built, standing in a
	/// village - whose items players can't take off, and on which they can't hang their own, which they couldn't take
	/// back (see VillageItemStandsPatches and VillageArmorStandsPatches)
	/// </summary>
	internal static class VillageItemStands
	{
		/// <summary>
		/// What a player is told on trying to take an item off a Vikings' item or armor stand or hang one on it
		/// </summary>
		internal const string Refused = "This belongs to the Vikings";

		/// <summary>
		/// Checks whether an item stand is the Vikings' own - no player built it, and it stands in a village or city
		/// </summary>
		/// <param name="stand">The item stand</param>
		/// <returns>True when it is</returns>
		public static bool IsVikings(ItemStand stand)
		{
			return(stand != null && IsVikings(stand.m_nview));
		}

		/// <summary>
		/// Checks whether an armor stand is the Vikings' own - no player built it, and it stands in a village or city
		/// </summary>
		/// <param name="stand">The armor stand</param>
		/// <returns>True when it is</returns>
		public static bool IsVikings(ArmorStand stand)
		{
			return(stand != null && IsVikings(stand.m_nview));
		}

		/// <summary>
		/// Checks whether a stand is the Vikings' own - no player built it, and it stands in a village or city
		/// </summary>
		/// <param name="nview">The stand's net view</param>
		/// <returns>True when it is</returns>
		private static bool IsVikings(ZNetView nview)
		{
			if (nview == null || !nview.IsValid() || VillageChestUse.PlayerBuilt(nview))
			{
				return(false);
			}
			return(Village.Find(nview.transform.position) != null);
		}

		/// <summary>
		/// Takes the line offering to take the item off out of a Vikings' item stand's hover text, or the line offering to
		/// hang one from an empty one's, leaving its name, what it holds, and the line for turning the item
		/// </summary>
		/// <param name="text">The stand's hover text, its first line its name</param>
		/// <returns>The text without the line</returns>
		internal static string WithoutOffer(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return(text);
			}
			string[] lines = text.Split('\n');
			if (lines.Length < 2)
			{
				return(text);
			}
			List<string> kept = new List<string>(lines);
			kept.RemoveAt(1);
			return(string.Join("\n", kept));
		}
	}
}
