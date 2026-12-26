using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's PC vikings going out after the enemies that hold it back - those keeping its Farmers waiting at a gate
	/// (see FindFarmGateWait) and those holding back its quests (see QuestHold) - so the Farmers can get to the fields
	/// and the quests can set out
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How often a viking looks for an enemy holding its city back, in seconds
		/// </summary>
		private const float ClearWayInterval = 2f;

		/// <summary>
		/// When the viking next looks for an enemy holding its city back, by Time.time
		/// </summary>
		private float nextClearWayCheck;

		/// <summary>
		/// The enemy holding its city back that the viking was last sent after (see UpdateClearWay), which with a bow it
		/// counts on shooting itself from wherever it is (see KeepsClear)
		/// </summary>
		private Character clearingWayAt;

		/// <summary>
		/// Sends a city's PC viking after an enemy that holds its city back, dropping what it's doing - one keeping one of
		/// its Farmers waiting at a gate (see GateWaitJob.HeldBy) or holding back one of its quests (see QuestHold.HeldBy).
		/// Who goes is worked out by ClearsFarmersWay and ClearsQuestsWay: every Farm Guard in its work time or working
		/// late and every viking that took up Farmer for the day, in its work time, for the Farmers, and every Adventurer at home and every viking picked for a quest still
		/// waiting to set out or held at home, in their work or free time (see DefendsCityAt), for either. Each goes after the nearest such
		/// enemy it can - leaving alone one out of reach (see OutOfReach), outside the walls at night (see
		/// LeftOutsideAtNight), farther past the city's edge than it follows it (see FollowsPastEdge), already fought by
		/// enough of them (see LeavesToOthers) or one it let go (see LetsGoOf), and one that throws vikings far (see
		/// Flings) unless it has a bow (see GoesAfterHolder), which it then shoots (see clearingWayAt), waiting out of its
		/// reach until enough archers are there to go in together (see WeighGoingIn) - and not when such a monster outruns
		/// it, unless that's weak enough to charge (see ShootsOrCharges). One already
		/// fighting, asleep or in a raid keeps to it. Only the Farmers whose lives run on this client are seen, and the
		/// quests only of a city this client runs. A Farm Guard working late goes after an enemy near the Farmers it
		/// guards (see GuardedFarmersThreats) ahead of the rest
		/// </summary>
		private void UpdateClearWay()
		{
			if (village == null || !village.IsCity() || Time.time < nextClearWayCheck || ai == null || ai.m_targetCreature != null || Peaceful() || IsTraveler() || inBed || dulled || VillageRaids.On(village))
			{
				return;
			}
			nextClearWayCheck = Time.time + ClearWayInterval;
			List<Character> farmersHeld = FarmersHeldBy();
			List<Character> questsHeld = QuestHold.HeldBy(village);
			List<Character> guardedThreats = GuardedFarmersThreats();
			if (farmersHeld.Count == 0 && questsHeld.Count == 0 && guardedThreats.Count == 0)
			{
				return;
			}
			CitySchedule.Activity? activity = CityActivity();
			bool working = (activity == CitySchedule.Activity.Work || workingLate);
			bool helper = (activity == CitySchedule.Activity.Work && DayProfession() == CityProfessions.Profession.Farmer);
			bool farmGuard = (working && CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.FarmGuard);
			bool adventurer = (CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.Adventurer);
			QuestRecord quest = VillageQuests.ReadFor(village, VikingIdentity.Get(nview.GetZDO()));
			// One of the Watch or a Farm Guard waiting to leave for pockets keeps to its post or farm
			bool waiting = (quest != null && quest.StaysHome && !CityGuardRelief.IsGuard(CityProfessions.Of(nview.GetZDO())));
			bool leaving = (quest != null && !quest.StaysHome);
			bool defends = DefendsCityAt(activity);
			bool archer = HasBow(humanoid);
			Character enemy = null;
			float nearestDistance = float.MaxValue;
			bool forFarmers = false;
			// A Farm Guard working late goes after what comes near the Farmers it guards ahead of anything else
			bool forGuarded = false;
			if (guardedThreats.Count > 0)
			{
				enemy = NearestHolder(guardedThreats, archer, null, ref nearestDistance);
				forGuarded = (enemy != null);
			}
			if (!forGuarded && ClearsFarmersWay(helper || farmGuard, adventurer || waiting, leaving, defends))
			{
				enemy = NearestHolder(farmersHeld, archer, null, ref nearestDistance);
				forFarmers = (enemy != null);
			}
			if (!forGuarded && ClearsQuestsWay(adventurer || waiting, leaving, defends))
			{
				Character questEnemy = NearestHolder(questsHeld, archer, enemy, ref nearestDistance);
				if (questEnemy != enemy)
				{
					enemy = questEnemy;
					forFarmers = false;
				}
			}
			if (enemy == null)
			{
				return;
			}
			grudge = enemy;
			grudgeUntil = Time.time + GrudgeTime;
			clearingWayAt = enemy;
			Interrupt(forGuarded ? "guarding the Farmers working late" : (forFarmers ? "clearing the way for the Farmers" : "clearing the way for the quests"));
			Engage(enemy);
			string who = (farmGuard ? "a Farm Guard" : (helper ? "a Farmer for the day" : (adventurer ? "an Adventurer" : "picked for a quest waiting to set out")));
			string why = (forGuarded ? "comes near the Farmers it guards working late" : (forFarmers ? "keeps the Farmers in" : "holds back the city's quests"));
			Plugin.Log.LogInfo("City: " + LogName() + ", " + who + ", goes after " + TestLog.Name(enemy) + ", " + village.DistanceOutside(enemy.transform.position).ToString("F0") + "m past the city's edge, which " + why + (Flings(enemy) ? ", with its bow" : ""));
			TestLog.Count("City", (farmGuard ? "Farm Guard" : (helper ? "Farmer for the day" : (adventurer ? "Adventurer" : "Viking picked for a quest"))) + " went after an enemy " + (forGuarded ? "near the Farmers it guards working late" : (forFarmers ? "keeping the Farmers in" : "holding back the quests")));
		}

		/// <summary>
		/// Finds the enemy among those holding the city back that's nearest the viking and nearer than any found so far,
		/// that it goes after (see UpdateClearWay) - not one that throws vikings far and outruns it with its bow in hand,
		/// unless that's weak enough to charge (see ShootsOrCharges)
		/// </summary>
		/// <param name="enemies">The enemies holding the city back</param>
		/// <param name="archer">Whether the viking has a bow (see HasBow)</param>
		/// <param name="found">The nearest found so far, or null</param>
		/// <param name="nearestDistance">How far that one is, in meters, set to how far the one returned is</param>
		/// <returns>The nearest it goes after, or the one found so far when none is nearer</returns>
		private Character NearestHolder(List<Character> enemies, bool archer, Character found, ref float nearestDistance)
		{
			Character nearest = found;
			foreach (Character enemy in enemies)
			{
				float distance = Vector3.Distance(enemy.transform.position, transform.position);
				bool flings = Flings(enemy);
				if (distance >= nearestDistance || !GoesAfterHolder(flings, archer))
				{
					continue;
				}
				if (flings && !ShootsOrCharges(OutrunsArcher(enemy), WeakEnough(enemy.GetHealth(), enemy.GetMaxHealth())))
				{
					continue;
				}
				// The grudge it takes against it sets how far past the city's edge it follows it, and one it gave up on is left
				// alone as long as it leaves it so (see LetsGoOf)
				if (!FollowsPastEdge(enemy, true) || OutOfReach(enemy) || LeftOutsideAtNight(enemy.transform.position) || LeavesToOthers(enemy) || LetsGoOf(enemy))
				{
					continue;
				}
				nearest = enemy;
				nearestDistance = distance;
			}
			return(nearest);
		}

		/// <summary>
		/// Finds the enemies keeping the viking's city's Farmers waiting at a gate (see GateWaitJob.HeldBy), among the
		/// Farmers whose lives run on this client
		/// </summary>
		/// <returns>The enemies, or an empty list when no Farmer waits for one</returns>
		private List<Character> FarmersHeldBy()
		{
			List<Character> enemies = new List<Character>();
			foreach (VillageLife other in All)
			{
				if (other == null || other == this || !other.active || other.village != village || !(other.job is GateWaitJob wait))
				{
					continue;
				}
				Character enemy = wait.HeldBy;
				if (enemy != null && !enemies.Contains(enemy))
				{
					enemies.Add(enemy);
				}
			}
			return(enemies);
		}

		/// <summary>
		/// Works out whether a city's viking goes after an enemy keeping its Farmers waiting at a gate - a Farm Guard or
		/// one that took up Farmer for the day, in its work time, and an Adventurer at home or one picked for a quest
		/// still waiting to set out, in its work or free time, but not one leaving on a quest
		/// </summary>
		/// <param name="farmerForDay">Whether it's a Farm Guard or took up Farmer for the day, and it's its work
		/// time</param>
		/// <param name="staysForQuests">Whether it's an Adventurer, or picked for a quest waiting to set out</param>
		/// <param name="leaving">Whether it's on a quest that's setting out</param>
		/// <param name="defends">Whether its schedule leaves it free to (see DefendsCityAt)</param>
		/// <returns>True when it does</returns>
		internal static bool ClearsFarmersWay(bool farmerForDay, bool staysForQuests, bool leaving, bool defends)
		{
			return(!leaving && (farmerForDay || (staysForQuests && defends)));
		}

		/// <summary>
		/// Works out whether a city's viking goes after an enemy holding back the city's quests - an Adventurer at home or
		/// one picked for a quest still waiting to set out, in its work or free time, but not one leaving on a quest
		/// </summary>
		/// <param name="staysForQuests">Whether it's an Adventurer, or picked for a quest waiting to set out</param>
		/// <param name="leaving">Whether it's on a quest that's setting out</param>
		/// <param name="defends">Whether its schedule leaves it free to (see DefendsCityAt)</param>
		/// <returns>True when it does</returns>
		internal static bool ClearsQuestsWay(bool staysForQuests, bool leaving, bool defends)
		{
			return(!leaving && staysForQuests && defends);
		}

		/// <summary>
		/// Works out whether a viking goes after an enemy holding its city back - any enemy, but one that throws vikings
		/// far only with a bow, to shoot it from out of its reach, since one is only charged once it's weak (see ChargesFlinger)
		/// </summary>
		/// <param name="flings">Whether the enemy throws vikings far (see Flings)</param>
		/// <param name="archer">Whether the viking has a bow (see HasBow)</param>
		/// <returns>True when it does</returns>
		internal static bool GoesAfterHolder(bool flings, bool archer)
		{
			return(!flings || archer);
		}

		/// <summary>
		/// Works out whether an archer is of use against a monster that throws vikings far - it can keep out of its reach
		/// to shoot it, or the monster is weak enough to charge
		/// </summary>
		/// <param name="outrun">Whether the monster outruns the archer with its bow in hand (see OutrunsArcher)</param>
		/// <param name="weak">Whether the monster is weak enough to charge (see WeakEnough)</param>
		/// <returns>True when it is</returns>
		internal static bool ShootsOrCharges(bool outrun, bool weak)
		{
			return(!outrun || weak);
		}

		/// <summary>
		/// Checks whether a monster outruns the viking with its bow in hand, whatever it holds now, since the bow slows it
		/// once it's drawn (see Outruns(float, float))
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it does</returns>
		private bool OutrunsArcher(Character monster)
		{
			return(Outruns(SpeedOf(monster), humanoid.m_runSpeed * body.RunFactorHolding(viking.Bow())));
		}
	}
}
