using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The marriages of a city's vikings (see CITIES.md's Marriage) - the Jarl, Baker, Brewer, Chef, Merchant, Smith and
	/// Weaver are married, each to one of the marriage candidates - an Adventurer, NPC Forager, Farmer, Farm Guard,
	/// Hunter or the Maintenance Worker - who moves into their house. A viking is married as it moves in, to the first
	/// of the other side waiting for a spouse, picked at random
	/// </summary>
	internal static class CityMarriage
	{
		/// <summary>
		/// On a city viking, its spouse's ZDOID
		/// </summary>
		public static readonly KeyValuePair<int, int> SpouseKey = ZDO.GetHashZDOID("kriona.VikingVillages.citySpouse");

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
		/// Picks who a new viking marries among those waiting - a married profession marries a candidate and a candidate a
		/// married profession, neither married yet
		/// </summary>
		/// <param name="married">Whether the new viking is of a married profession</param>
		/// <param name="candidate">Whether the new viking is a marriage candidate</param>
		/// <param name="others">The others, as whether each is of a married profession, a candidate, and already married</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The index of the one it marries, or -1 for none</returns>
		internal static int PickSpouse(bool married, bool candidate, List<(bool Married, bool Candidate, bool Wed)> others, System.Func<int, int> pick)
		{
			if (!married && !candidate)
			{
				return(-1);
			}
			List<int> waiting = new List<int>();
			for (int i = 0; i < others.Count; i++)
			{
				if (!others[i].Wed && (married ? others[i].Candidate : others[i].Married))
				{
					waiting.Add(i);
				}
			}
			return((waiting.Count > 0) ? waiting[pick(waiting.Count)] : -1);
		}

		/// <summary>
		/// Marries a city's new viking to one waiting for a spouse, when there is one, and moves the candidate of the two
		/// into the other's house
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The new viking's ZDO, with its profession</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		public static void Wed(Village village, ZDO zdo, List<ZDO> vikings)
		{
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			bool married = IsMarried(profession);
			bool candidate = IsCandidate(profession, IsNPC(zdo));
			List<ZDO> others = vikings.FindAll((ZDO other) => other != zdo && CityProfessions.Of(other) != CityProfessions.Profession.None);
			List<(bool Married, bool Candidate, bool Wed)> sides = others.ConvertAll((ZDO other) => (IsMarried(CityProfessions.Of(other)), IsCandidate(CityProfessions.Of(other), IsNPC(other)), other.GetZDOID(SpouseKey) != ZDOID.None));
			int index = PickSpouse(married, candidate, sides, (int count) => Random.Range(0, count));
			if (index < 0)
			{
				return;
			}
			ZDO spouse = others[index];
			zdo.Set(SpouseKey, spouse.m_uid);
			spouse.Set(SpouseKey, zdo.m_uid);
			ZDO keeper = (married ? zdo : spouse);
			ZDO mover = (married ? spouse : zdo);
			VillagePaths.House? house = CityHomes.For(village, keeper);
			if (house.HasValue)
			{
				village.Adopt(mover, house.Value);
			}
			Plugin.Log.LogInfo("City: " + TestLog.Name(mover) + ", a " + CityProfessions.Name(CityProfessions.Of(mover)) + ", married " + TestLog.Name(keeper) + ", the " + CityProfessions.Name(CityProfessions.Of(keeper)) + (house.HasValue ? ", and moved into their house" : ""));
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
			ZDOID id = ((zdo != null) ? zdo.GetZDOID(SpouseKey) : ZDOID.None);
			return((id != ZDOID.None) ? vikings.Find((ZDO other) => other.m_uid == id) : null);
		}
	}
}
