using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Kriona.Areas
{
	/// <summary>
	/// Keeps the ground around the points this game's player reaches loaded (see AreaRunner.KeepZonesLoaded)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.CreateLocalZones))]
	public static class AreaLocalZonesPatch
	{
		/// <summary>
		/// Keeps them loaded once the game has loaded the zones around the player
		/// </summary>
		/// <param name="__instance">The game's zones</param>
		/// <param name="__result">Whether a zone was loaded</param>
		private static void Postfix(ZoneSystem __instance, ref bool __result)
		{
			AreaRunner.KeepZonesLoaded(__instance, ref __result);
		}
	}

	/// <summary>
	/// Has the server generate the zones around the points every player reaches (see AreaRunner.GenerateZones)
	/// </summary>
	[HarmonyPatch(typeof(ZoneSystem), nameof(ZoneSystem.CreateGhostZones))]
	public static class AreaGhostZonesPatch
	{
		/// <summary>
		/// Generates them once the game has generated the zones around a player
		/// </summary>
		/// <param name="__instance">The game's zones</param>
		/// <param name="__result">Whether a zone was generated</param>
		private static void Postfix(ZoneSystem __instance, ref bool __result)
		{
			AreaRunner.GenerateZones(__instance, ref __result);
		}
	}

	/// <summary>
	/// Has this game make the objects around the points its player reaches, and keep them, as it makes those around
	/// the player
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.CreateDestroyObjects))]
	public static class AreaObjectsPatch
	{
		/// <summary>
		/// Notes that the game is finding the objects around this game's player
		/// </summary>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(out AreaRunner.Scope __state)
		{
			__state = AreaRunner.Enter(ZDOMan.GetSessionID(), ZNet.instance.GetReferencePosition(), true);
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(AreaRunner.Scope __state)
		{
			AreaRunner.Leave(__state);
		}
	}

	/// <summary>
	/// Has the server hand a player the objects around the points they reach to run, as it hands them those around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.ReleaseNearbyZDOS))]
	public static class AreaOwnersPatch
	{
		/// <summary>
		/// Notes that the server is deciding for the player
		/// </summary>
		/// <param name="refPosition">The player's reference position</param>
		/// <param name="uid">The player's session</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(Vector3 refPosition, long uid, out AreaRunner.Scope __state)
		{
			__state = AreaRunner.Enter(uid, refPosition);
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(AreaRunner.Scope __state)
		{
			AreaRunner.Leave(__state);
		}
	}

	/// <summary>
	/// Has the server send a player the objects around the points they reach, as it sends them those around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.CreateSyncList))]
	public static class AreaSendPatch
	{
		/// <summary>
		/// Notes that the server is picking what to send the player
		/// </summary>
		/// <param name="peer">The player</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(ZDOMan.ZDOPeer peer, out AreaRunner.Scope __state)
		{
			__state = AreaRunner.Enter(peer.m_peer.m_uid, peer.m_peer.GetRefPos());
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(AreaRunner.Scope __state)
		{
			AreaRunner.Leave(__state);
		}
	}

	/// <summary>
	/// Keeps the server from having a player forget an object that moved from one zone to another in the area around
	/// a point they reach, as it keeps it for one moving around them
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan.ZDOPeer), nameof(ZDOMan.ZDOPeer.ZDOSectorInvalidated))]
	public static class AreaSectorPatch
	{
		/// <summary>
		/// Notes that the server is checking the object for the player
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__state">Set to what the game was doing before</param>
		private static void Prefix(ZDOMan.ZDOPeer __instance, out AreaRunner.Scope __state)
		{
			__state = AreaRunner.Enter(__instance.m_peer.m_uid, __instance.m_peer.GetRefPos());
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		/// <param name="__state">What the game was doing before</param>
		private static void Finalizer(AreaRunner.Scope __state)
		{
			AreaRunner.Leave(__state);
		}
	}

	/// <summary>
	/// Adds the objects around the points a player reaches to those the game finds around them (see
	/// AreaRunner.AddObjects)
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.FindSectorObjects))]
	public static class AreaFindObjectsPatch
	{
		/// <summary>
		/// Starts a new list of the zones added, before the game looks (see AreaRunner.StartFinding)
		/// </summary>
		private static void Prefix()
		{
			AreaRunner.StartFinding();
		}

		/// <summary>
		/// Adds them once the game has found its own
		/// </summary>
		/// <param name="__instance">The game's objects</param>
		/// <param name="sector">The zone looked around</param>
		/// <param name="simulationDistance">How far around it the game looked</param>
		/// <param name="sectorObjects">The objects found, added to</param>
		private static void Postfix(ZDOMan __instance, Vector2s sector, SimulationDistance simulationDistance, List<ZDO> sectorObjects)
		{
			AreaRunner.AddObjects(__instance, sector, simulationDistance, sectorObjects);
		}
	}

	/// <summary>
	/// Counts a point in the area around a point a player reaches as in their area (see AreaRunner.ExtendsArea)
	/// </summary>
	[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.PointInsideActiveArea))]
	public static class AreaActiveAreaPatch
	{
		/// <summary>
		/// Counts the point when the game found it outside
		/// </summary>
		/// <param name="zone">The zone the area is around</param>
		/// <param name="point">The point</param>
		/// <param name="__result">Whether it's in the area</param>
		private static void Postfix(Vector2s zone, Vector3 point, ref bool __result)
		{
			if (!__result && AreaRunner.ExtendsArea(zone, point))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Counts a point in the area around a point a player reaches as in that player's area when the server checks
	/// whether the player still runs what they run there
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.IsInPeerActiveArea))]
	public static class AreaPeerAreaPatch
	{
		/// <summary>
		/// Counts the point when the game found it outside
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="uid">The player's session</param>
		/// <param name="__result">Whether it's in their area</param>
		private static void Postfix(Vector3 point, long uid, ref bool __result)
		{
			if (!__result && AreaRunner.InArea(uid, point))
			{
				__result = true;
			}
		}
	}
}
