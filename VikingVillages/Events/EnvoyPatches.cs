using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Runs the day of one of a Dvergr envoy once the game's AI has had its update, so the game's AI still finds and
	/// fights its enemies while the envoy's life moves it the rest of the time (see EnvoyLife)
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
			if (life != null)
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
	/// against while they're aggravated, after a player hurts one of them - and in a city out of fights until a raid or
	/// the city's call for more to fight (see EnvoyLife.MayFight)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class EnvoyEnemyPatch
	{
		/// <summary>
		/// Turns the pair down as enemies when one is of an envoy and the other a viking or a tamed animal, or the envoy
		/// may not fight now, after the mod's other rules - so neither the envoy nor its foe picks the other as a target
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
				return;
			}
			EnvoyLife life = EnvoyLife.Of(first ? a : b);
			if (life != null && !life.MayFight())
			{
				__result = false;
			}
		}
	}
}
