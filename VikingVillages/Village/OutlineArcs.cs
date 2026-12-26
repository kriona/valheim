using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out which parts of each zone's circle lie outside a village's other zones, so rings that overlap show as one
	/// outline around all of them (see VillageAreaRing)
	/// </summary>
	/// <remarks>
	/// Angles are in radians, measured the way the game's CircleProjector places its marks - x by the sine and z by the
	/// cosine, so 0 is toward z and a quarter turn toward x
	/// </remarks>
	internal static class OutlineArcs
	{
		/// <summary>
		/// A whole turn, in radians
		/// </summary>
		internal const float Turn = 2f * Mathf.PI;

		/// <summary>
		/// A part of a circle - the angle it starts at, from 0 up to a whole turn, and how far around it goes from there
		/// </summary>
		internal struct Arc
		{
			public float Start;
			public float Length;
		}

		/// <summary>
		/// Works out the parts of a zone's circle outside every other zone. A part running past the whole turn comes as
		/// two, one either side of it
		/// </summary>
		/// <param name="zones">The village's zones</param>
		/// <param name="own">The zone's place in them</param>
		/// <param name="margin">How far inside another zone a point has to be before it counts as in it, in meters</param>
		/// <returns>The arcs in order around the circle - none when the other zones cover it all</returns>
		internal static List<Arc> Outside(List<Village.Zone> zones, int own, float margin)
		{
			List<Arc> outside = new List<Arc>();
			List<Arc> covered = new List<Arc>();
			Village.Zone zone = zones[own];
			for (int i = 0; i < zones.Count; i++)
			{
				float reach = zones[i].Radius - margin;
				if (i == own || reach <= 0f)
				{
					continue;
				}
				float x = zones[i].Center.x - zone.Center.x;
				float z = zones[i].Center.z - zone.Center.z;
				float distance = Mathf.Sqrt(x * x + z * z);
				// Too far off to reach the circle, or inside it without reaching it
				if (distance >= zone.Radius + reach || distance + reach <= zone.Radius)
				{
					continue;
				}
				if (distance + zone.Radius < reach)
				{
					return(outside);
				}
				float cosine = (zone.Radius * zone.Radius + distance * distance - reach * reach) / (2f * zone.Radius * distance);
				float half = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f));
				Cover(covered, Mathf.Repeat(Mathf.Atan2(x, z) - half, Turn), 2f * half);
			}
			covered.Sort((Arc a, Arc b) => a.Start.CompareTo(b.Start));
			float end = 0f;
			foreach (Arc arc in covered)
			{
				if (arc.Start > end)
				{
					outside.Add(new Arc { Start = end, Length = arc.Start - end });
				}
				end = Mathf.Max(end, arc.Start + arc.Length);
			}
			if (end < Turn)
			{
				outside.Add(new Arc { Start = end, Length = Turn - end });
			}
			return(outside);
		}

		/// <summary>
		/// Adds an arc to those covered, as two when it runs past the whole turn
		/// </summary>
		/// <param name="covered">The arcs covered, added to</param>
		/// <param name="start">The angle it starts at, from 0 up to a whole turn</param>
		/// <param name="length">How far around it goes</param>
		private static void Cover(List<Arc> covered, float start, float length)
		{
			float past = start + length - Turn;
			if (past > 0f)
			{
				covered.Add(new Arc { Start = 0f, Length = past });
				length = Turn - start;
			}
			covered.Add(new Arc { Start = start, Length = length });
		}

		/// <summary>
		/// Checks whether an angle is in any of a circle's arcs, or close by one
		/// </summary>
		/// <param name="arcs">The arcs</param>
		/// <param name="angle">The angle, any number of turns around</param>
		/// <param name="slack">How far past either end of an arc still counts</param>
		/// <returns>True when it is</returns>
		internal static bool Contains(List<Arc> arcs, float angle, float slack)
		{
			foreach (Arc arc in arcs)
			{
				if (Mathf.Repeat(angle - arc.Start + slack, Turn) <= arc.Length + 2f * slack)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether two lists hold exactly the same zones in the same order
		/// </summary>
		/// <param name="a">One list</param>
		/// <param name="b">The other</param>
		/// <returns>True when they do</returns>
		internal static bool SameZones(List<Village.Zone> a, List<Village.Zone> b)
		{
			if (a.Count != b.Count)
			{
				return(false);
			}
			for (int i = 0; i < a.Count; i++)
			{
				if (a[i].Radius != b[i].Radius || !a[i].Center.Equals(b[i].Center))
				{
					return(false);
				}
			}
			return(true);
		}
	}
}
