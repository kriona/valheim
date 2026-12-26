using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// When a viking drinks a healing mead and which one, in a fight at home (see VikingMeads) and on a quest (see
	/// QuestFight.MeadHealing and QuestSim.Health) alike, and when it drinks a stamina mead swimming or in a fight -
	/// apart from the game, so it can be tested
	/// </summary>
	internal static class MeadRules
	{
		/// <summary>
		/// The share of its max health a viking drinks a healing mead below
		/// </summary>
		public const float DrinkAt = 0.5f;

		/// <summary>
		/// How many seconds of swimming a viking's stamina has left when it drinks a stamina mead, so the mead's effect
		/// fills it before it starts to drown
		/// </summary>
		public const float StaminaDrinkSeconds = 2f;

		/// <summary>
		/// Checks whether a swimming viking is about to drown - its stamina lasts StaminaDrinkSeconds or less at the rate
		/// it's using it, or it has none left
		/// </summary>
		/// <param name="stamina">The stamina it has left</param>
		/// <param name="drainPerSecond">The stamina it uses a second, 0 while it isn't swimming anywhere</param>
		/// <returns>True when it is</returns>
		public static bool AboutToDrown(float stamina, float drainPerSecond)
		{
			return(stamina <= System.Math.Max(0f, drainPerSecond) * StaminaDrinkSeconds);
		}

		/// <summary>
		/// How long after an attack it was too tired to roll out of the way of a badly hurt viking drinks a stamina mead,
		/// in seconds
		/// </summary>
		public const float TiredSeconds = 2f;

		/// <summary>
		/// Checks whether a viking in a fight drinks a stamina mead so it can roll - it's badly hurt, hasn't the stamina
		/// for a roll, and was just attacked in a way it would have rolled out of the way of
		/// </summary>
		/// <param name="badlyHurt">Whether it's badly hurt</param>
		/// <param name="stamina">The stamina it has left</param>
		/// <param name="rollCost">The stamina a roll takes</param>
		/// <param name="sinceTired">How long ago it was last too tired to roll out of the way of an attack, in
		/// seconds</param>
		/// <returns>True when it does</returns>
		public static bool TooTiredToRoll(bool badlyHurt, float stamina, float rollCost, float sinceTired)
		{
			return(badlyHurt && stamina < rollCost && sinceTired <= TiredSeconds);
		}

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
		/// Works out the share of a quest's fight a poison resistance mead guards a viking for - as long as its effect
		/// lasts, less the share the Queen's power already guards it for
		/// </summary>
		/// <param name="seconds">How long the fight takes, in seconds</param>
		/// <param name="lasts">How long the mead's effect lasts, in seconds</param>
		/// <param name="powered">The share of the fight the Queen's power is on the viking</param>
		/// <returns>The share, from 0 to 1</returns>
		public static float GuardedShare(float seconds, float lasts, float powered)
		{
			float covered = ((seconds > 0f) ? System.Math.Min(1f, System.Math.Max(0f, lasts) / seconds) : 1f);
			return(covered * (1f - System.Math.Min(1f, System.Math.Max(0f, powered))));
		}

		/// <summary>
		/// Picks which of the meads a viking has it drinks - the weakest that gives back all the health or stamina it's
		/// missing, keeping the stronger for worse, or the strongest when none does
		/// </summary>
		/// <param name="heals">How much each gives back, 0 for one it can't drink</param>
		/// <param name="missing">The health or stamina it's missing</param>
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
