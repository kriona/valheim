using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Dvergr envoy's Ambassador, its 2-star mage, keeping with the city's Jarl through the whole visit (see
	/// CITIES.md's Dvergr Envoy) - meeting the Jarl inside the first gate, shaking their hand and walking in to the Jarl's
	/// house with them, sitting with them there, keeping by them through a raid and out of the city's calls to fight
	/// unless the Jarl is fighting, and walking out to the gate with them as the envoy leaves, shaking their hand and
	/// saying goodbye there. With no Jarl this
	/// client runs, it goes about the visit on its own
	/// </summary>
	internal partial class EnvoyLife
	{
		/// <summary>
		/// On the Ambassador, whether it has met the Jarl to walk in with them, whether it has set off to leave, and
		/// whether it has parted from the Jarl at the gate
		/// </summary>
		public static readonly int MetJarlKey = "kriona.VikingVillages.envoyMetJarl".GetStableHashCode();
		public static readonly int LeavingKey = "kriona.VikingVillages.envoyLeaving".GetStableHashCode();
		public static readonly int PartedKey = "kriona.VikingVillages.envoyParted".GetStableHashCode();

		/// <summary>
		/// How near the Jarl the Ambassador has to come to have met them, how near it keeps by them, and how far behind it
		/// falls before it runs to catch up, in meters
		/// </summary>
		private const float JarlMeetReach = 3f;
		private const float JarlFollowReach = 2.5f;
		private const float JarlRunGap = 8f;

		/// <summary>
		/// How far ahead of the Jarl the Ambassador gets walking out before it waits for them, in meters
		/// </summary>
		private const float JarlLeadGap = 5f;

		/// <summary>
		/// How long the Ambassador waits for the Jarl at the gate, coming in or going out, before going on alone, in
		/// seconds
		/// </summary>
		private const float JarlWaitMax = 120f;

		/// <summary>
		/// When it started waiting for the Jarl at the gate, in Time.time seconds, or -1 while it isn't
		/// </summary>
		private float jarlWaitSince = -1f;

		/// <summary>
		/// Whether it has come into the Jarl's house with them, so walks on to its spot, and whether it has parted from
		/// them as it leaves, or given up on them
		/// </summary>
		private bool inWithJarl;
		private bool partedFromJarl;

		/// <summary>
		/// The Jarl the Ambassador keeps with, as last looked up, and when it looks again, in Time.time seconds - looked up
		/// at most every JarlLook seconds, since whether it may fight is asked often
		/// </summary>
		private VillageLife jarlLooked;
		private float nextJarlLook;
		private const float JarlLook = 1f;

		/// <summary>
		/// Checks whether it's the envoy's Ambassador - the 2-star mage keeping with a city's Jarl
		/// </summary>
		/// <returns>True when it is</returns>
		public bool IsAmbassador()
		{
			return(character != null && Role() == Envoy.MageRole && CityTask() == Envoy.CityJarl && character.GetLevel() == Envoy.TwoStarLevel);
		}

		/// <summary>
		/// Finds the Jarl the Ambassador keeps with - its city's Jarl, when this client runs them, looked up every JarlLook
		/// seconds
		/// </summary>
		/// <returns>The Jarl's life, or null for any other of the envoy, or with no Jarl here</returns>
		private VillageLife AmbassadorJarl()
		{
			if (Time.time >= nextJarlLook)
			{
				nextJarlLook = Time.time + JarlLook;
				jarlLooked = ((village != null && village.IsCity() && Zdo() != null && IsAmbassador()) ? VillageLife.CityHost(village, CityProfessions.Profession.Jarl) : null);
			}
			if (jarlLooked != null && (jarlLooked.Body() == null || jarlLooked.Body().IsDead()))
			{
				jarlLooked = null;
			}
			return(jarlLooked);
		}

		/// <summary>
		/// Finds a city's envoy's Ambassador loaded on this client
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>Its life, or null</returns>
		private static EnvoyLife AmbassadorIn(Village city)
		{
			return(All.Find((EnvoyLife envoy) => envoy.Visits(city) && !envoy.Gone() && envoy.IsAmbassador()));
		}

		/// <summary>
		/// Checks whether a city's Ambassador is still coming in on its own - not yet met the Jarl nor come to its spot -
		/// so the Jarl keeps waiting at the gate for them
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>True when it is</returns>
		private static bool AmbassadorComing(Village city)
		{
			EnvoyLife ambassador = AmbassadorIn(city);
			return(ambassador != null && !ambassador.Zdo().GetBool(MetJarlKey) && !ambassador.Zdo().GetBool(Envoy.ArrivedKey));
		}

		/// <summary>
		/// Finds a city's Ambassador walking in with the Jarl - having met them, and not yet come to its spot
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>Its life, or null when it isn't</returns>
		public static EnvoyLife EscortedIn(Village city)
		{
			EnvoyLife ambassador = AmbassadorIn(city);
			return((ambassador != null && ambassador.Zdo().GetBool(MetJarlKey) && !ambassador.Zdo().GetBool(Envoy.ArrivedKey)) ? ambassador : null);
		}

		/// <summary>
		/// Finds a city's Ambassador for the Jarl to see out to the gate - set off to leave, with none of the envoy dead,
		/// and not yet parted from the Jarl
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>Its life, or null when there's none</returns>
		public static EnvoyLife SeenOff(Village city)
		{
			EnvoyLife ambassador = AmbassadorIn(city);
			if (ambassador == null)
			{
				return(null);
			}
			ZDO zdo = ambassador.Zdo();
			return((zdo.GetBool(LeavingKey) && !zdo.GetBool(PartedKey) && zdo.GetVec3(Envoy.LostKey, Vector3.zero) == Vector3.zero) ? ambassador : null);
		}

		/// <summary>
		/// Checks whether the Ambassador may fight now, when it has the Jarl here to keep with - through a raid, or while
		/// the Jarl is fighting, so the city's calls for more to fight don't take it from the Jarl's side
		/// </summary>
		/// <param name="fights">Whether it may</param>
		/// <returns>False for any other of the envoy, or with no Jarl here, for the envoy's own rules to decide</returns>
		private bool AmbassadorMayFight(out bool fights)
		{
			fights = false;
			VillageLife jarl = AmbassadorJarl();
			if (jarl == null)
			{
				return(false);
			}
			fights = (VillageRaids.On(village) || jarl.InFight());
			return(true);
		}

		/// <summary>
		/// Walks after the Jarl, keeping within JarlFollowReach of them and running when it falls more than JarlRunGap
		/// behind, facing them once it's near
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <param name="jarl">The Jarl's life</param>
		private void FollowJarl(float dt, VillageLife jarl)
		{
			Vector3 at = jarl.transform.position;
			float distance = Utils.DistanceXZ(at, transform.position);
			if (distance <= JarlFollowReach)
			{
				Face(at);
				return;
			}
			ai.MoveTo(dt, at, JarlFollowReach - 0.5f, distance > JarlRunGap);
		}

		/// <summary>
		/// Comes in with the Jarl, when it's the Ambassador and this client runs the Jarl - walking to the spot inside the
		/// gate where the Jarl waits, and waiting there for them up to JarlWaitMax, until it comes within JarlMeetReach of
		/// them, then shaking their hand (see VillageLife.ShakeHandsWith) and walking after them to their house
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it's coming in with the Jarl, false once it walks on to its spot alone or in the Jarl's
		/// house</returns>
		private bool ArriveWithJarl(float dt)
		{
			VillageLife jarl = AmbassadorJarl();
			ZDO zdo = Zdo();
			if (jarl == null || zdo == null)
			{
				return(false);
			}
			if (!zdo.GetBool(MetJarlKey))
			{
				if (jarlWaitSince >= 0f && Time.time - jarlWaitSince > JarlWaitMax)
				{
					return(false);
				}
				if (Utils.DistanceXZ(jarl.transform.position, transform.position) <= JarlMeetReach)
				{
					zdo.Set(MetJarlKey, true);
					Face(jarl.transform.position);
					Plugin.Log.LogInfo(LogName() + ", the Ambassador, meets " + jarl.LogName() + " to walk in to " + VillageNames.Get(village));
					jarl.ShakeHandsWith(character, "as the Dvergr Ambassador arrives");
					return(true);
				}
				if (!VillageLife.EnvoyGateSpot(village, out Vector3 gate) || walkFailed)
				{
					return(false);
				}
				if (!Walk(dt, gate, SpotReach))
				{
					return(true);
				}
				if (walkFailed)
				{
					return(false);
				}
				if (jarlWaitSince < 0f)
				{
					jarlWaitSince = Time.time;
				}
				Face(jarl.transform.position);
				return(true);
			}
			if (inWithJarl)
			{
				return(false);
			}
			if (CityHouse(CityProfessions.Profession.Jarl, out VillagePaths.House house) && Village.InHouse(house, jarl.transform.position, 0f) && Village.InHouse(house, transform.position, 0f))
			{
				// Its walk on to its spot gets the time a walk is given
				inWithJarl = true;
				doingSince = Time.time;
				return(false);
			}
			FollowJarl(dt, jarl);
			return(true);
		}

		/// <summary>
		/// Walks out to the gate with the Jarl as the envoy leaves, when it's the Ambassador, none of the envoy has died
		/// and this client runs the Jarl - waiting for them whenever it gets more than JarlLeadGap ahead, up to JarlWaitMax
		/// in all - then shakes their hand there (see ShakeAtGate) and parts from them
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True while it's walking out with the Jarl, false once it has parted from them</returns>
		private bool LeaveWithJarl(float dt)
		{
			if (partedFromJarl)
			{
				return(false);
			}
			ZDO zdo = Zdo();
			VillageLife jarl = AmbassadorJarl();
			bool lost = (zdo.GetVec3(Envoy.LostKey, Vector3.zero) != Vector3.zero);
			if (jarl == null || lost || !VillageLife.EnvoyGateSpot(village, out Vector3 gate))
			{
				PartFromJarl(zdo, false);
				return(false);
			}
			if (!zdo.GetBool(LeavingKey))
			{
				zdo.Set(LeavingKey, true);
				jarlWaitSince = Time.time;
				Plugin.Log.LogInfo(LogName() + ", the Ambassador, walks out to the gate with " + jarl.LogName());
			}
			bool atGate = (Utils.DistanceXZ(transform.position, gate) <= SpotReach * 2f);
			if (atGate && ShakeAtGate(jarl))
			{
				Face(jarl.transform.position);
				return(true);
			}
			if (atGate || Time.time - jarlWaitSince > JarlWaitMax)
			{
				PartFromJarl(zdo, true);
				return(false);
			}
			if (Utils.DistanceXZ(jarl.transform.position, transform.position) > JarlLeadGap)
			{
				Face(jarl.transform.position);
				return(true);
			}
			ai.MoveTo(dt, gate, SpotReach, false);
			return(true);
		}

		/// <summary>
		/// Parts from the Jarl as it leaves, noting it so the Jarl stops seeing it out - its goodbye is said as it walks on
		/// out (see RunLeave)
		/// </summary>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="atGate">Whether it walked out to the gate with the Jarl</param>
		private void PartFromJarl(ZDO zdo, bool atGate)
		{
			partedFromJarl = true;
			if (zdo.GetBool(LeavingKey))
			{
				zdo.Set(PartedKey, true);
			}
			if (atGate)
			{
				Plugin.Log.LogInfo(LogName() + ", the Ambassador, parts from the Jarl at the gate");
			}
		}

		/// <summary>
		/// Keeps by the Jarl through a raid, while the Jarl isn't sitting with the envoy - picking again once the raid is
		/// over, the Jarl sits down again, or it has no Jarl here
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		private void RunFollowJarl(float dt)
		{
			VillageLife jarl = AmbassadorJarl();
			if (jarl == null || !VillageRaids.On(village) || jarl.HostsEnvoyNow())
			{
				SetDoing(Doing.Choose);
				return;
			}
			FollowJarl(dt, jarl);
		}
	}
}
