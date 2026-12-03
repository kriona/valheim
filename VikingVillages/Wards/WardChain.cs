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
		/// and no farther from the player than a distance, seen from above
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="wards">Where every ward is</param>
		/// <param name="mostReach">The farthest a ward can be from the player, in meters</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a ward's</param>
		/// <returns>Where the wards reached are, in the order they're reached</returns>
		internal static List<Vector3> Reached(Vector3 reference, List<Vector3> wards, float mostReach, System.Func<Vector3, Vector3, bool> inArea)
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
					taken[w] = true;
					sources.Add(wards[w]);
					reached.Add(wards[w]);
				}
			}
			return(reached);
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
