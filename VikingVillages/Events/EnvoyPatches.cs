using HarmonyLib;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Runs the day of one of a Dvergr envoy once the game's AI has had its update, so the game's AI still finds and
	/// fights its enemies while the envoy's life moves it the rest of the time (see EnvoyLife) - but not while it's
	/// taken over for a handshake on command (see ForcedShake)
	/// </summary>
	[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
	public static class EnvoyAIPatch
	{
		/// <summary>
		/// Runs the envoy's life after the AI's update
		/// </summary>
		/// <param name="__instance">The creature's AI</param>
		/// <param name="dt">Seconds since the last update</param>
		private static void Postfix(MonsterAI __instance, float dt)
		{
			EnvoyLife life = EnvoyLife.Of(__instance);
			if (life != null && !ForcedShake.Has(__instance.m_character))
			{
				life.AfterAI(dt);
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
	/// it's in a city (see Envoy.CityNameMark) - on their hover text and the health bar over them. Its Dvergr vikings
	/// get theirs from their own names (see LivingVikingBody.GetHoverName)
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
		}
	}

	/// <summary>
	/// Shows the name of one of a Dvergr envoy's Dvergr and the key to talk to it on its hover text, when the local
	/// player can (see EnvoyDvergrTalk)
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.GetHoverText))]
	public static class EnvoyDvergrHoverPatch
	{
		/// <summary>
		/// Puts the name and the key ahead of the game's hover text
		/// </summary>
		/// <param name="__instance">The creature</param>
		/// <param name="__result">Its hover text</param>
		private static void Postfix(Character __instance, ref string __result)
		{
			if (__instance is LivingVikingBody || EnvoyLife.All.Count == 0)
			{
				return;
			}
			EnvoyDvergrTalk talk = __instance.GetComponent<EnvoyDvergrTalk>();
			if (talk == null || !talk.CanTalkTo(Player.m_localPlayer))
			{
				return;
			}
			string lines = __instance.GetHoverName() + "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] Talk");
			__result = (string.IsNullOrEmpty(__result) ? lines : lines + "\n" + __result);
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
