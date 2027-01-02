using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Areas
{
	/// <summary>
	/// Works out which points a player's game runs the areas around - wards that load the world around them - apart from
	/// the game, so it can be tested
	/// </summary>
	internal static class AreaChain
	{
		/// <summary>
		/// Finds the points a player reaches - the points of the groups they start with, then each within the area around
		/// the player, or around a point already reached, and no farther from the player than a distance, seen from above
		/// - and with each point of a group reached, the rest of its group, wherever they are, right after it, noting the
		/// group
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="points">Where every point is</param>
		/// <param name="mostReach">The farthest a point can be from the player, in meters</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a point's</param>
		/// <param name="groups">Each point's group, by its index in points, below 0 for a point in none - or null when
		/// none are in one</param>
		/// <param name="groupsReached">The groups reached, added to - or null when they aren't wanted</param>
		/// <param name="startGroups">Groups reached before any point is, wherever their points are, whose points are taken
		/// first - or null when there are none</param>
		/// <returns>Where the points reached are, in the order they're reached</returns>
		internal static List<Vector3> Reached(Vector3 reference, List<Vector3> points, float mostReach, System.Func<Vector3, Vector3, bool> inArea, List<int> groups = null, HashSet<int> groupsReached = null, HashSet<int> startGroups = null)
		{
			List<Vector3> reached = new List<Vector3>();
			List<Vector3> sources = new List<Vector3> { reference };
			bool[] taken = new bool[points.Count];
			if (startGroups != null)
			{
				if (groupsReached != null)
				{
					groupsReached.UnionWith(startGroups);
				}
				for (int w = 0; groups != null && w < points.Count; w++)
				{
					if (startGroups.Contains(groups[w]))
					{
						Take(w, points, taken, sources, reached);
					}
				}
			}
			for (int s = 0; s < sources.Count; s++)
			{
				for (int w = 0; w < points.Count; w++)
				{
					if (taken[w] || AreaCircles.DistanceXZ(reference, points[w]) > mostReach || !inArea(sources[s], points[w]))
					{
						continue;
					}
					Take(w, points, taken, sources, reached);
					int group = ((groups != null) ? groups[w] : -1);
					if (group < 0)
					{
						continue;
					}
					if (groupsReached != null)
					{
						groupsReached.Add(group);
					}
					for (int other = 0; other < points.Count; other++)
					{
						if (!taken[other] && groups[other] == group)
						{
							Take(other, points, taken, sources, reached);
						}
					}
				}
			}
			return(reached);
		}

		/// <summary>
		/// Finds the places a player's game runs the areas around through a link, like a pair of portals - each whose other
		/// end is in the area around the player or a point they reach, however far away it is. A link isn't followed on
		/// from a place reached through another, so a chain of them runs only its first
		/// </summary>
		/// <param name="reference">Where the player is</param>
		/// <param name="reached">Where the points the player reaches are (see Reached)</param>
		/// <param name="links">Each link - where its near end is, and the place its far end runs the area around</param>
		/// <param name="inArea">Checks whether a point is in the area around another - the player's or a point's</param>
		/// <returns>The places, each once, leaving out those already reached</returns>
		internal static List<Vector3> Through(Vector3 reference, List<Vector3> reached, List<KeyValuePair<Vector3, Vector3>> links, System.Func<Vector3, Vector3, bool> inArea)
		{
			List<Vector3> places = new List<Vector3>();
			foreach (KeyValuePair<Vector3, Vector3> link in links)
			{
				if (reached.Contains(link.Value) || places.Contains(link.Value))
				{
					continue;
				}
				if (inArea(reference, link.Key) || reached.Exists((Vector3 point) => inArea(point, link.Key)))
				{
					places.Add(link.Value);
				}
			}
			return(places);
		}

		/// <summary>
		/// Takes a point as reached, so the points in its area are reached through it
		/// </summary>
		/// <param name="index">The point's index in points</param>
		/// <param name="points">Where every point is</param>
		/// <param name="taken">Whether each point has been reached, set for this one</param>
		/// <param name="sources">The player and the points reached, whose areas reach more, added to</param>
		/// <param name="reached">Where the points reached are, added to</param>
		private static void Take(int index, List<Vector3> points, bool[] taken, List<Vector3> sources, List<Vector3> reached)
		{
			taken[index] = true;
			sources.Add(points[index]);
			reached.Add(points[index]);
		}

		/// <summary>
		/// Checks whether two lists of points are the same, in the same order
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
	}
}
