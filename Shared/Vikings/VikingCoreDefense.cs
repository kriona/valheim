using System.Collections.Generic;
using UnityEngine;

namespace Kriona.Vikings
{
	/// <summary>
	/// Defending itself - raising its shield against attacks, better timed the more skilled it is, and turning on a
	/// monster diving at it
	/// </summary>
	internal partial class VikingCore
	{
		/// <summary>
		/// Sets the training dummy a PC viking spars with, whose blows it blocks the way it does an enemy's, when it has
		/// no enemy
		/// </summary>
		/// <param name="target">The dummy, set here, or left null</param>
		partial void SparringTarget(ref Character target);

		/// <summary>
		/// Raises the viking's shield against an enemy's attack it sees starting (see WatchAttacks) - or a training
		/// dummy's it spars with (see SparringTarget) - more often and closer to the moment of the hit the more skilled it
		/// is, but never every time or perfectly - and lowers it again after a moment
		/// </summary>
		private void UpdateBlock()
		{
			ItemDrop.ItemData left = humanoid.m_leftItem;
			bool hasShield = (left != null && left.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield);
			if (!hasShield || ai == null || humanoid.IsDead())
			{
				StopBlocking();
				seenAttacks.Clear();
				return;
			}
			// Guarding against a deathsquito's dive, it holds the shield up until the sting is spent (see Guard), and
			// holding off a tough monster, for as long as it's told to (see HoldShield)
			if (guarding || ShieldHeld())
			{
				humanoid.m_blocking = true;
				return;
			}
			float now = Time.time;
			RaiseAfterSwing(now);
			if (blockAt >= 0f && now >= blockAt)
			{
				blockAt = -1f;
				humanoid.m_blocking = true;
				blockRaisedAt = now;
				blockUntil = now + Random.Range(BlockHoldMin, BlockHoldMax);
			}
			if (blockUntil >= 0f && now >= blockUntil && !KeepsShieldUp(now - blockRaisedAt, HitToCome()))
			{
				StopBlocking();
			}
			Character enemy = ai.m_targetCreature;
			if (enemy == null)
			{
				SparringTarget(ref enemy);
			}
			WatchAttacks(enemy);
		}

