using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a city's PC viking out on a farm stands by its NPC vikings against a tough monster - rather than run into
	/// the city to take cover from it, it stays and fights while an NPC viking is still out on the farm near it, running
	/// in or stuck
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What a PC viking out on a city's farm does about a tough monster it would take cover from while the farm's
		/// NPC vikings are still out (see FarmDecision)
		/// </summary>
		internal const string FarmStandDecision = "fights it anyway, standing by the NPC vikings still out on the farm";

		/// <summary>
		/// How far past a farm's ground and its path out from the gate a viking still counts as out on the farm, in
		/// meters, since a fight drifts off it
		/// </summary>
		internal const float OutOnFarmReach = 10f;

		/// <summary>
		/// Works out what a viking does about a tough monster on a city's farm - one that would take cover from it,
		/// running into the city, fights it anyway while the farm's NPC vikings are still out, and anything else it
		/// does as it would anywhere
		/// </summary>
		/// <param name="decision">What it does anywhere else (see ToughDecision)</param>
		/// <param name="npcsOut">Whether it's a city's PC viking out on a farm with an NPC viking of its city still out
		/// on that farm near it (see StandsByFarmNPCs)</param>
		/// <returns>What it does</returns>
		internal static string FarmDecision(string decision, bool npcsOut)
		{
			if (decision == CoverDecision && npcsOut)
			{
				return(FarmStandDecision);
			}
			return(decision);
		}

		/// <summary>
		/// Checks whether a PC viking stands by its city's NPC vikings against a tough monster it would take cover from
		/// (see FarmDecision) - it's out on one of its city's farms, and an NPC viking of the city, running in or stuck,
		/// is still out on the same farm within DefendRange of it, where its shouts for help reach
		/// </summary>
		/// <returns>True when it does</returns>
		private bool StandsByFarmNPCs()
		{
			if (village == null || !village.IsCity() || !VikingCore.IsPCViking(humanoid))
			{
				return(false);
			}
			int farm = CityRange.FarmAt(village, transform.position, OutOnFarmReach);
			if (farm < 0)
			{
				return(false);
			}
			foreach (Character other in village.Vikings())
			{
				if (other == humanoid || other.IsDead() || !VikingCore.IsNPCViking(other))
				{
					continue;
				}
				if (Vector3.Distance(other.transform.position, transform.position) <= DefendRange && CityRange.FarmAt(village, other.transform.position, OutOnFarmReach) == farm)
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
