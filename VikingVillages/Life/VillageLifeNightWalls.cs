using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's viking keeping inside the walls at night, outside a raid - leaving the monsters outside them to those up
	/// on the walls, who shoot them from there, and running in through the gates from a fight it's in outside them, so
	/// the gates close behind it rather than the city coming out after it in the dark
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether it's night at the viking's city outside a raid, when its vikings keep inside the walls
		/// </summary>
		/// <returns>True when it is</returns>
		private bool CityNight()
		{
			return(village != null && village.IsCity() && IsNight() && !VillageRaids.On(village));
		}

		/// <summary>
		/// Checks whether a point is past the walls' line of the viking's city at night (see CityNight)
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private bool OutsideWallsAtNight(Vector3 point)
		{
			return(CityNight() && !CityBounds.Inside(village, point));
		}

		/// <summary>
		/// Checks whether the viking stands outside its city's walls at night (see CityNight and StandsOutsideWalls)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool ShutOutAtNight()
		{
			if (!CityNight())
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			return(plan != null && StandsOutsideWalls(plan));
		}

		/// <summary>
		/// Checks whether the viking stands outside its city's walls - past their line, and not up on the walls or in a
		/// tower jutting out past it (see CityGates.ShutOut)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <returns>True when it does</returns>
		private bool StandsOutsideWalls(CityPlan plan)
		{
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			return(CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, transform.position.y - level));
		}

		/// <summary>
		/// Checks whether the viking leaves an enemy alone because it's outside its city's walls at night (see
		/// LeavesOutsideAlone) - never one near the Farmers a Farm Guard working late guards (see NearGuardedFight)
		/// </summary>
		/// <param name="enemy">Where the enemy stands</param>
		/// <returns>True when it does</returns>
		private bool LeftOutsideAtNight(Vector3 enemy)
		{
			if (!OutsideWallsAtNight(enemy) || NearGuardedFight(enemy))
			{
				return(false);
			}
			return(LeavesOutsideAlone(true, ShutOutAtNight(), OnCityWalls(enemy)));
		}

		/// <summary>
		/// Works out whether a city's viking leaves an enemy alone at night, outside a raid - one outside the walls, while
		/// the viking is inside them on the ground. Up on the walls it shoots it from there, and outside them itself it
		/// runs in from it (see UpdateFlee)
		/// </summary>
		/// <param name="enemyOutside">Whether the enemy is outside the walls at night</param>
		/// <param name="vikingOutside">Whether the viking is outside the walls too</param>
		/// <param name="vikingOnWalls">Whether the viking is up on the walls</param>
		/// <returns>True when it leaves the enemy alone</returns>
		internal static bool LeavesOutsideAlone(bool enemyOutside, bool vikingOutside, bool vikingOnWalls)
		{
			return(enemyOutside && !vikingOutside && !vikingOnWalls);
		}

		/// <summary>
		/// How near an enemy outside a city's walls at night a viking inside them keeps it as its target, in meters - near
		/// enough to be at the gateway hitting it - and how far inside the walls' line a viking running in from outside
		/// them goes before it stops, clear of the gateway, in meters
		/// </summary>
		internal const float OutsideHoldReach = 6f;
		internal const float RunInDepth = 3f;

		/// <summary>
		/// Works out whether a city's viking lets go of the enemy it's after because the enemy is outside the walls at
		/// night while the viking is inside them on the ground (see LeftOutsideAtNight) - unless the enemy is within
		/// OutsideHoldReach of it or it was hurt in the last AttackedTime seconds, so one hitting it at the gateway is
		/// still fought
		/// </summary>
		/// <param name="leftOutside">Whether the viking leaves the enemy alone as outside the walls (see LeftOutsideAtNight)</param>
		/// <param name="distance">How far the enemy is from the viking, in meters</param>
		/// <param name="sinceHurt">Seconds since the viking was last hurt</param>
		/// <returns>True when it lets go of the enemy</returns>
		internal static bool DropsOutsideTarget(bool leftOutside, float distance, float sinceHurt)
		{
			return(leftOutside && distance > OutsideHoldReach && sinceHurt >= AttackedTime);
		}

		/// <summary>
		/// Checks whether the viking running in from outside its city's walls at night, and no longer shut out (see
		/// ShutOutAtNight), is far enough in to stop - RunInDepth inside the walls' line (see CityGates.InsideBy), up on
		/// the walls or in a tower, or once it's no longer night at its city outside a raid
		/// </summary>
		/// <returns>True when it is</returns>
		private bool RanInFarEnough()
		{
			if (!CityNight())
			{
				return(true);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(true);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			return(!plan.Walls.Line.Contains(here) || CityGates.InsideBy(plan.Walls.Line, here, RunInDepth));
		}

		/// <summary>
		/// Works out whether a city's viking outside the walls at night runs in rather than fight - with an enemy it's
		/// after, or hurt in the last AttackedTime seconds - unless it's a Farm Guard working late guarding a Farmer still
		/// outside, which stays to fight, running only when it's wounded or the enemy is too tough for it (see UpdateFlee)
		/// </summary>
		/// <param name="shutOut">Whether it's outside the walls at night (see ShutOutAtNight)</param>
		/// <param name="hasTarget">Whether it's after an enemy</param>
		/// <param name="sinceHurt">Seconds since it was last hurt</param>
		/// <param name="guarding">Whether it's a Farm Guard working late guarding a Farmer outside the walls (see
		/// GuardedFarmers)</param>
		/// <returns>True when it runs in</returns>
		internal static bool RunsInAtNight(bool shutOut, bool hasTarget, float sinceHurt, bool guarding)
		{
			return(shutOut && !guarding && (hasTarget || sinceHurt < AttackedTime));
		}

		/// <summary>
		/// Notes that the viking running home from outside its city's walls at night is passing through the gates, so the
		/// gate guards open them for it as it comes and close them behind it (see CityGates.PassingKey)
		/// </summary>
		private void NotePassingIn()
		{
			if (ZNet.instance != null)
			{
				nview.GetZDO().Set(CityGates.PassingKey, ZNet.instance.GetTime().Ticks);
			}
		}

		/// <summary>
		/// Ends the viking's run in from outside its city's walls at night once it's RunInDepth inside them (see
		/// RanInFarEnough), or once it's day or a raid is on - and a viking working late that got inside stops, going back
		/// to its schedule for the rest of the night rather than back out to the fields (see CityLateWork.StopEnds), all but
		/// a Farm Guard while a Farmer of its farm still works late (see CityLateWork.StopsOnRunIn)
		/// </summary>
		private void RanInAtNight()
		{
			StopFleeing();
			if (!CityNight())
			{
				return;
			}
			Plugin.Log.LogInfo("City: " + LogName() + " ran in through the gates from a fight outside the walls at night");
			TestLog.Count("City", "Vikings running in from a fight outside the walls at night");
			if (!workingLate)
			{
				return;
			}
			bool farmGuard = (CityProfessions.Of(nview.GetZDO()) == CityProfessions.Profession.FarmGuard);
			if (!CityLateWork.StopsOnRunIn(farmGuard, farmGuard && LateFarmersOfFarm(HomeFarm(), out int _).Count > 0))
			{
				Plugin.Log.LogInfo("City: " + LogName() + " keeps working late after running in, while a Farmer of its farm still works late");
				TestLog.Count("City", "Farm Guards working on after running in, a Farmer of their farm working late");
				return;
			}
			SetWorkingLate(false);
			lateStoppedTonight = true;
			Plugin.Log.LogInfo("City: " + LogName() + " stopped working late for the night at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2") + ", having run in from a fight outside the walls");
		}
	}
}
