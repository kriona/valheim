using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out a quest's fight from the game - the creatures it kills (see Fought), with their health, resistances and
	/// attacks from their prefabs, and each viking's weapons, skills, armor, shield and health, and an Elsa's or a mage's
	/// spells - with QuestFight doing the sums
	/// </summary>
	/// <remarks>
	/// Both sides' hits go through the world's modifiers the way the game's do (see Character.RPC_Damage and
	/// ApplyDamage): the enemies' by the enemy damage rate, and the vikings' by the player damage rate, since the game
	/// scales every hit on a creature that isn't a player by it, and in a world past level 0 by the armor that gives
	/// enemies. Every enemy is taken to be one with no stars. An Elsa's spells hit as hard as her own biome's, as they
	/// do in the world (see IceSpells.DamageScale)
	/// </remarks>
	internal static class QuestFightGame
	{
		/// <summary>
		/// How many of a quest's enemies come at the vikings at once, for those where it's more than one - a crypt's or
		/// burial chamber's dead, greylings, lava blobs, the jotnar, eyeless ones, Mörkhalla's foes, writhans and the Elaking
		/// of the Deep North's ruins in twos, and a frost cave's beasts and cultists, a fuling village's, greydwarfs, at
		/// their nests too, seekers, an infested mine's too, a charred fortress's Charred and the Elaking in threes. Those
		/// that swarm come QuestFight.SwarmSize at a time whatever the quest (see Swarming)
		/// </summary>
		private static readonly Dictionary<QuestKind, int> Packs = new Dictionary<QuestKind, int>
		{
			{ QuestKind.RaidCrypts, 2 },
			{ QuestKind.RaidBurialChambers, 2 },
			{ QuestKind.HuntGhosts, 2 },
			{ QuestKind.HuntGoblins, 3 },
			{ QuestKind.RaidFrostCaves, 3 },
			{ QuestKind.HuntGreylings, 2 },
			{ QuestKind.HuntGreydwarfs, 3 },
			{ QuestKind.RaidGreydwarfNests, 3 },
			{ QuestKind.HuntSeekers, 3 },
			{ QuestKind.HuntLavaBlobs, 2 },
			{ QuestKind.HuntJotnar, 2 },
			{ QuestKind.HuntMoles, 2 },
			{ QuestKind.RaidInfestedMines, 3 },
			{ QuestKind.RaidCharredFortresses, 3 },
			{ QuestKind.RaidMorkhalla, 2 },
			{ QuestKind.HuntWrithans, 2 },
			{ QuestKind.HuntElaking, 3 },
			{ QuestKind.RaidDeepNorthRuins, 2 }
		};

		/// <summary>
		/// The weak creatures that come at the vikings in swarms, by prefab name - an infested mine's ticks and the broods
		/// that hatch from its eggs, and the ticks from a gjall's, each brought down with a hit or two (see
		/// QuestFight.SwarmSeconds)
		/// </summary>
		private static readonly HashSet<string> Swarming = new HashSet<string> { "Tick", "SeekerBrood" };

		/// <summary>
		/// Checks whether a creature is one of the weak ones that come in swarms
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Swarms(string prefab)
		{
			return(Swarming.Contains(prefab));
		}

		/// <summary>
		/// The creatures that fly out of a melee weapon's reach, by prefab name, which only a ranged attack hurts
		/// </summary>
		private static readonly HashSet<string> HighFliers = new HashSet<string> { "Gjall" };

		/// <summary>
		/// Checks whether a creature flies out of a melee weapon's reach
		/// </summary>
		/// <param name="prefab">The creature's prefab name</param>
		/// <returns>True when it does</returns>
		internal static bool FliesOutOfReach(string prefab)
		{
			return(HighFliers.Contains(prefab));
		}

		/// <summary>
		/// The monster a viking is most likely to run into in each biome, by prefab name in VikingGear's order, which
		/// stands in for a fight on a quest that kills nothing (see ToughnessOf)
		/// </summary>
		internal static readonly string[] Prowlers = { "Greyling", "Greydwarf", "Draugr", "Wolf", "Goblin", "Seeker", "Charred_Melee", "JotunWarrior" };

		/// <summary>
		/// What a creature's prefab gives it - its health, the least time between its attacks and its attacks (see
		/// Enemy), whether it flies out of a melee weapon's reach, its resistances, and each attack's damage and how much
		/// the attack multiplies it by
		/// </summary>
		private class Foe
		{
			public Enemy Enemy = new Enemy();
			public bool OutOfReach;
			public HitData.DamageModifiers Resistances;
			public List<HitData.DamageTypes> Damages = new List<HitData.DamageTypes>();
			public List<float> Multipliers = new List<float>();
		}

		/// <summary>
		/// The creatures read so far, by prefab name, since every one of a prefab is the same
		/// </summary>
		private static readonly Dictionary<string, Foe> known = new Dictionary<string, Foe>();

		/// <summary>
		/// Gets how many of a quest's enemies come at the vikings at once (see Packs)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <returns>How many</returns>
		public static int PackOf(QuestKind kind)
		{
			return(Packs.TryGetValue(kind, out int pack) ? pack : 1);
		}

		/// <summary>
		/// Works out a quest's fight for the vikings that go, each with the healing meads it would take along (see
		/// AddMeads)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <param name="members">The vikings</param>
		/// <param name="village">Their village, whose chests they take meads from, or null</param>
		/// <returns>How it goes, or null when the quest kills nothing or a creature's prefab can't be read</returns>
		public static FightResult Fight(QuestKind kind, int questBiome, List<Humanoid> members, Village village)
		{
			return(Fight(kind, questBiome, members, village, null));
		}

		/// <summary>
		/// Works out a quest's fight for the vikings that go as the other Fight does, with forsaken powers on them for
		/// shares of it (see AddPowers), and against creatures that poison, the poison resistance mead each would take
		/// along (see AddPoisonMeads)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <param name="members">The vikings</param>
		/// <param name="village">Their village, whose chests they take meads from, or null</param>
		/// <param name="powers">The share of the fight each power is on them, by index in VikingPowers.Names, or null
		/// for none</param>
		/// <returns>How it goes, or null when the quest kills nothing or a creature's prefab can't be read</returns>
		public static FightResult Fight(QuestKind kind, int questBiome, List<Humanoid> members, Village village, Dictionary<int, float> powers)
		{
			if (members.Count == 0 || !ReadFoes(Fought(kind, members.Count), out List<Foe> foes, out List<int> counts))
			{
				return(null);
			}
			List<ItemDrop.ItemData> spare = ChestItems(village, VikingMeads.IsMead);
			List<Fighter> fighters = new List<Fighter>();
			foreach (Humanoid humanoid in members)
			{
				Fighter fighter = FighterOf(humanoid, foes);
				AddPowers(fighter, humanoid, foes, powers);
				AddMeads(fighter, humanoid, spare);
				fighters.Add(fighter);
			}
			List<Enemy> kinds = foes.ConvertAll((Foe foe) => foe.Enemy);
			FightResult bare = QuestFight.Fight(kinds, QuestFight.Order(counts), PackOf(kind), fighters);
			bare.BareHarms = bare.Harms;
			if (!Poisons(kind, members.Count) || !AddPoisonMeads(fighters, members, foes, village, bare.Seconds, powers))
			{
				return(bare);
			}
			FightResult guarded = QuestFight.Fight(kinds, QuestFight.Order(counts), PackOf(kind), fighters);
			guarded.BareHarms = bare.Harms;
			return(guarded);
		}

		/// <summary>
		/// Checks whether any creature a quest fights has attacks that poison
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <returns>True when one has</returns>
		private static bool Poisons(QuestKind kind, int vikings)
		{
			return(Fought(kind, vikings).Exists((KeyValuePair<string, int> fought) => (VikingPowers.PrefabElements(fought.Key) & VikingPowers.Elements.Poison) != 0));
		}

		/// <summary>
		/// Checks whether a viking wants a poison resistance mead for a quest - one that fights something that poisons,
		/// when it doesn't resist poison already
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it does</returns>
		public static bool WantsPoisonMead(QuestKind kind, int vikings, Humanoid humanoid)
		{
			return(Poisons(kind, vikings) && !VikingMeads.ResistsPoison(humanoid));
		}

		/// <summary>
		/// Weakens the enemies' blows for each viking who doesn't resist poison by the poison resistance mead it would
		/// take along - one it has already, or else one from the village's chests, which they share, no more than half of
		/// each stack - for the share of the fight the mead guards it (see MeadRules.GuardedShare)
		/// </summary>
		/// <param name="fighters">The vikings' sides of the fight, changed here</param>
		/// <param name="members">The vikings, in the same order</param>
		/// <param name="foes">The kinds of enemy</param>
		/// <param name="village">Their village, or null</param>
		/// <param name="seconds">How long the fight takes, in seconds</param>
		/// <param name="powers">The share of the fight each power is on them, by index in VikingPowers.Names, or null</param>
		/// <returns>True when any of them has one</returns>
		private static bool AddPoisonMeads(List<Fighter> fighters, List<Humanoid> members, List<Foe> foes, Village village, float seconds, Dictionary<int, float> powers)
		{
			List<ItemDrop.ItemData> spare = new List<ItemDrop.ItemData>();
			foreach (ItemDrop.ItemData stack in ChestItems(village, VikingMeads.GuardsPoison))
			{
				for (int i = 0; i < Mathf.Max(1, stack.m_stack / 2); i++)
				{
					spare.Add(stack);
				}
			}
			float powered = 0f;
			if (powers != null)
			{
				powers.TryGetValue(VikingPowers.Queen, out powered);
			}
			bool any = false;
			for (int i = 0; i < members.Count; i++)
			{
				if (VikingMeads.ResistsPoison(members[i]))
				{
					continue;
				}
				ItemDrop.ItemData mead = VikingMeads.PoisonMeadOf(members[i]);
				if (mead == null && spare.Count > 0)
				{
					mead = spare[0];
					spare.RemoveAt(0);
				}
				if (mead == null)
				{
					continue;
				}
				any = true;
				HitData.DamageModifiers own = members[i].GetDamageModifiers();
				WeakenBlows(fighters[i], foes, own, mead.m_shared.m_consumeStatusEffect as SE_Stats, MeadRules.GuardedShare(seconds, VikingMeads.CooldownOf(mead), powered));
			}
			return(any);
		}

		/// <summary>
		/// Reads the creatures of a fight from their prefabs (see FoeOf)
		/// </summary>
		/// <param name="fought">Each creature's prefab name and how many</param>
		/// <param name="foes">Set to the creatures</param>
		/// <param name="counts">Set to how many there are of each, in the same order</param>
		/// <returns>False when there are none or a creature's prefab can't be read</returns>
		private static bool ReadFoes(List<KeyValuePair<string, int>> fought, out List<Foe> foes, out List<int> counts)
		{
			foes = new List<Foe>();
			counts = new List<int>();
			foreach (KeyValuePair<string, int> creature in fought)
			{
				Foe foe = FoeOf(creature.Key);
				if (foe == null)
				{
					return(false);
				}
				foes.Add(foe);
				counts.Add(creature.Value);
			}
			return(foes.Count > 0);
		}

		/// <summary>
		/// Weighs up how tough a viking is for a quest (see QuestToughness), with the health it has now - in the quest's
		/// own fight, or on a quest that kills nothing, against the usual monster of the quest's biome (see Prowlers)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="wanted">How many the quest takes</param>
		/// <returns>How tough it is, the same for every viking when a creature's prefab can't be read</returns>
		public static Toughness ToughnessOf(QuestKind kind, int questBiome, Humanoid humanoid, int wanted)
		{
			List<KeyValuePair<string, int>> fought = Fought(kind, Mathf.Max(1, wanted));
			if (fought.Count == 0)
			{
				fought.Add(new KeyValuePair<string, int>(Prowlers[Mathf.Clamp(questBiome, 0, Prowlers.Length - 1)], 1));
			}
			if (!ReadFoes(fought, out List<Foe> foes, out List<int> counts))
			{
				return(new Toughness());
			}
			Fighter fighter = FighterOf(humanoid, foes);
			fighter.Health -= Mathf.Max(0f, humanoid.GetMaxHealth() - humanoid.GetHealth());
			List<Enemy> kinds = foes.ConvertAll((Foe foe) => foe.Enemy);
			return(QuestToughness.Of(kinds, QuestFight.Order(counts), PackOf(kind), fighter, wanted));
		}

		/// <summary>
		/// Lists the creatures a quest fights and how many of each - those it kills (see QuestLoot.Sources)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <returns>Each creature's prefab name and how many, none for a quest that kills nothing</returns>
		internal static List<KeyValuePair<string, int>> Fought(QuestKind kind, int vikings)
		{
			List<KeyValuePair<string, int>> fought = new List<KeyValuePair<string, int>>();
			foreach (QuestLoot.LootSource source in QuestLoot.Sources(kind))
			{
				if (source.Kill)
				{
					fought.Add(new KeyValuePair<string, int>(source.Prefab, source.CountFor(vikings)));
				}
			}
			return(fought);
		}

		/// <summary>
		/// Checks whether a viking would be expected to lose all its health in a quest's fight, alongside as many as the
		/// quest takes as strong as it is, after the healing meads it would take along
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="questBiome">The quest's biome, by VikingGear's order</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="wanted">How many the quest takes</param>
		/// <param name="village">Its village, whose chests it takes meads from, or null</param>
		/// <returns>True when it would, or null when the quest kills nothing or a creature's prefab can't be read</returns>
		public static bool? ExpectedToDie(QuestKind kind, int questBiome, Humanoid humanoid, int wanted, Village village)
		{
			List<Humanoid> alike = new List<Humanoid>();
			for (int i = 0; i < Mathf.Max(1, wanted); i++)
			{
				alike.Add(humanoid);
			}
			FightResult fight = Fight(kind, questBiome, alike, village);
			return((fight != null) ? fight.HarmShares[0] >= 1f : (bool?)null);
		}

		/// <summary>
		/// Finds the items of a kind in a village's chests
		/// </summary>
		/// <param name="village">The village, or null</param>
		/// <param name="wanted">Whether an item is of the kind</param>
		/// <returns>The stacks, none without a village</returns>
		private static List<ItemDrop.ItemData> ChestItems(Village village, System.Predicate<ItemDrop.ItemData> wanted)
		{
			List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>();
			if (village == null)
			{
				return(items);
			}
			foreach (Container chest in VillageLife.VillageChests(village))
			{
				items.AddRange(chest.GetInventory().GetAllItems().FindAll(wanted));
			}
			return(items);
		}

		/// <summary>
		/// Gives a viking the healing meads it would take along on a quest - those it carries for one already, then the
		/// village's chests', up to QuestGame.PotionMax - as how many, how much the best of them heals and how long after
		/// drinking it the viking waits to drink another
		/// </summary>
		/// <param name="fighter">The viking's side of the fight, changed here</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="spare">The healing meads in its village's chests</param>
		private static void AddMeads(Fighter fighter, Humanoid humanoid, List<ItemDrop.ItemData> spare)
		{
			List<ItemDrop.ItemData> meads = humanoid.GetInventory().GetAllItems().FindAll((ItemDrop.ItemData item) => VillageLife.IsCarriedFor(item, VillageLife.CarryQuest) && VikingMeads.IsMead(item));
			meads.AddRange(spare);
			foreach (ItemDrop.ItemData mead in meads)
			{
				if (fighter.Meads >= QuestGame.PotionMax)
				{
					break;
				}
				fighter.Meads += Mathf.Min(mead.m_stack, QuestGame.PotionMax - fighter.Meads);
				float heal = VikingMeads.HealOf(mead);
				if (heal > fighter.MeadHeal)
				{
					fighter.MeadHeal = heal;
					fighter.MeadCooldown = VikingMeads.CooldownOf(mead);
				}
			}
		}

		/// <summary>
		/// Weighs a viking up against each kind of enemy - what a swing of its deals it, and for an Elsa a hit of each of
		/// her spells, through its resistances, the world's player damage rate and its world level's armor (see
		/// WorldScaled), and what each of its attacks deals the viking, through the viking's resistances and the world's
		/// enemy damage rate. Against a creature that flies out of reach, a swing is a shot or cast of its ranged weapon
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="foes">The kinds of enemy</param>
		/// <returns>The viking's side of the fight</returns>
		private static Fighter FighterOf(Humanoid humanoid, List<Foe> foes)
		{
			VikingCore core = humanoid.GetComponent<VikingCore>();
			Fighter fighter = new Fighter
			{
				Health = humanoid.GetMaxHealth(),
				Armor = humanoid.GetBodyArmor(),
				BlockPower = ((core != null) ? core.BlockPower() : 0f),
				BlockShare = ((core != null) ? QuestFight.BlockShare(core.BlockingLevel()) : 0f),
				DodgeShare = ((core != null && humanoid is LivingVikingBody body && body.Dodges()) ? DodgeRules.ClearShare(core.SkillLevel(Skills.SkillType.Dodge)) : 0f)
			};
			HitData.DamageModifiers resistances = humanoid.GetDamageModifiers();
			float spellScale = SpellScale(humanoid, core);
			foreach (Foe foe in foes)
			{
				float swing = ((core == null) ? 0f : (foe.OutOfReach ? core.ShotDamage(foe.Resistances) : core.SwingDamage(foe.Resistances)));
				fighter.Swings.Add(WorldScaled(swing));
				fighter.Bolts.Add(WorldScaled(SpellHit(IceSpells.Spell.Bolt, spellScale, foe.Resistances)));
				fighter.Novas.Add(WorldScaled(SpellHit(IceSpells.Spell.Nova, spellScale, foe.Resistances)));
				fighter.Blows.Add(BlowsOf(foe, resistances));
			}
			AddMageSpells(fighter, humanoid, core, foes);
			AddTrinket(fighter, humanoid, core, foes.Exists((Foe foe) => foe.OutOfReach));
			return(fighter);
		}

		/// <summary>
		/// Checks whether a viking has a ranged attack to hurt a creature out of a melee weapon's reach with - a bow or
		/// crossbow it has ammo for, a mage's staff, or for a PC Dvergr mage, a spell it throws (see ThrownSpells), which a
		/// support mage of the Mistlands has none of
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <returns>True when it has</returns>
		public static bool FightsFromAfar(Humanoid humanoid)
		{
			if (PCDvergrMage.Is(humanoid))
			{
				return(ThrownSpells(humanoid).Count > 0);
			}
			return(humanoid.TryGetComponent(out VikingCore core) && core.IsArcher());
		}

		/// <summary>
		/// Lists the spells a PC Dvergr mage throws at enemies (see PCDvergrMage.Spells and Throws)
		/// </summary>
		/// <param name="mage">The mage</param>
		/// <returns>The spells</returns>
		private static List<ItemDrop.ItemData> ThrownSpells(Humanoid mage)
		{
			ZDO zdo = mage.m_nview.GetZDO();
			List<ItemDrop.ItemData> spells = new List<ItemDrop.ItemData>();
			foreach (string name in PCDvergrMage.Spells(PCDvergrMage.Of(zdo), PCDvergr.PastMistlands(zdo)))
			{
				ItemDrop.ItemData spell = QuestGame.ItemData(name);
				if (spell != null && spell.m_shared.m_aiTargetType == ItemDrop.ItemData.AiTarget.Enemy && spell.m_shared.m_aiAttackInterval > 0f && Throws(spell))
				{
					spells.Add(spell);
				}
			}
			return(spells);
		}

		/// <summary>
		/// Adds what a mage's spells do in a quest's fight - for a viking, the blast of its staff's shot, cast every
		/// VikingCore.StaffInterval, and for a PC Dvergr, those of its own it throws at enemies, each as often as its
		/// interval lets it (see PCDvergrMage.Spells). A Dvergr mage has no weapon but its spells, so it throws the best of
		/// them in place of swinging
		/// </summary>
		/// <param name="fighter">The viking's side of the fight, changed here</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="core">Its core, or null</param>
		/// <param name="foes">The kinds of enemy</param>
		private static void AddMageSpells(Fighter fighter, Humanoid humanoid, VikingCore core, List<Foe> foes)
		{
			if (core == null)
			{
				return;
			}
			if (!PCDvergrMage.Is(humanoid))
			{
				fighter.BlastSeconds = VikingCore.StaffInterval;
				fighter.Blasts.AddRange(foes.ConvertAll((Foe foe) => WorldScaled(core.StaffBlast(foe.Resistances))));
				return;
			}
			float bestHit = 0f;
			float bestBlast = 0f;
			foreach (ItemDrop.ItemData spell in ThrownSpells(humanoid))
			{
				float interval = spell.m_shared.m_aiAttackInterval;
				List<float> hits = foes.ConvertAll((Foe foe) => WorldScaled(VikingSilver.Hurt(spell.GetDamage(), foe.Resistances)));
				float perSecond = spell.GetDamage().GetTotalDamage() / interval;
				if (perSecond > bestHit)
				{
					bestHit = perSecond;
					fighter.SwingSeconds = interval;
					fighter.Swings = new List<float>(hits);
				}
				if (VikingCore.BlastRadius(spell) >= VikingCore.SwarmBlast && perSecond > bestBlast)
				{
					bestBlast = perSecond;
					fighter.BlastSeconds = interval;
					fighter.Blasts = hits;
				}
			}
		}

		/// <summary>
		/// Checks whether a spell is one thrown at an enemy, like a fireball or an Icebolt, rather than let go around the
		/// mage or sent off as a creature
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <returns>True when it is</returns>
		private static bool Throws(ItemDrop.ItemData spell)
		{
			GameObject shot = spell.m_shared.m_attack?.m_attackProjectile;
			return(shot != null && shot.GetComponent<Projectile>() != null);
		}

		/// <summary>
		/// Works out what each of a creature's attacks deals a viking through its resistances and the world's enemy
		/// damage rate - at once, and over time for poison, fire and spirit
		/// </summary>
		/// <param name="foe">The creature</param>
		/// <param name="resistances">The viking's resistances</param>
		/// <returns>The blows, in the order of the creature's attacks</returns>
		private static List<Blow> BlowsOf(Foe foe, HitData.DamageModifiers resistances)
		{
			List<Blow> blows = new List<Blow>();
			for (int i = 0; i < foe.Damages.Count; i++)
			{
				HitData hit = new HitData();
				hit.m_damage = foe.Damages[i];
				hit.ApplyResistance(resistances, out HitData.DamageModifier _);
				float total = MonsterThreat.SwingHit(hit.m_damage, foe.Multipliers[i]) * Game.m_enemyDamageRate;
				float overTime = (hit.m_damage.m_poison + hit.m_damage.m_fire + hit.m_damage.m_spirit) * foe.Multipliers[i] * Game.m_enemyDamageRate;
				blows.Add(new Blow { Direct = total - overTime, OverTime = overTime });
			}
			return(blows);
		}

		/// <summary>
		/// Adds what forsaken powers do for a viking in a quest's fight, each for the share of the fight it's on them -
		/// the resistances it gives, through the game's own merging of them with the viking's (see
		/// SE_Stats.ModifyDamageMods), weakening the enemies' blows, and the more damage it deals (see
		/// SE_Stats.ModifyAttack), strengthening its swings and an Elsa's spells. The Elder's faster healing is the quest's
		/// health's (see QuestSim.Health)
		/// </summary>
		/// <param name="fighter">The viking's side of the fight, changed here</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="foes">The kinds of enemy</param>
		/// <param name="powers">The share of the fight each power is on them, by index in VikingPowers.Names, or null</param>
		private static void AddPowers(Fighter fighter, Humanoid humanoid, List<Foe> foes, Dictionary<int, float> powers)
		{
			if (powers == null)
			{
				return;
			}
			HitData.DamageModifiers own = humanoid.GetDamageModifiers();
			foreach (KeyValuePair<int, float> power in powers)
			{
				SE_Stats stats = VikingPowers.Stats(power.Key);
				float share = Mathf.Clamp01(power.Value);
				if (stats == null || share <= 0f)
				{
					continue;
				}
				WeakenBlows(fighter, foes, own, stats, share);
				HitData.DamageTypes more = stats.m_percentigeDamageModifiers;
				float swing = 1f + share * (more.m_blunt + more.m_slash + more.m_pierce) / 3f;
				float frost = 1f + share * more.m_frost;
				for (int k = 0; k < fighter.Swings.Count; k++)
				{
					fighter.Swings[k] *= swing;
					fighter.Bolts[k] *= frost;
					fighter.Novas[k] *= frost;
				}
			}
		}

		/// <summary>
		/// Weakens the enemies' blows at a viking by the resistances an effect gives it, for a share of the fight - a
		/// power's or a mead's, merged with the viking's own the way the game merges them (see SE_Stats.ModifyDamageMods)
		/// </summary>
		/// <param name="fighter">The viking's side of the fight, changed here</param>
		/// <param name="foes">The kinds of enemy</param>
		/// <param name="own">The viking's own resistances</param>
		/// <param name="effect">The effect</param>
		/// <param name="share">The share of the fight it's on the viking</param>
		private static void WeakenBlows(Fighter fighter, List<Foe> foes, HitData.DamageModifiers own, SE_Stats effect, float share)
		{
			HitData.DamageModifiers guarded = own;
			effect.ModifyDamageMods(ref guarded);
			for (int k = 0; k < foes.Count && k < fighter.Blows.Count; k++)
			{
				List<Blow> blows = BlowsOf(foes[k], own);
				List<Blow> under = BlowsOf(foes[k], guarded);
				for (int i = 0; i < fighter.Blows[k].Count && i < blows.Count; i++)
				{
					fighter.Blows[k][i].Direct *= Mathf.Lerp(1f, Ratio(under[i].Direct, blows[i].Direct), share);
					fighter.Blows[k][i].OverTime *= Mathf.Lerp(1f, Ratio(under[i].OverTime, blows[i].OverTime), share);
				}
			}
		}

		/// <summary>
		/// Works out how much an effect changes a blow
		/// </summary>
		/// <param name="under">The blow under the effect</param>
		/// <param name="without">The blow without it</param>
		/// <returns>The one over the other, or 1 when the blow deals nothing</returns>
		private static float Ratio(float under, float without)
		{
			return((without > 0f) ? under / without : 1f);
		}

		/// <summary>
		/// Picks the forsaken powers a quest's fight calls for, the way a viking in the world picks them for the enemies
		/// near it (see VikingPowers.FightPowers) - by how many come at once (see QuestPowers.FightEnemies), whether
		/// they're all the Meadows' creatures, the kinds of damage they deal, and whether the fight without powers hurts
		/// the vikings (see QuestPowers.Hurts)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="vikings">How many go</param>
		/// <param name="plain">How the fight goes without powers</param>
		/// <returns>The powers, by index in VikingPowers.Names, most wanted first</returns>
		public static List<int> PowersFor(QuestKind kind, int vikings, FightResult plain)
		{
			int total = 0;
			bool meadowsOnly = true;
			VikingPowers.Elements elements = VikingPowers.Elements.None;
			foreach (KeyValuePair<string, int> fought in Fought(kind, vikings))
			{
				total += fought.Value;
				meadowsOnly = meadowsOnly && VikingPowers.MeadowsCreature(fought.Key);
				elements |= VikingPowers.PrefabElements(fought.Key);
			}
			bool hurt = (plain != null && QuestPowers.Hurts(plain.HarmShares));
			return(VikingPowers.FightPowers(QuestPowers.FightEnemies(PackOf(kind), total), meadowsOnly, elements, hurt));
		}

		/// <summary>
		/// Scales a viking's hit on a creature by the world's modifiers - its world level's armor, past level 0, and the
		/// world's player damage rate
		/// </summary>
		/// <param name="damage">The hit, through the creature's resistances</param>
		/// <returns>The damage it deals</returns>
		private static float WorldScaled(float damage)
		{
			if (Game.m_worldLevel > 0 && Game.instance != null)
			{
				damage = HitData.DamageTypes.ApplyArmor(damage, Game.m_worldLevel * Game.instance.m_worldLevelEnemyBaseAC);
			}
			return(damage * Game.m_playerDamageRate);
		}

		/// <summary>
		/// Works out how much of the ice mage's full damage a viking's spells do on a quest - for an Elsa, scaled to her
		/// own biome (see IceSpells.DamageScale) and by her Elemental Magic, the middle of the range a hit of hers is
		/// rolled in (see VikingSkillFactors.DamageRange)
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="core">Its core, or null</param>
		/// <returns>The share, or 0 for a viking who doesn't cast</returns>
		private static float SpellScale(Humanoid humanoid, VikingCore core)
		{
			LivingVikingBody body = humanoid as LivingVikingBody;
			if (body == null || core == null || !body.CastsIce())
			{
				return(0f);
			}
			VikingSkillFactors.DamageRange(Skills.SkillType.ElementalMagic, Mathf.Max(0f, core.SkillLevel(Skills.SkillType.ElementalMagic)), out float min, out float max);
			return(IceSpells.BiomeScale(core.BiomeIndex()) * (min + max) / 2f);
		}

		/// <summary>
		/// Works out what a hit of one of an Elsa's spells deals a creature through its resistances - nothing for one
		/// frost doesn't hurt enough for her to cast at (see IceSpellRules.Hurts)
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <param name="scale">How much of the ice mage's full damage it does (see SpellScale)</param>
		/// <param name="resistances">The creature's resistances</param>
		/// <returns>The damage</returns>
		private static float SpellHit(IceSpells.Spell spell, float scale, HitData.DamageModifiers resistances)
		{
			if (scale <= 0f || !IceSpellRules.Hurts(resistances.GetModifier(HitData.DamageType.Frost)) || !IceSpells.FullDamage(spell, out HitData.DamageTypes damage))
			{
				return(0f);
			}
			damage.Modify(scale);
			return(VikingSilver.Hurt(damage, resistances));
		}

		/// <summary>
		/// Works out what an Elsa's spells hit for on a quest, before any creature's resistances, for the log
		/// </summary>
		/// <param name="humanoid">The viking</param>
		/// <param name="bolt">Set to what her Icebolt hits for</param>
		/// <param name="nova">Set to what her Nova hits for</param>
		/// <returns>True when she casts</returns>
		public static bool SpellHits(Humanoid humanoid, out float bolt, out float nova)
		{
			float scale = SpellScale(humanoid, humanoid.GetComponent<VikingCore>());
			bolt = (IceSpells.FullDamage(IceSpells.Spell.Bolt, out HitData.DamageTypes boltDamage) ? boltDamage.GetTotalDamage() * scale : 0f);
			nova = (IceSpells.FullDamage(IceSpells.Spell.Nova, out HitData.DamageTypes novaDamage) ? novaDamage.GetTotalDamage() * scale : 0f);
			return(scale > 0f);
		}

		/// <summary>
		/// Adds what the trinket a viking wears does for it in the fight, for the share of it the trinket's effect runs
		/// (see AdrenalineTrinkets.FightBonus) - harder swings, more armor, less damage taken and a heal
		/// </summary>
		/// <param name="fighter">The viking's side of the fight, changed here</param>
		/// <param name="humanoid">The viking</param>
		/// <param name="core">Its core, or null</param>
		/// <param name="afar">Whether it fights mostly with its ranged weapon, against a creature that flies out of reach</param>
		private static void AddTrinket(Fighter fighter, Humanoid humanoid, VikingCore core, bool afar)
		{
			ItemDrop.ItemData worn = humanoid.m_trinketItem;
			if (core == null || worn == null || worn.m_dropPrefab == null || !AdrenalineTrinkets.EffectOf(worn.m_dropPrefab.name, out TrinketEffect effect))
			{
				return;
			}
			ItemDrop.ItemData main = (afar ? core.Bow() : core.MainWeaponItem());
			TrinketWeapon weapon = ((main != null) ? AdrenalineTrinkets.WeaponOf(main, core.SkillLevel, 1f) : new TrinketWeapon());
			AdrenalineTrinkets.FightBonus(effect, weapon, out float swing, out float armor, out float harm, out float health);
			fighter.Health += health;
			fighter.Armor += armor;
			for (int i = 0; i < fighter.Swings.Count; i++)
			{
				fighter.Swings[i] *= swing;
			}
			foreach (List<Blow> blows in fighter.Blows)
			{
				foreach (Blow blow in blows)
				{
					blow.Direct *= harm;
				}
			}
		}

		/// <summary>
		/// Works out how many attacks a second a quest's fight has a creature make while it's up (see QuestFight.Uses),
		/// before the share of them that lands
		/// </summary>
		/// <param name="name">The creature's prefab name</param>
		/// <returns>The attacks a second, 0 when its prefab can't be read</returns>
		public static float AttackRate(string name)
		{
			Foe foe = FoeOf(name);
			float rate = 0f;
			if (foe != null)
			{
				foreach (float uses in QuestFight.Uses(foe.Enemy.Attacks, foe.Enemy.MinInterval, 1f))
				{
					rate += uses;
				}
			}
			return(rate);
		}

		/// <summary>
		/// Gets a creature, read from its prefab the first time - its health, resistances and the attacks of the
		/// weapons it spawns with: those it always has, and those it may have, each by the chance it does - one of its
		/// random weapons, and the weapons of one of its random sets
		/// </summary>
		/// <param name="name">The creature's prefab name</param>
		/// <returns>The creature, or null when its prefab can't be read</returns>
		private static Foe FoeOf(string name)
		{
			if (known.TryGetValue(name, out Foe found))
			{
				return(found);
			}
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(name) : null);
			Humanoid humanoid = ((prefab != null) ? prefab.GetComponent<Humanoid>() : null);
			if (humanoid == null)
			{
				return(null);
			}
			MonsterAI ai = prefab.GetComponent<MonsterAI>();
			Foe foe = new Foe { Resistances = humanoid.m_damageModifiers };
			foe.Enemy.Health = humanoid.GetMaxHealthBase();
			foe.Enemy.MinInterval = ((ai != null) ? ai.m_minAttackInterval : 0f);
			foe.Enemy.Swarms = Swarms(name);
			foe.OutOfReach = FliesOutOfReach(name);
			AddAttacks(foe, humanoid.m_defaultItems, 1f);
			GameObject[] randomWeapons = (humanoid.m_randomWeapon ?? new GameObject[0]);
			foreach (GameObject weapon in randomWeapons)
			{
				AddAttacks(foe, new GameObject[] { weapon }, 1f / randomWeapons.Length);
			}
			Humanoid.ItemSet[] sets = (humanoid.m_randomSets ?? new Humanoid.ItemSet[0]);
			foreach (Humanoid.ItemSet set in sets)
			{
				AddAttacks(foe, set.m_items, 1f / sets.Length);
			}
			known[name] = foe;
			return(foe);
		}

		/// <summary>
		/// Adds the attacks of the weapons a creature may spawn with that harm its enemies - leaving out armor, attacks
		/// it aims at its friends, like a heal, and those that deal nothing, like a taunt
		/// </summary>
		/// <param name="foe">The creature</param>
		/// <param name="items">The items, or null</param>
		/// <param name="share">The chance it has them</param>
		private static void AddAttacks(Foe foe, GameObject[] items, float share)
		{
			foreach (GameObject given in (items ?? new GameObject[0]))
			{
				ItemDrop drop = ((given != null) ? given.GetComponent<ItemDrop>() : null);
				ItemDrop.ItemData weapon = ((drop != null) ? drop.m_itemData : null);
				Attack attack = ((weapon != null && weapon.IsWeapon()) ? weapon.m_shared.m_attack : null);
				if (attack == null || attack.m_attackType == Attack.AttackType.None || weapon.m_shared.m_aiTargetType != ItemDrop.ItemData.AiTarget.Enemy)
				{
					continue;
				}
				HitData.DamageTypes damage = weapon.GetDamage();
				if (MonsterThreat.SwingHit(damage, attack.m_damageMultiplier) <= 0f)
				{
					continue;
				}
				foe.Enemy.Attacks.Add(new EnemyAttack { Interval = weapon.m_shared.m_aiAttackInterval, Area = (attack.m_attackType == Attack.AttackType.Area), Dodgeable = weapon.m_shared.m_dodgeable, Share = share });
				foe.Damages.Add(damage);
				foe.Multipliers.Add(attack.m_damageMultiplier);
			}
		}
	}
}
