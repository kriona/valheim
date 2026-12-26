using System.Runtime.CompilerServices;
using HarmonyLib;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a PC or NPC viking walking to the corner of its path ahead of it, rather than the game dropping it within
	/// reach and walking straight at the next, while the way past it leaves the navmesh (see PathCorners)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTo))]
	public static class VikingPathCornerPatch
	{
		/// <summary>
		/// The corner a viking last kept walking to, since when, when it last kept to it, and whether it has walked on
		/// past it
		/// </summary>
		private class Hold
		{
			public Vector3 Corner = Vector3.positiveInfinity;
			public float Since;
			public float Last;
			public bool Passed;
		}

		/// <summary>
		/// Each viking's corner it keeps walking to, forgotten with its AI
		/// </summary>
		private static readonly ConditionalWeakTable<BaseAI, Hold> holds = new ConditionalWeakTable<BaseAI, Hold>();

		/// <summary>
		/// How far a viking's corner can shift as its path is found again and still be the same corner, in meters
		/// </summary>
		private const float SameCorner = 0.1f;

		/// <summary>
		/// Says for the log whether a viking keeps walking to its path's next corner, and for how long it has
		/// </summary>
		/// <param name="ai">The viking's AI</param>
		/// <returns>The words, like "kept to as a corner for 1.2s"</returns>
		internal static string HoldNote(BaseAI ai)
		{
			if (!holds.TryGetValue(ai, out Hold hold) || Time.time - hold.Last > PathCorners.HoldGap)
			{
				return("not kept to as a corner");
			}
			string corner = ((ai.m_path.Count > 0 && Vector3.Distance(hold.Corner, ai.m_path[0]) <= SameCorner) ? "" : ", though the corner was the one at " + Coords.Of(hold.Corner, "F1"));
			return((hold.Passed ? "walked on past as a corner, " : "kept to as a corner for ") + (Time.time - hold.Since).ToString("F1") + "s" + (hold.Passed ? " after first keeping to it" : "") + corner);
		}

		/// <summary>
		/// Walks a viking straight at the corner of its path ahead of it in place of the game's move, when it keeps to the
		/// corner (see PathCorners.KeepCorner) for no more than PathCorners.HoldMax seconds, counted afresh each time it
		/// comes back to the corner (see PathCorners.HoldStartsOver) - leaving a path found for
		/// somewhere else to the game's move, which finds it afresh, and the end of a ladder it's lined up to walk onto (see
		/// LadderLinks.LinedUp), which the game drops within reach. Writes to the log when it walks on past a corner it
		/// kept to for that long without getting to it, with what its body would meet there (see
		/// PathCorners.CornerBlockNote)
		/// </summary>
		/// <param name="__instance">The AI moving</param>
		/// <param name="point">Where it's going</param>
		/// <param name="dist">How near there counts as there</param>
		/// <param name="run">True to run</param>
		/// <param name="__result">Set to false, as it isn't there yet, when the game's move is skipped</param>
		/// <returns>False to skip the game's move</returns>
		private static bool Prefix(BaseAI __instance, Vector3 point, float dist, bool run, ref bool __result)
		{
			Character character = __instance.m_character;
			if (character == null || character.m_flying || __instance.m_serpentMovement || __instance.m_path.Count < 2 || !VikingCore.IsPlayerLikeViking(character))
			{
				return(true);
			}
			if (Vector3.Distance(point, __instance.m_lastFindPathTarget) >= 1f)
			{
				return(true);
			}
			float dropReach = (run ? 1f : 0.5f);
			Vector3 position = __instance.transform.position;
			if (Utils.DistanceXZ(point, position) < Mathf.Max(dist, dropReach))
			{
				return(true);
			}
			Vector3 corner = __instance.m_path[0];
			float toCorner = Utils.DistanceXZ(corner, position);
			if (toCorner >= dropReach || toCorner <= PathCorners.CornerReached)
			{
				return(true);
			}
			Vector3 past = __instance.m_path[1];
			// The way over a ladder leaves the navmesh however near the corner at its end the viking gets
			if (LadderLinks.LinedUp(position, corner, past))
			{
				return(true);
			}
			bool wayPastClear = !PathCorners.LeavesNavmesh(__instance, position, past, out float along);
			if (!PathCorners.KeepCorner(toCorner, dropReach, wayPastClear))
			{
				return(true);
			}
			Hold hold = holds.GetOrCreateValue(__instance);
			bool startsOver = PathCorners.HoldStartsOver(Vector3.Distance(hold.Corner, corner) <= SameCorner, Time.time - hold.Last);
			hold.Last = Time.time;
			if (startsOver)
			{
				hold.Corner = corner;
				hold.Since = Time.time;
				hold.Passed = false;
				TestLog.Count("Path corners", "kept to rather than cut across");
			}
			else if (hold.Passed || Time.time - hold.Since >= PathCorners.HoldMax)
			{
				// Written once for the corner, which the game's move then drops
				if (!hold.Passed)
				{
					hold.Passed = true;
					TestLog.Count("Path corners", "walked on past without getting to it");
					if (TestLog.On || Player.m_debugMode)
					{
						Plugin.Log.LogInfo("Corner: " + TestLog.Name(character, "F1") + " walks on past the corner of its path at " + Coords.Of(corner, "F1") + ", still " + toCorner.ToString("F2") + "m off after " + PathCorners.HoldMax.ToString("F0") + "s, its way on to " + Coords.Of(past, "F1") + " leaving the navmesh " + along.ToString("F1") + "m on" + PathCorners.CornerBlockNote(character, corner));
					}
				}
				return(true);
			}
			__instance.MoveTowards((corner - position).normalized, run);
			__result = false;
			return(false);
		}
	}
}
