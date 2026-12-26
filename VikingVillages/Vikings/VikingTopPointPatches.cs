using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Puts the top of a viking that sits or lies down just above its head rather than at the top of its body's capsule,
	/// which stays standing height, so its health bar, other mods' markers and its speech bubbles stay close to it (see
	/// VikingPoses.TopPoint) - and a PC Dvergr's always just above their head, since they're shorter than that body
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetTopPoint))]
	internal static class VikingTopPointPatch
	{
		/// <summary>
		/// Moves a seated or lying viking's top to just above its head
		/// </summary>
		/// <param name="__instance">The character</param>
		/// <param name="__result">The top of its body's capsule, changed for a seated or lying viking</param>
		private static void Postfix(Character __instance, ref Vector3 __result)
		{
			if (__instance.TryGetComponent(out VikingPoses poses))
			{
				__result = (__instance.TryGetComponent(out PCDvergrLook look) ? look.TopPoint(__result) : poses.TopPoint(__result));
			}
		}
	}
}
