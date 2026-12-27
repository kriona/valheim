namespace VikingVillages
{
	/// <summary>
	/// When a mage shields itself and those around it with its Staff of Protection or Northern Vengeance, which costs it a
	/// good part of its health
	/// </summary>
	internal static class MageWardRules
	{
		/// <summary>
		/// The least share of its health a mage casts with, so what the spell costs doesn't leave it badly hurt
		/// </summary>
		public const float HealthLeast = 0.8f;

		/// <summary>
		/// How near the enemy may be for a mage to stand still and cast, and how far off it's worth casting for, in meters
		/// </summary>
		public const float EnemyNearest = 4f;
		public const float EnemyFarthest = 30f;

		/// <summary>
		/// How many enemies around are worth casting for when none of them is tough, and how many fellows without the shield
		/// are while the mage has it itself
		/// </summary>
		public const int EnemiesLeast = 3;
		public const int FellowsLeast = 2;

		/// <summary>
		/// Checks whether a fight is worth the health the spell takes - one with a tough monster or several enemies, at the
		/// right distance
		/// </summary>
		/// <param name="tough">Whether the enemy is a tough monster (see VikingCore.IsTough)</param>
		/// <param name="enemies">How many enemies are around</param>
		/// <param name="distance">How far off the enemy the mage fights is, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool WorthFighting(bool tough, int enemies, float distance)
		{
			return((tough || enemies >= EnemiesLeast) && distance >= EnemyNearest && distance <= EnemyFarthest);
		}

		/// <summary>
		/// Checks whether a mage healthy enough casts, by who around it isn't shielded yet
		/// </summary>
		/// <param name="health">The share of its health it has, from 0 to 1</param>
		/// <param name="shielded">Whether it has the spell's effect itself</param>
		/// <param name="fellows">How many of its fellows in reach don't</param>
		/// <returns>True when it does</returns>
		internal static bool Casts(float health, bool shielded, int fellows)
		{
			return(health >= HealthLeast && (!shielded || fellows >= FellowsLeast));
		}

		/// <summary>
		/// Finds why a mage doesn't cast, for the test log
		/// </summary>
		/// <param name="tough">Whether the enemy is a tough monster</param>
		/// <param name="enemies">How many enemies are around</param>
		/// <param name="distance">How far off the enemy the mage fights is, in meters</param>
		/// <param name="health">The share of its health it has, from 0 to 1</param>
		/// <param name="shielded">Whether it has the spell's effect itself</param>
		/// <param name="fellows">How many of its fellows in reach don't</param>
		/// <returns>Why, or null when it casts</returns>
		internal static string WhyHeld(bool tough, int enemies, float distance, float health, bool shielded, int fellows)
		{
			if (WorthFighting(tough, enemies, distance) && Casts(health, shielded, fellows))
			{
				return(null);
			}
			if (!tough && enemies < EnemiesLeast)
			{
				return("too few enemies and none of them tough");
			}
			if (distance < EnemyNearest)
			{
				return("the enemy was too near");
			}
			if (distance > EnemyFarthest)
			{
				return("the enemy was too far off");
			}
			return((health < HealthLeast) ? "too hurt to spare the health" : "already shielded, with too few others who weren't");
		}
	}
}
