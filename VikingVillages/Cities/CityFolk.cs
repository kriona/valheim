using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Who a city's vikings are - its Jarl, the first to come, an NPC viking when the city's anchor notes one more NPC
	/// viking than its NPCs, and the rest PC and NPC vikings spread evenly, as many NPC vikings as it notes, each
	/// replaced as it dies by one of the profession and kind the city most needs (see Next) - and the marks on them that show
	/// "(Jarl)", their profession or "(Townsfolk)" after their names (see NameMark)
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
		/// Picks the kind and profession of a city's next new viking (see Next)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <param name="allowed">Which professions it may take, given each one's kind, or null for any</param>
		/// <param name="profession">Set to its profession</param>
		/// <returns>Its prefab's hash</returns>
		public static int KindFor(Village village, List<ZDO> vikings, System.Func<CityProfessions.Profession, bool, bool> allowed, out CityProfessions.Profession profession)
		{
			(CityProfessions.Profession Profession, bool NPC) next = Next(CityKind.Of(village), CityProfessions.FilledIn(village, vikings), StartsWithNPCJarl(village), village.Zdo.GetBool(VillageRespawn.PopulatedKey), allowed);
			profession = next.Profession;
			return(next.NPC ? VikingCore.NPCPrefabHash : VikingCore.PCPrefabHash);
		}

		/// <summary>
		/// Checks whether the Jarl a city was given as it was built is an NPC viking (see CityAnchor.NPCsKey)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>True when it is</returns>
		public static bool StartsWithNPCJarl(Village village)
		{
			int npcs = CityKind.Of(village).NPCs;
			return(village.Zdo.GetInt(CityAnchor.NPCsKey, npcs) > npcs);
		}

		/// <summary>
		/// Works out the profession and kind of a city's next new viking - the Jarl when it has none, then for one
		/// replacing one who died the profession most needed, PC or NPC (see CityProfessions.MostNeeded), and for one of
		/// the city's first the kind that spreads its NPC vikings evenly (see NextIsNPC) and the profession of that kind
		/// furthest short (see CityProfessions.Pick)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="filled">The profession and kind of each of the city's vikings</param>
		/// <param name="npcJarl">Whether the city's Jarl is to be an NPC viking</param>
		/// <param name="replacing">Whether it's replacing one who died, rather than one of the city's first</param>
		/// <param name="allowed">Which professions one replacing one who died may take, given each one's kind, or null for
		/// any</param>
		/// <returns>Its profession and whether it's an NPC viking</returns>
		internal static (CityProfessions.Profession Profession, bool NPC) Next(CityKind city, List<(CityProfessions.Profession Profession, bool NPC)> filled, bool npcJarl, bool replacing, System.Func<CityProfessions.Profession, bool, bool> allowed)
		{
			List<(CityProfessions.Profession Profession, bool NPC)> others = filled.FindAll(((CityProfessions.Profession Profession, bool NPC) one) => one.Profession != CityProfessions.Profession.Jarl);
			if (others.Count == filled.Count)
			{
				return((CityProfessions.Profession.Jarl, npcJarl));
			}
			if (replacing && CityProfessions.MostNeeded(city, others, allowed, out CityProfessions.Slot needed))
			{
				return((needed.Profession, needed.NPC));
			}
			int npcs = others.FindAll(((CityProfessions.Profession Profession, bool NPC) one) => one.NPC).Count;
			bool npc = NextIsNPC(others.Count, npcs, city.NPCs, city.Population - 1);
			return((ProfessionFor(city, others, npc), npc));
		}

		/// <summary>
		/// Picks the profession of a city's viking of a kind (see CityProfessions.Pick)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="filled">The profession and kind of each of the city's other vikings</param>
		/// <param name="npc">Whether it's an NPC viking</param>
		/// <returns>The profession</returns>
		private static CityProfessions.Profession ProfessionFor(CityKind city, List<(CityProfessions.Profession Profession, bool NPC)> filled, bool npc)
		{
			List<CityProfessions.Profession> taken = filled.FindAll(((CityProfessions.Profession Profession, bool NPC) one) => one.NPC == npc).ConvertAll(((CityProfessions.Profession Profession, bool NPC) one) => one.Profession);
			return(CityProfessions.Pick(city, npc, taken));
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
		/// Marks a new viking as one of a city's, and as its Jarl, and gives it its profession (see CityProfessions) - for
		/// one coming back to the city, only when it had none
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="profession">The profession picked for it (see KindFor), or None for one coming back</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		public static void Mark(Village village, ZDO zdo, CityProfessions.Profession profession, List<ZDO> vikings)
		{
			zdo.Set(TownsfolkKey, true);
			if (profession == CityProfessions.Profession.Jarl)
			{
				zdo.Set(JarlKey, true);
			}
			if (CityProfessions.Of(zdo) == CityProfessions.Profession.None)
			{
				bool npc = VikingCore.IsNPCPrefab(zdo.GetPrefab());
				if (profession == CityProfessions.Profession.None)
				{
					profession = ProfessionFor(CityKind.Of(village), CityProfessions.FilledIn(village, vikings), npc);
				}
				CityProfessions.Assign(village, zdo, profession, vikings);
				Plugin.Log.LogInfo("City: a new " + (npc ? "NPC" : "PC") + " viking became " + CityProfessions.NameWithArticle(profession) +((profession == CityProfessions.Profession.Watch) ? " on the " + CityProfessions.ShiftOf(zdo) + " shift" : ""));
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
