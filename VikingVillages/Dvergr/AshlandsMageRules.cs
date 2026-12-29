using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The numbers behind the Ashlands' Dvergr mage (see AshlandsMage) and which of its spells are worth casting at an
	/// enemy
	/// </summary>
	internal static class AshlandsMageRules
	{
		/// <summary>
		/// How many times harder it casts the Mistlands mages' fireball, icebolt, nova and clusterbomb - as much harder as
		/// the Ashlands' rogue's crossbow hits than the Mistlands' rogue's, 210 to 110
		/// </summary>
		internal const float DamageScale = 1.9f;

		/// <summary>
		/// The least time between any two of its casts, in seconds, since with so many spells one is always ready
		/// </summary>
		internal const float CastInterval = 4f;

		/// <summary>
		/// How far it casts lightning, in meters, and how long before it casts it again, in seconds
		/// </summary>
		internal const float LightningRange = 10f;
		internal const float LightningInterval = 8f;

		/// <summary>
		/// How far it casts roots, in meters, and how long before it casts them again, in seconds
		/// </summary>
		internal const float RootsRange = 15f;
		internal const float RootsInterval = 30f;

		/// <summary>
		/// How many roots a cast raises, and how far from where it lands they come up, in meters
		/// </summary>
		internal const int RootsCount = 3;
		internal const float RootsSpread = 2f;

		/// <summary>
		/// How far past where its clusterbomb's bombs can land and burn it leaves room for its enemy moving as it casts, in
		/// degrees to either side and in meters
		/// </summary>
		internal const float BombSpreadMargin = 15f;
		internal const float BombMargin = 2f;

		/// <summary>
		/// Works out the farthest something thrown lands, whatever angle it's thrown at
		/// </summary>
		/// <param name="speed">How fast it's thrown, in meters a second</param>
		/// <param name="gravity">How hard it's pulled down, in meters a second each second</param>
		/// <param name="height">How far below where it's thrown from it lands, in meters</param>
		/// <returns>How far off, in meters</returns>
		internal static float ThrowRange(float speed, float gravity, float height)
		{
			return(speed / gravity * Mathf.Sqrt(speed * speed + 2f * gravity * height));
		}

		/// <summary>
		/// Works out how far a spot is from where the bombs can land - anywhere up to a range off, to either side of the
		/// aim by the spread
		/// </summary>
		/// <param name="spot">The spot from above, counted from the mage</param>
		/// <param name="aim">The way the mage aims from above</param>
		/// <param name="range">The farthest a bomb lands, in meters</param>
		/// <param name="spread">How far to either side one can go, in degrees up to 90</param>
		/// <returns>How far, in meters, 0 where one can land</returns>
		internal static float FromBombs(Vector2 spot, Vector2 aim, float range, float spread)
		{
			float off = spot.magnitude;
			float past = Vector2.Angle(aim, spot) - spread;
			if (past <= 0f)
			{
				return(Mathf.Max(0f, off - range));
			}
			// Beside them, it's how far the spot is from the line the outermost bombs land along
			float along = off * Mathf.Cos(past * Mathf.Deg2Rad);
			float aside = off * Mathf.Sin(past * Mathf.Deg2Rad);
			float over = along - Mathf.Clamp(along, 0f, range);
			return(Mathf.Sqrt(over * over + aside * aside));
		}

		/// <summary>
		/// Checks whether a spell is wasted on an enemy - every kind of damage it does is one the enemy is immune to,
		/// ignores or is very resistant to (see IceSpellRules.Hurts). A spell that does no damage itself never is
		/// </summary>
		/// <param name="damage">The spell's damage</param>
		/// <param name="enemy">What the enemy resists</param>
		/// <returns>True when it is</returns>
		internal static bool Wasted(HitData.DamageTypes damage, HitData.DamageModifiers enemy)
		{
			bool any = false;
			return(Resisted(damage.m_blunt, enemy.m_blunt, ref any) && Resisted(damage.m_slash, enemy.m_slash, ref any) && Resisted(damage.m_pierce, enemy.m_pierce, ref any)
				&& Resisted(damage.m_fire, enemy.m_fire, ref any) && Resisted(damage.m_frost, enemy.m_frost, ref any) && Resisted(damage.m_lightning, enemy.m_lightning, ref any)
				&& Resisted(damage.m_poison, enemy.m_poison, ref any) && Resisted(damage.m_spirit, enemy.m_spirit, ref any) && any);
		}

		/// <summary>
		/// Checks whether one kind of a spell's damage does nothing worth casting it for - it has none, or the enemy
		/// shrugs it off
		/// </summary>
		/// <param name="damage">How much of the kind it does</param>
		/// <param name="modifier">How the enemy takes the kind</param>
		/// <param name="any">Set to true when it does any of the kind</param>
		/// <returns>True when it does nothing</returns>
		private static bool Resisted(float damage, HitData.DamageModifier modifier, ref bool any)
		{
			if (damage <= 0f)
			{
				return(true);
			}
			any = true;
			return(!IceSpellRules.Hurts(modifier));
		}
	}
}
