using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Stepping aside off something built a viking is wedged against on its walk, like a chair whose corner it cut, onto
	/// floor with a straight way on to its path's next corner (see Sidesteps)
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
		/// Looks for somewhere to step aside to when the viking, held up on its walk along its AI's path, is wedged
		/// against something (see Sidesteps.Wedged) - the spot around it on its navmesh, on the floor it stands on, that
		/// it has room to walk straight to and stand at and has a straight way on to the path's next corner over the
		/// navmesh, nearest that corner (see Sidesteps.Pick) - starting it stepping there (see Sidestepping) and writing to
		/// the log what it found. It checks once each time it's held up
		/// </summary>
		/// <param name="target">Where it's walking</param>
		/// <returns>True when it steps aside</returns>
		private bool TrySidestep(Vector3 target)
		{
			sidestepTried = true;
			if (ai == null || ai.m_path == null || ai.m_path.Count == 0 || straightAt >= 0f || !humanoid.IsOnGround())
			{
				return(false);
			}
			Vector3 from = transform.position;
			Vector3 corner = ai.m_path[0];
			if (!Sidesteps.Wedged(PathCorners.LeavesNavmesh(ai, from, corner, out float along), along))
			{
				return(false);
			}
			EnsureHopMask();
			List<Vector3> clear = new List<Vector3>();
			foreach (Vector3 spot in Sidesteps.Ring(from))
			{
				if (!NavmeshPoints.FindValidPoint(out Vector3 snapped, spot, SidestepSnap, Pathfinding.AgentType.Humanoid) || Mathf.Abs(snapped.y - from.y) > SidestepRise)
				{
					continue;
				}
				if (RoomToStep(from, snapped) && !PathCorners.LeavesNavmesh(ai, snapped, corner, out float _))
				{
					clear.Add(snapped);
				}
			}
			bool found = Sidesteps.Pick(from, corner, clear, out Vector3 step);
			TestLog.Count("Troubles", (found ? "stepped aside off something holding it up" : "held up against something with nowhere to step aside to"));
			if (TestLog.On || Player.m_debugMode)
			{
				Vector3 way = corner - from;
				way.y = 0f;
				string against = ((way.sqrMagnitude > 0.0001f) ? ", against " + FirstInFront(KneeProbeHeight, way.normalized) : "");
				string outcome = (found ? "steps to " + step.ToString("F1") + ", " + Utils.DistanceXZ(from, step).ToString("F1") + "m off, first" : "finds nowhere clear to step to among the " + Sidesteps.Reaches.Length * Sidesteps.Sides + " spots around it");
				Plugin.Log.LogInfo("Sidestep: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + ") held up for " + (Time.time - stuckSince).ToString("F0") + "s on its way to " + target.ToString("F1") + ", its way to its path's corner at " + corner.ToString("F1") + " leaving the navmesh " + along.ToString("F1") + "m on" + against + ", " + outcome);
			}
			if (!found)
			{
				return(false);
			}
			sidestepTo = step;
			sidestepFor = target;
			sidestepUntil = Time.time + SidestepTime;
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
		/// Walks the viking straight to the spot it's stepping aside to (see TrySidestep), until it's there, its walk goes
		/// somewhere else or SidestepTime is up, when it walks on along its path
		/// </summary>
		/// <param name="target">Where its walk is going</param>
		/// <returns>True while it steps aside, so it doesn't walk on yet</returns>
		private bool Sidestepping(Vector3 target)
		{
			if (sidestepUntil < 0f)
			{
				return(false);
			}
			if (Time.time >= sidestepUntil || Vector3.Distance(target, sidestepFor) > 0.5f || Utils.DistanceXZ(transform.position, sidestepTo) <= SidestepArrive)
			{
				sidestepUntil = -1f;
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
