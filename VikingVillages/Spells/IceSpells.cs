using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Dvergr ice mage's spells as a viking named Elsa casts them - Icebolt, a bolt of ice flung at an enemy, and
	/// Nova, a burst of frost around her - with the ice mage's own bolt, burst and effects, the player's staff casts in
	/// place of the dvergr's, which a viking's body doesn't have, and their damage scaled to her own biome (see
	/// IceSpellRules.Scale) and rolled by her Elemental Magic, as a player's staff hit is
	/// </summary>
	/// <remarks>
	/// The spells are cast straight from the ice mage's spell items rather than given to her, so they never show in
	/// her inventory - the bolt and burst are spawned on the client that owns her, the way Attack spawns them, and their
	/// ZNetViews show them on every client. Neither hits her or anyone who isn't her enemy
	/// </remarks>
	internal static class IceSpells
	{
		/// <summary>
		/// The spells
		/// </summary>
		internal enum Spell
		{
			Bolt,
			Nova
		}

		/// <summary>
		/// The ice mage and its two spells
		/// </summary>
		private const string MagePrefab = "DvergerMageIce";
		private const string BoltPrefab = "DvergerStaffIce_icebolt";
		private const string NovaPrefab = "DvergerStaffNova";

		/// <summary>
		/// The player's casts each spell is shown with - the Staff of Embers' first fireball for Icebolt and the Dead
		/// Raiser's summoning for Nova
		/// </summary>
		private const string BoltAnimation = "staff_fireball0";
		private const string NovaAnimation = "staff_summon";

		/// <summary>
		/// About where Icebolt leaves her hand, for weighing a bolt before she casts it (see Start) - how far above her
		/// feet and ahead of her, in meters
		/// </summary>
		public const float BoltLift = 1.4f;
		public const float BoltAhead = 0.8f;

		/// <summary>
		/// How far Nova reaches when its burst can't say, in meters - the ice mage's
		/// </summary>
		private const float FallbackNovaReach = 5f;

		/// <summary>
		/// The ice mage's spell items, once found
		/// </summary>
		private static ItemDrop.ItemData bolt;
		private static ItemDrop.ItemData nova;

		/// <summary>
		/// Finds the ice mage's spell items among what the game gives it, once it's loaded
		/// </summary>
		/// <returns>True when both are found</returns>
		private static bool Find()
		{
			if (bolt != null && nova != null)
			{
				return(true);
			}
			GameObject mage = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(MagePrefab) : null);
			Humanoid humanoid = ((mage != null) ? mage.GetComponent<Humanoid>() : null);
			if (humanoid == null || humanoid.m_defaultItems == null)
			{
				return(false);
			}
			foreach (GameObject carried in humanoid.m_defaultItems)
			{
				ItemDrop drop = ((carried != null) ? carried.GetComponent<ItemDrop>() : null);
				if (drop == null)
				{
					continue;
				}
				if (carried.name == BoltPrefab)
				{
					bolt = drop.m_itemData;
				}
				else if (carried.name == NovaPrefab)
				{
					nova = drop.m_itemData;
				}
			}
			return(bolt != null && nova != null);
		}

		/// <summary>
		/// Gets a spell's item
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <returns>The item, or null when the ice mage's can't be found</returns>
		private static ItemDrop.ItemData Item(Spell spell)
		{
			Find();
			return((spell == Spell.Bolt) ? bolt : nova);
		}

		/// <summary>
		/// Checks whether a spell can be cast - the ice mage's item for it is found, with what it lets go
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <returns>True when it can</returns>
		public static bool Has(Spell spell)
		{
			ItemDrop.ItemData item = Item(spell);
			return(item != null && item.m_shared.m_attack != null && item.m_shared.m_attack.m_attackProjectile != null);
		}

		/// <summary>
		/// Gets a spell's name for the log
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <returns>The name</returns>
		public static string Name(Spell spell)
		{
			return((spell == Spell.Bolt) ? "Icebolt" : "Nova");
		}

		/// <summary>
		/// Gets how far Nova reaches from her
		/// </summary>
		/// <returns>The reach, in meters</returns>
		public static float NovaReach()
		{
			Aoe aoe = (Has(Spell.Nova) ? nova.m_shared.m_attack.m_attackProjectile.GetComponent<Aoe>() : null);
			return((aoe != null && aoe.m_radius > 0f) ? aoe.m_radius : FallbackNovaReach);
		}

		/// <summary>
		/// Gets Icebolt's bolt and how fast it flies
		/// </summary>
		/// <param name="speed">Set to its speed, in meters a second</param>
		/// <returns>The bolt, or null when it can't be found</returns>
		public static Projectile BoltProjectile(out float speed)
		{
			speed = 0f;
			if (!Has(Spell.Bolt))
			{
				return(null);
			}
			speed = bolt.m_shared.m_attack.m_projectileVel;
			return(bolt.m_shared.m_attack.m_attackProjectile.GetComponent<Projectile>());
		}

		/// <summary>
		/// Works out how much of a viking's spells' damage is the ice mage's, by her own biome (see
		/// VikingCore.BiomeIndex and IceSpellRules.Scale)
		/// </summary>
		/// <param name="caster">The viking casting them</param>
		/// <returns>The share, 1 for a viking with no core</returns>
		public static float DamageScale(Humanoid caster)
		{
			VikingCore core = ((caster != null) ? caster.GetComponent<VikingCore>() : null);
			return((core != null) ? BiomeScale(core.BiomeIndex()) : 1f);
		}

		/// <summary>
		/// Works out how much of the ice mage's damage a spell does in a biome (see IceSpellRules.Scale)
		/// </summary>
		/// <param name="biome">The biome, by VikingGear's order</param>
		/// <returns>The share</returns>
		public static float BiomeScale(int biome)
		{
			return(IceSpellRules.Scale(VikingGear.Get(biome).Unarmed, VikingGear.Get(VikingGear.IndexOf(Heightmap.Biome.Mistlands)).Unarmed));
		}

		/// <summary>
		/// Gets a spell's full damage in the Mistlands, before her skill rolls it - Icebolt's, and for Nova the ice
		/// mage's burst's own, unless the burst is set to take the spell's
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <param name="damage">Set to its damage, or none when it can't be cast</param>
		/// <returns>True when it can be cast</returns>
		public static bool FullDamage(Spell spell, out HitData.DamageTypes damage)
		{
			damage = new HitData.DamageTypes();
			if (!Has(spell))
			{
				return(false);
			}
			if (spell == Spell.Bolt)
			{
				damage = bolt.m_shared.m_damages;
				return(true);
			}
			Aoe source = nova.m_shared.m_attack.m_attackProjectile.GetComponent<Aoe>();
			damage = ((source != null && !source.m_useAttackSettings) ? source.m_damage : nova.m_shared.m_damages);
			return(true);
		}

		/// <summary>
		/// Starts a spell's cast - the player's staff cast for it and the ice mage's effects as it begins, on every
		/// client through the viking's animator and ZDO
		/// </summary>
		/// <param name="caster">The viking casting it</param>
		/// <param name="spell">The spell</param>
		public static void Begin(Humanoid caster, Spell spell)
		{
			ItemDrop.ItemData item = Item(spell);
			if (item == null)
			{
				return;
			}
			caster.m_zanim.SetTrigger((spell == Spell.Bolt) ? BoltAnimation : NovaAnimation);
			Transform at = caster.transform;
			item.m_shared.m_startEffect.Create(at.position, at.rotation, at, 1f, -1, caster.GetZDOID());
			item.m_shared.m_attack.m_startEffect.Create(at.position, at.rotation, at, 1f, -1, caster.GetZDOID());
		}

		/// <summary>
		/// Lets Icebolt go at an enemy from the viking's right hand, where the cast's throw ends (see HandStart), aimed
		/// above it by how far the bolt falls on the way (see IceSpellRules.Lead)
		/// </summary>
		/// <param name="caster">The viking casting it</param>
		/// <param name="target">The enemy</param>
		/// <returns>The frost damage it carries, or 0 when it isn't let go</returns>
		public static float CastBolt(Humanoid caster, Character target)
		{
			Projectile prefab = BoltProjectile(out float speed);
			if (prefab == null || target == null || speed <= 0f)
			{
				return(0f);
			}
			Vector3 start = HandStart(caster, target.GetCenterPoint());
			Vector3 aim = Aim(start, target.GetCenterPoint(), speed, prefab.m_gravity);
			GameObject shot = Object.Instantiate(prefab.gameObject, start, Quaternion.LookRotation(aim));
			HitData hit = Hit(caster, bolt, bolt.m_shared.m_damages);
			Projectile projectile = shot.GetComponent<Projectile>();
			projectile.m_hitFriendly = false;
			projectile.m_hitOwner = false;
			projectile.Setup(caster, aim * speed, bolt.m_shared.m_attack.m_attackHitNoise, hit, null, null);
			Quaternion rotation = Quaternion.LookRotation(aim);
			bolt.m_shared.m_triggerEffect.Create(start, rotation, null, 1f, -1, caster.GetZDOID());
			bolt.m_shared.m_attack.m_triggerEffect.Create(start, rotation, null, 1f, -1, caster.GetZDOID());
			return(hit.m_damage.m_frost);
		}

		/// <summary>
		/// Lets Nova go around the viking - the ice mage's burst at her feet, doing its own damage scaled to her biome
		/// </summary>
		/// <param name="caster">The viking casting it</param>
		/// <returns>The frost damage it does, or 0 when it isn't let go</returns>
		public static float CastNova(Humanoid caster)
		{
			if (!FullDamage(Spell.Nova, out HitData.DamageTypes damage))
			{
				return(0f);
			}
			GameObject prefab = nova.m_shared.m_attack.m_attackProjectile;
			Transform at = caster.transform;
			GameObject burst = Object.Instantiate(prefab, at.position, at.rotation);
			HitData hit = Hit(caster, nova, damage);
			Aoe aoe = burst.GetComponent<Aoe>();
			if (aoe != null)
			{
				aoe.m_hitFriendly = false;
				aoe.m_hitOwner = false;
				aoe.m_damage = hit.m_damage;
			}
			burst.GetComponent<IProjectile>()?.Setup(caster, Vector3.zero, nova.m_shared.m_attack.m_attackHitNoise, hit, null, null);
			nova.m_shared.m_triggerEffect.Create(at.position, at.rotation, at, 1f, -1, caster.GetZDOID());
			nova.m_shared.m_attack.m_triggerEffect.Create(at.position, at.rotation, at, 1f, -1, caster.GetZDOID());
			return(hit.m_damage.m_frost);
		}

		/// <summary>
		/// Works out about where Icebolt leaves the viking - BoltLift above her feet and BoltAhead in front of her,
		/// toward the enemy, near where her hand ends the cast's throw - for weighing a bolt before she casts it
		/// </summary>
		/// <param name="caster">The viking's transform</param>
		/// <param name="target">Where the enemy's middle is</param>
		/// <returns>The point</returns>
		public static Vector3 Start(Transform caster, Vector3 target)
		{
			Vector3 forward = target - caster.position;
			forward.y = 0f;
			forward = ((forward.sqrMagnitude < 0.0001f) ? caster.forward : forward.normalized);
			return(caster.position + Vector3.up * BoltLift + forward * BoltAhead);
		}

		/// <summary>
		/// Works out where Icebolt leaves the viking's hand - her right hand as the cast's throw ends, or where Start puts
		/// it when her body has no hand to find
		/// </summary>
		/// <param name="caster">The viking casting it</param>
		/// <param name="target">Where the enemy's middle is</param>
		/// <returns>The point</returns>
		public static Vector3 HandStart(Humanoid caster, Vector3 target)
		{
			Transform hand = ((caster.m_visEquipment != null) ? caster.m_visEquipment.m_rightHand : null);
			return((hand != null) ? hand.position : Start(caster.transform, target));
		}

		/// <summary>
		/// Works out which way to let Icebolt go so it drops onto a point
		/// </summary>
		/// <param name="start">Where it's let go from</param>
		/// <param name="target">The point</param>
		/// <param name="speed">How fast it flies, in meters a second</param>
		/// <param name="gravity">How fast it falls, in meters a second squared</param>
		/// <returns>The direction, of unit length</returns>
		public static Vector3 Aim(Vector3 start, Vector3 target, float speed, float gravity)
		{
			Vector3 toward = target + Vector3.up * IceSpellRules.Lead(Vector3.Distance(start, target), speed, gravity) - start;
			return((toward.sqrMagnitude < 0.0001f) ? Vector3.forward : toward.normalized);
		}

		/// <summary>
		/// Builds a spell's hit the way Attack builds a player's staff's - its damage scaled to the viking's own biome
		/// (see DamageScale), rolled by her Elemental Magic the way a player's staff hit is (see
		/// VikingBody.GetRandomSkillFactor), with its push rolled the same, and changed by what her status effects do to
		/// Elemental Magic attacks
		/// </summary>
		/// <param name="caster">The viking casting it</param>
		/// <param name="item">The spell's item</param>
		/// <param name="damage">Its full damage in the Mistlands</param>
		/// <returns>The hit</returns>
		private static HitData Hit(Humanoid caster, ItemDrop.ItemData item, HitData.DamageTypes damage)
		{
			ItemDrop.ItemData.SharedData shared = item.m_shared;
			float skill = caster.GetRandomSkillFactor(Skills.SkillType.ElementalMagic);
			HitData hit = new HitData();
			hit.m_damage = damage;
			hit.m_damage.Modify(DamageScale(caster) * skill);
			hit.m_pushForce = shared.m_attackForce * skill;
			hit.m_backstabBonus = shared.m_backstabBonus;
			hit.m_blockable = shared.m_blockable;
			hit.m_dodgeable = shared.m_dodgeable;
			hit.m_skill = Skills.SkillType.ElementalMagic;
			hit.m_statusEffectHash = ((shared.m_attackStatusEffect != null && (shared.m_attackStatusEffectChance >= 1f || Random.value < shared.m_attackStatusEffectChance)) ? shared.m_attackStatusEffect.NameHash() : 0);
			hit.SetAttacker(caster);
			hit.m_hitType = HitData.HitType.EnemyHit;
			caster.GetSEMan().ModifyAttack(Skills.SkillType.ElementalMagic, ref hit);
			return(hit);
		}
	}
}
