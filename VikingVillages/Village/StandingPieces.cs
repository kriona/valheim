using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Where the building pieces standing across a village are, kept by prefab and by the square of the ground each
	/// stands over, so a noted piece is matched only against the pieces of its prefab in the squares around where it
	/// stood (see VillageRecords.Stands) rather than every piece of its prefab in the village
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
			int x = Cell(noted.x);
			int z = Cell(noted.z);
			if (InCell(prefab, x, z, noted))
			{
				return(true);
			}
			for (int dx = -1; dx <= 1; dx++)
			{
				for (int dz = -1; dz <= 1; dz++)
				{
					if ((dx != 0 || dz != 0) && InCell(prefab, x + dx, z + dz, noted))
					{
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a piece of a prefab standing in one square of the ground is taken for one noted (see
		/// VillageRecords.Matches)
		/// </summary>
		/// <param name="prefab">The prefab's hash</param>
		/// <param name="x">The square's index east</param>
		/// <param name="z">The square's index north</param>
		/// <param name="noted">Where the piece was noted</param>
		/// <returns>True when one is</returns>
		private bool InCell(int prefab, int x, int z, Vector3 noted)
		{
			if (!cells.TryGetValue((prefab, x, z), out List<Vector3> positions))
			{
				return(false);
			}
			foreach (Vector3 position in positions)
			{
				if (VillageRecords.Matches(noted, position))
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
