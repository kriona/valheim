using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where the building pieces standing across a village are, kept by prefab and by the square of the ground each
	/// stands over, so a noted piece is matched only against the pieces of its prefab in the squares around where it
	/// stood (see VillageRecords.Stands) rather than every piece of its prefab in the village. Filled with where a
	/// village's pieces were noted instead, it matches a piece standing against the noted pieces the same way (see
	/// HasNotedFor)
	/// </summary>
	internal class StandingPieces
	{
		/// <summary>
		/// The side of a square of the ground the pieces are kept by, in meters - as far as a piece can stand from where
		/// one was noted, seen from above, and still be it (see VillageRecords.Matches), so the noted piece's own square
		/// and the eight around it hold every piece that can be it
		/// </summary>
		internal const float CellSize = VillageRecords.MatchReach;

		/// <summary>
		/// The pieces standing, by prefab and square
		/// </summary>
		private readonly Dictionary<(int Prefab, int X, int Z), List<Vector3>> cells = new Dictionary<(int Prefab, int X, int Z), List<Vector3>>();

		/// <summary>
		/// Forgets the pieces noted, keeping each square's list to fill again - a village's pieces are found every few
		/// seconds and mostly stand over the same squares each time
		/// </summary>
		public void Clear()
		{
			foreach (List<Vector3> positions in cells.Values)
			{
				positions.Clear();
			}
		}

		/// <summary>
		/// Notes a piece standing
		/// </summary>
		/// <param name="prefab">Its prefab's hash</param>
		/// <param name="position">Where it stands</param>
		public void Add(int prefab, Vector3 position)
		{
			(int Prefab, int X, int Z) key = (prefab, Cell(position.x), Cell(position.z));
			if (!cells.TryGetValue(key, out List<Vector3> positions))
			{
				positions = new List<Vector3>();
				cells[key] = positions;
			}
			positions.Add(position);
		}

		/// <summary>
		/// Checks whether a piece of a prefab stands where one was noted (see VillageRecords.Matches) - looking in the
		/// noted spot's own square first, where a piece standing just where it was noted is, then the eight around it
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="noted">Where the piece was noted</param>
		/// <returns>True when one does</returns>
		public bool Has(int prefab, Vector3 noted)
		{
			return(Around(prefab, noted, false));
		}

		/// <summary>
		/// Checks whether a piece of a prefab standing somewhere is taken for one noted here, when what's kept is where a
		/// village's pieces were noted (see VillageRecords.Matches) - looking in its own square first, then the eight
		/// around it
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="standing">Where the piece stands</param>
		/// <returns>True when one noted is taken for it</returns>
		public bool HasNotedFor(int prefab, Vector3 standing)
		{
			return(Around(prefab, standing, true));
		}

		/// <summary>
		/// Checks the square of the ground a spot lies in, then the eight around it, for a piece of a prefab matching it
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="spot">The spot</param>
		/// <param name="keptNoted">Whether what's kept is where pieces were noted and the spot is where one stands,
		/// rather than the other way around</param>
		/// <returns>True when one matches</returns>
		private bool Around(int prefab, Vector3 spot, bool keptNoted)
		{
			int x = Cell(spot.x);
			int z = Cell(spot.z);
			if (InCell(prefab, x, z, spot, keptNoted))
			{
				return(true);
			}
			for (int dx = -1; dx <= 1; dx++)
			{
				for (int dz = -1; dz <= 1; dz++)
				{
					if ((dx != 0 || dz != 0) && InCell(prefab, x + dx, z + dz, spot, keptNoted))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a piece of a prefab kept in one square of the ground matches a spot (see
		/// VillageRecords.Matches) - a piece standing taken for one noted at the spot, or, when what's kept is where
		/// pieces were noted, one noted taken for a piece standing at the spot
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="x">The square's index east</param>
		/// <param name="z">The square's index north</param>
		/// <param name="spot">The spot</param>
		/// <param name="keptNoted">Whether what's kept is where pieces were noted and the spot is where one stands</param>
		/// <returns>True when one matches</returns>
		private bool InCell(int prefab, int x, int z, Vector3 spot, bool keptNoted)
		{
			if (!cells.TryGetValue((prefab, x, z), out List<Vector3> positions))
			{
				return(false);
			}
			foreach (Vector3 position in positions)
			{
				if ((keptNoted ? VillageRecords.Matches(prefab, position, spot) : VillageRecords.Matches(prefab, spot, position)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the square of the ground a coordinate lies in, along one axis
		/// </summary>
		/// <param name="coordinate">The coordinate, in meters</param>
		/// <returns>The square's index along the axis</returns>
		private static int Cell(float coordinate)
		{
			return(Mathf.FloorToInt(coordinate / CellSize));
		}
	}
}
