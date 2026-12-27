using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Takes vikings from outside into a city - one only when a place of its kind, PC or NPC, is open because the viking
	/// who had it died. It takes that place in full: the profession, its home, a Watch viking's shift and marriage to one
	/// waiting for a spouse, with the death forgotten so no new viking comes for it as well (see VillageRespawn.TryRespawn)
	/// </summary>
	/// <remarks>
	/// The client that runs the city's anchor decides who takes a place, so two vikings never both get it - another
	/// client hands it a viking at the city by making it the viking's owner. It notes on the anchor how many places are
	/// open, which the server reads to leave a city without places for a whole party out of the villages the party can go
	/// to (see TravelPlanner). The server counts the vikings on their way to each city and tells the client running it,
	/// so a place is kept for each of them until they come
	/// </remarks>
	internal static class CityJoining
	{
		/// <summary>
		/// On a city's anchor, how many places are open to PC vikings, to NPC vikings and in all
		/// </summary>
		private static readonly int OpenPCsKey = "kriona.VikingVillages.cityOpenPCs".GetStableHashCode();
		private static readonly int OpenNPCsKey = "kriona.VikingVillages.cityOpenNPCs".GetStableHashCode();
		private static readonly int OpenTotalKey = "kriona.VikingVillages.cityOpenTotal".GetStableHashCode();

		/// <summary>
		/// The RPC the server tells a city's anchor's owner by how many PC and NPC vikings are on their way to it
		/// </summary>
		private const string ComingRpc = Plugin.PluginGuid + ".CityComing";

		/// <summary>
		/// Seconds the server counts a party it sent to a city as on its way before they have to be found on the road -
		/// long enough for a disbanded village's to gather at its bonfire and set out
		/// </summary>
		private const float PromiseTime = VillageDisband.GatherMax + 90f;

		/// <summary>
		/// Seconds between this client's tries to take a viking into a city after one that failed
		/// </summary>
		private const float TryInterval = 5f;

		/// <summary>
		/// A party the server sent to a city - the city's anchor, the places it takes, and when it was sent, by Time.time
		/// </summary>
		private struct Promise
		{
			public ZDOID City;
			public CityPlaces Party;
			public float At;
		}

		/// <summary>
		/// On the server, the parties sent to cities lately, the city's anchor at each spot vikings are on their way to, or
		/// none for a village's, and what each city's anchor's owner was last told is coming
		/// </summary>
		private static readonly List<Promise> promises = new List<Promise>();
		private static readonly Dictionary<Vector3, ZDOID> cityAt = new Dictionary<Vector3, ZDOID>();
		private static readonly Dictionary<ZDOID, (long Owner, int PCs, int NPCs)> told = new Dictionary<ZDOID, (long Owner, int PCs, int NPCs)>();

		/// <summary>
		/// On the client running a city, the places kept for vikings on their way to it, by its anchor, as the server last
		/// told it, and when it next tries to take one in, by Time.time
		/// </summary>
		private static readonly Dictionary<ZDOID, CityPlaces> kept = new Dictionary<ZDOID, CityPlaces>();
		private static float nextTry;

		/// <summary>
		/// Registers the RPC with a world's routed RPC, starting the world with no one on their way
		/// </summary>
		public static void Register()
		{
			ZRoutedRpc.instance.Register<ZDOID, int, int>(ComingRpc, OnComing);
			promises.Clear();
			cityAt.Clear();
			told.Clear();
			kept.Clear();
			nextTry = 0f;
		}

		/// <summary>
		/// Reads how many of a city's places are open from its anchor, as the client running it last noted them
		/// </summary>
		/// <param name="anchor">The anchor's ZDO</param>
		/// <returns>The places</returns>
		private static CityPlaces Noted(ZDO anchor)
		{
			return(new CityPlaces { PCs = anchor.GetInt(OpenPCsKey), NPCs = anchor.GetInt(OpenNPCsKey), Total = anchor.GetInt(OpenTotalKey) });
		}

		/// <summary>
		/// Checks on the server whether a party can set out for a city - when it has a place open for each of them besides
		/// those kept for others on their way, or for a party already going there, a place for each at all
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <param name="party">The party</param>
		/// <returns>True when it can</returns>
		public static bool MayGo(ZDO anchor, TravelParty party)
		{
			CityPlaces open = Noted(anchor);
			return((GoingTo(party, anchor) ? open : open.Less(Coming(anchor))).Fits(CityPlaces.For(party.PCs, party.NPCs)));
		}

		/// <summary>
		/// Counts a party the server just sent to a city as on its way there, unless it was going there already
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <param name="party">The party</param>
		public static void Sent(ZDO anchor, TravelParty party)
		{
			if (!GoingTo(party, anchor))
			{
				promises.Add(new Promise { City = anchor.m_uid, Party = CityPlaces.For(party.PCs, party.NPCs), At = Time.time });
			}
		}

		/// <summary>
		/// Checks whether a party asking for a road is already on its way to a city
		/// </summary>
		/// <param name="party">The party</param>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <returns>True when it is</returns>
		private static bool GoingTo(TravelParty party, ZDO anchor)
		{
			return(party.GoingTo != Vector3.zero && Utils.DistanceXZ(party.GoingTo, anchor.GetPosition()) <= TravelPlanner.FarmMatch);
		}

		/// <summary>
		/// Counts on the server the vikings on their way to a city - those on the road there and those just sent there. One
		/// just sent counts twice for a while once it's on the road, which only keeps a place back a little longer
		/// </summary>
		/// <param name="anchor">The city's anchor's ZDO</param>
		/// <returns>The places they take</returns>
		private static CityPlaces Coming(ZDO anchor)
		{
			CityPlaces coming = VillageTravel.OnTheWay(anchor.GetPosition());
			promises.RemoveAll((Promise promise) => Time.time - promise.At > PromiseTime);
			foreach (Promise promise in promises)
			{
				if (promise.City == anchor.m_uid)
				{
					coming = coming.Plus(promise.Party);
				}
			}
			return(coming);
		}

		/// <summary>
		/// Tells each city's anchor's owner, from the server, how many vikings are on their way there, when that has
		/// changed or the anchor has another owner
		/// </summary>
		/// <param name="destinations">Where the villages vikings are on their way to stand</param>
		public static void TellOwners(List<Vector3> destinations)
		{
			HashSet<ZDOID> cities = new HashSet<ZDOID>(told.Keys);
			foreach (Vector3 destination in destinations)
			{
				if (!cityAt.TryGetValue(destination, out ZDOID city))
				{
					ZDO found = VillageRespawn.FindGenerator(destination);
					city = ((found != null && CityAnchor.IsAnchor(found.GetPrefab())) ? found.m_uid : ZDOID.None);
					cityAt[destination] = city;
				}
				if (city != ZDOID.None)
				{
					cities.Add(city);
				}
			}
			foreach (Promise promise in promises)
			{
				cities.Add(promise.City);
			}
			foreach (ZDOID city in cities)
			{
				ZDO anchor = ZDOMan.instance.GetZDO(city);
				if (anchor == null || !anchor.HasOwner())
				{
					continue;
				}
				CityPlaces coming = Coming(anchor);
				(long Owner, int PCs, int NPCs) now = (anchor.GetOwner(), coming.PCs, coming.NPCs);
				if (told.TryGetValue(city, out (long Owner, int PCs, int NPCs) before) && before == now)
				{
					continue;
				}
				told[city] = now;
				ZRoutedRpc.instance.InvokeRoutedRPC(now.Owner, ComingRpc, city, now.PCs, now.NPCs);
			}
		}

		/// <summary>
		/// Notes how many vikings are on their way to a city this client runs
		/// </summary>
		/// <param name="sender">The server</param>
		/// <param name="city">The city's anchor</param>
		/// <param name="pcs">How many PC vikings</param>
		/// <param name="npcs">How many NPC vikings</param>
		private static void OnComing(long sender, ZDOID city, int pcs, int npcs)
		{
			kept[city] = CityPlaces.For(pcs, npcs);
		}

		/// <summary>
		/// Gets the places of a city kept for vikings on their way to it
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The places - none on a client the server hasn't told, which doesn't run the city</returns>
		private static CityPlaces Kept(Village village)
		{
			return(kept.TryGetValue(village.Zdo.m_uid, out CityPlaces places) ? places : new CityPlaces());
		}

		/// <summary>
		/// Counts how many of a city's dead a new viking may come for, leaving the places kept for vikings on their way
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">The vikings it has, as ZDOs</param>
		/// <param name="waiting">How many of its dead aren't replaced yet</param>
		/// <returns>How many</returns>
		public static int UnkeptCount(Village village, List<ZDO> vikings, int waiting)
		{
			CityPlaces onTheirWay = Kept(village);
			if (onTheirWay.Total == 0)
			{
				return(waiting);
			}
			CityPlaces open = CityPlaces.Open(CityKind.Of(village), waiting, CityProfessions.FilledIn(village, vikings));
			// The places not among those open, the Jarl's and a harbor's Dvergr's, are still a new viking's
			return(waiting - open.Total + open.Less(onTheirWay).Total);
		}

		/// <summary>
		/// Works out which places a city's new viking may take without taking those kept for vikings on their way
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">The vikings it has, as ZDOs</param>
		/// <param name="waiting">How many of its dead aren't replaced yet</param>
		/// <returns>Which it may take</returns>
		public static System.Predicate<CityProfessions.Role> Unkept(Village village, List<ZDO> vikings, int waiting)
		{
			CityPlaces onTheirWay = Kept(village);
			if (onTheirWay.Total == 0)
			{
				return((CityProfessions.Role role) => true);
			}
			CityPlaces left = CityPlaces.Open(CityKind.Of(village), waiting, CityProfessions.FilledIn(village, vikings)).Less(onTheirWay);
			return((CityProfessions.Role role) => role.Dvergr || left.Fits(CityPlaces.ForOne(role.NPC)));
		}

		/// <summary>
		/// Works out how many of a city's places are open to vikings from outside it, once that's settled - it has had
		/// every viking it starts with, every viking missing from it is noted as dead, and the places of its dead have been
		/// handed on (see CityDeaths.AnyWaiting)
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">The vikings it has, as ZDOs</param>
		/// <param name="open">Set to the places, those kept for vikings on their way among them</param>
		/// <returns>False when it isn't settled</returns>
		public static bool FindOpen(Village village, List<ZDO> vikings, out CityPlaces open)
		{
			open = new CityPlaces();
			if (!VillageTravel.Takes(village) || !VillageRespawn.FindVacancies(village, vikings, out int vacancies) || CityDeaths.AnyWaiting(village))
			{
				return(false);
			}
			if (vacancies > 0)
			{
				open = CityPlaces.Open(CityKind.Of(village), vacancies, CityProfessions.FilledIn(village, vikings));
			}
			return(true);
		}

		/// <summary>
		/// Notes on a city's anchor how many of its places are open, once that's settled - call it with the city's upkeep,
		/// and as a viking takes a place. Does nothing for a village
		/// </summary>
		/// <param name="village">The village, whose anchor this client owns</param>
		/// <param name="vikings">The vikings it has, as ZDOs</param>
		public static void Update(Village village, List<ZDO> vikings)
		{
			if (village.IsCity() && FindOpen(village, vikings, out CityPlaces open))
			{
				village.Zdo.Set(OpenPCsKey, open.PCs);
				village.Zdo.Set(OpenNPCsKey, open.NPCs);
				village.Zdo.Set(OpenTotalKey, open.Total);
			}
		}

		/// <summary>
		/// Checks whether a city takes in no one like a viking from outside - a harbor a PC or NPC Dvergr, whose places
		/// there are kept for new ones (see CityPlaces.Open)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="prefab">The viking's prefab's hash</param>
		/// <returns>True when it doesn't</returns>
		public static bool Refuses(Village village, int prefab)
		{
			return(CityKind.Of(village).HasDvergr && VikingCore.IsVillageDvergrPrefab(prefab));
		}

		/// <summary>
		/// Checks whether a viking at a city may get a place there, by the places noted on the city's anchor - one on the
		/// road there any that's open, and one that just turned up only one that isn't kept for others
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking's ZDO</param>
		/// <returns>True when it may</returns>
		public static bool MayJoin(Village village, ZDO viking)
		{
			if (Refuses(village, viking.GetPrefab()))
			{
				return(false);
			}
			CityPlaces open = Noted(village.Zdo);
			return((VillageTravel.OnRoad(viking) ? open : open.Less(Kept(village))).Fits(CityPlaces.ForOne(IsNPC(viking))));
		}

		/// <summary>
		/// Has a viking at a city take a place there when one is open to it - at once on the client running the city, and
		/// otherwise by handing the viking to that client, which does it as it next looks for the viking's village
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <returns>True when it took one</returns>
		public static bool Join(Village village, ZDO viking)
		{
			if (Time.time < nextTry || !VillageTravel.Takes(village) || !MayJoin(village, viking))
			{
				return(false);
			}
			if (!village.IsOwner())
			{
				nextTry = Time.time + TryInterval;
				if (village.Zdo.HasOwner())
				{
					viking.SetOwner(village.Zdo.GetOwner());
				}
				return(false);
			}
			List<ZDO> vikings = VillageRespawn.Census(village);
			bool joined = TakePlace(village, viking, vikings);
			if (joined)
			{
				vikings.Add(viking);
			}
			else
			{
				nextTry = Time.time + TryInterval;
			}
			Update(village, vikings);
			return(joined);
		}

		/// <summary>
		/// Finds the place of a city's dead a viking from outside it would take (see CityPlaces.Choose)
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <param name="prefab">The viking's prefab's hash</param>
		/// <returns>The profession, or None when no place is open to it</returns>
		public static CityProfessions.Profession FindPlace(Village village, List<ZDO> vikings, int prefab)
		{
			if (Refuses(village, prefab) || !FindOpen(village, vikings, out CityPlaces open))
			{
				return(CityProfessions.Profession.None);
			}
			return(CityPlaces.Choose(CityKind.Of(village), open, CityProfessions.FilledIn(village, vikings), VikingCore.IsNPCPrefab(prefab)));
		}

		/// <summary>
		/// Gives a viking from outside a city the place of a dead viking of its kind - the most needed profession open to
		/// it, with a Watch viking's shift, the home that goes with it, and marriage to one waiting for a spouse, as a new
		/// viking would get - and forgets the death, so no new viking comes for it. Whatever it was in a city it lived in
		/// before is behind it, but for its spouse there, whom it stays married to (see CityMarriage.Wed)
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="viking">The viking's ZDO, owned by this client</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <returns>False when no place is open to it, leaving it as it was</returns>
		public static bool TakePlace(Village village, ZDO viking, List<ZDO> vikings)
		{
			CityProfessions.Profession place = FindPlace(village, vikings, viking.GetPrefab());
			if (place == CityProfessions.Profession.None)
			{
				return(false);
			}
			if (CityFolk.IsTownsfolk(viking))
			{
				viking.Set(CityFolk.JarlKey, false);
				CityStandIns.Clear(viking);
			}
			viking.Set(CityFolk.TownsfolkKey, true);
			CityProfessions.Assign(village, viking, place, vikings, false);
			village.Adopt(viking, CityHomes.For(village, viking, vikings) ?? VillageRespawn.RoomiestHome(village, vikings));
			VillageRespawn.FillVacancy(village);
			CityMarriage.Wed(village, viking, vikings);
			Plugin.Log.LogInfo("City: " + TestLog.Name(viking) + " joined the city at " + Coords.Of(village.Farm) + " in a dead viking's place, as " + CityProfessions.NameWithArticle(place) + ((place == CityProfessions.Profession.Watch) ? " on the " + CityProfessions.ShiftOf(viking) + " shift" : ""));
			TestLog.Count("City", "vikings from outside taking a dead viking's place");
			return(true);
		}

		/// <summary>
		/// Checks whether a viking is an NPC viking
		/// </summary>
		/// <param name="viking">Its ZDO</param>
		/// <returns>True when it is</returns>
		private static bool IsNPC(ZDO viking)
		{
			return(VikingCore.IsNPCPrefab(viking.GetPrefab()));
		}
	}
}
