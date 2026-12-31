using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules a harbor's Fishers fish by (see MISTLANDS_CITIES.md's The Fisher) - what they catch, how fast they reel it
	/// in and which fishing spot they go to next
	/// </summary>
	internal static class HarborFishing
	{
		/// <summary>
		/// The prefab name of the rod they fish with
		/// </summary>
		internal const string Rod = "FishingRod";

		/// <summary>
		/// The fish that live in the Mistlands' water and bite at random - the anglerfish and the pufferfish
		/// </summary>
		internal static readonly string[] Kinds = { "Fish9", "Fish12" };

		/// <summary>
		/// How many raw fish a fish gives, and as many more for each of its stars, the most stars one has, and the odds of
		/// each star after the last, the game's own
		/// </summary>
		internal const int RawFish = 3;
		internal const int MostStars = 4;
		internal const float StarChance = 0.2f;

		/// <summary>
		/// Works out how many stars a fish that bites has
		/// </summary>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>How many, 0 to MostStars</returns>
		internal static int Stars(float roll)
		{
			int stars = 0;
			float chance = StarChance;
			while (stars < MostStars && roll < chance)
			{
				stars++;
				chance *= StarChance;
			}
			return(stars);
		}

		/// <summary>
		/// Works out how many raw fish a fish gives
		/// </summary>
		/// <param name="stars">Its stars</param>
		/// <returns>How many</returns>
		internal static int RawFrom(int stars)
		{
			return(RawFish * (stars + 1));
		}

		/// <summary>
		/// Picks the fishing spot a Fisher goes to next, at random among those it isn't at and no one else is, and stays
		/// where it is when there's no other
		/// </summary>
		/// <param name="count">How many spots there are</param>
		/// <param name="current">The number of the spot it's at, or -1</param>
		/// <param name="taken">Whether another Fisher has a spot</param>
		/// <param name="roll">A random number from 0 to 1</param>
		/// <returns>The spot's number, or -1 when there's none for it</returns>
		internal static int NextSpot(int count, int current, System.Predicate<int> taken, float roll)
		{
			List<int> free = new List<int>();
			for (int i = 0; i < count; i++)
			{
				if (i != current && !taken(i))
				{
					free.Add(i);
				}
			}
			return((free.Count > 0) ? free[Mathf.Min((int)(roll * free.Count), free.Count - 1)] : current);
		}

		/// <summary>
		/// Works out how fast a float is thrown for it to come down at a point
		/// </summary>
		/// <param name="from">Where it's let go</param>
		/// <param name="to">The point</param>
		/// <param name="time">How long it flies, in seconds</param>
		/// <param name="gravity">How fast it falls faster, in meters a second each second</param>
		/// <returns>Its velocity</returns>
		internal static Vector3 Throw(Vector3 from, Vector3 to, float time, float gravity)
		{
			return((to - from) / time + Vector3.up * (gravity * time / 2f));
		}
	}
}
