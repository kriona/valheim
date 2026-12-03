using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Stands a player getting up from a chair beside it, when there's room and ChairStand.StandBeside is on (see
	/// ChairStand)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.AttachStop))]
	public static class ChairStandPlayerPatch
	{
		/// <summary>
		/// Points the game's own detach offset at the spot beside the chair, so the game stands the player there
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Prefix(Player __instance)
		{
			if (ChairStand.StandBeside == null || !ChairStand.StandBeside.Value || __instance.m_sleeping || !__instance.m_attached || !ChairStand.IsChair(__instance.m_attachPoint))
			{
				return;
			}
			if (ChairStand.FindSpot(__instance.m_attachPoint, __instance.m_collider, out Vector3 spot))
			{
				__instance.m_detachOffset = __instance.m_attachPoint.InverseTransformPoint(spot);
			}
		}
	}
}
