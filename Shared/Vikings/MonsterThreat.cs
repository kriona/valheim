using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// Weighs up what a monster can do to a viking - how hard it hits and how far it reaches - from the attacks the
	/// game gives it, so a viking can tell a tough one from one it can take on (see VikingCore.IsTough) and keep out
	/// of its reach (see VillageLife.UpdateKite)
	/// </summary>
	/// <remarks>
	/// A monster fighting with the weapons in its inventory is weighed by them each time, since two of the same prefab
	/// can carry different ones, like vikings, and one's gear can change or load after it spawns. One with none is
	/// weighed by the weapons its prefab gives it, which are the same for every one of that prefab, so they're
	/// remembered by prefab name
	/// </remarks>
	internal static class MonsterThreat
	{
		/// <summary>
		/// How far a monster with no attack the game says the reach of reaches, past its own size, in meters
		/// </summary>
		internal const float DefaultReach = 2f;

		/// <summary>
		/// Checks whether a creature is a root, or any other monster that can't move from where it stands, which the
		/// vikings fighting hand to hand keep clear of
		/// </summary>
		/// <param name="creature">The creature</param>
		/// <returns>True when it is</returns>
		public static bool IsRoot(Character creature)
		{
			return(creature != null && !creature.IsPlayer() && creature.m_speed <= 0f && creature.m_runSpeed <= 0f && creature.m_walkSpeed <= 0f && creature.GetBaseAI() != null);
		}

		/// <summary>
		/// What the weapons each monster prefab gives do, by prefab name - the hardest hit at one star and the farthest
		/// reach hand to hand, past the monster's own size
		/// </summary>
		private static readonly Dictionary<string, KeyValuePair<float, float>> known = new Dictionary<string, KeyValuePair<float, float>>();

		/// <summary>
		/// What one of a monster's attacks does
		/// </summary>
		internal struct Swing
		{
			/// <summary>
			/// The damage it deals at one star, scaled by the attack
			/// </summary>
			public float Hit;

			/// <summary>
			/// How far it reaches, in meters past the monster's own size
			/// </summary>
			public float Range;

			/// <summary>
			/// Whether it shoots or throws, so its range isn't a reach hand to hand
			/// </summary>
			public bool Projectile;
		}

		/// <summary>
		/// Finds a monster's hardest hit - the most any of its attacks deals, the way the game scales it by the attack
		/// and the monster's stars, with a bow's or crossbow's best ammo the monster carries, and a zombie viking's by
		/// its skill and its biome's MeleeScale the way its hits are scaled as it deals them (see VikingHit), or by its
		/// biome's punch when it carries no weapon (see PunchHit)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The damage, or 0 when it has no attacks the game says the damage of</returns>
		public static float Hit(Character monster)
		{
			return(Read(monster).Key * LevelFactor(monster.GetLevel()));
		}

		/// <summary>
		/// Finds how far a monster reaches hand to hand from its middle - the farthest of its attacks that don't shoot or
		/// throw, past its own size
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The reach, in meters</returns>
		public static float Reach(Character monster)
		{
			return(Read(monster).Value + monster.GetRadius());
		}

		/// <summary>
		/// Finds how far a creature of a prefab will reach hand to hand from its middle, before one has spawned - the
		/// farthest of the attacks its prefab gives it, past its size the way Character.GetRadius works it out from the
		/// prefab's collider
		/// </summary>
		/// <param name="prefab">The creature's prefab, or null</param>
		/// <returns>The reach, in meters, or DefaultReach when it's no creature</returns>
		public static float PrefabReach(GameObject prefab)
		{
			Character monster = ((prefab != null) ? prefab.GetComponent<Character>() : null);
			if (monster == null)
			{
				return(DefaultReach);
			}
			KeyValuePair<float, float> read = ReadPrefab(prefab.name, monster);
			CapsuleCollider collider = prefab.GetComponent<CapsuleCollider>();
			float radius = 0f;
			if (collider != null)
			{
				radius = ((monster.IsPlayer() || monster.m_useAltStatusEffectScaling) ? collider.radius : collider.radius * prefab.transform.localScale.magnitude);
			}
			return(read.Value + radius);
		}

		/// <summary>
		/// Finds the hardest hit of a creature of a prefab before one has spawned, at one star - the most any of the
		/// attacks its prefab gives it deals
		/// </summary>
		/// <param name="monster">The creature on the prefab</param>
		/// <returns>The damage, or 0 when its prefab gives it no attacks, like a zombie viking's, which are rolled as it
		/// spawns</returns>
		public static float PrefabHit(Character monster)
		{
			return(ReadPrefab(monster.gameObject.name, monster).Key);
		}

		/// <summary>
		/// Reads the attacks a monster's prefab gives it, remembered for each prefab
		/// </summary>
		/// <param name="name">The prefab's name</param>
		/// <param name="monster">The monster, or the one on the prefab</param>
		/// <returns>Its hardest hit at one star, and its farthest reach hand to hand past its own size</returns>
		private static KeyValuePair<float, float> ReadPrefab(string name, Character monster)
		{
			if (!known.TryGetValue(name, out KeyValuePair<float, float> read))
			{
				read = Weigh(Swings(Given(monster), null));
				known[name] = read;
			}
			return(read);
		}

		/// <summary>
		/// Checks whether a monster can hit from afar - one of the weapons it carries has an attack that shoots or throws,
		/// like a greydwarf's stone, a shaman's bolt or a viking's bow
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>True when it can</returns>
		public static bool Shoots(Character monster)
		{
			Humanoid armed = monster as Humanoid;
			Inventory inventory = ((armed != null) ? armed.GetInventory() : null);
			if (inventory == null)
			{
				return(false);
			}
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				if (item.IsWeapon() && (Shoots(item.m_shared.m_attack) || Shoots(item.m_shared.m_secondaryAttack)))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an attack shoots or throws something
		/// </summary>
		/// <param name="attack">The attack, or null</param>
		/// <returns>True when it does</returns>
		private static bool Shoots(Attack attack)
		{
			return(attack != null && IsShot(attack.m_attackType));
		}

		/// <summary>
		/// Checks whether a kind of attack shoots or throws something - a projectile, or one it lets loose with a trigger
		/// </summary>
		/// <param name="type">The kind of attack</param>
		/// <returns>True when it does</returns>
		internal static bool IsShot(Attack.AttackType type)
		{
			return(type == Attack.AttackType.Projectile || type == Attack.AttackType.TriggerProjectile);
		}

		/// <summary>
		/// Checks whether a kind of attack can harm anyone - not a taunt, a scream or a seeker's takeoff, whose weapon
		/// has a range and often damage that the game never deals (see Attack.DoNonAttack)
		/// </summary>
		/// <param name="type">The kind of attack</param>
		/// <returns>True when it can</returns>
		internal static bool Strikes(Attack.AttackType type)
		{
			return(type != Attack.AttackType.None);
		}

		/// <summary>
		/// How much faster a push makes a creature for each unit of its force over the creature's mass, the way
		/// Character.ApplyPushback scales it
		/// </summary>
		internal const float PushScale = 2.5f;

		/// <summary>
		/// Finds the hardest push of a monster's attacks - its weapon's force times the attack's, the way an attack
		/// pushes what it hits (see Attack) - from the weapons it carries, or those its prefab gives it when it carries
		/// none. Only a weapon's first attack counts, since a monster's AI never makes another
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The push's force, or 0 when it has no attacks</returns>
		public static float HardestPush(Character monster)
		{
			List<ItemDrop.ItemData> weapons = Carried(monster);
			if (weapons.Count == 0)
			{
				weapons = Given(monster);
			}
			float push = 0f;
			foreach (ItemDrop.ItemData weapon in weapons)
			{
				Attack attack = weapon.m_shared.m_attack;
				if (attack != null)
				{
					push = Mathf.Max(push, weapon.m_shared.m_attackForce * attack.m_forceMultiplier);
				}
			}
			return(push);
		}

		/// <summary>
		/// Works out how fast a push throws a creature, the way Character.ApplyPushback does - its force, less for gear
		/// that slows the creature, over the creature's mass, times PushScale
		/// </summary>
		/// <param name="push">The push's force</param>
		/// <param name="movementModifier">What the creature's gear does to its speed, like -0.05 for each piece of iron
		/// armor</param>
		/// <param name="mass">The creature's body's mass</param>
		/// <returns>The speed it's thrown at, in meters a second, or 0 for a body with no mass</returns>
		internal static float PushSpeed(float push, float movementModifier, float mass)
		{
			if (mass <= 0f)
			{
				return(0f);
			}
			return(push * Mathf.Clamp01(1f + movementModifier) / mass * PushScale);
		}

		/// <summary>
		/// Works out how much harder a monster's stars make it hit - half as hard again for each star past the first
		/// </summary>
		/// <param name="level">The monster's level, 1 for no stars</param>
		/// <returns>The factor its one-star hit is multiplied by</returns>
		internal static float LevelFactor(int level)
		{
			return(1f + Mathf.Max(0, level - 1) * 0.5f);
		}

		/// <summary>
		/// Works out how hard an attack hits - all the damage it deals to a creature, leaving out what only harms trees,
		/// rocks and pieces, scaled by the attack
		/// </summary>
		/// <param name="damage">The weapon's damage</param>
		/// <param name="multiplier">The attack's damage multiplier</param>
		/// <returns>The damage</returns>
		internal static float SwingHit(HitData.DamageTypes damage, float multiplier)
		{
			float total = damage.m_damage + damage.GetTotalPhysicalDamage() + damage.GetTotalElementalDamage() + damage.m_poison + damage.m_spirit;
			return(total * multiplier);
		}

		/// <summary>
		/// Works out how hard a shot hits - the weapon's damage with the ammo that adds the most to it, the way the game
		/// adds the ammo's damage to the shot, scaled by the attack (see SwingHit)
		/// </summary>
		/// <param name="damage">The weapon's damage</param>
		/// <param name="ammo">The damage of each kind of ammo the shooter carries for it, none for the weapon alone</param>
		/// <param name="multiplier">The attack's damage multiplier</param>
		/// <returns>The damage</returns>
		internal static float ShotHit(HitData.DamageTypes damage, List<HitData.DamageTypes> ammo, float multiplier)
		{
			float best = SwingHit(damage, multiplier);
			foreach (HitData.DamageTypes shot in ammo)
			{
				HitData.DamageTypes total = damage;
				total.Add(shot);
				best = Mathf.Max(best, SwingHit(total, multiplier));
			}
			return(best);
		}

		/// <summary>
		/// Works out how hard a viking's attack hits as it deals it - scaled by its skill with the weapon, on average, the
		/// way a player's is (see VikingCore.SkillScaled), and an attack hand to hand by its biome's MeleeScale (see
		/// VikingCore.DamageScale)
		/// </summary>
		/// <param name="hit">The attack's hit (see SwingHit)</param>
		/// <param name="projectile">Whether it shoots or throws</param>
		/// <param name="meleeScale">How much harder the viking hits hand to hand than a player of its skill</param>
		/// <param name="skill">Its skill with the weapon, from 0 to 1</param>
		/// <returns>The damage</returns>
		internal static float VikingHit(float hit, bool projectile, float meleeScale, float skill)
		{
			float scale = (projectile ? 1f : meleeScale);
			return(hit * scale * Mathf.Lerp(VikingCore.SkillDamageBase, 1f, Mathf.Clamp01(skill)));
		}

		/// <summary>
		/// Finds how much harder a zombie viking hits hand to hand than a player of its skill - its biome's MeleeScale,
		/// read from the data on its ZDO the way VikingCore.DamageScale reads it, its biome where it stands when its data
		/// doesn't say, and none for a tombstone viking or one with no data yet, the same as DamageScale
		/// </summary>
		/// <remarks>
		/// The data is read from the ZDO rather than the zombie's VikingCore, which is Zombie Apocalypse's own type, so it
		/// works with any version of it - its MeleeScale is this mod's copy of the table
		/// </remarks>
		/// <param name="monster">The zombie viking</param>
		/// <returns>The multiplier</returns>
		private static float ZombieMeleeScale(Character monster)
		{
			VikingData data = ZombieData(monster);
			if (data == null || data.Tombstone)
			{
				return(1f);
			}
			return(VikingGear.Get(ZombieBiome(monster, data)).MeleeScale);
		}

		/// <summary>
		/// Reads a zombie viking's data from its ZDO, rather than from its VikingCore, which is Zombie Apocalypse's own
		/// type, so it works with any version of it
		/// </summary>
		/// <param name="monster">The zombie viking</param>
		/// <returns>Its data, or null when it has none yet</returns>
		private static VikingData ZombieData(Character monster)
		{
			ZDO zdo = ((monster.m_nview != null && monster.m_nview.IsValid()) ? monster.m_nview.GetZDO() : null);
			return((zdo != null) ? VikingData.FromBytes(zdo.GetByteArray(VikingCore.DataKey)) : null);
		}

		/// <summary>
		/// Finds the biome a zombie viking's gear, fists and MeleeScale come from, the way VikingCore.BiomeIndex finds it
		/// - from its data, or where it stands when its data doesn't say or it has none yet
		/// </summary>
		/// <param name="monster">The zombie viking</param>
		/// <param name="data">Its data, or null</param>
		/// <returns>The index into VikingGear's tables</returns>
		private static int ZombieBiome(Character monster, VikingData data)
		{
			if (data != null && data.Biome >= 0)
			{
				return(data.Biome);
			}
			return((WorldGenerator.instance != null) ? VikingGear.IndexOf(WorldGenerator.instance.GetBiome(monster.transform.position)) : 0);
		}

		/// <summary>
		/// Works out how hard a viking's punch hits as it deals it - its biome's punch in place of a player's fists (see
		/// VikingCore.DamageScale), scaled by the attack and by its Unarmed skill, on average (see VikingHit)
		/// </summary>
		/// <param name="punch">Its biome's punch (see BiomeGear.Unarmed)</param>
		/// <param name="multiplier">The punch's damage multiplier</param>
		/// <param name="skill">Its Unarmed skill, from 0 to 1</param>
		/// <returns>The damage</returns>
		internal static float PunchHit(float punch, float multiplier, float skill)
		{
			return(VikingHit(punch * multiplier, false, 1f, skill));
		}

		/// <summary>
		/// Weighs a zombie viking's punch, for one that carries no weapon - its body's fists, hitting for its biome's
		/// punch the way VikingCore.DamageScale makes them at hit time, whatever kind of zombie viking it is (see
		/// PunchHit), and reaching as far as a punch
		/// </summary>
		/// <param name="monster">The zombie viking</param>
		/// <returns>The punch, or none when its body has no fists to punch with</returns>
		private static List<Swing> ZombiePunch(Character monster)
		{
			List<Swing> swings = new List<Swing>();
			Humanoid humanoid = monster as Humanoid;
			ItemDrop unarmed = ((humanoid != null) ? humanoid.m_unarmedWeapon : null);
			ItemDrop.ItemData fists = ((unarmed != null) ? unarmed.m_itemData : null);
			Attack attack = ((fists != null && fists.m_shared != null) ? fists.m_shared.m_attack : null);
			if (attack == null)
			{
				return(swings);
			}
			float punch = VikingGear.Get(ZombieBiome(monster, ZombieData(monster))).Unarmed;
			swings.Add(new Swing
			{
				Hit = PunchHit(punch, attack.m_damageMultiplier, monster.GetSkillFactor(fists.m_shared.m_skillType)),
				Range = Mathf.Max(fists.m_shared.m_aiAttackRange, attack.m_attackRange),
				Projectile = false
			});
			return(swings);
		}

		/// <summary>
		/// Weighs up a monster's attacks - its hardest hit, and its farthest reach hand to hand, leaving out attacks that
		/// shoot or throw, or DefaultReach when it has none that reach anywhere
		/// </summary>
		/// <param name="swings">The attacks</param>
		/// <returns>The hardest hit, or 0 with no attacks, and the farthest reach past its own size</returns>
		internal static KeyValuePair<float, float> Weigh(List<Swing> swings)
		{
			float hit = 0f;
			float reach = 0f;
			foreach (Swing swing in swings)
			{
				hit = Mathf.Max(hit, swing.Hit);
				if (!swing.Projectile)
				{
					reach = Mathf.Max(reach, swing.Range);
				}
			}
			return(new KeyValuePair<float, float>(hit, ((reach > 0f) ? reach : DefaultReach)));
		}

		/// <summary>
		/// Reads a monster's attacks from the weapons it fights with - those it carries each time (see Carried), with the
		/// ammo it carries for them and a zombie viking's skill and MeleeScale, a zombie viking's punch when it carries
		/// none (see ZombiePunch), or those its prefab gives it, remembered for each prefab
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>Its hardest hit at one star, and its farthest reach hand to hand past its own size</returns>
		private static KeyValuePair<float, float> Read(Character monster)
		{
			List<ItemDrop.ItemData> carried = Carried(monster);
			if (carried.Count > 0)
			{
				return(Weigh(Swings(carried, monster)));
			}
			// A zombie viking's punch goes by its own biome and skill, so it isn't remembered for its prefab
			if (VikingCore.IsZombieViking(monster))
			{
				return(Weigh(ZombiePunch(monster)));
			}
			return(ReadPrefab(Utils.GetPrefabName(monster.gameObject), monster));
		}

		/// <summary>
		/// Lists what each of a monster's weapons does when it attacks with it - a bow or crossbow with the best ammo the
		/// monster carries for it, and a zombie viking's attacks as it deals them (see VikingHit)
		/// </summary>
		/// <param name="weapons">The weapons</param>
		/// <param name="carrier">The monster carrying them, or null for weapons its prefab gives it, which are weighed
		/// alone</param>
		/// <returns>Their attacks, leaving out weapons with no attack or one that harms no one (see Strikes)</returns>
		private static List<Swing> Swings(List<ItemDrop.ItemData> weapons, Character carrier)
		{
			List<Swing> swings = new List<Swing>();
			bool viking = (carrier != null && VikingCore.IsZombieViking(carrier));
			float meleeScale = (viking ? ZombieMeleeScale(carrier) : 1f);
			foreach (ItemDrop.ItemData weapon in weapons)
			{
				Attack attack = weapon.m_shared.m_attack;
				if (attack == null || !Strikes(attack.m_attackType))
				{
					continue;
				}
				bool projectile = (attack.m_attackType == Attack.AttackType.Projectile);
				float hit = ShotHit(weapon.GetDamage(), AmmoFor(weapon, carrier), attack.m_damageMultiplier);
				if (viking)
				{
					hit = VikingHit(hit, projectile, meleeScale, carrier.GetSkillFactor(weapon.m_shared.m_skillType));
				}
				swings.Add(new Swing
				{
					Hit = hit,
					Range = Mathf.Max(weapon.m_shared.m_aiAttackRange, attack.m_attackRange),
					Projectile = projectile
				});
			}
			return(swings);
		}

		/// <summary>
		/// Lists the damage of each piece of ammo a monster carries that a weapon shoots
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <param name="carrier">The monster, or null</param>
		/// <returns>The ammo's damage, none when the weapon takes no ammo or the monster carries none for it</returns>
		private static List<HitData.DamageTypes> AmmoFor(ItemDrop.ItemData weapon, Character carrier)
		{
			List<HitData.DamageTypes> ammo = new List<HitData.DamageTypes>();
			Humanoid humanoid = carrier as Humanoid;
			Inventory inventory = ((humanoid != null) ? humanoid.GetInventory() : null);
			string ammoType = weapon.m_shared.m_ammoType;
			if (inventory == null || string.IsNullOrEmpty(ammoType))
			{
				return(ammo);
			}
			foreach (ItemDrop.ItemData item in inventory.GetAllItems())
			{
				ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
				if ((type == ItemDrop.ItemData.ItemType.Ammo || type == ItemDrop.ItemData.ItemType.AmmoNonEquipable) && item.m_shared.m_ammoType == ammoType)
				{
					ammo.Add(item.GetDamage());
				}
			}
			return(ammo);
		}

		/// <summary>
		/// Lists the weapons a monster carries in its inventory that it fights with (see FightsWith)
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The weapons, none when it isn't a humanoid</returns>
		private static List<ItemDrop.ItemData> Carried(Character monster)
		{
			Humanoid humanoid = monster as Humanoid;
			Inventory inventory = ((humanoid != null) ? humanoid.GetInventory() : null);
			if (inventory == null)
			{
				return(new List<ItemDrop.ItemData>());
			}
			bool viking = (VikingCore.IsZombieViking(monster) || VikingCore.IsLivingViking(monster));
			return(inventory.GetAllItems().FindAll((ItemDrop.ItemData item) => item.IsWeapon() && FightsWith(item.m_shared.m_itemType, item.m_shared.m_tamedOnly, (item.m_shared.m_useDurability && item.m_durability <= 0f), (VikingItems.IsCarried(item) || VikingItems.IsProp(item) || VikingGear.IsHook(item)), viking)));
		}

		/// <summary>
		/// Checks whether a monster fights with a weapon it carries - never one that only hurts tamed creatures, like a
		/// butcher knife a zombie viking carries, and for a viking, never a torch, a broken weapon, or loot or a prop it
		/// only carries, the way it picks what to fight with (see VikingCore.CanUse), so a zombie viking carrying only a
		/// torch is weighed by its punch
		/// </summary>
		/// <param name="type">The weapon's type</param>
		/// <param name="tamedOnly">Whether it only hurts tamed creatures</param>
		/// <param name="broken">Whether it's worn out</param>
		/// <param name="carried">Whether it's loot or a prop rather than the monster's own</param>
		/// <param name="viking">Whether the monster is a viking</param>
		/// <returns>True when it fights with it</returns>
		internal static bool FightsWith(ItemDrop.ItemData.ItemType type, bool tamedOnly, bool broken, bool carried, bool viking)
		{
			if (tamedOnly)
			{
				return(false);
			}
			return(!viking || (type != ItemDrop.ItemData.ItemType.Torch && !broken && !carried));
		}

		/// <summary>
		/// Describes what a monster's hardest hit is weighed by (see Read), for the log - the weapon it carries that hits
		/// hardest, a zombie viking's fists when it carries none it fights with, or the weapons its prefab gives it
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The description, like "its carried Fang Spear" or "its fists"</returns>
		public static string HitSource(Character monster)
		{
			List<ItemDrop.ItemData> carried = Carried(monster);
			if (carried.Count > 0)
			{
				ItemDrop.ItemData hardest = null;
				float best = -1f;
				foreach (ItemDrop.ItemData weapon in carried)
				{
					List<Swing> swings = Swings(new List<ItemDrop.ItemData> { weapon }, monster);
					if (swings.Count > 0 && swings[0].Hit > best)
					{
						best = swings[0].Hit;
						hardest = weapon;
					}
				}
				if (hardest == null)
				{
					return("what it carries, with no attack");
				}
				string name = ((Localization.instance != null) ? Localization.instance.Localize(hardest.m_shared.m_name) : hardest.m_shared.m_name);
				return("its carried " + name);
			}
			if (VikingCore.IsZombieViking(monster))
			{
				return("its fists");
			}
			return("what its prefab gives it");
		}

		/// <summary>
		/// Lists the weapons a monster's prefab gives it when it spawns
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <returns>The weapons, none when it isn't a humanoid</returns>
		private static List<ItemDrop.ItemData> Given(Character monster)
		{
			List<ItemDrop.ItemData> weapons = new List<ItemDrop.ItemData>();
			Humanoid humanoid = monster as Humanoid;
			if (humanoid == null)
			{
				return(weapons);
			}
			List<GameObject> given = new List<GameObject>();
			if (humanoid.m_defaultItems != null)
			{
				given.AddRange(humanoid.m_defaultItems);
			}
			if (humanoid.m_randomWeapon != null)
			{
				given.AddRange(humanoid.m_randomWeapon);
			}
			foreach (GameObject prefab in given)
			{
				ItemDrop drop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				if (drop != null && drop.m_itemData.IsWeapon())
				{
					weapons.Add(drop.m_itemData);
				}
			}
			return(weapons);
		}
	}
}
