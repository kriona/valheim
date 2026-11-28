using HarmonyLib;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// Heals a PC viking by the food it has eaten, and boosts its healing while it rests by a fire or is rested,
	/// by as much as the game's Resting and Rested effects boost a player's, and slows it while it's wet or cold, by as
	/// much as those effects slow a player's - giving it the weather's effects as it goes (see VikingWeather). A dvergr
	/// viking, which heals the way a creature does, has its healing boosted by its effects, like a trinket's
	/// </summary>
	/// <remarks>
	/// A creature heals in its AI's regeneration without reading its status effects, so the extra is added after the
	/// game's own heal, in proportion to it (see PlayerLikeVikingBody.AfterRegeneration)
	/// </remarks>
	[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.UpdateRegeneration))]
	public static class VikingRegenPatch
	{
		/// <summary>
		/// Notes the viking's health before the game heals it
		/// </summary>
		/// <param name="__instance">The AI healing its creature</param>
		/// <param name="__state">The creature's health, or -1 when it isn't a PC or dvergr viking</param>
		private static void Prefix(BaseAI __instance, out float __state)
		{
			bool playerLike = (__instance.m_character is PlayerLikeVikingBody viking && VikingCore.IsPlayerLikeViking(viking));
			bool dvergr = (__instance.m_character is DvergrVikingBody);
			__state = ((playerLike || dvergr) ? __instance.m_character.GetHealth() : -1f);
		}

		/// <summary>
		/// Gives a PC viking the weather's effects and its rest's and food's healing, and a dvergr viking its effects'
		/// </summary>
		/// <param name="__instance">The AI healing its creature</param>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="__state">The creature's health before, or -1 when it isn't a PC or dvergr viking</param>
		private static void Postfix(BaseAI __instance, float dt, float __state)
		{
			if (__state < 0f)
			{
				return;
			}
			if (__instance.m_character is PlayerLikeVikingBody viking)
			{
				viking.AfterRegeneration(dt, __state);
			}
			else if (__instance.m_character is DvergrVikingBody dvergr)
			{
				float multiplier = 1f;
				dvergr.GetSEMan().ModifyHealthRegen(ref multiplier);
				float delta = VikingBodyRules.RegenDelta(dvergr.GetHealth() - __state, multiplier);
				if (delta > 0f)
				{
					dvergr.Heal(delta, false);
				}
			}
		}
	}
}
