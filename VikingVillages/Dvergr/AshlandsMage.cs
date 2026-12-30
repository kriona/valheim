using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace VikingVillages
{
	/// <summary>
	/// The Ashlands' Dvergr mage, which the game doesn't have - a Dvergr mage with the red hair and the health of the
	/// Ashlands' rogue, who casts every kind of magic where a Mistlands mage keeps to fire, ice or support. It has the
	/// Mistlands mages' fireball, icebolt, nova, Mistile, heal, war blessing and clusterbomb, and the lightning and roots
	/// of the player's Dundr and Staff of the Wild (see AshlandsMageRules)
	/// </summary>
	/// <remarks>
	/// Its prefab's name starts as the game's Dvergr mages' do, which is how the mod knows a mage. The game's own AI picks
	/// among the spells that are ready and in range. A Dvergr has no animations for lightning and roots, so they're copied
	/// from the fireball and the Mistile, with their casts, and let go what the staffs do. The roots of the player's staff
	/// are on the players' side, so the mage raises copies on the Dvergr's side, which turn on a player when it has
	/// </remarks>
	internal static class AshlandsMage
	{
		/// <summary>
		/// The mage's prefab
		/// </summary>
		internal const string PrefabName = "DvergerMageAshlands";

		/// <summary>
		/// The game's mage it's copied from, whose sets hold every Mistlands mage's spells and suit
		/// </summary>
		private const string SourceMage = "DvergerMage";

		/// <summary>
		/// The Ashlands' Dvergr rogue's prefab
		/// </summary>
		internal const string RoguePrefab = "DvergerAshlands";

		/// <summary>
		/// The Mistlands mages' spells it casts
		/// </summary>
		internal const string FireballSpell = "DvergerStaffFire_fireball";
		internal const string IceboltSpell = "DvergerStaffIce_icebolt";
		internal const string NovaSpell = "DvergerStaffNova";
		internal const string HealSpell = "DvergerStaffHeal_heal";
		internal const string BlessingSpell = "DvergerStaffSupport_buff";

		/// <summary>
		/// The player's staffs it casts the spells of, the Dundr and the Staff of the Wild
		/// </summary>
		private const string LightningStaff = "StaffLightning";
		private const string RootsStaff = "StaffGreenRoots";

		/// <summary>
		/// The start of the names of the suits, spells, bursts and roots made for it
		/// </summary>
		private const string OwnPrefix = "vv_ashlandsmage_";

		/// <summary>
		/// The mage's clusterbomb (see AshlandsMageBombs)
		/// </summary>
		internal const string ClusterbombSpell = OwnPrefix + "clusterbomb";

		/// <summary>
		/// Every spell the mage casts, by its item's prefab name. The game casts the war blessing and the clusterbomb ahead
		/// of the rest, the first of them that's ready
		/// </summary>
		internal static readonly string[] SpellNames =
		{
			OwnPrefix + "fireball", OwnPrefix + "icebolt", OwnPrefix + "nova", OwnPrefix + "lightning", OwnPrefix + "roots",
			CityDvergr.MistileItem, HealSpell, BlessingSpell, ClusterbombSpell
		};

		/// <summary>
		/// The suits made for the Ashlands' mages from the Mistlands' ice and support mages' (see DvergrSuits), which its
		/// PC Dvergr mages wear too
		/// </summary>
		internal const string YellowSuit = OwnPrefix + "suit_yellow";
		internal const string OrangeSuit = OwnPrefix + "suit_orange";

		/// <summary>
		/// The mage, the suits and spells made for it, and what the spells let go, once they're built, kept across worlds
		/// under an inactive object so none of them ever wakes
		/// </summary>
		private static GameObject prefab;
		private static readonly List<GameObject> suits = new List<GameObject>();
		private static readonly List<GameObject> spells = new List<GameObject>();
		private static readonly List<GameObject> released = new List<GameObject>();
		private static GameObject prefabHolder;

		/// <summary>
		/// Adds the mage and what its spells let go to a world's prefabs, building them the first time, kept out of the
		/// world while the mod is turned off (see HiddenPrefabs), and its suits and spells to ObjectDB
		/// </summary>
		/// <param name="scene">The world's ZNetScene, as it wakes</param>
		public static void Register(ZNetScene scene)
		{
			if (prefab == null)
			{
				suits.Clear();
				spells.Clear();
				released.Clear();
				prefab = Build(scene, out string missing);
				if (prefab == null)
				{
					suits.Clear();
					spells.Clear();
					released.Clear();
					Plugin.Log.LogWarning("The Ashlands have no Dvergr mages - " + missing + " is missing");
					return;
				}
			}
			AddToScene(scene, prefab);
			foreach (GameObject one in released)
			{
				AddToScene(scene, one);
			}
			RegisterItems(ObjectDB.instance);
		}

		/// <summary>
		/// Adds the suits and spells to an ObjectDB's items, once they're built
		/// </summary>
		/// <param name="db">The ObjectDB, or null</param>
		public static void RegisterItems(ObjectDB db)
		{
			if (db == null)
			{
				return;
			}
			foreach (List<GameObject> items in new[] { suits, spells })
			{
				foreach (GameObject item in items)
				{
					int hash = item.name.GetStableHashCode();
					if (!db.m_itemByHash.ContainsKey(hash))
					{
						db.m_items.Add(item);
						db.m_itemByHash[hash] = item;
					}
				}
			}
		}

		/// <summary>
		/// Lists the names of the mage, its suits, its spells and what they let go, once they're built
		/// </summary>
		/// <returns>The names</returns>
		public static List<string> Names()
		{
			List<string> names = new List<string> { PrefabName };
			foreach (GameObject suit in suits)
			{
				names.Add(suit.name);
			}
			foreach (GameObject spell in spells)
			{
				names.Add(spell.name);
			}
			foreach (GameObject one in released)
			{
				names.Add(one.name);
			}
			return(names);
		}

		/// <summary>
		/// Checks whether an attack is one of the spells made for the mage and wasted on an enemy (see
		/// AshlandsMageRules.Wasted)
		/// </summary>
		/// <param name="item">The attack</param>
		/// <param name="enemy">The enemy, or null</param>
		/// <returns>True when it is</returns>
		public static bool Wasted(ItemDrop.ItemData item, Character enemy)
		{
			return(enemy != null && item != null && item.m_dropPrefab != null && spells.Contains(item.m_dropPrefab) && AshlandsMageRules.Wasted(item.m_shared.m_damages, enemy.GetDamageModifiers()));
		}

		/// <summary>
		/// Adds a prefab to a world's prefabs, with its objects kept out of the world while the mod is turned off
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="added">The prefab</param>
		private static void AddToScene(ZNetScene scene, GameObject added)
		{
			int hash = added.name.GetStableHashCode();
			if (!scene.m_namedPrefabs.ContainsKey(hash))
			{
				scene.m_prefabs.Add(added);
				scene.m_namedPrefabs.Add(hash, added);
			}
			HiddenPrefabs.Hide(Plugin.PluginGuid, added.name);
		}

		/// <summary>
		/// Builds the mage from the game's - the Ashlands' rogue's hair, health and talk, every spell, and a red, yellow or
		/// orange suit with the staff worn with it, picked as the game picks a mage's kind
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="missing">Set to the name of the first prefab that's missing, or ""</param>
		/// <returns>The mage, or null when a prefab it's made from is missing</returns>
		private static GameObject Build(ZNetScene scene, out string missing)
		{
			GameObject source = scene.GetPrefab(SourceMage);
			GameObject rogue = scene.GetPrefab(RoguePrefab);
			Humanoid sourceBody = ((source != null) ? source.GetComponent<Humanoid>() : null);
			Humanoid rogueBody = ((rogue != null) ? rogue.GetComponent<Humanoid>() : null);
			if (sourceBody == null || rogueBody == null)
			{
				missing = ((sourceBody == null) ? SourceMage : RoguePrefab);
				return(null);
			}
			if (prefabHolder == null)
			{
				prefabHolder = new GameObject("VikingVillages Ashlands mage");
				prefabHolder.SetActive(false);
				Object.DontDestroyOnLoad(prefabHolder);
			}
			GameObject[] cast = Spells(scene, sourceBody, out missing);
			if (cast == null)
			{
				return(null);
			}
			GameObject built = Copy(source, PrefabName);
			Humanoid body = built.GetComponent<Humanoid>();
			body.m_health = rogueBody.m_health;
			body.m_randomShield = (GameObject[])rogueBody.m_randomShield.Clone();
			body.m_defaultItems = cast;
			MakeSuits(sourceBody);
			foreach (Humanoid.ItemSet set in body.m_randomSets)
			{
				GameObject[] worn = System.Array.FindAll(set.m_items, (GameObject item) => item != null && !item.GetComponent<ItemDrop>().m_itemData.IsWeapon());
				set.m_items = System.Array.ConvertAll(worn, OwnSuit);
			}
			built.GetComponent<MonsterAI>().m_minAttackInterval = AshlandsMageRules.CastInterval;
			TakeTalk(built.GetComponent<NpcTalk>(), rogue.GetComponent<NpcTalk>());
			return(built);
		}

		/// <summary>
		/// Makes the yellow and orange suits, colored only where there's a screen to draw on
		/// </summary>
		/// <param name="mage">The game's mage, whose sets hold the Mistlands mages' suits</param>
		private static void MakeSuits(Humanoid mage)
		{
			GameObject ice = FindCarried(mage, PCDvergrMage.MistlandsSuit(PCDvergrMage.Ice));
			GameObject support = FindCarried(mage, PCDvergrMage.MistlandsSuit(PCDvergrMage.Support));
			if (ice == null || support == null)
			{
				Plugin.Log.LogWarning("The Ashlands' Dvergr mages have no yellow or orange suits - a Mistlands mage's suit is missing");
				return;
			}
			GameObject yellow = Copy(ice, YellowSuit);
			GameObject orange = Copy(support, OrangeSuit);
			if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
			{
				DvergrSuits.Yellow(yellow, support);
				DvergrSuits.Orange(orange, ice);
			}
			suits.Add(yellow);
			suits.Add(orange);
		}

		/// <summary>
		/// Gets the Ashlands' suit made from one of the Mistlands mages'
		/// </summary>
		/// <param name="item">The Mistlands mage's suit, or anything else it wears</param>
		/// <returns>The Ashlands' suit, or the item when none is made from it</returns>
		private static GameObject OwnSuit(GameObject item)
		{
			string name = null;
			if (item.name == PCDvergrMage.MistlandsSuit(PCDvergrMage.Ice))
			{
				name = YellowSuit;
			}
			else if (item.name == PCDvergrMage.MistlandsSuit(PCDvergrMage.Support))
			{
				name = OrangeSuit;
			}
			GameObject own = ((name != null) ? suits.Find((GameObject suit) => suit.name == name) : null);
			return((own != null) ? own : item);
		}

		/// <summary>
		/// Gives the mage what the Ashlands' rogue says, in place of the Mistlands mage's lines about its mines
		/// </summary>
		/// <param name="talk">The mage's talk, or null</param>
		/// <param name="rogue">The rogue's, or null</param>
		private static void TakeTalk(NpcTalk talk, NpcTalk rogue)
		{
			if (talk == null || rogue == null)
			{
				return;
			}
			talk.m_randomTalk = new List<string>(rogue.m_randomTalk);
			talk.m_randomTalkInFactionBase = new List<string>(rogue.m_randomTalkInFactionBase);
			talk.m_randomGreets = new List<string>(rogue.m_randomGreets);
			talk.m_randomGoodbye = new List<string>(rogue.m_randomGoodbye);
			talk.m_privateAreaAlarm = new List<string>(rogue.m_privateAreaAlarm);
			talk.m_aggravated = new List<string>(rogue.m_aggravated);
		}

		/// <summary>
		/// Makes the mage's spells
		/// </summary>
		/// <param name="scene">The world's ZNetScene</param>
		/// <param name="mage">The game's mage, whose sets hold the Mistlands mages' spells</param>
		/// <param name="missing">Set to the name of the first prefab that's missing, or ""</param>
		/// <returns>The spells, or null when one it's made from is missing</returns>
		private static GameObject[] Spells(ZNetScene scene, Humanoid mage, out string missing)
		{
			missing = "";
			Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
			foreach (string name in new[] { FireballSpell, IceboltSpell, NovaSpell, HealSpell, BlessingSpell, CityDvergr.MistileItem, CityDvergr.ClusterbombItem })
			{
				found[name] = FindCarried(mage, name);
			}
			foreach (string name in new[] { LightningStaff, RootsStaff })
			{
				found[name] = scene.GetPrefab(name);
			}
			foreach (KeyValuePair<string, GameObject> pair in found)
			{
				if (pair.Value == null || pair.Value.GetComponent<ItemDrop>() == null)
				{
					missing = pair.Key;
					return(null);
				}
			}
			GameObject nova = Nova(found[NovaSpell]);
			GameObject roots = Roots(found[CityDvergr.MistileItem], found[FireballSpell], found[RootsStaff]);
			if (nova == null || roots == null)
			{
				missing = "what " + ((nova == null) ? NovaSpell : RootsStaff) + " lets go";
				return(null);
			}
			return(new[]
			{
				Stronger(found[FireballSpell], "fireball"),
				Stronger(found[IceboltSpell], "icebolt"),
				nova,
				Lightning(found[FireballSpell], found[LightningStaff]),
				roots,
				found[CityDvergr.MistileItem],
				found[HealSpell],
				found[BlessingSpell],
				Stronger(found[CityDvergr.ClusterbombItem], "clusterbomb")
			});
		}

		/// <summary>
		/// Finds one of the spells or suits among a mage's sets
		/// </summary>
		/// <param name="mage">The mage</param>
		/// <param name="name">The item's prefab name</param>
		/// <returns>The item, or null</returns>
		private static GameObject FindCarried(Humanoid mage, string name)
		{
			foreach (Humanoid.ItemSet set in mage.m_randomSets)
			{
				foreach (GameObject item in set.m_items)
				{
					if (item != null && item.name == name)
					{
						return(item);
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Makes one of the Mistlands mages' spells stronger, by AshlandsMageRules.DamageScale
		/// </summary>
		/// <param name="source">The spell</param>
		/// <param name="name">The new spell's name, after OwnPrefix</param>
		/// <returns>The new spell</returns>
		private static GameObject Stronger(GameObject source, string name)
		{
			GameObject spell = CopySpell(source, name);
			Shared(spell).m_damages.Modify(AshlandsMageRules.DamageScale);
			return(spell);
		}

		/// <summary>
		/// Makes the stronger nova, whose burst does its own damage rather than the spell's
		/// </summary>
		/// <param name="source">The Mistlands mage's nova</param>
		/// <returns>The nova, or null when it has no burst</returns>
		private static GameObject Nova(GameObject source)
		{
			GameObject sourceBurst = Shared(source).m_attack.m_attackProjectile;
			if (sourceBurst == null || sourceBurst.GetComponent<Aoe>() == null)
			{
				return(null);
			}
			GameObject burst = Copy(sourceBurst, OwnPrefix + "nova_burst");
			burst.GetComponent<Aoe>().m_damage.Modify(AshlandsMageRules.DamageScale);
			released.Add(burst);
			GameObject spell = Stronger(source, "nova");
			Shared(spell).m_attack.m_attackProjectile = burst;
			return(spell);
		}

		/// <summary>
		/// Makes the lightning - the fireball's cast, letting go the Dundr's bolts with the Dundr's flash and sound
		/// </summary>
		/// <param name="cast">The fireball</param>
		/// <param name="staff">The Dundr</param>
		/// <returns>The lightning</returns>
		private static GameObject Lightning(GameObject cast, GameObject staff)
		{
			GameObject spell = CopySpell(cast, "lightning");
			TakeShot(Shared(spell), Shared(staff));
			Shared(spell).m_triggerEffect = Shared(staff).m_triggerEffect;
			Shared(spell).m_aiAttackRange = AshlandsMageRules.LightningRange;
			Shared(spell).m_aiAttackInterval = AshlandsMageRules.LightningInterval;
			return(spell);
		}

		/// <summary>
		/// Makes the roots - the Mistile's cast, throwing from where the fireball does what the Staff of the Wild throws,
		/// which raises AshlandsMageRules.RootsCount roots on the Dvergr's side
		/// </summary>
		/// <param name="cast">The Mistile</param>
		/// <param name="thrown">The fireball</param>
		/// <param name="staff">The Staff of the Wild</param>
		/// <returns>The roots, or null when the staff doesn't raise any</returns>
		private static GameObject Roots(GameObject cast, GameObject thrown, GameObject staff)
		{
			GameObject sourceShot = Shared(staff).m_attack.m_attackProjectile;
			Projectile sourceProjectile = ((sourceShot != null) ? sourceShot.GetComponent<Projectile>() : null);
			GameObject sourceRaise = ((sourceProjectile != null) ? sourceProjectile.m_spawnOnHit : null);
			SpawnAbility sourceAbility = ((sourceRaise != null) ? sourceRaise.GetComponent<SpawnAbility>() : null);
			GameObject sourceRoot = ((sourceAbility != null && sourceAbility.m_spawnPrefab.Length > 0) ? sourceAbility.m_spawnPrefab[0] : null);
			if (sourceRoot == null || sourceRoot.GetComponent<Character>() == null || sourceRoot.GetComponent<BaseAI>() == null)
			{
				return(null);
			}
			GameObject root = Copy(sourceRoot, OwnPrefix + "root");
			root.GetComponent<Character>().m_faction = Character.Faction.Dverger;
			// The game passes the mage's anger at a player on to what it raises only when both can be angered
			root.GetComponent<BaseAI>().m_aggravatable = true;
			released.Add(root);
			GameObject raise = Copy(sourceRaise, OwnPrefix + "roots_raise");
			SpawnAbility ability = raise.GetComponent<SpawnAbility>();
			ability.m_spawnPrefab = new[] { root };
			ability.m_minToSpawn = AshlandsMageRules.RootsCount;
			ability.m_maxToSpawn = AshlandsMageRules.RootsCount;
			ability.m_circleSpawn = true;
			ability.m_spawnRadius = AshlandsMageRules.RootsSpread;
			if (raise.GetComponent<ZNetView>() != null)
			{
				released.Add(raise);
			}
			GameObject shot = Copy(sourceShot, OwnPrefix + "roots_shot");
			shot.GetComponent<Projectile>().m_spawnOnHit = raise;
			released.Add(shot);
			GameObject spell = CopySpell(cast, "roots");
			ItemDrop.ItemData.SharedData shared = Shared(spell);
			TakeShot(shared, Shared(staff));
			shared.m_attack.m_attackProjectile = shot;
			shared.m_attack.m_attackRange = Shared(thrown).m_attack.m_attackRange;
			shared.m_attack.m_attackHeight = Shared(thrown).m_attack.m_attackHeight;
			shared.m_attack.m_attackOffset = Shared(thrown).m_attack.m_attackOffset;
			shared.m_startEffect = Shared(staff).m_startEffect;
			shared.m_aiAttackRange = AshlandsMageRules.RootsRange;
			shared.m_aiAttackInterval = AshlandsMageRules.RootsInterval;
			return(spell);
		}

		/// <summary>
		/// Has a spell let go what a staff does, with its damage, speed and spread
		/// </summary>
		/// <param name="spell">The spell, changed in place</param>
		/// <param name="staff">The staff</param>
		private static void TakeShot(ItemDrop.ItemData.SharedData spell, ItemDrop.ItemData.SharedData staff)
		{
			spell.m_damages = staff.m_damages;
			spell.m_attackForce = staff.m_attackForce;
			spell.m_attack.m_attackProjectile = staff.m_attack.m_attackProjectile;
			spell.m_attack.m_projectiles = staff.m_attack.m_projectiles;
			spell.m_attack.m_projectileVel = staff.m_attack.m_projectileVel;
			spell.m_attack.m_projectileVelMin = staff.m_attack.m_projectileVelMin;
			spell.m_attack.m_projectileAccuracy = staff.m_attack.m_projectileAccuracy;
			spell.m_attack.m_projectileAccuracyMin = staff.m_attack.m_projectileAccuracyMin;
			spell.m_attack.m_launchAngle = staff.m_attack.m_launchAngle;
			spell.m_attack.m_attackHitNoise = staff.m_attack.m_attackHitNoise;
		}

		/// <summary>
		/// Copies a spell and adds it to those made for the mage
		/// </summary>
		/// <param name="source">The spell</param>
		/// <param name="name">The copy's name, after OwnPrefix</param>
		/// <returns>The copy</returns>
		private static GameObject CopySpell(GameObject source, string name)
		{
			GameObject spell = Copy(source, OwnPrefix + name);
			spells.Add(spell);
			return(spell);
		}

		/// <summary>
		/// Gets an item's shared data
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <returns>The shared data</returns>
		private static ItemDrop.ItemData.SharedData Shared(GameObject item)
		{
			return(item.GetComponent<ItemDrop>().m_itemData.m_shared);
		}

		/// <summary>
		/// Copies a prefab under the inactive holder with a new name
		/// </summary>
		/// <param name="source">The prefab</param>
		/// <param name="name">The copy's name</param>
		/// <returns>The copy</returns>
		private static GameObject Copy(GameObject source, string name)
		{
			GameObject copy = Object.Instantiate(source, prefabHolder.transform, false);
			copy.name = name;
			return(copy);
		}
	}
}
