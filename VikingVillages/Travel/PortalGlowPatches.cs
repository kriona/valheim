using System.Collections.Generic;
using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Lights a portal up as a viking comes near it, the way the game lights it for a player - a living viking within
	/// its reach, carrying nothing it won't take
	/// </summary>
	[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.UpdatePortal))]
	public static class PortalGlowPatch
	{
		/// <summary>
		/// The characters near a portal, reused between looks
		/// </summary>
		private static readonly List<Character> near = new List<Character>();

		/// <summary>
		/// Lights the portal when no player has, a viking near it could step through and it leads somewhere
		/// </summary>
		/// <param name="__instance">The portal</param>
		private static void Postfix(TeleportWorld __instance)
		{
			if (__instance.m_target_found == null || __instance.m_target_found.m_active || __instance.m_proximityRoot == null || __instance.m_nview == null || !__instance.m_nview.IsValid())
			{
				return;
			}
			if (Teleportable(__instance) && __instance.TargetFound())
			{
				__instance.m_target_found.SetActive(true);
			}
		}

		/// <summary>
		/// Checks whether a living viking within a portal's reach could step through it, by the game's own check for a
		/// player (see Humanoid.IsTeleportable)
		/// </summary>
		/// <param name="portal">The portal</param>
		/// <returns>True when one could</returns>
		private static bool Teleportable(TeleportWorld portal)
		{
			near.Clear();
			Character.GetCharactersInRange(portal.m_proximityRoot.position, portal.m_activationRange, near);
			foreach (Character character in near)
			{
				if (character is Humanoid viking && !viking.IsDead() && VikingCore.IsLivingViking(viking) && viking.IsTeleportable(portal.m_allowAllItems))
				{
					near.Clear();
					return(true);
				}
			}
			near.Clear();
			return(false);
		}
	}
}
