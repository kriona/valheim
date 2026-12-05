using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps the ground around the wards this game's player reaches loaded (see WardSimulation.KeepZonesLoaded)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.CreateLocalZones))]
	public static class WardLocalZonesPatch
	{
		/// <summary>
		/// Keeps them loaded once the game has loaded the zones around the player
		/// </summary>
		/// <param name="__instance">The game's zones</param>
		/// <param name="__result">Whether a zone was loaded</param>
		private static void Postfix(ZoneSystem __instance, ref bool __result)
		{
			WardSimulation.KeepZonesLoaded(__instance, ref __result);
		}
	}

	/// <summary>
	/// Has the server generate the zones around the wards every player reaches (see WardSimulation.GenerateZones)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.CreateGhostZones))]
	public static class WardGhostZonesPatch
	{
		/// <summary>
		/// Generates them once the game has generated the zones around a player
		/// </summary>
		/// <param name="__instance">The game's zones</param>
		/// <param name="__result">Whether a zone was generated</param>
		private static void Postfix(ZoneSystem __instance, ref bool __result)
		{
			WardSimulation.GenerateZones(__instance, ref __result);
		}
	}

	/// <summary>
	/// Has this game make the objects around the wards its player reaches, and keep them, as it makes those around the
	/// player
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.CreateDestroyObjects))]
	public static class WardObjectsPatch
	{
		/// <summary>
		/// Notes that the game is finding the objects around this game's player
		/// </summary>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(out WardSimulation.Scope __state)
		{
			__state = WardSimulation.Enter(ZDOMan.GetSessionID(), ZNet.instance.GetReferencePosition(), true);
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(WardSimulation.Scope __state)
		{
			WardSimulation.Leave(__state);
		}
	}

	/// <summary>
	/// Has the server hand a player the objects around the wards they reach to run, as it hands them those around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.ReleaseNearbyZDOS))]
	public static class WardOwnersPatch
	{
		/// <summary>
		/// Notes that the server is deciding for the player
		/// </summary>
		/// <param name="refPosition">The player's reference position</param>
		/// <param name="uid">The player's session</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(Vector3 refPosition, long uid, out WardSimulation.Scope __state)
		{
			__state = WardSimulation.Enter(uid, refPosition);
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(WardSimulation.Scope __state)
		{
			WardSimulation.Leave(__state);
		}
	}

	/// <summary>
	/// Has the server send a player the objects around the wards they reach, as it sends them those around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.CreateSyncList))]
	public static class WardSendPatch
	{
		/// <summary>
		/// Notes that the server is picking what to send the player
		/// </summary>
		/// <param name="peer">The player</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(ZDOMan.ZDOPeer peer, out WardSimulation.Scope __state)
		{
			__state = WardSimulation.Enter(peer.m_peer.m_uid, peer.m_peer.GetRefPos());
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(WardSimulation.Scope __state)
		{
			WardSimulation.Leave(__state);
		}
	}

	/// <summary>
	/// Keeps the server from having a player forget an object that moved from one zone to another in the area around
	/// a ward they reach, as it keeps it for one moving around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan.ZDOPeer), nameof(ZDOMan.ZDOPeer.ZDOSectorInvalidated))]
	public static class WardSectorPatch
	{
		/// <summary>
		/// Notes that the server is checking the object for the player
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(ZDOMan.ZDOPeer __instance, out WardSimulation.Scope __state)
		{
			__state = WardSimulation.Enter(__instance.m_peer.m_uid, __instance.m_peer.GetRefPos());
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(WardSimulation.Scope __state)
		{
			WardSimulation.Leave(__state);
		}
	}

	/// <summary>
	/// Adds the objects around the wards a player reaches to those the game finds around them (see
	/// WardSimulation.AddWardObjects)
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.FindSectorObjects))]
	public static class WardFindObjectsPatch
	{
		/// <summary>
		/// Adds them once the game has found its own
		/// </summary>
		/// <param name="__instance">The game's objects</param>
		/// <param name="sector">The zone looked around</param>
		/// <param name="simulationDistance">How far around it the game looked</param>
		/// <param name="sectorObjects">The objects found, added to</param>
		private static void Postfix(ZDOMan __instance, Vector2s sector, SimulationDistance simulationDistance, List<ZDO> sectorObjects)
		{
			WardSimulation.AddWardObjects(__instance, sector, simulationDistance, sectorObjects);
		}
	}

	/// <summary>
	/// Counts a point in the area around a ward a player reaches as in their area (see WardSimulation.ExtendsArea)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.PointInsideActiveArea))]
	public static class WardActiveAreaPatch
	{
		/// <summary>
		/// Counts the point when the game found it outside
		/// </summary>
		/// <param name="zone">The zone the area is around</param>
		/// <param name="point">The point</param>
		/// <param name="__result">Whether it's in the area</param>
		private static void Postfix(Vector2s zone, Vector3 point, ref bool __result)
		{
			if (!__result && WardSimulation.ExtendsArea(zone, point))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Counts a point in the area around a ward a player reaches as in that player's area when the server checks
	/// whether the player still runs what they run there
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.IsInPeerActiveArea))]
	public static class WardPeerAreaPatch
	{
		/// <summary>
		/// Counts the point when the game found it outside
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="uid">The player's session</param>
		/// <param name="__result">Whether it's in their area</param>
		private static void Postfix(Vector3 point, long uid, ref bool __result)
		{
			if (!__result && WardSimulation.InWardArea(uid, point))
			{
				__result = true;
			}
		}
	}
}
