using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The sides of a piece a viking can work on with its hammer - where a spot on one side of it stands mirrored to the
	/// other (see VillageLife.PickHammerAim)
	/// </summary>
	internal static class HammerSides
	{
		/// <summary>
		/// Mirrors a point across the upright plane through a piece's middle, keeping its height - the spot as far out on
		/// the piece's other side, for a normal along the piece's thin side, like a wall's forward
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="center">The piece's middle</param>
		/// <param name="normal">The plane's normal, taken level - a normal with no level part leaves the point where it is</param>
		/// <returns>The mirrored point</returns>
		internal static Vector3 Mirror(Vector3 point, Vector3 center, Vector3 normal)
		{
			Vector3 level = new Vector3(normal.x, 0f, normal.z);
			float length = level.magnitude;
			if (length < 0.0001f)
			{
				return(point);
			}
			level /= length;
			float across = Vector3.Dot(point - center, level);
			return(point - level * (2f * across));
		}
	}
}
