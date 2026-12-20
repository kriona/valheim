using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Remembers the points a path search found cut off from where it started - on a patch of navmesh of their own,
	/// like a spot behind a pen's shut gate - for a while, so the next search toward one near them is started from
	/// that end, which runs out of navmesh at once (see PathSearch.EndsWithin)
	/// </summary>
	internal sealed class CutOffTargets
	{
		/// <summary>
		/// A point remembered and when it's forgotten
		/// </summary>
		private struct Entry
		{
			public Vector3 Point;
			public float Until;
		}

		/// <summary>
		/// The points remembered
		/// </summary>
		private readonly List<Entry> entries = new List<Entry>();

		/// <summary>
		/// How near a point has to be to one remembered to count as it, in meters
		/// </summary>
		private readonly float reach;

		/// <summary>
		/// How long a point is remembered, in seconds
		/// </summary>
		private readonly float life;

		/// <summary>
		/// Makes an empty list of points
		/// </summary>
		/// <param name="reach">How near a point has to be to one remembered to count as it, in meters</param>
		/// <param name="life">How long a point is remembered, in seconds</param>
		public CutOffTargets(float reach, float life)
		{
			this.reach = reach;
			this.life = life;
		}

		/// <summary>
		/// How many points are remembered, those whose time ran out but haven't been dropped yet included
		/// </summary>
		public int Count
		{
			get
			{
				return(entries.Count);
			}
		}

		/// <summary>
		/// Checks whether a point is within reach of one remembered whose time hasn't run out
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it is</returns>
		public bool Near(Vector3 point, float now)
		{
			foreach (Entry entry in entries)
			{
				if (now < entry.Until && Vector3.Distance(entry.Point, point) <= reach)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Remembers a point for the list's life from now, dropping the points whose time ran out and any within reach of
		/// it
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="now">The time now, in seconds</param>
		public void Note(Vector3 point, float now)
		{
			entries.RemoveAll((Entry each) => now >= each.Until || Vector3.Distance(each.Point, point) <= reach);
			entries.Add(new Entry { Point = point, Until = now + life });
		}

		/// <summary>
		/// Forgets the points within reach of a point
		/// </summary>
		/// <param name="point">The point</param>
		public void Forget(Vector3 point)
		{
			entries.RemoveAll((Entry each) => Vector3.Distance(each.Point, point) <= reach);
		}
	}
}
