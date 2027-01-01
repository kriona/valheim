using System;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out when a viking held up on its walk stands under a deck its path starts on, like a village's dock, and
	/// which way it walks out from under it - the water under a dock leaves the navmesh no room, so the nearest navmesh,
	/// where the game starts its paths, is the deck over its head
	/// </summary>
	internal static class UnderDeck
	{
		/// <summary>
		/// How far over the viking's feet the nearest navmesh has to be to be over its head rather than a step up, in
		/// meters
		/// </summary>
		internal const float LeastAbove = 1.5f;

		/// <summary>
		/// How many ways out are looked along, how far apart the spots along each are and how far out they go, in meters
		/// </summary>
		internal const int Sides = 16;
		internal const float Step = 0.25f;
		internal const float Reach = 6f;

		/// <summary>
		/// How much the ground can rise or fall from one spot to the next for the viking to walk it, in meters
		/// </summary>
		internal const float StepMost = 0.3f;

		/// <summary>
		/// How much farther a viking walks for ground a meter less deep under water, in meters, so it comes out on the
		/// shore's side
		/// </summary>
		internal const float DepthWorth = 4f;

		/// <summary>
		/// How many spots out in the open are tried along each way before it's left
		/// </summary>
		internal const int OpenTries = 2;

		/// <summary>
		/// What ended the ways that lead nowhere, for the log
		/// </summary>
		internal struct Ends
		{
			public int Steep;
			public int Deep;
			public int NoRoom;
			public int Covered;
			public int NoGood;
		}

		/// <summary>
		/// Checks whether the navmesh nearest a viking is over its head
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="navmesh">The height of the nearest navmesh</param>
		/// <returns>True when it is</returns>
		internal static bool Overhead(float feet, float navmesh)
		{
			return(navmesh - feet >= LeastAbove);
		}

		/// <summary>
		/// How high over the ground a spot has to be to be on something built rather than the ground itself, in meters
		/// </summary>
		internal const float BuiltAbove = 0.5f;

		/// <summary>
		/// Checks whether a spot lies on something built out of the water, like a dock's deck or its stairs, rather than on
		/// the ground or the water's surface
		/// </summary>
		/// <param name="height">The spot's height</param>
		/// <param name="surface">The height the water's surface can reach on the navmesh</param>
		/// <param name="ground">The ground's height there</param>
		/// <returns>True when it does</returns>
		internal static bool OnDeck(float height, float surface, float ground)
		{
			return(height > surface && height - ground > BuiltAbove);
		}

		/// <summary>
		/// Checks whether a path starts on a deck a viking in the water can't get onto from where it is - any deck out of
		/// the water while it swims, and one over its head while it stands
		/// </summary>
		/// <param name="feet">The height of its feet</param>
		/// <param name="swimming">Whether it swims</param>
		/// <param name="start">The height the path starts at</param>
		/// <param name="surface">The height the water's surface can reach on the navmesh</param>
		/// <param name="ground">The ground's height where the path starts</param>
		/// <returns>True when it does</returns>
		internal static bool StartsOutOfReach(float feet, bool swimming, float start, float surface, float ground)
		{
			return(OnDeck(start, surface, ground) && (swimming || Overhead(feet, start)));
		}

		/// <summary>
		/// Finds where a viking walks out from under a deck to. It looks along each of the Sides ways, a Step at a time,
		/// until the ground gets too steep, has to be swum or leaves no room for a body, for the first good spot out in
		/// the open, and picks the one that's nearest, counting each meter of water over a spot as DepthWorth meters
		/// more
		/// </summary>
		/// <param name="feet">Where the viking stands</param>
		/// <param name="water">The water's height</param>
		/// <param name="ground">The ground's height at a point, by its x and z</param>
		/// <param name="swims">Checks whether a spot on the ground has to be swum</param>
		/// <param name="room">Checks whether a body has room at a spot on the ground</param>
		/// <param name="open">Checks whether a spot on the ground has nothing over it</param>
		/// <param name="good">Checks whether an open spot is one to walk on from, like one on the navmesh</param>
		/// <param name="spot">Set to the spot picked, on the ground, or to where the viking stands when there's none</param>
		/// <param name="ends">Set to what ended the ways that lead nowhere</param>
		/// <returns>True when there's a way out</returns>
		internal static bool WayOut(Vector3 feet, float water, Func<float, float, float> ground, Func<Vector3, bool> swims, Func<Vector3, bool> room, Func<Vector3, bool> open, Func<Vector3, bool> good, out Vector3 spot, out Ends ends)
		{
			spot = feet;
			ends = new Ends();
			bool found = false;
			float best = float.MaxValue;
			int steps = Mathf.RoundToInt(Reach / Step);
			for (int side = 0; side < Sides; side++)
			{
				float angle = side * Mathf.PI * 2f / Sides;
				float height = feet.y;
				int tries = 0;
				bool ended = false;
				for (int i = 1; i <= steps && !ended; i++)
				{
					float along = i * Step;
					Vector3 at = new Vector3(feet.x + Mathf.Cos(angle) * along, 0f, feet.z + Mathf.Sin(angle) * along);
					at.y = ground(at.x, at.z);
					ended = true;
					if (Mathf.Abs(at.y - height) > StepMost)
					{
						ends.Steep++;
					}
					else if (swims(at))
					{
						ends.Deep++;
					}
					else if (!room(at))
					{
						ends.NoRoom++;
					}
					else if (!open(at))
					{
						ended = false;
					}
					else if (good(at))
					{
						float cost = along + Mathf.Max(0f, water - at.y) * DepthWorth;
						if (cost < best)
						{
							best = cost;
							spot = at;
							found = true;
						}
					}
					else
					{
						tries++;
						ended = (tries >= OpenTries);
						if (ended)
						{
							ends.NoGood++;
						}
					}
					height = at.y;
				}
				if (!ended)
				{
					ends.Covered++;
				}
			}
			return(found);
		}
	}
}
