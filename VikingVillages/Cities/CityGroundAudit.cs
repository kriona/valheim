using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Writes to the log everything that takes one of the cities' ground markers out of its zone (see CityGround) -
	/// this game asking for one to be destroyed, with where it was asked from, one being taken out of the world, with
	/// whose game asked, and one being moved to another zone, with where it was moved from - so what leaves a zone of
	/// a city's ground as the world made it can be found (see CityGroundAuditPatches)
	/// </summary>
	internal static class CityGroundAudit
	{
		/// <summary>
		/// The peer whose objects destroyed are being taken out of the world right now, or 0 outside of it
		/// </summary>
		internal static long From;

		/// <summary>
		/// How many frames of the call stack to leave out of a warning - this class's two and the patch's prefix, so it
		/// starts at the game's method patched
		/// </summary>
		private const int SkipFrames = 3;

		/// <summary>
		/// Notes this game asking for a ZDO to be destroyed, when it's a ground marker
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		internal static void Destroying(ZDO zdo)
		{
			if (zdo == null || zdo.GetPrefab() != CityGround.PrefabHash)
			{
				return;
			}
			Plugin.Log.LogWarning("City ground audit: this game asked for the ground marker " + Describe(zdo) + " to be destroyed" + (zdo.IsOwner() ? "" : ", though it doesn't own it, so nothing comes of it") + " - asked from:\n" + Caller());
		}

		/// <summary>
		/// Notes a ZDO being taken out of the world, when it's a ground marker
		/// </summary>
		/// <param name="zdo">The ZDO, or null when it's already gone</param>
		internal static void Removing(ZDO zdo)
		{
			if (zdo == null || zdo.GetPrefab() != CityGround.PrefabHash)
			{
				return;
			}
			string asker = ((From == 0L) ? "with no one's request to destroy it" : ((From == ZDOMan.GetSessionID()) ? "as this game asked" : "as the game of the peer " + From + " asked"));
			Plugin.Log.LogWarning("City ground audit: the ground marker " + Describe(zdo) + " is taken out of the world, " + asker);
		}

		/// <summary>
		/// Notes a ZDO about to be moved, when it's a ground marker leaving its zone
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		/// <param name="position">Where it's moved to</param>
		internal static void Moving(ZDO zdo, Vector3 position)
		{
			Vector3 from = zdo.GetPosition();
			// A ZDO being made or read from the save has no position yet
			if (from == Vector3.zero || ZoneSystem.GetZone(from) == ZoneSystem.GetZone(position))
			{
				return;
			}
			Vector2s zone = ZoneSystem.GetZone(position);
			Plugin.Log.LogWarning("City ground audit: the ground marker " + Describe(zdo) + " is moved to " + Coords.Of(position) + " in the zone " + zone.x + "," + zone.y + " - moved from:\n" + Caller());
		}

		/// <summary>
		/// Describes a ground marker for the log - its ID, where it stands, its zone and its city
		/// </summary>
		/// <param name="zdo">The marker's ZDO</param>
		/// <returns>The words</returns>
		private static string Describe(ZDO zdo)
		{
			Vector3 position = zdo.GetPosition();
			Vector2s zone = ZoneSystem.GetZone(position);
			return(zdo.m_uid + " at " + Coords.Of(position) + " in the zone " + zone.x + "," + zone.y + " of the city at " + Coords.Of(zdo.GetVec3(CityGround.AnchorKey, Vector3.zero)));
		}

		/// <summary>
		/// Gets the call stack that reached the game's method patched, for the log
		/// </summary>
		/// <returns>The stack, a frame a line</returns>
		private static string Caller()
		{
			return(new System.Diagnostics.StackTrace(SkipFrames, false).ToString());
		}
	}
}
