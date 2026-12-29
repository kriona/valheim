using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Dvergr envoy's two mages keeping with the Jarl, each with its escort through the whole visit (see
	/// PLAINS_CITIES.md's Dvergr Envoy) - the Ambassador with the city's Jarl, and the other mage with the Jarl's spouse -
	/// meeting its escort inside the first gate, shaking their hand and walking in to the Jarl's house with them, sitting with
	/// them there, keeping by them through a raid, and walking out to the gate with them as the envoy leaves, shaking
	/// their hand and saying goodbye there. With no escort this client runs, it goes about the visit on its own
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// On a mage keeping with the Jarl, whether it has met its escort to walk in with them, whether it has set off to
		/// leave, and whether it has parted from its escort at the gate
		/// </summary>
		public static readonly int MetEscortKey = "kriona.VikingVillages.envoyMetEscort".GetStableHashCode();
		public static readonly int LeavingKey = "kriona.VikingVillages.envoyLeaving".GetStableHashCode();
		public static readonly int PartedKey = "kriona.VikingVillages.envoyParted".GetStableHashCode();

		/// <summary>
		/// How near its escort a mage has to come to have met them, how near it keeps by them, and how far behind it falls
		/// before it runs to catch up, in meters
		/// </summary>
		private const float EscortMeetReach = 3f;
		private const float EscortFollowReach = 2.5f;
		private const float EscortRunGap = 8f;

		/// <summary>
		/// How far ahead of its escort a mage gets walking out before it waits for them, in meters
		/// </summary>
		private const float EscortLeadGap = 5f;

		/// <summary>
		/// How long a mage waits for its escort at the gate, coming in or going out, before going on alone, in seconds
		/// </summary>
		private const float EscortWaitMax = 120f;

		/// <summary>
		/// When it started waiting for its escort at the gate, in Time.time seconds, or -1 while it isn't
		/// </summary>
		private float escortWaitSince = -1f;

		/// <summary>
		/// Whether it couldn't get to the gate to meet its escort, so walks on to its spot alone
		/// </summary>
		private bool gateWalkFailed;

		/// <summary>
		/// When it started walking in after its escort on this client, in Time.time seconds, or -1 when it hasn't
		/// </summary>
		private float escortInSince = -1f;

		/// <summary>
		/// Whether it has come into the Jarl's house with its escort or given up following them there, so walks on to its
		/// spot, and whether it has parted from them as it leaves, or given up on them
		/// </summary>
		private bool inWithEscort;
		private bool partedFromEscort;

		/// <summary>
		/// The escort it keeps with, as last looked up, and when it looks again, in Time.time seconds - looked up at most
		/// every EscortLook seconds, since whether it may fight is asked often
		/// </summary>
		private VillageLife escortLooked;
		private float nextEscortLook;
		private const float EscortLook = 1f;

		/// <summary>
		/// Checks whether it's the envoy's Ambassador (see EnvoyAmbassador.Is)
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsAmbassador()
		{
			return(EnvoyAmbassador.Is(Zdo()));
		}

		/// <summary>
		/// Checks whether it's one of the envoy's mages keeping with a city's Jarl, which have an escort - the Ambassador,
		/// with the Jarl, and the other mage, with the Jarl's spouse
		/// </summary>
		/// <returns>True when it is</returns>
		private bool Escorted()
		{
			return(character != null && Role() == Envoy.MageRole && CityTask() == Envoy.CityJarl);
		}

		/// <summary>
		/// Finds the escort it keeps with - its city's Jarl for the Ambassador, and the Jarl's spouse for the other mage,
		/// when this client runs them, looked up every EscortLook seconds
		/// </summary>
		/// <returns>The escort's life, or null for any other of the envoy, with no escort here, or in a city without the
		/// Jarl's house to sit in with them</returns>
		private VillageLife Escort()
		{
			if (Time.time >= nextEscortLook)
			{
				nextEscortLook = Time.time + EscortLook;
				escortLooked = null;
				if (village != null && village.IsCity() && Zdo() != null && Escorted() && CityHomes.HouseOf(village, CityProfessions.Profession.Jarl, out VillagePaths.House _))
				{
					escortLooked = (IsAmbassador() ? VillageLife.CityHost(village, CityProfessions.Profession.Jarl) : VillageLife.JarlSpouseIn(village));
				}
			}
			if (escortLooked != null && (escortLooked.Body() == null || escortLooked.Body().IsDead()))
			{
				escortLooked = null;
			}
			return(escortLooked);
		}

		/// <summary>
		/// Adds the name of its city's Jarl to the values its lines are filled in with, for the Ambassador's lines that
		/// speak of the Jarl (see EnvoySpeech.JarlToken) - "" for any other of the envoy, or with the Jarl not loaded here,
		/// which leaves those lines out
		/// </summary>
		/// <param name="values">The values, by token</param>
		/// <returns>The same values</returns>
		internal Dictionary<string, string> WithJarl(Dictionary<string, string> values)
		{
			values[EnvoySpeech.JarlToken] = ((village != null && IsAmbassador()) ? VillageLife.CityJarlName(village) : "");
			return(values);
		}

		/// <summary>
		/// Names it for the log - the Ambassador or the other mage keeping with the Jarl
		/// </summary>
		/// <returns>Its name and title</returns>
		private string EscortedName()
		{
			return(LogName() + (IsAmbassador() ? ", the Ambassador," : ", the Ambassador's fellow mage,"));
		}

		/// <summary>
		/// Finds a city's envoy's mage keeping with the Jarl, loaded on this client - the Ambassador, or the other mage
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="second">Whether to find the other mage, which the Jarl's spouse escorts, rather than the
		/// Ambassador</param>
		/// <returns>Its life, or null</returns>
		private static EnvoyLife EscortedMage(Village city, bool second)
		{
			return(All.Find((EnvoyLife envoy) => envoy.Visits(city) && !envoy.Gone() && envoy.Escorted() && envoy.IsAmbassador() != second));
		}

		/// <summary>
		/// Checks whether a city's Ambassador, or the other mage, is still coming in on its own - not yet met its escort
		/// nor come to its spot - so its escort keeps waiting at the gate for them
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="second">Whether it's the other mage, rather than the Ambassador</param>
		/// <returns>True when it is</returns>
		private static bool EscortedComing(Village city, bool second)
		{
			EnvoyLife mage = EscortedMage(city, second);
			return(mage != null && !mage.Zdo().GetBool(MetEscortKey) && !mage.Zdo().GetBool(Envoy.ArrivedKey));
		}

		/// <summary>
		/// Finds a city's Ambassador, or the other mage, walking in with its escort - having met them, and not yet come to
		/// its spot
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="second">Whether it's the other mage, rather than the Ambassador</param>
		/// <returns>Its life, or null when it isn't</returns>
		public static EnvoyLife EscortedIn(Village city, bool second)
		{
			EnvoyLife mage = EscortedMage(city, second);
			return((mage != null && mage.Zdo().GetBool(MetEscortKey) && !mage.Zdo().GetBool(Envoy.ArrivedKey)) ? mage : null);
		}

		/// <summary>
		/// Finds a city's Ambassador, or the other mage, for its escort to see out to the gate - set off to leave, with
		/// none of the envoy dead, and not yet parted from them
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="second">Whether it's the other mage, rather than the Ambassador</param>
		/// <returns>Its life, or null when there's none</returns>
		public static EnvoyLife SeenOff(Village city, bool second)
		{
			EnvoyLife mage = EscortedMage(city, second);
			if (mage == null)
			{
				return(null);
			}
			ZDO zdo = mage.Zdo();
			return((zdo.GetBool(LeavingKey) && !zdo.GetBool(PartedKey) && zdo.GetVec3(Envoy.LostKey, Vector3.zero) == Vector3.zero) ? mage : null);
		}

		/// <summary>
		/// Finds the spot inside the city's first gate where its escort waits for it and sees it off - the Jarl's, or
		/// beside it, the spouse's
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>False when the city's plan has no gate</returns>
		private bool EscortGateSpot(out Vector3 spot)
		{
			return(VillageLife.EnvoyGateSpot(village, !IsAmbassador(), out spot));
		}

		/// <summary>
		/// Walks after its escort, keeping within EscortFollowReach of them and running when it falls more than
		/// EscortRunGap behind, facing them once it's near - or shut out of the city at night, calling at a gate to be let
		/// in to them (see CallAtCityGate)
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="escort">The escort's life</param>
		private void FollowEscort(float dt, VillageLife escort)
		{
			Vector3 at = escort.transform.position;
			float distance = Utils.DistanceXZ(at, transform.position);
			if (distance <= EscortFollowReach)
			{
				Face(at);
				return;
			}
			if (CallAtCityGate(dt, at))
			{
				return;
			}
			ai.MoveTo(dt, at, EscortFollowReach - 0.5f, distance > EscortRunGap);
		}

		/// <summary>
		/// Comes in with its escort, when it's a mage keeping with the Jarl and this client runs its escort - walking to
		/// the spot inside the gate where they wait, and waiting there for them up to EscortWaitMax, until it comes within
		/// EscortMeetReach of them, then shaking their hand (see VillageLife.ShakeHandsWith) and walking after them to the
		/// Jarl's house, for up to Envoy.EscortInMax before walking on alone
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it's coming in with its escort, false once it walks on to its spot alone or in the Jarl's
		/// house</returns>
		private bool ArriveWithEscort(float dt)
		{
			VillageLife escort = Escort();
			ZDO zdo = Zdo();
			if (escort == null || zdo == null)
			{
				return(false);
			}
			if (!zdo.GetBool(MetEscortKey))
			{
				if (escortWaitSince >= 0f && Time.time - escortWaitSince > EscortWaitMax)
				{
					return(false);
				}
				if (Utils.DistanceXZ(escort.transform.position, transform.position) <= EscortMeetReach)
				{
					zdo.Set(MetEscortKey, true);
					Face(escort.transform.position);
					Plugin.Log.LogInfo(EscortedName() + " meets " + escort.LogName() + " to walk in to " + VillageNames.Get(village));
					escort.ShakeHandsWith(character, (IsAmbassador() ? "as the Dvergr Ambassador arrives" : "as the Ambassador's fellow mage arrives"));
					return(true);
				}
				if (gateWalkFailed || !EscortGateSpot(out Vector3 gate))
				{
					return(false);
				}
				if (!Walk(dt, gate, SpotReach))
				{
					return(true);
				}
				if (walkFailed)
				{
					// Its walk on to its spot is another, which hasn't failed
					gateWalkFailed = true;
					walkFailed = false;
					return(false);
				}
				if (escortWaitSince < 0f)
				{
					escortWaitSince = Time.time;
				}
				Face(escort.transform.position);
				return(true);
			}
			if (inWithEscort)
			{
				return(false);
			}
			if (CityHouse(CityProfessions.Profession.Jarl, out VillagePaths.House house) && Village.InHouse(house, escort.transform.position, 0f) && Village.InHouse(house, transform.position, 0f))
			{
				inWithEscort = true;
				return(false);
			}
			if (escortInSince < 0f)
			{
				escortInSince = Time.time;
			}
			if (Envoy.EscortInOver(escortInSince, Time.time))
			{
				inWithEscort = true;
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo(EscortedName() + " gives up walking in to the Jarl's house with " + escort.LogName() + " after " + Envoy.EscortInMax.ToString("F0") + "s, at " + Coords.Of(transform.position) + ", and walks on alone");
				}
				TestLog.Count("City", "Dvergr envoy mages giving up walking in with their escort");
				return(false);
			}
			FollowEscort(dt, escort);
			return(true);
		}

		/// <summary>
		/// Walks out to the gate with its escort as the envoy leaves, when it's a mage keeping with the Jarl, none of the
		/// envoy has died and this client runs its escort - waiting for them whenever it gets more than EscortLeadGap
		/// ahead, up to EscortWaitMax in all - then shakes their hand there (see ShakeAtGate) and parts from them
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it's walking out with its escort, false once it has parted from them</returns>
		private bool LeaveWithEscort(float dt)
		{
			if (partedFromEscort)
			{
				return(false);
			}
			ZDO zdo = Zdo();
			VillageLife escort = Escort();
			bool lost = (zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero);
			if (escort == null || lost || !EscortGateSpot(out Vector3 gate))
			{
				PartFromEscort(zdo, false);
				return(false);
			}
			if (!zdo.GetBool(LeavingKey))
			{
				zdo.Set(LeavingKey, true);
				escortWaitSince = Time.time;
				Plugin.Log.LogInfo(EscortedName() + " walks out to the gate with " + escort.LogName());
			}
			bool atGate = (Utils.DistanceXZ(transform.position, gate) <= SpotReach * 2f);
			if (atGate && ShakeAtGate(escort))
			{
				Face(escort.transform.position);
				return(true);
			}
			if (atGate || Time.time - escortWaitSince > EscortWaitMax)
			{
				PartFromEscort(zdo, true);
				return(false);
			}
			if (Utils.DistanceXZ(escort.transform.position, transform.position) > EscortLeadGap)
			{
				Face(escort.transform.position);
				return(true);
			}
			ai.MoveTo(dt, gate, SpotReach, false);
			return(true);
		}

		/// <summary>
		/// Parts from its escort as it leaves, noting it so they stop seeing it out - its goodbye is said as it walks on
		/// out (see RunLeave)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="atGate">Whether it walked out to the gate with its escort</param>
		private void PartFromEscort(ZDO zdo, bool atGate)
		{
			partedFromEscort = true;
			if (zdo.GetBool(LeavingKey))
			{
				zdo.Set(PartedKey, true);
			}
			if (atGate)
			{
				Plugin.Log.LogInfo(EscortedName() + " parts from its escort at the gate");
			}
		}

		/// <summary>
		/// Keeps by its escort through a raid, while they aren't sitting with the envoy - picking again once the raid is
		/// over, they sit down again, or it has no escort here
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunFollowEscort(float dt)
		{
			VillageLife escort = Escort();
			if (escort == null || !VillageRaids.On(village) || escort.HostsEnvoyNow())
			{
				SetDoing(Doing.Choose);
				return;
			}
			FollowEscort(dt, escort);
		}
	}
}
