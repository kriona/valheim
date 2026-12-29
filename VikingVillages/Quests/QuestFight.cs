using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// One of an enemy's attacks in a quest's fight - how long the enemy waits before using it again, in seconds,
	/// whether it strikes all around, hitting every viking at once, whether a roll can dodge it, and the chance the enemy
	/// has it at all, for one of the weapons an enemy of its kind may spawn with
	/// </summary>
	internal class EnemyAttack
	{
		public float Interval;
		public bool Area;
		public bool Dodgeable = true;
		public float Share = 1f;
	}

	/// <summary>
	/// A kind of enemy in a quest's fight - its health, the least time it waits between any two attacks, in seconds,
	/// its attacks, and whether it's a weak one that comes in a swarm, like a tick or a seeker brood (see
	/// QuestFight.SwarmSize)
	/// </summary>
	internal class Enemy
	{
		public float Health;
		public float MinInterval;
		public bool Swarms;
		public List<EnemyAttack> Attacks = new List<EnemyAttack>();
	}

	/// <summary>
	/// What a hit of an enemy's attack deals a viking, through the viking's resistances but before its shield and
	/// armor - what it deals at once, and the poison, fire and spirit damage it deals over time
	/// </summary>
	internal class Blow
	{
		public float Direct;
		public float OverTime;
	}

	/// <summary>
	/// A viking in a quest's fight - its most health, its armor, its shield's block power, 0 without one, and the share
	/// of the hits landing on it that it blocks with it (see QuestFight.BlockShare), the share of the hits worth a roll
	/// that it dodges, 0 for one who doesn't roll (see DodgeRules.ClearShare), how long it takes from one swing to the
	/// next, or from one spell to the next for a Dvergr mage, in seconds, and for each kind of enemy, by the same index
	/// as the fight's enemies, what a swing of its deals that enemy through its resistances, what a hit of each of that
	/// enemy's attacks deals it, in the order of the attacks, and for an Elsa, what a hit of her Icebolt and of her Nova
	/// deals that enemy through its resistances (see IceSpells), 0 for one she doesn't cast at and for every other
	/// viking. Blasts is what the spell of a mage whose spell blasts, like a fireball, deals each kind of enemy, 0 for
	/// everyone else, and BlastSeconds how long it waits from one to the next. Meads is how many healing meads it takes
	/// along, with how much the best of them heals and how long it waits after drinking one to drink another, in seconds
	/// </summary>
	internal class Fighter
	{
		public float Health;
		public float Armor;
		public float BlockPower;
		public float BlockShare;
		public float DodgeShare;
		public float SwingSeconds = QuestSim.SwingSeconds;
		public List<float> Swings = new List<float>();
		public List<List<Blow>> Blows = new List<List<Blow>>();
		public List<float> Bolts = new List<float>();
		public List<float> Novas = new List<float>();
		public List<float> Blasts = new List<float>();
		public float BlastSeconds;
		public int Meads;
		public float MeadHeal;
		public float MeadCooldown;
	}

	/// <summary>
	/// How a quest's fight goes - how long it takes, in seconds, and in the order of the fighters, the health it harms
	/// each viking by, the health the healing meads each drinks in it heal it by (see QuestFight.MeadHealing), and the
	/// share of its health as it set out that the harm left after them is. BareHarms is what it would harm each viking
	/// by with no poison resistance meads (see QuestFightGame.Fight)
	/// </summary>
	internal class FightResult
	{
		public float Seconds;
		public List<float> Harms = new List<float>();
		public List<float> BareHarms = new List<float>();
		public List<float> Healed = new List<float>();
		public List<float> HarmShares = new List<float>();
	}

	/// <summary>
	/// Works out a quest's fight from both sides' numbers - how long the vikings take to bring down the enemies coming
	/// at them, a pack at a time, and what the enemies' attacks deal them meanwhile through their shields and armor -
	/// apart from the game, so it can be tested
	/// </summary>
	/// <remarks>
	/// It goes by averages rather than playing out each blow: the vikings all swing at one enemy at a time, each
	/// every QuestSim.SwingSeconds, a Dvergr mage throwing a spell instead as often as it can, an Elsa
	/// casting between her swings (see PerSecond), every enemy of a pack attacks until it's down, using each attack as
	/// often as its interval lets it, and LandShare, EnemyLandShare, BlockShare and BoltShare stand in for what the
	/// numbers can't show - missed swings, enemies staggered or turning between vikings, shields raised in time and
	/// enemies too close for Icebolt. A blocked hit goes through the
	/// shield's block power the way the game's does, as if it were armor (see Humanoid.BlockAttack), and every hit
	/// then through the viking's armor (see HitData.DamageTypes.ApplyArmor). Poison, fire and spirit damage are dealt
	/// over time, and a new dose only takes the place of the last rather than adding to it (see SE_Poison.AddDamage),
	/// so each of an enemy's attacks deals a viking that part of its hit once at most. Weak enemies that swarm are fought
	/// apart from the rest, SwarmSize at a time, each viking taking on its own and a mage's blast catching all of them (see
	/// SwarmSeconds)
	/// </remarks>
	internal static class QuestFight
	{
		/// <summary>
		/// The share of the vikings' swings that land on their enemy
		/// </summary>
		public const float LandShare = 0.75f;

		/// <summary>
		/// The share of the attacks the enemies' intervals would let them make that land on the vikings they're aimed at,
		/// blocked or not, as fights in the world have it (see FightTally)
		/// </summary>
		public const float EnemyLandShare = 0.3f;

		/// <summary>
		/// The share of the attacks a viking would raise its shield against by its Blocking skill (see
		/// VikingCore.BlockChance) that it blocks, as fights in the world have it - the rest come from behind, or as its
		/// shield goes down
		/// </summary>
		public const float RaisedBlockShare = 0.56f;

		/// <summary>
		/// The share of the times an Elsa's Icebolt is ready that she casts it - with her enemy far enough off for it
		/// rather than at her weapon (see IceSpellRules.BoltDistance)
		/// </summary>
		public const float BoltShare = 0.5f;

		/// <summary>
		/// How strongly an enemy's attacks that strike one viking go to the toughest - each viking draws them by how many
		/// of its hits it could take, raised to this power (see Draws), so the toughest steps in front of the others and
		/// takes more than its share, and the weaker lose less of their health than it does
		/// </summary>
		public const double ToughDraw = 2.0;

		/// <summary>
		/// The least time one of an enemy's attacks takes, start to finish, in seconds, so it never attacks more often
		/// than that whatever its intervals
		/// </summary>
		public const float AttackSeconds = 2f;

		/// <summary>
		/// The longest a fight goes on, in seconds, so vikings who can't hurt their enemies don't fight them forever
		/// </summary>
		public const float MostSeconds = 1800f;

		/// <summary>
		/// How many weak enemies come at once in a swarm, like the ticks on a mine's walls or the broods a cluster of
		/// seeker eggs hatches
		/// </summary>
		public const int SwarmSize = 6;

		/// <summary>
		/// Works out a fight - the enemies coming at the vikings pack by pack, in the order given, and the vikings
		/// bringing down each pack's one at a time while the rest of it keeps attacking, with those that swarm fought apart
		/// from them (see SwarmSeconds). Each enemy's attacks that strike
		/// all around land on every viking, and the rest are shared out among them by how well each stands up to them
		/// (see Draws), the strongest stepping in front of the others to spare them. Each viking drinks its healing
		/// meads as the fight wears it down (see MeadHealing)
		/// </summary>
		/// <param name="kinds">The kinds of enemy</param>
		/// <param name="foes">The enemies, in the order they come, each by its kind's index</param>
		/// <param name="pack">How many come at once, or 0 for all of them</param>
		/// <param name="fighters">The vikings</param>
		/// <returns>How it goes</returns>
		public static FightResult Fight(List<Enemy> kinds, List<int> foes, int pack, List<Fighter> fighters)
		{
			FightResult result = new FightResult();
			List<int> swarm = foes.FindAll((int foe) => kinds[foe].Swarms);
			foes = foes.FindAll((int foe) => !kinds[foe].Swarms);
			List<float> killSeconds = new List<float>();
			int size = ((pack > 0) ? System.Math.Min(pack, foes.Count) : foes.Count);
			for (int k = 0; k < kinds.Count; k++)
			{
				float perSecond = 0f;
				foreach (Fighter fighter in fighters)
				{
					perSecond += PerSecond(fighter, k, size);
				}
				killSeconds.Add(FightSeconds(kinds[k].Health, perSecond));
			}
			List<float> alive = AliveSeconds(foes, killSeconds, pack, out float seconds);
			alive.AddRange(SwarmSeconds(kinds, swarm, fighters, out float swarmed));
			foes.AddRange(swarm);
			seconds = System.Math.Min(MostSeconds, seconds + swarmed);
			result.Seconds = seconds;
			// Each fighter's share of each kind's attacks that strike one viking, by the kind and the attack
			List<List<List<float>>> draws = new List<List<List<float>>>();
			for (int k = 0; k < kinds.Count; k++)
			{
				List<List<float>> byAttack = new List<List<float>>();
				for (int a = 0; a < kinds[k].Attacks.Count; a++)
				{
					byAttack.Add(Draws(fighters, k, a, kinds[k].Attacks[a].Dodgeable));
				}
				draws.Add(byAttack);
			}
			for (int f = 0; f < fighters.Count; f++)
			{
				Fighter fighter = fighters[f];
				float harm = 0f;
				for (int i = 0; i < foes.Count; i++)
				{
					int k = foes[i];
					List<Blow> blows = ((k < fighter.Blows.Count) ? fighter.Blows[k] : new List<Blow>());
					List<float> shares = draws[k].ConvertAll((List<float> attack) => attack[f]);
					harm += HarmFrom(kinds[k], blows, alive[i], shares, fighter);
				}
				float healed = MeadHealing(harm, fighter.Health, seconds, fighter.Meads, fighter.MeadHeal, fighter.MeadCooldown, out int _);
				result.Harms.Add(harm);
				result.Healed.Add(healed);
				result.HarmShares.Add(Share(harm - healed, fighter.Health));
			}
			return(result);
		}

		/// <summary>
		/// Works out how much a viking's healing meads heal it through a fight - its harm dealt evenly over the fight a
		/// second at a time, from its full health, and a mead drunk whenever that leaves it badly hurt (see
		/// MeadRules.Hurt), no sooner than its cooldown after the last, each healing it by as much as the mead heals, up to
		/// its full health. A mead's healing over time is taken as healing at once
		/// </summary>
		/// <param name="harm">The harm the fight does it, in health</param>
		/// <param name="health">Its most health</param>
		/// <param name="seconds">How long the fight takes, in seconds</param>
		/// <param name="meads">How many healing meads it has</param>
		/// <param name="heal">How much one heals</param>
		/// <param name="cooldown">How long after drinking one it waits to drink another, in seconds</param>
		/// <param name="drunk">Set to how many it drinks</param>
		/// <returns>The health they heal it by, never more than the harm</returns>
		internal static float MeadHealing(float harm, float health, float seconds, int meads, float heal, float cooldown, out int drunk)
		{
			drunk = 0;
			if (harm <= 0f || health <= 0f || meads <= 0 || heal <= 0f)
			{
				return(0f);
			}
			float length = System.Math.Max(1f, seconds);
			int ticks = (int)System.Math.Ceiling(length);
			float current = health;
			float healed = 0f;
			float ready = 0f;
			for (int tick = 1; tick <= ticks; tick++)
			{
				float at = System.Math.Min(tick, length);
				current -= harm * (at - (tick - 1)) / length;
				if (drunk < meads && at >= ready && MeadRules.Hurt(current, health))
				{
					float gain = System.Math.Min(heal, health - current);
					current += gain;
					healed += gain;
					drunk++;
					ready = at + System.Math.Max(0f, cooldown);
				}
			}
			return(System.Math.Min(healed, harm));
		}

		/// <summary>
		/// Works out how an enemy's attack that strikes one viking is shared out among them - by how many of its hits each
		/// could take, its health over what a hit deals it through its shield and armor (see Taken), raised to ToughDraw,
		/// so a stronger viking draws more of them than its health alone would have it take, losing a bigger share of its
		/// health than the weaker, who are spared. Alike vikings share them evenly, and one that a hit can't hurt draws
		/// them all, shared evenly with any others like it
		/// </summary>
		/// <param name="fighters">The vikings</param>
		/// <param name="kind">The enemy's kind, by its index</param>
		/// <param name="attack">The attack, by its index among the kind's attacks</param>
		/// <param name="dodgeable">Whether a roll can dodge it</param>
		/// <returns>Each viking's share, in the order of the fighters, adding up to 1</returns>
		internal static List<float> Draws(List<Fighter> fighters, int kind, int attack, bool dodgeable = true)
		{
			List<float> toughness = new List<float>();
			int unhurt = 0;
			foreach (Fighter fighter in fighters)
			{
				Blow blow = ((kind < fighter.Blows.Count && attack < fighter.Blows[kind].Count) ? fighter.Blows[kind][attack] : null);
				float hit = ((blow != null) ? System.Math.Max(0f, blow.Direct) + System.Math.Max(0f, blow.OverTime) : 0f);
				float taken = Taken(hit, fighter, dodgeable);
				if (taken <= 0f)
				{
					unhurt++;
					toughness.Add(-1f);
					continue;
				}
				toughness.Add((float)System.Math.Pow(System.Math.Max(0f, fighter.Health) / taken, ToughDraw));
			}
			List<float> draws = new List<float>();
			if (unhurt > 0)
			{
				foreach (float tough in toughness)
				{
					draws.Add((tough < 0f) ? 1f / unhurt : 0f);
				}
				return(draws);
			}
			float total = 0f;
			foreach (float tough in toughness)
			{
				total += tough;
			}
			foreach (float tough in toughness)
			{
				draws.Add((total > 0f) ? tough / total : 1f / fighters.Count);
			}
			return(draws);
		}

		/// <summary>
		/// Works out how long each enemy keeps attacking - in each pack, the first until the vikings bring it down, the
		/// next until they've brought it down after the first, and so on - and how long the whole fight takes, each up
		/// to MostSeconds
		/// </summary>
		/// <param name="foes">The enemies, in the order they come, each by its kind's index</param>
		/// <param name="killSeconds">How long the vikings take to bring down an enemy of each kind, in seconds</param>
		/// <param name="pack">How many come at once, or 0 for all of them</param>
		/// <param name="seconds">Set to how long the whole fight takes, in seconds</param>
		/// <returns>How long each enemy attacks, in seconds, in the order of the enemies</returns>
		internal static List<float> AliveSeconds(List<int> foes, List<float> killSeconds, int pack, out float seconds)
		{
			int size = ((pack > 0) ? pack : System.Math.Max(1, foes.Count));
			List<float> alive = new List<float>();
			float elapsed = 0f;
			float packTime = 0f;
			for (int i = 0; i < foes.Count; i++)
			{
				if (i % size == 0)
				{
					elapsed += packTime;
					packTime = 0f;
				}
				packTime += killSeconds[foes[i]];
				alive.Add(System.Math.Min(MostSeconds, packTime));
			}
			seconds = System.Math.Min(MostSeconds, elapsed + packTime);
			return(alive);
		}

		/// <summary>
		/// Works out how long each of the weak enemies that swarm attacks, SwarmSize of them coming at a time. Each mage's
		/// first blast lands among a swarm before it reaches the vikings, LandShare of the time, so only what's left of it
		/// attacks. The vikings then bring those down, each taking on its own (see Downs)
		/// </summary>
		/// <param name="kinds">The kinds of enemy</param>
		/// <param name="swarm">The enemies that swarm, in the order they come, each by its kind's index</param>
		/// <param name="fighters">The vikings</param>
		/// <param name="seconds">Set to how long the swarms take in all, in seconds</param>
		/// <returns>How long each attacks on average, in seconds, in the order of the enemies</returns>
		internal static List<float> SwarmSeconds(List<Enemy> kinds, List<int> swarm, List<Fighter> fighters, out float seconds)
		{
			List<float> alive = new List<float>();
			seconds = 0f;
			for (int start = 0; start < swarm.Count; start += SwarmSize)
			{
				List<int> group = swarm.GetRange(start, System.Math.Min(SwarmSize, swarm.Count - start));
				List<float> left = group.ConvertAll((int kind) => LeftAfterBlasts(fighters, kind, kinds[kind].Health));
				float up = 0f;
				foreach (float share in left)
				{
					up += share;
				}
				float groupTime = 0f;
				for (int i = 0; i < group.Count; i++)
				{
					float downs = 0f;
					foreach (Fighter fighter in fighters)
					{
						downs += Downs(fighter, group[i], kinds[group[i]].Health, up);
					}
					groupTime += FightSeconds(left[i], downs);
					alive.Add(System.Math.Min(MostSeconds, left[i] * groupTime));
				}
				seconds += groupTime;
			}
			seconds = System.Math.Min(MostSeconds, seconds);
			return(alive);
		}

		/// <summary>
		/// Works out the chance an enemy of a swarm is still up once each mage's first blast has gone off among them
		/// </summary>
		/// <param name="fighters">The vikings</param>
		/// <param name="kind">The enemy's kind, by its index</param>
		/// <param name="health">Its health</param>
		/// <returns>The chance, 1 with no mage among them</returns>
		internal static float LeftAfterBlasts(List<Fighter> fighters, int kind, float health)
		{
			float left = 1f;
			foreach (Fighter fighter in fighters)
			{
				left *= 1f - LandShare * Felled(At(fighter.Blasts, kind), health);
			}
			return(left);
		}

		/// <summary>
		/// Works out how many of a swarm a viking brings down each second, on average - no more than one with each hit,
		/// however hard, but for an Elsa's Nova and a mage's blast, which catch all of the swarm still up. A mage casts or
		/// swings, whichever brings down more
		/// </summary>
		/// <param name="fighter">The viking</param>
		/// <param name="kind">The enemy's kind, by its index</param>
		/// <param name="health">Its health</param>
		/// <param name="up">How many of the swarm are up as the vikings set about them</param>
		/// <returns>How many a second</returns>
		internal static float Downs(Fighter fighter, int kind, float health, float up)
		{
			float swings = Dealt(fighter.SwingSeconds, Felled(At(fighter.Swings, kind), health), Felled(At(fighter.Bolts, kind), health), Felled(At(fighter.Novas, kind), health), (int)System.Math.Round(up));
			float blast = Felled(At(fighter.Blasts, kind), health);
			if (blast <= 0f || fighter.BlastSeconds <= 0f)
			{
				return(swings);
			}
			// From all of them up to the last one, as they go down
			float caught = System.Math.Max(1f, (up + 1f) / 2f);
			return(System.Math.Max(swings, blast * caught * LandShare / fighter.BlastSeconds));
		}

		/// <summary>
		/// Works out how much of an enemy's health a hit takes, no more than all of it
		/// </summary>
		/// <param name="hit">What the hit deals it</param>
		/// <param name="health">Its health</param>
		/// <returns>The share, from 0 to 1</returns>
		private static float Felled(float hit, float health)
		{
			return((health > 0f) ? System.Math.Max(0f, System.Math.Min(1f, hit / health)) : 1f);
		}

		/// <summary>
		/// Works out the harm an enemy does a viking while it attacks - each of its attacks used as often as it can be
		/// (see Uses), landing EnemyLandShare of the time, on every viking for one that strikes all around and on the
		/// viking its share of the time otherwise (see Draws), through the viking's shield and armor (see Taken), with
		/// what it deals over time counted once at most
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <param name="blows">What a hit of each of its attacks deals the viking, in the order of its attacks</param>
		/// <param name="seconds">How long it attacks, in seconds</param>
		/// <param name="shares">The viking's share of each of its attacks that strike one viking, in the order of its
		/// attacks</param>
		/// <param name="fighter">The viking</param>
		/// <returns>The harm, in health</returns>
		internal static float HarmFrom(Enemy enemy, List<Blow> blows, float seconds, List<float> shares, Fighter fighter)
		{
			List<float> uses = Uses(enemy.Attacks, enemy.MinInterval, seconds);
			float harm = 0f;
			for (int a = 0; a < enemy.Attacks.Count && a < blows.Count; a++)
			{
				Blow blow = blows[a];
				float hit = System.Math.Max(0f, blow.Direct) + System.Math.Max(0f, blow.OverTime);
				if (hit <= 0f)
				{
					continue;
				}
				float share = ((a < shares.Count) ? System.Math.Max(0f, shares[a]) : 0f);
				float landed = uses[a] * EnemyLandShare * (enemy.Attacks[a].Area ? 1f : share);
				float taken = Taken(hit, fighter, enemy.Attacks[a].Dodgeable);
				harm += landed * taken * System.Math.Max(0f, blow.Direct) / hit;
				harm += System.Math.Min(landed, 1f) * taken * System.Math.Max(0f, blow.OverTime) / hit;
			}
			return(harm);
		}

		/// <summary>
		/// Works out how long the vikings take to bring an enemy down - its health over what they deal it each second,
		/// up to MostSeconds
		/// </summary>
		/// <param name="health">The enemy's health</param>
		/// <param name="perSecond">What the vikings deal it each second, all together</param>
		/// <returns>How long, in seconds</returns>
		internal static float FightSeconds(float health, float perSecond)
		{
			if (perSecond <= 0f)
			{
				return(MostSeconds);
			}
			return(System.Math.Min(MostSeconds, System.Math.Max(0f, health) / perSecond));
		}

		/// <summary>
		/// Works out what a viking deals an enemy of a kind each second, on average (see Dealt)
		/// </summary>
		/// <param name="fighter">The viking</param>
		/// <param name="kind">The enemy's kind, by its index</param>
		/// <param name="pack">How many of the enemies come at once</param>
		/// <returns>The damage, in health a second</returns>
		internal static float PerSecond(Fighter fighter, int kind, int pack)
		{
			return(Dealt(fighter.SwingSeconds, System.Math.Max(0f, At(fighter.Swings, kind)), System.Math.Max(0f, At(fighter.Bolts, kind)), System.Math.Max(0f, At(fighter.Novas, kind)), pack));
		}

		/// <summary>
		/// Works out what a viking's hits come to each second, on average, LandShare of them landing - its swings, one after
		/// another, and for an Elsa her spells (see IceSpellRules): Icebolt BoltShare of the times its
		/// cooldown lets her, and Nova each time its cooldown lets her while enough of the pack are up (see NovaUp),
		/// catching every one of them that is (see NovaCaught). She swings only in the time she isn't casting or resting
		/// her weapon after
		/// </summary>
		/// <param name="swingSeconds">How long it takes from one swing to the next, in seconds</param>
		/// <param name="swing">What a swing counts for</param>
		/// <param name="bolt">What a hit of Icebolt counts for, 0 for a viking who doesn't cast it</param>
		/// <param name="nova">What a hit of Nova counts for, 0 for a viking who doesn't cast it</param>
		/// <param name="pack">How many of the enemies come at once</param>
		/// <returns>The sum, a second</returns>
		private static float Dealt(float swingSeconds, float swing, float bolt, float nova, int pack)
		{
			float bolts = ((bolt > 0f) ? BoltShare / IceSpellRules.BoltCooldown : 0f);
			float novas = ((nova > 0f) ? NovaUp(pack) / IceSpellRules.NovaCooldown : 0f);
			float casting = bolts * (IceSpellRules.BoltCastTime + IceSpellRules.WeaponRest) + novas * (IceSpellRules.NovaCastTime + IceSpellRules.WeaponRest);
			float swings = System.Math.Max(0f, 1f - casting) / swingSeconds;
			return((swing * swings + bolt * bolts + nova * novas * NovaCaught(pack)) * LandShare);
		}

		/// <summary>
		/// Works out the share of a pack's fight that enough of it are up for an Elsa to cast Nova (see
		/// IceSpellRules.CrowdCount) - with the vikings bringing them down one at a time, all of them are up for the
		/// first one's time, one fewer for the next's and so on, each taken to be as long
		/// </summary>
		/// <param name="pack">How many come at once</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float NovaUp(int pack)
		{
			if (pack < IceSpellRules.CrowdCount)
			{
				return(0f);
			}
			return((float)(pack - IceSpellRules.CrowdCount + 1) / pack);
		}

		/// <summary>
		/// Works out how many of a pack a Nova catches, on average, while enough of them are up for it (see NovaUp)
		/// </summary>
		/// <param name="pack">How many come at once</param>
		/// <returns>How many</returns>
		internal static float NovaCaught(int pack)
		{
			if (pack < IceSpellRules.CrowdCount)
			{
				return(0f);
			}
			return((pack + IceSpellRules.CrowdCount) / 2f);
		}

		/// <summary>
		/// Gets a viking's number for a kind of enemy
		/// </summary>
		/// <param name="values">The numbers, by the kind's index</param>
		/// <param name="kind">The kind's index</param>
		/// <returns>The number, or 0 when the list doesn't reach it</returns>
		private static float At(List<float> values, int kind)
		{
			return((kind < values.Count) ? values[kind] : 0f);
		}

		/// <summary>
		/// Works out how many times an enemy uses each of its attacks - each as often as its interval lets it, times the
		/// chance it has it, but never more than one every AttackSeconds or minInterval, whichever's longer, so when
		/// they'd come more often than that, all of them less often alike
		/// </summary>
		/// <param name="attacks">The enemy's attacks</param>
		/// <param name="minInterval">The least time the enemy waits between any two attacks, in seconds</param>
		/// <param name="seconds">How long it attacks, in seconds</param>
		/// <returns>How many times it uses each, in the order of the attacks</returns>
		internal static List<float> Uses(List<EnemyAttack> attacks, float minInterval, float seconds)
		{
			float least = System.Math.Max(AttackSeconds, minInterval);
			List<float> rates = new List<float>();
			float total = 0f;
			foreach (EnemyAttack attack in attacks)
			{
				float rate = System.Math.Max(0f, attack.Share) / System.Math.Max(least, attack.Interval);
				rates.Add(rate);
				total += rate;
			}
			float scale = ((total > 1f / least) ? 1f / least / total : 1f);
			List<float> uses = new List<float>();
			foreach (float rate in rates)
			{
				uses.Add(rate * scale * System.Math.Max(0f, seconds));
			}
			return(uses);
		}

		/// <summary>
		/// Puts the enemies of each kind in the order they come - one of each kind in turn, while there are any left of
		/// it, so a pack mixes them
		/// </summary>
		/// <param name="counts">How many there are of each kind, by its index</param>
		/// <returns>The enemies, each by its kind's index</returns>
		internal static List<int> Order(List<int> counts)
		{
			List<int> left = new List<int>(counts);
			List<int> foes = new List<int>();
			bool any = true;
			while (any)
			{
				any = false;
				for (int k = 0; k < left.Count; k++)
				{
					if (left[k] > 0)
					{
						foes.Add(k);
						left[k]--;
						any = true;
					}
				}
			}
			return(foes);
		}

		/// <summary>
		/// Works out the share of the hits landing on a viking with a shield that it blocks, by its Blocking skill
		/// </summary>
		/// <param name="level">The skill's level, from 0 to 100</param>
		/// <returns>The share, from 0 to 1</returns>
		internal static float BlockShare(float level)
		{
			return(RaisedBlockShare * VikingCore.BlockChance(level));
		}

		/// <summary>
		/// Works out what a hit that lands deals a viking, on average - through its armor, and for a viking with a
		/// shield, for the share of them it blocks, through the shield's block power first - less the share it dodges of
		/// those worth a roll, blocked or not (see DodgeRules.Worth)
		/// </summary>
		/// <param name="hit">The hit, through the viking's resistances</param>
		/// <param name="fighter">The viking</param>
		/// <param name="dodgeable">Whether a roll can dodge it</param>
		/// <returns>The damage it takes</returns>
		internal static float Taken(float hit, Fighter fighter, bool dodgeable = true)
		{
			float dodges = (dodgeable ? fighter.DodgeShare : 0f);
			float open = Undodged(DodgeRules.Taken(hit, 0f, fighter.Armor), fighter.Health, dodges);
			if (fighter.BlockPower <= 0f)
			{
				return(open);
			}
			float blocked = Undodged(DodgeRules.Taken(hit, fighter.BlockPower, fighter.Armor), fighter.Health, dodges);
			return(fighter.BlockShare * blocked + (1f - fighter.BlockShare) * open);
		}

		/// <summary>
		/// Works out what a hit takes from a viking on average once it dodges its share of them, when it's worth a roll at
		/// full health
		/// </summary>
		/// <param name="taken">What the hit takes when it isn't dodged</param>
		/// <param name="health">The viking's most health</param>
		/// <param name="dodges">The share it dodges</param>
		/// <returns>The damage it takes</returns>
		private static float Undodged(float taken, float health, float dodges)
		{
			return(DodgeRules.Worth(taken, health, health, false) ? taken * (1f - dodges) : taken);
		}

		/// <summary>
		/// Works out the share of a viking's health a fight harms it by, rounded down to hundredths like a quest's
		/// danger (see QuestSim.HarmShare), so a fight that barely touches it does it no harm
		/// </summary>
		/// <param name="harm">The harm, in health</param>
		/// <param name="health">Its most health</param>
		/// <returns>The share, with no cap</returns>
		internal static float Share(float harm, float health)
		{
			if (health <= 0f)
			{
				return(0f);
			}
			// A sliver more for the rounding, so a share that's exactly whole isn't rounded down for a float's error
			return((float)(System.Math.Floor(harm / health * 100.0 + 1e-6) / 100.0));
		}
	}
}
