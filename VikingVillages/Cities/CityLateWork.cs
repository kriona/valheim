using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Farmers and Farm Guards working late to finish the day's plots, and its Chef and Baker working late to
	/// cook while the city is low on food (see PLAINS_CITIES.md's Farmer and Chef) - one whose work time ends with work left
	/// keeps at work, skipping free time, the tavern and sleep, until it's done. At night a gate opens for them only when
	/// they wave at it, as for any viking (see CityGateHolds), and a guard of the gate nearest a Farmer goes
	/// out and keeps guard by them until they're back in. A Farm Guard works late while the Farmers of its farm do,
	/// keeping near them and fighting what comes near them (see GuardKeepsLate)
	/// </summary>
	internal static class CityLateWork
	{
		/// <summary>
		/// On a viking's ZDO, whether it's working late, for the gates and the gate guards
		/// </summary>
		internal static readonly int WorkingLateKey = "kriona.VikingVillages.cityWorkingLate".GetStableHashCode();

		/// <summary>
		/// Seconds between a viking working late's looks at whether its work is done
		/// </summary>
		internal const float CheckInterval = 30f;

		/// <summary>
		/// How long since a cook was last at its kitchen's work - cooking, making a meal, fueling the oven, delivering or
		/// fetching - that it still counts as having work it can do, in seconds (see KitchenWorkLeft)
		/// </summary>
		internal const float KitchenWorkRecent = 90f;

		/// <summary>
		/// How long before its work time ends a Farmer, Chef or Baker hurries through its work, jogging everywhere, in
		/// hours (see HurryPace)
		/// </summary>
		internal const float HurryHours = 1f;

		/// <summary>
		/// How near a Farmer it guards a Farm Guard working late keeps its work in the fields, and how near one an enemy
		/// it goes after is, in meters
		/// </summary>
		internal const float GuardWorkReach = 15f;
		internal const float GuardFightReach = 30f;

		/// <summary>
		/// Checks whether a Farm Guard starts working late as its work time ends - while any Farmer of its farm works late,
		/// or its farm's plots are left to harvest or plant, since the Farmers may not have started yet
		/// </summary>
		/// <param name="farmersLate">Whether any Farmer of its farm works late</param>
		/// <param name="workLeft">Whether today's quarter of the fields has work left, the harvest included</param>
		/// <returns>True when it does</returns>
		internal static bool GuardStartsLate(bool farmersLate, bool workLeft)
		{
			return(farmersLate || workLeft);
		}

		/// <summary>
		/// Checks whether a Farm Guard working late keeps at it - while any Farmer of its farm works late, or with no
		/// Farmer of its farm left, while its own work in the fields isn't done
		/// </summary>
		/// <param name="farmers">How many Farmers its farm has</param>
		/// <param name="farmersLate">Whether any of them works late</param>
		/// <param name="workLeft">Whether today's quarter of the fields has work left, the harvest included</param>
		/// <returns>True when it does</returns>
		internal static bool GuardKeepsLate(int farmers, bool farmersLate, bool workLeft)
		{
			return((farmers > 0) ? farmersLate : workLeft);
		}

		/// <summary>
		/// How often a Farm Guard off work looks at whether a Farmer of its farm works late, to join them (see
		/// GuardJoinsLate), in seconds
		/// </summary>
		internal const float GuardJoinInterval = 5f;

		/// <summary>
		/// Checks whether a Farm Guard off work starts working late beside the Farmers of its farm - whenever its schedule
		/// has it off work while any of them works late, since a Farmer's work time ends in the same moment as its own
		/// and the Farmer may only start working late after it has looked
		/// </summary>
		/// <param name="now">What its schedule has it doing now</param>
		/// <param name="farmersLate">Whether any Farmer of its farm works late</param>
		/// <returns>True when it does</returns>
		internal static bool GuardJoinsLate(CitySchedule.Activity now, bool farmersLate)
		{
			return(OffWork(now) && farmersLate);
		}

		/// <summary>
		/// Checks whether a viking working late that ran in from a fight outside the walls at night stops working late
		/// for the night - all but a Farm Guard while a Farmer of its farm still works late, since that Farmer may go back
		/// out to the fields
		/// </summary>
		/// <param name="farmGuard">Whether the viking is a Farm Guard</param>
		/// <param name="farmersLate">Whether any Farmer of its farm works late</param>
		/// <returns>True when it stops</returns>
		internal static bool StopsOnRunIn(bool farmGuard, bool farmersLate)
		{
			return(!farmGuard || !farmersLate);
		}

		/// <summary>
		/// Checks whether a Farm Guard working late takes on no work in the fields, waiting for the Farmers it guards to
		/// go back out - after dark, while Farmers of its farm work late and none of them is outside the walls, so it
		/// doesn't go out to the fields alone
		/// </summary>
		/// <param name="dark">Whether it's dusk or night</param>
		/// <param name="farmersLate">Whether any Farmer of its farm works late</param>
		/// <param name="farmersOutside">Whether any of them is outside the walls</param>
		/// <returns>True when it waits</returns>
		internal static bool GuardWaitsInside(bool dark, bool farmersLate, bool farmersOutside)
		{
			return(dark && farmersLate && !farmersOutside);
		}

		/// <summary>
		/// Checks whether a point is within a reach of any of some others, seen from above
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="others">The others</param>
		/// <param name="reach">How far counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool NearAny(Vector3 point, List<Vector3> others, float reach)
		{
			foreach (Vector3 other in others)
			{
				if (new Vector2(point.x - other.x, point.z - other.z).sqrMagnitude <= reach * reach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a viking of a profession works late when its work isn't done - a Farmer or a Farm Guard with
		/// the day's plots left, and the Chef or Baker with cooking left while the city is low on food (see CooksLate)
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <returns>True when it does</returns>
		internal static bool WorksLate(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Farmer || profession == CityProfessions.Profession.FarmGuard || CooksLate(profession));
		}

		/// <summary>
		/// Checks whether a viking of a profession works late at its kitchen, rather than in the fields - the Chef or the
		/// Baker
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <returns>True when it does</returns>
		internal static bool CooksLate(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Chef || profession == CityProfessions.Profession.Baker);
		}

		/// <summary>
		/// Checks whether a cook still has kitchen work it can do to work late for - while the city is low on food and has
		/// a Make order open for the cook's profession (see CityWorkOrders), when it's at its kitchen's work now or was
		/// within KitchenWorkRecent, so a cook with nothing to cook with goes home
		/// </summary>
		/// <param name="level">The city's food level</param>
		/// <param name="makeOpen">Whether the city has a Make order open for the cook's profession</param>
		/// <param name="sinceKitchenWork">How long since it was last at its kitchen's work, in seconds</param>
		/// <param name="atKitchenWork">Whether it's at its kitchen's work now</param>
		/// <returns>True when it has</returns>
		internal static bool KitchenWorkLeft(CityFood.Level level, bool makeOpen, float sinceKitchenWork, bool atKitchenWork)
		{
			return(level != CityFood.Level.Enough && makeOpen && (atKitchenWork || sinceKitchenWork <= KitchenWorkRecent));
		}

		/// <summary>
		/// Checks whether a viking starts working late, as its schedule takes it off work - one who works late (see
		/// WorksLate) whose work isn't done, going to free time, the tavern or sleep, unless it already stopped working
		/// late tonight by running in from a fight outside the walls
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="was">What its schedule had it doing</param>
		/// <param name="now">What its schedule has it doing now</param>
		/// <param name="workLeft">Whether its work isn't done - the day's plots, or for a cook its kitchen's work (see
		/// KitchenWorkLeft)</param>
		/// <param name="stoppedTonight">Whether it stopped working late tonight by running in, which holds until its
		/// schedule has it waking up or at work again</param>
		/// <returns>True when it does</returns>
		internal static bool StartsLate(CityProfessions.Profession profession, CitySchedule.Activity was, CitySchedule.Activity now, bool workLeft, bool stoppedTonight)
		{
			return(WorksLate(profession) && was == CitySchedule.Activity.Work && OffWork(now) && workLeft && !stoppedTonight);
		}

		/// <summary>
		/// Checks whether a viking that stopped working late tonight by running in may work late again - once its schedule
		/// has it waking up or at work
		/// </summary>
		/// <param name="now">What its schedule has it doing now</param>
		/// <returns>True when it may</returns>
		internal static bool StopEnds(CitySchedule.Activity now)
		{
			return(now == CitySchedule.Activity.WakeUp || now == CitySchedule.Activity.Work);
		}

		/// <summary>
		/// Checks whether a viking working late keeps at it - until its work is done, or its schedule has it waking up or
		/// at work again
		/// </summary>
		/// <param name="now">What its schedule has it doing now</param>
		/// <param name="workLeft">Whether its work isn't done</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsLate(CitySchedule.Activity now, bool workLeft)
		{
			return(OffWork(now) && workLeft);
		}

		/// <summary>
		/// Names how a viking's working late ended, for the log and the totals - its work done, or its schedule having it
		/// up or at work again before it was (see KeepsLate)
		/// </summary>
		/// <param name="workLeft">Whether its work wasn't done</param>
		/// <returns>"work done" or "work left"</returns>
		internal static string EndName(bool workLeft)
		{
			return(workLeft ? "work left" : "work done");
		}

		/// <summary>
		/// Checks whether a viking working late takes on a chore - a Farmer or Farm Guard only the fields and taking in
		/// the farm's drops, and a cook only its cooking, its meals and the oven's fuel, which comes with the mill chore
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="chore">The chore</param>
		/// <returns>True when it does</returns>
		internal static bool LateChore(CityProfessions.Profession profession, CityChores.Chore chore)
		{
			if (CooksLate(profession))
			{
				return(chore == CityChores.Chore.Cook || chore == CityChores.Chore.Meal || chore == CityChores.Chore.Mill);
			}
			return(chore == CityChores.Chore.Farm || chore == CityChores.Chore.FarmDrops);
		}

		/// <summary>
		/// How long before the end of a Farmer's shift they take what the livestock drops to the chests that keep it, in
		/// hours (see TakesInFarmDrops)
		/// </summary>
		internal const float FarmDropsWindow = 1f;

		/// <summary>
		/// Checks whether it's time for a Farmer to take what the livestock drops to the chests that keep it - in the last
		/// FarmDropsWindow hours of their shift, or at any hour while they work late
		/// </summary>
		/// <param name="workingLate">Whether the Farmer is working late</param>
		/// <param name="hoursLeft">How long until the part of the day their schedule has them in ends, in hours</param>
		/// <returns>True when it is</returns>
		internal static bool TakesInFarmDrops(bool workingLate, float hoursLeft)
		{
			return(workingLate || hoursLeft <= FarmDropsWindow);
		}

		/// <summary>
		/// Works out how fast a viking goes about its work - a Farmer, Chef or Baker runs everywhere while working late,
		/// and jogs everywhere at work with HurryHours or less until its work time ends
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="workingLate">Whether it's working late</param>
		/// <param name="activity">What it's doing now, working late counting as work</param>
		/// <param name="hoursLeft">How long until its work time ends, in hours</param>
		/// <returns>The pace, a walk when it doesn't hurry</returns>
		internal static WalkPace HurryPace(CityProfessions.Profession profession, bool workingLate, CitySchedule.Activity activity, float hoursLeft)
		{
			if (profession != CityProfessions.Profession.Farmer && !CooksLate(profession))
			{
				return(WalkPace.Walk);
			}
			if (workingLate)
			{
				return(WalkPace.Run);
			}
			return((activity == CitySchedule.Activity.Work && hoursLeft <= HurryHours) ? WalkPace.Jog : WalkPace.Walk);
		}

		/// <summary>
		/// Finds the gate a gate guard's role is at (see CityWatch) - each gate has 2 places
		/// </summary>
		/// <param name="roleIndex">The role's index</param>
		/// <returns>The gate's index</returns>
		internal static int GateOf(int roleIndex)
		{
			return(roleIndex / 2);
		}

		/// <summary>
		/// Checks whether a schedule's part is time off work - free time, the tavern or sleep
		/// </summary>
		/// <param name="activity">The part</param>
		/// <returns>True when it is</returns>
		private static bool OffWork(CitySchedule.Activity activity)
		{
			return(activity == CitySchedule.Activity.Free || activity == CitySchedule.Activity.Tavern || activity == CitySchedule.Activity.Sleep);
		}
	}
}
