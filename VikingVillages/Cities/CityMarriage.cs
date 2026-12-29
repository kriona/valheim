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
	/// its first vikings, each of the married ones marries only the profession picked for their spouse as the city was
	/// built (see PickSpouses), and the couples an Arendelle starts with wait for each other (see ArendelleFolk). A
	/// harbor's Dvergr never marry, nor does a Viking sharing a shop with one (see CityKind.SharesHome)
	/// </summary>
	/// <remarks>
	/// Only the client that runs the city marries its vikings, one couple at a time, and never one already married or
	/// engaged (see IsTaken), wherever their spouse is. A viking keeps its spouse until one of them dies
	/// </remarks>
	internal static class CityMarriage
	{
		/// <summary>
		/// The RPC every client is sent a viking's marriage by, with the viking, for its owner to note (see Send)
		/// </summary>
		private const string MarriageRpc = Plugin.PluginGuid + ".CityMarriage";

		/// <summary>
		/// On a city's anchor, the professions picked for the spouses of the married vikings it starts with, a byte for
		/// each profession, by the married one's (see PickSpouses)
		/// </summary>
		private static readonly int FirstSpousesKey = "kriona.VikingVillages.cityFirstSpouses".GetStableHashCode();

		/// <summary>
		/// How many professions there are, None among them
		/// </summary>
		private static readonly int Professions = System.Enum.GetValues(typeof(CityProfessions.Profession)).Length;

		/// <summary>
		/// On a city viking, the link to its spouse
		/// </summary>
		public static readonly ZdoLink Spouse = new ZdoLink("kriona.VikingVillages.citySpouse");

		/// <summary>
		/// Registers the RPC with a world's routed RPC
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, ZPackage>(MarriageRpc, OnMarriage);
		}

		/// <summary>
		/// Has the client that owns a viking note its marriage as it's noted here - its spouse, whether it's engaged and
		/// since when, and the spouses it has lost. The owner's next change to the viking would otherwise write over it
		/// with the viking as the owner has it, leaving only one of a couple married. Does nothing for a viking this
		/// client owns, or no one does
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		public static void Send(ZDO zdo)
		{
			if (zdo.IsOwner() || !zdo.HasOwner() || ZRoutedRpc.instance == null)
			{
				return;
			}
			ZPackage pkg = new ZPackage();
			pkg.Write(Spouse.TagOn(zdo));
			pkg.Write(zdo.GetZDOID(Spouse.IdKey));
			pkg.Write(zdo.GetBool(CitySuccession.EngagedKey));
			pkg.Write(zdo.GetLong(CitySuccession.EngagedDayKey, 0L));
			pkg.Write(zdo.GetString(CitySuccession.PastSpousesKey));
			ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, MarriageRpc, zdo.m_uid, pkg);
		}

		/// <summary>
		/// Notes a viking's marriage as another client has it when this client owns the viking (see Send)
		/// </summary>
		/// <param name="sender">The client that sent it</param>
		/// <param name="id">The viking</param>
		/// <param name="pkg">Its marriage</param>
		private static void OnMarriage(long sender, ZDOID id, ZPackage pkg)
		{
			ZDO zdo = ((ZDOMan.instance != null) ? ZDOMan.instance.GetZDO(id) : null);
			if (zdo == null || !zdo.IsOwner())
			{
				return;
			}
			long tag = pkg.ReadLong();
			Spouse.Set(zdo, tag, pkg.ReadZDOID());
			zdo.Set(CitySuccession.EngagedKey, pkg.ReadBool());
			zdo.Set(CitySuccession.EngagedDayKey, pkg.ReadLong());
			zdo.Set(CitySuccession.PastSpousesKey, pkg.ReadString());
		}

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
		/// <param name="city">The kind of city</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The profession</returns>
		internal static CityProfessions.Profession PickJarlSpouse(CityKind city, System.Func<int, int> pick)
		{
			return(PickFirstSpouse(city, CityProfessions.Profession.Jarl, new CityProfessions.Profession[Professions], pick));
		}

		/// <summary>
		/// Picks the profession of the spouse of one of the married vikings a city starts with, among those they can marry
		/// (see CanWed) that the city has more Vikings of than are picked already, each as likely. The only one who can
		/// take up a dead shopkeeper's place is left unmarried for it (see CitySuccession.IsOnlyShopHeir)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="married">The married one's profession</param>
		/// <param name="spouses">The spouses' professions picked already, by the married one's</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The profession</returns>
		private static CityProfessions.Profession PickFirstSpouse(CityKind city, CityProfessions.Profession married, CityProfessions.Profession[] spouses, System.Func<int, int> pick)
		{
			// The married one's own kind makes no difference to whom they can marry
			CityProfessions.Slot[] matches = System.Array.FindAll(city.Slots, (CityProfessions.Slot slot) => !slot.Dvergr && CanWed(married, false, slot.Profession, slot.NPC) && !CitySuccession.IsOnlyShopHeir(city, slot) && System.Array.FindAll(spouses, (CityProfessions.Profession spouse) => spouse == slot.Profession).Length < slot.Count);
			return(matches[pick(matches.Length)].Profession);
		}

		/// <summary>
		/// Picks the professions of the spouses of all the married vikings a city starts with - the Jarl's and an
		/// Arendelle's couples' as given, then each other shopkeeper's (see PickFirstSpouse) in a random order, so the
		/// scarce ones are as likely for each shopkeeper
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="jarlSpouse">The profession of the Jarl's spouse (see PickJarlSpouse)</param>
		/// <param name="arendelle">The profession and kind of each of an Arendelle's couples (see ArendelleFolk.PickRoles),
		/// or null for any other city</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The spouses' professions by the married one's, None for those that don't marry</returns>
		internal static CityProfessions.Profession[] PickSpouses(CityKind city, CityProfessions.Profession jarlSpouse, CityProfessions.Slot[] arendelle, System.Func<int, int> pick)
		{
			CityProfessions.Profession[] spouses = new CityProfessions.Profession[Professions];
			spouses[(int)CityProfessions.Profession.Jarl] = jarlSpouse;
			for (int i = 0; arendelle != null && i < arendelle.Length; i++)
			{
				if (IsMarried(arendelle[i].Profession))
				{
					spouses[(int)arendelle[i].Profession] = arendelle[ArendelleFolk.SpouseOf(i)].Profession;
				}
			}
			List<CityProfessions.Profession> left = new List<CityProfessions.Profession>();
			foreach (CityProfessions.Slot slot in city.Slots)
			{
				if (IsMarried(slot.Profession) && !city.SharesHome(slot.Profession) && spouses[(int)slot.Profession] == CityProfessions.Profession.None)
				{
					left.Add(slot.Profession);
				}
			}
			while (left.Count > 0)
			{
				int next = pick(left.Count);
				spouses[(int)left[next]] = PickFirstSpouse(city, left[next], spouses, pick);
				left.RemoveAt(next);
			}
			return(spouses);
		}

		/// <summary>
		/// Picks the professions of the spouses of the married vikings a city starts with as it's built, before its first
		/// vikings come, and notes them on its anchor (see PickSpouses)
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO, owned by this client, noted as an Arendelle when it's one (see
		/// ArendelleFolk.Found)</param>
		public static void PickFirstSpouses(ZDO anchor)
		{
			System.Func<int, int> pick = (int count) => Random.Range(0, count);
			CityKind city = CityKind.Of(anchor);
			CityProfessions.Profession jarlSpouse = PickJarlSpouse(city, pick);
			CityProfessions.Profession[] spouses = PickSpouses(city, jarlSpouse, ArendelleFolk.RolesIn(anchor, jarlSpouse), pick);
			anchor.Set(FirstSpousesKey, System.Array.ConvertAll(spouses, (CityProfessions.Profession spouse) => (byte)spouse));
		}

		/// <summary>
		/// Reads the professions picked for the spouses of the married vikings a city starts with (see PickFirstSpouses)
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <returns>The spouses' professions by the married one's, or null when none are noted</returns>
		internal static CityProfessions.Profession[] FirstSpouses(ZDO anchor)
		{
			byte[] spouses = anchor.GetByteArray(FirstSpousesKey);
			return((spouses != null && spouses.Length == Professions) ? System.Array.ConvertAll(spouses, (byte spouse) => (CityProfessions.Profession)spouse) : null);
		}

		/// <summary>
		/// Picks who a new viking marries among those waiting - a married profession marries a candidate and a candidate a
		/// married profession, neither married yet (see CanWed), and only of the profession picked for the married one's
		/// spouse while there's one
		/// </summary>
		/// <param name="profession">The new viking's profession</param>
		/// <param name="npc">Whether the new viking is an NPC viking</param>
		/// <param name="others">The others, as each one's profession, whether it's an NPC viking, and whether it's
		/// already married</param>
		/// <param name="spouses">The professions picked for the spouses, by the married one's (see PickSpouses), or null
		/// for any they can marry</param>
		/// <param name="pick">Picks a number below the one given, at random</param>
		/// <returns>The index of the one it marries, or -1 for none</returns>
		internal static int PickSpouse(CityProfessions.Profession profession, bool npc, List<(CityProfessions.Profession Profession, bool NPC, bool Wed)> others, CityProfessions.Profession[] spouses, System.Func<int, int> pick)
		{
			bool married = IsMarried(profession);
			List<int> waiting = new List<int>();
			for (int i = 0; i < others.Count; i++)
			{
				CityProfessions.Profession keeper = (married ? profession : others[i].Profession);
				CityProfessions.Profession mover = (married ? others[i].Profession : profession);
				if (!others[i].Wed && CanWed(profession, npc, others[i].Profession, others[i].NPC) && (spouses == null || spouses[(int)keeper] == mover))
				{
					waiting.Add(i);
				}
			}
			return((waiting.Count > 0) ? waiting[pick(waiting.Count)] : -1);
		}

		/// <summary>
		/// Marries each of a city's married vikings still without a spouse to any candidate they can marry, once every one
		/// of the city's first vikings has come, when none of the profession picked for their spouse was left for them or
		/// the one who married them died
		/// </summary>
		/// <param name="village">The city, marked as having had its first vikings</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		public static void WedWaiting(Village village, List<ZDO> vikings)
		{
			foreach (ZDO zdo in vikings)
			{
				if (IsMarried(CityProfessions.OwnOf(zdo)) && !IsWed(zdo))
				{
					Wed(village, zdo, vikings);
				}
			}
		}

		/// <summary>
		/// Marries a city's new viking to one waiting for a spouse, when there is one, and moves the candidate of the two
		/// into the other's house (see PickSpouse). One of the couples an Arendelle starts with marries only the one it's
		/// meant for, as the second of the two comes (see ArendelleFolk). Does nothing for one already married, like one
		/// from outside the city whose spouse lives elsewhere, for a PC or NPC Dvergr, who never marries, or for a Viking
		/// who shares a harbor's shop with one (see CityKind.SharesHome)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="zdo">The new viking's ZDO, with its profession</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		public static void Wed(Village village, ZDO zdo, List<ZDO> vikings)
		{
			HashSet<long> spouses = SpousesOf(vikings);
			CityKind city = CityKind.Of(village);
			if (PCDvergr.Is(zdo) || city.SharesHome(CityProfessions.OwnOf(zdo)) || IsTaken(zdo, spouses) || ArendelleFolk.Awaits(village, zdo))
			{
				return;
			}
			List<ZDO> others = vikings.FindAll((ZDO other) => other != zdo && !PCDvergr.Is(other) && !city.SharesHome(CityProfessions.OwnOf(other)) && CityProfessions.OwnOf(other) != CityProfessions.Profession.None && !ArendelleFolk.Awaits(village, other));
			ZDO meant = ArendelleFolk.MeantFor(village, zdo, others);
			if (meant != null && !IsTaken(meant, spouses) && CanWed(CityProfessions.OwnOf(zdo), IsNPC(zdo), CityProfessions.OwnOf(meant), IsNPC(meant)))
			{
				Marry(village, zdo, meant);
				return;
			}
			List<(CityProfessions.Profession Profession, bool NPC, bool Wed)> sides = others.ConvertAll((ZDO other) => (CityProfessions.OwnOf(other), IsNPC(other), IsTaken(other, spouses)));
			CityProfessions.Profession[] picked = (village.Zdo.GetBool(VillageRespawn.PopulatedKey) ? null : FirstSpouses(village.Zdo));
			int index = PickSpouse(CityProfessions.OwnOf(zdo), IsNPC(zdo), sides, picked, (int count) => Random.Range(0, count));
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
				CitySuccession.SendPlace(mover);
			}
			Plugin.Log.LogInfo("City: " + TestLog.Name(mover) + ", " + CityProfessions.NameWithArticle(CityProfessions.OwnOf(mover)) +", married " + TestLog.Name(keeper) + ", the " + CityProfessions.Name(CityProfessions.OwnOf(keeper)) + (house.HasValue ? ", and moved into their house at " + Coords.Of(house.Value.Center) : ""));
		}

		/// <summary>
		/// Works out which professions a viking's spouse may have - a candidate's for one of a married profession, a
		/// Farmer's left out for the Jarl (see Matches), and a married profession's, the Jarl's left out, for a candidate.
		/// Neither may be a Dvergr or share a harbor's shop with one (see CityKind.SharesHome)
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="viking">What the viking is</param>
		/// <returns>What the spouse may be, or null when the viking doesn't marry</returns>
		internal static System.Predicate<CityProfessions.Role> SpouseSide(CityKind city, CityProfessions.Role viking)
		{
			if (viking.Dvergr || city.SharesHome(viking.Profession) || (!IsMarried(viking.Profession) && !IsCandidate(viking.Profession, viking.NPC)))
			{
				return(null);
			}
			return((CityProfessions.Role other) => !other.Dvergr && other.Profession != CityProfessions.Profession.Jarl && !city.SharesHome(other.Profession) && CanWed(viking.Profession, viking.NPC, other.Profession, other.NPC));
		}

		/// <summary>
		/// Checks whether a viking is an NPC viking
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsNPC(ZDO zdo)
		{
			return(Kriona.Vikings.VikingCore.IsNPCPrefab(zdo.GetPrefab()));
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
			Send(zdo);
		}

		/// <summary>
		/// Checks whether a city viking is married or engaged, by what it notes itself
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsWed(ZDO zdo)
		{
			return(Spouse.IsSet(zdo));
		}

		/// <summary>
		/// Lists the tags of the spouses that vikings note (see IsTaken)
		/// </summary>
		/// <param name="vikings">The vikings' ZDOs</param>
		/// <returns>The tags</returns>
		public static HashSet<long> SpousesOf(List<ZDO> vikings)
		{
			HashSet<long> spouses = new HashSet<long>();
			foreach (ZDO zdo in vikings)
			{
				spouses.Add(Spouse.TagOn(zdo));
			}
			return(spouses);
		}

		/// <summary>
		/// Checks whether a viking can't marry, being married or engaged already
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <param name="spouses">The tags of the spouses the city's vikings note (see SpousesOf)</param>
		/// <returns>True when it is</returns>
		public static bool IsTaken(ZDO zdo, HashSet<long> spouses)
		{
			return(IsTaken(Spouse.TagOn(zdo), ZdoLink.CarriedTag(zdo), spouses));
		}

		/// <summary>
		/// Checks whether a viking is married or engaged already - it notes a spouse, there or not, or another viking
		/// notes it as theirs, as while its owner is yet to hear of the marriage (see Send)
		/// </summary>
		/// <param name="spouse">The tag of the spouse it notes, or 0 for none</param>
		/// <param name="tag">The tag it carries, or 0 for none</param>
		/// <param name="spouses">The tags of the spouses the city's vikings note, 0 for one with none</param>
		/// <returns>True when it is</returns>
		internal static bool IsTaken(long spouse, long tag, HashSet<long> spouses)
		{
			return(spouse != 0L || (tag != 0L && spouses.Contains(tag)));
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
			Send(zdo);
			Send(spouse);
		}
	}
}
