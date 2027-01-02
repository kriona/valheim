using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// How a viking gets about - walking and running to a spot, steering around the others, noticing when it's stuck
	/// or twitching in place and freeing itself when it's trapped, climbing down from where it's stranded
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What moves a viking for its job, by how and the job's kind (see MoverFor)
		/// </summary>
		private static readonly Dictionary<(string How, System.Type Job), string> moverNames = new Dictionary<(string How, System.Type Job), string>();

		/// <summary>
		/// Names what moves the viking for its job, like "path for LootJob" - each worked out once for each way and kind
		/// of job, as it's set on every step and only the log reads it
		/// </summary>
		/// <param name="how">How it moves, like "path"</param>
		/// <returns>The name</returns>
		private string MoverFor(string how)
		{
			System.Type kind = ((job != null) ? job.GetType() : null);
			if (!moverNames.TryGetValue((how, kind), out string name))
			{
				name = how + " for " + ((kind != null) ? kind.Name : "village life");
				moverNames[(how, kind)] = name;
			}
			return(name);
		}

		/// <summary>
		/// Where the viking has stood since when, for the debug hover text to tell how long it's been standing still -
		/// it's still while it keeps within StillReach of there, in meters
		/// </summary>
		private Vector3 stillAt;
		private float stillSince;
		private const float StillReach = 1f;

		/// <summary>
		/// When the viking's stillness was last checked, and how long it can go unchecked before it starts over, in
		/// seconds - longer means its life wasn't running here
		/// </summary>
		private float stillCheckedAt;
		private const float StillGap = 5f;

		/// <summary>
		/// How long the viking has to stand still for the debug hover text to say so, and to be logged as stuck at a job
		/// that shouldn't keep it still that long (see LogIfStuck), in seconds
		/// </summary>
		private const float StillShowTime = 10f;
		private const float StuckLogTime = 180f;

		/// <summary>
		/// The job the viking was last logged as stuck at, so each is only logged once
		/// </summary>
		private Job loggedStuck;

		/// <summary>
		/// When the viking was last resting, sitting, lying, in bed, on something or gathering at a fire, which keep it
		/// still without it being stuck (see LogIfStuck)
		/// </summary>
		private float stillRestedAt;

		/// <summary>
		/// When the viking last did a piece of any job's work where it stands (see Job.WorkedAt), so the job after one it
		/// stood still for on purpose counts its stillness only from when that ended (see LogIfStuck)
		/// </summary>
		private float stillWorkedAt = -1f;

		/// <summary>
		/// Whether the viking tried to walk somewhere this AI update (see Go), and for how many seconds it has tried
		/// without getting anywhere (see GotAnywhere) or doing a piece of its job's work (see CountWalkingStill), for
		/// FreeIfTrapped
		/// </summary>
		private bool walkedThisUpdate;
		private float walkingStill;

		/// <summary>
		/// Where the viking stood when its tries at walking started counting for FreeIfTrapped, and when it next looks
		/// for a way to the village's open ground from where it moves to, at most every WayOutCheckInterval seconds
		/// (see GotAnywhere)
		/// </summary>
		private Vector3 walkingStillFrom;
		private float nextWayOutCheck;
		private const float WayOutCheckInterval = 3f;

		/// <summary>
		/// Where the viking last walked straight at rather than along its AI's path - through a doorway, or to the point
		/// before a door to line up with it (see VikingDoors.Steer) - and when, or below 0 once it walks along a path
		/// again, for the log (see StraightWaypoint). Its AI's path is left as it was while it walks straight
		/// </summary>
		private Vector3 straightTo;
		private float straightAt = -1f;

		/// <summary>
		/// How long after the viking last walked straight at a point the log still takes that point as where it's
		/// walking, in seconds
		/// </summary>
		private const float StraightNoteTime = 1f;

		/// <summary>
		/// How many of the viking's moves were stopped short of a ledge or dangerous ground (see VikingDangerStepPatch)
		/// since it last moved from where it stands, for the log when it's freed, and whether one was this AI update, for
		/// its twitching report (see WalkedText)
		/// </summary>
		private int stepsStopped;
		private bool stepStopped;

		/// <summary>
		/// How many seconds a viking tries to walk somewhere without getting anywhere before it's freed (see
		/// FreeIfTrapped), and how far around it a spot to put it is looked for, in steps of FreeStep, in meters, with
		/// FreeSides spots at each step
		/// </summary>
		private const float FreeAfter = 90f;
		private const float FreeReach = 9f;
		private const float FreeStep = 1.5f;
		private const int FreeSides = 8;

		/// <summary>
		/// How near the village's open ground a viking held up there already stands for freeing it to drop its job
		/// rather than move it, and how far from every other creature and player the spot a viking is freed onto there
		/// keeps, in meters (see FreeIfTrapped)
		/// </summary>
		private const float FreeOpenNear = 3f;
		private const float FreeRoom = 1f;

		/// <summary>
		/// How many of the navmesh's polygons the search for a way from a spot around a trapped viking to the village's
		/// open ground looks through before the spot is passed over (see FreeSpot) - plenty for a way across a city to its
		/// open ground, while a search from the far side of shut gates or a fence, through all the navmesh on that side,
		/// is cut short
		/// </summary>
		private const int FreeSearchPolygons = 4096;

		/// <summary>
		/// Writes to the log when the viking has stood still for StuckLogTime at a job that shouldn't keep it still that
		/// long - anything but resting, sitting, lying, in bed or sitting on something, or gathering at a fire, counting
		/// only from when it last stopped doing those, so a night in bed isn't taken for being stuck the morning after,
		/// and from the last piece of work done where it stands at this job or the one before (see Job.WorkedAt), so a
		/// cook putting food on and taking it off batch after batch isn't either, nor a lookout, gate guard or shopkeeper
		/// standing at its post job after job, nor a viking sparring with the training dummy, nor an NPC viking standing
		/// inside out of danger, or the job it takes up
		/// after - with what the job says it's doing and what moved the viking
		/// last, and its climbing path and how it moves along it while it climbs toward a spot up top (see ClimbText and
		/// ClimbMoveNote), once for each job, so a job
		/// that never finishes can be found
		/// </summary>
		private void LogIfStuck()
		{
			if (job == null)
			{
				LogIfStuckKeepingClear();
				return;
			}
			if (attachPoint != null || inBed || job.Resting() || job.Sitting() || job is GatherJob)
			{
				stillRestedAt = Time.time;
				return;
			}
			stillWorkedAt = Mathf.Max(stillWorkedAt, job.WorkedAt);
			float still = StillFor(Time.time, stillSince, stillRestedAt, stillWorkedAt);
			if (job == loggedStuck || still < StuckLogTime)
			{
				return;
			}
			loggedStuck = job;
			TestLog.Count("Troubles", "stuck at a job");
			TestLog.Count("Stuck, by job", LogJobName());
			Plugin.Log.LogWarning("Stuck: " + LogName() + " of the village at " + ((village != null) ? Coords.Of(village.Farm) : "none") + " has stood still for " + still.ToString("F0") + "s at its job: " + job.Describe() + ", for " + (Time.time - job.StartedAt).ToString("F0") + "s, moved by " + mover + (ClimbingLately() ? ", " + ClimbText() + ", " + ClimbMoveNote() : "") + (VillageRaids.On(village) ? ", with a raid on" : "") + (IsNight() ? ", at night" : ""));
		}

		/// <summary>
		/// Works out how long a viking has stood still for being stuck - since it stood where it is, last rested there or
		/// last did a piece of a job's work there (see Job.WorkedAt), whichever came last
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="stillSince">Since when it has stood where it is, in seconds</param>
		/// <param name="restedAt">When it last rested, sat, lay or gathered at a fire, in seconds</param>
		/// <param name="workedAt">When it last did a piece of a job's work where it stands, in seconds, or below 0 when it
		/// hasn't</param>
		/// <returns>How long it has stood still, in seconds</returns>
		internal static float StillFor(float now, float stillSince, float restedAt, float workedAt)
		{
			return(now - Mathf.Max(Mathf.Max(stillSince, restedAt), workedAt));
		}

		/// <summary>
		/// The tough monster the viking was last logged as stuck keeping clear of, so each is only logged once
		/// </summary>
		private Character loggedStuckFrom;

		/// <summary>
		/// Writes to the log when the viking, with no job, has stood still for StuckLogTime keeping clear of the tough
		/// monster it's after while it waits on its fellows or on someone shooting it, or taking cover from it (see
		/// WaitsOn) - which it lets go once it gets nowhere against a monster that's after no one (see GivesUpOn), so a
		/// wait that goes on anyway can be found - once for each monster. Its stillness counts from the last piece of work
		/// done where it stands too (see StillFor), so a lookout called off its post by an alarm isn't taken for being
		/// stuck the moment it keeps clear
		/// </summary>
		private void LogIfStuckKeepingClear()
		{
			Character monster = ai.m_targetCreature;
			if (monster == null || monster != keptClearOf || monster == loggedStuckFrom || attachPoint != null || inBed)
			{
				return;
			}
			float still = StillFor(Time.time, stillSince, stillRestedAt, stillWorkedAt);
			if (still < StuckLogTime)
			{
				return;
			}
			loggedStuckFrom = monster;
			string waiting = (takingCover ? CoverDecision : (gathering ? GatherDecision : ((volleyAt == monster) ? VolleyDecision : ((meetingFor == monster) ? MeetDecision : ShotDecision))));
			TestLog.Count("Troubles", "stuck keeping clear of a tough monster");
			Plugin.Log.LogWarning("Stuck: " + LogName() + " of the village at " + ((village != null) ? Coords.Of(village.Farm) : "none") + " has stood still for " + still.ToString("F0") + "s with no job, keeping clear of " + TestLog.Name(monster) + ", " + Utils.DistanceXZ(monster.transform.position, transform.position).ToString("F0") + "m off - it " + waiting + ", getting nowhere against it for " + (Time.time - keptClearSince).ToString("F0") + "s - moved by " + mover + (AfterSomeone(monster) ? ", the monster after someone" : "") + (IsNight() ? ", at night" : ""));
		}

		/// <summary>
		/// Works out how long a viking that keeps within StillReach of a spot has tried to walk somewhere without getting
		/// anywhere, for FreeIfTrapped - starting over with each piece of its job's work (see Job.WorkedAt), so a Baker
		/// going a step back and forth between the ovens and the food preparation table, who reaches each before the spot
		/// it walks to, isn't taken for held up
		/// </summary>
		/// <param name="before">How long it had tried before this update, in seconds</param>
		/// <param name="passed">How long since the last update, in seconds</param>
		/// <param name="walked">Whether it tried to walk somewhere this update</param>
		/// <param name="worked">Whether it did a piece of its job's work since the last update</param>
		/// <returns>How long it has tried, in seconds</returns>
		internal static float CountWalkingStill(float before, float passed, bool walked, bool worked)
		{
			if (worked)
			{
				return(0f);
			}
			return(walked ? before + passed : before);
		}

		/// <summary>
		/// Frees a viking in or around its village that has tried to walk somewhere for FreeAfter seconds without getting
		/// anywhere (see GotAnywhere) - shut in beside its bed by the furniture, pacing about a patch of navmesh with no
		/// way off it, at the far side of a pen too big to tell from open ground, held against a rock or tree out past the
		/// village's edge where its path runs up the rock's side or grazes the trunk, or anywhere else it has no way out
		/// of - putting it at the nearest spot with a way to the village's open ground
		/// (see FreeSpot), rather than leaving it there to go hungry. When the spot it stands on has a way there already,
		/// what holds it is something the navmesh doesn't show, which the spots around it share, so it's put on the
		/// open ground itself, at a spot no one else stands on (see OpenLanding) - or, standing within FreeOpenNear of it
		/// already, where there's nowhere better to put it, it drops its job where it stands to pick another. One out
		/// past the edge walking in from the wild or out of the village on purpose isn't freed (see WalkingInOrOut). The
		/// time it tried counts only since it last rested, sat or lay down, so a night spent where it was held up isn't
		/// added to the tries either side of it, and since it last did a piece of its job's work (see CountWalkingStill).
		/// One freed on its way to a crafting station for its job leaves the station
		/// alone, the way a failed walk there does, and drops the job (see GiveUpStationWalk), and a Watch viking freed on
		/// its way up to its post on the walls drops its job to keep watch on the ground below (see
		/// KeepWatchBelowWhenFreed)
		/// </summary>
		private void FreeIfTrapped()
		{
			if (attachPoint != null || inBed || (job != null && (job.Resting() || job.Sitting())))
			{
				walkingStill = 0f;
				walkingStillFrom = transform.position;
				return;
			}
			if (walkingStill < FreeAfter)
			{
				return;
			}
			walkingStill = 0f;
			if (village == null || attachPoint != null || inBed || Pathfinding.instance == null)
			{
				return;
			}
			if (road != Road.None)
			{
				LogNotFreed("it's away from any village, " + road.ToString().ToLowerInvariant());
				return;
			}
			if (!village.Contains(transform.position) && WalkingInOrOut())
			{
				LogNotFreed("it's walking in from the wild or out of the village on purpose");
				return;
			}
			Vector3 from = transform.position;
			Vector3 open = OpenGround();
			bool wayOut = WayToOpenGround(from, open, out string own);
			bool outside = !village.Contains(from);
			string outsideNote = (outside ? ", " + Mathf.Max(0f, village.DistanceOutside(from)).ToString("F0") + "m outside the village" : "");
			// What it was doing is written down before it's moved, which starts its path and its moves over
			string report = ((TestLog.On || Player.m_debugMode) ? FreeReport(own) : null);
			if (wayOut && Utils.DistanceXZ(from, open) <= FreeOpenNear)
			{
				string dropped = ((job != null) ? job.Describe() : "none");
				CraftingStation left = GiveUpStationWalk();
				KeepWatchBelowWhenFreed();
				Interrupt("going nowhere");
				ai.StopMoving();
				ResetStuck();
				TestLog.Count("Troubles", "freed after walking without getting anywhere");
				TestLog.Count("Freed, by where to", "nowhere, already on the open ground, dropping its job");
				TestLog.Count("Freed, by where from", (outside ? "outside the village" : "in the village"));
				if (report != null)
				{
					Plugin.Log.LogInfo("Freed: " + TestLog.Label(humanoid) + " at " + Coords.Of(from, "F1") + outsideNote + " tried to walk for " + FreeAfter.ToString("F0") + "s without getting anywhere, moved by " + mover + ", at its job: " + dropped + ", but it's " + Utils.DistanceXZ(from, open).ToString("F1") + "m from the village's open ground at " + Coords.Of(open, "F1") + " already, so it drops its job where it stands" + StationLeftNote(left) + "\n" + report);
				}
				return;
			}
			Vector3 spot;
			bool found = (wayOut ? OpenLanding(open, humanoid, out spot) : FreeSpot(from, open, FreeReach, false, out spot));
			if (!found)
			{
				LogNotFreed((wayOut ? "it has a way to the village's open ground, but no spot there is clear to put it on" : "no spot within " + FreeReach.ToString("F0") + "m has a way to the village's open ground"));
				return;
			}
			CraftingStation station = GiveUpStationWalk();
			Vector3 freed = PutAt(spot);
			TestLog.Count("Troubles", "freed after walking without getting anywhere");
			TestLog.Count("Freed, by where to", (wayOut ? "the open ground, its own spot having a way there" : "the nearest spot with a way to the open ground"));
			TestLog.Count("Freed, by where from", (outside ? "outside the village" : "in the village"));
			if (report != null)
			{
				Plugin.Log.LogInfo("Freed: " + TestLog.Label(humanoid) + " at " + Coords.Of(from, "F1") + outsideNote + " tried to walk for " + FreeAfter.ToString("F0") + "s without getting anywhere, moved by " + mover + ", at its job: " + ((job != null) ? job.Describe() : "none") + ", so it's put at " + Coords.Of(freed, "F1") + ", " + Utils.DistanceXZ(from, freed).ToString("F1") + "m away" + (wayOut ? ", on the village's open ground" : "") + StationLeftNote(station) + "\n" + report);
			}
			// A job that holds on to its station would only walk back to it from where the viking was put, so it's dropped
			// for another, which finds the station left alone (see FindStation) - and a Watch viking's on its way up to the
			// walls, for its watch on the ground below
			if (KeepWatchBelowWhenFreed() || station != null)
			{
				Interrupt("going nowhere");
			}
		}

		/// <summary>
		/// When the viking next looks for a piece its feet are sunk into (see LiftOutOfPiece), by Time.time - 0 so it looks
		/// in its first update after loading - how often it looks, in seconds, and how far around the piece's top straight
		/// above its feet a spot on the navmesh to lift it to is looked for, in meters
		/// </summary>
		private float nextLiftCheck;
		private const float LiftCheckInterval = 2f;
		private const float LiftReach = 1.5f;

		/// <summary>
		/// Lifts a viking standing on the ground down inside a building piece, like a floor, back onto the piece's top -
		/// onto the navmesh there, by the top straight above its feet - looking in its first update after loading and
		/// every LiftCheckInterval seconds, since one sunk into a floor can't step or jump up out of it, and its paths
		/// start on the floor's top as if it stood there already. It's left where it is while the piece's top stands more
		/// than SunkPieces.LiftMax above its feet, or the navmesh there isn't built yet, looking again later
		/// </summary>
		private void LiftOutOfPiece()
		{
			if (Time.time < nextLiftCheck || attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround())
			{
				return;
			}
			nextLiftCheck = Time.time + LiftCheckInterval;
			Vector3 feet = transform.position;
			if (!SunkPieces.Find(feet, out Collider piece, out float top) || !SunkPieces.Liftable(feet.y, top))
			{
				return;
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 spot, new Vector3(feet.x, top, feet.z), LiftReach, Pathfinding.AgentType.Humanoid) || !SunkPieces.OnTop(spot.y, top))
			{
				return;
			}
			Vector3 lifted = PutAt(spot);
			TestLog.Count("Troubles", "lifted out of a piece");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Lifted: " + TestLog.Label(humanoid) + " at " + Coords.Of(feet, "F1") + " had its feet " + (top - feet.y).ToString("F2") + "m down inside " + DescribeCollider(piece) + ", so it's put on its top at " + Coords.Of(lifted, "F1") + " - job: " + ((job != null) ? job.Describe() : "none"));
			}
		}

		/// <summary>
		/// Checks whether a viking that moved off where it stood got anywhere, which starts its tries at walking over
		/// for FreeIfTrapped - it strayed from where they started counting (see Strayed), or, in its village, stands
		/// where it has a way to the village's open ground (see WayToOpenGround), looked for at most every
		/// WayOutCheckInterval seconds. Out past the village's edge, where nearly every spot has a way to the open ground,
		/// only straying counts - except for one walking in or out on purpose (see WalkingInOrOut), which isn't freed, so
		/// any move counts
		/// </summary>
		/// <remarks>
		/// A house with its doors shut is a navmesh island of its own (see VikingDoors), so a viking walking about inside
		/// one gets somewhere only by straying, the same as one pacing on a patch of navmesh it can't get off
		/// </remarks>
		/// <param name="position">Where it stands</param>
		/// <returns>True when it got somewhere</returns>
		private bool GotAnywhere(Vector3 position)
		{
			if (Strayed(position, walkingStillFrom) || village == null || Pathfinding.instance == null)
			{
				return(true);
			}
			if (!village.Contains(position) && !AtOutpost())
			{
				return(WalkingInOrOut());
			}
			if (Time.time < nextWayOutCheck)
			{
				return(false);
			}
			nextWayOutCheck = Time.time + WayOutCheckInterval;
			return(WayToOpenGround(position, OpenGround(), out string _));
		}

		/// <summary>
		/// Checks whether the viking's job walks it in from the wild or out of the village on purpose - a traveler
		/// setting off, a viking leaving on a quest, or a merchant's party coming or going - which putting it on the
		/// village's open ground would undo, or part a party's guard from the cart it pulls
		/// </summary>
		/// <returns>True when it does</returns>
		private bool WalkingInOrOut()
		{
			return(job is LeaveJob || job is QuestLeaveJob || job is PartyLeaveJob || job is PartyArriveJob);
		}

		/// <summary>
		/// Checks whether a viking has strayed far enough from a spot, measured level, to have got somewhere rather than
		/// paced about it - WalkProgress.Reach, the same as a walk that keeps within it is given up on
		/// </summary>
		/// <param name="position">Where it stands</param>
		/// <param name="from">The spot</param>
		/// <returns>True when it has</returns>
		internal static bool Strayed(Vector3 position, Vector3 from)
		{
			return(new Vector2(position.x - from.x, position.z - from.z).magnitude >= WalkProgress.Reach);
		}

		/// <summary>
		/// Puts a viking being freed down a little above a spot, standing still with its walk, its progress on it, its
		/// AI's path and its way along the city's roads forgotten
		/// </summary>
		/// <param name="spot">The spot, on the navmesh</param>
		/// <returns>Where it was put</returns>
		private Vector3 PutAt(Vector3 spot)
		{
			Vector3 freed = spot + Vector3.up * 0.1f;
			Place(freed);
			ai.StopMoving();
			// The game's AI keeps a path for the same target for up to 5 seconds, which from the new spot would walk the
			// viking straight at the old path's next corner, through any fire or wall between - so the next walk searches
			// again from here, where its path is bent around the fires (see FireSafety.BendPath)
			ai.m_path.Clear();
			ai.m_lastFindPathTime = float.NegativeInfinity;
			// The way along the roads was worked out from where it stood, so its next point can lie far behind the new
			// spot - the next walk along them works it out again from here (see CityRoadStep)
			roadRoute = null;
			ResetStuck();
			return(freed);
		}

		/// <summary>
		/// Moves the viking straight to a spot, still, measuring any fall from there - so being put down lower, like off an
		/// upper floor or a roof, isn't taken for a fall from where it was (see LivingVikingBody.LandingHeight)
		/// </summary>
		/// <param name="at">Where it's put</param>
		private void Place(Vector3 at)
		{
			transform.position = at;
			humanoid.m_body.position = at;
			humanoid.m_body.linearVelocity = Vector3.zero;
			humanoid.m_maxAirAltitude = at.y;
		}

		/// <summary>
		/// Checks whether the spot a viking stands on has a way to the village's open ground - on the navmesh within
		/// FreeStep of it, out of any pen and off the roofs, the way FreeSpot checks the spots around it, with a whole
		/// path there or more navmesh around it than a pen holds (see PathSearch.WayOrOpen)
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="open">The spot on the village's open ground (see Village.RallyPoint)</param>
		/// <param name="state">What was found, for the log</param>
		/// <returns>True when it has</returns>
		private static bool WayToOpenGround(Vector3 from, Vector3 open, out string state)
		{
			if (!NavmeshPoints.FindValidPoint(out Vector3 own, from, FreeStep, Pathfinding.AgentType.Humanoid))
			{
				state = "no navmesh within " + FreeStep.ToString("F1") + "m";
				return(false);
			}
			string at = "its navmesh at " + Coords.Of(own, "F1") + ", " + Utils.DistanceXZ(from, own).ToString("F1") + "m away";
			if (Village.FencedIn(own))
			{
				state = at + ", in a pen";
				return(false);
			}
			if (NavmeshRoofs.OnRoof(own))
			{
				state = at + ", on a roof";
				return(false);
			}
			if (!PathSearch.WayOrOpen(own, open))
			{
				state = at + ", with no whole way to the open ground at " + Coords.Of(open, "F1");
				return(false);
			}
			state = at + ", with a way to the open ground at " + Coords.Of(open, "F1");
			return(true);
		}

		/// <summary>
		/// Describes what a viking about to be freed was doing, for the log - the spot it stands on, the path its AI
		/// follows or the point it walks straight at (see PathText), the door its way goes through and whether it's waiting there for the doorway to clear (see
		/// VikingDoors.DebugLine), whether it was trying to move, how fast it went and whether the game let it move at all
		/// (see VikingPoses.MoveHold), what's touching it (see TouchingNote), how many of its moves stopped
		/// short of a ledge or dangerous ground, and its last moves
		/// </summary>
		/// <param name="own">What WayToOpenGround found for the spot it stands on</param>
		/// <returns>The report's lines</returns>
		private string FreeReport(string own)
		{
			System.Text.StringBuilder text = new System.Text.StringBuilder();
			text.Append("  Own spot: " + own + "\n");
			text.Append("  Path: " + PathText() + ", the last search " + ((ai != null && ai.m_lastFindPathResult) ? "found a way" : "found none") + "\n");
			string door = VikingDoors.DebugLine(humanoid).Trim();
			text.Append("  " + ((door.Length > 0) ? door : "Door: none on its way") + ", " + (VikingDoors.IsWaiting(humanoid) ? "waiting for the doorway to clear" : "not waiting at a door") + "\n");
			Vector3 move = humanoid.GetMoveDir();
			Vector3 velocity = humanoid.m_body.linearVelocity;
			text.Append("  Moving: " + ((new Vector3(move.x, 0f, move.z).sqrMagnitude > 0.01f) ? "trying to" : "not trying to") + ", at " + new Vector3(velocity.x, 0f, velocity.z).magnitude.ToString("F2") + "m/s, " + VikingPoses.MoveHold(humanoid) + "\n");
			text.Append("  Touching: " + TouchingNote() + "\n");
			text.Append("  Steps stopped at a ledge or dangerous ground: " + stepsStopped + " since it last got anywhere\n");
			text.Append("  Trace (M moving, . still, then facing): " + MoveTrace());
			return(text.ToString());
		}

		/// <summary>
		/// Finds the nearest spot around a trapped viking it can walk to the village's open ground from - on the navmesh,
		/// out of any pen, off the roofs and clear of fires, looking further out a FreeStep at a time, up to a reach -
		/// or else the open ground itself. Looking from up on a roof, it looks on the ground under each point around the
		/// viking rather than at its own height, passing over spots with anything overhead, like the floor of the house
		/// under the roof. A spot whose search for a way runs past FreeSearchPolygons is passed over (see
		/// FreeSearchEnds), so the spots on the far side of a shut gate don't each search all the navmesh on that side
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="open">The spot on the village's open ground (see Village.RallyPoint)</param>
		/// <param name="reach">How far out it looks, in meters</param>
		/// <param name="toGround">True to look on the ground under each point and pass over spots with anything
		/// overhead, for a viking up on a roof</param>
		/// <param name="spot">The spot found</param>
		/// <returns>False when the open ground isn't on the navmesh either</returns>
		private static bool FreeSpot(Vector3 from, Vector3 open, float reach, bool toGround, out Vector3 spot)
		{
			bool openFound = NavmeshPoints.FindValidPoint(out Vector3 openPoint, open, FreeStep, Pathfinding.AgentType.Humanoid);
			for (float step = FreeStep; step <= reach; step += FreeStep)
			{
				for (int i = 0; i < FreeSides; i++)
				{
					Vector3 point = from + Quaternion.Euler(0f, i * 360f / FreeSides, 0f) * Vector3.forward * step;
					if (toGround && ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(point, out float ground))
					{
						point.y = ground;
					}
					if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, FreeStep, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					if (Village.FencedIn(valid) || NavmeshRoofs.OnRoof(valid) || Village.NearFlames(valid) || (toGround && Village.Roofed(valid)))
					{
						continue;
					}
					if (FreeSearchEnds(valid, openPoint) && Pathfinding.instance.HavePath(valid, open, Pathfinding.AgentType.Humanoid))
					{
						spot = valid;
						return(true);
					}
				}
			}
			spot = openPoint;
			return(openFound);
		}

		/// <summary>
		/// Checks whether the search for a way from a spot around a trapped viking to the village's open ground ends
		/// within FreeSearchPolygons (see PathSearch), before the game's path is asked for (see FreeSpot) - timed for the
		/// test log's PerfLog, with a search given up counted
		/// </summary>
		/// <param name="spot">The spot, on the navmesh</param>
		/// <param name="open">The open ground, on the navmesh when it has any near</param>
		/// <returns>False when the search was given up</returns>
		private static bool FreeSearchEnds(Vector3 spot, Vector3 open)
		{
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(Pathfinding.AgentType.Humanoid);
			if (settings == null)
			{
				return(true);
			}
			long timed = PerfLog.Start();
			bool ends = PathSearch.EndsWithin(spot, open, settings.m_build.agentTypeID, settings.m_areaMask, FreeSearchPolygons);
			PerfLog.End(PerfLog.LifeGroup, (ends ? "freeing: navmesh search" : "freeing: navmesh search, given up"), timed);
			if (!ends)
			{
				TestLog.Count("Free spot paths given up as too long to search", "past " + FreeSearchPolygons + " polygons");
			}
			return(ends);
		}

		/// <summary>
		/// Finds where a viking freed onto the village's open ground lands - the open ground itself or the nearest spot
		/// around it, looking further out a FreeStep at a time up to FreeReach, that's on the navmesh, out of any pen, off
		/// the roofs, clear of fires, with no other creature or player within FreeRoom of it and a whole path to the open
		/// ground - so vikings freed one after another don't land on each other and shove one another about
		/// </summary>
		/// <param name="open">The spot on the village's open ground (see Village.RallyPoint)</param>
		/// <param name="self">The viking being freed, which isn't in its own way</param>
		/// <param name="spot">The spot found</param>
		/// <returns>False when there's none</returns>
		private static bool OpenLanding(Vector3 open, Character self, out Vector3 spot)
		{
			List<Character> near = new List<Character>();
			for (float step = 0f; step <= FreeReach; step += FreeStep)
			{
				int sides = ((step > 0f) ? FreeSides : 1);
				for (int i = 0; i < sides; i++)
				{
					Vector3 point = open + Quaternion.Euler(0f, i * 360f / FreeSides, 0f) * Vector3.forward * step;
					if (!NavmeshPoints.FindValidPoint(out Vector3 valid, point, FreeStep, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					if (Village.FencedIn(valid) || NavmeshRoofs.OnRoof(valid) || Village.NearFlames(valid))
					{
						continue;
					}
					near.Clear();
					Character.GetCharactersInRange(valid, FreeRoom, near);
					if (near.Exists((Character other) => other != self && !other.IsDead()))
					{
						continue;
					}
					if (Pathfinding.instance.HavePath(valid, open, Pathfinding.AgentType.Humanoid))
					{
						spot = valid;
						return(true);
					}
				}
			}
			spot = open;
			return(false);
		}

		/// <summary>
		/// Checks whether a point is in the village's core, its vikings' home - or for a viking at its city's farm in the
		/// Meadows, on the farm
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>True when it is</returns>
		private bool AtHome(Vector3 point)
		{
			if (AtOutpost())
			{
				return(PastHomeGround(point) <= 0f);
			}
			return(Utils.DistanceXZ(point, village.CoreMiddle) <= village.CoreRadius);
		}

		/// <summary>
		/// Bends the way the viking's AI is about to move around the creatures and players in its way rather than into
		/// them - to the side of each one ahead of it, harder the nearer it is, but never off the navmesh's edge. The enemy
		/// it's after and who or what its job is about are left out, so it still walks right up to them
		/// </summary>
		/// <remarks>
		/// The navmesh only knows the ground and what's built on it, not creatures, so the AI's way runs straight
		/// through anyone standing on it. The bend goes into the AI's own move, before it turns, since the AI only moves
		/// once it faces its way - bending the move after it would turn the viking off its way, so the AI would stop to
		/// turn back, again and again. The side it passes each one on is kept for AvoidMemory seconds, so one straight
		/// ahead doesn't have it weaving from side to side
		/// </remarks>
		/// <param name="dir">The way the AI is moving, normalized</param>
		/// <returns>The way to move</returns>
		public Vector3 Steer(Vector3 dir)
		{
			// Walking straight through a doorway, any steering would only push it into the door frame, and a jump goes
			// where it was aimed
			if (humanoid == null || nview == null || !nview.IsValid() || !nview.IsOwner() || humanoid.IsDead() || attachPoint != null || humanoid.InAttack() || !humanoid.IsOnGround() || hopPhase != HopPhase.None || VikingDoors.IsCrossing(humanoid))
			{
				return(dir);
			}
			Vector3 heading = new Vector3(dir.x, 0f, dir.z);
			if (heading.sqrMagnitude < 0.01f)
			{
				return(dir);
			}
			heading.Normalize();
			Vector3 side = Vector3.Cross(Vector3.up, heading);
			Vector3 steer = Vector3.zero;
			avoidNear.Clear();
			Character.GetCharactersInRange(transform.position, AvoidRange, avoidNear);
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			Character focus = ((job != null) ? job.Focus() : null);
			steeredAround = null;
			foreach (Character other in avoidNear)
			{
				if (other == null || other == humanoid || other == target || other == focus || other.IsDead())
				{
					continue;
				}
				Vector3 toOther = other.transform.position - transform.position;
				toOther.y = 0f;
				float ahead = Vector3.Dot(toOther, heading);
				float across = Vector3.Dot(toOther, side);
				float clearance = humanoid.GetRadius() + other.GetRadius() + AvoidClearance;
				if (ahead <= 0f || Mathf.Abs(across) > clearance)
				{
					continue;
				}
				// One on the other side of a wall or fence isn't in the way
				if (WallBetween(other))
				{
					continue;
				}
				// It passes on the side it picked for this one before, or else the side the other is already off to
				float pass = ((across >= 0f) ? -1f : 1f);
				if (avoidSides.TryGetValue(other, out KeyValuePair<float, float> kept) && Time.time - kept.Key < AvoidMemory)
				{
					pass = kept.Value;
				}
				avoidSides[other] = new KeyValuePair<float, float>(Time.time, pass);
				float push = (1f - Mathf.Clamp01(ahead / AvoidRange)) * (1f - Mathf.Abs(across) / clearance);
				steer += side * pass * Mathf.Max(push, AvoidMinPush) * AvoidStrength;
				steeredAround = other;
				steeredAt = Time.time;
			}
			if (avoidSides.Count > AvoidSidesMax)
			{
				avoidSides.Clear();
			}
			if (steer == Vector3.zero)
			{
				return(dir);
			}
			// A bend that would take it off the ground it can walk on, like over the lip of a city's moat, passes on
			// the other side instead, or not at all
			Vector3 bent = (heading + steer).normalized;
			if (!StaysOnNavmesh(bent))
			{
				bent = (heading - steer).normalized;
				if (!StaysOnNavmesh(bent))
				{
					return(dir);
				}
			}
			return(new Vector3(bent.x, dir.y, bent.z));
		}

		/// <summary>
		/// How far along a bent move the navmesh has to reach for the viking to take the bend, in meters
		/// </summary>
		private const float SteerEdgeLook = 1f;

		/// <summary>
		/// Checks whether moving the viking SteerEdgeLook along a way keeps it on the navmesh it walks on, off the
		/// areas its paths always leave out - the lava, the boiling sea, a city's moat and the ground stakes hit
		/// </summary>
		/// <param name="way">The way, flat and normalized</param>
		/// <returns>True when it does, or when there's no navmesh to check against</returns>
		private bool StaysOnNavmesh(Vector3 way)
		{
			if (ai == null || Pathfinding.instance == null)
			{
				return(true);
			}
			Vector3 from = transform.position;
			return(!NavMesh.Raycast(from, from + way * SteerEdgeLook, out NavMeshHit _, WalkFilter()));
		}

		/// <summary>
		/// How far from the viking the navmesh it walks on is looked for when it checks a way from where it stands (see
		/// WayOpen), in meters
		/// </summary>
		private const float WayStartReach = 1f;

		/// <summary>
		/// Checks whether a way from the viking stays on the navmesh it walks on for a distance, off the areas its paths
		/// always leave out - the lava, the boiling sea, a city's moat and the ground stakes hit - looking from the
		/// navmesh nearest it, since the barrier over a moat can leave it standing just off it
		/// </summary>
		/// <param name="way">The way, flat and normalized</param>
		/// <param name="distance">How far along it, in meters</param>
		/// <returns>True when it does, or when there's no navmesh near it to check against</returns>
		private bool WayOpen(Vector3 way, float distance)
		{
			if (ai == null || Pathfinding.instance == null)
			{
				return(true);
			}
			NavMeshQueryFilter filter = WalkFilter();
			if (!NavMesh.SamplePosition(transform.position, out NavMeshHit start, WayStartReach, filter))
			{
				return(true);
			}
			return(!NavMesh.Raycast(start.position, start.position + way * distance, out NavMeshHit _, filter));
		}

		/// <summary>
		/// Gets the navmesh filter for the viking's agent type that leaves out the areas its paths always leave out - the
		/// lava, the boiling sea, a city's moat, a harbor's deep water and the ground stakes hit
		/// </summary>
		/// <returns>The filter</returns>
		private NavMeshQueryFilter WalkFilter()
		{
			NavMeshQueryFilter filter = new NavMeshQueryFilter();
			filter.agentTypeID = Pathfinding.instance.GetAgentID(ai.m_pathAgentType);
			filter.areaMask = NavMesh.AllAreas & ~(DangerousGround.AreaMask | (1 << CityMoat.MoatArea) | (1 << HarborEdge.WaterArea) | (1 << StakeSafety.StakeArea));
			return(filter);
		}

		/// <summary>
		/// How far above the next point of its path a twitching viking has to stand to count as stuck on top of
		/// something, and how near that point has to be, seen from above, for it to climb down to it, in meters
		/// </summary>
		private const float StrandHeight = 1.5f;
		private const float StrandReach = 3f;

		/// <summary>
		/// Climbs a twitching viking down from on top of something it's stuck on - a roof, or furniture it got onto - to
		/// the next point of its path, when that's well below it and close by, rather than leaving it turning back and
		/// forth at the edge, unable to step down to the way it's going. A viking on a village's roof out of a fight is left to
		/// get off it to the ground beside it (see UpdateOffRoof) unless that found none, since the next point of its
		/// path there can be the floor of the house under the roof
		/// </summary>
		/// <returns>True when it climbed down</returns>
		private bool ClimbDown()
		{
			if (ai == null || ai.m_path == null || ai.m_path.Count == 0 || attachPoint != null || !humanoid.IsOnGround())
			{
				return(false);
			}
			if (viking != null && viking.AvoidsRoofs() && !noRoofExit && NavmeshRoofs.OnRoof(transform.position))
			{
				return(false);
			}
			Vector3 next = ai.m_path[0];
			if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(next, out float ground))
			{
				next = AboveGround(next, ground);
			}
			if (!Stranded(transform.position, next))
			{
				return(false);
			}
			Vector3 down = next + Vector3.up * 0.1f;
			TestLog.Count("Troubles", "climbed down from on top of something");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Climb: " + TestLog.Name(humanoid, "F1") + " was stuck " + (transform.position.y - next.y).ToString("F1") + "m above its path, so it climbs down to " + Coords.Of(down, "F1"));
			}
			Place(down);
			return(true);
		}

		/// <summary>
		/// Lifts a point of a path that lies under the terrain up to its surface - the game rounds its paths' corners
		/// with points halfway in height between two corners (see Pathfinding.CleanPath), which on a slope can lie
		/// inside the hill
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="ground">The terrain's height there</param>
		/// <returns>The point, no lower than the terrain</returns>
		internal static Vector3 AboveGround(Vector3 point, float ground)
		{
			point.y = Mathf.Max(point.y, ground);
			return(point);
		}

		/// <summary>
		/// Checks whether a viking stands stuck above the next point of its path - at least StrandHeight above it, and
		/// within StrandReach of it seen from above
		/// </summary>
		/// <param name="at">Where it stands</param>
		/// <param name="next">The next point of its path</param>
		/// <returns>True when it does</returns>
		internal static bool Stranded(Vector3 at, Vector3 next)
		{
			float dx = at.x - next.x;
			float dz = at.z - next.z;
			return(at.y - next.y >= StrandHeight && dx * dx + dz * dz <= StrandReach * StrandReach);
		}

		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a way down off a bed, chair,
		/// bench or table it's held up on top of (see ClimbOffFurniture), so the search for a way from there to the open
		/// ground is made once each time it's held up
		/// </summary>
		private bool furnitureTried;

		/// <summary>
		/// Climbs a held-up viking down off the top of a bed, chair, bench or table it stands on, or off a feast or
		/// anything else set out on one (see FurnitureTops.Under), onto the navmesh on the floor beside it (see
		/// FloorBeside), when the spot it stands on has no way to the village's open ground (see WayToOpenGround) - the
		/// top stands too little above the floor for ClimbDown to take it for one
		/// it's stranded on, but too far to step down off, and the jumps that would get it down are kept for fences and
		/// low walls, so it would turn back and forth up there until its walk is given up
		/// </summary>
		/// <returns>True when it climbed down</returns>
		private bool ClimbOffFurniture()
		{
			if (village == null || Pathfinding.instance == null || attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround())
			{
				return(false);
			}
			Collider under = humanoid.m_lastGroundCollider;
			WearNTear stoodOn = ((under != null) ? under.GetComponentInParent<WearNTear>() : null);
			WearNTear piece = FurnitureTops.Under(stoodOn);
			Vector3 feet = transform.position;
			if (piece == null || !FurnitureTops.OnTop(feet.y, piece.transform.position.y))
			{
				return(false);
			}
			if (WayToOpenGround(feet, OpenGround(), out string own))
			{
				return(false);
			}
			float above = feet.y - piece.transform.position.y;
			string top = DescribeCollider(under) + ((piece != stoodOn) ? " set out on a " + Utils.GetPrefabName(piece.gameObject) : "");
			if (!FloorBeside(piece, out Vector3 floor, out int _))
			{
				TestLog.Count("Troubles", "stuck on top of furniture with no floor beside it to climb down to");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Climb: " + TestLog.Name(humanoid, "F1") + " is stuck on top of " + top + ", " + above.ToString("F2") + "m above its floor, with " + own + ", but there's no navmesh on the floor beside it to climb down to");
				}
				return(false);
			}
			Vector3 down = PutAt(floor);
			TestLog.Count("Troubles", "climbed down off furniture it was stuck on top of");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Climb: " + TestLog.Name(humanoid, "F1") + " was stuck on top of " + top + ", " + above.ToString("F2") + "m above its floor, with " + own + ", so it climbs down to the floor beside it at " + Coords.Of(down, "F1") + " - job: " + ((job != null) ? job.Describe() : "none"));
			}
			return(true);
		}

		/// <summary>
		/// Whether the viking has looked since it last got anywhere (see CheckStuck) for a ladder it's held up at the head
		/// of on its way down (see ClimbDownLadder), so it's looked for once each time it's held up
		/// </summary>
		private bool ladderDownTried;

		/// <summary>
		/// Climbs a held-up viking down a linked ladder run it stands at the head of, with its path going down it (see
		/// LadderLinks.HeldAtHeadGoingDown), to the floor at the run's foot - it walks down a ladder by stepping off its
		/// head, which a piece beside or over the head can keep it from, like on a city tower's landing between its two
		/// flights of stepladders, and with a whole path down it never jumps, so it would turn back and forth up there
		/// until its walk is given up
		/// </summary>
		/// <returns>True when it climbed down</returns>
		private bool ClimbDownLadder()
		{
			if (ai == null || attachPoint != null || inBed || humanoid.IsAttached() || !humanoid.IsOnGround())
			{
				return(false);
			}
			Vector3 feet = transform.position;
			if (!LadderLinks.HeldAtHeadGoingDown(feet, ai.m_path, out LadderRuns.Ladder link))
			{
				return(false);
			}
			float held = Time.time - stuckSince;
			Vector3 down = PutAt(link.Foot);
			TestLog.Count("Troubles", "climbed down a ladder it was held up at the head of");
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Climb: " + TestLog.Label(humanoid) + " at " + Coords.Of(feet, "F1") + " was held up for " + held.ToString("F0") + "s at the head of the ladder run from " + Coords.Of(link.Foot, "F1") + " to " + Coords.Of(link.Head, "F1") + ", its path going down it, so it climbs down to its foot at " + Coords.Of(down, "F1") + " - job: " + ((job != null) ? job.Describe() : "none"));
			}
			return(true);
		}

		/// <summary>
		/// Counts the times in the last TwitchWindow seconds the viking started moving after standing still, and turned
		/// back the other way after turning one way (see CountTurnBacks)
		/// </summary>
		/// <param name="starts">How many times it started moving</param>
		/// <param name="reversals">How many times it turned back</param>
		private void CountTwitches(out int starts, out int reversals)
		{
			starts = 0;
			bool first = true;
			bool wasMoving = false;
			twitchYaws.Clear();
			foreach (MoveSample sample in moveSamples)
			{
				if (!first && sample.Moving && !wasMoving)
				{
					starts++;
				}
				first = false;
				wasMoving = sample.Moving;
				twitchYaws.Add(sample.Yaw);
			}
			reversals = CountTurnBacks(twitchYaws, TwitchTurn);
		}

		/// <summary>
		/// Counts the times a run of headings turns back - each a swing of at least the given angle one way from the
		/// farthest it had turned the other way - so a small weave either side of the way it's going counts for nothing,
		/// and neither does turning on round and round the same way
		/// </summary>
		/// <param name="yaws">The headings, oldest first, in degrees</param>
		/// <param name="least">The least a swing turns to count, in degrees</param>
		/// <returns>How many times it turned back</returns>
		internal static int CountTurnBacks(List<float> yaws, float least)
		{
			int turnBacks = 0;
			// The way it's turning - 1 or -1, 0 before it has turned the least either way - and how far it has turned
			// from the first heading, with the farthest it has reached each way on its latest swing
			int way = 0;
			float heading = 0f;
			float high = 0f;
			float low = 0f;
			for (int i = 1; i < yaws.Count; i++)
			{
				heading += Mathf.DeltaAngle(yaws[i - 1], yaws[i]);
				high = Mathf.Max(high, heading);
				low = Mathf.Min(low, heading);
				if (way >= 0 && heading <= high - least)
				{
					if (way > 0)
					{
						turnBacks++;
					}
					way = -1;
					low = heading;
				}
				else if (way <= 0 && heading >= low + least)
				{
					if (way < 0)
					{
						turnBacks++;
					}
					way = 1;
					high = heading;
				}
			}
			return(turnBacks);
		}

		/// <summary>
		/// Describes the viking's twitching and what it was doing, for the log
		/// </summary>
		/// <param name="starts">How many times it started moving in the last TwitchWindow seconds</param>
		/// <param name="reversals">How many times it turned back</param>
		/// <returns>The report</returns>
		private string TwitchReport(int starts, int reversals)
		{
			System.Text.StringBuilder text = new System.Text.StringBuilder();
			text.Append("Twitching: " + TestLog.Name(humanoid, "F1") + " started moving " + starts + " times and turned back " + reversals + " times in " + TwitchWindow.ToString("F0") + "s\n");
			text.Append("  Job: " + ((job != null) ? job.Describe() : "none") + "\n");
			Character target = ((ai != null) ? ai.m_targetCreature : null);
			text.Append("  Target: " + ((target != null) ? TestLog.Label(target) + " at " + Vector3.Distance(target.transform.position, transform.position).ToString("F1") + "m" : "none") + ", alerted " + (ai != null && ai.IsAlerted()) + "\n");
			text.Append("  Path: " + PathText() + "\n");
			text.Append("  Path looked for: " + FoundPathsText() + "\n");
			text.Append("  Next point: " + NextPointText() + "\n");
			text.Append("  City gate ahead: " + GateAheadText() + "\n");
			text.Append("  Walked: " + WalkedText() + "\n");
			text.Append("  Stuck: " + ((stuckSince > 0f) ? (Time.time - stuckSince).ToString("F1") + "s without progress" : "no") + ", hops " + hops + ", door " + (VikingDoors.IsWaiting(humanoid) ? "waiting" : (VikingDoors.IsCrossing(humanoid) ? "crossing" : "none")) + "\n");
			text.Append("  Steering around: " + ((steeredAround != null && Time.time - steeredAt < SteeredShowTime) ? TestLog.Label(steeredAround) + " at " + Vector3.Distance(steeredAround.transform.position, transform.position).ToString("F1") + "m" : "no one") + ", " + CountAround() + " others within " + TwitchCrowdReach.ToString("F0") + "m\n");
			Dictionary<string, int> movers = new Dictionary<string, int>();
			foreach (MoveSample sample in moveSamples)
			{
				movers[sample.Mover] = (movers.TryGetValue(sample.Mover, out int count) ? count : 0) + 1;
			}
			List<string> moverText = new List<string>();
			foreach (KeyValuePair<string, int> entry in movers)
			{
				moverText.Add(entry.Key + " x" + entry.Value);
			}
			text.Append("  Moved by: " + string.Join(", ", moverText) + "\n");
			text.Append("  Trace (M moving, . still, then facing): " + MoveTrace());
			return(text.ToString());
		}

		/// <summary>
		/// Finds where the viking is walking straight at rather than along its AI's path, when it is (see straightTo)
		/// </summary>
		/// <param name="point">Set to the point</param>
		/// <returns>True while it walks straight</returns>
		private bool StraightWaypoint(out Vector3 point)
		{
			point = straightTo;
			return(straightAt >= 0f && Time.time - straightAt <= StraightNoteTime);
		}

		/// <summary>
		/// Describes the path the viking's AI is following, for the log - or the climbing path it searched for itself,
		/// while it climbs toward a spot up top (see ClimbText), or the point it walks straight at instead, while it does
		/// (see StraightWaypoint)
		/// </summary>
		/// <returns>How many points it has left and where the next is, its climbing path, where it walks straight to, or
		/// "none"</returns>
		private string PathText()
		{
			if (ClimbingLately())
			{
				return(ClimbText());
			}
			if (StraightWaypoint(out Vector3 straight))
			{
				return("walking straight to " + Coords.Of(straight, "F1") + ", " + Utils.DistanceXZ(straight, transform.position).ToString("F1") + "m away, off its path");
			}
			if (ai != null && ai.m_path != null && ai.m_path.Count > 0)
			{
				return(ai.m_path.Count + " points left, next " + Utils.DistanceXZ(ai.m_path[0], transform.position).ToString("F1") + "m away at " + Coords.Of(ai.m_path[0], "F1"));
			}
			return("none");
		}

		/// <summary>
		/// Lists the viking's moves over the last TwitchWindow seconds, for the log - M when it was moving or . when it
		/// was still, then the way it faced
		/// </summary>
		/// <returns>The moves, oldest first</returns>
		private string MoveTrace()
		{
			System.Text.StringBuilder trace = new System.Text.StringBuilder();
			foreach (MoveSample sample in moveSamples)
			{
				trace.Append((sample.Moving ? "M" : ".") + Mathf.RoundToInt(sample.Yaw) + " ");
			}
			return(trace.ToString().TrimEnd());
		}

		/// <summary>
		/// Notes that the viking's move was stopped short of a ledge or dangerous ground (see VikingDangerStepPatch), for
		/// the log when it's freed or twitches
		/// </summary>
		public void NoteStepStopped()
		{
			stepStopped = true;
			stepsStopped++;
		}

		/// <summary>
		/// Checks whether a wall, fence or other solid thing stands between the viking and a creature, at knee height
		/// </summary>
		/// <param name="other">The creature</param>
		/// <returns>True when one does</returns>
		private bool WallBetween(Character other)
		{
			if (hopMask == 0)
			{
				hopMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece");
			}
			Vector3 knee = Vector3.up * 0.5f;
			return(Physics.Linecast(transform.position + knee, other.transform.position + knee, hopMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Walks the viking toward a spot (see GoStraight) - a city viking at a job keeping to where its profession takes
		/// it, giving up on a spot outside it (see CityRefuses), calling at the gate when it's shut out at night (see
		/// CallAtGate), walking along the city's roads (see CityRoadStep), and jogging or running when it's in a hurry (see
		/// CityPace) - and a city viking always running while it's outside the city (see OutsideCity)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="run">True to run</param>
		/// <returns>True once it's there, or when it gave up, which sets moveFailed</returns>
		private bool Go(float dt, Vector3 target, float reach, bool run)
		{
			long start = PerfLog.Start();
			try
			{
				bool outside = OutsideCity();
				if (outside)
				{
					Hurry();
				}
				return(Walk(dt, target, reach, run || outside));
			}
			finally
			{
				PerfLog.End(PerfLog.LifeGroup, "walk", start);
			}
		}

		/// <summary>
		/// How many of the viking's walks in a row were kept inside where its profession keeps it (see CityRefuses), and
		/// after how many it's written to the log (see LogCityRefusals)
		/// </summary>
		private int cityRefusals;
		private const int CityRefusalsNoteAfter = 20;

		/// <summary>
		/// Whether the viking's last walk was kept inside where its profession keeps it (see CityRefuses) - which sets
		/// moveFailed as a stuck walk does, so a job giving up on its walk can tell the two apart
		/// </summary>
		private bool cityRefused;

		/// <summary>
		/// The spot a city viking's job last walked it toward past the city range check (see CityRefuses), the job, and
		/// when, by Time.time - so it isn't walked back while its way there crosses ground outside its range, like the
		/// ground between two farms (see JobCrossing)
		/// </summary>
		private Vector3 jobWalkTarget;
		private Job jobWalkFor;
		private float jobWalkAt = -1f;

		/// <summary>
		/// Until when the viking is in a hurry, by Time.time, and how long each step of a hurried walk keeps it in one, in
		/// seconds, so it lasts from one AI update to the next (see Hurry)
		/// </summary>
		private float hurryUntil = -1f;
		private const float HurryHold = 0.5f;

		/// <summary>
		/// Keeps the viking from slowing to a walk at home for the next HurryHold seconds, so it jogs, or runs when its
		/// walk has it run (see VikingCore.UpdateWalk)
		/// </summary>
		private void Hurry()
		{
			hurryUntil = Time.time + HurryHold;
		}

		/// <summary>
		/// Checks whether the viking is in a hurry, so it jogs or runs at home rather than walks (see Hurry) - always in a
		/// refinery's room, out of its sparks sooner (see RefineryRooms)
		/// </summary>
		/// <returns>True while it is</returns>
		public bool Hurrying()
		{
			return(Time.time < hurryUntil || RefineryRooms.Inside(transform.position));
		}

		/// <summary>
		/// Walks the viking toward a spot for Go, which times it for the test log's PerfLog
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="run">True to run</param>
		/// <returns>True once it's there, or when it gave up, which sets moveFailed</returns>
		private bool Walk(float dt, Vector3 target, float reach, bool run)
		{
			// The city's gates, roads and bounds don't matter at its farm in the Meadows
			if (!tickingJob || village == null || !village.IsCity() || AtOutpost())
			{
				cityRefused = false;
				return(GoStraight(dt, target, reach, run));
			}
			long rangeStart = PerfLog.Start();
			bool refused = CityRefuses(target);
			PerfLog.End(PerfLog.LifeGroup, "city range check", rangeStart);
			cityRefused = refused;
			if (refused)
			{
				ai.StopMoving();
				moveFailed = true;
				TestLog.Count("Walks kept inside the city, by job", LogJobName());
				cityRefusals++;
				if (cityRefusals == CityRefusalsNoteAfter)
				{
					LogCityRefusals(target);
				}
				return(true);
			}
			cityRefusals = 0;
			jobWalkTarget = target;
			jobWalkFor = job;
			jobWalkAt = Time.time;
			long gateStart = PerfLog.Start();
			bool calling = CallAtGate(dt, target, out bool gateCallGaveUp);
			PerfLog.End(PerfLog.LifeGroup, "city gate call", gateStart);
			if (calling)
			{
				return(gateCallGaveUp);
			}
			WalkPace pace = CityPace();
			run = (run || pace == WalkPace.Run);
			if (pace != WalkPace.Walk)
			{
				Hurry();
			}
			long roadStart = PerfLog.Start();
			bool onRoad = CityRoadStep(target, out Vector3 way);
			PerfLog.End(PerfLog.LifeGroup, "city road step", roadStart);
			if (onRoad)
			{
				if (GoStraight(dt, way, RoadWayReach, run))
				{
					// A stretch it finds no way along is given up on, and it walks straight to the spot from there
					if (moveFailed)
					{
						moveFailed = false;
						DropRoute(target, way);
					}
					else
					{
						roadStep++;
					}
				}
				return(false);
			}
			return(GoStraight(dt, target, reach, run));
		}

		/// <summary>
		/// How near the end of its path the game stops a walking and a running viking (BaseAI.MoveTo), how far past that
		/// the viking can stand and still step on to the end, how near the end counts as on it, and how far above or
		/// below the end it can stand, in meters (see StepsOnToPathEnd)
		/// </summary>
		private const float GameStopWalk = 0.5f;
		private const float GameStopRun = 1f;
		private const float PathEndSlack = 0.25f;
		private const float PathEndOn = 0.05f;
		private const float PathEndRise = 1f;

		/// <summary>
		/// The spot the viking last stepped on toward the navmesh nearest, and when, so each walk is counted once (see
		/// StepOnToPathEnd)
		/// </summary>
		private Vector3 stepOnTarget;
		private float stepOnAt = -1f;

		/// <summary>
		/// Checks whether a viking the game has stopped at the end of its path steps on to the navmesh nearest the spot
		/// it's walking to - when it stands within the game's stop distance of that point, plus PathEndSlack, not on it
		/// already, at about its height, and the point lies within the walk's reach of the spot, so standing on it counts
		/// the walk there
		/// </summary>
		/// <param name="toEnd">How far the viking stands from the navmesh nearest the spot, seen from above, in
		/// meters</param>
		/// <param name="endRise">How far above or below that point it stands, in meters</param>
		/// <param name="endToTarget">How far that point is from the spot, seen from above, in meters</param>
		/// <param name="reach">How near the spot the walk has to get, in meters</param>
		/// <param name="run">Whether it runs, which the game stops farther from its path's end</param>
		/// <returns>True when it does</returns>
		internal static bool StepsOnToPathEnd(float toEnd, float endRise, float endToTarget, float reach, bool run)
		{
			float stop = (run ? GameStopRun : GameStopWalk);
			return(toEnd > PathEndOn && toEnd <= stop + PathEndSlack && endRise <= PathEndRise && endToTarget <= Mathf.Max(reach, ArriveReach));
		}

		/// <summary>
		/// Steps the viking on toward the navmesh nearest a spot off the navmesh when the game has stopped it at the end
		/// of a path it found there, short of the spot's reach (see StepsOnToPathEnd), counting each walk it does it on
		/// for the totals
		/// </summary>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near the spot the walk has to get, in meters</param>
		/// <param name="run">Whether it runs</param>
		/// <returns>True when it stepped on</returns>
		private bool StepOnToPathEnd(Vector3 target, float reach, bool run)
		{
			float near = Mathf.Max(reach, ArriveReach);
			if ((ai.m_path != null && ai.m_path.Count > 0) || !ai.FoundPath() || Utils.DistanceXZ(transform.position, target) > near + GameStopRun + PathEndSlack)
			{
				return(false);
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 end, target, near, Pathfinding.AgentType.Humanoid))
			{
				return(false);
			}
			if (!StepsOnToPathEnd(Utils.DistanceXZ(transform.position, end), Mathf.Abs(transform.position.y - end.y), Utils.DistanceXZ(end, target), reach, run))
			{
				return(false);
			}
			ai.MoveTowards(end - transform.position, false);
			if (Time.time - stepOnAt > 1f || Vector3.Distance(target, stepOnTarget) > 0.5f)
			{
				TestLog.Count("Walks stepped on to the navmesh nearest the spot, by job", ((job != null) ? LogJobName() : "no job"));
			}
			stepOnTarget = target;
			stepOnAt = Time.time;
			return(true);
		}

		/// <summary>
		/// Walks the viking straight toward a spot, through the doors in its way - running when it asks to, when it's
		/// away from home or on a trip to another village (see AwayFromHome), or when it's climbing a slope, and jogging
		/// at home in the rain (see HurriesInRain) - and resting on the bank before a swim it's too tired for, or giving
		/// up at one too far for it on a job out of the village (see RestBeforeSwim) - and swimming across a harbor whose
		/// bridges there are gone (see StartsAcrossHarbor)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The spot</param>
		/// <param name="reach">How near it has to get</param>
		/// <param name="run">True to run</param>
		/// <returns>True once it's there, or when it gave up, which sets moveFailed</returns>
		private bool GoStraight(float dt, Vector3 target, float reach, bool run)
		{
			if (WaitForPoison(target, out bool poisonGaveUp))
			{
				return(poisonGaveUp);
			}
			if (Sidestepping(target))
			{
				return(false);
			}
			if (RestBeforeSwim(target, out bool swimGaveUp))
			{
				return(swimGaveUp);
			}
			run = (run || AwayFromHome() || (viking != null && viking.Climbing()));
			if (HurriesInRain())
			{
				Hurry();
			}
			// Something in a pen with no whole path to it is walked to by a side of its fence low enough to jump, rather
			// than the nearest spot outside, which on a slope can stand at the foot of a bank below the fence
			long partStart = PerfLog.Start();
			Vector3 wayIn = target;
			bool intoPen = (Utils.DistanceXZ(transform.position, target) > Mathf.Max(reach, ArriveReach) && PenWayIn(target, out wayIn));
			partStart = PerfLog.Next(PerfLog.LifeGroup, "walk straight: pens", partStart);
			if (intoPen)
			{
				return(GoIntoPen(dt, target, wayIn, run));
			}
			bool viaDoor = VikingDoors.Steer(humanoid, target, out Vector3 waypoint, out bool direct, true);
			PerfLog.End(PerfLog.LifeGroup, "walk straight: doors", partStart);
			if (VikingDoors.GivesUpCutOff(humanoid, target, out string loopDoor))
			{
				GiveUpCutOff(target, loopDoor);
				return(true);
			}
			mover = MoverFor(direct ? "straight through a door" : (viaDoor ? "path to a door" : "path"));
			if (direct)
			{
				if (walkLeafUntil >= 0f)
				{
					EndWalkAroundGateLeaf("started through the door");
				}
				walkedThisUpdate = true;
				straightTo = waypoint;
				straightAt = Time.time;
				ai.MoveTowards(waypoint - transform.position, run);
				long directStuckStart = PerfLog.Start();
				bool gaveUp = CheckStuck(target, waypoint);
				AskWayWhenHeldUp(waypoint, target);
				PerfLog.End(PerfLog.LifeGroup, "walk straight: stuck checks", directStuckStart);
				return(gaveUp);
			}
			straightAt = -1f;
			long acrossStart = PerfLog.Start();
			bool swimsAcross = StartsAcrossHarbor(waypoint, (viaDoor ? 0.5f : reach));
			long leafStart = PerfLog.Next(PerfLog.LifeGroup, "walk straight: across a harbor", acrossStart);
			if (swimsAcross)
			{
				return(false);
			}
			bool aroundLeaf = WalkAroundGateLeaf(dt, waypoint);
			long moveStart = PerfLog.Next(PerfLog.LifeGroup, "walk straight: around a gate's leaf", leafStart);
			if (aroundLeaf)
			{
				walkedThisUpdate = true;
				bool heldUp = CheckStuck(target);
				PerfLog.End(PerfLog.LifeGroup, "walk straight: stuck checks", moveStart);
				return(heldUp);
			}
			// MoveTo also stops when it finds no way there, which CheckStuck gives up on once no progress is made
			ai.MoveTo(dt, waypoint, (viaDoor ? 0.5f : reach), run);
			PerfLog.End(PerfLog.LifeGroup, "walk straight: move", moveStart);
			if (!viaDoor && Utils.DistanceXZ(transform.position, target) <= Mathf.Max(reach, ArriveReach))
			{
				ai.StopMoving();
				ResetStuck();
				return(true);
			}
			walkedThisUpdate = true;
			// Waiting its turn at a door isn't being stuck, though it asks whoever stands about in the doorway to make way
			if (viaDoor && VikingDoors.IsWaiting(humanoid))
			{
				ResetStuck();
				stuckRestart = StuckRestart.DoorWait;
				Character standing = VikingDoors.DoorwayBlocker(humanoid);
				if (standing != null && Time.time >= nextAskWay && standing.TryGetComponent(out VillageLife other))
				{
					nextAskWay = Time.time + MakeWayAfter;
					other.MakeWay(transform.position, standing.transform.position - transform.position);
				}
				return(false);
			}
			// The game stops a walk short of where its path ends, which beside a spot off the navmesh can leave the viking
			// out of reach of a spot whose nearest navmesh is within it - so it steps on to that navmesh, while CheckStuck
			// still gives up on a viking held back from it
			if (!viaDoor)
			{
				long stepStart = PerfLog.Start();
				StepOnToPathEnd(target, reach, run);
				PerfLog.End(PerfLog.LifeGroup, "walk straight: step on to path end", stepStart);
			}
			long stuckStart = PerfLog.Start();
			bool stuck = CheckStuck(target);
			AskWayWhenHeldUp(waypoint, target);
			PerfLog.End(PerfLog.LifeGroup, "walk straight: stuck checks", stuckStart);
			return(stuck);
		}

		/// <summary>
		/// Gives up the viking's walk to a spot cut off from where it stands, like one behind a pen's shut gate, once it
		/// has gone back and forth through a door toward it (see VikingDoors.GivesUpCutOff), the way it gives up a walk
		/// it gets nowhere on, so its job moves on rather than sending it through the door again
		/// </summary>
		/// <param name="target">The spot</param>
		/// <param name="door">The door it went back and forth through, for the log</param>
		private void GiveUpCutOff(Vector3 target, string door)
		{
			TestLog.Count("Troubles", "walk given up to a spot cut off from it");
			TestLog.Count("Walks given up for a spot cut off, by job", ((job != null) ? LogJobName() : "no job"));
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Cut off: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") gives up its walk to " + Coords.Of(target, "F1") + ", " + Utils.DistanceXZ(transform.position, target).ToString("F1") + "m off - it went back and forth through " + door + " on its way there, and no path leads there from where it stands, the navmesh around the spot running out within " + PathSearch.CutOffPolygons + " polygons, as behind a shut gate");
			}
			ai.StopMoving();
			moveFailed = true;
			TestLog.Count("Walks given up, by job", LogJobName());
			ResetStuck();
		}

		/// <summary>
		/// Holds the viking back from a spot within PoisonAvoid of poison once it's within PoisonWaitReach of where it
		/// keeps clear of it, standing there until the poison is gone - a cloud lasts moments - and giving up on the spot
		/// after PoisonWaitTime seconds, the way it gives up on a spot it can't reach, so its job moves on
		/// </summary>
		/// <param name="target">Where the viking is walking</param>
		/// <param name="gaveUp">Set to true when it gives up on the spot, which sets moveFailed</param>
		/// <returns>True while it holds back, so it doesn't walk on</returns>
		private bool WaitForPoison(Vector3 target, out bool gaveUp)
		{
			gaveUp = false;
			if (!VillageHazards.NearestPoison(target, PoisonAvoid, out Vector3 poison) || Utils.DistanceXZ(transform.position, poison) > PoisonAvoid + PoisonWaitReach)
			{
				poisonWaitSince = -1f;
				return(false);
			}
			mover = MoverFor("waiting for poison to go");
			ai.StopMoving();
			ResetStuck();
			// A wait broken off for longer than PoisonWaitBreak - for a fight, or a job that doesn't walk - starts over
			if (poisonWaitSince < 0f || Time.time - poisonWaitLast > PoisonWaitBreak)
			{
				poisonWaitSince = Time.time;
			}
			poisonWaitLast = Time.time;
			if (Time.time - poisonWaitSince >= PoisonWaitTime)
			{
				poisonWaitSince = -1f;
				moveFailed = true;
				gaveUp = true;
				TestLog.Count("Walks given up for poison, by job", ((job != null) ? LogJobName() : "village life"));
			}
			return(true);
		}

		/// <summary>
		/// Notes where the viking is walking, and asks the vikings standing about in front of it to make way once it has
		/// got no nearer where it's going for MakeWayAfter seconds, and no more often than that - settling which of the
		/// two steps aside with one in front that's walking into it in turn (see GiveWayHeadOn)
		/// </summary>
		/// <param name="toward">Where it's walking next</param>
		/// <param name="target">Where it's going</param>
		private void AskWayWhenHeldUp(Vector3 toward, Vector3 target)
		{
			walkToward = toward;
			walkTarget = target;
			walkNotedAt = Time.time;
			if (Time.time - stuckSince < MakeWayAfter || Time.time < nextAskWay)
			{
				return;
			}
			nextAskWay = Time.time + MakeWayAfter;
			Vector3 heading = toward - transform.position;
			heading.y = 0f;
			if (heading.sqrMagnitude < 0.01f)
			{
				return;
			}
			heading.Normalize();
			foreach (VillageLife other in All)
			{
				if (other == this || !other.active || !InWayAhead(transform.position, heading, other.transform.position))
				{
					continue;
				}
				if (!other.MakeWay(transform.position, heading))
				{
					GiveWayHeadOn(other, heading);
				}
			}
		}

		/// <summary>
		/// Checks whether a point stands in the way of a viking walking somewhere - ahead of it, within MakeWayReach, and
		/// within MakeWayWidth of its way to either side, seen from above
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="heading">The way it's walking, level and normalized</param>
		/// <param name="point">The point</param>
		/// <returns>True when it does</returns>
		internal static bool InWayAhead(Vector3 from, Vector3 heading, Vector3 point)
		{
			Vector3 offset = point - from;
			offset.y = 0f;
			float ahead = Vector3.Dot(offset, heading);
			return(ahead >= 0f && ahead <= MakeWayReach && Mathf.Abs(heading.x * offset.z - heading.z * offset.x) <= MakeWayWidth);
		}

		/// <summary>
		/// Has one of two busy vikings that hold each other up step aside for the other - the viking in front of this
		/// one walking into it in turn, both held up for MakeWayAfter seconds, as in a narrow room where one leaves the
		/// way the other comes in. Who steps aside is settled by FirstGivesWay, and only the one of the two with the
		/// lower instance ID settles it, so both never step aside at once. Should the one picked find nowhere to step,
		/// the other does, and neither settles another head-on meeting for HeadOnWait seconds after, so they don't take turns
		/// stepping aside for each other. One waiting at a door is left to the door's turns (see VikingDoors.Steer), and
		/// a viking on another client is left to it
		/// </summary>
		/// <param name="other">The viking in front</param>
		/// <param name="heading">The way this one is walking, level and normalized</param>
		private void GiveWayHeadOn(VillageLife other, Vector3 heading)
		{
			if (GetInstanceID() > other.GetInstanceID() || Time.time < nextHeadOn || Time.time < other.nextHeadOn || Time.time < makeWayUntil || Time.time < other.makeWayUntil)
			{
				return;
			}
			if (other.nview == null || !other.nview.IsValid() || !other.nview.IsOwner() || VikingDoors.IsWaiting(other.humanoid))
			{
				return;
			}
			if (Time.time - other.walkNotedAt > HeadOnRecent || Time.time - other.stuckSince < MakeWayAfter)
			{
				return;
			}
			Vector3 otherHeading = other.walkToward - other.transform.position;
			otherHeading.y = 0f;
			if (otherHeading.sqrMagnitude < 0.01f)
			{
				return;
			}
			otherHeading.Normalize();
			if (!InWayAhead(other.transform.position, otherHeading, transform.position))
			{
				return;
			}
			bool crossing = VikingDoors.IsCrossing(humanoid);
			bool otherCrossing = VikingDoors.IsCrossing(other.humanoid);
			bool leaving = LeavingRoom(transform.position, walkTarget);
			bool otherLeaving = LeavingRoom(other.transform.position, other.walkTarget);
			bool thisGives = FirstGivesWay(crossing, leaving, GetInstanceID(), otherCrossing, otherLeaving, other.GetInstanceID());
			VillageLife giver = (thisGives ? this : other);
			VillageLife keeper = (thisGives ? other : this);
			if (!giver.MakeWay(keeper.transform.position, (thisGives ? otherHeading : heading), true))
			{
				VillageLife swap = giver;
				giver = keeper;
				keeper = swap;
				if (!giver.MakeWay(keeper.transform.position, (thisGives ? heading : otherHeading), true))
				{
					return;
				}
			}
			nextHeadOn = Time.time + HeadOnWait;
			other.nextHeadOn = nextHeadOn;
			TestLog.Count("Stepped aside for a viking met head-on, by job", giver.LogJobName());
			if (TestLog.On || Player.m_debugMode)
			{
				bool giverCrossing = (giver == this ? crossing : otherCrossing);
				bool keeperCrossing = (giver == this ? otherCrossing : crossing);
				bool giverLeaving = (giver == this ? leaving : otherLeaving);
				bool keeperLeaving = (giver == this ? otherLeaving : leaving);
				string why = ((giverCrossing != keeperCrossing) ? "the other is crossing a doorway" : ((giverLeaving != keeperLeaving) ? (giverLeaving ? "it's on its way out of its room" : "the other is on its way out of its room") : "neither is crossing a doorway or leaving a room before the other"));
				Plugin.Log.LogInfo("Head-on: " + TestLog.Name(giver.humanoid, "F1") + " (" + giver.LogJobName() + ") steps aside to " + Coords.Of(giver.makeWaySpot, "F1") + " for " + TestLog.Name(keeper.humanoid, "F1") + " (" + keeper.LogJobName() + "), the two holding each other up - " + why);
			}
		}

		/// <summary>
		/// Works out which of two busy vikings holding each other up steps aside (see GiveWayHeadOn) - never one
		/// crossing a doorway, which holds the doorway until it's through, when the other isn't, then the one on its way
		/// out of its room, which is done there, when the other isn't, then the one with the lower instance ID. Asked the
		/// other way around it gives the other answer, so exactly one of the two steps aside
		/// </summary>
		/// <param name="firstCrossing">Whether the first is crossing a doorway</param>
		/// <param name="firstLeaving">Whether the first is on its way out of the room it's in</param>
		/// <param name="firstId">The first's instance ID</param>
		/// <param name="secondCrossing">Whether the second is crossing a doorway</param>
		/// <param name="secondLeaving">Whether the second is on its way out of the room it's in</param>
		/// <param name="secondId">The second's instance ID</param>
		/// <returns>True when the first steps aside, false when the second does</returns>
		internal static bool FirstGivesWay(bool firstCrossing, bool firstLeaving, int firstId, bool secondCrossing, bool secondLeaving, int secondId)
		{
			if (firstCrossing != secondCrossing)
			{
				return(secondCrossing);
			}
			if (firstLeaving != secondLeaving)
			{
				return(firstLeaving);
			}
			return(firstId < secondId);
		}

		/// <summary>
		/// Checks whether a viking is on its way out of the room it's in - standing in a house's room, with where it's
		/// going in none of the rooms it's in (see VikingDoors.InOneRoom)
		/// </summary>
		/// <param name="position">Where it stands</param>
		/// <param name="target">Where it's going</param>
		/// <returns>True when it is</returns>
		private static bool LeavingRoom(Vector3 position, Vector3 target)
		{
			return(VikingDoors.InOneRoom(position, position) && !VikingDoors.InOneRoom(position, target));
		}

		/// <summary>
		/// Has the viking step aside for another walking past, when it's only standing about, strolling, talking,
		/// petting an animal or standing in the ring at the fire, or whatever it's doing when the two walked into each
		/// other head-on (see GiveWayHeadOn) - out to the side of the other's way, to the side it's on already, onto
		/// open ground FlameClear clear of any flames. Met head-on, it doesn't step aside while crossing a doorway, and
		/// only to a spot in its room or in sight of it, never one past a wall that it would have to go round by a door
		/// to get to
		/// </summary>
		/// <param name="from">Where the other viking is</param>
		/// <param name="heading">The way the other is walking</param>
		/// <param name="headOn">True when the two walked into each other head-on</param>
		/// <returns>True when it steps aside</returns>
		public bool MakeWay(Vector3 from, Vector3 heading, bool headOn = false)
		{
			if (!active || attachPoint != null || ai.GetTargetCreature() != null || Time.time < makeWayUntil)
			{
				return(false);
			}
			bool idle = (job is IdleJob || job is StrollJob || job is TalkJob || job is PetJob || (job is GatherJob gather && !gather.Sitting()));
			if (!idle && !headOn)
			{
				return(false);
			}
			if (headOn && VikingDoors.IsCrossing(humanoid))
			{
				return(false);
			}
			heading.y = 0f;
			if (heading.sqrMagnitude < 0.01f)
			{
				return(false);
			}
			heading.Normalize();
			Vector3 offset = transform.position - from;
			Vector3 side = new Vector3(-heading.z, 0f, heading.x);
			if (Vector3.Dot(offset, side) < 0f)
			{
				side = -side;
			}
			// To its own side of the other's way first, then the other side, then on ahead out of the way
			Vector3[] tries = new[] { transform.position + side * MakeWayStep, transform.position - side * MakeWayStep, transform.position + heading * MakeWayStep * 1.5f };
			Vector3 center = humanoid.GetCenterPoint() - transform.position;
			float flameRadius = FireSafety.Body(humanoid) + FlameClear;
			foreach (Vector3 point in tries)
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 spot, point, 1f, Pathfinding.AgentType.Humanoid) || Utils.DistanceXZ(spot, from) <= Utils.DistanceXZ(transform.position, from) - 0.5f)
				{
					continue;
				}
				// The navmesh runs right up to a bonfire's flames, nearer than a viking keeps clear of them (see
				// UpdateFlames), so a spot there would have it run straight out again
				if (FireSafety.FlamesNear(spot + center, flameRadius, out Vector3 _, out float _))
				{
					continue;
				}
				if (headOn && !VikingDoors.Together(transform.position, spot))
				{
					continue;
				}
				makeWaySpot = spot;
				makeWayUntil = Time.time + MakeWayTime;
				makeWayHeadOn = headOn;
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Walks the viking aside while it's making way for another (see MakeWay), putting its job off. Stepping aside
		/// for one met head-on is only a pause in its own walk, so it walks straight to the spot rather than through Go,
		/// whose checks of how it's getting on would start that walk's over (see WalkProgress) - MakeWayTime is the
		/// most it takes, well within the WalkProgress.Gap a walk can go unnoted
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's stepping aside, so the AI's own update is skipped</returns>
		private bool UpdateMakeWay(float dt)
		{
			if (Time.time >= makeWayUntil)
			{
				return(false);
			}
			if (makeWayHeadOn)
			{
				mover = "stepping aside for a viking met head-on";
				if (Utils.DistanceXZ(transform.position, makeWaySpot) <= 0.4f)
				{
					makeWayUntil = 0f;
					ai.StopMoving();
					return(false);
				}
				walkedThisUpdate = true;
				ai.MoveTo(dt, makeWaySpot, 0.4f, false);
				return(true);
			}
			if (Go(dt, makeWaySpot, 0.4f, false))
			{
				makeWayUntil = 0f;
				moveFailed = false;
				ai.StopMoving();
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Notes whether the viking is getting anywhere on its way to a spot - nearer it, or at least moving, since the
		/// way can lead away from the spot first, like around a house to its door - jumping down off a stone fence it
		/// stands on top of (see JumpOffFence), walking out from under a deck its path starts on (see
		/// WalkOutFromUnder), stepping aside off something it's wedged against (see TrySidestep), stepping out of a
		/// pocket between furniture and a wall (see StepOutOfPocket), climbing down off furniture it's stuck on top of
		/// (see ClimbOffFurniture), jumping out of a cart it stands in (see JumpOutOfCart) or climbing down a ladder it's
		/// held up at the head of (see ClimbDownLadder), then jumping whatever low thing is in its way, or
		/// up onto, down off or across a ledge (see TryLedgeJump), writing to the log what holds it up by a ladder (see LogLadderStuck), when it has stood
		/// still for HopAfter seconds and there's no way around - writing to the log why it doesn't
		/// jump, once a walk (see LogHopRefused) - and giving up when it has for StuckTime seconds, or when it has paced
		/// about one spot for WalkProgress.GiveUpAfter seconds without getting any nearer (see WalkProgress). A walk
		/// following a spot that moves, like a Farmer a guard keeps by, counts as held up while the spot moves on without
		/// it (see StuckSpotMoved)
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <returns>True when it gave up</returns>
		private bool CheckStuck(Vector3 target)
		{
			return(CheckStuck(target, target));
		}

		/// <summary>
		/// Notes whether the viking is getting anywhere on its way to a spot (see CheckStuck), jumping toward a point of
		/// its way other than the spot - as through a doorway it's walking straight through, whose sill can stand too high
		/// to step up, where the spot itself lies off to the side
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <param name="hopToward">Where it looks for something to jump, and jumps toward</param>
		/// <returns>True when it gave up</returns>
		private bool CheckStuck(Vector3 target, Vector3 hopToward)
		{
			return(CheckStuck(target, hopToward, false));
		}

		/// <summary>
		/// Notes whether the viking is getting anywhere on its way to a spot (see CheckStuck), measuring how near it gets
		/// and how far it moves across the ground, or for one climbing toward a spot above it, in 3D, so the height it
		/// gains counts (see WalkDistance)
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <param name="hopToward">Where it looks for something to jump, and jumps toward</param>
		/// <param name="climbing">True for a viking climbing toward a spot above it (see GoUp)</param>
		/// <returns>True when it gave up</returns>
		private bool CheckStuck(Vector3 target, Vector3 hopToward, bool climbing)
		{
			// A walk paused for a fight or other work, like a Baker's meal while it tends the ovens, starts its count over
			// from where the viking stands, rather than counting the pause as time held up
			float now = Time.time;
			float sinceChecked = now - stuckCheckedAt;
			bool paused = WalkPaused(stuckCheckedAt, now);
			stuckCheckedAt = now;
			if (paused)
			{
				ResetStuck();
				stuckRestart = StuckRestart.Paused;
				stuckRestartBy = sinceChecked;
			}
			float distance = WalkDistance(transform.position, target, climbing);
			bool follows = (tickingJob && job != null && job.FollowsMovingSpot());
			if (walkProgress.Note(transform.position, target, distance, Time.time, follows))
			{
				TestLog.Count("Troubles", "walk given up pacing about one spot");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Pacing: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") gives up its walk to " + Coords.Of(target, "F1") + ", " + distance.ToString("F1") + "m off - it has kept within " + WalkProgress.Reach.ToString("F0") + "m of " + Coords.Of(walkProgress.From, "F1") + " for " + (Time.time - walkProgress.Since).ToString("F0") + "s, never " + WalkProgress.Nearer.ToString("F1") + "m nearer than the " + walkProgress.Best.ToString("F1") + "m it was then, moved by " + mover);
				}
				ai.StopMoving();
				moveFailed = true;
				TestLog.Count("Walks given up, by job", LogJobName());
				ResetStuck();
				return(true);
			}
			float targetMoved = Vector3.Distance(target, stuckTarget);
			bool spotMoved = StuckSpotMoved(targetMoved, float.IsInfinity(stuckTarget.x), follows);
			if (spotMoved)
			{
				hops = 0;
				hopRefusedLogged = false;
			}
			float movedBy = WalkDistance(transform.position, stuckFrom, climbing);
			bool moved = (movedBy >= StuckMove);
			if (spotMoved || distance < stuckBest - 0.5f || moved)
			{
				NoteStuckRestart((spotMoved ? targetMoved : 0f), distance, movedBy, moved);
				stuckTarget = target;
				stuckBest = distance;
				stuckFrom = transform.position;
				stuckSince = Time.time;
				fenceDownTried = false;
				doorTried = false;
				underDeckTried = false;
				sidestepTried = false;
				pocketTried = false;
				furnitureTried = false;
				cartTried = false;
				ladderDownTried = false;
				return(false);
			}
			// Held up by a ladder, on its way up it or down, what holds it there is written to the log once a hold-up
			LogLadderStuck(target, climbing);
			// On top of a stone fence, it jumps down before it tries a gate beside it, which it can't go through from up
			// there
			if (!fenceDownTried && !climbing && Time.time - stuckSince >= HopAfter)
			{
				fenceDownTried = true;
				if (JumpOffFence(target))
				{
					stuckSince = Time.time;
					stuckRestart = StuckRestart.TriedWayOut;
					return(false);
				}
			}
			// A door beside it, standing open across its way or shut in front of it, is opened or closed once before it
			// tries jumping anything
			if (!doorTried && Time.time - stuckSince >= HopAfter && VikingDoors.Unstick(humanoid))
			{
				doorTried = true;
				stuckSince = Time.time;
				stuckRestart = StuckRestart.TriedWayOut;
				return(false);
			}
			// Under a deck its path starts on, it walks out from under it, which finds its path afresh from there
			if (!underDeckTried && !climbing && Time.time - stuckSince >= HopAfter)
			{
				underDeckTried = true;
				if (WalkOutFromUnder(target))
				{
					stuckSince = Time.time;
					stuckRestart = StuckRestart.TriedWayOut;
					return(false);
				}
			}
			// Wedged against something it cut the corner of, it steps aside onto clear floor once before it tries jumping
			if (!sidestepTried && Time.time - stuckSince >= HopAfter && TrySidestep(target, climbing))
			{
				stuckSince = Time.time;
				stuckRestart = StuckRestart.TriedWayOut;
				return(false);
			}
			// Caught between furniture and a wall its path starts past, it steps back onto the room's floor, which starts its
			// walk over from there
			if (!pocketTried && !climbing && Time.time - stuckSince >= HopAfter)
			{
				pocketTried = true;
				if (StepOutOfPocket(target))
				{
					return(false);
				}
			}
			// On top of furniture with no way from there to the open ground, it climbs down to the floor beside it, which
			// starts its walk over from there
			if (!furnitureTried && Time.time - stuckSince >= HopAfter)
			{
				furnitureTried = true;
				if (ClimbOffFurniture())
				{
					return(false);
				}
			}
			// Standing in a cart's bed, whose sides hold it in where the navmesh under the cart has a way out, it jumps out
			// over a side - and looks again once it lands, in case it landed back in the bed
			if (!cartTried && Time.time - stuckSince >= HopAfter)
			{
				if (JumpOutOfCart(hopToward))
				{
					stuckSince = Time.time;
					stuckRestart = StuckRestart.TriedWayOut;
					return(false);
				}
				cartTried = true;
			}
			// At the head of a ladder its path goes down, it climbs down to the ladder's foot, which starts its walk over
			// from there
			if (!ladderDownTried && !climbing && Time.time - stuckSince >= HopAfter)
			{
				ladderDownTried = true;
				if (ClimbDownLadder())
				{
					return(false);
				}
			}
			if (Time.time - stuckSince >= HopAfter && hops < HopsMax && Time.time >= nextHopTry)
			{
				if (TryHop(hopToward, false) || (!climbing && TryLedgeJump(target)))
				{
					hops++;
					stuckSince = Time.time;
					stuckRestart = StuckRestart.TriedWayOut;
					return(false);
				}
				nextHopTry = Time.time + HopRetry;
				// Why it doesn't jump is written once for each walk it's held up on
				if (!hopRefusedLogged)
				{
					hopRefusedLogged = true;
					LogHopRefused(hopToward, true);
				}
			}
			if (Time.time - stuckSince < StuckTime)
			{
				return(false);
			}
			ai.StopMoving();
			moveFailed = true;
			TestLog.Count("Walks given up, by job", LogJobName());
			ResetStuck();
			return(true);
		}

		/// <summary>
		/// Checks whether the viking's walk was paused since it was last checked for getting anywhere (see CheckStuck) -
		/// unchecked for more than WalkProgress.Gap seconds, as while it fought or did other work, which checks it every
		/// update while it walks
		/// </summary>
		/// <param name="lastChecked">When it was last checked, in seconds, or below 0 before its first walk</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it was paused</returns>
		internal static bool WalkPaused(float lastChecked, float now)
		{
			return(lastChecked >= 0f && now - lastChecked > WalkProgress.Gap);
		}

		/// <summary>
		/// Measures how far apart two points are for CheckStuck - across the ground for a walk, whose way can climb and
		/// drop with the ground, or in 3D for a viking climbing toward a spot above it, which it can stand right under
		/// </summary>
		/// <param name="from">One point, like where the viking stands</param>
		/// <param name="to">The other, like where it's going</param>
		/// <param name="climbing">True to measure in 3D</param>
		/// <returns>The distance, in meters</returns>
		internal static float WalkDistance(Vector3 from, Vector3 to, bool climbing)
		{
			return(climbing ? Vector3.Distance(from, to) : Utils.DistanceXZ(from, to));
		}

		/// <summary>
		/// Checks whether the spot a viking walks to counts as another, starting its count toward giving up its walk over
		/// (see CheckStuck) - its first spot, or one moved more than 0.5m, but for a walk following a moving spot, like a
		/// Farmer it guards, only its first, so it counts as held up while the spot moves on without it
		/// </summary>
		/// <param name="moved">How far the spot moved since the count last started over, in meters</param>
		/// <param name="first">Whether the walk has no spot noted yet</param>
		/// <param name="followsMoving">Whether the walk follows a moving spot (see Job.FollowsMovingSpot)</param>
		/// <returns>True when it does</returns>
		internal static bool StuckSpotMoved(float moved, bool first, bool followsMoving)
		{
			return(first || (!followsMoving && moved > 0.5f));
		}

		/// <summary>
		/// Forgets how near the viking got to where it was walking
		/// </summary>
		private void ResetStuck()
		{
			stuckTarget = Vector3.positiveInfinity;
			stuckBest = float.MaxValue;
			stuckFrom = transform.position;
			stuckSince = Time.time;
			stuckRestart = StuckRestart.WalkStarted;
			hops = 0;
			fenceDownTried = false;
			doorTried = false;
			underDeckTried = false;
			sidestepTried = false;
			pocketTried = false;
			furnitureTried = false;
			cartTried = false;
			ladderDownTried = false;
			sidestepUntil = -1f;
			hopRefusedLogged = false;
			nextHopTry = 0f;
			walkProgress.Reset();
		}

		/// <summary>
		/// Why the viking's count toward giving up its walk last started over (see CheckStuck) - a new walk or one
		/// forgotten, waiting its turn at a door, the spot it walks to moving, getting nearer it, moving off, or a door,
		/// sidestep or jump it tried to get out
		/// </summary>
		private enum StuckRestart
		{
			WalkStarted,
			DoorWait,
			SpotMoved,
			GotNearer,
			Moved,
			TriedWayOut,
			Paused
		}

		/// <summary>
		/// How long the viking tries to walk somewhere without getting anywhere before the log says what holds it up and
		/// why it hasn't given up its walk (see LogIfHeld), in seconds
		/// </summary>
		private const float HeldLogTime = 30f;

		/// <summary>
		/// Notes why the viking's count toward giving up its walk starts over (see CheckStuck), leaving the reason
		/// ResetStuck, a door wait or a paused walk gave when the walk was forgotten
		/// </summary>
		/// <param name="targetMoved">How far the spot it walks to moved, in meters</param>
		/// <param name="distance">How far it is from the spot, in meters</param>
		/// <param name="movedBy">How far it moved since the count last started over, in meters</param>
		/// <param name="moved">Whether that's far enough to count</param>
		private void NoteStuckRestart(float targetMoved, float distance, float movedBy, bool moved)
		{
			if (float.IsInfinity(stuckTarget.x))
			{
				// A pause keeps how long it lasted, which CheckStuck noted as it forgot the walk
				if (stuckRestart != StuckRestart.Paused)
				{
					stuckRestartBy = 0f;
				}
				return;
			}
			if (targetMoved > 0.5f)
			{
				stuckRestart = StuckRestart.SpotMoved;
				stuckRestartBy = targetMoved;
			}
			else if (distance < stuckBest - 0.5f)
			{
				stuckRestart = StuckRestart.GotNearer;
				stuckRestartBy = stuckBest - distance;
			}
			else if (moved)
			{
				stuckRestart = StuckRestart.Moved;
				stuckRestartBy = movedBy;
			}
		}

		/// <summary>
		/// Describes for the log why the viking's count toward giving up its walk last started over
		/// </summary>
		/// <returns>The words, like "the spot it walks to moved 0.7m"</returns>
		private string StuckRestartNote()
		{
			switch (stuckRestart)
			{
				case StuckRestart.DoorWait:
					return("waiting its turn at a door");
				case StuckRestart.SpotMoved:
					return("the spot it walks to moved " + stuckRestartBy.ToString("F1") + "m");
				case StuckRestart.GotNearer:
					return("it got " + stuckRestartBy.ToString("F1") + "m nearer");
				case StuckRestart.Moved:
					return("it moved " + stuckRestartBy.ToString("F1") + "m");
				case StuckRestart.TriedWayOut:
					return("it tried a door, a sidestep or a jump to get out");
				case StuckRestart.Paused:
					return("its walk paused for " + stuckRestartBy.ToString("F0") + "s");
				default:
					return("its walk started over");
			}
		}

		/// <summary>
		/// Writes to the log once, as the viking's tries at walking somewhere without getting anywhere reach HeldLogTime
		/// seconds (see FreeIfTrapped), what holds it - where it stands and walks to, what moves it, the corner of its
		/// path ahead, in a city its way along the roads (see DescribeRoad), how long since its count toward giving up the
		/// walk last started over and why (see CheckStuck), and how long its pacing has been followed (see WalkProgress) -
		/// so a walk that neither gives up nor gets anywhere
		/// can be told apart from one waiting at a door or chasing a spot that keeps moving. Counted by why the count
		/// last started over
		/// </summary>
		/// <param name="before">How long it had tried before this update, in seconds</param>
		private void LogIfHeld(float before)
		{
			if (!(TestLog.On || Player.m_debugMode) || before >= HeldLogTime || walkingStill < HeldLogTime)
			{
				return;
			}
			string why = StuckRestartNote();
			TestLog.Count("Walks held up for " + HeldLogTime.ToString("F0") + "s, by why they weren't given up", stuckRestart.ToString());
			string target = (float.IsInfinity(stuckTarget.x) ? "nowhere noted" : Coords.Of(stuckTarget, "F1") + ", " + WalkDistance(transform.position, stuckTarget, false).ToString("F1") + "m off");
			string corner = ((ai.m_path != null && ai.m_path.Count > 0) ? Coords.Of(ai.m_path[0], "F1") + ", " + Utils.DistanceXZ(transform.position, ai.m_path[0]).ToString("F2") + "m off, " + ai.m_path.Count + " corners left" : "none");
			string pacing = ((walkProgress.Since > 0f) ? (Time.time - walkProgress.Since).ToString("F0") + "s, giving up at " + WalkProgress.GiveUpAfter.ToString("F0") + "s" : "not followed");
			string road = ((village != null && village.IsCity()) ? ", " + DescribeRoad() : "");
			Plugin.Log.LogInfo("Held: " + LogName() + " (" + ((job != null) ? job.Describe() : "no job") + ") has tried to walk for " + HeldLogTime.ToString("F0") + "s without getting anywhere, within " + StillReach.ToString("F0") + "m of " + Coords.Of(stillAt, "F1") + " - on its way to " + target + ", moved by " + mover + ", its path's next corner " + corner + road + " - its count toward giving up started over " + (Time.time - stuckSince).ToString("F0") + "s ago, as " + why + ", giving up at " + StuckTime.ToString("F0") + "s, its pacing followed for " + pacing + ", freed at " + FreeAfter.ToString("F0") + "s");
		}

		/// <summary>
		/// Writes to the log why a viking that tried to walk for FreeAfter seconds without getting anywhere isn't freed
		/// (see FreeIfTrapped), counting each why
		/// </summary>
		/// <param name="why">Why it isn't freed</param>
		private void LogNotFreed(string why)
		{
			TestLog.Count("Not freed after walking without getting anywhere, by why", why);
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Not freed: " + LogName() + " (" + ((job != null) ? job.Describe() : "no job") + ") tried to walk for " + FreeAfter.ToString("F0") + "s without getting anywhere, moved by " + mover + ", but isn't freed - " + why);
			}
		}
	}
}
