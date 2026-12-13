using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs the day of one of a Dvergr envoy once the game's AI has had its update, so the game's AI still finds and
	/// fights its enemies while the envoy's life moves it the rest of the time (see EnvoyLife) - but not while it's
	/// taken over for a handshake on command (see ForcedShake). In a city, its rogues and mages open the doors in their
	/// way and close them behind them, as vikings do (see EnvoyLife.UsesDoors)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	public static class EnvoyAIPatch
	{
		/// <summary>
		/// Opens and closes the doors in its way, then runs the envoy's life after the AI's update
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		private static void Postfix(MonsterAI __instance, float dt)
		{
			EnvoyLife life = EnvoyLife.Of(__instance);
			if (life == null)
			{
				return;
			}
			if (life.UsesDoors())
			{
				VikingDoors.Update(__instance.m_character, false);
			}
			if (!ForcedShake.Has(__instance.m_character))
			{
				life.AfterAI(dt);
			}
		}
	}

	/// <summary>
	/// Walks one of a Dvergr envoy's rogues and mages in a city through doors the way PC vikings walk through them (see
	/// VikingDoors.Steer) - to the point before a door on its way, then straight through the doorway - wherever its life
	/// or the game's AI moves it, into the Jarl's house, a shop or out after an enemy
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTo))]
	public static class EnvoyDoorPatch
	{
		/// <summary>
		/// Moves one whose way goes through a door toward the door in place of where it's going - straight through the
		/// doorway once it's lined up, skipping the game's move, or otherwise sending the game's move to the point before
		/// the door, where it has to get all the way to
		/// </summary>
		/// <param name="__instance">The AI moving</param>
		/// <param name="point">Where it's going, set to the point before the door</param>
		/// <param name="dist">How near there counts as there, set to the least</param>
		/// <param name="run">True to run</param>
		/// <param name="__result">Set to false, as it isn't there yet, when the game's move is skipped</param>
		/// <param name="__state">Set to whether it was sent toward a door</param>
		/// <returns>False to skip the game's move</returns>
		private static bool Prefix(BaseAI __instance, ref Vector3 point, ref float dist, bool run, ref bool __result, out bool __state)
		{
			__state = false;
			EnvoyLife life = EnvoyLife.Of(__instance);
			if (life == null || !life.UsesDoors() || !VikingDoors.Steer(__instance.m_character, point, out Vector3 waypoint, out bool direct))
			{
				return(true);
			}
			__state = true;
			if (direct)
			{
				Vector3 way = waypoint - __instance.transform.position;
				way.y = 0f;
				__instance.MoveTowards(way, run);
				__result = false;
				return(false);
			}
			point = waypoint;
			dist = 0f;
			return(true);
		}

		/// <summary>
		/// Has a move sent toward a door say it isn't where it was going yet, though it may be at the door
		/// </summary>
		/// <param name="__state">Whether it was sent toward a door</param>
		/// <param name="__result">Whether it's there</param>
		private static void Postfix(bool __state, ref bool __result)
		{
			if (__state)
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Keeps the game's AI from wandering one of a Dvergr envoy about while it has nothing to fight, since its life in
	/// the village moves it then (see EnvoyLife)
	/// </summary>
	/// <remarks>
	/// The game finds a creature's path at most once a second, for whichever spot asks first, so the AI's wandering and
	/// the envoy's walking would take turns steering it
	/// </remarks>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IdleMovement))]
	public static class EnvoyIdlePatch
	{
		/// <summary>
		/// Skips the wandering for one of an envoy
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <returns>False for one of an envoy, to skip it</returns>
		private static bool Prefix(BaseAI __instance)
		{
			return(EnvoyLife.Of(__instance) == null);
		}
	}

	/// <summary>
	/// Puts "(Envoy)", or "(Ambassador)" for the 2-star mage, after the names of a Dvergr envoy's rogues and mages while
	/// it's in a city (see Envoy.CityNameMark) - on their hover text and the health bar over them, after the name a
	/// Dvergr shows to a player it knows (see DvergrNamePatch) - and "(Traveler)" after a Dvergr traveler's, as after a
	/// viking traveler's, once it knows the local player, or always in debug mode. Its Dvergr vikings get theirs from
	/// their own names (see LivingVikingBody.GetHoverName)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
	public static class EnvoyNamePatch
	{
		/// <summary>
		/// Adds the mark to the name
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="__result">Its name</param>
		private static void Postfix(Character __instance, ref string __result)
		{
			if (__instance is LivingVikingBody)
			{
				return;
			}
			string mark = Envoy.CityNameMark(__instance);
			if (mark.Length > 0)
			{
				__result += " " + mark;
			}
			if (Envoy.Is(__instance) && Traveler.Is(__instance))
			{
				Player local = Player.m_localPlayer;
				if (Player.m_debugMode || (local != null && DvergrNames.Knows(__instance.m_nview.GetZDO(), local.GetPlayerID())))
				{
					__result += " <color=" + LivingVikingBody.TravelerColor + ">" + LivingVikingBody.TravelerMark + "</color>";
				}
			}
		}
	}

	/// <summary>
	/// Keeps monsters from spawning near the road a city's Dvergr envoy walks in along while it's awaited (see
	/// EnvoyRoad) - the world's own spawns, its events' and a raid's, since all pick their spots through the spawn system
	/// </summary>
	[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.IsSpawnPointGood))]
	public static class EnvoyRoadSpawnPatch
	{
		/// <summary>
		/// Turns down a spot near the road
		/// </summary>
		/// <param name="spawnPoint">The spot</param>
		/// <param name="__result">Whether the spot will do</param>
		private static void Postfix(ref Vector3 spawnPoint, ref bool __result)
		{
			if (__result && EnvoyRoad.Blocks(spawnPoint))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Gives one of a Dvergr envoy its life in the village it visits as it loads (see EnvoyLife)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.Awake))]
	public static class EnvoyAttachPatch
	{
		/// <summary>
		/// Puts the envoy's life on a creature marked as one of an envoy
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Postfix(Character __instance)
		{
			if (Envoy.Is(__instance))
			{
				EnvoyLife.Attach(__instance.gameObject);
			}
		}
	}

	/// <summary>
	/// Keeps a Dvergr envoy at peace with the vikings and with tamed animals - which the game would set the Dvergr
	/// against while they're aggravated, after a player hurts one of them
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class EnvoyEnemyPatch
	{
		/// <summary>
		/// Turns the pair down as enemies when one is of an envoy and the other a viking or a tamed animal, after the
		/// mod's other rules - so neither picks the other as a target
		/// </summary>
		/// <param name="a">One creature</param>
		/// <param name="b">The other</param>
		/// <param name="__result">Whether they're enemies</param>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(Character a, Character b, ref bool __result)
		{
			if (!__result || a == null || b == null || EnvoyLife.All.Count == 0)
			{
				return;
			}
			bool first = Envoy.Is(a);
			bool second = Envoy.Is(b);
			if (first == second)
			{
				return;
			}
			Character other = (first ? b : a);
			if (VikingCore.IsLivingViking(other) || other.IsTamed())
			{
				__result = false;
			}
		}
	}
}
