using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Guests who come to a city together and are shut out at night (see CITIES.md's Gates) - a Dvergr envoy, or a
	/// wandering trader and their guard. One of those near a gate shouts and waves for all of them while the others wait
	/// beside them, and each keeps the gate open for themselves until they're through it (see CityGateHolds), so it
	/// doesn't close between them
	/// </summary>
	internal static class CityGateParty
	{
		/// <summary>
		/// When a guest last called at a gate for their party, in ZNet time ticks, kept on their ZDO so the clients that
		/// run the others see it
		/// </summary>
		private static readonly int CalledKey = "kriona.VikingVillages.gateCalled".GetStableHashCode();

		/// <summary>
		/// How long the rest of a party leave the calling to the one who last called, in seconds - longer than that one
		/// waits before calling again
		/// </summary>
		internal const float QuietFor = VillageLife.GateCallAgain + 5f;

		/// <summary>
		/// How long after being due to call one hearing another of the party looks again, and how much longer each of a
		/// party waits before first calling than the one before them, in seconds
		/// </summary>
		internal const float HearAgain = 2f;
		internal const float FirstCallGap = 4f;

		/// <summary>
		/// Notes that a guest called at a gate, when they have a party to call for
		/// </summary>
		/// <param name="guest">The guest, or any viking calling at a gate, owned by this client</param>
		internal static void NoteCall(Character guest)
		{
			if (Others(guest).Count > 0)
			{
				guest.m_nview.GetZDO().Set(CalledKey, NetTime.Now());
			}
		}

		/// <summary>
		/// Checks whether another of a guest's party near a gate outside the walls called there lately, so the guest
		/// leaves the calling to them
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="guest">The guest</param>
		/// <param name="gateAt">The gate's opening</param>
		/// <returns>True when one did</returns>
		internal static bool CalledFor(Village city, Character guest, Vector3 gateAt)
		{
			long now = NetTime.Now();
			foreach (Character other in NearGate(city, guest, gateAt))
			{
				if (Quiet(now, other.m_nview.GetZDO().GetLong(CalledKey, 0L)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a call at a gate is recent enough for the rest of the party to leave the calling to the one who
		/// made it
		/// </summary>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <param name="calledAt">When they called, in ZNet time ticks, or 0 when they haven't</param>
		/// <returns>True when it is</returns>
		internal static bool Quiet(long now, long calledAt)
		{
			return(calledAt > 0L && now - calledAt < NetTime.Ticks(QuietFor));
		}

		/// <summary>
		/// Counts those of a guest's party near a gate who call there before the guest does - the envoy's Ambassador ahead
		/// of everyone, and the rest in the order of their ZDOs, which every client sees the same
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="guest">The guest</param>
		/// <param name="gateAt">The gate's opening</param>
		/// <returns>How many do, 0 for one on their own</returns>
		internal static int CallsAhead(Village city, Character guest, Vector3 gateAt)
		{
			int ahead = 0;
			bool speaks = SpeaksForParty(guest);
			foreach (Character other in NearGate(city, guest, gateAt))
			{
				bool otherSpeaks = SpeaksForParty(other);
				if ((speaks == otherSpeaks) ? other.GetZDOID().CompareTo(guest.GetZDOID()) < 0 : otherSpeaks)
				{
					ahead++;
				}
			}
			return(ahead);
		}

		/// <summary>
		/// Works out how long after getting to a gate a guest first calls there
		/// </summary>
		/// <param name="ahead">How many of their party call before them (see CallsAhead)</param>
		/// <param name="roll">A random roll, from 0 to 1</param>
		/// <returns>How long, in seconds</returns>
		internal static float FirstCallAfter(int ahead, float roll)
		{
			return(Mathf.Lerp(VillageLife.GateFirstCallMin, VillageLife.GateFirstCallMax, roll) + ahead * FirstCallGap);
		}

		/// <summary>
		/// Checks whether a guest is the Ambassador, who speaks for their envoy
		/// </summary>
		/// <param name="guest">The guest</param>
		/// <returns>True when they are</returns>
		private static bool SpeaksForParty(Character guest)
		{
			EnvoyLife life = EnvoyLife.Of(guest);
			return(life != null && life.IsAmbassador());
		}

		/// <summary>
		/// Finds the others of a guest's party outside a city's walls near enough to a gate for its guards to see them wave
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="guest">The guest</param>
		/// <param name="gateAt">The gate's opening</param>
		/// <returns>The others, none for one on their own</returns>
		private static List<Character> NearGate(Village city, Character guest, Vector3 gateAt)
		{
			return(Others(guest).FindAll((Character other) => Utils.DistanceXZ(other.transform.position, gateAt) <= CityGates.WaveReach && !CityBounds.Inside(city, other.transform.position)));
		}

		/// <summary>
		/// Finds the others of a guest's party loaded here - a trader's guard or a guard's trader, or the rest of an envoy
		/// </summary>
		/// <param name="guest">The guest</param>
		/// <returns>The others, alive</returns>
		private static List<Character> Others(Character guest)
		{
			List<Character> others = new List<Character>();
			ZDO zdo = ((guest.m_nview != null && guest.m_nview.IsValid()) ? guest.m_nview.GetZDO() : null);
			if (zdo == null)
			{
				return(others);
			}
			if (Merchant.InParty(zdo))
			{
				Character partner = Merchant.PartnerOf(zdo);
				if (partner != null && !partner.IsDead() && partner.m_nview != null && partner.m_nview.IsValid())
				{
					others.Add(partner);
				}
				return(others);
			}
			EnvoyLife life = EnvoyLife.Of(guest);
			if (life == null || life.IsTraveler())
			{
				return(others);
			}
			foreach (EnvoyLife other in EnvoyLife.All)
			{
				if (other != null && other != life && !other.Gone() && !other.IsTraveler() && other.VisitId() == life.VisitId() && other.HostFarm() == life.HostFarm())
				{
					others.Add(other.Body());
				}
			}
			return(others);
		}
	}
}
