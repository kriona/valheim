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
		/// How far past its body's width a viking sliding round what it's pressed against keeps from it, how far across
		/// it slides, and how far from where it touches it the path's way on is looked for, in meters (see SlideAround)
		/// </summary>
		internal const float SlideClear = 0.05f;
		internal const float SlideStep = 0.5f;
		internal const float SlideLook = 1.5f;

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
		/// Finds where the way on lies for a wedged viking sliding round what it's pressed against (see SlideAround) - the
		/// first point of its path past the next corner at least SlideLook from where it touches it, seen from above, or
		/// else the path's last point, or where it's going when its path ends at the corner. The corner itself can lie
		/// right at what it's pressed against, and says nothing of which side the way goes round
		/// </summary>
		/// <param name="path">The viking's path, its next corner first</param>
		/// <param name="contact">Where it touches what it's pressed against</param>
		/// <param name="target">Where it's going</param>
		/// <returns>The point the way on lies toward</returns>
		internal static Vector3 WayOn(IList<Vector3> path, Vector3 contact, Vector3 target)
		{
			for (int i = 1; i < path.Count; i++)
			{
				if (Level(path[i], contact) >= SlideLook)
				{
					return(path[i]);
				}
			}
			return((path.Count > 1) ? path[path.Count - 1] : target);
		}

		/// <summary>
		/// Works out where a wedged viking with nowhere clear to step slides to round what it's pressed against - out from
		/// where it touches it to its body's width and SlideClear past, and SlideStep across, to the side its way on lies.
		/// A viking pressed head-on into a piece's corner, like a chair's back, walks across the corner rather than into
		/// it, and one against a flat side walks along it
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="contact">Where it touches what it's pressed against</param>
		/// <param name="wayOn">Where its way on lies (see WayOn)</param>
		/// <param name="body">How wide its body is from its middle, in meters</param>
		/// <param name="spot">Set to the spot, at the height the viking stands, or to where it stands when there's none</param>
		/// <returns>False when it stands right at the contact, seen from above, with no telling which way is out</returns>
		internal static bool SlideAround(Vector3 from, Vector3 contact, Vector3 wayOn, float body, out Vector3 spot)
		{
			spot = from;
			Vector2 outward = new Vector2(from.x - contact.x, from.z - contact.z);
			if (outward.sqrMagnitude < 0.0001f)
			{
				return(false);
			}
			outward /= outward.magnitude;
			Vector2 across = new Vector2(-outward.y, outward.x);
			Vector2 way = new Vector2(wayOn.x - from.x, wayOn.z - from.z);
			if (Vector2.Dot(across, way) < 0f)
			{
				across = -across;
			}
			float reach = body + SlideClear;
			spot = new Vector3(contact.x + outward.x * reach + across.x * SlideStep, from.y, contact.z + outward.y * reach + across.y * SlideStep);
			return(true);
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
