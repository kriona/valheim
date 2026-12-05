using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out which Viking wards a player's game runs the areas around - apart from the game, so it can be tested
	/// </summary>
	internal static class WardChain
	{
		/// <summary>
		/// Finds the wards a player reaches - each within the area around the player, or around a ward already reached,
		/// and no farther from the player than a distance, seen from above - and with each ward of a group reached, the
		/// rest of its group, wherever they are, right after it, noting the group
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="wards">Where every ward is</param>
		/// <param name="mostReach">The farthest a ward can be from the player, in meters</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a ward's</param>
		/// <param name="groups">Each ward's group, by its index in wards, below 0 for a ward in none - or null when
		/// none are in one</param>
		/// <param name="groupsReached">The groups reached, added to - or null when they aren't wanted</param>
		/// <returns>Where the wards reached are, in the order they're reached</returns>
		internal static List<Vector3> Reached(Vector3 reference, List<Vector3> wards, float mostReach, System.Func<Vector3, Vector3, bool> inArea, List<int> groups = null, HashSet<int> groupsReached = null)
		{
			List<Vector3> reached = new List<Vector3>();
			List<Vector3> sources = new List<Vector3> { reference };
			bool[] taken = new bool[wards.Count];
			for (int s = 0; s < sources.Count; s++)
			{
				for (int w = 0; w < wards.Count; w++)
				{
					if (taken[w] || DistanceXZ(reference, wards[w]) > mostReach || !inArea(sources[s], wards[w]))
					{
						continue;
					}
					Take(w, wards, taken, sources, reached);
					int group = ((groups != null) ? groups[w] : -1);
					if (group < 0)
					{
						continue;
					}
					if (groupsReached != null)
					{
						groupsReached.Add(group);
					}
					for (int other = 0; other < wards.Count; other++)
					{
						if (!taken[other] && groups[other] == group)
						{
							Take(other, wards, taken, sources, reached);
						}
					}
				}
			}
			return(reached);
		}

		/// <summary>
		/// Takes a ward as reached, so the wards in its area are reached through it
		/// </summary>
		/// <param name="index">The ward's index in wards</param>
		/// <param name="wards">Where every ward is</param>
		/// <param name="taken">Whether each ward has been reached, set for this one</param>
		/// <param name="sources">The player and the wards reached, whose areas reach more, added to</param>
		/// <param name="reached">Where the wards reached are, added to</param>
		private static void Take(int index, List<Vector3> wards, bool[] taken, List<Vector3> sources, List<Vector3> reached)
		{
			taken[index] = true;
			sources.Add(wards[index]);
			reached.Add(wards[index]);
		}

		/// <summary>
		/// Checks whether two lists of ward positions are the same, in the same order
		/// </summary>
		/// <param name="a">One list</param>
		/// <param name="b">The other</param>
		/// <returns>True when they are</returns>
		internal static bool Same(List<Vector3> a, List<Vector3> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (a[i] != b[i])
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Measures the distance between two points seen from above
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float DistanceXZ(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x;
			float z = a.z - b.z;
			return(Mathf.Sqrt(x * x + z * z));
		}
	}
}
