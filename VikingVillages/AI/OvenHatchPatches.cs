using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Opens an oven's hatch for a living viking coming near it, the way it opens for a player - the game's
	/// ProximityState only lets players through when it's set to, as the oven's is
	/// </summary>
	[HarmonyPatch(typeof(ProximityState), nameof(ProximityState.OnTriggerEnter))]
	public static class OvenHatchEnterPatch
	{
		/// <summary>
		/// Lets the game's own enter through for a living viking, by lifting the players-only check while it runs
		/// </summary>
		/// <param name="__instance">The hatch</param>
		/// <param name="other">The collider coming near</param>
		/// <param name="__state">Whether the check was lifted, for the postfix to put back</param>
		private static void Prefix(ProximityState __instance, Collider other, ref bool __state)
		{
			if (!__instance.m_playerOnly || other == null)
			{
				return;
			}
			Character character = other.GetComponent<Character>();
			if (character == null || !VikingCore.IsLivingViking(character))
			{
				return;
			}
			__instance.m_playerOnly = false;
			__state = true;
		}

		/// <summary>
		/// Puts the players-only check back
		/// </summary>
		/// <param name="__instance">The hatch</param>
		/// <param name="__state">Whether the prefix lifted it</param>
		private static void Postfix(ProximityState __instance, bool __state)
		{
			if (__state)
			{
				__instance.m_playerOnly = true;
			}
		}
	}

	/// <summary>
	/// Forgets those near a hatch who were destroyed beside it - a viking who died or left by the oven - since Unity
	/// sends no exit for them, so the hatch shuts once the last one still there leaves
	/// </summary>
	[HarmonyPatch(typeof(ProximityState), nameof(ProximityState.OnTriggerExit))]
	public static class OvenHatchExitPatch
	{
		/// <summary>
		/// Drops the destroyed colliders before the game's own exit counts who's left
		/// </summary>
		/// <param name="__instance">The hatch</param>
		private static void Prefix(ProximityState __instance)
		{
			__instance.m_near.RemoveAll(collider => collider == null);
		}
	}
}
