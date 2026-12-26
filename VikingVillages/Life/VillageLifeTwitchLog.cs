using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking's twitching report says of its way (see TwitchReport) - the paths its AI found lately, whether it
	/// keeps to a corner, how far it got, who is around it, and how the city gate on its way stands
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How near a viking others count as around it, and how near a city's gate it is for the gate to be described when
		/// its path doesn't lead through one, in meters
		/// </summary>
		private const float TwitchCrowdReach = 2f;
		private const float TwitchGateReach = 15f;

		/// <summary>
		/// A path the viking's AI looked for - when, whether it found one, how many points it had, its next point, where
		/// it goes, and the index of the city gate it leads through, or -1
		/// </summary>
		private struct FoundPath
		{
			public float At;
			public bool Found;
			public int Points;
			public Vector3 Next;
			public Vector3 To;
			public int Gate;
		}

		/// <summary>
		/// The paths the viking's AI looked for over the last TwitchWindow seconds, oldest first, noted only in debug mode
		/// (see NoteFoundPath), and when the last one noted was looked for
		/// </summary>
		private readonly List<FoundPath> foundPaths = new List<FoundPath>();
		private float foundPathNoted;

		/// <summary>
		/// Notes the path the viking's AI last looked for, once for each, and drops those from before the last
		/// TwitchWindow seconds
		/// </summary>
		private void NoteFoundPath()
		{
			foundPaths.RemoveAll((FoundPath path) => Time.time - path.At > TwitchWindow);
			// The time is set to 0 or below to have the path found afresh, and isn't a search
			if (ai == null || ai.m_lastFindPathTime <= 0f || ai.m_lastFindPathTime == foundPathNoted)
			{
				return;
			}
			foundPathNoted = ai.m_lastFindPathTime;
			FoundPath found = new FoundPath();
			found.At = ai.m_lastFindPathTime;
			found.Found = ai.m_lastFindPathResult;
			found.Points = ai.m_path.Count;
			found.Next = ((ai.m_path.Count > 0) ? ai.m_path[0] : transform.position);
			found.To = ai.m_lastFindPathTarget;
			found.Gate = GateOnPath();
			foundPaths.Add(found);
		}

		/// <summary>
		/// Finds the gate of the viking's city its AI's path leads through (see CityGates.GateAlong)
		/// </summary>
		/// <returns>The gate's index, or -1 when it leads through none or the viking's village isn't a city</returns>
		private int GateOnPath()
		{
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			return((plan != null) ? CityGates.GateAlong(plan.Walls.Gates, village.Zdo.GetPosition(), transform.position, ai.m_path) : -1);
		}

		/// <summary>
		/// Describes the paths the viking's AI looked for over the last TwitchWindow seconds, for the log, so a path found
		/// over and over shows, and whether it's to another spot or through another gate each time
		/// </summary>
		/// <returns>The words, newest first, like "2 times in 3s - 0.4s ago with 28 points, next (...), to (...) through
		/// the gate at (...) | 1.4s ago none to (...)"</returns>
		private string FoundPathsText()
		{
			if (ai == null)
			{
				return("no AI");
			}
			if (foundPaths.Count == 0)
			{
				return("not in the last " + TwitchWindow.ToString("F0") + "s" + ((ai.m_lastFindPathTime > 0f) ? ", last " + (Time.time - ai.m_lastFindPathTime).ToString("F1") + "s ago" : ", to be found afresh"));
			}
			List<string> each = new List<string>();
			for (int i = foundPaths.Count - 1; i >= 0; i--)
			{
				FoundPath path = foundPaths[i];
				string with = (path.Found ? "with " + path.Points + " points, next " + Coords.Of(path.Next, "F1") + "," : "none");
				string gate = ((path.Gate >= 0 && village != null) ? " through the gate at " + Coords.Of(CityGates.GateAt(village, CityBuilder.PlanOf(village.Zdo), path.Gate)) : "");
				each.Add((Time.time - path.At).ToString("F1") + "s ago " + with + " to " + Coords.Of(path.To, "F1") + gate);
			}
			return(foundPaths.Count + " times in " + TwitchWindow.ToString("F0") + "s - " + string.Join(" | ", each));
		}

		/// <summary>
		/// Describes how the viking stands to the next point of its path, for the log - whether it's on the navmesh,
		/// whether the way to the point stays on it, and whether it keeps walking to the point as a corner (see
		/// VikingPathCornerPatch)
		/// </summary>
		/// <returns>The words</returns>
		private string NextPointText()
		{
			if (ai == null || ai.m_path.Count == 0)
			{
				return("none");
			}
			return("the viking " + PathCorners.StandNote(ai.m_pathAgentType, transform.position) + PathCorners.WayNote(ai, transform.position, ai.m_path[0]) + ", " + VikingPathCornerPatch.HoldNote(ai));
		}

		/// <summary>
		/// Describes how far the viking got over the last TwitchWindow seconds, for the log (see MeasureWalk) - one
		/// circling a point covers far more than it gets on - and how many of its moves were stopped short of a ledge or
		/// dangerous ground
		/// </summary>
		/// <returns>The words, like "covered 9.2m, ending 0.4m from where it started, never over 1.3m from there, 0 of 61
		/// steps stopped at a ledge or dangerous ground"</returns>
		private string WalkedText()
		{
			List<Vector3> spots = new List<Vector3>();
			int stopped = 0;
			foreach (MoveSample sample in moveSamples)
			{
				spots.Add(sample.Position);
				stopped += (sample.StepStopped ? 1 : 0);
			}
			MeasureWalk(spots, out float covered, out float ended, out float farthest);
			return("covered " + covered.ToString("F1") + "m, ending " + ended.ToString("F1") + "m from where it started, never over " + farthest.ToString("F1") + "m from there, " + stopped + " of " + spots.Count + " steps stopped at a ledge or dangerous ground");
		}

		/// <summary>
		/// Measures a walk across the ground, its height ignored
		/// </summary>
		/// <param name="spots">Where the walker was, oldest first</param>
		/// <param name="covered">Set to how far it walked in all, in meters</param>
		/// <param name="ended">Set to how far from its first spot it ended, in meters</param>
		/// <param name="farthest">Set to the farthest it was from its first spot, in meters</param>
		internal static void MeasureWalk(List<Vector3> spots, out float covered, out float ended, out float farthest)
		{
			covered = 0f;
			ended = 0f;
			farthest = 0f;
			for (int i = 1; i < spots.Count; i++)
			{
				covered += Utils.DistanceXZ(spots[i - 1], spots[i]);
				ended = Utils.DistanceXZ(spots[0], spots[i]);
				farthest = Mathf.Max(farthest, ended);
			}
		}

		/// <summary>
		/// Counts the other creatures and players within TwitchCrowdReach of the viking
		/// </summary>
		/// <returns>How many</returns>
		private int CountAround()
		{
			int around = 0;
			foreach (Character other in Character.GetAllCharacters())
			{
				if (other != null && other != humanoid && !other.IsDead() && Vector3.Distance(other.transform.position, transform.position) <= TwitchCrowdReach)
				{
					around++;
				}
			}
			return(around);
		}

		/// <summary>
		/// Describes the city gate ahead of the viking, for the log - the one its path leads through, or the nearest within
		/// TwitchGateReach - with how far it is, where the viking stands to it, and how it stands (see CityGates.StateNote)
		/// </summary>
		/// <returns>The words, or "none"</returns>
		private string GateAheadText()
		{
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || ai == null)
			{
				return("none, its village isn't a city");
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 here = new Vector2(transform.position.x - anchor.x, transform.position.z - anchor.z);
			int gate = GateOnPath();
			bool onPath = (gate >= 0);
			if (!onPath)
			{
				gate = CityGateWait.NearestGate(plan.Walls.Gates, here, -1);
			}
			if (gate < 0)
			{
				return("none");
			}
			Vector3 at = CityGates.GateAt(village, plan, gate);
			float distance = Utils.DistanceXZ(at, transform.position);
			if (!onPath && distance > TwitchGateReach)
			{
				return("none within " + TwitchGateReach.ToString("F0") + "m, and none on its path");
			}
			string stands = (CityGates.InGateway(plan.Walls.Line, plan.Walls.Gates[gate], plan.MoatFrom, here, transform.position.y - at.y) ? "in its gateway" : (plan.Walls.Line.Contains(here) ? "inside the walls" : "outside the walls"));
			return("at " + Coords.Of(at, "F1") + ", " + distance.ToString("F1") + "m away, the viking " + stands + ", its path " + (onPath ? "through it" : "not through it") + ", " + CityGates.StateNote(village, plan, gate, ai.m_pathAgentType));
		}
	}
}
