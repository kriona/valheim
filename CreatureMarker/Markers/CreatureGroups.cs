using System.Collections.Generic;
using UnityEngine;

namespace CreatureMarker
{
	/// <summary>
	/// Groups the markers of creatures of the same kind whose arrows land close together on screen into one marker,
	/// worked out apart from the game so it can be tested. A marker joins a group within JoinReach of the group's first
	/// marker, and one already in a group stays in it until it's LeaveReach from that marker, so a creature walking at
	/// the edge of a group doesn't have its marker flicker in and out of it
	/// </summary>
	internal static class CreatureGroups
	{
		/// <summary>
		/// How near the first marker of a group another has to land to join it, and how far one already in the group can
		/// go before it leaves, in pixels on a screen ReferenceHeight pixels high
		/// </summary>
		internal const float JoinReach = 60f;
		internal const float LeaveReach = 90f;
		internal const float ReferenceHeight = 1080f;

		/// <summary>
		/// Works out a marker's kind - only markers of the same kind share a group, so creatures of the same prefab, color,
		/// level and Viking Villages profession, Zombie Apocalypse zombies only with zombies, both on screen or both
		/// pinned to its edge
		/// </summary>
		/// <param name="prefab">The creature's prefab hash</param>
		/// <param name="color">The marker color's hash</param>
		/// <param name="level">The creature's level, its star count plus one</param>
		/// <param name="profession">The profession the player sees on a Viking Villages city Viking, or 0 for none shown or
		/// any other creature</param>
		/// <param name="zombie">Whether the creature is a zombie, which keeps the prefab of the creature it rose from</param>
		/// <param name="onScreen">Whether the arrow is on screen rather than pinned to its edge</param>
		/// <returns>The kind</returns>
		internal static int Kind(int prefab, int color, int level, int profession, bool zombie, bool onScreen)
		{
			unchecked
			{
				int kind = prefab;
				kind = (kind * 31) + color;
				kind = (kind * 31) + level;
				kind = (kind * 31) + profession;
				kind = (kind * 2) + (zombie ? 1 : 0);
				return((kind * 2) + (onScreen ? 1 : 0));
			}
		}

		/// <summary>
		/// Groups markers - the first markers of the frame before's groups start theirs again, unless one lands within
		/// join of an earlier one of the same kind, so groups drifting together merge. Then each other marker stays with
		/// the marker first of its group the frame before, in whichever group that one went into, while that group's
		/// first marker is within leave of it, or else joins the first group of its kind whose first marker is within
		/// join of it, or starts a group of its own. Going by the first marker rather than the nearest of the group keeps
		/// a line of creatures from chaining into one long group
		/// </summary>
		/// <param name="points">Where each marker's arrow lands on screen</param>
		/// <param name="kinds">Each marker's kind - only markers of the same kind share a group - in the same order</param>
		/// <param name="previous">For each marker, the place in the lists of the first marker of the group it was in the
		/// frame before - its own place when it was first - or -1 when it was in none or that marker is gone</param>
		/// <param name="join">How near a group's first marker another has to land to join it, in pixels</param>
		/// <param name="leave">How far from it one already in the group can go before it leaves, in pixels</param>
		/// <returns>The groups, each the markers' places in the lists with its first marker first, in the order they
		/// were started</returns>
		internal static List<List<int>> Group(List<Vector2> points, List<int> kinds, List<int> previous, float join, float leave)
		{
			List<List<int>> groups = new List<List<int>>();
			int[] wentInto = new int[points.Count];
			for (int i = 0; i < points.Count; i++)
			{
				wentInto[i] = -1;
			}
			for (int i = 0; i < points.Count; i++)
			{
				if (previous[i] == i)
				{
					wentInto[i] = Place(groups, points, kinds, i, join);
				}
			}
			float leaveSquared = leave * leave;
			for (int i = 0; i < points.Count; i++)
			{
				if (previous[i] == i)
				{
					continue;
				}
				int before = ((previous[i] >= 0) ? wentInto[previous[i]] : -1);
				if (before >= 0)
				{
					int first = groups[before][0];
					if (kinds[first] == kinds[i] && (points[first] - points[i]).sqrMagnitude <= leaveSquared)
					{
						groups[before].Add(i);
						continue;
					}
				}
				Place(groups, points, kinds, i, join);
			}
			return(groups);
		}

		/// <summary>
		/// Puts a marker in the first group of its kind whose first marker lands within join of it, or else starts a
		/// group with it
		/// </summary>
		/// <param name="groups">The groups so far</param>
		/// <param name="points">Where each marker's arrow lands on screen</param>
		/// <param name="kinds">Each marker's kind</param>
		/// <param name="marker">The marker's place in the lists</param>
		/// <param name="join">How near a group's first marker it has to land to join it, in pixels</param>
		/// <returns>The group it went into, by its place in the groups</returns>
		private static int Place(List<List<int>> groups, List<Vector2> points, List<int> kinds, int marker, float join)
		{
			float joinSquared = join * join;
			for (int g = 0; g < groups.Count; g++)
			{
				int first = groups[g][0];
				if (kinds[first] == kinds[marker] && (points[first] - points[marker]).sqrMagnitude <= joinSquared)
				{
					groups[g].Add(marker);
					return(g);
				}
			}
			groups.Add(new List<int> { marker });
			return(groups.Count - 1);
		}
	}
}
