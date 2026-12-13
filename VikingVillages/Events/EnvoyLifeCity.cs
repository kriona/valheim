using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The day of one of a Dvergr envoy in a city (see CITIES.md's Dvergr Envoy) - two of its mages keeping with the
	/// Merchant in their shop and two with the Jarl in their house, talking with them, and its rogues and Dvergr vikings
	/// strolling the city - the Dvergr vikings its farms too - and going into its shops, but the Merchant's, to talk with
	/// the shopkeepers, and its Dvergr vikings and rogues sitting a while in its taverns (see EnvoyLifeTavern)
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// How likely a mage keeping with the Merchant or the Jarl is to talk with them, or to stand at its spot, when it
		/// picks what to do
		/// </summary>
		private const float HostTalkWeight = 50f;
		private const float HostSpotWeight = 50f;

		/// <summary>
		/// How likely one strolling the city is to go into one of its shops, to stroll, to talk with whoever's near, and
		/// to stand about, when it picks what to do
		/// </summary>
		private const float ShopVisitWeight = 30f;
		private const float CityStrollWeight = 40f;
		private const float CityTalkWeight = 20f;
		private const float CityIdleWeight = 15f;

		/// <summary>
		/// How near the shopkeeper one in a shop looks for them to talk with, in meters
		/// </summary>
		private const float ShopTalkReach = 10f;

		/// <summary>
		/// How far apart the mages keeping with the Merchant or the Jarl stand, around their spot in the house, in meters
		/// </summary>
		private const float HouseSpread = 1.5f;

		/// <summary>
		/// How many spots in the city one strolling tries before standing about instead
		/// </summary>
		private const int StrollTries = 6;

		/// <summary>
		/// The shopkeepers whose shops one strolling the city goes into - every shopkeeper but the Merchant
		/// </summary>
		private static readonly CityProfessions.Profession[] VisitedShops = { CityProfessions.Profession.Baker, CityProfessions.Profession.Chef, CityProfessions.Profession.Brewer, CityProfessions.Profession.Smith, CityProfessions.Profession.Weaver };

		/// <summary>
		/// Its spot in the house of the one it keeps with, once picked, and whether it has gone into a shop to talk with
		/// the shopkeeper
		/// </summary>
		private Vector3 houseSpot;
		private bool hasHouseSpot;
		private bool inShop;

		/// <summary>
		/// Gets what it does in a city (see Envoy.CityTaskOf)
		/// </summary>
		/// <returns>What it does, or Envoy.CityStroll outside a city</returns>
		public int CityTask()
		{
			return((village != null && village.IsCity() && Zdo() != null) ? Zdo().GetInt(Envoy.CityTaskKey, Envoy.CityStroll) : Envoy.CityStroll);
		}

		/// <summary>
		/// Checks whether any of an envoy is in a city's Merchant's shop or the Jarl's house, keeping with them - come to
		/// the city and not yet leaving
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="task">Who they keep with (see Envoy.CityMerchant and Envoy.CityJarl)</param>
		/// <returns>True when one is</returns>
		public static bool Keeping(Village city, int task)
		{
			return(All.Exists((EnvoyLife envoy) => envoy.Visits(city) && !envoy.Gone() && envoy.CityTask() == task && envoy.Zdo().GetBool(Envoy.ArrivedKey) && envoy.doing != Doing.Leave));
		}

		/// <summary>
		/// Checks whether a city viking of a profession has an envoy's mages keeping with them - the Merchant, or the Jarl
		/// once the Ambassador has met them at the gate or come in alone, from when the two walk in together (see
		/// EscortedIn)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="profession">The viking's profession</param>
		/// <returns>True when it does</returns>
		public static bool Hosts(Village city, CityProfessions.Profession profession)
		{
			if (profession == CityProfessions.Profession.Merchant)
			{
				return(Keeping(city, Envoy.CityMerchant));
			}
			if (profession != CityProfessions.Profession.Jarl)
			{
				return(false);
			}
			return(HostsWithJarl(city, false));
		}

		/// <summary>
		/// Checks whether the Jarl, or the Jarl's spouse, has the envoy's mages keeping with them in the Jarl's house - once
		/// the mage they escort, the Ambassador or the other mage, has met them at the gate or come in alone, from when the
		/// two walk in together (see EscortedIn)
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="spouse">Whether it's the Jarl's spouse, rather than the Jarl</param>
		/// <returns>True when they do</returns>
		public static bool HostsWithJarl(Village city, bool spouse)
		{
			return((Keeping(city, Envoy.CityJarl) && !EscortedComing(city, spouse)) || EscortedIn(city, spouse) != null);
		}

		/// <summary>
		/// Checks whether a city viking is married or engaged to the Jarl - the Merchant aside, who keeps with the
		/// envoy's mages in their own shop
		/// </summary>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it is</returns>
		public static bool IsJarlSpouse(ZDO zdo)
		{
			if (zdo == null || ZDOMan.instance == null)
			{
				return(false);
			}
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (profession == CityProfessions.Profession.Jarl || profession == CityProfessions.Profession.Merchant)
			{
				return(false);
			}
			ZDOID id = zdo.GetZDOID(CityMarriage.SpouseKey);
			ZDO spouse = ((id != ZDOID.None) ? ZDOMan.instance.GetZDO(id) : null);
			return(spouse != null && CityProfessions.Of(spouse) == CityProfessions.Profession.Jarl);
		}

		/// <summary>
		/// Checks whether a city viking stays home for a Dvergr envoy, going on no quest - the Merchant while the envoy's
		/// mages keep with them, and the Jarl and the Jarl's spouse from the morning the envoy is expected until they've
		/// seen the mages they escort out
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="zdo">The viking's ZDO</param>
		/// <returns>True when it does</returns>
		public static bool KeepsHome(Village city, ZDO zdo)
		{
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (profession == CityProfessions.Profession.Merchant)
			{
				return(Hosts(city, profession));
			}
			if (profession != CityProfessions.Profession.Jarl && !IsJarlSpouse(zdo))
			{
				return(false);
			}
			return(VillageEvents.Expected(city, EnvoyEvent.Event) || Arriving(city) || Hosts(city, CityProfessions.Profession.Jarl) || SeenOff(city, false) != null || SeenOff(city, true) != null);
		}

		/// <summary>
		/// Checks whether an envoy is on its way into a city - some of it there, not yet come to its spots. A Dvergr
		/// traveler isn't one of an envoy
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when it is</returns>
		public static bool Arriving(Village city)
		{
			return(All.Exists((EnvoyLife envoy) => envoy.Visits(city) && !envoy.Gone() && !envoy.IsTraveler() && !envoy.Zdo().GetBool(Envoy.ArrivedKey)));
		}

		/// <summary>
		/// Lists the envoy's ones keeping with the Merchant or the Jarl that are loaded
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="task">Who they keep with (see Envoy.CityMerchant and Envoy.CityJarl)</param>
		/// <returns>Them</returns>
		public static List<EnvoyLife> KeepingWith(Village city, int task)
		{
			return(All.FindAll((EnvoyLife envoy) => envoy.Visits(city) && !envoy.Gone() && envoy.CityTask() == task));
		}

		/// <summary>
		/// Finds a building of the city's by the profession whose it is
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="house">The building's house</param>
		/// <returns>False when the city has none</returns>
		private bool CityHouse(CityProfessions.Profession profession, out VillagePaths.House house)
		{
			house = default(VillagePaths.House);
			string design = CityHomes.DesignFor(profession, true);
			foreach (CityHomes.Place place in CityHomes.Places(village))
			{
				if (CityDesigns.Is(place.Design, design))
				{
					house = place.House;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Gets the spot of one keeping with the Merchant or the Jarl - in the Merchant's shop or the Jarl's house, in a
		/// small ring around a spot on its floor
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False for one strolling the city, or a city without that house</returns>
		private bool CitySpot(out Vector3 spot)
		{
			spot = Vector3.zero;
			int task = CityTask();
			if (task == Envoy.CityStroll)
			{
				return(false);
			}
			if (!hasHouseSpot)
			{
				if (!CityHouse((task == Envoy.CityMerchant) ? CityProfessions.Profession.Merchant : CityProfessions.Profession.Jarl, out VillagePaths.House house))
				{
					return(false);
				}
				Vector3 floor = VillageLife.FloorSpot(house);
				houseSpot = Envoy.RingSpot(floor, house.Center, Zdo().GetInt(Envoy.IndexKey, 0), Envoy.CityMages, HouseSpread);
				if (Pathfinding.instance != null && NavmeshPoints.FindValidPoint(out Vector3 valid, houseSpot, 1f, Pathfinding.AgentType.Humanoid))
				{
					houseSpot = valid;
				}
				hasHouseSpot = true;
			}
			spot = houseSpot;
			return(true);
		}

		/// <summary>
		/// Picks what it does by day in a city - one keeping with the Merchant or the Jarl talking with them, once they've
		/// come to their place in their house, or standing at its spot there, and one strolling the city going into a shop, talking with the shopkeeper once it's
		/// in one, strolling, talking with whoever's near or standing about - and a Dvergr viking or rogue sitting a while
		/// in a tavern too, when one has a free chair (see PickTavernSeat)
		/// </summary>
		private void ChooseInCity()
		{
			int task = CityTask();
			if (task != Envoy.CityStroll)
			{
				VillageLife host = VillageLife.CityHost(village, (task == Envoy.CityMerchant) ? CityProfessions.Profession.Merchant : CityProfessions.Profession.Jarl);
				bool free = (host != null && host.HostsEnvoySettled() && Utils.DistanceXZ(host.transform.position, transform.position) <= ShopTalkReach);
				if (free && Random.value * (HostTalkWeight + HostSpotWeight) < HostTalkWeight)
				{
					// The Jarl is an Elsa whatever their byname, and the Dvergr talk of the cold with her among the rest
					bool elsa = (task == Envoy.CityJarl && VikingNames.IsElsa(VikingNames.Get(host.Body())));
					string[][] talks = ((task == Envoy.CityMerchant) ? EnvoySpeech.MerchantTalks : EnvoySpeech.JarlTalksFor(IsAmbassador(), elsa));
					string[] lines = EnvoySpeech.PickTalk(talks, EnvoySpeech.WithMage(EnvoySpeech.Values("", VillageNames.Get(village), "", "", FromAshlands()), Utils.GetPrefabName(gameObject)));
					if (lines != null)
					{
						EnvoyTalk session = new EnvoyTalk(character, host.Body(), true, lines);
						host.JoinEnvoyTalk(session);
						talk = session;
						SetDoing(Doing.Talk);
						return;
					}
				}
				until = -1f;
				SetDoing(Doing.Spot);
				return;
			}
			if (inShop)
			{
				inShop = false;
				VillageLife keeper = FindVillager(true);
				if (keeper != null && Utils.DistanceXZ(keeper.transform.position, transform.position) <= ShopTalkReach)
				{
					StartTalk(keeper);
					return;
				}
			}
			VillageLife partner = FindVillager(false);
			float talkWeight = ((partner != null) ? CityTalkWeight : 0f);
			float tavernWeight = (SitsInTaverns() ? TavernWeight : 0f);
			float roll = Random.value * (tavernWeight + ShopVisitWeight + CityStrollWeight + talkWeight + CityIdleWeight);
			if (roll < tavernWeight)
			{
				if (PickTavernSeat())
				{
					SetDoing(Doing.TavernSit);
					return;
				}
				roll = tavernWeight + Random.value * (ShopVisitWeight + CityStrollWeight + talkWeight + CityIdleWeight);
			}
			roll -= tavernWeight;
			if (roll < ShopVisitWeight)
			{
				CityProfessions.Profession shop = VisitedShops[Random.Range(0, VisitedShops.Length)];
				if (CityHouse(shop, out VillagePaths.House house))
				{
					strollTo = VillageLife.FloorSpot(house);
					hasStroll = true;
					inShop = true;
					SetDoing(Doing.Stroll);
					return;
				}
			}
			roll -= ShopVisitWeight;
			if (roll < CityStrollWeight)
			{
				hasStroll = CityStrollSpot(out strollTo);
				SetDoing(Doing.Stroll);
				return;
			}
			roll -= CityStrollWeight;
			if (roll < talkWeight)
			{
				StartTalk(partner);
				return;
			}
			until = Time.time + Random.Range(IdleTimeMin, IdleTimeMax);
			SetDoing(Doing.Idle);
		}

		/// <summary>
		/// Picks a spot to stroll to - open ground within the walls for a rogue, and the city's farms too for a Dvergr
		/// viking (see CityRange)
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False when it found none</returns>
		private bool CityStrollSpot(out Vector3 spot)
		{
			CityRange.Range range = ((Role() == Envoy.VikingRole) ? CityRange.Range.CityAndFarm : CityRange.Range.City);
			for (int i = 0; i < StrollTries; i++)
			{
				if (village.RandomOpenSpot(out spot) && CityRange.Allows(village, range, spot))
				{
					return(true);
				}
			}
			spot = Vector3.zero;
			return(false);
		}
	}
}
