using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// A city's Watch viking keeping its role on watch (see CityWatch) - a lookout standing at its post looking out,
	/// or a patrol walking its round - for as long as its shift's watch lasts
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How long a Watch viking keeps at its post before looking at its other jobs again, how near a point it has to
		/// get, and how long it stands at each corner of its round, in seconds and meters
		/// </summary>
		private const float WatchStint = 60f;
		private const float WatchReach = 1.5f;
		private const float PatrolPause = 4f;

		/// <summary>
		/// How often a gate guard at its post at night looks for a Farmer working late outside the walls to go out with
		/// (see LateFarmerFor), in seconds
		/// </summary>
		private const float LateFarmerLookInterval = 5f;

		/// <summary>
		/// How long a Watch viking keeps watch on the ground when no spot up top was found while the navmesh there isn't
		/// built yet or hasn't caught up with the walls (see CityWallTops.JudgeMiss), as just after the city loads,
		/// before looking at its jobs again to look for it again, in seconds (see StintFor)
		/// </summary>
		private const float NavmeshRetry = 5f;

		/// <summary>
		/// How often a Watch viking standing at its post marks the navmesh tile under it as in use, in seconds - sooner
		/// than the game's 30 seconds (Pathfinding.m_tileTimeout) after which it drops a tile no creature's path or search
		/// has used, which would take the walkway it stands on out of the navmesh, so its next look for its spot up top
		/// (see TopSpots) finds none
		/// </summary>
		internal const float NavmeshKeep = 20f;

		/// <summary>
		/// How far below a spot up on the walls a viking has to be, within ClimbNear of it seen from above, to climb toward
		/// it rather than walk (see ClimbToward), and how near a corner of its path it has to be to take it as passed, in
		/// meters
		/// </summary>
		private const float ClimbHeight = 2f;
		private const float ClimbNear = 6f;
		private const float ClimbCornerReach = 0.5f;

		/// <summary>
		/// How long after its last step up its climbing path a viking still counts as on its way up toward the same
		/// spot, climbing on past ClimbNear where its path leads away from the spot to the stairs (see ClimbsToward), in
		/// seconds, and how far from the spot seen from above it climbs on, in meters
		/// </summary>
		private const float ClimbKeepTime = 1f;
		private const float ClimbKeepNear = 10f;

		/// <summary>
		/// How far below or above a spot a viking near enough to it seen from above for its walk to count as there can
		/// stand and still be there, rather than following its path on toward it (see ClimbsFromUnder), in meters,
		/// unless the walk asks for another height (see GoUp)
		/// </summary>
		private const float ArriveBelow = 1f;

		/// <summary>
		/// How the viking's last walk toward a spot up top ended when it gave up (see GoUp) - its climbing path's search
		/// found no way up, its climb got nowhere, or its walk there got nowhere
		/// </summary>
		internal enum UpEnd
		{
			NoPath,
			ClimbStuck,
			WalkGivenUp
		}

		/// <summary>
		/// How the viking's last walk toward a spot up top ended, read once it gave up (see KeepWatchBelow)
		/// </summary>
		private UpEnd upEnd = UpEnd.WalkGivenUp;

		/// <summary>
		/// How far from a linked ladder run's line seen from above, and past its ends, and how far above or below its
		/// slope, a viking that's held up counts as held up by it, for the "Ladder stuck:" line, in meters, how far over
		/// its head a piece is looked for, from a body's middle, and how far above the floor past the run's head the look
		/// for a piece over that floor starts
		/// </summary>
		private const float LadderStuckReach = 1f;
		private const float LadderStuckRise = 2f;
		private const float OverheadFrom = 1f;
		private const float OverheadReach = 2f;
		private const float HeadroomFrom = 0.1f;

		/// <summary>
		/// Where the viking stood when the hold-up its last "Ladder stuck:" line was written for began (see stuckFrom), so
		/// each is written once
		/// </summary>
		private Vector3 ladderStuckLoggedFrom = Vector3.positiveInfinity;

		/// <summary>
		/// The layers looked across for a piece over a held-up viking's head (see OverheadNote and WalkOutFromUnder)
		/// </summary>
		private static int overheadMask;

		/// <summary>
		/// How long a viking's climbing path (see ClimbToward) is kept before it's searched again, in seconds, how long it's
		/// kept while the viking follows it (see FollowsClimbPath), as long as the game's AI keeps a path to the same spot
		/// (see BaseAI.FindPath), and how far the spot can move before it's searched again sooner, in meters. A search from
		/// just short of a navmesh tile's edge starts back at the near end of the link over the edge, so on stairs across
		/// one, searching every second would keep turning the viking back
		/// </summary>
		private const float ClimbSearchInterval = 1f;
		private const float ClimbPathKeep = 5f;
		private const float ClimbSearchMove = 1f;

		/// <summary>
		/// How far from its climbing path a viking can be and still follow it, in meters (see FollowsClimbPath)
		/// </summary>
		private const float ClimbPathNear = 1.5f;

		/// <summary>
		/// How far below or above a spot a climbing viking has to come to be on the spot's floor, where it walks the rest of
		/// the way (see ClimbsOnToFloor), in meters
		/// </summary>
		private const float ClimbFloorLevel = 0.3f;

		/// <summary>
		/// The least time between two searches the game's AI makes for a path, in seconds, as BaseAI.FindPath has it (see
		/// PathFromBeforeClimb)
		/// </summary>
		private const float AIPathWait = 1f;

		/// <summary>
		/// The viking's climbing path, searched for itself rather than through its AI's own path, which its AI keeps for
		/// whatever it walked to last, with the corners it has passed dropped - when that search was made, in Time.time
		/// seconds, the spot it was for, and whether it found a way, whole or not
		/// </summary>
		private readonly List<Vector3> climbPath = new List<Vector3>();
		private float climbSearchedAt = float.NegativeInfinity;
		private Vector3 climbSearchedFor;
		private bool climbFound;

		/// <summary>
		/// Where the stretch of the climbing path the viking is on starts - the last corner it passed, or where the path was
		/// searched from - and when it last went along the path, in Time.time seconds (see FollowsClimbPath)
		/// </summary>
		private Vector3 climbStretchFrom;
		private float climbFollowedAt = float.NegativeInfinity;

		/// <summary>
		/// Whether the viking's last step toward a spot that may be on another floor was along its climbing path rather than
		/// a walk (see GoUp and ClimbsOnToFloor)
		/// </summary>
		private bool climbedLast;

		/// <summary>
		/// When the viking last climbed rather than walked, in Time.time seconds - and for the log (see ClimbText), whether
		/// the climbing path's last search found a whole way, looked at only in test or debug mode, whether it stood on or
		/// over a ladder's rungs then, which keeps the path it has, and the run's end the path's last search started from,
		/// or infinity when it started where the viking stood
		/// </summary>
		private float climbedAt = -1f;
		private bool climbWhole;
		private bool climbOnLadder;
		private Vector3 climbFromEnd = Vector3.positiveInfinity;

		/// <summary>
		/// For the "Route flip:" line (see NoteRouteFlip) - the spot the viking's walk toward a spot up top was last noted
		/// for, whether it climbed its own path there then rather than walked, what moved it the last time it climbed and
		/// the last time it walked, and when it switched between climbing and walking within the last RouteFlipWindow
		/// seconds, oldest first
		/// </summary>
		private Vector3 routeTarget = Vector3.positiveInfinity;
		private bool routeClimbing;
		private string routeClimbMover;
		private string routeWalkMover;
		private readonly List<float> routeFlips = new List<float>();

		/// <summary>
		/// How long the switches between climbing and walking toward one spot are counted over, in seconds, and how many
		/// there are at most in that time before the "Route flip:" line is written (see NoteRouteFlip)
		/// </summary>
		private const float RouteFlipWindow = 10f;
		private const int RouteFlipMost = 4;

		/// <summary>
		/// How long a Watch viking that found no way up to its spot, or gave up its walk there, keeps watch on the ground
		/// instead before trying up top again, in seconds
		/// </summary>
		private const float NoWayUpTime = 300f;

		/// <summary>
		/// How often each viking's "Way up:" line is written at most, in seconds, and how far from a point the navmesh is
		/// looked for when working out the paths it gives, in meters
		/// </summary>
		private const float NoWayUpLogInterval = 60f;
		private const float NoWayUpSnap = 1.5f;

		/// <summary>
		/// Until when the viking keeps watch on the ground rather than up top, in Time.time seconds, and when its next
		/// "Way up:" line can be written
		/// </summary>
		private float noWayUpUntil = -1f;
		private float nextNoWayUpLog;

		/// <summary>
		/// The point on the walkway the viking's first look found no spot up top around, with the navmesh there built,
		/// and when, in Time.time seconds, or -1 when its last look found every spot or the navmesh there wasn't built
		/// (see JudgeTopMiss)
		/// </summary>
		private Vector3 topMissProbe;
		private float topMissAt = -1f;

		/// <summary>
		/// How long a Watch viking whose watch is over waits at its post for its relief before leaving anyway, and how
		/// near its relief has to come, in seconds and meters
		/// </summary>
		private const float ReliefTimeout = 90f;
		private const float ReliefReach = 6f;

		/// <summary>
		/// What a Watch viking says as its relief takes over, with "{name}" for the relief's name (see
		/// VikingSpeech.Address)
		/// </summary>
		internal static readonly string[] HandOverLines =
		{
			"All yours, {name}.",
			"Quiet so far, {name}. Keep it that way.",
			"Your post, {name}. I'm off to eat.",
			"About time, {name}. My feet are killing me."
		};

		/// <summary>
		/// When the viking's watch ended while it was at its post or out with a Farmer working late, in Time.time seconds,
		/// or -1 while it's on watch or gone
		/// </summary>
		private float watchEndedAt = -1f;

		/// <summary>
		/// The point of its round the viking walks to next, kept from one stint to the next so it goes on all the way
		/// around, or -1 when it isn't on a round
		/// </summary>
		private int watchRoundNext = -1;

		/// <summary>
		/// Picks the point a viking's round goes on from - the one it was walking to, or for a round it starts, the one
		/// nearest the viking it relieves while they still wait for it, so the watch is handed over, or else nearest it
		/// </summary>
		/// <param name="role">Its role</param>
		/// <param name="points">The round's points</param>
		/// <returns>The point's index</returns>
		private int RoundStart(CityWatch.Role role, List<Vector3> points)
		{
			if (watchRoundNext >= 0)
			{
				return(watchRoundNext % points.Count);
			}
			// The shifts relieve each other, so the one that would relieve it is the one it relieves
			Character relieved = ReliefWithin(role, float.MaxValue);
			VillageLife theirs = ((relieved != null) ? relieved.GetComponent<VillageLife>() : null);
			return(NearestPoint(points, ((theirs != null && theirs.watchEndedAt >= 0f) ? relieved.transform.position : transform.position)));
		}

		/// <summary>
		/// Finds the point nearest a spot, seen from above
		/// </summary>
		/// <param name="points">The points, at least one</param>
		/// <param name="spot">The spot</param>
		/// <returns>The point's index</returns>
		internal static int NearestPoint(List<Vector3> points, Vector3 spot)
		{
			int nearest = 0;
			for (int i = 1; i < points.Count; i++)
			{
				if (Utils.DistanceXZ(points[i], spot) < Utils.DistanceXZ(points[nearest], spot))
				{
					nearest = i;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// The spot a sign marks that the viking last picked to stand at as a lookout (see WatchIdleSpot), and until when
		/// it keeps it before it moves on to another, in Time.time seconds (see CityMarks.MovesOn)
		/// </summary>
		private Vector3 watchIdleSpot;
		private float watchIdleUntil;

		/// <summary>
		/// How near a spot a sign marks a lookout with none picked yet has to stand to take it, seen from above and up or
		/// down, in meters - as one does that starts there when its city is new or caught up (see CityStartSpots.PostSpot)
		/// </summary>
		private const float IdleSpotStandReach = 1f;

		/// <summary>
		/// Finds the Watch viking of the next shift with the same role, come within a distance of the viking
		/// </summary>
		/// <param name="role">The viking's role</param>
		/// <param name="reach">How near the relief has to be, seen from above, in meters - ReliefReach for one that's here</param>
		/// <returns>The relief, or null when it isn't that near</returns>
		private Character ReliefWithin(CityWatch.Role role, float reach)
		{
			CityProfessions.Shift relief = CityWatch.Relief(CityProfessions.ShiftOf(nview.GetZDO()));
			foreach (Character character in Character.GetAllCharacters())
			{
				ZNetView view = character.GetComponent<ZNetView>();
				ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
				if (zdo == null || character.IsDead() || CityProfessions.Of(zdo) != CityProfessions.Profession.Watch || CityProfessions.ShiftOf(zdo) != relief || Utils.DistanceXZ(character.transform.position, transform.position) > reach)
				{
					continue;
				}
				if (CityWatch.RoleOf(village, zdo, out CityWatch.Role theirs) && theirs.Kind == role.Kind && theirs.Index == role.Index)
				{
					return(character);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out why a Watch viking's relief didn't come in time, for the log's totals
		/// </summary>
		/// <param name="known">Whether the relief was found and this client runs it, so its job is known</param>
		/// <param name="onWatch">Whether the relief is on its watch job</param>
		/// <param name="spotOff">How far the spot the relief is heading for is from where the viking waits, seen from
		/// above, in meters</param>
		/// <returns>"heading for another spot" for a relief on watch heading for a spot farther than ReliefReach from
		/// the viking, "near but not there in time" for one heading for a spot within it, "still on other work" for one
		/// doing something else, and "other" for one not found or run by another client</returns>
		internal static string ReliefMissWhy(bool known, bool onWatch, float spotOff)
		{
			if (!known)
			{
				return("other");
			}
			if (!onWatch)
			{
				return("still on other work");
			}
			return((spotOff > ReliefReach) ? "heading for another spot" : "near but not there in time");
		}

		/// <summary>
		/// Writes to the log that a Watch viking's relief never came and it leaves its post, counting it by why (see
		/// ReliefMissWhy) - naming the Watch viking of the next shift with its role wherever it is, how far off it is,
		/// its job, what its schedule last had it doing and the spot it's heading for, against where this viking waits
		/// </summary>
		/// <param name="role">The viking's role</param>
		private void LogReliefMissed(CityWatch.Role role)
		{
			string line = "City: " + LogName() + "'s relief at " + role.Kind + " " + role.Index + " never came, so it leaves its post";
			Vector3 waits = transform.position;
			Character relief = ReliefWithin(role, float.MaxValue);
			VillageLife theirs = ((relief != null) ? relief.GetComponent<VillageLife>() : null);
			bool known = (theirs != null && theirs.nview != null && theirs.nview.IsValid() && theirs.nview.IsOwner());
			bool onWatch = false;
			float spotOff = 0f;
			if (relief == null)
			{
				line += " - no Watch viking of the next shift with its role is loaded";
			}
			else
			{
				line += " - its relief " + TestLog.Name(relief) + ", " + Utils.DistanceXZ(relief.transform.position, waits).ToString("F1") + "m off";
				if (!known)
				{
					line += ", run by another client";
				}
				else
				{
					string activity = (theirs.lastCityActivity.HasValue ? theirs.lastCityActivity.Value.ToString() : "none");
					line += ", " + theirs.LogJob() + ", its schedule at " + activity;
					Vector3 spot = Vector3.zero;
					bool heading = false;
					if (theirs.job is WatchPostJob post)
					{
						post.GoingUp(out CityWatch.Role _, out spot);
						onWatch = true;
						heading = true;
					}
					else if (theirs.walkNotedAt >= 0f && Time.time - theirs.walkNotedAt <= HeadOnRecent)
					{
						spot = theirs.walkTarget;
						heading = true;
					}
					if (heading)
					{
						spotOff = Utils.DistanceXZ(spot, waits);
						line += ", heading for " + Coords.Of(spot, "F1") + ", " + spotOff.ToString("F1") + "m from where it waits at " + Coords.Of(waits, "F1");
					}
					else
					{
						line += ", walking nowhere, while it waits at " + Coords.Of(waits, "F1");
					}
				}
			}
			string why = ReliefMissWhy(known, onWatch, spotOff);
			Plugin.Log.LogInfo(line + " - " + why);
			TestLog.Count("City", "Watch left unrelieved");
			TestLog.Count("Watch left unrelieved, by why", why);
		}

		/// <summary>
		/// Finds a city Watch viking's watch job while its schedule has it on watch - going out with a Farmer working late
		/// at night for a gate guard (see LateFarmerFor), or else keeping its post or round, on the ground below while
		/// it lately found no way up (see NoWayUpTime). A lookout whose tower or gate marks spots for its role to stand
		/// idle at keeps watch at one of them (see WatchIdleSpot) rather than its post's own spot
		/// </summary>
		/// <returns>The job, or null when it isn't on watch</returns>
		private Job FindWatchPost()
		{
			if (CityActivity() != CitySchedule.Activity.Work || !CityWatch.RoleOf(village, nview.GetZDO(), out CityWatch.Role role))
			{
				NoteEscort(null, false, "");
				watchRoundNext = -1;
				return(null);
			}
			watchEndedAt = -1f;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			// At night, a gate's first guard goes out with the Farmers working late outside the walls
			Character farmer = ((plan != null) ? LateFarmerFor(plan, role) : null);
			NoteEscort(farmer, true, role.Kind + " " + role.Index);
			if (farmer != null)
			{
				return(new EscortJob(this, farmer, role.Index % 2, WatchStint, role));
			}
			List<Vector2> points = ((plan != null) ? CityWatch.PointsFor(plan, role) : new List<Vector2>());
			if (points.Count == 0)
			{
				return(null);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			List<Vector3> ground = points.ConvertAll((Vector2 point) => new Vector3(anchor.x + point.x, level, anchor.z + point.y));
			List<Vector3> spots = null;
			bool lookSoon = false;
			float facing = float.NaN;
			CityMarks.Spot? idle = WatchIdleSpot(plan, role);
			if (idle.HasValue && !CityWatch.UpTop(role))
			{
				ground = new List<Vector3> { idle.Value.Position };
				facing = idle.Value.Yaw;
			}
			else if (CityWatch.UpTop(role) && Time.time < noWayUpUntil)
			{
				TestLog.Count("City", "Watch kept below while its way up failed, " + role.Kind);
			}
			else if (idle.HasValue)
			{
				spots = new List<Vector3> { idle.Value.Position };
				facing = idle.Value.Yaw;
			}
			else
			{
				spots = TopSpots(plan, role, anchor, level, out lookSoon);
			}
			return(new WatchPostJob(this, role, spots ?? ground, ground, StintFor(lookSoon), facing));
		}

		/// <summary>
		/// Picks the spot a lookout stands at among those its tower or gate marks for its role to stand idle at (see
		/// CityMarks.IdleFor) - the one it picked last while it's still among them, until it has kept it long enough and
		/// moves on to another at random (see CityMarks.MovesOn), or with none picked, one it stands at (see
		/// IdleSpotStandReach), or else one at random
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">Its role on watch</param>
		/// <returns>The spot, or null when its tower or gate marks none for its role</returns>
		private CityMarks.Spot? WatchIdleSpot(CityPlan plan, CityWatch.Role role)
		{
			List<CityMarks.Spot> idle = CityMarks.IdleFor(village, plan, role);
			if (idle.Count == 0)
			{
				return(null);
			}
			int kept = CityMarks.IndexOf(idle, watchIdleSpot);
			if (kept >= 0)
			{
				List<CityMarks.Spot> elsewhere = CityMarks.Elsewhere(idle, watchIdleSpot, GatherClearance);
				if (!CityMarks.MovesOn(elsewhere.Count, watchIdleUntil, Time.time))
				{
					return(idle[kept]);
				}
				idle = elsewhere;
			}
			else
			{
				Vector3 here = transform.position;
				kept = idle.FindIndex((CityMarks.Spot spot) => Utils.DistanceXZ(spot.Position, here) <= IdleSpotStandReach && Mathf.Abs(spot.Position.y - here.y) <= IdleSpotStandReach);
				if (kept >= 0)
				{
					idle = new List<CityMarks.Spot> { idle[kept] };
				}
			}
			CityMarks.Spot pick = idle[Random.Range(0, idle.Count)];
			watchIdleSpot = pick.Position;
			watchIdleUntil = CityMarks.KeepUntil();
			return(pick);
		}

		/// <summary>
		/// Works out how long a Watch viking keeps at its watch job before looking at its jobs again - NavmeshRetry when
		/// no spot up top was found while the navmesh there isn't built yet or hasn't caught up with the walls, so it
		/// looks for it again once it has (see CityWallTops.JudgeMiss), and WatchStint otherwise
		/// </summary>
		/// <param name="lookSoon">Whether no spot up top was found while the navmesh there isn't built yet or hasn't
		/// caught up with the walls</param>
		/// <returns>How long, in seconds</returns>
		internal static float StintFor(bool lookSoon)
		{
			return(lookSoon ? NavmeshRetry : WatchStint);
		}

		/// <summary>
		/// Checks whether a Watch viking standing at its post marks the navmesh tile under it as in use again (see
		/// NavmeshKeep)
		/// </summary>
		/// <param name="keptAt">When it last did, in Time.time seconds, or below 0 when it hasn't yet</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <returns>True when it's due</returns>
		internal static bool NavmeshKeepDue(float keptAt, float now)
		{
			return(keptAt < 0f || now - keptAt >= NavmeshKeep);
		}

		/// <summary>
		/// Marks the navmesh tile under the viking as in use, so the game keeps it while the viking stands still (see
		/// NavmeshKeep)
		/// </summary>
		private void KeepNavmeshUnder()
		{
			if (Pathfinding.instance != null && ai != null)
			{
				Pathfinding.instance.PokePoint(transform.position, ai.m_pathAgentType);
			}
		}

		/// <summary>
		/// Has a Watch viking that found no way up to its spot, got stuck climbing up to it, or gave up its walk there,
		/// keep watch on the ground below for NoWayUpTime seconds, saying so in the log and counting it - which of the
		/// three it was (see GoUp), for a stuck climb how far below the spot it got, whether it stands on the navmesh, what
		/// touches it and its climbing path, and for a walk given up, whether up on the walls already, upstairs in the city
		/// inside them, on a ladder's rungs up to them or on its way, what moved it and the door its way went through
		/// </summary>
		/// <param name="role">Its role on watch</param>
		/// <param name="spot">The spot up top it was going to</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		private void KeepWatchBelow(CityWatch.Role role, Vector3 spot, float level)
		{
			noWayUpUntil = Time.time + NoWayUpTime;
			TestLog.Count("City", "Watch moved down to the ground, " + role.Kind);
			Vector3 position = transform.position;
			// A ladder's rungs rise past the walkway's least height on the way up a tower, so a viking on them is on its way
			bool onRungs = LadderLinks.OnLadder(position, out _);
			bool upTop = (CityWallTops.IsUpTop(position.y, level) && !onRungs);
			// Up high inside the ring road is a house's upstairs, like the barracks' loft, rather than the walls
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			Vector3 anchor = village.Zdo.GetPosition();
			bool onWalls = (plan == null || (plan.Harbor == null && CityWallTops.OnWallStrip(new Vector2(position.x - anchor.x, position.z - anchor.z), plan.Walls)));
			TestLog.Count("Watch kept on the ground, by why", UpEndName(upEnd, upTop, onWalls, onRungs));
			string post = "its post at " + role.Kind + " " + role.Index + ", " + Coords.Of(spot, "F1");
			string below = ", so it keeps watch on the ground below for " + (NoWayUpTime / 60f).ToString("F0") + " minutes";
			if (upEnd == UpEnd.NoPath)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " finds no way up to " + post + below);
				return;
			}
			if (upEnd == UpEnd.ClimbStuck)
			{
				Plugin.Log.LogInfo("City: " + LogName() + " gets stuck climbing up to " + post + ", " + (spot.y - position.y).ToString("F1") + "m below it, standing " + PathCorners.StandNote(ai.m_pathAgentType, position) + ", touching " + TouchingNote() + " - " + ClimbText() + below);
				return;
			}
			string door = VikingDoors.DebugLine(humanoid).Trim();
			string where = (upTop ? (onWalls ? "up on the walls already" : "upstairs") : (onRungs ? "on a ladder up to it" : "on its way there"));
			Plugin.Log.LogInfo("City: " + LogName() + " gives up its walk to " + post + ", " + where + " - moved by " + mover + ", " + ((door.Length > 0) ? door : "no door on its way") + below);
		}

		/// <summary>
		/// Has a Watch viking that's freed after trying to walk to its spot up top without getting anywhere (see
		/// FreeIfTrapped) keep watch on the ground below for NoWayUpTime seconds, as one that gave up its walk there does
		/// (see KeepWatchBelow), rather than walking back to whatever held it - saying so in the log and counting it
		/// </summary>
		/// <returns>True when it was on its way to a spot up top, so its job is dropped for FindWatchPost to keep it on the
		/// ground</returns>
		private bool KeepWatchBelowWhenFreed()
		{
			if (!(job is WatchPostJob watch) || !watch.GoingUp(out CityWatch.Role role, out Vector3 spot))
			{
				return(false);
			}
			noWayUpUntil = Time.time + NoWayUpTime;
			TestLog.Count("Watch kept on the ground, by why", "freed on its way up");
			Plugin.Log.LogInfo("City: " + LogName() + " is freed on its way up to its post at " + role.Kind + " " + role.Index + ", " + Coords.Of(spot, "F1") + ", so it keeps watch on the ground below for " + (NoWayUpTime / 60f).ToString("F0") + " minutes");
			return(true);
		}

		/// <summary>
		/// Names why a Watch viking keeps watch on the ground below, for its count (see KeepWatchBelow)
		/// </summary>
		/// <param name="end">How its walk toward its spot up top ended</param>
		/// <param name="upTop">Whether it stands up high, at the walls' height or near it</param>
		/// <param name="onWalls">Whether it stands on the walls' strip (see CityWallTops.OnWallStrip), not upstairs in
		/// the city inside them</param>
		/// <param name="onRungs">Whether it stands on a ladder's rungs</param>
		/// <returns>The why</returns>
		internal static string UpEndName(UpEnd end, bool upTop, bool onWalls, bool onRungs)
		{
			if (end == UpEnd.NoPath)
			{
				return("no way up found");
			}
			if (end == UpEnd.ClimbStuck)
			{
				return("climb got stuck");
			}
			if (upTop)
			{
				return(onWalls ? "walk given up up on the walls" : "walk given up upstairs");
			}
			return(onRungs ? "walk given up on a ladder up" : "walk given up on the way");
		}

		/// <summary>
		/// Finds where a Watch viking whose role keeps watch up on the walls stands or walks up there (see
		/// CityWallTops), every one of its points found on the walkway - judging why one that isn't found wasn't, and
		/// saying so in the log (see JudgeTopMiss and LogNoTopSpot)
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="role">The viking's role</param>
		/// <param name="anchor">Where the city's anchor stands</param>
		/// <param name="level">The height the city's ground is leveled to</param>
		/// <param name="lookSoon">Set to true when a point isn't found up top while the navmesh there isn't built yet or
		/// hasn't caught up with the walls, so the viking looks again soon</param>
		/// <returns>The spots, or null for a role on the ground, or when one of them isn't found up top, which keeps it
		/// on the ground</returns>
		private List<Vector3> TopSpots(CityPlan plan, CityWatch.Role role, Vector3 anchor, float level, out bool lookSoon)
		{
			lookSoon = false;
			List<Vector2> points = CityWatch.TopPointsFor(plan, role);
			if (points.Count == 0)
			{
				return(null);
			}
			List<Vector3> spots = new List<Vector3>();
			foreach (Vector2 point in points)
			{
				if (!CityWallTops.Find(new Vector3(anchor.x + point.x, level, anchor.z + point.y), level, ai.m_pathAgentType, out Vector3 top))
				{
					TestLog.Count("City", "Watch kept on the ground, no way up found, " + role.Kind);
					Vector3 probe = new Vector3(anchor.x + point.x, level + CityWallTops.WalkwayRise, anchor.z + point.y);
					CityWallTops.Miss miss = JudgeTopMiss(probe);
					lookSoon = (miss != CityWallTops.Miss.Stands);
					LogNoTopSpot(role, probe, miss);
					return(null);
				}
				spots.Add(top);
			}
			topMissAt = -1f;
			return(spots);
		}

		/// <summary>
		/// Judges why the viking found no spot up top around a point on the walkway (see CityWallTops.JudgeMissAt) - its
		/// first look there to find none being the first since it last looked around another point, as each of its role's
		/// points is judged on its own
		/// </summary>
		/// <param name="probe">The point on the walkway probed around</param>
		/// <returns>Why</returns>
		private CityWallTops.Miss JudgeTopMiss(Vector3 probe)
		{
			if (topMissProbe != probe)
			{
				topMissAt = -1f;
			}
			topMissProbe = probe;
			return(CityWallTops.JudgeMissAt(probe, ai.m_pathAgentType, ref topMissAt));
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, that a Watch viking found no spot up top for one of its role's
		/// points - its role, its city, the point on the walkway probed around, why (see JudgeTopMiss), the navmesh tiles
		/// there against its first look there (see NavmeshPoints.DescribeTiles), when the zone there was found loaded,
		/// and whether it looks again soon or keeps watch on the ground this stint - counting each why
		/// </summary>
		/// <param name="role">Its role on watch</param>
		/// <param name="probe">The point on the walkway probed around</param>
		/// <param name="miss">Why it found none</param>
		private void LogNoTopSpot(CityWatch.Role role, Vector3 probe, CityWallTops.Miss miss)
		{
			TestLog.Count("Watch spots up top not found, by why", CityWallTops.MissName(miss));
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			string then = ((miss != CityWallTops.Miss.Stands) ? "so it keeps watch on the ground and looks again in " + NavmeshRetry.ToString("F0") + "s" : "so it keeps watch on the ground for " + WatchStint.ToString("F0") + "s");
			float since = ((topMissAt >= 0f) ? Time.time - topMissAt : -1f);
			Plugin.Log.LogInfo("City: " + TestLog.Name(humanoid, "F1") + " finds no spot up top for " + role.Kind + " " + role.Index + " of the city at " + Coords.Of(village.Farm) + " - nothing on the walkway within " + CityWallTops.LookReach.ToString("F1") + "m of " + Coords.Of(probe, "F1") + ", " + CityWallTops.MissName(miss) + " - " + NavmeshPoints.DescribeTiles(probe, CityWallTops.LookReach, since, ai.m_pathAgentType, "its first look") + ", the zone there loaded: " + VillageRespawn.DescribeZoneLoaded(probe) + ", " + then);
		}

		/// <summary>
		/// Walks the viking toward a spot that may be on a floor above it, like up on a city's walls or a barracks' bunk
		/// (see Go) - near it seen from above but still ClimbHeight or more below it, or within its reach seen from above but
		/// more than level below or above it (see ClimbsUp), it climbs its path (see ClimbToward) rather than stopping
		/// under or over it, like on the stairs over a chest's spot, while no door stands on its way there, which it walks
		/// through first (see VikingDoors.Steer) - and climbs on until it's on the spot's floor (see ClimbsOnToFloor),
		/// where it walks the rest of the way. Once it climbs, it's done with the city's roads for the spot (see
		/// EndRoute), so a walk taking over where its path leads out past ClimbKeepNear goes on along the path rather than
		/// back to the road below. A climb that gets nowhere is given up like any walk (see CheckStuck), its height
		/// counting toward getting nearer. How a walk that's given up ended is kept in upEnd
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="run">True to run</param>
		/// <param name="level">How far below or above the spot it can stand within its reach and be there, in
		/// meters</param>
		/// <returns>True once it's there, or when it gave up, which sets moveFailed</returns>
		private bool GoUp(float dt, Vector3 spot, float reach, bool run, float level = ArriveBelow)
		{
			climbedLast = ClimbsUp(spot, reach, level);
			if (climbedLast)
			{
				// Wedged against something on its climb, it steps aside first (see TrySidestep)
				if (Sidestepping(spot))
				{
					climbedAt = Time.time;
					return(false);
				}
				mover = MoverFor("climbing path");
				walkedThisUpdate = true;
				climbedAt = Time.time;
				EndRoute(spot);
				if (!ClimbToward(spot, run, out Vector3 corner))
				{
					TestLog.Count("Ways up not found, by job", LogJobName());
					LogNoWayUp(spot);
					ai.StopMoving();
					moveFailed = true;
					upEnd = UpEnd.NoPath;
					return(true);
				}
				NoteRouteFlip(spot, true, reach, level);
				upEnd = UpEnd.ClimbStuck;
				return(CheckStuck(spot, corner, true));
			}
			upEnd = UpEnd.WalkGivenUp;
			// The game's AI keeps a path to the same spot for up to 5 seconds, which after a climb would lead the viking back
			// to where it climbed from, so the walk finds one from here
			if (PathFromBeforeClimb(ai.m_lastFindPathTime, climbedAt, Time.time))
			{
				ai.m_lastFindPathTime = float.NegativeInfinity;
			}
			bool done = Go(dt, spot, reach, run);
			NoteRouteFlip(spot, false, reach, level);
			return(done);
		}

		/// <summary>
		/// Checks whether the path a viking's AI holds was found before the viking last climbed (see GoUp), so a walk
		/// taking over from the climb finds a new one - no sooner than AIPathWait after the last search, so a viking
		/// going in and out of climbing searches no more often than the game's AI does for a spot that moves
		/// </summary>
		/// <param name="foundAt">When the AI last searched for its path, in Time.time seconds</param>
		/// <param name="climbedAt">When the viking last climbed, in Time.time seconds, or -1 before it has</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <returns>True when it was</returns>
		internal static bool PathFromBeforeClimb(float foundAt, float climbedAt, float now)
		{
			return(climbedAt >= 0f && foundAt <= climbedAt && now - foundAt >= AIPathWait);
		}

		/// <summary>
		/// Notes, in test or debug mode, whether the viking climbed its own path toward a spot up top or walked there this
		/// update (see GoUp), counting each switch between the two while the spot stays within ClimbSearchMove of where it
		/// was - and writes the "Route flip:" line once it switches more than RouteFlipMost times within RouteFlipWindow
		/// seconds, starting the count over, so a viking whose climb and walk lead opposite ways shows
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="climbing">True when it climbed, false when it walked</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="level">How far below or above the spot it can stand within its reach and be there, in
		/// meters</param>
		private void NoteRouteFlip(Vector3 spot, bool climbing, float reach, float level)
		{
			if (!TestLog.On && !Player.m_debugMode)
			{
				return;
			}
			if (climbing)
			{
				routeClimbMover = mover;
			}
			else
			{
				routeWalkMover = mover;
			}
			bool same = (Vector3.Distance(spot, routeTarget) < ClimbSearchMove);
			routeTarget = spot;
			if (!same)
			{
				routeClimbing = climbing;
				routeFlips.Clear();
				return;
			}
			if (climbing == routeClimbing)
			{
				return;
			}
			routeClimbing = climbing;
			float now = Time.time;
			routeFlips.Add(now);
			while (routeFlips.Count > 0 && now - routeFlips[0] > RouteFlipWindow)
			{
				routeFlips.RemoveAt(0);
			}
			if (routeFlips.Count <= RouteFlipMost)
			{
				return;
			}
			int flips = routeFlips.Count;
			routeFlips.Clear();
			LogRouteFlip(spot, reach, level, flips);
		}

		/// <summary>
		/// Writes the "Route flip:" line for a viking switching back and forth between climbing its own path toward a spot
		/// up top and walking there (see NoteRouteFlip) - how many times, what moved it each way, the inputs to
		/// ClimbsUp as they stand now (how far above and away the spot is, whether it has been climbing there lately and
		/// stands over a ladder's rungs, and what ClimbsToward, ClimbsFromUnder and ClimbsOnToFloor make of them), the door
		/// its walk heads for (see VikingDoors.DebugLine), its climbing path (see ClimbText) and the next corner of the path
		/// its walk follows - and counts it by the two movers
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="level">How far below or above the spot it can stand within its reach and be there, in
		/// meters</param>
		/// <param name="flips">How many times it switched within RouteFlipWindow seconds</param>
		private void LogRouteFlip(Vector3 spot, float reach, float level, int flips)
		{
			string climbMover = (routeClimbMover ?? "none");
			string walkMover = (routeWalkMover ?? "none");
			TestLog.Count("Route flips between climbing and walking up, by movers", climbMover + " / " + walkMover);
			Vector3 position = transform.position;
			bool lately = (climbFound && Time.time - climbedAt < ClimbKeepTime && Vector3.Distance(climbSearchedFor, spot) < ClimbSearchMove);
			float above = spot.y - position.y;
			float across = Utils.DistanceXZ(position, spot);
			bool onRungs = LadderLinks.OverLadder(position, out _);
			bool toward = ClimbsToward(above, across, lately, onRungs);
			bool under = ClimbsFromUnder(above, across, reach, level, lately);
			bool onToFloor = ClimbsOnToFloor(above, across, reach, level, climbedLast && lately, FirstCornerPast(climbPath, position, ClimbCornerReach) >= 0);
			string door = VikingDoors.DebugLine(humanoid).Trim();
			string walkNext = "no corners left on its walk's path";
			if (straightAt >= 0f && Time.time - straightAt < StraightNoteTime)
			{
				walkNext = "its walk's straight way to " + Coords.Of(straightTo, "F1") + ", " + Utils.DistanceXZ(straightTo, position).ToString("F1") + "m away";
			}
			else if (ai.m_path != null && ai.m_path.Count > 0)
			{
				Vector3 next = ai.m_path[0];
				walkNext = "its walk's path's next corner at " + Coords.Of(next, "F1") + ", " + Utils.DistanceXZ(next, position).ToString("F1") + "m away and " + (next.y - position.y).ToString("F1") + "m above, " + ai.m_path.Count + " corners left";
			}
			Plugin.Log.LogInfo("Route flip: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") switched " + flips + " times in " + RouteFlipWindow.ToString("F0") + "s between climbing and walking to " + Coords.Of(spot, "F1") + " - moved by " + climbMover + " and " + walkMover + "; the spot " + above.ToString("F1") + "m above it and " + across.ToString("F1") + "m away, " + (lately ? "climbing there lately" : "not climbing there lately") + ", " + (onRungs ? "over a ladder's rungs" : "off the ladders") + ", climbing toward it " + (toward ? "yes" : "no") + ", climbing from under it " + (under ? "yes" : "no") + ", climbing on to its floor " + (onToFloor ? "yes" : "no") + "; " + ((door.Length > 0) ? door : "no door on its way") + "; " + ClimbText() + "; " + walkNext);
		}

		/// <summary>
		/// Checks whether the viking climbs its own path toward a spot rather than walking there - when it's near enough
		/// below a spot up top (see ClimbsToward), stands under or over the spot within its walk's reach (see
		/// ClimbsFromUnder), or is climbing with the last of the way up or down to the spot's floor to go (see
		/// ClimbsOnToFloor), and neither crossing a doorway nor with a door on its way there (see VikingDoors.Steer), since
		/// its climbing path stops short at a shut door, which the walk takes it through
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="level">How far below or above the spot it can stand within its reach and be there, in
		/// meters</param>
		/// <returns>True when it climbs</returns>
		private bool ClimbsUp(Vector3 spot, float reach, float level)
		{
			Vector3 position = transform.position;
			bool lately = (climbFound && Time.time - climbedAt < ClimbKeepTime && Vector3.Distance(climbSearchedFor, spot) < ClimbSearchMove);
			float above = spot.y - position.y;
			float across = Utils.DistanceXZ(position, spot);
			bool climbs = (ClimbsToward(above, across, lately, LadderLinks.OverLadder(position, out _)) || ClimbsFromUnder(above, across, reach, level, lately));
			if (!climbs && !ClimbsOnToFloor(above, across, reach, level, climbedLast && lately, FirstCornerPast(climbPath, position, ClimbCornerReach) >= 0))
			{
				return(false);
			}
			return(!VikingDoors.IsCrossing(humanoid) && !VikingDoors.Steer(humanoid, spot, out _, out _));
		}

		/// <summary>
		/// Checks whether a viking below a spot up top climbs toward it rather than walking - more than ClimbHeight below
		/// it and within ClimbNear of it seen from above, or, while it has been climbing toward it with a way found
		/// lately, within ClimbKeepNear, so one whose path to the stairs leads it out past ClimbNear keeps on climbing
		/// rather than turning back to walk under the spot. One climbing toward it lately while on a ladder's rungs keeps on
		/// climbing however near below the spot it is, until it's off the ladder's top - a walk found from part way up
		/// starts at the nearest navmesh, often the floor at the ladder's foot, and would turn it back down
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters</param>
		/// <param name="across">How far it is from the viking seen from above, in meters</param>
		/// <param name="climbingThereLately">Whether the viking has been climbing toward the spot within ClimbKeepTime,
		/// its search having found a way</param>
		/// <param name="onRungs">Whether the viking stands on a linked ladder run's rungs or hops over them (see
		/// LadderLinks.OverLadder)</param>
		/// <returns>True when it climbs</returns>
		internal static bool ClimbsToward(float above, float across, bool climbingThereLately, bool onRungs)
		{
			if (above <= ClimbHeight && !(onRungs && climbingThereLately))
			{
				return(false);
			}
			return(across <= ClimbNear || (climbingThereLately && across <= ClimbKeepNear));
		}

		/// <summary>
		/// Checks whether a viking under or over a spot climbs its path toward it rather than walking - more than level
		/// below or above it and near enough to it seen from above for its walk to count as there (see Go), like on a
		/// tower's landing under its top, in the room under a chest upstairs or on the stairs over a chest's spot
		/// downstairs, or, while it has been climbing toward it with a way found lately, within ClimbKeepNear, so one
		/// whose path to the ladder or stairs leads it out from under or over the spot keeps on along it rather than
		/// turning back to stand there
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters - below it when less than 0</param>
		/// <param name="across">How far it is from the viking seen from above, in meters</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="level">How far below or above the spot the viking can stand within its reach and be there, in
		/// meters</param>
		/// <param name="climbingThereLately">Whether the viking has been climbing toward the spot within ClimbKeepTime,
		/// its search having found a way</param>
		/// <returns>True when it climbs</returns>
		internal static bool ClimbsFromUnder(float above, float across, float reach, float level, bool climbingThereLately)
		{
			if (Mathf.Abs(above) <= level)
			{
				return(false);
			}
			return(across <= Mathf.Max(reach, ArriveReach) || (climbingThereLately && across <= ClimbKeepNear));
		}

		/// <summary>
		/// Checks whether a viking climbing toward a spot climbs on the last of the way to the spot's floor, though it's
		/// within level of the spot's height - while it's still more than ClimbFloorLevel off that height, out of its walk's
		/// reach of the spot but within ClimbKeepNear, with a corner of its path to go. A walk starting part way up a stair
		/// can lead back down it to where the viking climbs again, so the climb ends on the floor - and a viking walking
		/// already walks on, so the two don't trade places at that height either
		/// </summary>
		/// <param name="above">How far the spot is above the viking, in meters - below it when less than 0</param>
		/// <param name="across">How far it is from the viking seen from above, in meters</param>
		/// <param name="reach">How near the spot its walk has to get, in meters</param>
		/// <param name="level">How far below or above the spot the viking can stand within its reach and be there, in
		/// meters</param>
		/// <param name="climbing">Whether the viking's last step was a climb toward the spot, its search having found a
		/// way</param>
		/// <param name="cornerLeft">Whether its climbing path has a corner it isn't within reach of yet</param>
		/// <returns>True when it climbs on</returns>
		internal static bool ClimbsOnToFloor(float above, float across, float reach, float level, bool climbing, bool cornerLeft)
		{
			float off = Mathf.Abs(above);
			if (!climbing || !cornerLeft || off > level || off <= ClimbFloorLevel)
			{
				return(false);
			}
			return(across > Mathf.Max(reach, ArriveReach) && across <= ClimbKeepNear);
		}

		/// <summary>
		/// Writes a "Ladder stuck:" line to the log, once for each hold-up, when a viking climbing or walking to a spot has
		/// been held up for HopAfter seconds near a linked ladder run (see LadderLinks.NearLink), on its way up the run or
		/// down it - the run's ends, how far along it the viking stands, to its side and above its line, whether it stands
		/// on its rungs, where its path's next corner lies against the run, what's touching it, the piece over its head,
		/// the piece over the floor past the run's head, and how each door that touches it stands against the run (see
		/// LadderDoorsNote) - so what stops it on the ladders, or at their head on the way down, can be found
		/// </summary>
		/// <param name="target">The spot it's going to</param>
		/// <param name="climbing">True for a viking climbing toward a spot above it along its own path (see GoUp)</param>
		private void LogLadderStuck(Vector3 target, bool climbing)
		{
			if (!(TestLog.On || Player.m_debugMode) || Vector3.Distance(target, stuckTarget) > 0.5f || Time.time - stuckSince < HopAfter || stuckFrom == ladderStuckLoggedFrom)
			{
				return;
			}
			Vector3 position = transform.position;
			if (!LadderLinks.NearLink(position, LadderStuckReach, LadderStuckRise, out LadderRuns.Ladder link))
			{
				return;
			}
			ladderStuckLoggedFrom = stuckFrom;
			TestLog.Count("Troubles", (climbing ? "climb held up at a ladder" : "walk held up at a ladder"));
			float along = LadderRuns.Along(link, position, out float side);
			string rungs = (LadderLinks.OnLadder(position, out _) ? "on its rungs" : "off its rungs");
			List<Vector3> path = (climbing ? climbPath : ai.m_path);
			string next = "no corners left on its path";
			if (path != null && path.Count > 0)
			{
				float nextAlong = LadderRuns.Along(link, path[0], out float nextSide);
				next = "its path's next corner at " + Coords.Of(path[0], "F1") + ", " + nextAlong.ToString("F1") + "m along the run and " + nextSide.ToString("F1") + "m to its side";
			}
			Plugin.Log.LogInfo("Ladder stuck: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") held up for " + (Time.time - stuckSince).ToString("F0") + "s " + (climbing ? "climbing" : "walking") + " to " + Coords.Of(target, "F1") + " at the ladder run from " + Coords.Of(link.Foot, "F1") + " to " + Coords.Of(link.Head, "F1") + " - " + along.ToString("F1") + "m along its " + LadderRuns.Length(link).ToString("F1") + "m, " + side.ToString("F1") + "m to its side and " + LadderRuns.HeightOffSlope(link, position).ToString("F1") + "m above its line, " + rungs + ", " + next + ", touching " + TouchingNote() + ", " + OverheadNote(position, OverheadFrom, "its feet") + ", over the floor past the run's head " + OverheadNote(link.Head, HeadroomFrom, "that floor") + LadderDoorsNote(link));
		}

		/// <summary>
		/// Describes for the "Ladder stuck:" line each door and gate that touches the viking, a double door's wings each on
		/// its own, and how it stands against the ladder run (see VikingDoors.LadderNote), counting each by how it stands
		/// </summary>
		/// <param name="link">The run's link, its foot at the floor below and its head at the floor above</param>
		/// <returns>The words, like "; the wood_gate at (...) standing open, its leaf touching the viking, ...", or nothing
		/// when no door touches it</returns>
		private string LadderDoorsNote(LadderRuns.Ladder link)
		{
			int count = FindTouching(out Vector3 _);
			Dictionary<Door, Collider> touching = new Dictionary<Door, Collider>();
			for (int i = 0; i < count; i++)
			{
				Door door = touchHits[i].GetComponentInParent<Door>();
				if (door == null)
				{
					continue;
				}
				// Its leaf is what swings into the way, so it's the part told of when its frame touches the viking too
				if (!touching.ContainsKey(door) || touchHits[i].attachedRigidbody != null)
				{
					touching[door] = touchHits[i];
				}
			}
			string note = "";
			foreach (KeyValuePair<Door, Collider> each in touching)
			{
				note += "; the " + ColliderName(each.Value) + " at " + Coords.Of(each.Key.transform.position, "F1") + " " + VikingDoors.LadderNote(each.Key, each.Value, link, transform.position, out string total);
				TestLog.Count("Doors touching vikings held up at ladders", ColliderName(each.Value) + " " + total);
			}
			return(note);
		}

		/// <summary>
		/// Names the nearest piece over a point, from a height above it up to OverheadReach past that, for the log - like
		/// over a viking's head, or over the floor past a ladder run's head
		/// </summary>
		/// <param name="feet">The point, like where a viking stands</param>
		/// <param name="from">How far above it the look starts, in meters</param>
		/// <param name="whose">What the point is, for the words, like "its feet"</param>
		/// <returns>The words, like "the wood_pole at (...) 1.9m over its feet", or that there's nothing</returns>
		private string OverheadNote(Vector3 feet, float from, string whose)
		{
			EnsureOverheadMask();
			Vector3 start = feet + Vector3.up * from;
			if (!Physics.Raycast(start, Vector3.up, out RaycastHit hit, OverheadReach, overheadMask, QueryTriggerInteraction.Ignore))
			{
				return("nothing over " + whose + " within " + (from + OverheadReach).ToString("F1") + "m");
			}
			return("the " + ColliderName(hit.collider) + " at " + Coords.Of(hit.point, "F1") + " " + (hit.point.y - feet.y).ToString("F1") + "m over " + whose);
		}

		/// <summary>
		/// Works out the layers of overheadMask on first use
		/// </summary>
		private static void EnsureOverheadMask()
		{
			if (overheadMask == 0)
			{
				overheadMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			}
		}

		/// <summary>
		/// Walks the viking along its path toward a spot above it that it stands near seen from above, which Go would
		/// take as reached already - to the first of the path's corners it isn't at yet, such as the foot of the stairs,
		/// dropping those before it so it never turns back to one it has passed, a ladder's foot among them once it stands
		/// between the foot and the lowest step (see LadderLinks.PastFoot). The path is searched for the spot
		/// itself, and searched again every ClimbPathKeep seconds while the viking follows it (see FollowsClimbPath), every
		/// ClimbSearchInterval seconds otherwise, or once the spot moves ClimbSearchMove, but kept while the viking is on a
		/// ladder's rungs or hopping over them (see ClimbPathKept and LadderLinks.OverLadder) - and searched there from
		/// the run's end toward the spot (see LadderLinks.FindFromRunEnd), since a search from where it stands starts at the
		/// nearest navmesh, the floor at the ladder's foot or one beside the ladder across its rail, and would turn it back
		/// down or into the rail
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="run">True to run</param>
		/// <param name="corner">Set to the corner it walks toward</param>
		/// <returns>False when it finds no way up</returns>
		private bool ClimbToward(Vector3 spot, bool run, out Vector3 corner)
		{
			corner = spot;
			Vector3 position = transform.position;
			climbOnLadder = LadderLinks.OverLadder(position, out LadderRuns.Ladder link);
			bool kept = ClimbPathKept(climbSearchedAt, climbSearchedFor, Time.time, spot, climbOnLadder, climbFound, FollowsClimbPath(spot));
			climbFollowedAt = Time.time;
			if (!kept)
			{
				climbSearchedAt = Time.time;
				climbSearchedFor = spot;
				climbPath.Clear();
				climbFromEnd = Vector3.positiveInfinity;
				if (climbOnLadder)
				{
					climbFound = LadderLinks.FindFromRunEnd(link, spot, climbPath, ai.m_pathAgentType, out climbFromEnd);
					TestLog.Count("Climbing paths searched from a run's end, by where the viking was", (LadderLinks.OnLadder(position, out _) ? "on its rungs" : "hopping over its rungs"));
				}
				else
				{
					climbFound = (Pathfinding.instance != null && Pathfinding.instance.GetPath(position, spot, climbPath, ai.m_pathAgentType));
				}
				Vector3 from = (climbOnLadder ? climbFromEnd : position);
				climbStretchFrom = from;
				climbWhole = (climbFound && (TestLog.On || Player.m_debugMode) && Pathfinding.instance.HavePath(from, spot, ai.m_pathAgentType));
			}
			int passed = (climbFound ? FirstCornerPast(climbPath, position, ClimbCornerReach) : -1);
			if (passed > 0)
			{
				climbStretchFrom = climbPath[passed - 1];
			}
			if (!climbFound || !DropPassedCorners(climbPath, transform.position, ClimbCornerReach))
			{
				return(false);
			}
			// Pressed against a ladder's lowest step, it stands off the rungs, where its path is searched again every
			// ClimbPathKeep seconds or sooner, and farther than ClimbCornerReach from the ladder's foot, which that path
			// leads through
			if (LadderLinks.PastFoot(transform.position, climbPath))
			{
				climbStretchFrom = climbPath[0];
				climbPath.RemoveAt(0);
			}
			corner = climbPath[0];
			ai.MoveTowards(corner - transform.position, run);
			return(true);
		}

		/// <summary>
		/// Checks whether the viking is following its climbing path, so it keeps it for ClimbPathKeep seconds (see
		/// ClimbPathKept) - a path that leads all the way to the spot, which it last went along within ClimbKeepTime, rather
		/// than coming back to it from a fight, a door or stepping aside, and is still by (see OffClimbPath). Held up on the
		/// way for HopAfter seconds, as by a piece built across it, it doesn't follow a path searched before that, so it
		/// searches once more from there
		/// </summary>
		/// <param name="spot">The spot it climbs toward</param>
		/// <returns>True when it is</returns>
		private bool FollowsClimbPath(Vector3 spot)
		{
			float now = Time.time;
			if (!climbFound || climbPath.Count == 0 || now - climbFollowedAt >= ClimbKeepTime)
			{
				return(false);
			}
			Vector3 end = climbPath[climbPath.Count - 1];
			if (Utils.DistanceXZ(end, spot) > ArriveReach || Mathf.Abs(end.y - spot.y) > ArriveBelow)
			{
				return(false);
			}
			float heldUpAt = stuckSince + HopAfter;
			if (Vector3.Distance(stuckTarget, spot) <= 0.5f && now >= heldUpAt && climbSearchedAt < heldUpAt)
			{
				return(false);
			}
			return(!OffClimbPath(transform.position, climbStretchFrom, climbPath[0]));
		}

		/// <summary>
		/// Checks whether a viking is off the stretch of its climbing path it's on, more than ClimbPathNear from it, as once
		/// it has fallen from a stair or been pushed away
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="from">Where the stretch starts</param>
		/// <param name="to">The corner it ends at</param>
		/// <returns>True when it's off it</returns>
		internal static bool OffClimbPath(Vector3 position, Vector3 from, Vector3 to)
		{
			Vector3 stretch = to - from;
			float length = stretch.sqrMagnitude;
			float along = ((length > 0.0001f) ? Mathf.Clamp01(Vector3.Dot(position - from, stretch) / length) : 0f);
			return(Vector3.Distance(position, from + stretch * along) > ClimbPathNear);
		}

		/// <summary>
		/// Checks whether a climbing path searched for a spot can still be gone by - searched under ClimbSearchInterval
		/// seconds ago, for a spot within ClimbSearchMove of this one
		/// </summary>
		/// <param name="searchedAt">When it was searched for, in Time.time seconds</param>
		/// <param name="searchedFor">The spot it was searched for</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <param name="spot">The spot the viking climbs toward now</param>
		/// <returns>True when it can</returns>
		internal static bool ClimbPathFresh(float searchedAt, Vector3 searchedFor, float now, Vector3 spot)
		{
			return(now - searchedAt < ClimbSearchInterval && Vector3.Distance(searchedFor, spot) < ClimbSearchMove);
		}

		/// <summary>
		/// Checks whether a viking keeps the climbing path it has rather than searching again - while it's fresh (see
		/// ClimbPathFresh), or, for a path that found a way to a spot within ClimbSearchMove of this one, for ClimbPathKeep
		/// seconds while the viking follows it, and however old it is while the viking is on a ladder's rungs, since a search
		/// from part way up starts at the nearest navmesh, often the floor at the ladder's foot, and would turn it back down
		/// (see LadderClimbPathPatch)
		/// </summary>
		/// <param name="searchedAt">When it was searched for, in Time.time seconds</param>
		/// <param name="searchedFor">The spot it was searched for</param>
		/// <param name="now">The time now, in Time.time seconds</param>
		/// <param name="spot">The spot the viking climbs toward now</param>
		/// <param name="onLadder">Whether the viking stands on a ladder's rungs</param>
		/// <param name="found">Whether the path's search found a way</param>
		/// <param name="follows">Whether the viking is following the path (see FollowsClimbPath)</param>
		/// <returns>True when it keeps it</returns>
		internal static bool ClimbPathKept(float searchedAt, Vector3 searchedFor, float now, Vector3 spot, bool onLadder, bool found, bool follows)
		{
			if (ClimbPathFresh(searchedAt, searchedFor, now, spot))
			{
				return(true);
			}
			bool keeps = (onLadder || (follows && now - searchedAt < ClimbPathKeep));
			return(keeps && found && Vector3.Distance(searchedFor, spot) < ClimbSearchMove);
		}

		/// <summary>
		/// Drops the corners of a climbing path before the first one a viking isn't within reach of yet (see
		/// FirstCornerPast), so the path's first corner is the one it walks toward - the corner it searched the path
		/// from among them, which a viking that walked on from it would otherwise turn back to
		/// </summary>
		/// <param name="corners">The path's corners, the passed ones taken out</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="reach">How near a corner it has to be to take it as passed, in meters</param>
		/// <returns>False when it's within reach of them all, which leaves them as they were</returns>
		internal static bool DropPassedCorners(List<Vector3> corners, Vector3 from, float reach)
		{
			int corner = FirstCornerPast(corners, from, reach);
			if (corner < 0)
			{
				return(false);
			}
			corners.RemoveRange(0, corner);
			return(true);
		}

		/// <summary>
		/// Checks whether the viking climbed toward a spot up top lately (see GoUp), within StraightNoteTime, for the log
		/// </summary>
		/// <returns>True when it did</returns>
		private bool ClimbingLately()
		{
			return(climbedAt >= 0f && Time.time - climbedAt < StraightNoteTime);
		}

		/// <summary>
		/// Describes the viking's climbing path for the log (see GoUp) - the spot, whether its last search found a whole
		/// way, only part of one or none, how many corners are left, the one it walks toward, how long ago it was searched
		/// and from where, and whether the viking stands on or hops over a ladder's rungs, which keeps the path
		/// </summary>
		/// <returns>The words, like "climbing its own path to (...), a whole way, 6 corners left, next 1.2m away and 0.8m
		/// above at (...), searched 0.4s ago from where it stood, off the ladders"</returns>
		private string ClimbText()
		{
			string found = (climbFound ? (climbWhole ? "a whole way" : "only part of a way") : "no way found");
			string next = "no corner left";
			if (climbFound && climbPath.Count > 0)
			{
				Vector3 corner = climbPath[0];
				next = "next " + Utils.DistanceXZ(corner, transform.position).ToString("F1") + "m away and " + (corner.y - transform.position.y).ToString("F1") + "m above at " + Coords.Of(corner, "F1");
			}
			string from = (float.IsPositiveInfinity(climbFromEnd.x) ? "from where it stood" : "from the end of the run it was on at " + Coords.Of(climbFromEnd, "F1"));
			string ladder = (climbOnLadder ? ((LadderLinks.OnLadder(transform.position, out _) ? "on" : "hopping over") + " a ladder's rungs, keeping the path until it's off") : "off the ladders");
			return("climbing its own path to " + Coords.Of(climbSearchedFor, "F1") + ", " + found + ", " + climbPath.Count + " corners left, " + next + ", searched " + (Time.time - climbSearchedAt).ToString("F1") + "s ago " + from + ", " + ladder);
		}

		/// <summary>
		/// Describes for the log how a viking climbing toward a spot up top moves (see GoUp) - whether it's trying to
		/// move, how far its way off turns from its climbing path's next corner, how fast it goes and whether the game
		/// lets it move at all (see VikingPoses.MoveHold), and what stands between it and that corner at its knees and its
		/// body (see FirstAlong)
		/// </summary>
		/// <returns>The words, like "trying to move, 12 degrees off its next corner, at 0.00m/s, free to move; toward the
		/// corner at its knees nothing within 5.6m, at its body the stone_pillar at (...), 0.4m off"</returns>
		private string ClimbMoveNote()
		{
			Vector3 position = transform.position;
			Vector3 move = humanoid.GetMoveDir();
			move.y = 0f;
			Vector3 velocity = humanoid.m_body.linearVelocity;
			velocity.y = 0f;
			string speed = "at " + velocity.magnitude.ToString("F2") + "m/s, " + VikingPoses.MoveHold(humanoid);
			if (!climbFound || climbPath.Count == 0)
			{
				return(((move.sqrMagnitude > 0.01f) ? "trying to move" : "not trying to move") + ", " + speed + "; no corner left on its climbing path");
			}
			Vector3 corner = climbPath[0];
			Vector3 way = corner - position;
			way.y = 0f;
			float reach = way.magnitude;
			if (reach < 0.01f)
			{
				return(((move.sqrMagnitude > 0.01f) ? "trying to move" : "not trying to move") + ", " + speed + "; standing on its climbing path's next corner");
			}
			way /= reach;
			string trying = ((move.sqrMagnitude > 0.01f) ? "trying to move, " + Vector3.Angle(move, way).ToString("F0") + " degrees off its next corner" : "not trying to move");
			return(trying + ", " + speed + "; toward the corner at its knees " + FirstAlong(KneeProbeHeight, way, reach) + ", at its body " + FirstAlong(BodyProbeHeight, way, reach) + PathCorners.WayNote(ai, position, corner));
		}

		/// <summary>
		/// Finds the first of a path's corners that a viking isn't within reach of yet, seen from above
		/// </summary>
		/// <param name="corners">The path's corners</param>
		/// <param name="from">Where the viking stands</param>
		/// <param name="reach">How near a corner it has to be to take it as passed, in meters</param>
		/// <returns>The corner's index, or -1 when it's within reach of them all</returns>
		internal static int FirstCornerPast(List<Vector3> corners, Vector3 from, float reach)
		{
			for (int i = 0; i < corners.Count; i++)
			{
				if (new Vector2(corners[i].x - from.x, corners[i].z - from.z).magnitude >= reach)
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Writes to the log, in test or debug mode, why a Watch viking found no way up to its spot (see ClimbToward), at
		/// most every NoWayUpLogInterval seconds for each viking - what its climbing path's search gave and how long ago it
		/// was made, that path's corners, whether a whole path leads there with the areas
		/// it leaves out left out and with the roofs walked too, how far the spot's own patch of navmesh reaches toward
		/// it and how near a navmesh tile's edge that ends, where a path walking every area first enters an area the
		/// viking's paths leave out when only such a path leads there (see DescribeCut), the tiles of the viking and
		/// the spot, its route to the spot through the doors worked out again (see VikingDoors.DescribeRouteFor), and for a
		/// spot inside a house, how it stands toward the house's doors (see VikingDoors.DescribeHouseDoors) - counting each
		/// why (see CityWallTops.WhyNoWayUp) every time, and what the route came to each time the line is written
		/// </summary>
		/// <param name="spot">The spot up top</param>
		private void LogNoWayUp(Vector3 spot)
		{
			if ((!TestLog.On && !Player.m_debugMode) || Pathfinding.instance == null)
			{
				return;
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(ai.m_pathAgentType);
			if (settings == null)
			{
				return;
			}
			Vector3 from = transform.position;
			float age = Time.time - climbSearchedAt;
			bool found = climbFound;
			int agent = settings.m_build.agentTypeID;
			NavMeshPathStatus masked = PathStatus(from, spot, new NavMeshQueryFilter { agentTypeID = agent, areaMask = settings.m_areaMask }, out _);
			NavMeshPathStatus roofs = PathStatus(from, spot, new NavMeshQueryFilter { agentTypeID = agent, areaMask = settings.m_areaMask | (1 << NavmeshRoofs.RoofArea) }, out _);
			NavMeshPathStatus patch = PathStatus(spot, from, new NavMeshQueryFilter { agentTypeID = agent, areaMask = NavMesh.AllAreas }, out Vector3 reach);
			float tile = Pathfinding.instance.m_tileSize;
			float edge = CityWallTops.TileEdgeDistance(reach, tile);
			string why = CityWallTops.WhyNoWayUp(found, masked == NavMeshPathStatus.PathComplete, roofs == NavMeshPathStatus.PathComplete, patch == NavMeshPathStatus.PathComplete, edge);
			TestLog.Count("Way up not found, by why", why);
			if (Time.time < nextNoWayUpLog)
			{
				return;
			}
			nextNoWayUpLog = Time.time + NoWayUpLogInterval;
			string search = ((age <= 0f) ? "searched just then" : "searched " + age.ToString("F1") + "s ago");
			string corners = "no corners";
			if (climbPath.Count > 0)
			{
				Vector3 last = climbPath[climbPath.Count - 1];
				corners = climbPath.Count + " corners from " + Coords.Of(climbPath[0], "F1") + " to " + Coords.Of(last, "F1") + ", ending " + Utils.DistanceXZ(last, spot).ToString("F1") + "m off the spot and " + (spot.y - last.y).ToString("F1") + "m below it";
			}
			string cut = "";
			if (patch == NavMeshPathStatus.PathComplete && masked != NavMeshPathStatus.PathComplete)
			{
				cut = "; " + DescribeCut(from, spot, agent, settings.m_areaMask);
			}
			string route = VikingDoors.DescribeRouteFor(humanoid, spot, out string outcome);
			TestLog.Count("Way up lines, by the route worked out again", outcome);
			string houseDoors = "";
			if (village != null && village.HouseAround(spot, 0f, out VillagePaths.House house))
			{
				houseDoors = "; " + VikingDoors.DescribeHouseDoors(spot, house, out int _, out bool _);
			}
			Plugin.Log.LogInfo("Way up: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") finds no way up to " + Coords.Of(spot, "F1") + ", " + Utils.DistanceXZ(from, spot).ToString("F1") + "m off and " + (spot.y - from.y).ToString("F1") + "m above it - " + why + "; its climbing path's search " + (found ? "found a way" : "found none") + ", " + search + ", " + corners + "; a path there with the areas it leaves out " + StatusName(masked) + ", walking the roofs too " + StatusName(roofs) + "; the spot's own navmesh reaches " + Coords.Of(reach, "F1") + " toward it (" + StatusName(patch) + "), " + edge.ToString("F1") + "m from a tile edge" + cut + "; the viking in tile " + CityWallTops.TileOf(from, tile) + " and the spot in tile " + CityWallTops.TileOf(spot, tile) + "; " + route + houseDoors);
		}

		/// <summary>
		/// How far apart the points along a path walking every area are looked at for an area a viking's paths leave out,
		/// and how far from each the navmesh under it is looked for, in meters (see DescribeCut)
		/// </summary>
		private const float CutStep = 0.25f;
		private const float CutSnap = 0.3f;

		/// <summary>
		/// How far from where a path is cut by the fire area the fire that put it there is looked for, in meters
		/// </summary>
		private const float CutFireReach = 3f;

		/// <summary>
		/// Describes, for the "Way up:" line, where the path from a viking to its spot walking every area first enters an
		/// area the viking's paths leave out - the area, where, and for the fire area the fire nearest there - counting
		/// each area named
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="spot">The spot up top</param>
		/// <param name="agent">The agent's type ID</param>
		/// <param name="walked">The areas the viking's paths walk, as a navmesh area mask</param>
		/// <returns>The description</returns>
		private static string DescribeCut(Vector3 from, Vector3 spot, int agent, int walked)
		{
			NavMeshQueryFilter all = new NavMeshQueryFilter { agentTypeID = agent, areaMask = NavMesh.AllAreas };
			NavMeshPath path = new NavMeshPath();
			if (!NavMesh.SamplePosition(from, out NavMeshHit start, NoWayUpSnap, all) || !NavMesh.SamplePosition(spot, out NavMeshHit goal, NoWayUpSnap, all) || !NavMesh.CalculatePath(start.position, goal.position, all, path) || path.corners.Length == 0)
			{
				return("no path walking every area to find what cuts it");
			}
			Vector3[] corners = path.corners;
			for (int i = 0; i < corners.Length; i++)
			{
				Vector3 a = corners[i];
				Vector3 b = ((i + 1 < corners.Length) ? corners[i + 1] : a);
				int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / CutStep));
				for (int step = 0; step <= steps; step++)
				{
					Vector3 point = Vector3.Lerp(a, b, (float)step / steps);
					if (!NavMesh.SamplePosition(point, out NavMeshHit hit, CutSnap, all))
					{
						continue;
					}
					int area = CityWallTops.LeftOutArea(hit.mask, walked);
					if (area < 0)
					{
						continue;
					}
					string name = CityWallTops.AreaName(area);
					TestLog.Count("Way up cut, by area", name);
					string fire = ((area == NavmeshRoofs.FireArea) ? ", " + NearestFire(hit.position) : "");
					return("the path walking every area first enters the " + name + " area it leaves out at " + Coords.Of(hit.position, "F1") + ", " + (hit.position.y - from.y).ToString("F1") + "m above the viking" + fire);
				}
			}
			return("the path walking every area enters no area it leaves out");
		}

		/// <summary>
		/// Names the fire nearest a point for the "Way up:" line, within CutFireReach of it across the ground
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The fire's prefab, where it stands and how far above the point, or that there's none near</returns>
		private static string NearestFire(Vector3 point)
		{
			Fireplace nearest = null;
			float best = CutFireReach;
			foreach (Fireplace fire in Object.FindObjectsByType<Fireplace>(FindObjectsSortMode.None))
			{
				float distance = Utils.DistanceXZ(fire.transform.position, point);
				if (distance <= best)
				{
					best = distance;
					nearest = fire;
				}
			}
			if (nearest == null)
			{
				return("no fire within " + CutFireReach.ToString("F0") + "m");
			}
			Vector3 at = nearest.transform.position;
			return("put there by the " + Utils.GetPrefabName(nearest.gameObject) + " at " + Coords.Of(at, "F1") + ", " + best.ToString("F1") + "m off and " + (at.y - point.y).ToString("F1") + "m above it");
		}

		/// <summary>
		/// Works out a navmesh path between two points for the "Way up:" line, each moved onto the navmesh within
		/// NoWayUpSnap first
		/// </summary>
		/// <param name="from">Where the path starts</param>
		/// <param name="to">Where it goes</param>
		/// <param name="filter">The agent and the areas walked</param>
		/// <param name="end">Set to where the path ends - short of the point when it's partial - or the start when
		/// there's none</param>
		/// <returns>Whether the path is whole, partial or not found</returns>
		private static NavMeshPathStatus PathStatus(Vector3 from, Vector3 to, NavMeshQueryFilter filter, out Vector3 end)
		{
			end = from;
			if (!NavMesh.SamplePosition(from, out NavMeshHit start, NoWayUpSnap, filter) || !NavMesh.SamplePosition(to, out NavMeshHit goal, NoWayUpSnap, filter))
			{
				return(NavMeshPathStatus.PathInvalid);
			}
			end = start.position;
			NavMeshPath path = new NavMeshPath();
			if (!NavMesh.CalculatePath(start.position, goal.position, filter, path) || path.corners.Length == 0)
			{
				return(NavMeshPathStatus.PathInvalid);
			}
			end = path.corners[path.corners.Length - 1];
			return(path.status);
		}

		/// <summary>
		/// Names a navmesh path's status for the "Way up:" line
		/// </summary>
		/// <param name="status">The status</param>
		/// <returns>"whole", "partial" or "none"</returns>
		private static string StatusName(NavMeshPathStatus status)
		{
			if (status == NavMeshPathStatus.PathComplete)
			{
				return("whole");
			}
			return((status == NavMeshPathStatus.PathPartial) ? "partial" : "none");
		}

		/// <summary>
		/// Keeping watch at a post or on a round
		/// </summary>
		private class WatchPostJob : Job
		{
			private readonly CityWatch.Role role;
			private readonly List<Vector3> ground;
			private readonly float stint;
			private List<Vector3> spots;
			private float facing;
			private int next;
			private float pauseUntil = -1f;
			private float nextLook;

			/// <summary>
			/// When a gate guard next looks for a Farmer working late to go out with (see LateFarmerOut), in Time.time
			/// seconds
			/// </summary>
			private float nextLateFarmerLook;

			/// <summary>
			/// When the viking last marked the navmesh tile under it as in use while standing (see NavmeshKeep), or below
			/// 0 when it hasn't yet
			/// </summary>
			private float navmeshKeptAt = -1f;

			/// <summary>
			/// The seat near the spot a sign marks that it sits on or is on its way to, or null when it stands, and until
			/// when it sits there, in Time.time seconds
			/// </summary>
			private IdleSeat seat;
			private float sitUntil;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="role">Its role on watch</param>
			/// <param name="spots">Where it stands, or the corners of its round</param>
			/// <param name="ground">Where it stands or walks on the ground, the same as spots for a role kept on the
			/// ground</param>
			/// <param name="stint">How long it keeps at the job before looking at its jobs again, in seconds (see
			/// StintFor)</param>
			/// <param name="facing">Which way it looks out from a spot a sign marks, in degrees about the vertical - the
			/// way the sign faces - or NaN to look out away from the city's middle</param>
			public WatchPostJob(VillageLife owner, CityWatch.Role role, List<Vector3> spots, List<Vector3> ground, float stint, float facing) : base(owner)
			{
				this.role = role;
				this.spots = spots;
				this.ground = ground;
				this.stint = stint;
				this.facing = facing;
			}

			/// <summary>
			/// Finds the seat it takes near a spot a sign marks (see FindIdleSeat), or the point its round goes on from (see
			/// RoundStart)
			/// </summary>
			public override void Begin()
			{
				seat = (float.IsNaN(facing) ? null : life.FindIdleSeat(spots[0]));
				next = ((spots.Count > 1) ? life.RoundStart(role, spots) : 0);
				life.watchRoundNext = ((spots.Count > 1) ? next : -1);
			}

			/// <summary>
			/// Gets up and lets go of its seat
			/// </summary>
			public override void End()
			{
				LeaveSeat();
			}

			/// <summary>
			/// Checks whether it sits on a seat near its spot
			/// </summary>
			/// <returns>True while it does</returns>
			public override bool Sitting()
			{
				return(seat != null && seat.Seated);
			}

			/// <summary>
			/// Lets go of its seat when it has one, getting up first when it sits on it
			/// </summary>
			private void LeaveSeat()
			{
				if (seat != null)
				{
					seat.Leave();
					seat = null;
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its role, where it's headed, whether a role that keeps watch up top is kept on the ground, and
			/// whether it sits</returns>
			public override string Describe()
			{
				return("Watch, " + role.Kind + " " + role.Index + ((spots.Count > 1) ? ", round point " + next : "") + ((spots == ground && CityWatch.UpTop(role)) ? ", on the ground" : "") + (Sitting() ? ", sitting" : ""));
			}

			/// <summary>
			/// Checks whether the viking is on its way to a spot up top - its role keeping watch up on the walls, and not
			/// kept on the ground
			/// </summary>
			/// <param name="watchRole">Set to its role on watch</param>
			/// <param name="spot">Set to the spot it walks to next</param>
			/// <returns>True when it is</returns>
			internal bool GoingUp(out CityWatch.Role watchRole, out Vector3 spot)
			{
				watchRole = role;
				spot = spots[next];
				return(spots != ground && CityWatch.UpTop(role));
			}

			/// <summary>
			/// Checks, at most every LateFarmerLookInterval seconds, whether a gate guard on watch at night has a Farmer
			/// working late outside the walls to go out with (see LateFarmerFor), so it leaves its post before its stint
			/// is up
			/// </summary>
			/// <returns>True when it has</returns>
			private bool LateFarmerOut()
			{
				if (role.Kind != CityWatch.Kind.Gate || !IsNight() || Time.time < nextLateFarmerLook)
				{
					return(false);
				}
				nextLateFarmerLook = Time.time + LateFarmerLookInterval;
				long start = PerfLog.Start();
				CityPlan plan = CityBuilder.PlanOf(life.village.Zdo);
				bool found = (plan != null && life.LateFarmerFor(plan, role) != null);
				PerfLog.End(PerfLog.LifeGroup, "watch: look for a Farmer working late", start);
				if (found)
				{
					TestLog.Count("City", "Gate guards leaving their post early for a Farmer working late");
				}
				return(found);
			}

			/// <summary>
			/// Walks to its post and stands there looking out, turning now and then, or walks its round, pausing at each
			/// corner - running when it's on its way to a post it's late for. A gate guard at night leaves its post as soon
			/// as a Farmer working late is outside the walls for it to go out with (see LateFarmerOut). Once its watch is
			/// over it stays where it is until its relief comes, or ReliefTimeout has passed. One that finds no way up to a
			/// spot up top, or gives up its walk there, keeps watch on the ground below instead (see KeepWatchBelow). With a
			/// seat near a spot a sign marks, it sits there until it's due to move on from the spot, standing at the spot
			/// instead when it finds no way to the seat or someone takes it first
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's relieved or done waiting, its stint is up, it has a Farmer working late to go out
			/// with, or it can't get to a spot on the ground</returns>
			public override bool Tick(float dt)
			{
				if (life.CityActivity() != CitySchedule.Activity.Work)
				{
					return(WaitForRelief());
				}
				bool stintUp = (Sitting() ? (Time.time >= sitUntil) : (Time.time - StartedAt >= stint));
				if (stintUp || LateFarmerOut())
				{
					return(true);
				}
				if (pauseUntil >= 0f)
				{
					life.ai.StopMoving();
					LookOut();
					if (Time.time < pauseUntil)
					{
						return(false);
					}
					pauseUntil = -1f;
					next = (next + 1) % spots.Count;
					life.watchRoundNext = ((spots.Count > 1) ? next : -1);
					return(false);
				}
				if (seat != null && !seat.Keep())
				{
					LeaveSeat();
				}
				Vector3 spot = ((seat != null) ? seat.WalkTo : spots[next]);
				bool far = Utils.DistanceXZ(life.transform.position, spot) > WatchReach * 4f;
				if (life.GoUp(dt, spot, ((seat != null) ? seat.Reach : WatchReach), far && spots.Count == 1))
				{
					if (life.moveFailed && seat != null)
					{
						life.moveFailed = false;
						seat.NoteMissed();
						LeaveSeat();
						return(false);
					}
					if (seat != null)
					{
						seat.Sit();
						sitUntil = Mathf.Max(CityMarks.KeepUntil(), life.watchIdleUntil);
						pauseUntil = sitUntil;
						return(false);
					}
					if (life.moveFailed)
					{
						if (spots == ground)
						{
							return(true);
						}
						life.KeepWatchBelow(role, spot, ground[0].y);
						life.moveFailed = false;
						spots = ground;
						facing = float.NaN;
						next %= spots.Count;
						return(false);
					}
					// A lookout stands at its post until its stint is up, and a patrol pauses at each corner of its round
					pauseUntil = Time.time + ((spots.Count == 1) ? WatchStint : PatrolPause);
				}
				return(false);
			}

			/// <summary>
			/// Stands where it is, looking out, until its relief comes, handing over the watch to them, or until it has
			/// waited ReliefTimeout
			/// </summary>
			/// <returns>True once it's done waiting</returns>
			private bool WaitForRelief()
			{
				if (life.watchEndedAt < 0f)
				{
					life.watchEndedAt = Time.time;
				}
				Character relief = life.ReliefWithin(role, ReliefReach);
				if (relief != null)
				{
					string line = VikingSpeech.Address(LineMemory.ChooseFor(life.humanoid, HandOverLines), VikingNames.CallName(relief), "", "", "", "");
					VikingSpeech.Say(life.humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
					Plugin.Log.LogInfo("City: " + life.LogName() + " handed the watch at " + role.Kind + " " + role.Index + " to " + relief.GetHoverName());
					life.watchEndedAt = -1f;
					return(true);
				}
				if (Time.time - life.watchEndedAt >= ReliefTimeout)
				{
					life.LogReliefMissed(role);
					life.watchEndedAt = -1f;
					return(true);
				}
				life.ai.StopMoving();
				LookOut();
				return(false);
			}

			/// <summary>
			/// Looks out now and then - the way the sign marking its spot faces, or else away from the city's middle -
			/// standing there counting as the job's work (see Job.WorkedAt), so a lookout at its post stint after stint
			/// isn't taken for being stuck - and keeps the navmesh under it (see NavmeshKeep). Sitting, it faces the way its
			/// seat was built, and gets up once the seat is broken
			/// </summary>
			private void LookOut()
			{
				Worked();
				if (seat != null && !seat.Keep())
				{
					LeaveSeat();
				}
				if (NavmeshKeepDue(navmeshKeptAt, Time.time))
				{
					navmeshKeptAt = Time.time;
					life.KeepNavmeshUnder();
				}
				if (Sitting() || Time.time < nextLook)
				{
					return;
				}
				nextLook = Time.time + Random.Range(4f, 8f);
				Vector3 outward = life.transform.position - life.village.Middle;
				if (!float.IsNaN(facing))
				{
					outward = new Vector3(Mathf.Sin(facing * Mathf.Deg2Rad), 0f, Mathf.Cos(facing * Mathf.Deg2Rad));
				}
				outward.y = 0f;
				if (outward.sqrMagnitude < 0.01f)
				{
					outward = Vector3.forward;
				}
				life.ai.LookTowards(Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * outward.normalized);
			}
		}
	}
}
