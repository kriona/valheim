using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out when a viking held up on its walk is wedged against something built, like a chair it cut the corner of,
	/// and where around it to step to first - the straight way from where it stands to its path's next corner leaves the
	/// navmesh right away, so it stands at or just past the navmesh's edge with the piece between it and the corner, and
	/// walking straight at the corner only presses it against the piece
	/// </summary>
	internal static class Sidesteps
	{
		/// <summary>
		/// How soon along the straight way to its path's next corner the way can leave the navmesh for the viking to count
		/// as wedged, in meters - further on, something ahead of it holds it up rather than what it stands against
		/// </summary>
		internal const float WedgeLeave = 0.3f;

		/// <summary>
		/// How far from the viking the spots it looks at stepping to stand, in meters, and how many there are at each
		/// </summary>
		internal static readonly float[] Reaches = { 0.5f, 0.9f };
		internal const int Sides = 8;

		/// <summary>
		/// How far from the viking, seen from above, a spot has to be to be worth stepping to, in meters - a spot nearer
		/// leaves it where it's wedged
		/// </summary>
		internal const float MinStep = 0.25f;

		/// <summary>
		/// Checks whether a viking held up on its walk is wedged - the straight way to its path's next corner leaving the
		/// navmesh within WedgeLeave of where it stands
		/// </summary>
		/// <param name="leaves">Whether the straight way to the corner leaves the navmesh</param>
		/// <param name="along">How far along the way it leaves it, in meters</param>
		/// <returns>True when it's wedged</returns>
		internal static bool Wedged(bool leaves, float along)
		{
			return(leaves && along <= WedgeLeave);
		}

		/// <summary>
		/// Works out the spots around a viking it looks at stepping to - Sides of them, evenly spaced and starting
		/// toward +x, at each of the Reaches, nearest first, all at the height it stands at
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <returns>The spots</returns>
		internal static List<Vector3> Ring(Vector3 from)
		{
			List<Vector3> spots = new List<Vector3>();
			foreach (float reach in Reaches)
			{
				for (int i = 0; i < Sides; i++)
				{
					float angle = i * Mathf.PI * 2f / Sides;
					spots.Add(new Vector3(from.x + Mathf.Cos(angle) * reach, from.y, from.z + Mathf.Sin(angle) * reach));
				}
			}
			return(spots);
		}

		/// <summary>
		/// Picks the spot a wedged viking steps to from the ones it has room to step to - the one nearest its path's next
		/// corner, seen from above, passing over any within MinStep of it
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="corner">Its path's next corner</param>
		/// <param name="clear">The spots it has room to step to, with a straight way on to the corner over the navmesh</param>
		/// <param name="step">Set to the spot picked, or to where it stands when none is</param>
		/// <returns>True when one is picked</returns>
		internal static bool Pick(Vector3 from, Vector3 corner, IList<Vector3> clear, out Vector3 step)
		{
			step = from;
			bool found = false;
			float best = float.MaxValue;
			foreach (Vector3 spot in clear)
			{
				if (Level(spot, from) < MinStep)
				{
					continue;
				}
				float toCorner = Level(spot, corner);
				if (toCorner < best)
				{
					best = toCorner;
					step = spot;
					found = true;
				}
			}
			return(found);
		}

		/// <summary>
		/// Measures how far apart two points are seen from above
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Level(Vector3 a, Vector3 b)
		{
			return(new Vector2(a.x - b.x, a.z - b.z).magnitude);
		}
	}
}
