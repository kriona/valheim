using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the rooms of a village's farm being generated - its farmhouses, other rooms and fence sections - off the
	/// game's locations standing in or by it, by counting standing on one's ground as running into another room (see
	/// FarmNearbyLocations)
	/// </summary>
	/// <remarks>
	/// The generator tests every room and fence section it places here, and so do VillageLayout and VillageFarmhouses for
	/// theirs. Between farms there are no locations noted, so other dungeons are left as they are
	/// </remarks>
	[HarmonyPatch(typeof(DungeonGenerator), nameof(DungeonGenerator.TestCollision))]
	public static class FarmLocationPatch
	{
		/// <summary>
		/// Counts a room as colliding when it would stand on the ground of a location around the farm
		/// </summary>
		/// <param name="room">The room</param>
		/// <param name="pos">Where its middle would go</param>
		/// <param name="rot">Which way it would face</param>
		/// <param name="__result">Whether it collides</param>
		private static void Postfix(Room room, Vector3 pos, Quaternion rot, ref bool __result)
		{
			if (!__result && room != null && FarmNearbyLocations.Crowds(room, pos, rot))
			{
				__result = true;
			}
		}
	}
}
