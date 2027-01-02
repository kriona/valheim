using System.Collections.Generic;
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
		/// Checks whether it's night at the viking's city outside a raid, when its vikings keep inside the walls - never for
		/// one still at the city's farm in the Meadows, which has none
		/// </summary>
		/// <returns>True when it is</returns>
		private bool CityNight()
		{
			return(village != null && village.IsCity() && IsNight() && !AtOutpost() && !VillageRaids.On(village));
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
		/// Checks whether the viking puts loot only in chests inside its city's walls just now, holding on to what goes in
		/// one outside them until the night is over (see KeepsLootInside and WaitsForMorning)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool KeepsLootInside()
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
			bool lateOutside = (workingLate && !CityLateWork.CooksLate(CityProfessions.Of(nview.GetZDO())));
			return(KeepsLootInside(true, StandsOutsideWalls(plan), lateOutside));
		}

		/// <summary>
		/// Works out whether a city's viking puts loot only in chests inside the walls - at night, outside a raid, while
		/// it's inside them, unless it's working late in the fields. One still outside puts what it carries in a chest out
		/// there as by day
		/// </summary>
		/// <param name="cityNight">Whether it's night at its city, outside a raid (see CityNight)</param>
		/// <param name="outside">Whether it's outside the walls (see StandsOutsideWalls)</param>
		/// <param name="lateOutside">Whether it's working late at work that takes it outside them</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsLootInside(bool cityNight, bool outside, bool lateOutside)
		{
			return(cityNight && !outside && !lateOutside);
		}

		/// <summary>
		/// Checks whether the gates stand between the viking and a spot for the night - it keeps inside its city's walls
		/// just now (see KeepsLootInside) and the spot is outside them
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>True when they do</returns>
		private bool PastGatesTonight(Vector3 point)
		{
			return(OutsideWallsAtNight(point) && KeepsLootInside());
		}

		/// <summary>
		/// The enemy that keeps the viking from coming in as last looked for, and when it next looks, every
		/// GateLookInterval seconds (see KeptOutBy)
		/// </summary>
		private Character keptOutBy;
		private float nextKeptOutLook;

		/// <summary>
		/// Finds the enemy that keeps the viking, outside its city's walls at night, from coming in - while an enemy keeps
		/// the gate it goes in through (see GateToEnter) shut for it (see CityGates.KeepsGateShut), the nearest of those
		/// near the gates standing on its way to where it calls from there (see BlocksWayIn). It keeps off such an
		/// enemy rather than run to a shut gate past it, and with those keeping the gate shut off its way, it comes on to
		/// the gate
		/// </summary>
		/// <returns>The enemy, or null when none does, or the viking isn't outside the walls at night</returns>
		private Character KeptOutBy()
		{
			if (!ShutOutAtNight())
			{
				keptOutBy = null;
				nextKeptOutLook = 0f;
				return(null);
			}
			if (Time.time < nextKeptOutLook && (keptOutBy == null || !keptOutBy.IsDead()))
			{
				return(keptOutBy);
			}
			nextKeptOutLook = Time.time + GateLookInterval;
			keptOutBy = null;
			if (CityGates.EnemiesByGates(village).Count == 0)
			{
				return(null);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			int gate = GateToEnter(plan, here);
			if (gate < 0 || CityGates.KeepsGateShut(village, plan, gate, transform.position, true) == null)
			{
				return(null);
			}
			Vector2 call = CityGates.CallPoint(plan.Walls.Line, plan.Walls.Gates[gate], plan.StakesFrom, plan.MoatFrom, plan.MoatTo, here);
			keptOutBy = NearestOf(CityGates.EnemiesByGates(village), (Vector3 at) => BlocksWayIn(here, call, new Vector2(at.x - anchor.x, at.z - anchor.z)));
			return(keptOutBy);
		}

		/// <summary>
		/// Checks whether an enemy stands on a viking's way to where it calls from at a gate - within CityGates.WayClear of
		/// the way there
		/// </summary>
		/// <param name="here">Where the viking stands</param>
		/// <param name="call">Where it calls from</param>
		/// <param name="enemy">Where the enemy stands</param>
		/// <returns>True when it does</returns>
		internal static bool BlocksWayIn(Vector2 here, Vector2 call, Vector2 enemy)
		{
			return(CityGates.OnWayIn(here, call, enemy, CityGates.WayClear, CityGates.WayClear));
		}

		/// <summary>
		/// Finds the nearest to the viking of some enemies standing where a check says
		/// </summary>
		/// <param name="enemies">The enemies, of which any may have died or unloaded</param>
		/// <param name="where">Checks where one stands</param>
		/// <returns>The enemy, or null when there's none</returns>
		private Character NearestOf(List<Character> enemies, System.Predicate<Vector3> where)
		{
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character enemy in enemies)
			{
				if (enemy == null || enemy.IsDead() || !where(enemy.transform.position))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(enemy.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = enemy;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Checks whether the viking keeps inside its city's walls at night whatever takes it out through a gate, while an
		/// enemy outside them is near that gate (see CityGates.EnemyNearGate) - all but a gate guard or Farm Guard whose
		/// Farmer is still outside, who goes out to them if the gate stands open
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="gate">The gate's index</param>
		/// <returns>True when it does</returns>
		private bool HeldInside(CityPlan plan, int gate)
		{
			if (CityGates.EnemyNearGate(village, plan, gate, out float? _) == null)
			{
				return(false);
			}
			return(!((job is EscortJob escort && escort.FarmerOutside) || GuardedPoints().Count > 0));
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
		/// <param name="held">Whether the viking is already after the enemy</param>
		/// <returns>True when it does</returns>
		private bool LeftOutsideAtNight(Vector3 enemy, bool held = false)
		{
			if (!OutsideWallsAtNight(enemy) || NearGuardedFight(enemy))
			{
				return(false);
			}
			bool watches = (OnCityWalls(enemy) && NightWallGuard());
			return(LeavesOutsideAlone(true, ShutOutAtNight(), watches, Utils.DistanceXZ(enemy, transform.position), held));
		}

		/// <summary>
		/// How near an enemy outside a city's walls at night has to be for a viking on watch up on them to take it on, and
		/// how far off it lets go of one it's after, in meters - from past bowshot (see VikingCore.RangedAttackRange), so
		/// it's ready once the enemy is in range, and with a gap between the two, so one at the edge isn't taken on and let
		/// go of over and over
		/// </summary>
		internal const float WallWatchTake = 30f;
		internal const float WallWatchKeep = 35f;

		/// <summary>
		/// Works out whether a city's viking leaves an enemy alone at night, outside a raid - one outside the walls, while
		/// the viking is inside them, on the ground or off duty up on the walls. On watch up there it shoots one that comes
		/// near and leaves alone one farther off than WallWatchTake, or WallWatchKeep once it's after it, and outside the
		/// walls itself it runs in from it (see UpdateFlee)
		/// </summary>
		/// <param name="enemyOutside">Whether the enemy is outside the walls at night</param>
		/// <param name="vikingOutside">Whether the viking is outside the walls too</param>
		/// <param name="watchesOnWalls">Whether the viking is up on the walls, on watch there (see NightWallGuard)</param>
		/// <param name="distance">How far the enemy is from the viking, seen from above, in meters</param>
		/// <param name="held">Whether the viking is already after the enemy</param>
		/// <returns>True when it leaves the enemy alone</returns>
		internal static bool LeavesOutsideAlone(bool enemyOutside, bool vikingOutside, bool watchesOnWalls, float distance, bool held)
		{
			if (!enemyOutside || vikingOutside)
			{
				return(false);
			}
			return(!watchesOnWalls || distance > (held ? WallWatchKeep : WallWatchTake));
		}

		/// <summary>
		/// Says why the viking lets go of an enemy outside its city's walls at night (see LeftOutsideAtNight), for the log
		/// and its totals
		/// </summary>
		/// <returns>The reason, like "on the ground"</returns>
		private string OutsideLetGoWhy()
		{
			if (!UpOnCityWalls())
			{
				return("on the ground");
			}
			return(NightWallGuard() ? "on watch up on the walls, the enemy too far off" : "off duty up on the walls");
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
		/// night and the viking leaves it alone there (see LeftOutsideAtNight) - unless the enemy is within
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
		/// Ends the viking's run in from outside its city's walls at night once it's RunInDepth inside them (see
		/// RanInFarEnough), or once it's day or a raid is on, letting go of the gate held open for it so it closes behind it
		/// (see CityGates.LetGo) - and a viking working late that got inside stops, going back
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
			CityGates.LetGo(village, humanoid);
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
