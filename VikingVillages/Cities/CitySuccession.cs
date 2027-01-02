using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What happens in a city as one of its vikings dies (see CITIES.md's Deaths) - a dead shopkeeper's profession taken
	/// up by an NPC Forager, Farmer or Maintenance Worker, who moves into the house engaged to the widow or widower, a
	/// dead Jarl's by a Watch, Adventurer, NPC Forager, Farmer or Maintenance Worker - or anyone living in the city, the
	/// unmarried first (see PickHeir) - and a married profession's widow or widower marrying a candidate who moves in.
	/// With a couple both dead, the Jarl's place and the spouse's go to 2 of the Watch, and any other couple's are left to
	/// the new vikings (see OnCoupleDeath). A new viking then comes for the profession left empty, which the city's
	/// professions pick as it moves in (see CityProfessions.MostNeeded)
	/// </summary>
	/// <remarks>
	/// Done before the city's new viking is spawned, on the client that runs the city (see CityDeaths), so no one is
	/// picked twice. One that died on a quest is handed over as the others come home (see VillageQuests.FellOnQuest)
	/// </remarks>
	internal static class CitySuccession
	{
		/// <summary>
		/// The RPC every client is sent a viking's place in its city by, with the viking, for its owner to note (see
		/// SendPlace)
		/// </summary>
		private const string PlaceRpc = Plugin.PluginGuid + ".CityPlace";

		/// <summary>
		/// On a city viking, that it's engaged to its spouse rather than married to them, and the names of the spouses it
		/// has lost, a line each
		/// </summary>
		public static readonly int EngagedKey = "kriona.VikingVillages.cityEngaged".GetStableHashCode();

		/// <summary>
		/// On an engaged city viking, the day it was engaged
		/// </summary>
		public static readonly int EngagedDayKey = "kriona.VikingVillages.cityEngagedDay".GetStableHashCode();
		public static readonly int PastSpousesKey = "kriona.VikingVillages.cityPastSpouses".GetStableHashCode();

		/// <summary>
		/// What the picks need to know of a city viking - its profession and kind, whether it's married or engaged,
		/// whether it's the widow or widower of the one whose place is handed on, and whether it's a PC or NPC Dvergr, who
		/// never marries or becomes Jarl, and so never takes up a place that comes with either
		/// </summary>
		internal struct Member
		{
			public CityProfessions.Profession Profession;
			public bool NPC;
			public bool Wed;
			public bool Widowed;
			public bool Dvergr;
		}

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, ZPackage>(PlaceRpc, OnPlace);
		}

		/// <summary>
		/// Has the client that owns a viking note its place in the city as it's noted here - its profession, shift,
		/// whether it's the Jarl, and its home. The owner's next change to the viking would otherwise write over it with
		/// the viking as the owner has it, as it would its marriage (see CityMarriage.Send). Does nothing for a viking
		/// this client owns, or no one does
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		public static void SendPlace(ZDO zdo)
		{
			if (zdo.IsOwner() || !zdo.HasOwner() || ZRoutedRpc.instance == null)
			{
				return;
			}
			ZPackage pkg = new ZPackage();
			pkg.Write((int)CityProfessions.OwnOf(zdo));
			pkg.Write(zdo.GetInt(CityProfessions.ShiftKey));
			pkg.Write(CityFolk.IsJarl(zdo));
			pkg.Write(zdo.GetVec3(Village.HomeKey, Vector3.zero));
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, PlaceRpc, zdo.m_uid, pkg);
		}

		/// <summary>
		/// Notes a viking's place in its city as another client has it when this client owns the viking (see SendPlace),
		/// ending its standing in for another profession when its own changes
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="id">The viking</param>
		/// <param name="pkg">Its place</param>
		private static void OnPlace(long sender, ZDOID id, ZPackage pkg)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
			if (zdo == null || !zdo.IsOwner())
			{
				return;
			}
			CityProfessions.Profession profession = (CityProfessions.Profession)pkg.ReadInt();
			if (CityProfessions.OwnOf(zdo) != profession)
			{
				CityStandIns.Clear(zdo);
				zdo.Set(CityProfessions.ProfessionKey, (int)profession);
			}
			zdo.Set(CityProfessions.ShiftKey, pkg.ReadInt());
			zdo.Set(CityFolk.JarlKey, pkg.ReadBool());
			zdo.Set(Village.HomeKey, pkg.ReadVector3());
		}

		/// <summary>
		/// The professions that take up a dead shopkeeper's, and those that take up a dead Jarl's, first come first
		/// </summary>
		private static readonly CityProfessions.Profession[] ShopHeirs = { CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker };
		private static readonly CityProfessions.Profession[] JarlHeirs = { CityProfessions.Profession.Watch, CityProfessions.Profession.Adventurer, CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker };

		/// <summary>
		/// The candidates a widow or widower marries
		/// </summary>
		private static readonly CityProfessions.Profession[] WidowedMatches = { CityProfessions.Profession.Adventurer, CityProfessions.Profession.Forager, CityProfessions.Profession.Farmer, CityProfessions.Profession.MaintenanceWorker };

		/// <summary>
		/// Checks whether a viking can take a profession's place among those listed - an NPC viking for a Forager, since
		/// only the NPC Foragers do
		/// </summary>
		/// <param name="member">The viking</param>
		/// <param name="professions">The professions</param>
		/// <returns>True when it can</returns>
		private static bool Among(Member member, CityProfessions.Profession[] professions)
		{
			return(!member.Dvergr && System.Array.IndexOf(professions, member.Profession) >= 0 && (member.Profession != CityProfessions.Profession.Forager || member.NPC));
		}

		/// <summary>
		/// Checks whether a place in a city is the only one whose viking can take up a dead shopkeeper's (see PickHeir),
		/// like a harbor's NPC Forager's
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="slot">The place, one of its Slots</param>
		/// <returns>True when it is</returns>
		internal static bool IsOnlyShopHeir(CityKind city, CityProfessions.Slot slot)
		{
			CityProfessions.Slot[] heirs = System.Array.FindAll(city.Slots, (CityProfessions.Slot one) => Among(new Member { Profession = one.Profession, NPC = one.NPC, Dvergr = one.Dvergr }, ShopHeirs));
			return(heirs.Length == 1 && heirs[0].Count == 1 && heirs[0].Role.Equals(slot.Role));
		}

		/// <summary>
		/// Picks who takes up a dead viking's profession - for a shopkeeper an NPC Forager, Farmer or Maintenance Worker
		/// not married, for the Jarl a Watch, Adventurer, NPC Forager, Farmer or Maintenance Worker not married, or with
		/// none of those, anyone not married, or with everyone married, anyone - at random. The dead viking's widow or
		/// widower, who is engaged to the one picked, never takes up a shopkeeper's, and a Jarl's only when everyone else
		/// is married, since a city can't be without a Jarl
		/// </summary>
		/// <param name="dead">The dead viking's profession</param>
		/// <param name="living">The city's living vikings</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The index of the one who takes it up, or -1 for none, or for a profession no one takes up</returns>
		internal static int PickHeir(CityProfessions.Profession dead, List<Member> living, System.Func<int, int> pick)
		{
			bool jarl = (dead == CityProfessions.Profession.Jarl);
			if (!jarl && !CityMarriage.IsMarried(dead))
			{
				return(-1);
			}
			// Someone married stays with their spouse, so the Jarl's heir is someone married only when no one else will do
			List<int> heirs = new List<int>();
			for (int i = 0; i < living.Count; i++)
			{
				if (Among(living[i], (jarl ? JarlHeirs : ShopHeirs)) && !living[i].Wed && !living[i].Widowed)
				{
					heirs.Add(i);
				}
			}
			// Anyone unmarried but the widow or widower, then the widow or widower, then anyone
			for (int pass = 0; heirs.Count == 0 && jarl && pass < 3; pass++)
			{
				for (int i = 0; i < living.Count; i++)
				{
					if (!living[i].Dvergr && (pass == 2 || (!living[i].Wed && (pass == 1 || !living[i].Widowed))))
					{
						heirs.Add(i);
					}
				}
			}
			return((heirs.Count > 0) ? heirs[pick(heirs.Count)] : -1);
		}

		/// <summary>
		/// Who takes up the places of a Jarl and spouse who both died (see PickWatchCouple), by their indexes among the
		/// city's living vikings
		/// </summary>
		internal struct WatchCouple
		{
			public int Jarl;
			public int Betrothed;
			public int Adventurer;
		}

		/// <summary>
		/// Picks who takes up the places of a Jarl and spouse who both died - one of the Watch not married becomes Jarl,
		/// engaged to another, who swaps professions with an Adventurer of their own kind, PC or NPC, not married - at
		/// random, all of them Vikings rather than Dvergr
		/// </summary>
		/// <param name="living">The city's living vikings</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The picks - Jarl -1 when there aren't 2 of the Watch to pick from, and Adventurer -1 when there's no
		/// Adventurer to swap with</returns>
		internal static WatchCouple PickWatchCouple(List<Member> living, System.Func<int, int> pick)
		{
			WatchCouple couple = new WatchCouple { Jarl = -1, Betrothed = -1, Adventurer = -1 };
			List<int> watch = new List<int>();
			for (int i = 0; i < living.Count; i++)
			{
				if (living[i].Profession == CityProfessions.Profession.Watch && !living[i].Wed && !living[i].Dvergr)
				{
					watch.Add(i);
				}
			}
			if (watch.Count < 2)
			{
				return(couple);
			}
			int first = pick(watch.Count);
			couple.Jarl = watch[first];
			watch.RemoveAt(first);
			couple.Betrothed = watch[pick(watch.Count)];
			bool npc = living[couple.Betrothed].NPC;
			List<int> adventurers = new List<int>();
			for (int i = 0; i < living.Count; i++)
			{
				if (living[i].Profession == CityProfessions.Profession.Adventurer && !living[i].Wed && living[i].NPC == npc && !living[i].Dvergr)
				{
					adventurers.Add(i);
				}
			}
			couple.Adventurer = ((adventurers.Count > 0) ? adventurers[pick(adventurers.Count)] : -1);
			return(couple);
		}

		/// <summary>
		/// Picks who a married profession's widow or widower marries - an Adventurer, NPC Forager, Farmer or Maintenance
		/// Worker not married, but never a Farmer for the Jarl (see CityMarriage.Matches), at random
		/// </summary>
		/// <param name="widowed">The widow's or widower's profession</param>
		/// <param name="living">The city's living vikings</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The index of the one, or -1 for none</returns>
		internal static int PickMatch(CityProfessions.Profession widowed, List<Member> living, System.Func<int, int> pick)
		{
			List<int> matches = new List<int>();
			for (int i = 0; i < living.Count; i++)
			{
				if (Among(living[i], WidowedMatches) && !living[i].Wed && CityMarriage.Matches(widowed, living[i].Profession))
				{
					matches.Add(i);
				}
			}
			return((matches.Count > 0) ? matches[pick(matches.Count)] : -1);
		}

		/// <summary>
		/// Works out what the city does as one of its vikings dies - who takes up its profession and moves into its house,
		/// engaged to the widow or widower, or who the widow or widower marries
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dead">The dead viking</param>
		/// <param name="body">Its ZDO, or null when it died out of the world</param>
		/// <returns>False when it was married and its spouse isn't in the city to hear of it (see OnWidowedHome)</returns>
		public static bool OnDeath(Village village, CityDeaths.Dead dead, ZDO body)
		{
			List<ZDO> living = Living(village, body);
			ZDO spouse = living.Find((ZDO zdo) => CityMarriage.Spouse.PointsAt(zdo, dead.Tag));
			bool away = (spouse == null && dead.SpouseTag != 0L);
			if (spouse != null)
			{
				Bereave(spouse, dead);
			}
			HandOn(village, dead, living, spouse, away);
			return(!away);
		}

		/// <summary>
		/// Works out what the city does as a couple of its vikings both die - the Jarl's and spouse's places go to 2 of the
		/// Watch (see WatchSucceeds), or with fewer than 2, the Jarl's as for any Jarl, while any other couple's are left
		/// empty for the new vikings, who arrive married to each other (see VillageRespawn.BringSpouse)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="first">One of the couple</param>
		/// <param name="second">The other</param>
		public static void OnCoupleDeath(Village village, CityDeaths.Dead first, CityDeaths.Dead second)
		{
			CityDeaths.Dead jarl = ((first.Profession == CityProfessions.Profession.Jarl) ? first : second);
			if (jarl.Profession != CityProfessions.Profession.Jarl)
			{
				Plugin.Log.LogInfo("City: " + CityDeaths.Label(first) + " and " + CityDeaths.Label(second) + ", a couple, both died, so their places wait for new vikings");
				return;
			}
			// The dead can still be among the ZDOs this client has, just after they died
			List<ZDO> living = Living(village, null).FindAll((ZDO zdo) => !ZdoLinkRules.Matches(first.Tag, ZdoLink.CarriedTag(zdo)) && !ZdoLinkRules.Matches(second.Tag, ZdoLink.CarriedTag(zdo)));
			HandOn(village, jarl, living, null, false);
		}

		/// <summary>
		/// Has a widow or widower back in the city hear that their spouse died while they were away - marrying a candidate
		/// who moves in when theirs is a married profession, and otherwise engaged to the one who took up their spouse's
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dead">The dead spouse</param>
		/// <param name="spouse">The widow's or widower's ZDO</param>
		public static void OnWidowedHome(Village village, CityDeaths.Dead dead, ZDO spouse)
		{
			Bereave(spouse, dead);
			List<ZDO> living = Living(village, null);
			if (CityMarriage.IsMarried(CityProfessions.OwnOf(spouse)))
			{
				Remarry(village, spouse, living, Members(living, spouse), (int count) => Random.Range(0, count));
				return;
			}
			HashSet<long> spouses = CityMarriage.SpousesOf(living);
			ZDO taker = (CityMarriage.IsMarried(dead.Profession) ? living.Find((ZDO zdo) => zdo != spouse && CityProfessions.OwnOf(zdo) == dead.Profession && !CityMarriage.IsTaken(zdo, spouses)) : null);
			if (taker != null)
			{
				Engage(taker, spouse);
			}
		}

		/// <summary>
		/// Leaves a widow or widower unmarried, remembering the spouse they lost
		/// </summary>
		/// <param name="spouse">The widow's or widower's ZDO</param>
		/// <param name="dead">The dead spouse</param>
		private static void Bereave(ZDO spouse, CityDeaths.Dead dead)
		{
			spouse.Set(EngagedKey, false);
			spouse.Set(PastSpousesKey, (spouse.GetString(PastSpousesKey) + "\n" + dead.Name).Trim('\n'));
			// Last, since it sends the rest to the viking's owner too
			CityMarriage.Unbind(spouse);
		}

		/// <summary>
		/// Lists what the picks need to know of a city's vikings
		/// </summary>
		/// <param name="living">The vikings' ZDOs</param>
		/// <param name="widowed">The ZDO of the widow or widower of the one whose place is handed on, or null</param>
		/// <returns>What they need to know of each, in the same order</returns>
		private static List<Member> Members(List<ZDO> living, ZDO widowed)
		{
			HashSet<long> spouses = CityMarriage.SpousesOf(living);
			return(living.ConvertAll((ZDO zdo) => new Member { Profession = CityProfessions.OwnOf(zdo), NPC = VikingCore.IsNPCPrefab(zdo.GetPrefab()), Wed = CityMarriage.IsTaken(zdo, spouses), Widowed = (zdo == widowed), Dvergr = PCDvergr.Is(zdo) }));
		}

		/// <summary>
		/// Hands on a dead viking's place - to who takes up its profession and moves into its house, engaged to the widow
		/// or widower - or marries the widow or widower to a candidate. A harbor's Dvergr's is left for the new Dvergr who
		/// replaces them, since only a Viking takes up another's
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dead">The dead viking</param>
		/// <param name="living">The city's living vikings</param>
		/// <param name="spouse">The widow or widower, already unmarried, or null</param>
		/// <param name="away">Whether it has a spouse who is away</param>
		private static void HandOn(Village village, CityDeaths.Dead dead, List<ZDO> living, ZDO spouse, bool away)
		{
			if (dead.Dvergr && CityKind.Of(village).HasDvergr)
			{
				return;
			}
			CityProfessions.Profession profession = dead.Profession;
			List<Member> members = Members(living, spouse);
			System.Func<int, int> pick = (int count) => Random.Range(0, count);
			VillagePaths.House? house = CityHomes.For(village, profession, dead.NPC);
			if (profession == CityProfessions.Profession.Jarl && spouse == null && !away && WatchSucceeds(village, living, members, house, pick))
			{
				return;
			}
			int heir = PickHeir(profession, members, pick);
			if (heir >= 0)
			{
				ZDO taker = living[heir];
				CityProfessions.Profession was = CityProfessions.OwnOf(taker);
				taker.Set(CityProfessions.ProfessionKey, (int)profession);
				CityStandIns.Clear(taker);
				if (profession == CityProfessions.Profession.Jarl)
				{
					taker.Set(CityFolk.JarlKey, true);
				}
				if (house.HasValue)
				{
					village.Adopt(taker, house.Value);
				}
				SendPlace(taker);
				Plugin.Log.LogInfo("City: " + TestLog.Name(taker) + ", " + CityProfessions.NameWithArticle(was) +", takes up " + CityDeaths.Label(dead) + "'s place as " + CityProfessions.Name(profession));
				if (spouse != null && spouse != taker && !members[heir].Wed)
				{
					Engage(taker, spouse);
				}
				return;
			}
			// A married profession's spouse died - the widow or widower marries a candidate who moves in with them
			if (spouse != null && CityMarriage.IsMarried(CityProfessions.OwnOf(spouse)))
			{
				Remarry(village, spouse, living, members, pick);
			}
		}

		/// <summary>
		/// Marries a widow or widower of a married profession to a candidate who moves in with them, when there is one
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="spouse">The widow's or widower's ZDO</param>
		/// <param name="living">The city's living vikings</param>
		/// <param name="members">What the picks need to know of each, in the same order</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		private static void Remarry(Village village, ZDO spouse, List<ZDO> living, List<Member> members, System.Func<int, int> pick)
		{
			int match = PickMatch(CityProfessions.OwnOf(spouse), members, pick);
			if (match < 0)
			{
				return;
			}
			ZDO mover = living[match];
			CityMarriage.Bind(mover, spouse);
			VillagePaths.House? home = CityHomes.For(village, spouse);
			if (home.HasValue)
			{
				village.Adopt(mover, home.Value);
				SendPlace(mover);
			}
			Plugin.Log.LogInfo("City: " + TestLog.Name(spouse) + ", widowed, married " + TestLog.Name(mover) + ", who moved in");
		}

		/// <summary>
		/// Takes up the places of a Jarl who died with their spouse dead too (see PickWatchCouple) - the new Jarl and their
		/// betrothed moving into the Jarl's house, the betrothed becoming an Adventurer, and the Adventurer they swap with
		/// taking their shift in the Watch. New vikings come in for the places left empty, as for any death
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="living">The city's living vikings</param>
		/// <param name="members">What the picks need to know of each, in the same order</param>
		/// <param name="house">The Jarl's house, or null when it isn't found</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>True when it did, false when there aren't 2 of the Watch to take them up</returns>
		private static bool WatchSucceeds(Village village, List<ZDO> living, List<Member> members, VillagePaths.House? house, System.Func<int, int> pick)
		{
			WatchCouple couple = PickWatchCouple(members, pick);
			if (couple.Jarl < 0)
			{
				return(false);
			}
			ZDO jarl = living[couple.Jarl];
			ZDO betrothed = living[couple.Betrothed];
			jarl.Set(CityProfessions.ProfessionKey, (int)CityProfessions.Profession.Jarl);
			jarl.Set(CityFolk.JarlKey, true);
			CityStandIns.Clear(jarl);
			CityStandIns.Clear(betrothed);
			if (couple.Adventurer >= 0)
			{
				ZDO adventurer = living[couple.Adventurer];
				adventurer.Set(CityProfessions.ProfessionKey, (int)CityProfessions.Profession.Watch);
				CityStandIns.Clear(adventurer);
				adventurer.Set(CityProfessions.ShiftKey, betrothed.GetInt(CityProfessions.ShiftKey));
				SendPlace(adventurer);
				Plugin.Log.LogInfo("City: " + TestLog.Name(adventurer) + ", an Adventurer, joins the Watch in " + TestLog.Name(betrothed) + "'s place");
			}
			betrothed.Set(CityProfessions.ProfessionKey, (int)CityProfessions.Profession.Adventurer);
			if (house.HasValue)
			{
				village.Adopt(jarl, house.Value);
				village.Adopt(betrothed, house.Value);
			}
			SendPlace(jarl);
			SendPlace(betrothed);
			Plugin.Log.LogInfo("City: the Jarl and their spouse both died, so " + TestLog.Name(jarl) + " of the Watch becomes Jarl");
			Engage(jarl, betrothed);
			return(true);
		}

		/// <summary>
		/// Engages a viking taking up a dead shopkeeper's or Jarl's place to the widow or widower
		/// </summary>
		/// <param name="taker">The one taking up the place</param>
		/// <param name="spouse">The widow or widower</param>
		private static void Engage(ZDO taker, ZDO spouse)
		{
			taker.Set(EngagedKey, true);
			spouse.Set(EngagedKey, true);
			long today = ((EnvMan.instance != null) ? EnvMan.instance.GetDay() : 0L);
			taker.Set(EngagedDayKey, today);
			spouse.Set(EngagedDayKey, today);
			// Last, since it sends the rest to each one's owner too
			CityMarriage.Bind(taker, spouse);
			Plugin.Log.LogInfo("City: " + TestLog.Name(taker) + " is engaged to " + TestLog.Name(spouse));
		}

		/// <summary>
		/// Lists a city's living vikings this client has, but the one that died
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dead">The dead viking's ZDO, or null when it isn't in the world</param>
		/// <returns>Their ZDOs</returns>
		private static List<ZDO> Living(Village village, ZDO dead)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + VillagePortals.FarmMatch, zdos);
			VillageRespawn.AddVikingsAtFarm(village, zdos);
			return(zdos.FindAll((ZDO zdo) => zdo != dead && VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) && CityFolk.IsTownsfolk(zdo) && Utils.DistanceXZ(zdo.GetVec3(Village.VillageKey, Vector3.zero), village.Farm) <= VillagePortals.FarmMatch));
		}
	}
}
