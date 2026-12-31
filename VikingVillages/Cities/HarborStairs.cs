using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A harbor blueprint's black marble stair with a tall marble pillar right under it, like those at the foot of
	/// Gate.blueprint's landing, which carries on down, stair and pillar, until the ground covers it
	/// </summary>
	internal class HarborStairs
	{
		private const string StairPrefab = "blackmarble_stair";

		/// <summary>
		/// How far a stair runs, how far it comes down over that, how high each of its steps is, and half its run and its
		/// width, in meters. Its origin is in the middle of its underside, and it comes down the way it faces
		/// </summary>
		internal const float Run = 2f;
		internal const float Drop = 1f;
		private const float StepHeight = 0.125f;
		internal const float HalfRun = Run / 2f;
		internal const float HalfWidth = 1f;

		/// <summary>
		/// How far off a piece can be and still count as in its place, in meters
		/// </summary>
		private const float Near = 0.1f;

		/// <summary>
		/// The most stairs added under one
		/// </summary>
		internal const int MostAdded = 20;

		/// <summary>
		/// How far out the added stairs can reach, in meters
		/// </summary>
		internal const float Reach = MostAdded * Run;

		private readonly VillageBlueprints.Part stair;
		private readonly VillageBlueprints.Part pillar;

		/// <summary>
		/// The way the stair comes down, level and 1 long
		/// </summary>
		internal readonly Vector3 Outward;

		/// <summary>
		/// Where the first stair added under it goes
		/// </summary>
		internal Vector3 Next => stair.Position + Offset(Outward, 1);

		/// <summary>
		/// Notes a stair and the pillar under it
		/// </summary>
		/// <param name="stair">The stair</param>
		/// <param name="pillar">The pillar</param>
		private HarborStairs(VillageBlueprints.Part stair, VillageBlueprints.Part pillar)
		{
			this.stair = stair;
			this.pillar = pillar;
			Outward = WayDown(stair);
		}

		/// <summary>
		/// Finds the stairs that carry on down - each with a tall pillar holding it up and no stair drawn below it
		/// </summary>
		/// <param name="parts">The pieces</param>
		/// <returns>The stairs, in the pieces' order</returns>
		internal static List<HarborStairs> Find(List<VillageBlueprints.Part> parts)
		{
			List<HarborStairs> found = new List<HarborStairs>();
			foreach (VillageBlueprints.Part stair in parts)
			{
				if (stair.Prefab != StairPrefab)
				{
					continue;
				}
				Vector3 middle = stair.Position + Vector3.down * HarborTryLayout.HalfPillar;
				VillageBlueprints.Part pillar = parts.Find((VillageBlueprints.Part part) => HarborTryLayout.IsPillar(part) && Vector3.Distance(part.Position, middle) < Near);
				Vector3 next = stair.Position + Offset(WayDown(stair), 1);
				if (pillar != null && !parts.Exists((VillageBlueprints.Part part) => part.Prefab == StairPrefab && Vector3.Distance(part.Position, next) < Near))
				{
					found.Add(new HarborStairs(stair, pillar));
				}
			}
			return(found);
		}

		/// <summary>
		/// Carries the stair on down, a stair and pillar at a time, up to the first stair the ground covers
		/// </summary>
		/// <param name="ground">Gives the ground's height at a spot, or null where it isn't known</param>
		/// <param name="added">The stairs and pillars to build, added to</param>
		/// <returns>Null once the ground covers the next stair, or the spot of the one where the ground isn't known or
		/// that's one more than MostAdded</returns>
		internal Vector3? CarryOn(System.Func<Vector3, float?> ground, List<VillageBlueprints.Part> added)
		{
			for (int i = 1; ; i++)
			{
				Vector3 offset = Offset(Outward, i);
				Vector3 spot = stair.Position + offset;
				bool? covered = Covered(spot, Outward, ground);
				if (covered == true)
				{
					return(null);
				}
				if (covered == null || i > MostAdded)
				{
					return(spot);
				}
				added.Add(new VillageBlueprints.Part { Prefab = stair.Prefab, Position = spot, Rotation = stair.Rotation });
				added.Add(new VillageBlueprints.Part { Prefab = pillar.Prefab, Position = pillar.Position + offset, Rotation = pillar.Rotation });
			}
		}

		/// <summary>
		/// Checks whether a piece is a black marble stair
		/// </summary>
		/// <param name="part">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool IsStair(VillageBlueprints.Part part)
		{
			return(part.Prefab == StairPrefab);
		}

		/// <summary>
		/// Checks whether the ground covers every step of a stair where it stands
		/// </summary>
		/// <param name="stair">The stair</param>
		/// <param name="ground">Gives the ground's height at a spot, or null where it isn't known</param>
		/// <returns>True when it does, or null when some of the ground isn't known</returns>
		internal static bool? Covered(VillageBlueprints.Part stair, System.Func<Vector3, float?> ground)
		{
			return(Covered(stair.Position, WayDown(stair), ground));
		}

		/// <summary>
		/// Checks whether the ground covers every step of a stair, at its middle, corners and the middles of its sides
		/// </summary>
		/// <param name="spot">Where the stair goes</param>
		/// <param name="outward">The way it comes down, level and 1 long</param>
		/// <param name="ground">Gives the ground's height at a spot, or null where it isn't known</param>
		/// <returns>True when it does, or null when some of the ground isn't known</returns>
		private static bool? Covered(Vector3 spot, Vector3 outward, System.Func<Vector3, float?> ground)
		{
			Vector3 side = new Vector3(outward.z, 0f, -outward.x);
			bool covered = true;
			for (int along = -1; along <= 1; along++)
			{
				float top = spot.y + Mathf.Min(Drop, Drop * (1 - along) / 2f + StepHeight);
				for (int across = -1; across <= 1; across++)
				{
					float? height = ground(spot + outward * (along * Run / 2f) + side * (across * HalfWidth));
					if (height == null)
					{
						return(null);
					}
					covered &= height.Value >= top;
				}
			}
			return(covered);
		}

		/// <summary>
		/// Works out the way a stair comes down
		/// </summary>
		/// <param name="stair">The stair</param>
		/// <returns>The way, level and 1 long</returns>
		private static Vector3 WayDown(VillageBlueprints.Part stair)
		{
			Vector3 way = stair.Rotation * Vector3.forward;
			way.y = 0f;
			return(way.normalized);
		}

		/// <summary>
		/// Works out how far a stair further down is from the first
		/// </summary>
		/// <param name="outward">The way they come down</param>
		/// <param name="count">How many stairs further down it is</param>
		/// <returns>The way there</returns>
		private static Vector3 Offset(Vector3 outward, int count)
		{
			return((outward * Run + Vector3.down * Drop) * count);
		}
	}
}
