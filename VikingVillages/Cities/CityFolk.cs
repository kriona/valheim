using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Who a city's vikings are - its Jarl, the first to come, an NPC viking when the city's anchor notes one more NPC
	/// viking than its NPCs, and the rest PC and NPC vikings spread evenly, as many NPC vikings as it notes - and the
	/// marks on them that show "(Jarl)", their profession or "(Townsfolk)" after their names (see NameMark)
	/// </summary>
	internal static class CityFolk
	{
		/// <summary>
		/// On a viking, that it's one of a city's, and that it's the city's Jarl
		/// </summary>
		public static readonly int TownsfolkKey = "kriona.VikingVillages.cityTownsfolk".GetStableHashCode();
		public static readonly int JarlKey = "kriona.VikingVillages.cityJarl".GetStableHashCode();

		/// <summary>
		/// The colors of the marks after a city's vikings' names - the Jarl's, the Watch's, the Merchant's, the yellow of
		/// a wandering merchant's, and everyone else's
		/// </summary>
		internal const string JarlColor = "#FF66CC";
		internal const string WatchColor = "#FFFFFF";
		internal const string MerchantColor = "#FFD700";
		internal const string FolkColor = "#33CCFF";

		/// <summary>
		/// Gets the mark shown after a city's viking's name - "(Jarl)" after the Jarl's in JarlColor, always, and once
		/// the local player has met it, its profession, like "(Smith)", in WatchColor for the Watch, MerchantColor for the
		/// Merchant and FolkColor for the rest. Before that, "(Townsfolk)" after an NPC viking's in FolkColor, and nothing
		/// after a PC viking's
		/// </summary>
		/// <param name="jarl">Whether it's the city's Jarl</param>
		/// <param name="townsfolk">Whether it's one of a city's vikings</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <param name="met">Whether the local player has met it, or is in debug mode</param>
		/// <param name="profession">Its profession</param>
		/// <returns>The mark, as rich text, or "" for none</returns>
		internal static string NameMark(bool jarl, bool townsfolk, bool npc, bool met, CityProfessions.Profession profession)
		{
			if (jarl)
			{
				return(Colored("(Jarl)", JarlColor));
			}
			if (!townsfolk)
			{
				return("");
			}
			if (met && profession != CityProfessions.Profession.None)
			{
				return(Colored("(" + CityProfessions.Name(profession) + ")", ProfessionColor(profession)));
			}
			return(npc ? Colored("(Townsfolk)", FolkColor) : "");
		}

		/// <summary>
		/// Gets the color of a profession's mark - WatchColor for the Watch, MerchantColor for the Merchant and FolkColor
		/// for the rest
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The color</returns>
		private static string ProfessionColor(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Watch:
					return(WatchColor);
				case CityProfessions.Profession.Merchant:
					return(MerchantColor);
				default:
					return(FolkColor);
			}
		}

		/// <summary>
		/// Wraps a mark in a color
		/// </summary>
		/// <param name="mark">The mark</param>
		/// <param name="color">The color</param>
		/// <returns>The mark as rich text</returns>
		private static string Colored(string mark, string color)
		{
			return("<color=" + color + ">" + mark + "</color>");
		}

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
		/// <param name="allowed">Which professions it may take, or null for any</param>
		public static void Mark(ZDO zdo, bool jarl, List<ZDO> vikings, bool replacing, System.Predicate<CityProfessions.Profession> allowed = null)
		{
			zdo.Set(TownsfolkKey, true);
			if (jarl)
			{
				zdo.Set(JarlKey, true);
			}
			if (CityProfessions.Of(zdo) == CityProfessions.Profession.None)
			{
				CityProfessions.Profession profession = CityProfessions.Assign(zdo, jarl, vikings, replacing, allowed);
				Plugin.Log.LogInfo("City: a new " + (zdo.GetPrefab() == VikingCore.NPCPrefabHash ? "NPC" : "PC") + " viking became " + CityProfessions.NameWithArticle(profession) +((profession == CityProfessions.Profession.Watch) ? " on the " + CityProfessions.ShiftOf(zdo) + " shift" : ""));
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
