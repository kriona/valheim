using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Has the Vikings count as players while a zone's spawns decide (see SpawnNearVikings)
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.UpdateSpawning))]
	public static class SpawnSystemDecidePatch
	{
		/// <summary>
		/// Notes that the zone's spawns are deciding
		/// </summary>
		private static void Prefix()
		{
			SpawnNearVikings.BeginDeciding();
		}

		/// <summary>
		/// Notes that they're done, even when the game threw
		/// </summary>
		private static void Finalizer()
		{
			SpawnNearVikings.EndDeciding();
		}
	}

	/// <summary>
	/// Notes the players and Vikings inside a zone as its spawns decide, so a zone with only Vikings in it spawns too
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.GetPlayersInZone))]
	public static class SpawnSystemPlayersPatch
	{
		/// <summary>
		/// Notes them once the game has found the players
		/// </summary>
		/// <param name="__instance">The zone's spawns</param>
		/// <param name="players">The players inside the zone</param>
		private static void Postfix(SpawnSystem __instance, List<Player> players)
		{
			SpawnNearVikings.NoteZone(__instance, players);
		}
	}

	/// <summary>
	/// Notes whether a zone is deciding a raid's spawns, which come only around players
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.UpdateSpawnList))]
	public static class SpawnSystemRaidPassPatch
	{
		/// <summary>
		/// Notes it before the zone decides the spawns of the list
		/// </summary>
		/// <param name="eventSpawners">True for a raid's spawns</param>
		private static void Prefix(bool eventSpawners)
		{
			SpawnNearVikings.NoteRaidPass(eventSpawners);
		}
	}

	/// <summary>
	/// Picks where a zone's spawn comes around its players and Vikings alike, in place of the game's pick around its
	/// players (see SpawnNearVikings.FindSpawnPoint)
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.FindBaseSpawnPoint))]
	public static class SpawnSystemPointPatch
	{
		/// <summary>
		/// Picks the point once the players and Vikings are noted
		/// </summary>
		/// <param name="__instance">The zone's spawns</param>
		/// <param name="spawn">The spawn</param>
		/// <param name="spawnCenter">Set to where it comes</param>
		/// <param name="targetPlayer">Set to null, which the game doesn't use</param>
		/// <param name="__result">Set to whether a point was found</param>
		/// <returns>False when the point was picked here, skipping the game's pick</returns>
		private static bool Prefix(SpawnSystem __instance, SpawnSystem.SpawnData spawn, ref Vector3 spawnCenter, ref Player targetPlayer, ref bool __result)
		{
			if (!SpawnNearVikings.PicksSpawnPoint())
			{
				return(true);
			}
			__result = SpawnNearVikings.FindSpawnPoint(__instance, spawn, out spawnCenter);
			targetPlayer = null;
			return(false);
		}
	}

	/// <summary>
	/// Has the Vikings count as players while a spawner at a location decides whether to spawn
	/// </summary>
	[HarmonyPatch(typeof(CreatureSpawner), nameof(CreatureSpawner.UpdateSpawner))]
	public static class CreatureSpawnerDecidePatch
	{
		/// <summary>
		/// Notes that the spawner is deciding
		/// </summary>
		private static void Prefix()
		{
			SpawnNearVikings.BeginDeciding();
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		private static void Finalizer()
		{
			SpawnNearVikings.EndDeciding();
		}
	}

	/// <summary>
	/// Has the Vikings count as players while a spawner building, like a greydwarf nest, decides whether to spawn
	/// </summary>
	[HarmonyPatch(typeof(SpawnArea), nameof(SpawnArea.UpdateSpawn))]
	public static class SpawnAreaDecidePatch
	{
		/// <summary>
		/// Notes that the spawner is deciding
		/// </summary>
		private static void Prefix()
		{
			SpawnNearVikings.BeginDeciding();
		}

		/// <summary>
		/// Notes that it's done, even when the game threw
		/// </summary>
		private static void Finalizer()
		{
			SpawnNearVikings.EndDeciding();
		}
	}

	/// <summary>
	/// Counts a Viking within the distance as a player while a spawner decides (see SpawnNearVikings.VikingInRange)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.IsPlayerInRange), new[] { typeof(Vector3), typeof(float) })]
	public static class PlayerInRangeVikingPatch
	{
		/// <summary>
		/// Counts the Viking when no player is in range
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The distance, in meters</param>
		/// <param name="__result">Whether a player is in range</param>
		private static void Postfix(Vector3 point, float range, ref bool __result)
		{
			if (!__result && SpawnNearVikings.VikingInRange(point, range))
			{
				__result = true;
			}
		}
	}

	/// <summary>
	/// Counts a Viking within the distance making enough noise as a player while a spawner decides (see
	/// SpawnNearVikings.VikingHeard)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.IsPlayerInRange), new[] { typeof(Vector3), typeof(float), typeof(float) })]
	public static class PlayerHeardVikingPatch
	{
		/// <summary>
		/// Counts the Viking when no player in range makes enough noise
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="range">The distance, in meters</param>
		/// <param name="minNoise">The least noise that counts, in meters</param>
		/// <param name="__result">Whether a player in range makes enough noise</param>
		private static void Postfix(Vector3 point, float range, float minNoise, ref bool __result)
		{
			if (!__result && SpawnNearVikings.VikingHeard(point, range, minNoise))
			{
				__result = true;
			}
		}
	}
}
