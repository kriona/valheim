using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a Dvergr posed sitting from walking, since the game's walking sets its body's velocity on every physics
	/// update, and Unity logs a warning each time that's done to a kinematic body (see DvergrSitPose)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.UpdateWalking))]
	public static class DvergrSitWalkingPatch
	{
		/// <summary>
		/// Skips a seated Dvergr's walking, still turning its eyes the way it looks. The body is checked first, as it
		/// rules out nearly every creature without looking for the pose
		/// </summary>
		/// <param name="__instance">The creature about to walk</param>
		/// <returns>False when it's a seated Dvergr, to skip the game's walking</returns>
		private static bool Prefix(Character __instance)
		{
			if (__instance.m_body == null || !__instance.m_body.isKinematic || !DvergrSitPose.Sitting(__instance))
			{
				return(true);
			}
			__instance.m_currentVel = Vector3.zero;
			__instance.UpdateEyeRotation();
			return(false);
		}
	}
}
