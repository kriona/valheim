using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// When a viking drinks a healing mead and which one, in a fight at home (see VikingMeads) and on a quest (see
	/// QuestFight.MeadHealing and QuestSim.Health) alike - apart from the game, so it can be tested
	/// </summary>
	internal static class MeadRules
	{
		/// <summary>
		/// The share of its max health a viking drinks a healing mead below
		/// </summary>
		public const float DrinkAt = 0.5f;

		/// <summary>
		/// Checks whether a viking is hurt badly enough to drink a healing mead
		/// </summary>
		/// <param name="health">Its health</param>
		/// <param name="maxHealth">Its max health</param>
		/// <returns>True when it's below DrinkAt of its max health</returns>
		public static bool Hurt(float health, float maxHealth)
		{
			return(maxHealth > 0f && health < maxHealth * DrinkAt);
		}

		/// <summary>
		/// Picks which of the healing meads a viking has it drinks - the weakest that heals all the health it's missing,
		/// keeping the stronger for worse, or the strongest when none does
		/// </summary>
		/// <param name="heals">How much each heals, 0 for one it can't drink</param>
		/// <param name="missing">The health it's missing</param>
		/// <returns>The mead's index, or -1 when none heals</returns>
		public static int Pick(List<float> heals, float missing)
		{
			int weakestEnough = -1;
			int strongest = -1;
			for (int i = 0; i < heals.Count; i++)
			{
				float heal = heals[i];
				if (heal <= 0f)
				{
					continue;
				}
				if (strongest < 0 || heal > heals[strongest])
				{
					strongest = i;
				}
				if (heal >= missing && (weakestEnough < 0 || heal < heals[weakestEnough]))
				{
					weakestEnough = i;
				}
			}
			return((weakestEnough >= 0) ? weakestEnough : strongest);
		}
	}
}
