using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds the marble pieces of a harbor that the ground covers whole, like the pillars under the last stairs down to
	/// the shore, which nobody would see. Whatever stands on one is on the ground too, so it doesn't need the piece to
	/// hold it up
	/// </summary>
	internal static class HarborBuried
	{
		private const string Marble = "marble";

		/// <summary>
		/// The farthest apart the ground over a piece is checked, less than the meter between the ground's own points, and
		/// how far over the piece it has to be everywhere, in meters
		/// </summary>
		private const float Step = 0.5f;
		private const float Cover = 0.05f;

		/// <summary>
		/// Takes the buried marble pieces out of a layout
		/// </summary>
		/// <param name="parts">The layout's pieces, the buried ones removed</param>
		/// <param name="sizeOf">Gives a piece's size around its origin before it's turned, or null when it isn't known</param>
		/// <param name="ground">Gives the ground's height at a spot in the layout, or null where it isn't known</param>
		/// <returns>How many were taken out</returns>
		internal static int TakeOut(List<VillageBlueprints.Part> parts, System.Func<VillageBlueprints.Part, Bounds?> sizeOf, System.Func<Vector3, float?> ground)
		{
			return(parts.RemoveAll((VillageBlueprints.Part part) => IsBuried(part, sizeOf, ground)));
		}

		/// <summary>
		/// Checks whether a piece is marble with the ground over all of it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="sizeOf">Gives a piece's size (see TakeOut)</param>
		/// <param name="ground">Gives the ground's height (see TakeOut)</param>
		/// <returns>True when it is, and false when its size or some of the ground isn't known</returns>
		private static bool IsBuried(VillageBlueprints.Part part, System.Func<VillageBlueprints.Part, Bounds?> sizeOf, System.Func<Vector3, float?> ground)
		{
			if (part.Prefab.IndexOf(Marble, System.StringComparison.OrdinalIgnoreCase) < 0)
			{
				return(false);
			}
			if (HarborStairs.IsStair(part))
			{
				return(HarborStairs.Covered(part, ground) == true);
			}
			Bounds? size = sizeOf(part);
			return(size != null && Covered(part, size.Value, ground));
		}

		/// <summary>
		/// Checks whether the ground is over the top of a piece everywhere above it
		/// </summary>
		/// <param name="part">The piece</param>
		/// <param name="size">Its size around its origin, before it's turned</param>
		/// <param name="ground">Gives the ground's height (see TakeOut)</param>
		/// <returns>True when it is</returns>
		private static bool Covered(VillageBlueprints.Part part, Bounds size, System.Func<Vector3, float?> ground)
		{
			Vector3 min = Vector3.one * float.MaxValue;
			Vector3 max = Vector3.one * float.MinValue;
			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 way = new Vector3((((corner & 1) != 0) ? 1f : -1f), (((corner & 2) != 0) ? 1f : -1f), (((corner & 4) != 0) ? 1f : -1f));
				Vector3 point = part.Position + part.Rotation * (size.center + Vector3.Scale(size.extents, way));
				min = Vector3.Min(min, point);
				max = Vector3.Max(max, point);
			}
			int across = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / Step));
			int along = Mathf.Max(1, Mathf.CeilToInt((max.z - min.z) / Step));
			for (int i = 0; i <= across; i++)
			{
				for (int j = 0; j <= along; j++)
				{
					float? height = ground(new Vector3(Mathf.Lerp(min.x, max.x, (float)i / across), max.y, Mathf.Lerp(min.z, max.z, (float)j / along)));
					if (height == null || height.Value < max.y + Cover)
					{
						return(false);
					}
				}
			}
			return(true);
		}
	}
}