		/// <summary>
		/// Checks whether a hit the viking holds its shield up against may still be coming - an attack it raised it for is
		/// under way, and it hasn't blocked it yet. A zombie viking doesn't wait for one
		/// </summary>
		/// <returns>True when one may</returns>
		private bool HitToCome()
		{
			if (!IsLivingViking(humanoid))
			{
				return(false);
			}
			foreach (SeenAttack seen in seenAttacks.Values)
			{
				if (seen.Attacking && !seen.Blocked && seen.Reaction == BlockReaction.Raised)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out whether a viking keeps its shield up past the time it would lower it - while a hit may still be
		/// coming, but no longer than BlockHoldLongest, so enemies attacking one after another don't keep it from
		/// swinging
		/// </summary>
		/// <param name="held">How long it has held the shield up, in seconds</param>
		/// <param name="hitToCome">Whether a hit may still be coming (see HitToCome)</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsShieldUp(float held, bool hitToCome)
		{
			return(hitToCome && held < BlockHoldLongest);
		}

		/// <summary>
		/// Notes that the viking is blocking a creature's attack, so it doesn't keep its shield up for the rest of it
		/// </summary>
		/// <param name="attacker">The creature, or null when nobody is known to have attacked</param>
		public void NoteBlocked(Character attacker)
		{
			if (attacker != null && seenAttacks.TryGetValue(attacker, out SeenAttack seen))
			{
				seen.Blocked = true;
			}
		}

		/// <summary>
		/// Has the viking raise its shield at once as its swing ends, against an attack that started in the middle of it
		/// (see ReactToAttack) - unless the attack is over or its hit has likely landed by then
		/// </summary>
		/// <param name="now">The time, in Time.time seconds</param>
		private void RaiseAfterSwing(float now)
		{
			if (raiseFor == null)
			{
				return;
			}
			if (!raiseFor.Attacking || now > raiseForUntil)
			{
				raiseFor = null;
			}
			else if (!humanoid.InAttack())
			{
				blockAt = now;
				raiseFor.Reaction = BlockReaction.Raised;
				raiseFor = null;
			}
		}

		/// <summary>
		/// Checks whether the viking holds back its next swing because it's blocking (see
		/// HoldsSwing(bool, bool, bool, bool))
		/// </summary>
		/// <param name="target">What it would swing at, or null</param>
		/// <returns>True while it does</returns>
		public bool HoldsSwing(Character target)
		{
			bool waiting = (raiseFor != null && raiseFor.Attacking && Time.time <= raiseForUntil);
			return(HoldsSwing(blockAt >= 0f, blockUntil >= 0f, waiting, target != null && target.IsStaggering()));
		}

		/// <summary>
		/// Checks whether the viking holds its shield up or is about to raise it
		/// </summary>
		/// <returns>True when it does</returns>
		public bool RaisesShield()
		{
			return(blockAt >= 0f || blockUntil >= 0f || guarding || shieldHeldUntil >= 0f);
		}

		/// <summary>
		/// Works out whether a viking holds back its next swing - while it blocks, since the game counts no shield during
		/// a swing (see Humanoid.IsBlocking) - but never at a staggering enemy, which takes double damage and can't hit
		/// back
		/// </summary>
		/// <param name="raising">Whether it's about to raise its shield</param>
		/// <param name="up">Whether it holds its shield up</param>
		/// <param name="waiting">Whether it raises its shield as soon as the swing it's in ends</param>
		/// <param name="staggering">Whether the enemy it would swing at is staggering</param>
		/// <returns>True when it does</returns>
		internal static bool HoldsSwing(bool raising, bool up, bool waiting, bool staggering)
		{
			return(!staggering && (raising || up || waiting));
		}

		/// <summary>
		/// An attack the viking saw coming - whether it's still under way, whether the viking has blocked it, when it last
		/// was under way, in Time.time seconds, and what the viking did about it
		/// </summary>
		private class SeenAttack
		{
			public bool Attacking;
			public bool Blocked;
			public float LastAt;
			public BlockReaction Reaction;
		}

		/// <summary>
		/// Creatures being looked through, and enemies whose attacks are being forgotten, kept to save making a list each
		/// time
		/// </summary>
		private static readonly List<Character> looked = new List<Character>();
		private static readonly List<Character> forgotten = new List<Character>();

		/// <summary>
		/// Watches for attacks on the viking and reacts to each as it starts - its own enemy's, and for a living viking,
		/// those of any other enemy whose blow or shot is coming at it from in front (see SeesAttack)
		/// </summary>
		/// <param name="enemy">The enemy it's after or the dummy it spars with, or null for none</param>
		private void WatchAttacks(Character enemy)
		{
			float now = Time.time;
			forgotten.Clear();
			foreach (KeyValuePair<Character, SeenAttack> seen in seenAttacks)
			{
				if (seen.Key == null || now - seen.Value.LastAt > SeenAttackTime)
				{
					forgotten.Add(seen.Key);
				}
				else if (seen.Key != enemy)
				{
					NoteAttack(seen.Value, SeesAttack(seen.Key, false));
				}
			}
			foreach (Character gone in forgotten)
			{
				seenAttacks.Remove(gone);
			}
			if (enemy != null)
			{
				WatchAttack(enemy, true);
			}
			if (now < nextBlockLook || !IsLivingViking(humanoid))
			{
				return;
			}
			nextBlockLook = now + BlockLookInterval;
			looked.Clear();
			Character.GetCharactersInRange(transform.position, BlockRangedRange, looked);
			foreach (Character other in looked)
			{
				if (other != enemy && other != humanoid && !seenAttacks.ContainsKey(other))
				{
					WatchAttack(other, false);
				}
			}
		}

		/// <summary>
		/// Watches an enemy for an attack, remembering it from its first
		/// </summary>
		/// <param name="attacker">The enemy</param>
		/// <param name="target">Whether it's the one the viking is after</param>
		private void WatchAttack(Character attacker, bool target)
		{
			bool attacking = SeesAttack(attacker, target);
			if (!seenAttacks.TryGetValue(attacker, out SeenAttack seen))
			{
				if (!attacking)
				{
					return;
				}
				seen = new SeenAttack();
				seenAttacks[attacker] = seen;
			}
			NoteAttack(seen, attacking);
		}

		/// <summary>
		/// Notes whether an enemy's attack is under way, and has the viking react to it as it starts
		/// </summary>
		/// <param name="seen">What the viking remembers of the enemy's attacks</param>
		/// <param name="attacking">Whether it's attacking now</param>
		private void NoteAttack(SeenAttack seen, bool attacking)
		{
			if (attacking)
			{
				seen.LastAt = Time.time;
				if (!seen.Attacking)
				{
					seen.Blocked = false;
					seen.Reaction = ReactToAttack(seen);
				}
			}
			seen.Attacking = attacking;
		}

		/// <summary>
		/// Has the viking react to an attack that has just started, by its Blocking skill, unless its shield is up or
		/// about to be - in the middle of a swing, a living viking raises it once the swing ends (see RaiseAfterSwing),
		/// and a zombie viking doesn't react
		/// </summary>
		/// <param name="seen">The attack</param>
		/// <returns>What it did</returns>
		private BlockReaction ReactToAttack(SeenAttack seen)
		{
			if (blockAt >= 0f || blockUntil >= 0f)
			{
				return(BlockReaction.Raised);
			}
			bool swinging = humanoid.InAttack();
			if (swinging && !IsLivingViking(humanoid))
			{
				return(BlockReaction.Swinging);
			}
			float level = BlockingLevel();
			if (Random.value >= BlockChance(level))
			{
				return(BlockReaction.Missed);
			}
			if (swinging)
			{
				raiseFor = seen;
				raiseForUntil = Time.time + HitToComeTime;
				return(BlockReaction.Swinging);
			}
			float delay = Mathf.Lerp(BlockDelayMin, BlockDelayMax, Mathf.Clamp01(level / 100f)) + Random.Range(-BlockDelayJitter, BlockDelayJitter);
			blockAt = Time.time + Mathf.Max(0.05f, delay);
			return(BlockReaction.Raised);
		}

		/// <summary>
		/// Works out the chance a viking reacts to an attack it sees coming by raising its shield
		/// </summary>
		/// <param name="level">Its Blocking skill's level, from 0 to 100</param>
		/// <returns>The chance, from 0 to 1</returns>
		internal static float BlockChance(float level)
		{
			return(Mathf.Lerp(BlockChanceMin, BlockChanceMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Checks whether the attack a creature is making is one that harms no one, like a taunt (see
		/// MonsterThreat.Strikes). Only the client that runs the creature knows which attack it's making, so on any other
		/// it counts as one that does harm
		/// </summary>
		/// <param name="attacker">The creature, in an attack</param>
		/// <returns>True when it is</returns>
		private static bool OnlyTaunts(Character attacker)
		{
			Humanoid armed = attacker as Humanoid;
			Attack attack = ((armed != null && armed.IsOwner()) ? armed.m_currentAttack : null);
			return(attack != null && !MonsterThreat.Strikes(attack.m_attackType));
		}

		/// <summary>
		/// Checks whether the viking sees an attack that could harm it coming at it from a creature now (see WatchesFor
		/// and OnlyTaunts)
		/// </summary>
		/// <param name="attacker">The creature</param>
		/// <param name="target">Whether it's the one the viking is after</param>
		/// <returns>True when it does</returns>
		private bool SeesAttack(Character attacker, bool target)
		{
			if (!attacker.InAttack() || OnlyTaunts(attacker) || (!target && (attacker.IsDead() || !BaseAI.IsEnemy(humanoid, attacker))))
			{
				return(false);
			}
			Vector3 toward = attacker.transform.position - transform.position;
			float range = ReactRange(attacker);
			BaseAI attackerAI = attacker.GetBaseAI();
			bool aimed = (attackerAI != null && attackerAI.GetTargetCreature() == humanoid);
			return(WatchesFor(toward, transform.forward, attacker.transform.forward, range, range > BlockMeleeRange, target, aimed));
		}

		/// <summary>
		/// Works out whether a viking watches for an attack - within reach of it, and from its own enemy, or from another
		/// in front of it, since a shield stops nothing from behind (see Humanoid.BlockAttack), that's after it or, for a
		/// blow, faces it closely enough to catch it too
		/// </summary>
		/// <param name="toward">The way from the viking to the attacker</param>
		/// <param name="facing">The way the viking faces</param>
		/// <param name="attackerFacing">The way the attacker faces</param>
		/// <param name="range">How near the attack has to start, in meters (see ReactRange)</param>
		/// <param name="ranged">Whether it's a shot rather than a blow</param>
		/// <param name="target">Whether the attacker is the viking's own enemy</param>
		/// <param name="aimed">Whether the attacker is after the viking</param>
		/// <returns>True when it does</returns>
		internal static bool WatchesFor(Vector3 toward, Vector3 facing, Vector3 attackerFacing, float range, bool ranged, bool target, bool aimed)
		{
			if (toward.magnitude > range)
			{
				return(false);
			}
			if (target)
			{
				return(true);
			}
			toward.y = 0f;
			if (Vector3.Dot(toward, facing) <= 0f)
			{
				return(false);
			}
			return(aimed || (!ranged && Vector3.Dot(-toward.normalized, attackerFacing) >= BlockFacing));
		}

		/// <summary>
		/// What a viking does about an attack it sees coming - raises its shield, or has it up already, is in the middle
		/// of a swing, or misses its chance (see BlockChance)
		/// </summary>
		internal enum BlockReaction
		{
			Raised,
			Swinging,
			Missed
		}

		/// <summary>
		/// Says why a hit about to reach the viking gets past the shield it holds, for the test log
		/// </summary>
		/// <param name="hit">The hit</param>
		/// <param name="attacker">Whose hit it is</param>
		/// <returns>Why, in a few words, or null when its shield is up to block it or it holds none</returns>
		internal string WhyUnblocked(HitData hit, Character attacker)
		{
			ItemDrop.ItemData left = humanoid.m_leftItem;
			if (left == null || left.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Shield)
			{
				return(null);
			}
			bool behind = (Vector3.Dot(hit.m_dir, transform.forward) > 0f);
			bool target = (attacker != null && ai != null && ai.m_targetCreature == attacker);
			SeenAttack attack = null;
			bool seen = (attacker != null && seenAttacks.TryGetValue(attacker, out attack));
			return(WhyUnblocked(hit.m_blockable, humanoid.IsBlocking(), behind, humanoid.IsStaggering(), humanoid.m_blocking, target, seen, blockAt >= 0f, (seen ? attack.Reaction : BlockReaction.Missed)));
		}

		/// <summary>
		/// Says why a hit gets past a viking's shield - the first of the reasons that holds, those the game has for not
		/// counting a shield that's up (see Humanoid.IsBlocking and BlockAttack) before those it isn't up for (see
		/// UpdateBlock)
		/// </summary>
		/// <param name="blockable">Whether the hit can be blocked at all</param>
		/// <param name="blocking">Whether the game counts the shield as up</param>
		/// <param name="behind">Whether the hit comes from behind</param>
		/// <param name="staggering">Whether the viking is staggering</param>
		/// <param name="up">Whether the viking holds its shield up, counted by the game or not</param>
		/// <param name="target">Whether the attacker is the enemy the viking is after</param>
		/// <param name="seen">Whether the viking saw the attack coming (see WatchAttacks)</param>
		/// <param name="raising">Whether the viking is about to raise its shield</param>
		/// <param name="reaction">What it did about the attack, when it saw it</param>
		/// <returns>Why, in a few words, or null when the shield blocks it</returns>
		internal static string WhyUnblocked(bool blockable, bool blocking, bool behind, bool staggering, bool up, bool target, bool seen, bool raising, BlockReaction reaction)
		{
			if (!blockable)
			{
				return("the hit can't be blocked");
			}
			if (blocking)
			{
				return(behind ? "hit from behind, shield up" : null);
			}
			if (staggering)
			{
				return("staggering");
			}
			if (up)
			{
				return("shield up, but busy with a swing or something else");
			}
			if (!seen)
			{
				if (behind)
				{
					return("hit from behind");
				}
				return(target ? "didn't see the attack start" : "didn't see it coming, fighting another enemy");
			}
			if (raising)
			{
				return("too slow to raise the shield");
			}
			if (reaction == BlockReaction.Swinging)
			{
				return("in the middle of a swing as the attack started");
			}
			if (reaction == BlockReaction.Missed)
			{
				return("missed the chance, by Blocking skill");
			}
			return("lowered the shield before the hit landed");
		}

		/// <summary>
		/// Works out how likely a viking's block is a parry, by its Blocking skill - from ParryChanceMin with none to
		/// ParryChanceMax at full skill
		/// </summary>
		/// <param name="level">Its Blocking skill, from 0 to 100</param>
		/// <returns>The chance, from 0 to 1</returns>
		internal static float ParryChance(float level)
		{
			return(Mathf.Lerp(ParryChanceMin, ParryChanceMax, Mathf.Clamp01(level / 100f)));
		}

		/// <summary>
		/// Times a block the viking is about to make inside the game's parry window or outside it, by its chance of a
		/// parry (see ParryChance) - so the game's own parry follows, with its stagger, bonus and adrenaline, rather than
		/// a parry going by how late the shield went up. One too tired to parry only blocks (see VikingBody.MayParry)
		/// </summary>
		/// <param name="body">The viking's body, blocking</param>
		public void TimeBlock(Humanoid body)
		{
			if (body.m_blockTimer < 0f)
			{
				return;
			}
			bool may = (!(body is VikingBody own) || own.MayParry());
			body.m_blockTimer = ((may && Random.value < ParryChance(BlockingLevel())) ? 0f : ParryWindow);
		}

		/// <summary>
		/// Works out how near an enemy's attack has to start for the viking to raise its shield
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>The distance - far for an enemy with a bow or other ranged weapon</returns>
		private static float ReactRange(Character enemy)
		{
			Humanoid armed = enemy as Humanoid;
			ItemDrop.ItemData weapon = ((armed != null) ? armed.GetCurrentWeapon() : null);
			bool ranged = (weapon != null && weapon.m_shared.m_attack != null && weapon.m_shared.m_attack.m_attackType == Attack.AttackType.Projectile);
			return(ranged ? BlockRangedRange : BlockMeleeRange);
		}

		/// <summary>
		/// Lowers the viking's shield and forgets any block it was about to make
		/// </summary>
		private void StopBlocking()
		{
			humanoid.m_blocking = false;
			blockAt = -1f;
			blockUntil = -1f;
			raiseFor = null;
		}

		/// <summary>
		/// Until when the viking holds its shield up as it's told to (see HoldShield), in Time.time seconds
		/// </summary>
		private float shieldHeldUntil = -1f;

		/// <summary>
		/// Has the viking hold its shield up for a while, rather than raising it by chance against the attacks it sees
		/// coming (see UpdateBlock) - told again each update for as long as it should, so it lowers it soon after it's no
		/// longer told to - or lower it now
		/// </summary>
		/// <param name="seconds">How long to hold it up, or 0 to lower it now</param>
		public void HoldShield(float seconds)
		{
			if (seconds > 0f)
			{
				shieldHeldUntil = Time.time + seconds;
				return;
			}
			if (shieldHeldUntil >= 0f)
			{
				shieldHeldUntil = -1f;
				StopBlocking();
			}
		}

		/// <summary>
		/// Checks whether the viking is holding its shield up as it's told to (see HoldShield)
		/// </summary>
		/// <returns>True while it is</returns>
		private bool ShieldHeld()
		{
			if (shieldHeldUntil < 0f)
			{
				return(false);
			}
			if (Time.time < shieldHeldUntil)
			{
				return(true);
			}
			shieldHeldUntil = -1f;
			StopBlocking();
			return(false);
		}

		/// <summary>
		/// How many blocked hits of a monster's a viking has to be able to take to stand in close behind its shield, and
		/// the share of the game's stagger line the part of a hit that gets past its block has to stay under, so two hits
		/// close together don't stagger it
		/// </summary>
		internal const float BlockHitsMin = 4f;
		internal const float BlockStaggerShare = 0.5f;

		/// <summary>
		/// Weighs up whether the viking can take a monster's hardest hits on its shield (see BlockFails) - with a shield
		/// that works and a one-handed weapon it fights with to go beside it, its block power by its Blocking skill the
		/// way the game works it out (see ItemDrop.ItemData.GetBlockPower), its health now, its armor, its stagger line
		/// and its weight
		/// </summary>
		/// <param name="monster">The monster</param>
		/// <param name="flingSpeed">How fast a blocked hit may throw the viking at most, in meters a second</param>
		/// <param name="blocker">The shield it would block with, or null when it has none that works</param>
		/// <param name="hits">How many blocked hits it could take, or 0 when it can't block them</param>
		/// <returns>Why it can't, or null when it can</returns>
		public string WhyCantBlock(Character monster, float flingSpeed, out ItemDrop.ItemData blocker, out float hits)
		{
			blocker = null;
			hits = 0f;
			if (!ShieldWorks())
			{
				return("it has no shield");
			}
			if (BestMelee(ItemDrop.ItemData.ItemType.OneHandedWeapon, monster) == null)
			{
				return("it has no one-handed weapon to go beside its shield");
			}
			blocker = shield;
			float power = shield.GetBlockPower(humanoid.GetSkillFactor(Skills.SkillType.Blocking));
			float staggerLine = ((humanoid.m_staggerDamageFactor > 0f) ? humanoid.GetMaxHealth() * humanoid.m_staggerDamageFactor : float.MaxValue);
			float mass = ((humanoid.m_body != null) ? humanoid.m_body.mass : 0f);
			return(BlockFails(MonsterThreat.Hit(monster), MonsterThreat.HardestPush(monster), power, humanoid.GetHealth(), BodyArmor(), staggerLine, humanoid.GetEquipmentMovementModifier(), mass, flingSpeed, out hits));
		}

		/// <summary>
		/// Works out whether a viking can take a hit on its shield, the way the game's block goes (see
		/// Humanoid.BlockAttack) - the block power stops the hit the way armor does, and what gets past it would stagger
		/// the viking, breaking the block, unless it stays under BlockStaggerShare of its stagger line. The push is cut to
		/// the share of the block power the hit took, and must throw it no faster than flingSpeed, and what gets past
		/// the block, through its armor, has to take BlockHitsMin hits or more to bring it down. Its stamina is left out,
		/// since a viking blocks as well with none left
		/// </summary>
		/// <param name="hit">The monster's hardest hit, before armor</param>
		/// <param name="push">Its hardest push's force (see MonsterThreat.HardestPush)</param>
		/// <param name="blockPower">The viking's block power with its shield and skill</param>
		/// <param name="health">The viking's health</param>
		/// <param name="bodyArmor">The viking's armor</param>
		/// <param name="staggerLine">How much damage staggers the viking, or float.MaxValue when nothing does</param>
		/// <param name="movementModifier">What the viking's gear does to its speed</param>
		/// <param name="mass">The viking's body's mass</param>
		/// <param name="flingSpeed">How fast a blocked hit may throw the viking at most, in meters a second</param>
		/// <param name="hits">How many blocked hits the viking could take, or 0 when it can't block them</param>
		/// <returns>Why it can't block the hit, or null when it can</returns>
		internal static string BlockFails(float hit, float push, float blockPower, float health, float bodyArmor, float staggerLine, float movementModifier, float mass, float flingSpeed, out float hits)
		{
			hits = 0f;
			if (blockPower <= 0f)
			{
				return("its shield blocks nothing");
			}
			float through = HitData.DamageTypes.ApplyArmor(hit, blockPower);
			if (through >= staggerLine * BlockStaggerShare)
			{
				return("the " + through.ToString("F0") + " of a " + hit.ToString("F0") + " hit past its block of " + blockPower.ToString("F0") + " would stagger it");
			}
			float share = Mathf.Clamp01((hit - through) / blockPower);
			float thrown = MonsterThreat.PushSpeed(push * share, movementModifier, mass);
			if (thrown > flingSpeed)
			{
				return("a blocked hit would still throw it at " + thrown.ToString("F0") + " m/s");
			}
			float taken = Mathf.Max(1f, HitData.DamageTypes.ApplyArmor(through, bodyArmor));
			float survives = health / taken;
			if (survives < BlockHitsMin)
			{
				return("the " + taken.ToString("F0") + " a blocked hit takes would bring it down in " + Mathf.CeilToInt(survives) + ((Mathf.CeilToInt(survives) == 1) ? " hit" : " hits"));
			}
			hits = survives;
			return(null);
		}

		/// <summary>
		/// How a PC viking meets a deathsquito diving at it - the diver's prefab, how near one after the viking is
		/// watched for, in meters, and how often, in seconds, how near it comes before the viking raises its shield and
		/// holds it, in meters, how long after its sting the viking has to strike back, in seconds, how fast it closes
		/// in on the viking to count as diving, in meters a second, and how long after it comes within reach a
		/// two-handed swing lands, in seconds
		/// </summary>
		private const string DiverPrefab = "Deathsquito";
		private const float DiverWatchRange = 15f;
		private const float DiverCheckInterval = 0.25f;
		private const float ShieldUpRange = 8f;
		private const float CounterWindow = 0.6f;
		private const float DiveSpeed = 3f;
		private const float SwingLate = 0.05f;

		/// <summary>
		/// How long a swing takes to land after it starts when the viking hasn't swung the weapon yet, in seconds, and
		/// how much each swing it sees moves what it remembers toward that swing's
		/// </summary>
		private const float SwingDelayDefault = 0.5f;
		private const float SwingDelayLearn = 0.3f;

		/// <summary>
		/// How long each weapon's swing takes to land after it starts, by the weapon's name, learned from PC vikings'
		/// swings (see NoteSwing)
		/// </summary>
		private static readonly Dictionary<string, float> swingDelays = new Dictionary<string, float>();

		/// <summary>
		/// The deathsquito diving at the viking, whether it was stinging at the last update, whether the viking holds
		/// its shield up against it, until when it strikes back after a sting, in Time.time seconds, and when it next
		/// looks for one
		/// </summary>
		private Character diver;
		private bool diverWasStinging;
		private bool guarding;
		private float counterUntil = -1f;
		private float nextDiverCheck;

		/// <summary>
		/// Meets a deathsquito diving at a PC viking, taking the AI's update over while it does - with a shield
		/// beside a one-handed weapon it raises the shield as the deathsquito comes within ShieldUpRange and holds it, then
		/// strikes back once the sting is spent, and with a two-handed weapon it stands its ground as the deathsquito
		/// dives and times its swing to land just after it comes within reach (see SwingNow). Its weapon is picked for
		/// this while one is after it (see DiveWeapon)
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <returns>True while it's meeting the dive, so the AI's own update is skipped</returns>
		public bool UpdateDiveDefense(float dt)
		{
			if (!IsPCViking(humanoid) || ai == null || humanoid.IsDead() || humanoid.IsAttached() || GearHeld())
			{
				EndDiveDefense();
				return(false);
			}
			if (Time.time >= nextDiverCheck)
			{
				nextDiverCheck = Time.time + DiverCheckInterval;
				Character found = FindDiver();
				if (found != diver)
				{
					diver = found;
					guarding = false;
					counterUntil = -1f;
					EquipWeapon();
				}
			}
			if (diver == null || diver.IsDead())
			{
				EndDiveDefense();
				return(false);
			}
			ItemDrop.ItemData weapon = CurrentWeapon();
			if (weapon == null || IsRanged(weapon) || weapon.m_shared.m_attack == null)
			{
				guarding = false;
				return(false);
			}
			Vector3 center = diver.GetCenterPoint();
			Vector3 toward = humanoid.GetCenterPoint() - center;
			float distance = Mathf.Max(0f, toward.magnitude - diver.GetRadius());
			bool stinging = diver.InAttack();
			bool stung = (diverWasStinging && !stinging);
			diverWasStinging = stinging;
			float reach = MeleeReach(weapon.m_shared.m_attack);
			ItemDrop.ItemData left = humanoid.m_leftItem;
			if (left != null && left.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
			{
				return(Guard(center, distance, reach, stung));
			}
			if (weapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon)
			{
				float closing = ((toward.sqrMagnitude > 0.0001f) ? Vector3.Dot(diver.GetVelocity(), toward.normalized) : 0f);
				return(TimeSwing(weapon, center, distance, reach, closing));
			}
			return(false);
		}

		/// <summary>
		/// Holds the viking's shield up facing the deathsquito while it's within ShieldUpRange, and once its sting is
		/// spent, lowers the shield, turns to it and strikes back once it faces it (see FacesToSwing), within CounterWindow
		/// while it's in reach - leaving the AI to go after it when it's out of reach by then
		/// </summary>
		/// <param name="center">The deathsquito's middle</param>
		/// <param name="distance">How far it is, past its size, in meters</param>
		/// <param name="reach">How far the viking's weapon reaches, in meters</param>
		/// <param name="stung">Whether its sting has just ended</param>
		/// <returns>True while the viking guards or strikes back, so the AI's own update is skipped</returns>
		private bool Guard(Vector3 center, float distance, float reach, bool stung)
		{
			if (stung && distance <= ShieldUpRange)
			{
				counterUntil = Time.time + CounterWindow;
			}
			if (counterUntil >= 0f)
			{
				guarding = false;
				StopBlocking();
				if (humanoid.InAttack())
				{
					counterUntil = -1f;
					return(true);
				}
				if (Time.time >= counterUntil || distance > reach)
				{
					counterUntil = ((Time.time >= counterUntil) ? -1f : counterUntil);
					return(false);
				}
				ai.StopMoving();
				ai.LookAt(center);
				if (FacesToSwing(diver) && humanoid.StartAttack(diver, false))
				{
					counterUntil = -1f;
				}
				return(true);
			}
			if (humanoid.InAttack())
			{
				return(true);
			}
			if (distance > ShieldUpRange)
			{
				guarding = false;
				return(false);
			}
			guarding = true;
			ai.StopMoving();
			ai.LookAt(center);
			humanoid.m_blocking = true;
			return(true);
		}

		/// <summary>
		/// Checks whether the viking faces an enemy closely enough to swing at it - within its weapon's attack angle, the
		/// way the game's MonsterAI.UpdateAI does before it attacks
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it does</returns>
		internal bool FacesToSwing(Character enemy)
		{
			ItemDrop.ItemData weapon = humanoid.GetCurrentWeapon();
			return(weapon == null || ai.IsLookingAt(enemy.transform.position, weapon.m_shared.m_aiAttackMaxAngle, weapon.m_shared.m_aiInvertAngleCheck));
		}

		/// <summary>
		/// Stands the viking's ground with a two-handed weapon facing a deathsquito diving at it - closing in at
		/// DiveSpeed or faster within DiverWatchRange, or hovering within reach - and swings so the blow lands just after
		/// it comes within reach (see SwingNow), leaving the AI to go after one that's neither
		/// </summary>
		/// <param name="weapon">The viking's weapon</param>
		/// <param name="center">The deathsquito's middle</param>
		/// <param name="distance">How far it is, past its size, in meters</param>
		/// <param name="reach">How far the weapon reaches, in meters</param>
		/// <param name="closing">How fast it's closing in on the viking, in meters a second</param>
		/// <returns>True while the viking stands its ground or swings, so the AI's own update is skipped</returns>
		private bool TimeSwing(ItemDrop.ItemData weapon, Vector3 center, float distance, float reach, float closing)
		{
			guarding = false;
			if (humanoid.InAttack())
			{
				return(true);
			}
			bool diving = (closing >= DiveSpeed && distance <= DiverWatchRange);
			if (!diving && distance > reach)
			{
				return(false);
			}
			ai.StopMoving();
			ai.LookAt(center);
			if (SwingNow(distance, (diving ? closing : 0f), reach, SwingDelay(weapon), SwingLate))
			{
				humanoid.StartAttack(diver, false);
			}
			return(true);
		}

		/// <summary>
		/// Checks whether to start a swing at something coming in so the blow lands a moment after it comes within reach
		/// - now when it's already within reach, and otherwise once it's due within reach no later than the swing would
		/// land, less a moment
		/// </summary>
		/// <param name="distance">How far it is, in meters</param>
		/// <param name="closing">How fast it's closing in, in meters a second</param>
		/// <param name="reach">How far the swing reaches, in meters</param>
		/// <param name="delay">How long the swing takes to land after it starts, in seconds</param>
		/// <param name="late">How long after it comes within reach the blow should land, in seconds</param>
		/// <returns>True to swing now</returns>
		internal static bool SwingNow(float distance, float closing, float reach, float delay, float late)
		{
			if (distance <= reach)
			{
				return(true);
			}
			if (closing <= 0f)
			{
				return(false);
			}
			return((distance - reach) / closing <= delay - late);
		}

		/// <summary>
		/// Finds how long a weapon's swing takes to land after it starts, from PC vikings' swings with it (see
		/// NoteSwing), or SwingDelayDefault before any
		/// </summary>
		/// <param name="weapon">The weapon</param>
		/// <returns>The time, in seconds</returns>
		private static float SwingDelay(ItemDrop.ItemData weapon)
		{
			return(swingDelays.TryGetValue(weapon.m_shared.m_name, out float delay) ? delay : SwingDelayDefault);
		}

		/// <summary>
		/// Notes how long a PC viking's swing took to land after it started, moving what's remembered for the weapon
		/// SwingDelayLearn of the way toward it
		/// </summary>
		/// <param name="weapon">The weapon swung</param>
		/// <param name="delay">How long the swing took to land, in seconds</param>
		public static void NoteSwing(ItemDrop.ItemData weapon, float delay)
		{
			if (weapon == null || delay <= 0f)
			{
				return;
			}
			string name = weapon.m_shared.m_name;
			swingDelays[name] = (swingDelays.TryGetValue(name, out float known) ? Mathf.Lerp(known, delay, SwingDelayLearn) : delay);
		}

		/// <summary>
		/// Finds the nearest deathsquito within DiverWatchRange that's after the viking
		/// </summary>
		/// <returns>The deathsquito, or null when there's none</returns>
		private Character FindDiver()
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(transform.position, DiverWatchRange, near);
			Character nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Character other in near)
			{
				if (other == null || other.IsDead() || Utils.GetPrefabName(other.gameObject) != DiverPrefab)
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				if (otherAI == null || otherAI.GetTargetCreature() != humanoid)
				{
					continue;
				}
				float distance = Vector3.Distance(other.transform.position, transform.position);
				if (distance < nearestDistance)
				{
					nearest = other;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Picks the weapon a PC viking meets a deathsquito with - its best one-handed melee weapon while it has a
		/// shield that works, so the shield goes beside it, or else its best two-handed melee weapon
		/// </summary>
		/// <returns>The weapon, or null when it has neither</returns>
		private ItemDrop.ItemData DiveWeapon()
		{
			if (ShieldWorks())
			{
				ItemDrop.ItemData oneHanded = BestMelee(ItemDrop.ItemData.ItemType.OneHandedWeapon, diver);
				if (oneHanded != null)
				{
					return(oneHanded);
				}
			}
			return(BestMelee(ItemDrop.ItemData.ItemType.TwoHandedWeapon, diver));
		}

		/// <summary>
		/// Finds the viking's melee weapon of one kind that hurts a creature the most
		/// </summary>
		/// <param name="type">The kind of weapon, like one-handed</param>
		/// <param name="target">The creature</param>
		/// <returns>The weapon, or null when it has none of that kind</returns>
		private ItemDrop.ItemData BestMelee(ItemDrop.ItemData.ItemType type, Character target)
		{
			ItemDrop.ItemData best = null;
			float bestDamage = 0f;
			HitData.DamageModifiers? resistances = Resistances(target);
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_shared.m_itemType != type || !CanUse(item) || IsRanged(item))
				{
					continue;
				}
				float damage = Damage(item, resistances);
				if (best == null || damage > bestDamage)
				{
					best = item;
					bestDamage = damage;
				}
			}
			return(best);
		}

		/// <summary>
		/// Stops meeting a deathsquito's dive - lowering the shield it held up against one and picking its weapon for
		/// the fight in front of it again
		/// </summary>
		private void EndDiveDefense()
		{
			bool had = (diver != null);
			diver = null;
			counterUntil = -1f;
			diverWasStinging = false;
			if (guarding)
			{
				guarding = false;
				StopBlocking();
			}
			if (had)
			{
				EquipWeapon();
			}
		}
	}
}
