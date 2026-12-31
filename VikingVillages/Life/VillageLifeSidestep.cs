using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Stepping aside off something built a viking is wedged against on its walk, like a chair whose corner it cut, onto
	/// floor with a straight way on to its path's next corner, or else sliding round it toward its way on (see Sidesteps)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Whether the viking has checked for being wedged since it last got anywhere (see CheckStuck), so it checks once
		/// each time it's held up, and a step that didn't free it doesn't hold off its jump or giving up
		/// </summary>
		private bool sidestepTried;

		/// <summary>
		/// Where the viking is stepping aside to, the spot its walk was going to, and when it stops trying to get there,
		/// or below 0 while it isn't stepping aside
		/// </summary>
		private Vector3 sidestepTo;
		private Vector3 sidestepFor;
		private float sidestepUntil = -1f;

		/// <summary>
		/// Whether the viking's step aside slides it round what it's pressed against (see SlideSpot), so its path is found
		/// afresh from where it gets to rather than taking it back to the corner it was pressed toward
		/// </summary>
		private bool sidestepSlid;

		/// <summary>
		/// Whether the viking's step aside takes it out from under a deck (see WalkOutFromUnder), which it finishes even
		/// while the spot it's walking to moves, as when it follows someone
		/// </summary>
		private bool sidestepOut;

		/// <summary>
		/// How far from each spot around the viking the navmesh is looked for, in meters, and how far above or below
		/// where it stands that can be, so it doesn't step onto another floor or off a ledge
		/// </summary>
		private const float SidestepSnap = 0.3f;
		private const float SidestepRise = 0.3f;

		/// <summary>
		/// How wide a viking's body is taken to be, from its middle, when checking it has room at a spot, in meters -
		/// a little narrower than the navmesh keeps from what's built (0.4m), so floor the navmesh covers counts
		/// </summary>
		private const float SidestepBody = 0.35f;

		/// <summary>
		/// How long a viking keeps stepping aside before it walks on anyway, in seconds, and how near the spot it has to
		/// get, in meters
		/// </summary>
		private const float SidestepTime = 1.5f;
		private const float SidestepArrive = 0.15f;

		/// <summary>
		/// How far above and below a path's corner the floor under it is looked for, and how much room over it a body
		/// needs to stand there - a viking's height, a little over the navmesh's humanoid height - in meters (see
		/// CornerNote)
		/// </summary>
		private const float CornerAbove = 0.5f;
		private const float CornerBelow = 0.5f;
		private const float CornerHeadroom = LowEaves.BodyHeight;

		/// <summary>
		/// Looks for somewhere to step aside to when the viking, held up on its walk along its AI's path, is wedged
		/// against something (see Sidesteps.Wedged) - the spot around it on its navmesh, on the floor it stands on, that
		/// it has room to walk straight to and stand at and has a straight way on to the path's next corner over the
		/// navmesh, nearest that corner (see Sidesteps.Pick). With none, it slides round what its body is pressed against
		/// toward its way on (see SlideSpot), as a corner the navmesh puts right at a piece, like a chair's back, has no
		/// straight way to it from anywhere. It starts the viking stepping there (see Sidestepping) and writes to the log
		/// what it found. It checks once each time it's held up. A viking climbing toward a spot up top goes by its
		/// climbing path (see ClimbToward), except on a ladder's rungs or hopping over them, whose path is searched from
		/// the run's end
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <param name="climbing">True when it climbs its own path toward the spot</param>
		/// <returns>True when it steps aside</returns>
		private bool TrySidestep(Vector3 target, bool climbing)
		{
			sidestepTried = true;
			List<Vector3> path = (climbing ? (climbFound ? climbPath : null) : ((ai != null) ? ai.m_path : null));
			// Walking straight through a doorway leaves its AI's path as it was, and over a ladder's rungs its climbing path
			// starts at the run's end, so either way the path's corner is no way on from where it stands
			bool offPath = (climbing ? climbOnLadder : straightAt >= 0f);
			if (ai == null || path == null || path.Count == 0 || offPath || !humanoid.IsOnGround())
			{
				return(false);
			}
			Vector3 from = transform.position;
			Vector3 corner = path[0];
			if (!Sidesteps.Wedged(PathCorners.LeavesNavmesh(ai, from, corner, out float along), along))
			{
				return(false);
			}
			EnsureHopMask();
			List<Vector3> clear = new List<Vector3>();
			int offNavmesh = 0;
			int otherFloor = 0;
			int noRoom = 0;
			int noWay = 0;
			Vector3 noWaySpot = from;
			float noWayToCorner = float.MaxValue;
			float noWayLeaves = 0f;
			foreach (Vector3 spot in Sidesteps.Ring(from))
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 snapped, spot, SidestepSnap, ai.m_pathAgentType))
				{
					offNavmesh++;
				}
				else if (Mathf.Abs(snapped.y - from.y) > SidestepRise)
				{
					otherFloor++;
				}
				else if (!RoomToStep(from, snapped))
				{
					noRoom++;
				}
				else if (PathCorners.LeavesNavmesh(ai, snapped, corner, out float leaves))
				{
					noWay++;
					float toCorner = Utils.DistanceXZ(snapped, corner);
					if (toCorner < noWayToCorner)
					{
						noWayToCorner = toCorner;
						noWaySpot = snapped;
						noWayLeaves = leaves;
					}
				}
				else
				{
					clear.Add(snapped);
				}
			}
			bool found = Sidesteps.Pick(from, corner, clear, out Vector3 step);
			bool slid = false;
			Collider pressed = null;
			Vector3 contact = from;
			if (!found && PressedAgainst(out pressed, out contact))
			{
				slid = SlideSpot(from, contact, target, path, out step);
			}
			TestLog.Count("Troubles", (found ? "stepped aside off something holding it up" : (slid ? "slid round something it was pressed against" : "held up against something with nowhere to step aside to")));
			if (TestLog.On || Player.m_debugMode)
			{
				Vector3 way = corner - from;
				way.y = 0f;
				string against = ((way.sqrMagnitude > 0.0001f) ? ", against " + FirstInFront(KneeProbeHeight, way.normalized) : "");
				string outcome;
				if (found)
				{
					outcome = "steps to " + Coords.Of(step, "F1") + ", " + Utils.DistanceXZ(from, step).ToString("F1") + "m off, first";
				}
				else
				{
					string nearestNoWay = ((noWay > 0) ? " (the nearest the corner at " + Coords.Of(noWaySpot, "F1") + ", its way leaving the navmesh " + noWayLeaves.ToString("F1") + "m on)" : "");
					outcome = "finds nowhere clear to step to among the " + Sidesteps.Reaches.Length * Sidesteps.Sides + " spots around it - " + offNavmesh + " off the navmesh, " + otherFloor + " on another floor, " + noRoom + " without room, " + noWay + " with no straight way to the corner" + nearestNoWay + " - ";
					if (pressed == null)
					{
						outcome += "and nothing it can tell pressing against it to slide round";
					}
					else
					{
						string piece = "the " + ColliderName(pressed) + " it's pressed against at " + Coords.Of(contact, "F1") + ", the corner " + Utils.DistanceXZ(corner, contact).ToString("F2") + "m from it";
						outcome += (slid ? "and slides round " + piece + ", to " + Coords.Of(step, "F1") + ", " + Utils.DistanceXZ(from, step).ToString("F1") + "m off" : "and has no room to slide round " + piece);
					}
					outcome += FreshPathNote(corner);
				}
				Plugin.Log.LogInfo("Sidestep: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") held up for " + (Time.time - stuckSince).ToString("F0") + "s on its way to " + Coords.Of(target, "F1") + ", its way to its " + (climbing ? "climbing " : "") + "path's corner at " + Coords.Of(corner, "F1") + " leaving the navmesh " + along.ToString("F1") + "m on" + against + ", the corner " + CornerNote(corner) + ", " + outcome);
			}
			if (!found && !slid)
			{
				return(false);
			}
			sidestepTo = step;
			sidestepFor = target;
			sidestepUntil = Time.time + SidestepTime;
			sidestepSlid = slid;
			sidestepOut = false;
			return(true);
		}

		/// <summary>
		/// How near the next corner of a path found afresh has to be to the one a wedged viking keeps to count as the
		/// same, in meters (see FreshPathNote)
		/// </summary>
		private const float SameCornerReach = 0.5f;

		/// <summary>
		/// The corners of the path a wedged viking with nowhere to step is found afresh, reused from one to the next
		/// </summary>
		private static readonly List<Vector3> freshPath = new List<Vector3>();

		/// <summary>
		/// Describes for the log, for a wedged viking with nowhere to step, how old the path it keeps is, and a path found
		/// afresh from where it stands to where its last path search went - where the game puts its start on the navmesh,
		/// what stands between the viking and that start, and the path's next corner against the one it keeps - counting
		/// those whose fresh path goes the same way. A kept path the game found before the viking was pushed or walked
		/// where it is, which it keeps for the same spot for up to 5 seconds, finds a fresh path with another next corner,
		/// while one found from here whose start the game put on navmesh the viking can't walk straight to, like past a
		/// wall, finds the same corner with that wall between it and the start
		/// </summary>
		/// <param name="corner">The next corner of the path it keeps</param>
		/// <returns>The words, like "; its path found 2.1s ago, one found afresh from here starting at the navmesh at
		/// (...), 0.8m off, with the stone_wall_4x2 at (...), 0.5m off, between, its next corner at (...), 0.0m from the
		/// one it keeps"</returns>
		private string FreshPathNote(Vector3 corner)
		{
			string note = "; its path found " + (Time.time - ai.m_lastFindPathTime).ToString("F1") + "s ago";
			if (Pathfinding.instance == null)
			{
				return(note);
			}
			freshPath.Clear();
			long timed = PerfLog.Start();
			bool foundPath = Pathfinding.instance.GetPath(transform.position, ai.m_lastFindPathTarget, freshPath, ai.m_pathAgentType);
			PerfLog.End(PerfLog.GameGroup, "path search for a wedged viking's log line", timed);
			if (!foundPath || freshPath.Count == 0)
			{
				TestLog.Count("Vikings held up with nowhere to step aside, by a path found afresh", "none found");
				return(note + ", with no path found afresh from here to " + Coords.Of(ai.m_lastFindPathTarget, "F1"));
			}
			Vector3 start = freshPath[0];
			Vector3 next = ((freshPath.Count > 1) ? freshPath[1] : start);
			Vector3 toStart = start - transform.position;
			toStart.y = 0f;
			float startOff = toStart.magnitude;
			string between = ((startOff > 0.01f) ? ", with " + FirstAlong(KneeProbeHeight, toStart / startOff, startOff) + " between" : "");
			float apart = Utils.DistanceXZ(next, corner);
			TestLog.Count("Vikings held up with nowhere to step aside, by a path found afresh", ((apart <= SameCornerReach) ? "the same next corner" : "another next corner"));
			return(note + ", one found afresh from here starting at the navmesh at " + Coords.Of(start, "F1") + ", " + startOff.ToString("F1") + "m off" + between + ", its next corner at " + Coords.Of(next, "F1") + ", " + apart.ToString("F1") + "m from the one it keeps");
		}

		/// <summary>
		/// Names what's under and over a path's corner a viking is held up short of, for the log, and counts the corners by
		/// whether a piece over them leaves a body room to stand - which tells a navmesh running under something low,
		/// like a stair's underside, from one running onto a piece from its side or up to a thin piece's edge
		/// </summary>
		/// <param name="corner">The path's corner</param>
		/// <returns>The words, like "on the wood_floor at (...), 0.0m below it, the wood_stair at (...) 0.8m over the
		/// corner"</returns>
		private string CornerNote(Vector3 corner)
		{
			string under;
			if (Physics.Raycast(corner + Vector3.up * CornerAbove, Vector3.down, out RaycastHit hit, CornerAbove + CornerBelow, hopMask, QueryTriggerInteraction.Ignore))
			{
				under = "on the " + ColliderName(hit.collider) + " at " + Coords.Of(hit.point, "F1") + ", " + (corner.y - hit.point.y).ToString("F1") + "m below it";
			}
			else
			{
				under = "over nothing within " + CornerBelow.ToString("F1") + "m";
			}
			bool low = Physics.Raycast(corner + Vector3.up * HeadroomFrom, Vector3.up, CornerHeadroom - HeadroomFrom, hopMask, QueryTriggerInteraction.Ignore);
			TestLog.Count("Path corners vikings were held up short of, by the room over them", (low ? "a piece lower than a body over it" : "room for a body over it"));
			return(under + ", " + OverheadNote(corner, HeadroomFrom, "the corner"));
		}

		/// <summary>
		/// Finds what the viking's body is pressed against - the nearest, seen from above, of the pieces and rocks within
		/// TouchSlack of its capsule, leaving out what's underfoot - and where it touches it, at its knees' height
		/// </summary>
		/// <param name="pressed">Set to the collider it's pressed against, or null when there's none</param>
		/// <param name="contact">Set to where it touches it, or to where the viking stands when there's none</param>
		/// <returns>True when it's pressed against something</returns>
		private bool PressedAgainst(out Collider pressed, out Vector3 contact)
		{
			pressed = null;
			contact = transform.position;
			CapsuleCollider body = humanoid.m_collider;
			if (body == null)
			{
				return(false);
			}
			Vector3 center = body.transform.TransformPoint(body.center);
			Vector3 up = body.transform.up * Mathf.Max(body.height / 2f - body.radius, 0f);
			int count = Physics.OverlapCapsuleNonAlloc(center - up, center + up, body.radius + TouchSlack, touchHits, hopMask, QueryTriggerInteraction.Ignore);
			Vector3 knee = transform.position + Vector3.up * KneeProbeHeight;
			float best = float.MaxValue;
			for (int i = 0; i < count; i++)
			{
				Collider collider = touchHits[i];
				if (collider == null || collider.transform.IsChildOf(transform))
				{
					continue;
				}
				// The physics' nearest point works only on convex colliders, so a concave mesh goes by its bounds
				MeshCollider mesh = collider as MeshCollider;
				Vector3 nearest = (((mesh != null) && !mesh.convex) ? collider.ClosestPointOnBounds(knee) : collider.ClosestPoint(knee));
				if (nearest.y <= transform.position.y + TouchSlack)
				{
					continue;
				}
				float distance = Utils.DistanceXZ(nearest, knee);
				if (distance < best)
				{
					best = distance;
					pressed = collider;
					contact = nearest;
				}
			}
			return(pressed != null);
		}

		/// <summary>
		/// Finds where the viking slides to round what it's pressed against when there's nowhere clear to step to (see
		/// Sidesteps.SlideAround), toward its way on along its path (see Sidesteps.WayOn) - on floor at the height it
		/// stands at, which it has room to walk straight to and stand at. It needs no straight way on to its path's next
		/// corner over the navmesh, as the corner it's held up short of can lie right at the piece
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="contact">Where it touches what it's pressed against</param>
		/// <param name="target">Where it's walking</param>
		/// <param name="path">The corners of the path it walks along</param>
		/// <param name="spot">Set to the spot, or to where it stands when there's none</param>
		/// <returns>True when there's a spot it has room to slide to</returns>
		private bool SlideSpot(Vector3 from, Vector3 contact, Vector3 target, List<Vector3> path, out Vector3 spot)
		{
			spot = from;
			float body = ((humanoid.m_collider != null) ? humanoid.m_collider.radius : SidestepBody);
			if (!Sidesteps.SlideAround(from, contact, Sidesteps.WayOn(path, contact, target), body, out Vector3 slide))
			{
				return(false);
			}
			if (!NavmeshPoints.FindValidPoint(out Vector3 floor, slide, SidestepSnap, ai.m_pathAgentType) || Mathf.Abs(floor.y - from.y) > SidestepRise)
			{
				return(false);
			}
			slide.y = floor.y;
			if (!RoomToStep(from, slide))
			{
				return(false);
			}
			spot = slide;
			return(true);
		}

		/// <summary>
		/// Checks whether the viking has room to walk straight from where it stands to a spot and stand there - nothing
		/// it jumps at its knees or its body along the way, and nothing at the spot from above a step's height to its
		/// body's
		/// </summary>
		/// <param name="from">Where it stands</param>
		/// <param name="to">The spot</param>
		/// <returns>True when it has</returns>
		private bool RoomToStep(Vector3 from, Vector3 to)
		{
			Vector3 knee = Vector3.up * KneeProbeHeight;
			Vector3 body = Vector3.up * BodyProbeHeight;
			if (Physics.Linecast(from + knee, to + knee, hopMask, QueryTriggerInteraction.Ignore) || Physics.Linecast(from + body, to + body, hopMask, QueryTriggerInteraction.Ignore))
			{
				return(false);
			}
			Vector3 bottom = to + Vector3.up * (SidestepRise + SidestepBody);
			Vector3 top = to + Vector3.up * Mathf.Max(BodyProbeHeight, SidestepRise + SidestepBody);
			return(!Physics.CheckCapsule(bottom, top, SidestepBody, hopMask, QueryTriggerInteraction.Ignore));
		}

		/// <summary>
		/// Walks the viking straight to the spot it's stepping aside to (see TrySidestep) or walking out from under a deck
		/// to (see WalkOutFromUnder), until it's there, its walk goes somewhere else or its time is up, when it walks on
		/// along its path - found afresh from there after sliding round what it was pressed against or walking out from
		/// under a deck
		/// </summary>
		/// <param name="target">Where its walk is going</param>
		/// <returns>True while it steps aside, so it doesn't walk on yet</returns>
		private bool Sidestepping(Vector3 target)
		{
			if (sidestepUntil < 0f)
			{
				return(false);
			}
			if (Time.time >= sidestepUntil || (!sidestepOut && Vector3.Distance(target, sidestepFor) > 0.5f) || Utils.DistanceXZ(transform.position, sidestepTo) <= SidestepArrive)
			{
				sidestepUntil = -1f;
				if (sidestepSlid && ai != null)
				{
					// The game finds a path again no sooner than a second after the last, and to the same spot no sooner
					// than five, so this clears the wait, and a climbing path is searched again too (see ClimbToward)
					ai.m_lastFindPathTime = 0f;
					climbSearchedAt = float.NegativeInfinity;
				}
				sidestepSlid = false;
				return(false);
			}
			mover = MoverFor("stepping aside");
			walkedThisUpdate = true;
			straightTo = sidestepTo;
			straightAt = Time.time;
			ai.MoveTowards(sidestepTo - transform.position, false);
			return(true);
		}
	}
}
