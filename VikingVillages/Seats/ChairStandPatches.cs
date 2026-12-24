using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Notes the movement keys that get a player up from a chair, for which side of it they stand on
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
	public static class ChairStandControlsPatch
	{
		/// <summary>
		/// The local player's movement keys - x to the right and z forward, zero when none is held
		/// </summary>
		public static Vector3 Move { get; private set; }

		/// <summary>
		/// Notes the movement keys before the game gets the player up, which it does ahead of moving them
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="movedir">Their movement keys</param>
		private static void Prefix(Player __instance, Vector3 movedir)
		{
			if (__instance == Player.m_localPlayer)
			{
				Move = movedir;
			}
		}
	}

	/// <summary>
	/// Stands a player getting up from a chair on the floor the way they're heading, or else on another side of it, when
	/// there's room and ChairStand.StandBeside is on (see ChairStand)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.AttachStop))]
	public static class ChairStandPlayerPatch
	{
		/// <summary>
		/// Points the game's own detach offset at the spot by the chair, so the game stands the player there
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Prefix(Player __instance)
		{
			if (ChairStand.StandBeside == null || !ChairStand.StandBeside.Value || __instance.m_sleeping || !__instance.m_attached || !ChairStand.IsChair(__instance.m_attachPoint))
			{
				return;
			}
			Vector3 heading = ChairStand.Heading(__instance.m_lookYaw, ChairStandControlsPatch.Move);
			if (ChairStand.FindSpotToward(__instance.m_attachPoint, __instance.m_collider, heading, out Vector3 spot))
			{
				__instance.m_detachOffset = __instance.m_attachPoint.InverseTransformPoint(spot);
			}
		}
	}
}
