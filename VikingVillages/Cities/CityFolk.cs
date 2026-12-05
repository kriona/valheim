using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Who a city's vikings are - its Jarl, the first to come, an NPC viking when the city's anchor notes one more NPC
	/// viking than its NPCs, and the rest PC and NPC vikings spread evenly, as many NPC vikings as it notes - and the
	/// marks on them that show "(Townsfolk)" and "(Jarl)" after their names
	/// </summary>
	internal static class CityFolk
	{
		/// <summary>
		/// On a viking, that it's one of a city's, and that it's the city's Jarl
		/// </summary>
		public static readonly int TownsfolkKey = "kriona.VikingVillages.cityTownsfolk".GetStableHashCode();
		public static readonly int JarlKey = "kriona.VikingVillages.cityJarl".GetStableHashCode();

		/// <summary>
		/// Picks the kind of a city's next new viking, and whether it's the Jarl
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <param name="jarl">Set to whether it's the Jarl</param>
		/// <returns>Its prefab's hash</returns>
		public static int KindFor(Village village, List<ZDO> vikings, out bool jarl)
		{
			int wanted = village.Zdo.GetInt(CityAnchor.NPCsKey, CityBuilder.NPCs);
			bool npcJarl = (wanted > CityBuilder.NPCs);
			ZDO current = vikings.Find((ZDO other) => other.GetBool(JarlKey));
			jarl = (current == null);
			if (jarl)
			{
				return(npcJarl ? VikingCore.NPCPrefabHash : VikingCore.PCPrefabHash);
			}
			int npcs = vikings.FindAll((ZDO other) => other.GetPrefab() == VikingCore.NPCPrefabHash && !other.GetBool(JarlKey)).Count;
			int others = vikings.Count - 1;
			return(NextIsNPC(others, npcs, CityBuilder.NPCs, CityBuilder.Population - 1) ? VikingCore.NPCPrefabHash : VikingCore.PCPrefabHash);
		}

		/// <summary>
		/// Works out whether a city's next new viking besides its Jarl is an NPC viking - its NPC vikings spread evenly
		/// through the rest, as many as wanted
		/// </summary>
		/// <param name="vikings">How many vikings besides the Jarl the city has</param>
		/// <param name="npcs">How many of them are NPC vikings</param>
		/// <param name="wanted">How many of them are to be NPC vikings</param>
		/// <param name="total">How many vikings besides the Jarl the city has in all</param>
		/// <returns>True when it's an NPC viking</returns>
		internal static bool NextIsNPC(int vikings, int npcs, int wanted, int total)
		{
			return(npcs < wanted && npcs * total <= vikings * wanted);
		}

		/// <summary>
		/// Marks a new viking as one of a city's, and as its Jarl, and gives it its profession (see CityProfessions)
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="jarl">Whether it's the Jarl</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <param name="replacing">Whether it's replacing one who died, rather than one of the city's first</param>
		public static void Mark(ZDO zdo, bool jarl, List<ZDO> vikings, bool replacing)
		{
			zdo.Set(TownsfolkKey, true);
			if (jarl)
			{
				zdo.Set(JarlKey, true);
			}
			if (CityProfessions.Of(zdo) == CityProfessions.Profession.None)
			{
				CityProfessions.Profession profession = CityProfessions.Assign(zdo, jarl, vikings, replacing);
				Plugin.Log.LogInfo("City: a new " + (zdo.GetPrefab() == VikingCore.NPCPrefabHash ? "NPC" : "PC") + " viking became a " + CityProfessions.Name(profession) + ((profession == CityProfessions.Profession.Watch) ? " on the " + CityProfessions.ShiftOf(zdo) + " shift" : ""));
			}
		}

		/// <summary>
		/// Checks whether a viking is one of a city's
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsTownsfolk(ZDO zdo)
		{
			return(zdo != null && zdo.GetBool(TownsfolkKey));
		}

		/// <summary>
		/// Checks whether a viking is a city's Jarl
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsJarl(ZDO zdo)
		{
			return(zdo != null && zdo.GetBool(JarlKey));
		}
	}
}
