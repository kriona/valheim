using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a Flight of the Valkyries' valkyries from making their own idle calls - only the lead cries out, with her own
	/// timing (see ValkyrieFlyover.Fly), and the rest fly in silence - and the Valkyries Drake Raid Assist's, the first of
	/// which cries out once as they reach the raid (see ValkyrieRaidWing)
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.DoIdleSound))]
	public static class ValkyrieFlyoverQuietPatch
	{
		/// <summary>
		/// Skips the idle call of a flight's valkyrie
		/// </summary>
		/// <param name="__instance">The AI</param>
		/// <returns>False to skip the call</returns>
		private static bool Prefix(BaseAI __instance)
		{
			return(!ValkyrieFlyover.IsMember(__instance.m_character));
		}
	}

	/// <summary>
	/// Keeps a Flight of the Valkyries' valkyries and their riders from being hurt by anything as they fly over, falls
	/// included, and the Valkyries Drake Raid Assist's as they fight
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
	public static class ValkyrieFlyoverDamagePatch
	{
		/// <summary>
		/// Skips a hit on one of a flight's valkyries or riders
		/// </summary>
		/// <param name="__instance">The creature hit</param>
		/// <returns>False to skip the hit</returns>
		private static bool Prefix(Character __instance)
		{
			return(!ValkyrieFlyover.IsMember(__instance));
		}
	}

	/// <summary>
	/// Keeps a Flight of the Valkyries' valkyries and riders out of every fight - nothing takes them for an enemy, and they
	/// take nothing for one. The Valkyries Drake Raid Assist's take the raid's creatures for enemies as any Viking or tamed
	/// creature would, so their riders' arrows hit, but nothing takes them for one, so nothing goes after them or hits them
	/// </summary>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
	public static class ValkyrieFlyoverEnemyPatch
	{
		/// <summary>
		/// Settles that a flight's valkyrie or rider and any other creature aren't enemies, and that no creature takes the
		/// raid assist's for one, after the mod's other rules
		/// </summary>
		/// <param name="a">The creature asking</param>
		/// <param name="b">The creature it asks about</param>
		/// <param name="__result">Whether a takes b for an enemy</param>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(Character a, Character b, ref bool __result)
		{
			if (__result && (ValkyrieFlyover.IsMember(b) || (ValkyrieFlyover.IsMember(a) && !ValkyrieFlyover.IsFighter(a))))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Keeps players from getting on a valkyrie of a Flight of the Valkyries or of the Valkyries Drake Raid Assist, whose
	/// saddle her rider sits in
	/// </summary>
	[HarmonyPatch(typeof(Sadle), nameof(Sadle.Interact))]
	public static class ValkyrieFlyoverSaddlePatch
	{
		/// <summary>
		/// Skips using a flight's valkyrie's saddle, before the valkyrie's own seat rules
		/// </summary>
		/// <param name="__instance">The saddle</param>
		/// <param name="__result">Whether the interaction did anything</param>
		/// <returns>False for a flight's valkyrie, to skip the game's interaction</returns>
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(Sadle __instance, ref bool __result)
		{
			if (!ValkyrieFlyover.IsMember(__instance.m_character))
			{
				return(true);
			}
			__result = false;
			return(false);
		}
	}
}
