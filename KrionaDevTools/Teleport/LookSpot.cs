using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Finds the spot the local player looks at, as far off as the ground can be seen, loaded or not
	/// </summary>
	internal static class LookSpot
	{
		/// <summary>
		/// How far off the player can look, in meters, or farther when FarLands draws the land farther (see FarLandsLink)
		/// </summary>
		private const float Reach = 3000f;

		/// <summary>
		/// How much a surface has to face up to be stood on, and how far out from a wall or ceiling the player is set
		/// down, in meters
		/// </summary>
		private const float FloorFacing = 0.5f;
		private const float WallClear = 0.6f;

		/// <summary>
		/// How far above ground that isn't loaded the player is set down, in meters, since it may have been raised
		/// </summary>
		private const float FarLift = 2f;

		/// <summary>
		/// Finds where to set the player down for where they look - on the floor, ground or sea they look at, or below the
		/// spot on a wall or ceiling they look at
		/// </summary>
		/// <param name="player">The local player</param>
		/// <param name="spot">Set to where to set them down</param>
		/// <returns>False when they look at nothing within reach, like the sky, or past the world's edge</returns>
		public static bool Find(Player player, out Vector3 spot)
		{
			spot = Vector3.zero;
			if (GameCamera.instance == null || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return(false);
			}
			Vector3 from = GameCamera.instance.transform.position;
			Vector3 direction = GameCamera.instance.transform.forward;
			float reach = Mathf.Max(Reach, FarLandsLink.Reach());
			int layers = ZoneSystem.instance.m_solidRayMask;
			bool found = Physics.Raycast(from, direction, out RaycastHit hit, reach, layers, QueryTriggerInteraction.Ignore);
			float solid = (found ? hit.distance : float.PositiveInfinity);
			float sea = LookRay.SeaDistance(from, direction, ZoneSystem.c_WaterLevel);
			float far = (player.InInterior() ? float.PositiveInfinity : LookRay.GroundDistance(from, direction, Mathf.Min(reach, solid), FarHeight));
			float nearest = Mathf.Min(solid, Mathf.Min(sea, far));
			if (nearest > reach)
			{
				return(false);
			}
			spot = from + direction * nearest;
			if (LookRay.IsPastEdge(spot))
			{
				return(false);
			}
			if (nearest == far)
			{
				spot += Vector3.up * FarLift;
			}
			else if (nearest == solid && hit.normal.y < FloorFacing)
			{
				spot += hit.normal * WallClear;
				if (Physics.Raycast(spot, Vector3.down, out RaycastHit floor, Reach, layers, QueryTriggerInteraction.Ignore))
				{
					// Over the sea, it's the surface they're set down on rather than the seabed
					spot.y = Mathf.Max(floor.point.y, Mathf.Min(spot.y, ZoneSystem.c_WaterLevel));
				}
			}
			return(true);
		}

		/// <summary>
		/// Gets the ground's height as the world made it at a spot that isn't loaded, where there's nothing to cast a ray at
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <returns>The height, or NaN where the ground is loaded</returns>
		private static float FarHeight(Vector3 spot)
		{
			return((ZoneSystem.instance.IsZoneLoaded(ZoneSystem.GetZone(spot)) ? float.NaN : WorldGenerator.instance.GetHeight(spot.x, spot.z)));
		}
	}
}
