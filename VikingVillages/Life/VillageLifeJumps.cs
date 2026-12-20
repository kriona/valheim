using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace VikingVillages
{
	/// <summary>
	/// Jumping up onto a ledge, down off one or across a gap the way a player does, when the viking is held up at one
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What the test log counts the viking's jumps under - over a fence or other low piece (see TryHop), or up onto,
		/// down off or across anything else (see TryLedgeJump)
		/// </summary>
		private const string FenceJumps = "Fence jumps";
		private const string LedgeJumps = "Ledge jumps";

		/// <summary>
		/// What the test log counts the viking's jump under, for how it ends (see LogHopEnd)
		/// </summary>
		private string hopCount = FenceJumps;

		/// <summary>
		/// How far either side of where it's going a held-up viking also looks for a ledge to jump, in degrees, how much
		/// nearer where it's going the jump has to take it, how far from its feet the navmesh under it can be, and how far
		/// past its body a fire's flames keep it from landing, in meters
		/// </summary>
		private const float LedgeJumpTurn = 40f;
		private const float LedgeJumpGain = 0.5f;
		private const float LedgeFeetSnap = 1f;
		private const float LedgeFlameClear = 1f;

		/// <summary>
		/// The ways a held-up viking looks for a ledge to jump, reused from one look to the next
		/// </summary>
		private static readonly List<Vector3> ledgeWays = new List<Vector3>();

		/// <summary>
		/// Starts the viking's jump over, onto or off something in its way - backing up for a run-up when there's room
		/// and running at it, then jumping with its own jump (see UpdateHop)
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="direction">The way it jumps, level and of length 1</param>
		/// <param name="face">Where it meets what it jumps - a fence's or a ledge's face, or the edge of the ground it
		/// jumps down or across from</param>
		/// <param name="top">How high what it jumps stands above its feet, in meters</param>
		/// <param name="piece">What it jumps, for the log</param>
		/// <param name="count">What the test log counts the jump under</param>
		private void StartJump(Vector3 feet, Vector3 direction, Vector3 face, float top, string piece, string count)
		{
			hopDirection = direction;
			hopPoint = face;
			hopTop = top;
			hopLeftGround = false;
			hopGroundSince = -1f;
			hopPiece = piece;
			hopFenceTop = feet.y + top;
			hopPostsTop = hopFenceTop;
			hopFrom = feet.y;
			hopCount = count;
			// It only backs up for a run-up with no fire's flames within reach behind it, since it backs up without looking,
			// and on ground that doesn't fall away behind it, which it would slide down - beside a fire or above a slope it
			// jumps from where it stands
			float behind = ZoneSystem.instance.GetSolidHeight(feet - direction * RunUpDistance);
			bool backUp = (Ahead() < RunUpDistance && RunUpLevel(feet.y, behind) && !FireSafety.FlamesNear(feet, RunUpDistance + RunUpFireMargin, out Vector3 _, out float _));
			hopPhase = (backUp ? HopPhase.BackUp : HopPhase.RunUp);
			hopPhaseUntil = Time.time + (backUp ? BackUpTime : RunUpTime);
		}

		/// <summary>
		/// Jumps a held-up viking up onto a ledge, down off one or across a gap in its way, like against a rock or at
		/// the foot of a bank - looking the way its path goes on, toward where it's going and LedgeJumpTurn either side
		/// of that for a spot to land (see JumpArc.FindLanding) with a way on from there to where it's going, nearer to
		/// it (see LedgeJumpLeads). It never jumps while on a ladder or crossing a doorway
		/// </summary>
		/// <param name="target">Where it's going</param>
		/// <returns>True when it started a jump</returns>
		private bool TryLedgeJump(Vector3 target)
		{
			if (!humanoid.IsOnGround() || humanoid.InWater() || humanoid.IsAttached() || VikingDoors.IsCrossing(humanoid) || LadderLinks.OverLadder(transform.position, out LadderRuns.Ladder _) || Pathfinding.instance == null || ZoneSystem.instance == null)
			{
				return(false);
			}
			Pathfinding.AgentSettings settings = Pathfinding.instance.GetSettings(ai.m_pathAgentType);
			if (settings == null)
			{
				return(false);
			}
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = settings.m_build.agentTypeID, areaMask = settings.m_areaMask };
			Vector3 feet = transform.position;
			bool onMesh = NavMesh.SamplePosition(feet, out NavMeshHit under, LedgeFeetSnap, filter);
			Vector3 from = (onMesh ? under.position : feet);
			Vector3 toTarget = target - feet;
			toTarget.y = 0f;
			ledgeWays.Clear();
			if (ai.m_path.Count > 0 && ai.m_lastFindPathResult)
			{
				ledgeWays.Add(ai.m_path[0] - feet);
			}
			ledgeWays.Add(toTarget);
			ledgeWays.Add(Ledges.Turn(toTarget, LedgeJumpTurn));
			ledgeWays.Add(Ledges.Turn(toTarget, -LedgeJumpTurn));
			foreach (Vector3 way in ledgeWays)
			{
				if (!JumpArc.FindLanding(feet, from, onMesh, way, filter, out Vector3 landing) || !LedgeJumpLeads(feet, landing, target))
				{
					continue;
				}
				JumpArc.FindFace(feet, landing, out Vector3 face, out float top);
				Vector3 direction = landing - feet;
				direction.y = 0f;
				direction.Normalize();
				StartJump(feet, direction, face, Mathf.Clamp(top, 0.4f, HopHeight), "ledge", LedgeJumps);
				TestLog.Count(LedgeJumps, "started, held up");
				if (TestLog.On || Player.m_debugMode)
				{
					Plugin.Log.LogInfo("Hop: " + TestLog.Name(humanoid, "F1") + " (" + ((job != null) ? job.Describe() : "no job") + "), held up for " + (Time.time - stuckSince).ToString("F0") + "s on its way to " + Coords.Of(target, "F1") + ", jumps " + LedgeJumpWay(landing.y - feet.y) + " to " + Coords.Of(landing, "F1") + ", " + Utils.DistanceXZ(feet, landing).ToString("F1") + "m out, its edge at " + Coords.Of(face, "F1"));
				}
				return(true);
			}
			TestLog.Count("Ledge jumps refused", "no landing with a way on");
			return(false);
		}

		/// <summary>
		/// Checks whether a spot a held-up viking could jump to gets it on its way - out of water, off a roof, clear of a
		/// fire's flames, not into or out of a pen or field, and nearer where it's going by LedgeJumpGain, with a way on
		/// from there
		/// </summary>
		/// <param name="feet">Where it stands</param>
		/// <param name="landing">Where it would land</param>
		/// <param name="target">Where it's going</param>
		/// <returns>True when it does</returns>
		private bool LedgeJumpLeads(Vector3 feet, Vector3 landing, Vector3 target)
		{
			if (landing.y < ZoneSystem.instance.m_waterLevel || NavmeshRoofs.OnRoof(landing))
			{
				return(false);
			}
			if (Vector3.Distance(landing, target) > Vector3.Distance(feet, target) - LedgeJumpGain)
			{
				return(false);
			}
			if (FireSafety.FlamesNear(landing + Vector3.up * 0.5f, FireSafety.Body(humanoid) + LedgeFlameClear, out Vector3 _, out float _))
			{
				return(false);
			}
			if (Village.FencedIn(feet) != Village.FencedIn(landing) || Village.InFarmPlot(feet) != Village.InFarmPlot(landing))
			{
				return(false);
			}
			return(PathSearch.HavePath(landing, target));
		}

		/// <summary>
		/// Names the way a jump goes for the log - up onto a ledge, down off one or across a gap
		/// </summary>
		/// <param name="rise">How far above where it's taken the jump lands, in meters, less than 0 below</param>
		/// <returns>The words, like "up 0.8m"</returns>
		internal static string LedgeJumpWay(float rise)
		{
			if (rise >= JumpArc.LeastRise)
			{
				return("up " + rise.ToString("F1") + "m");
			}
			else if (rise <= -JumpArc.LeastRise)
			{
				return("down " + (-rise).ToString("F1") + "m");
			}
			return("across");
		}
	}
}
