using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC vikings going out after an enemy that keeps its Farmers waiting at a gate (see FindFarmGateWait) -
	/// those who took up Farmer for the day, and a few of its Adventurers - so the Farmers can get to the fields
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking looks for an enemy keeping its city's Farmers in, in seconds, and how many of the city's
		/// Adventurers go after each such enemy, beside those who took up Farmer for the day
		/// </summary>
		private const float ClearWayInterval = 2f;
		private const int ClearWayAdventurers = 3;

		/// <summary>
		/// When the viking next looks for an enemy keeping its city's Farmers in, by Time.time, and the last one it went
		/// after
		/// </summary>
		private float nextClearWayCheck;
		private Character clearingFor;

		/// <summary>
		/// Sends a city's PC viking after an enemy that keeps one of its Farmers waiting at a gate (see GateWaitJob.HeldBy),
		/// dropping what it's doing - every viking that took up Farmer for the day, in its work time, and up to
		/// ClearWayAdventurers of the city's Adventurers, in their work or free time (see DefendsCityAt). One already
		/// fighting, asleep or in a raid keeps to it, and the enemy is left alone when it's one the vikings never follow
		/// past the village's edge (see Flings), out of reach (see OutOfReach), outside the walls at night (see
		/// LeftOutsideAtNight) or already fought by enough of them (see LeavesToOthers). Only the Farmers whose lives run
		/// on this client are seen
		/// </summary>
		private void UpdateClearWay()
		{
			if (village == null || !village.IsCity() || Time.time < nextClearWayCheck || ai == null || ai.m_targetCreature != null || Peaceful() || IsTraveler() || inBed || dulled || VillageRaids.On(village))
			{
				return;
			}
			nextClearWayCheck = Time.time + ClearWayInterval;
			CitySchedule.Activity? activity = CityActivity();
			bool helper = (activity == CitySchedule.Activity.Work && DayProfession() == CityProfessions.Profession.Farmer);
			if (!helper && (CityProfessions.Of(nview.GetZDO()) != CityProfessions.Profession.Adventurer || !DefendsCityAt(activity)))
			{
				return;
			}
			Character enemy = FarmersHeldBy();
			if (enemy == null || Flings(enemy) || OutOfReach(enemy) || LeftOutsideAtNight(enemy.transform.position) || LeavesToOthers(enemy))
			{
				return;
			}
			if (!helper && AdventurersClearing(enemy) >= ClearWayAdventurers)
			{
				return;
			}
			clearingFor = enemy;
			grudge = enemy;
			grudgeUntil = Time.time + GrudgeTime;
			Interrupt("clearing the way for the Farmers");
			Engage(enemy);
			Plugin.Log.LogInfo("City: " + LogName() + ", " + (helper ? "a Farmer for the day" : "an Adventurer") + ", goes after " + TestLog.Name(enemy) + ", " + village.DistanceOutside(enemy.transform.position).ToString("F0") + "m past the city's edge, which keeps the Farmers in");
			TestLog.Count("City", (helper ? "Farmer for the day" : "Adventurer") + " went after an enemy keeping the Farmers in");
		}

		/// <summary>
		/// Finds the enemy nearest the viking that keeps one of its city's Farmers waiting at a gate (see
		/// GateWaitJob.HeldBy), among the Farmers whose lives run on this client
		/// </summary>
		/// <returns>The enemy, or null when no Farmer waits for one</returns>
		private Character FarmersHeldBy()
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (VillageLife other in All)
			{
				if (other == null || other == this || !other.active || other.village != village || !(other.job is GateWaitJob wait))
				{
					continue;
				}
				Character enemy = wait.HeldBy;
				if (enemy == null)
				{
					continue;
				}
				float distance = Vector3.Distance(enemy.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = enemy;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Counts the viking's city's Adventurers, other than itself, after an enemy they went after to clear the way for
		/// the Farmers (see UpdateClearWay)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>How many</returns>
		private int AdventurersClearing(Character enemy)
		{
			int count = 0;
			foreach (VillageLife other in All)
			{
				if (other == null || other == this || !other.active || other.village != village || other.clearingFor != enemy || other.ai == null || other.ai.m_targetCreature != enemy)
				{
					continue;
				}
				if (other.humanoid != null && !other.humanoid.IsDead() && CityProfessions.Of(other.nview.GetZDO()) == CityProfessions.Profession.Adventurer)
				{
					count++;
				}
			}
			return(count);
		}
	}
}
