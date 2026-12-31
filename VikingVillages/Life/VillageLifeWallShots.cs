using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// An archer shooting from up on its city's walls - through a raid keeping to a spot at the walkway's outer edge, and
	/// moving along the walkway's inner side to another when it has no shot from there (see CityWallSpots). At night,
	/// outside a raid, those on watch up there shoot from their post, and take a spot only for a shot they don't have from
	/// it (see NightWallGuard)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near its spot on the walls the viking has to get, how far off it can be pushed before it walks back, and how
		/// far from a spot the walkway's navmesh can be for it to be one to move to, in meters
		/// </summary>
		private const float WallSpotReach = 0.5f;
		private const float WallSpotKeep = 1.25f;
		private const float WallSpotSnap = 1f;

		/// <summary>
		/// How near a spot where the direct way along the walkway leaves the navmesh the viking follows its path instead,
		/// in meters
		/// </summary>
		private const float WalkwayAhead = 2f;

		/// <summary>
		/// How often the viking checks whether it still needs the spot it has taken on the walls, in seconds, and when it
		/// next does, in Time.time seconds
		/// </summary>
		private const float WallSpotCheckInterval = 2f;
		private float nextWallSpotCheck;

		/// <summary>
		/// The spot the viking last found the walkway at (see StandAt), and where on it that is
		/// </summary>
		private Vector3 wallStandFor;
		private Vector3 wallStand;

		/// <summary>
		/// Whether the viking is at its spot on the walls, when it came to it, and until when it stays where it is after a
		/// walk to one failed, in Time.time seconds
		/// </summary>
		private bool atWallSpot;
		private float wallCameAt = float.NegativeInfinity;
		private float wallStayUntil;

		/// <summary>
		/// Whether the viking has a shot at its enemy from its spot on the walls, since when it has had none, or below 0
		/// while it has one, and when it last looked for a spot, in Time.time seconds
		/// </summary>
		private bool wallShotClear;
		private float wallBlockedSince = -1f;
		private float wallLookedAt = float.NegativeInfinity;

		/// <summary>
		/// How long whether the viking is on watch up on the walls at night, and its role there, is kept, in seconds, when
		/// they're next worked out, in Time.time seconds, and both as last worked out (see NightWallGuard)
		/// </summary>
		private const float NightWallGuardInterval = 1f;
		private float nextNightWallGuard;
		private bool nightWallGuard;
		private CityWatch.Role nightWallRole;

		/// <summary>
		/// The soonest any viking on watch up on the walls at night looks for a spot with a clear shot, in Time.time
		/// seconds - one looks at a time, CityWallSpots.NightLookGap apart, as each look flies arrows from several spots
		/// </summary>
		private static float nextNightWallLook;

		/// <summary>
		/// Checks whether the viking keeps to the walls and shoots an enemy from there - an archer up on its city's walls
		/// through a raid, or on watch up there at night (see NightWallGuard), with the enemy outside them and not right up
		/// against it
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it does</returns>
		private bool ShootsFromWalls(Character enemy)
		{
			if (enemy == null || enemy.IsDead() || viking == null || !(VillageRaids.On(village) || NightWallGuard()) || Peaceful() || !viking.IsArcher())
			{
				return(false);
			}
			return(Vector3.Distance(enemy.transform.position, transform.position) - enemy.GetRadius() > ShotRules.SpotMinRange && OnCityWalls(enemy.transform.position));
		}

		/// <summary>
		/// Checks whether the viking is one of its city's Watch on watch in a role up on the walls (see CityWatch.UpTop)
		/// at night, outside a raid - worked out every NightWallGuardInterval seconds
		/// </summary>
		/// <returns>True when it is, with its role in nightWallRole, always false in a harbor, which has no walls</returns>
		private bool NightWallGuard()
		{
			if (!CityNight() || CityKind.IsHarbor(village))
			{
				return(false);
			}
			if (Time.time >= nextNightWallGuard)
			{
				nextNightWallGuard = Time.time + NightWallGuardInterval;
				ZDO zdo = nview.GetZDO();
				nightWallGuard = (CitySchedule.Now(zdo, out CitySchedule.Activity activity) && activity == CitySchedule.Activity.Work && CityWatch.RoleOf(village, zdo, out nightWallRole) && CityWatch.UpTop(nightWallRole));
			}
			return(nightWallGuard);
		}

		/// <summary>
		/// Checks whether the viking, on watch up on the walls at night, may leave its post for a spot with a clear shot
		/// (see CityWatch.MovesForShot)
		/// </summary>
		/// <returns>True when it may</returns>
		private bool MovesForNightShot()
		{
			bool gate = (nightWallRole.Kind == CityWatch.Kind.Gate);
			return(CityWatch.MovesForShot(nightWallRole, gate && GroundGuardAway(CityBuilder.PlanOf(village.Zdo), nightWallRole.Index / 2)));
		}

		/// <summary>
		/// Lets go of the spot the viking has taken on the walls once the raid is over, or it's neither up there nor on its
		/// way - or outside a raid, once it isn't shooting an enemy from up there on watch at night (see ShootsFromWalls) -
		/// looking every WallSpotCheckInterval seconds
		/// </summary>
		private void UpdateWallSpot()
		{
			if (Time.time < nextWallSpotCheck)
			{
				return;
			}
			nextWallSpotCheck = Time.time + WallSpotCheckInterval;
			if (!CityWallSpots.Held(nview, out _))
			{
				return;
			}
			bool keeps = (VillageRaids.On(village) ? ((job is CityRaidJob post && post.OnWalls) || UpOnCityWalls()) : ShootsFromWalls(ai.m_targetCreature));
			if (!keeps)
			{
				CityWallSpots.LetGo(nview);
			}
		}

		/// <summary>
		/// Gets where the viking stands for a spot on the walls - on the walkway's navmesh there, or the nearest around it
		/// (see CityWallTops.Find) - looked for once for each spot it goes to
		/// </summary>
		/// <param name="spot">The spot, in the world</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="stand">Where it stands</param>
		/// <returns>False when there's no walkway there</returns>
		private bool StandAt(Vector3 spot, float level, out Vector3 stand)
		{
			if (spot != wallStandFor)
			{
				if (!CityWallTops.Find(spot, level, ai.m_pathAgentType, out Vector3 top))
				{
					stand = spot;
					return(false);
				}
				wallStandFor = spot;
				wallStand = top;
				atWallSpot = false;
			}
			stand = wallStand;
			return(true);
		}

		/// <summary>
		/// Checks whether the viking is at its spot on the walls - within WallSpotReach of it, or WallSpotKeep once it has
		/// got there, so being jostled doesn't have it shuffle - noting when it came to it
		/// </summary>
		/// <param name="stand">Where it stands there</param>
		/// <returns>True when it is</returns>
		private bool AtWallSpot(Vector3 stand)
		{
			bool there = (Utils.DistanceXZ(transform.position, stand) <= (atWallSpot ? WallSpotKeep : WallSpotReach) && Mathf.Abs(transform.position.y - stand.y) <= ClimbHeight);
			if (there && !atWallSpot)
			{
				wallCameAt = Time.time;
			}
			atWallSpot = there;
			return(there);
		}

		/// <summary>
		/// Walks the viking to its spot on the walls - up the stairs to the walkway, then along the walkway's inner side,
		/// past those standing at its outer edge, and out to the spot (see CityWallSpots.Step). Where the direct way
		/// along the walkway leaves the navmesh, like over a gate, it follows its path instead
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="stand">Where it stands there</param>
		/// <param name="run">True to run</param>
		/// <returns>True once it's there, or when it gave up, which sets moveFailed</returns>
		private bool GoToWallSpot(float dt, Vector3 stand, bool run)
		{
			if (AtWallSpot(stand))
			{
				ai.StopMoving();
				ResetStuck();
				return(true);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 position = transform.position;
			Vector2 here = new Vector2(position.x - anchor.x, position.z - anchor.z);
			Vector2 spot = new Vector2(stand.x - anchor.x, stand.z - anchor.z);
			if (plan != null && CityWallTops.AtWalkwayHeight(position.y, level) && !Sidestepping(stand))
			{
				CityLayout.Box line = plan.Walls.Line;
				int side = CityRaid.SideFacing(line, spot);
				if (CityWallSpots.OnWalkway(line, side, here))
				{
					Vector2 next = CityWallSpots.Step(line, side, here, spot);
					Vector3 way = ((next == spot) ? stand : new Vector3(anchor.x + next.x, stand.y, anchor.z + next.y));
					if (!PathCorners.LeavesNavmesh(ai, position, way, out float along) || along > WalkwayAhead)
					{
						mover = "along the city's walls";
						walkedThisUpdate = true;
						straightTo = way;
						straightAt = Time.time;
						ai.MoveTowards(way - position, run);
						bool gaveUp = CheckStuck(stand, way);
						AskWayWhenHeldUp(way, stand);
						return(gaveUp);
					}
				}
			}
			if (!GoUp(dt, stand, WallSpotReach, run))
			{
				return(false);
			}
			if (!moveFailed)
			{
				// The walk ends a little short of a spot at times, which is near enough
				atWallSpot = true;
				wallCameAt = Time.time;
			}
			return(true);
		}

		/// <summary>
		/// Has an archer up on the walls (see ShootsFromWalls) shoot its enemy from its spot there - going to
		/// the spot first, weighing its shot every ShotCheckInterval seconds, and letting the AI shoot while it's worth it
		/// and it sees the enemy. With no shot for a while (see CityWallSpots.LooksAgain), it moves to the nearest free spot
		/// along its side that has one (see FindWallShot), or with none to across from the raid once that has moved on (see
		/// FollowsRaid). Otherwise it stays where it is rather than coming down, facing the enemy, while the game's look for
		/// a nearer one goes on
		/// </summary>
		/// <remarks>
		/// One on watch at night shoots from its post, and looks for a spot only for an enemy in bowshot, while it may leave
		/// its post (see MovesForNightShot) and no other on watch has just looked (see nextNightWallLook)
		/// </remarks>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy</param>
		/// <returns>True to skip the AI's own update, false to let it shoot</returns>
		private bool UpdateWallShot(float dt, Character target)
		{
			if (humanoid.InAttack())
			{
				return(false);
			}
			if (!ai.IsAlerted())
			{
				ai.SetAlerted(true);
			}
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			ShotSetup setup = new ShotSetup();
			bool ready = (VikingCore.IsRanged(weapon) && ReadShot(weapon, out setup));
			bool inRange = (Vector3.Distance(target.transform.position, transform.position) - target.GetRadius() <= VikingCore.RangedAttackRange);
			if (target != shotTarget || Time.time >= nextShotCheck)
			{
				if (target != shotTarget)
				{
					ForgetShotLine();
					wallBlockedSince = -1f;
				}
				shotTarget = target;
				nextShotCheck = Time.time + ShotCheckInterval;
				if (!ready)
				{
					viking.EquipWeapon();
				}
				shotChance = ((ready && inRange) ? ShotChance(transform.position, target, setup, false) : 0f);
				wallShotClear = (ShotRules.WorthShooting(shotChance) && ai.CanSeeTarget(target));
				if (ready && inRange)
				{
					TallyWeighing(target, wallShotClear);
				}
			}
			bool night = !VillageRaids.On(village);
			if ((!night || CityWallSpots.Held(nview, out _)) && WalksToWallSpot(dt))
			{
				return(true);
			}
			if (wallShotClear && ready && inRange)
			{
				if (shotBlocked)
				{
					LogShot(target, "has a clear shot again");
				}
				shotBlocked = false;
				shotNoSpot = false;
				wallBlockedSince = -1f;
				return(false);
			}
			shotBlocked = true;
			if (wallBlockedSince < 0f)
			{
				wallBlockedSince = Time.time;
			}
			bool looks = (ready && CityWallSpots.LooksAgain(Time.time, wallBlockedSince, wallCameAt, wallLookedAt));
			if (looks && night && !CityWallSpots.LooksAtNight(inRange, Time.time, wallStayUntil, nextNightWallLook))
			{
				looks = false;
			}
			if (looks)
			{
				wallLookedAt = Time.time;
				if (night && !MovesForNightShot())
				{
					shotNoSpot = true;
					LogShot(target, "stays at its post to work the gate, the guard below being away");
				}
				else
				{
					if (night)
					{
						nextNightWallLook = Time.time + CityWallSpots.NightLookGap;
					}
					shotNoSpot = !FindWallShot(target, setup, night, out Vector3 spot);
					if (!shotNoSpot)
					{
						LogShot(target, "moves to " + Coords.Of(spot, "F1") + " along the walls for a clear shot");
						if (night)
						{
							TestLog.Count("City", "Night guards moving along the walls for a clear shot");
						}
						CityWallSpots.Take(nview, spot);
						return(true);
					}
					if (!night && FollowsRaid())
					{
						LogShot(target, "goes to a spot on the walls across from where the raid is now");
						return(true);
					}
					LogShot(target, "finds no spot along the walls with a clear shot, so it stays at its own");
				}
			}
			mover = "holding its place on the walls against " + target.GetHoverName();
			ai.StopMoving();
			ai.LookAt(target.GetCenterPoint());
			ai.UpdateTarget(humanoid, dt, out bool _, out bool _);
			return(true);
		}

		/// <summary>
		/// Walks an archer up on the walls to the spot it has taken there while it isn't at it, taking the free one nearest
		/// it when it has none. One whose walk there fails lets go of the spot and stays where it is for
		/// CityWallSpots.MoveRest
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it walks</returns>
		private bool WalksToWallSpot(float dt)
		{
			if (Time.time < wallStayUntil)
			{
				return(false);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			if (!CityWallSpots.Held(nview, out Vector3 spot))
			{
				Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
				CityLayout.Box line = plan.Walls.Line;
				if (!CityWallSpots.Nearest(line, plan.Walls.Gates, CityRaid.SideFacing(line, here), here, CityWallSpots.Taken(nview, anchor), out Vector2 free))
				{
					wallStayUntil = Time.time + CityWallSpots.MoveRest;
					return(false);
				}
				spot = new Vector3(anchor.x + free.x, level, anchor.z + free.y);
				CityWallSpots.Take(nview, spot);
			}
			if (StandAt(spot, level, out Vector3 stand))
			{
				if (AtWallSpot(stand))
				{
					return(false);
				}
				moveFailed = false;
				if (!GoToWallSpot(dt, stand, true))
				{
					return(true);
				}
				if (!moveFailed)
				{
					return(false);
				}
				moveFailed = false;
			}
			CityWallSpots.LetGo(nview);
			wallStayUntil = Time.time + CityWallSpots.MoveRest;
			return(false);
		}

		/// <summary>
		/// Takes the archer a spot across from where the raid is now, when the one it has isn't anymore (see
		/// CityWallSpots.TakePost) - its place is otherwise only picked again between fights
		/// </summary>
		/// <returns>True when it took another spot than it had</returns>
		private bool FollowsRaid()
		{
			if (!VillageRaids.Where(village, out Vector3 raid))
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			CityWallSpots.Held(nview, out Vector3 held);
			return(CityWallSpots.TakePost(nview, CityBuilder.PlanOf(village.Zdo), anchor, level, new Vector2(raid.x - anchor.x, raid.z - anchor.z), out Vector3 spot) && spot != held);
		}

		/// <summary>
		/// Finds the nearest free spot along the archer's side of the walls with a clear shot at an enemy (see
		/// CityWallSpots.ToTry), on the walkway's navmesh with a way to it. One on watch at night, up at a corner, looks along
		/// the side the enemy is off (see CityWallSpots.SideToward), and near its post (see CityWatch.RoamFor)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <param name="night">Whether it's on watch at night, outside a raid (see NightWallGuard)</param>
		/// <param name="spot">The spot, in the world at the city's ground level</param>
		/// <returns>True when it found one</returns>
		private bool FindWallShot(Character target, ShotSetup setup, bool night, out Vector3 spot)
		{
			long start = PerfLog.Start();
			bool found = SearchWallShot(target, setup, night, out spot);
			PerfLog.End(PerfLog.LifeGroup, "wall shots: look for a spot", start);
			return(found);
		}

		/// <summary>
		/// Looks for the spot for FindWallShot, which times it for the test log's PerfLog
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How the archer's shots fly</param>
		/// <param name="night">Whether it's on watch at night, outside a raid</param>
		/// <param name="spot">The spot, in the world at the city's ground level</param>
		/// <returns>True when it found one</returns>
		private bool SearchWallShot(Character target, ShotSetup setup, bool night, out Vector3 spot)
		{
			spot = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			Vector3 from = transform.position;
			Vector3 at = target.transform.position;
			Vector2 here = new Vector2(from.x - anchor.x, from.z - anchor.z);
			CityLayout.Box line = plan.Walls.Line;
			float reach = CityWallSpots.ReachAcross(target.GetRadius() + VikingCore.RangedAttackRange * ShotRules.SpotRangeShare, from.y - at.y);
			Vector2 enemy = new Vector2(at.x - anchor.x, at.z - anchor.z);
			int side = (night ? CityWallSpots.SideToward(line, here, enemy) : CityRaid.SideFacing(line, here));
			Vector2 post = here;
			float roam = float.PositiveInfinity;
			if (night)
			{
				roam = CityWatch.RoamFor(nightWallRole);
				List<Vector2> points = CityWatch.TopPointsFor(plan, nightWallRole);
				if (points.Count == 1)
				{
					post = points[0];
				}
			}
			List<Vector2> spots = CityWallSpots.ToTry(line, plan.Walls.Gates, side, here, enemy, reach, CityWallSpots.Taken(nview, anchor), post, roam);
			foreach (Vector2 each in spots)
			{
				Vector3 tried = new Vector3(anchor.x + each.x, level, anchor.z + each.y);
				if (!CityWallTops.Find(tried, level, ai.m_pathAgentType, out Vector3 top) || Utils.DistanceXZ(top, tried) > WallSpotSnap)
				{
					continue;
				}
				if (ShotRules.WorthShooting(ShotChance(top, target, setup, true)) && ai.HavePath(top))
				{
					spot = tried;
					return(true);
				}
			}
			return(false);
		}
	}
}
