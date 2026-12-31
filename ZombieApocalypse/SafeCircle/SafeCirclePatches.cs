using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ZombieApocalypse
{
	/// <summary>
	/// Notes which monster is updating, so the safe circle turns back only the dead (see SafeCircleAI)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	public static class SafeCircleUpdatePatch
	{
		/// <summary>
		/// Notes the monster before its AI updates
		/// </summary>
		/// <param name="__instance">The monster's AI</param>
		private static void Prefix(MonsterAI __instance)
		{
			SafeCircleAI.Begin(__instance);
		}

		/// <summary>
		/// Forgets the monster once its AI has updated, whether or not it finished
		/// </summary>
		private static void Finalizer()
		{
			SafeCircleAI.End();
		}
	}

	/// <summary>
	/// Turns the dead with nothing to fight back at the safe circle, the way the game turns monsters back from a
	/// trader's camp
	/// </summary>
	[HarmonyPatch(typeof(EffectArea), nameof(EffectArea.IsPointCloseToNoMonsterArea))]
	public static class SafeCircleTurnBackPatch
	{
		/// <summary>
		/// Gives the marker at the circle's center when one of the dead updating is at the circle and no area of the
		/// game's is near
		/// </summary>
		/// <param name="p">Where the monster stands</param>
		/// <param name="__result">The area it runs from</param>
		private static void Postfix(Vector3 p, ref EffectArea __result)
		{
			if (__result == null)
			{
				__result = SafeCircleAI.TurnBackFrom(p);
			}
		}
	}

	/// <summary>
	/// Keeps a Skelett from following its player into the safe circle
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.Follow))]
	public static class SafeCircleFollowPatch
	{
		/// <summary>
		/// Walks around the circle when it's between the Skelett and its player
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="go">Who it follows</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>False when it walks around</returns>
		private static bool Prefix(BaseAI __instance, GameObject go, float dt)
		{
			return(!SafeCircleAI.FollowAround(__instance, go, dt));
		}
	}

	/// <summary>
	/// Turns a Skelett with no one to follow back at the safe circle, since the game turns back only untamed monsters
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IdleMovement))]
	public static class SafeCircleIdlePatch
	{
		/// <summary>
		/// Runs one of the dead at the circle away from it in place of wandering
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>False when it turns back</returns>
		private static bool Prefix(BaseAI __instance, float dt)
		{
			return(!SafeCircleAI.TurnBack(__instance, dt));
		}
	}

	/// <summary>
	/// Drops a target inside the safe circle as one of the dead picks or keeps it
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateTarget))]
	public static class SafeCircleTargetPatch
	{
		/// <summary>
		/// Drops the monster's target when it's inside the circle
		/// </summary>
		/// <param name="__instance">The monster's AI</param>
		/// <param name="canHearTarget">Whether it hears its target</param>
		/// <param name="canSeeTarget">Whether it sees its target</param>
		private static void Postfix(MonsterAI __instance, ref bool canHearTarget, ref bool canSeeTarget)
		{
			SafeCircleAI.DropSheltered(__instance, ref canHearTarget, ref canSeeTarget);
		}
	}

	/// <summary>
	/// Leaves the creatures and players inside the safe circle out when one of the dead looks for an enemy
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.FindEnemy))]
	public static class SafeCircleFindEnemyPatch
	{
		/// <summary>
		/// Looks again without the circle's sheltered when the enemy found is inside it
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="__result">The enemy found</param>
		private static void Postfix(BaseAI __instance, ref Character __result)
		{
			if (__result != null && SafeCircle.KeepsOut(__instance.m_character) && SafeCircle.Shelters(__result))
			{
				__result = SafeCircleAI.FindUnsheltered(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps the world's spawns and the raids' spawns from spawning the dead inside the safe circle
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.Spawn))]
	public static class SafeCircleSpawnPatch
	{
		/// <summary>
		/// Skips a spawn of the dead inside the circle
		/// </summary>
		/// <param name="critter">The spawn</param>
		/// <param name="spawnPoint">Where it would spawn</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(SpawnSystem.SpawnData critter, Vector3 spawnPoint)
		{
			return(!SafeCircle.KeepsOut(critter.m_prefab) || !SafeCircle.Contains(spawnPoint));
		}
	}

	/// <summary>
	/// Keeps spawn areas like the draugr's body piles from spawning the dead inside the safe circle
	/// </summary>
	[HarmonyPatch(typeof(SpawnArea), nameof(SpawnArea.SelectWeightedPrefab))]
	public static class SafeCircleSpawnAreaPatch
	{
		/// <summary>
		/// Spawns nothing this time when the area inside the circle picks one of the dead
		/// </summary>
		/// <param name="__instance">The spawn area</param>
		/// <param name="__result">The spawn it picked</param>
		private static void Postfix(SpawnArea __instance, ref SpawnArea.SpawnData __result)
		{
			if (__result != null && SafeCircle.KeepsOut(__result.m_prefab) && SafeCircle.Contains(__instance.transform.position))
			{
				__result = null;
			}
		}
	}

	/// <summary>
	/// Keeps a location's creature spawners from spawning the dead inside the safe circle
	/// </summary>
	[HarmonyPatch(typeof(CreatureSpawner), nameof(CreatureSpawner.Spawn))]
	public static class SafeCircleCreatureSpawnerPatch
	{
		/// <summary>
		/// Skips the spawner's spawn when it spawns one of the dead inside the circle
		/// </summary>
		/// <param name="__instance">The spawner</param>
		/// <param name="__result">What it spawned, none when skipped</param>
		/// <returns>False to skip it</returns>
		private static bool Prefix(CreatureSpawner __instance, ref ZNetView __result)
		{
			if (!SafeCircle.KeepsOut(__instance.m_creaturePrefab) || !SafeCircle.Contains(__instance.transform.position))
			{
				return(true);
			}
			__result = null;
			return(false);
		}
	}

	/// <summary>
	/// Keeps a raid of the dead alone from coming to a base inside the safe circle
	/// </summary>
	/// <remarks>
	/// A raid with any other creatures still comes, and SafeCircleSpawnPatch leaves its dead out
	/// </remarks>
	[HarmonyPatch(typeof(RandEventSystem), nameof(RandEventSystem.GetValidEventPoints))]
	public static class SafeCircleRaidPatch
	{
		/// <summary>
		/// Takes the points inside the circle out of where a raid of the dead can come
		/// </summary>
		/// <param name="ev">The raid</param>
		/// <param name="__result">The players' positions it can come to</param>
		private static void Postfix(RandomEvent ev, List<Vector3> __result)
		{
			if (__result == null || __result.Count == 0 || !OnlyTheDead(ev))
			{
				return;
			}
			__result.RemoveAll((Vector3 point) => SafeCircle.Contains(point));
		}

		/// <summary>
		/// Checks whether every creature a raid spawns is one the circle keeps out
		/// </summary>
		/// <param name="ev">The raid</param>
		/// <returns>True when it spawns only the dead</returns>
		private static bool OnlyTheDead(RandomEvent ev)
		{
			if (ev == null || ev.m_spawn == null || ev.m_spawn.Count == 0)
			{
				return(false);
			}
			return(ev.m_spawn.TrueForAll((SpawnSystem.SpawnData spawn) => SafeCircle.KeepsOut(spawn.m_prefab)));
		}
	}

	/// <summary>
	/// Keeps the Dead Raiser and the Trollstav from being used inside the safe circle
	/// </summary>
	[HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
	public static class SafeCircleSummonPatch
	{
		/// <summary>
		/// The prefabs of the staffs that can't be used - the Dead Raiser and the Trollstav
		/// </summary>
		private static readonly HashSet<string> SummoningStaffs = new HashSet<string> { "StaffSkeleton", "StaffRedTroll" };

		/// <summary>
		/// Refuses a summoning staff's attack inside the circle before it costs any eitr or health, as the game refuses a
		/// weapon that can't be used in a dungeon
		/// </summary>
		/// <param name="character">Who is attacking</param>
		/// <param name="weapon">The weapon they're using</param>
		/// <param name="__result">Whether the attack started, false when refused</param>
		/// <returns>False to refuse it</returns>
		private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
		{
			if (weapon == null || weapon.m_dropPrefab == null || !SummoningStaffs.Contains(weapon.m_dropPrefab.name) || !SafeCircle.Contains(character.transform.position))
			{
				return(true);
			}
			character.Message(MessageHud.MessageType.Center, "You can't summon here");
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Has Hugin tell the local player about the dead the first time they leave the safe circle
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Update))]
	public static class SafeCircleHintPatch
	{
		/// <summary>
		/// Checks whether the player has left the circle
		/// </summary>
		/// <param name="__instance">The player updating</param>
		private static void Postfix(Player __instance)
		{
			SafeCircleHint.Update(__instance);
		}
	}
}
