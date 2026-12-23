using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The marriages of a city's vikings (see CITIES.md's Marriage) - the Jarl, Baker, Brewer, Chef, Merchant, Smith and
	/// Weaver are married, each to one of the marriage candidates - an Adventurer, NPC Forager, Farmer, Farm Guard,
	/// Hunter or the Maintenance Worker, though never the Jarl to a Farmer - who moves into their house. A viking is married as it moves in - to a
	/// newcomer of the other side arriving with it, when another of the city's dead is waiting to be replaced (see
	/// VillageRespawn.TryRespawn), or else to one of the other side waiting for a spouse, picked at random. As a city gets
	/// its first vikings, its Jarl waits for one of the profession picked for their spouse (see PickJarlSpouse), and the
	/// couples an Arendelle starts with wait for each other (see ArendelleFolk)
	/// </summary>
	internal static class CityMarriage
	{
		/// <summary>
		/// On a city's anchor, the profession picked for the spouse of the Jarl it starts with (see PickJarlSpouse)
		/// </summary>
		public static readonly int JarlSpouseKey = "kriona.VikingVillages.cityJarlSpouse".GetStableHashCode();

		/// <summary>
		/// On a city viking, the link to its spouse
		/// </summary>
		public static readonly ZdoLink Spouse = new ZdoLink("kriona.VikingVillages.citySpouse");

		/// <summary>
		/// Checks whether a profession is always married
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>True when it is</returns>
		internal static bool IsMarried(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Jarl:
				case CityProfessions.Profession.Baker:
				case CityProfessions.Profession.Brewer:
				case CityProfessions.Profession.Chef:
				case CityProfessions.Profession.Merchant:
				case CityProfessions.Profession.Smith:
				case CityProfessions.Profession.Weaver:
					return(true);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a viking of a profession can be married to one of the married professions
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="npc">Whether the viking is an NPC viking, since only NPC Foragers can</param>
		/// <returns>True when it can</returns>
		internal static bool IsCandidate(CityProfessions.Profession profession, bool npc)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Adventurer:
				case CityProfessions.Profession.Farmer:
				case CityProfessions.Profession.FarmGuard:
				case CityProfessions.Profession.Hunter:
				case CityProfessions.Profession.MaintenanceWorker:
					return(true);
				case CityProfessions.Profession.Forager:
					return(npc);
				default:
					return(false);
			}
		}

		/// <summary>
		/// Checks whether a married profession can be married to a candidate's - any but the Jarl to a Farmer, who works
		/// the farms all day and can't spend one with a Dvergr envoy as the Jarl's spouse does
		/// </summary>
		/// <param name="married">The married profession</param>
		/// <param name="candidate">The candidate's profession</param>
		/// <returns>True when it can</returns>
		internal static bool Matches(CityProfessions.Profession married, CityProfessions.Profession candidate)
		{
			return(married != CityProfessions.Profession.Jarl || candidate != CityProfessions.Profession.Farmer);
		}

		/// <summary>
		/// Checks whether two vikings' professions can be married to each other - one of a married profession and the
		/// other a candidate (see Matches)
		/// </summary>
		/// <param name="profession">One's profession</param>
		/// <param name="npc">Whether that one is an NPC viking</param>
		/// <param name="other">The other's profession</param>
		/// <param name="otherNPC">Whether the other is an NPC viking</param>
		/// <returns>True when they can</returns>
		internal static bool CanWed(CityProfessions.Profession profession, bool npc, CityProfessions.Profession other, bool otherNPC)
		{
			if (IsMarried(profession))
			{
				return(IsCandidate(other, otherNPC) && Matches(profession, other));
			}
			return(IsCandidate(profession, npc) && IsMarried(other) && Matches(other, profession));
		}

		/// <summary>
		/// Picks the profession of the spouse of the Jarl a city starts with, among those the Jarl can marry (see CanWed),
		/// each as likely however many of it the city has
		/// </summary>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The profession</returns>
		internal static CityProfessions.Profession PickJarlSpouse(System.Func<int, int> pick)
		{
			// The Jarl's own kind makes no difference to whom they can marry
			CityProfessions.Slot[] matches = System.Array.FindAll(CityProfessions.Slots, (CityProfessions.Slot slot) => CanWed(CityProfessions.Profession.Jarl, false, slot.Profession, slot.NPC));
			return(matches[pick(matches.Length)].Profession);
		}

		/// <summary>
		/// Picks who a new viking marries among those waiting - a married profession marries a candidate and a candidate a
		/// married profession, neither married yet (see CanWed). While the Jarl waits for a spouse of the profession picked
		/// for them, the first of it to come marries the Jarl, whoever else is waiting, and no one else does
		/// </summary>
		/// <param name="profession">The new viking's profession</param>
		/// <param name="npc">Whether the new viking is an NPC viking</param>
		/// <param name="others">The others, as each one's profession, whether it's an NPC viking, and whether it's
		/// already married</param>
		/// <param name="jarlSpouse">The profession the Jarl waits for (see JarlWaitsFor), or None for any</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The index of the one it marries, or -1 for none</returns>
		internal static int PickSpouse(CityProfessions.Profession profession, bool npc, List<(CityProfessions.Profession Profession, bool NPC, bool Wed)> others, CityProfessions.Profession jarlSpouse, System.Func<int, int> pick)
		{
			bool held = (jarlSpouse != CityProfessions.Profession.None);
			List<int> waiting = new List<int>();
			for (int i = 0; i < others.Count; i++)
			{
				if (others[i].Wed || !CanWed(profession, npc, others[i].Profession, others[i].NPC))
				{
					continue;
				}
				if (held && others[i].Profession == CityProfessions.Profession.Jarl)
				{
					if (profession == jarlSpouse)
					{
						return(i);
					}
					continue;
				}
				if (held && profession == CityProfessions.Profession.Jarl && others[i].Profession != jarlSpouse)
				{
					continue;
				}
				waiting.Add(i);
			}
			return((waiting.Count > 0) ? waiting[pick(waiting.Count)] : -1);
		}

		/// <summary>
		/// Gets the profession a city's Jarl waits for a spouse of - the one picked for them, while the city's first
		/// vikings are still coming
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The profession, or None when the Jarl marries any candidate they can</returns>
		private static CityProfessions.Profession JarlWaitsFor(Village village)
		{
			return(village.Zdo.GetBool(VillageRespawn.PopulatedKey) ? CityProfessions.Profession.None : (CityProfessions.Profession)village.Zdo.GetInt(JarlSpouseKey));
		}

		/// <summary>
		/// Marries a city's Jarl to any candidate they can marry, once every one of the city's first vikings has come, when
		/// none of the profession picked for their spouse did or the one who married them died
		/// </summary>
		/// <param name="village">The city, marked as having had its first vikings</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		public static void WedWaitingJarl(Village village, List<ZDO> vikings)
		{
			ZDO jarl = vikings.Find((ZDO zdo) => CityProfessions.OwnOf(zdo) == CityProfessions.Profession.Jarl);
			if (jarl != null && !IsWed(jarl))
			{
				Wed(village, jarl, vikings);
			}
		}

		/// <summary>
		/// Marries a city's new viking to one waiting for a spouse, when there is one, and moves the candidate of the two
		/// into the other's house (see PickSpouse). One of the couples an Arendelle starts with marries only the one it's
		/// meant for, as the second of the two comes (see ArendelleFolk)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The new viking's ZDO, with its profession</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		public static void Wed(Village village, ZDO zdo, List<ZDO> vikings)
		{
			if (ArendelleFolk.Awaits(village, zdo))
			{
				return;
			}
			List<ZDO> others = vikings.FindAll((ZDO other) => other != zdo && CityProfessions.OwnOf(other) != CityProfessions.Profession.None && !ArendelleFolk.Awaits(village, other));
			ZDO meant = ArendelleFolk.MeantFor(village, zdo, others);
			if (meant != null && !IsWed(meant) && CanWed(CityProfessions.OwnOf(zdo), IsNPC(zdo), CityProfessions.OwnOf(meant), IsNPC(meant)))
			{
				Marry(village, zdo, meant);
				return;
			}
			List<(CityProfessions.Profession Profession, bool NPC, bool Wed)> sides = others.ConvertAll((ZDO other) => (CityProfessions.OwnOf(other), IsNPC(other), IsWed(other)));
			int index = PickSpouse(CityProfessions.OwnOf(zdo), IsNPC(zdo), sides, JarlWaitsFor(village), (int count) => Random.Range(0, count));
			if (index < 0)
			{
				return;
			}
			Marry(village, zdo, others[index]);
		}

		/// <summary>
		/// Marries two of a city's vikings, one of a married profession and the other a candidate, and moves the candidate
		/// into the other's house
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">One of them</param>
		/// <param name="spouse">The other</param>
		public static void Marry(Village village, ZDO zdo, ZDO spouse)
		{
			Bind(zdo, spouse);
			bool married = IsMarried(CityProfessions.OwnOf(zdo));
			ZDO keeper = (married ? zdo : spouse);
			ZDO mover = (married ? spouse : zdo);
			VillagePaths.House? house = CityHomes.For(village, keeper);
			if (house.HasValue)
			{
				village.Adopt(mover, house.Value);
			}
			Plugin.Log.LogInfo("City: " + TestLog.Name(mover) + ", " + CityProfessions.NameWithArticle(CityProfessions.OwnOf(mover)) +", married " + TestLog.Name(keeper) + ", the " + CityProfessions.Name(CityProfessions.OwnOf(keeper)) + (house.HasValue ? ", and moved into their house at " + Coords.Of(house.Value.Center) : ""));
		}

		/// <summary>
		/// Works out which professions a viking's spouse may have - a candidate's for one of a married profession, a
		/// Farmer's left out for the Jarl (see Matches), and a married profession's, the Jarl's left out, for a candidate
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <returns>Which professions the spouse may have, given whether the spouse is an NPC viking, or null when the
		/// viking doesn't marry</returns>
		internal static System.Func<CityProfessions.Profession, bool, bool> SpouseSide(CityProfessions.Profession profession, bool npc)
		{
			if (!IsMarried(profession) && !IsCandidate(profession, npc))
			{
				return(null);
			}
			return((CityProfessions.Profession other, bool otherNPC) => other != CityProfessions.Profession.Jarl && CanWed(profession, npc, other, otherNPC));
		}

		/// <summary>
		/// Checks whether a viking is an NPC viking
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsNPC(ZDO zdo)
		{
			return(zdo.GetPrefab() == Kriona.Vikings.VikingCore.NPCPrefabHash);
		}

		/// <summary>
		/// Finds a city viking's spouse among those given
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="vikings">The city's vikings' ZDOs</param>
		/// <returns>The spouse's ZDO, or null when it has none there</returns>
		public static ZDO SpouseOf(ZDO zdo, List<ZDO> vikings)
		{
			return(((zdo != null) ? Spouse.Find(zdo, vikings) : null));
		}

		/// <summary>
		/// Finds a city viking's spouse among the characters loaded here
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The spouse's ZDO, or null when it has none or it isn't loaded</returns>
		public static ZDO LoadedSpouseOf(ZDO zdo)
		{
			return(((zdo != null) ? Spouse.Find(zdo, ZdoLink.LoadedCharacters()) : null));
		}

		/// <summary>
		/// Finds a city viking's spouse among the city's vikings this client has, loaded or not
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="city">The city</param>
		/// <returns>The spouse's ZDO, or null when it has none or none is found</returns>
		public static ZDO SpouseIn(ZDO zdo, Village city)
		{
			if (zdo == null || city == null)
			{
				return(null);
			}
			return(Spouse.FindNear(zdo, city.Middle, city.Radius + VillagePortals.FarmMatch));
		}

		/// <summary>
		/// Finds a city viking's spouse among the characters loaded here, as the viking it is
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>The spouse, or null when it has none or it isn't loaded</returns>
		public static GameObject LoadedSpouseObject(ZDO zdo)
		{
			ZDO spouse = LoadedSpouseOf(zdo);
			return(((spouse != null && ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(spouse.m_uid) : null));
		}

		/// <summary>
		/// Leaves a city viking unmarried
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		public static void Unbind(ZDO zdo)
		{
			Spouse.Clear(zdo);
		}

		/// <summary>
		/// Checks whether a city viking is married
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsWed(ZDO zdo)
		{
			return(Spouse.IsSet(zdo));
		}

		/// <summary>
		/// Checks whether one city viking is married to another
		/// </summary>
		/// <param name="zdo">One viking's ZDO</param>
		/// <param name="other">The other's ZDO</param>
		/// <returns>True when the first's spouse is the other</returns>
		public static bool IsSpouse(ZDO zdo, ZDO other)
		{
			return(Spouse.Points(zdo, other));
		}

		/// <summary>
		/// Links two city vikings as each other's spouse
		/// </summary>
		/// <param name="zdo">One viking's ZDO</param>
		/// <param name="spouse">The other's ZDO</param>
		public static void Bind(ZDO zdo, ZDO spouse)
		{
			Spouse.Set(zdo, spouse);
			Spouse.Set(spouse, zdo);
		}
	}
}
