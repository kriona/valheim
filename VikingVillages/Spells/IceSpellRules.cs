using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What decides when a viking named Elsa casts the Dvergr ice mage's spells (see IceSpells) and how hard they hit -
	/// a PC viking casting both beside her weapons, and an NPC viking casting Icebolt from a distance as she runs for
	/// shelter
	/// </summary>
	internal static class IceSpellRules
	{
		/// <summary>
		/// The farthest Icebolt is cast, the same as the ice mage casts it, and the nearest a PC viking casts it, in
		/// meters - nearer than that she swings her weapon
		/// </summary>
		public const float BoltRange = 15f;
		public const float BoltMinRange = 4f;

		/// <summary>
		/// How near any enemy has to be for an NPC viking to stop casting and run, in meters
		/// </summary>
		public const float CloseRange = 8f;

		/// <summary>
		/// How many enemies Nova has to catch for it to be cast
		/// </summary>
		public const int CrowdCount = 2;

		/// <summary>
		/// Seconds before a PC viking casts Icebolt again, before an NPC viking does, and before a PC viking casts Nova
		/// again - the ice mage waits 6 and 7
		/// </summary>
		public const float BoltCooldown = 8f;
		public const float PeacefulBoltCooldown = 5f;
		public const float NovaCooldown = 15f;

		/// <summary>
		/// Seconds into each spell's cast that it's let go, and that the cast ends, with the player's staff casts it's
		/// shown with
		/// </summary>
		public const float BoltFireTime = 0.5f;
		public const float BoltCastTime = 1f;
		public const float NovaFireTime = 0.6f;
		public const float NovaCastTime = 1.2f;

		/// <summary>
		/// Seconds after a cast ends before her weapon is used again, so an arrow doesn't follow the spell straight away
		/// </summary>
		public const float WeaponRest = 0.5f;

		/// <summary>
		/// Works out when her weapon last attacked as far as her AI goes, so its next attack comes no sooner than
		/// WeaponRest after the cast - the AI attacks once the weapon's interval has passed since then
		/// </summary>
		/// <param name="lastAttack">When the weapon last attacked, in Time.time seconds</param>
		/// <param name="castEnds">When the cast ends, in Time.time seconds</param>
		/// <param name="interval">The weapon's interval between the AI's attacks, in seconds</param>
		/// <returns>The time to note as its last attack</returns>
		internal static float RestedAttackTime(float lastAttack, float castEnds, float interval)
		{
			return(Mathf.Max(lastAttack, castEnds + WeaponRest - interval));
		}

		/// <summary>
		/// Works out how much of the ice mage's damage a spell does in a biome - by how hard its creatures hit compared
		/// with the Mistlands', where the ice mage is, going by the punch a viking of the world has in each (see
		/// BiomeGear.Unarmed), which matches the biome's creatures
		/// </summary>
		/// <param name="biomeUnarmed">The punch of the biome the viking stands in</param>
		/// <param name="mistlandsUnarmed">The Mistlands' punch</param>
		/// <returns>The share, 1 in the Mistlands</returns>
		internal static float Scale(float biomeUnarmed, float mistlandsUnarmed)
		{
			return((mistlandsUnarmed > 0f) ? biomeUnarmed / mistlandsUnarmed : 1f);
		}

		/// <summary>
		/// Checks whether frost hurts a creature enough to cast at it - anything but immune to it, ignoring it or very
		/// resistant to it
		/// </summary>
		/// <param name="frost">The creature's frost modifier</param>
		/// <returns>True when it does</returns>
		internal static bool Hurts(HitData.DamageModifier frost)
		{
			return(frost != HitData.DamageModifier.Immune && frost != HitData.DamageModifier.Ignore && frost != HitData.DamageModifier.VeryResistant);
		}

		/// <summary>
		/// Checks whether an enemy is at the right distance for Icebolt - within BoltRange, and for a PC viking at least
		/// BoltMinRange off, since nearer it's her weapon's
		/// </summary>
		/// <param name="distance">How far off the enemy is, in meters</param>
		/// <param name="peaceful">True for an NPC viking</param>
		/// <returns>True when it is</returns>
		internal static bool BoltDistance(float distance, bool peaceful)
		{
			return(distance <= BoltRange && (peaceful || distance >= BoltMinRange));
		}

		/// <summary>
		/// Checks whether an NPC viking stops casting to run - with an enemy within CloseRange
		/// </summary>
		/// <param name="nearestEnemy">How far off the nearest enemy is, in meters</param>
		/// <returns>True when she runs</returns>
		internal static bool TooClose(float nearestEnemy)
		{
			return(nearestEnemy < CloseRange);
		}

		/// <summary>
		/// Checks whether Nova is worth casting - with at least CrowdCount enemies it would hurt in its reach
		/// </summary>
		/// <param name="enemies">The enemies in its reach that frost hurts</param>
		/// <returns>True when it is</returns>
		internal static bool WantsNova(int enemies)
		{
			return(enemies >= CrowdCount);
		}

		/// <summary>
		/// Works out how far above a point to aim a bolt that falls as it flies so it drops onto the point - the fall
		/// over the time it takes to get there at its speed
		/// </summary>
		/// <param name="distance">How far the point is, in meters</param>
		/// <param name="speed">How fast the bolt flies, in meters a second</param>
		/// <param name="gravity">How fast it falls, in meters a second squared</param>
		/// <returns>The height to aim above it, in meters</returns>
		internal static float Lead(float distance, float speed, float gravity)
		{
			if (speed <= 0f || gravity <= 0f)
			{
				return(0f);
			}
			float time = distance / speed;
			return(0.5f * gravity * time * time);
		}
	}
}
