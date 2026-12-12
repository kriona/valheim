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
		/// Checks whether the viking stands outside its city's walls at night (see CityNight) - past their line, and not
		/// up on the walls or in a tower jutting out past it (see CityGates.ShutOut)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool ShutOutAtNight()
		{
			if (!CityNight())
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			return(CityGates.ShutOut(plan.Walls.Line, plan.MoatFrom, here, transform.position.y - level));
		}

		/// <summary>
		/// Checks whether the viking leaves an enemy alone because it's outside its city's walls at night (see
		/// LeavesOutsideAlone)
		/// </summary>
		/// <param name="enemy">Where the enemy stands</param>
		/// <returns>True when it does</returns>
		private bool LeftOutsideAtNight(Vector3 enemy)
		{
			if (!OutsideWallsAtNight(enemy))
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
		/// Works out whether a city's viking outside the walls at night runs in rather than fight - with an enemy it's
		/// after, or hurt in the last AttackedTime seconds
		/// </summary>
		/// <param name="shutOut">Whether it's outside the walls at night (see ShutOutAtNight)</param>
		/// <param name="hasTarget">Whether it's after an enemy</param>
		/// <param name="sinceHurt">Seconds since it was last hurt</param>
		/// <returns>True when it runs in</returns>
		internal static bool RunsInAtNight(bool shutOut, bool hasTarget, float sinceHurt)
		{
			return(shutOut && (hasTarget || sinceHurt < AttackedTime));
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
		/// Ends the viking's run in from outside its city's walls at night once it's inside, or once it's day or a raid
		/// is on - and a Farmer that got inside working late stops, going back to its schedule for the rest of the night
		/// rather than back out to the fields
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
			if (workingLate)
			{
				SetWorkingLate(false);
				Plugin.Log.LogInfo("City: " + LogName() + " stopped working late at " + (EnvMan.instance.GetDayFraction() * 24f).ToString("F2") + ", having run in from a fight outside the walls");
			}
		}
	}
}
