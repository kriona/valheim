using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The rules for where a viking stands to use something - how good a spot is, which spots around a thing are tried
	/// and in what order, and how long what was found is kept (see VillageLife.FindStand)
	/// </summary>
	internal static class StandRules
	{
		/// <summary>
		/// How a spot is reached - not at all, only by a way that leaves the thing's house, or from the floor of the
		/// thing's house without leaving it. A spot to use something outdoors is reached from the open ground, which
		/// counts as Inside
		/// </summary>
		internal enum Way
		{
			None,
			Outside,
			Inside
		}

		/// <summary>
		/// How good a spot to use something from is, worst first - none at all, one reached only by leaving the thing's
		/// house, one on its house's floor but near a fire's flames, and one with nothing wrong with it
		/// </summary>
		internal enum Rank
		{
			None,
			LeavesHouse,
			ByFire,
			Good
		}

		/// <summary>
		/// How far across the ground from a spot tried the navmesh nearest it can be and still be that spot, in meters
		/// </summary>
		internal const float Snap = 0.5f;

		/// <summary>
		/// How near a spot already tried another can be without being tried itself, in meters
		/// </summary>
		internal const float SameSpot = 0.3f;

		/// <summary>
		/// How far out from a crafting station the spots around it are, in meters, the nearer first, and how far to either
		/// side of its front or back they turn, in degrees
		/// </summary>
		private static readonly float[] StationOuts = { 1f, 1.4f };
		private static readonly float[] StationTurns = { 0f, 30f, -30f, 60f, -60f };

		/// <summary>
		/// How far apart vikings and players working at one crafting station stand, in meters - just under the 1 meter
		/// between two spots 1 meter out from it and 60 degrees apart - and how far above or below a spot someone on
		/// another floor stands without being in its way
		/// </summary>
		internal const float StandApart = 0.9f;
		private const float OtherFloor = 1.5f;

		/// <summary>
		/// How far out from a chest, oven or other thing with no front to use it from the spots around it are, in meters
		/// </summary>
		internal const float RingOut = 1.25f;

		/// <summary>
		/// How far out the spots around a thing on a table are when none RingOut out from it will do, in meters - past an
		/// open gate's leaf that fills the gap beside the table
		/// </summary>
		internal const float RingFar = 1.8f;

		/// <summary>
		/// How long a good spot is kept before it's looked for again, a worse one or none, and one looked for where there
		/// was no floor at all, as before the navmesh there is built, in seconds - and the least time between two looks
		/// for a thing that moved or whose spot couldn't be walked to
		/// </summary>
		private const float GoodLife = 120f;
		private const float PoorLife = 30f;
		private const float NoFloorLife = 5f;
		private const float StaleLife = 1f;

		/// <summary>
		/// Works out how good a spot is that the thing is in reach from
		/// </summary>
		/// <param name="way">How it's reached</param>
		/// <param name="clear">Whether it keeps clear of every fire's flames (see FireSafety.ClearOfFires)</param>
		/// <returns>How good it is</returns>
		internal static Rank RankOf(Way way, bool clear)
		{
			if (way == Way.None)
			{
				return(Rank.None);
			}
			if (way == Way.Outside)
			{
				return(Rank.LeavesHouse);
			}
			return(clear ? Rank.Good : Rank.ByFire);
		}

		/// <summary>
		/// Checks whether the navmesh found nearest a spot tried is that spot's floor
		/// </summary>
		/// <param name="spot">The spot tried</param>
		/// <param name="floor">The navmesh nearest it</param>
		/// <param name="rise">How far above or below the spot it can lie, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool OnFloor(Vector3 spot, Vector3 floor, float rise)
		{
			return(Utils.DistanceXZ(spot, floor) <= Snap && Mathf.Abs(floor.y - spot.y) <= rise);
		}

		/// <summary>
		/// Checks whether the spot to use something from is looked for again
		/// </summary>
		/// <param name="age">How long ago it was looked for, in seconds</param>
		/// <param name="rank">How good the spot found was</param>
		/// <param name="anyFloor">Whether any spot tried had floor</param>
		/// <param name="stale">Whether the thing has moved since, or a walk to the spot failed</param>
		/// <returns>True when it is</returns>
		internal static bool LooksAgain(float age, Rank rank, bool anyFloor, bool stale)
		{
			if (stale)
			{
				return(age >= StaleLife);
			}
			if (rank == Rank.Good)
			{
				return(age >= GoodLife);
			}
			return(age >= (anyFloor ? PoorLife : NoFloorLife));
		}

		/// <summary>
		/// Lists the spots tried to work at a crafting station from, in order - in front of it, the way it faces, near and
		/// then farther out, turning to either side, then the same behind it, and then at its ends
		/// </summary>
		/// <param name="at">Where the station stands</param>
		/// <param name="forward">The way it faces, flat and a meter long</param>
		/// <returns>The spots, at the station's height</returns>
		internal static List<Vector3> StationSpots(Vector3 at, Vector3 forward)
		{
			List<Vector3> spots = new List<Vector3>();
			foreach (Vector3 facing in new[] { forward, -forward })
			{
				foreach (float turn in StationTurns)
				{
					foreach (float distance in StationOuts)
					{
						spots.Add(at + Turn(facing, turn) * distance);
					}
				}
			}
			foreach (float turn in new[] { 90f, -90f })
			{
				foreach (float distance in StationOuts)
				{
					spots.Add(at + Turn(forward, turn) * distance);
				}
			}
			return(spots);
		}

		/// <summary>
		/// Checks whether a spot leaves room for others - none of them within StandApart of it on its floor
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="others">Where the others stand, or are on their way to stand</param>
		/// <returns>True when it does</returns>
		internal static bool Clear(Vector3 spot, List<Vector3> others)
		{
			return(!others.Exists((Vector3 other) => Utils.DistanceXZ(spot, other) < StandApart && Mathf.Abs(spot.y - other.y) < OtherFloor));
		}

		/// <summary>
		/// Picks the spot a viking works at a crafting station from - the first with room for it beside the others there
		/// (see Clear)
		/// </summary>
		/// <param name="spots">The spots found, the station's front first</param>
		/// <param name="others">Where the others stand, or are on their way to stand</param>
		/// <returns>The spot's index, or -1 when they're all taken</returns>
		internal static int FreeSpot(List<Vector3> spots, List<Vector3> others)
		{
			return(spots.FindIndex((Vector3 spot) => Clear(spot, others)));
		}

		/// <summary>
		/// Lists the spots tried around a thing on one floor - in front of it first and then turning to either side around
		/// to behind it (see FireSafety.SpotSides)
		/// </summary>
		/// <param name="at">Where the thing stands</param>
		/// <param name="forward">The way it faces, flat and a meter long</param>
		/// <param name="height">The floor's height</param>
		/// <param name="distance">How far out from it they are, in meters - RingOut or RingFar</param>
		/// <returns>The spots</returns>
		internal static List<Vector3> RingSpots(Vector3 at, Vector3 forward, float height, float distance = RingOut)
		{
			Vector3 middle = new Vector3(at.x, height, at.z);
			return(FireSafety.SpotSides(forward).ConvertAll((Vector3 side) => middle + side * distance));
		}

		/// <summary>
		/// Lists the heights under a thing its floor is looked for at besides the floors already found by it, as for a
		/// feast on a table whose top is the only floor found
		/// </summary>
		/// <param name="height">The thing's height</param>
		/// <param name="drops">How far below the thing to look, in meters, 0 for level with it</param>
		/// <param name="found">The heights of the floors already found</param>
		/// <param name="rise">How far above or below a height its floor can lie, in meters</param>
		/// <returns>The heights below the thing with no floor found within the rise of them, in the drops' order</returns>
		internal static List<float> LowerFloors(float height, float[] drops, List<float> found, float rise)
		{
			List<float> lower = new List<float>();
			foreach (float drop in drops)
			{
				float floor = height - drop;
				if (drop > 0f && !found.Exists((float other) => Mathf.Abs(other - floor) < rise))
				{
					lower.Add(floor);
				}
			}
			return(lower);
		}

		/// <summary>
		/// Turns a direction on the ground
		/// </summary>
		/// <param name="direction">The direction, flat</param>
		/// <param name="angle">How far to turn it, in degrees</param>
		/// <returns>It turned</returns>
		private static Vector3 Turn(Vector3 direction, float angle)
		{
			float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
			float sin = Mathf.Sin(angle * Mathf.Deg2Rad);
			return(new Vector3(direction.x * cos - direction.z * sin, 0f, direction.x * sin + direction.z * cos));
		}

		/// <summary>
		/// Finds the patch of floor most of a house's floor samples lie on - comparing each only with one sample of each
		/// patch found so far, and stopping once a patch holds more than half of them
		/// </summary>
		/// <param name="count">How many samples there are</param>
		/// <param name="joined">Whether there's a way between two samples, given their indexes</param>
		/// <returns>The index of a sample on the patch, or -1 when there are no samples</returns>
		internal static int LargestPatch(int count, System.Func<int, int, bool> joined)
		{
			List<int> firsts = new List<int>();
			List<int> sizes = new List<int>();
			int largest = -1;
			for (int i = 0; i < count; i++)
			{
				int patch = firsts.FindIndex((int first) => joined(first, i));
				if (patch < 0)
				{
					patch = firsts.Count;
					firsts.Add(i);
					sizes.Add(0);
				}
				sizes[patch]++;
				if (largest < 0 || sizes[patch] > sizes[largest])
				{
					largest = patch;
				}
				if (sizes[largest] * 2 > count)
				{
					break;
				}
			}
			return((largest >= 0) ? firsts[largest] : -1);
		}
	}
}
