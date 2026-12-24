using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for several vikings training side by side, each on their own dummy, like in a city's barracks (see
	/// VillageTraining) - which dummy stands at which spot, which one a viking takes, how far from it an archer stands,
	/// and when it holds its fire
	/// </summary>
	internal static class TrainingSpots
	{
		/// <summary>
		/// How near two dummies' spots are for those training on them to be side by side, in meters - more than the 3.4
		/// between a pair in the barracks, and less than the 11 between its two training rooms
		/// </summary>
		internal const float SideBySide = 6f;

		/// <summary>
		/// How near an archer's line of fire someone is in its way, across the ground and up or down, in meters - less than
		/// the lanes of a pair of dummies are apart, and less than the floor above the barracks' training rooms is up
		/// </summary>
		internal const float LineRoom = 1f;
		internal const float LineHeight = 2f;

		/// <summary>
		/// Works out which dummy stands at each spot - the nearest pairs of a spot and a dummy first, each dummy at one
		/// spot, so one knocked toward its neighbor's spot isn't taken for the neighbor
		/// </summary>
		/// <param name="spots">Where the dummies were put up</param>
		/// <param name="dummies">Where the dummies standing are</param>
		/// <param name="reach">How far from its spot a dummy can be, across the ground, in meters</param>
		/// <returns>For each spot, its dummy's index, or -1 when none stands there</returns>
		internal static int[] Match(List<Vector3> spots, List<Vector3> dummies, float reach)
		{
			int[] matched = new int[spots.Count];
			for (int i = 0; i < matched.Length; i++)
			{
				matched[i] = -1;
			}
			HashSet<int> used = new HashSet<int>();
			while (true)
			{
				int spot = -1;
				int dummy = -1;
				float nearest = reach;
				for (int i = 0; i < spots.Count; i++)
				{
					for (int j = 0; j < dummies.Count && matched[i] < 0; j++)
					{
						float distance = Utils.DistanceXZ(spots[i], dummies[j]);
						if (distance <= nearest && !used.Contains(j))
						{
							nearest = distance;
							spot = i;
							dummy = j;
						}
					}
				}
				if (spot < 0)
				{
					return(matched);
				}
				matched[spot] = dummy;
				used.Add(dummy);
			}
		}

		/// <summary>
		/// Checks whether a spot is one of those taken
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="taken">The spots of the dummies others train on</param>
		/// <returns>True when it is</returns>
		internal static bool IsTaken(Vector3 spot, List<Vector3> taken)
		{
			return(taken.Exists((Vector3 other) => Vector3.Distance(other, spot) <= CityMarks.SameSpot));
		}

		/// <summary>
		/// Picks the free dummy a viking trains on - the nearest with no one training beside it (see SideBySide), so the
		/// vikings spread over the rooms before they share one, or else the nearest
		/// </summary>
		/// <param name="spots">The spots of the dummies standing</param>
		/// <param name="taken">The spots of the dummies others train on</param>
		/// <param name="from">Where the viking stands</param>
		/// <returns>The dummy's index, or -1 when every one is taken</returns>
		internal static int Pick(List<Vector3> spots, List<Vector3> taken, Vector3 from)
		{
			int best = -1;
			bool bestAlone = false;
			float bestDistance = float.MaxValue;
			for (int i = 0; i < spots.Count; i++)
			{
				if (IsTaken(spots[i], taken))
				{
					continue;
				}
				Vector3 spot = spots[i];
				bool alone = !taken.Exists((Vector3 other) => Vector3.Distance(other, spot) <= SideBySide);
				float distance = Vector3.Distance(spot, from);
				if (best < 0 || (alone && !bestAlone) || (alone == bestAlone && distance < bestDistance))
				{
					best = i;
					bestAlone = alone;
					bestDistance = distance;
				}
			}
			return(best);
		}

		/// <summary>
		/// How much nearer the dummy each spot an archer could stand at is than the last, in meters
		/// </summary>
		internal const float StandStep = 0.5f;

		/// <summary>
		/// Finds how far from its dummy an archer stands - the farthest clear distance along any of the ways out from it,
		/// tried StandStep at a time, on the first of the ways that has it. The spot it stands at is the last one checked
		/// </summary>
		/// <param name="ways">The ways out from the dummy, flat and of length 1, the best first</param>
		/// <param name="farthest">The farthest it stands, in meters</param>
		/// <param name="nearest">The nearest a shot is worth shooting from, in meters</param>
		/// <param name="clear">Checks whether the archer has a clear shot from a distance along a way</param>
		/// <returns>The distance, in meters, or -1 when no spot is clear</returns>
		internal static float FarthestClear(List<Vector3> ways, float farthest, float nearest, System.Func<Vector3, float, bool> clear)
		{
			for (float distance = farthest; distance >= nearest; distance -= StandStep)
			{
				foreach (Vector3 each in ways)
				{
					if (clear(each, distance))
					{
						return(distance);
					}
				}
			}
			return(-1f);
		}

		/// <summary>
		/// Checks whether someone is in the way of an archer's shot at its dummy - within LineRoom of the line between
		/// them, on the same floor
		/// </summary>
		/// <param name="archer">Where the archer stands</param>
		/// <param name="dummy">Where the dummy stands</param>
		/// <param name="other">Where the other stands</param>
		/// <returns>True when they are</returns>
		internal static bool InTheWay(Vector3 archer, Vector3 dummy, Vector3 other)
		{
			if (Mathf.Abs(other.y - archer.y) > LineHeight)
			{
				return(false);
			}
			return(VillageStakeWall.DistanceToSegment(new Vector2(other.x, other.z), new Vector2(archer.x, archer.z), new Vector2(dummy.x, dummy.z)) < LineRoom);
		}
	}
}
