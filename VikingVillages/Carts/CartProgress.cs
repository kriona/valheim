using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Whether a viking pulling a cart is getting anywhere with it, how far it walks on without a snagged one, and which
	/// way behind it the cart is set down again (see VillageLife.CartPull)
	/// </summary>
	/// <remarks>
	/// The game's joint holds a cart's handle at its puller and unhooks a cart left a meter behind, so a snagged cart
	/// shows only by holding its puller in place. The times are passed in, so the rules can be tested outside the game
	/// </remarks>
	internal class CartProgress
	{
		/// <summary>
		/// How far a viking pulling a cart has to get within SnagTime seconds for the cart not to count as snagged, in
		/// meters
		/// </summary>
		internal const float SnagReach = 1.5f;
		internal const float SnagTime = 3f;

		/// <summary>
		/// How long the pull can go unnoted before it starts over, in seconds - longer means the viking stopped pulling for
		/// a while, as for a fight
		/// </summary>
		internal const float Gap = 1f;

		/// <summary>
		/// How far a viking walks on without a snagged cart before it's set down behind it, in meters - more than the 3.1m
		/// a cart reaches back from its handle, so all of it stands past what it snagged on
		/// </summary>
		internal const float WalkOnDistance = 4.5f;

		/// <summary>
		/// How far back along its way the point a cart is set down toward is, and the least it can be, in meters
		/// </summary>
		private const float BehindReach = 3f;
		private const float BehindLeast = 1f;

		/// <summary>
		/// Whether a pull is being followed, where the viking last got anywhere, when that was, and when it was last noted
		/// </summary>
		private bool started;
		private Vector3 from;
		private float since;
		private float notedAt;

		/// <summary>
		/// Forgets the pull, so the next note starts over
		/// </summary>
		internal void Reset()
		{
			started = false;
		}

		/// <summary>
		/// Notes where the viking is as it pulls a cart, starting over once it's SnagReach meters from where it last got
		/// anywhere, while it waits, and when the pull went unnoted for more than Gap seconds
		/// </summary>
		/// <param name="position">Where the viking stands</param>
		/// <param name="now">The time, in seconds</param>
		/// <param name="waiting">Whether it's standing still on purpose, like for its turn at a door</param>
		/// <returns>True when it hasn't got anywhere for SnagTime seconds, so its cart counts as snagged</returns>
		internal bool Snagged(Vector3 position, float now, bool waiting)
		{
			bool gap = (now - notedAt > Gap);
			notedAt = now;
			if (!started || gap || waiting || Across(position, from) >= SnagReach)
			{
				started = true;
				from = position;
				since = now;
				return(false);
			}
			return(now - since >= SnagTime);
		}

		/// <summary>
		/// Checks whether a viking that walked on without its snagged cart is far enough for it to be set down behind it
		/// </summary>
		/// <param name="snaggedAt">Where the viking stood as the cart snagged</param>
		/// <param name="position">Where it stands</param>
		/// <param name="there">Whether it's where it was pulling the cart to</param>
		/// <returns>True when it is</returns>
		internal static bool WalkedOn(Vector3 snaggedAt, Vector3 position, bool there)
		{
			return(there || Across(snaggedAt, position) >= WalkOnDistance);
		}

		/// <summary>
		/// Finds which way behind a viking its cart is set down, along the way it came - toward the last point of it
		/// BehindReach meters back, or with none that far, the farthest one looked through that's BehindLeast meters back
		/// </summary>
		/// <param name="trail">The points it walked, the latest last</param>
		/// <param name="position">Where it stands</param>
		/// <param name="fallback">The way when it hasn't walked that far</param>
		/// <returns>The way, from the viking</returns>
		internal static Vector3 Behind(List<Vector3> trail, Vector3 position, Vector3 fallback)
		{
			Vector3 behind = fallback;
			float farthest = BehindLeast;
			for (int i = trail.Count - 1; i >= 0; i--)
			{
				float back = Across(trail[i], position);
				if (back >= farthest)
				{
					behind = trail[i] - position;
					farthest = back;
				}
				if (back >= BehindReach)
				{
					break;
				}
			}
			return(behind);
		}

		/// <summary>
		/// Measures how far apart two points are across the ground
		/// </summary>
		/// <param name="a">One point</param>
		/// <param name="b">The other</param>
		/// <returns>The distance, in meters</returns>
		private static float Across(Vector3 a, Vector3 b)
		{
			return(new Vector2(a.x - b.x, a.z - b.z).magnitude);
		}
	}
}
