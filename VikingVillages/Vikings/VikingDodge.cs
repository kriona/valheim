using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A living viking's dodging in a fight - it watches the enemies around it for an attack that would hurt it badly,
	/// judges when the hit lands and rolls just before it (see VikingRoll and DodgeRules). How often it tries and how
	/// well it judges go by its Dodge skill, and whether the roll works comes only from its timing. Training on a dummy,
	/// it practices on the dummy's blows, weak as they are (see DodgeRules.SparChance)
	/// </summary>
	internal class VikingDodge
	{
		/// <summary>
		/// How often a viking looks for attacks, in seconds, and how far off a shot at it and a blow can start, in meters -
		/// a blow's past its reach, for the step the attacker takes with it
		/// </summary>
		private const float LookInterval = 0.1f;
		private const float ShotRange = 30f;
		private const float Lunge = 1f;

		/// <summary>
		/// The share of its health below which a viking with no village life is badly hurt
		/// </summary>
		private const float HurtShare = 0.25f;

		/// <summary>
		/// How long after a roll starts it's clear whether the hit landed, in seconds
		/// </summary>
		private const float SettleTime = 1.2f;

		/// <summary>
		/// The test log's lists of how the attacks worth a roll went, by enemy and by the viking's Dodge skill
		/// </summary>
		private const string LogList = "Attacks on Vikings worth a roll, by enemy and how it went";
		private const string SkillLogList = "Attacks on Vikings worth a roll, by Dodge skill and how it went";

		/// <summary>
		/// The creatures attacking anyone now, looked up once for every viking, and when, in Time.time seconds
		/// </summary>
		private static readonly List<Humanoid> attackers = new List<Humanoid>();
		private static float attackersAt = -1f;

		/// <summary>
		/// Attacks being forgotten, kept to save making a list each time
		/// </summary>
		private static readonly List<Humanoid> over = new List<Humanoid>();

		/// <summary>
		/// An attack coming at the viking - whose it is, which, or null when another client runs the attacker, when the
		/// viking first saw it, in Time.time seconds, whether it has made up its mind about it, and how many blows it had
		/// landed by then (see AttackTimes.Blows) - and its attacker's prefab name, for the test log
		/// </summary>
		private class Coming
		{
			public Humanoid Attacker;
			public Attack Attack;
			public float SeenAt;
			public bool Weighed;
			public int Blows;
			public string Enemy;
		}

		private readonly LivingVikingBody body;
		private readonly Dictionary<Humanoid, Coming> seen = new Dictionary<Humanoid, Coming>();
		private float nextLook;

		/// <summary>
		/// The attack the viking is about to roll out of the way of, or null for none, and when it starts its roll and
		/// takes the hit to land, in Time.time seconds
		/// </summary>
		private Coming plan;
		private float rollAt;
		private float landsAt;

		/// <summary>
		/// For the test log, whose attack the viking last rolled for, or null once it's counted, when it rolled, in
		/// Time.time seconds, and whether a hit landed on it since (see FightLog.NoteRollHit)
		/// </summary>
		private string rolledFor;
		private float rolledAt;
		private bool hitSince;

		/// <summary>
		/// Follows the attacks on a viking
		/// </summary>
		/// <param name="body">The viking</param>
		public VikingDodge(LivingVikingBody body)
		{
			this.body = body;
		}

		/// <summary>
		/// Watches for attacks and rolls when it's time to, on the viking's owner
		/// </summary>
		public void Update()
		{
			if (!body.Dodges() || body.IsDead() || body.Core() == null)
			{
				return;
			}
			float now = Time.time;
			if (rolledFor != null && now - rolledAt >= SettleTime)
			{
				Count(rolledFor, (body.Roll.Evaded() ? "dodged" : (hitSince ? "rolled at the wrong moment and was hit" : "rolled, and nothing hit")));
				rolledFor = null;
			}
			if (plan != null)
			{
				TryRoll(now);
			}
			if (now >= nextLook)
			{
				nextLook = now + LookInterval;
				Look(now);
			}
		}

		/// <summary>
		/// Forgets the attacks while another client runs the viking
		/// </summary>
		public void Forget()
		{
			plan = null;
			rolledFor = null;
			seen.Clear();
		}

		/// <summary>
		/// Checks whether the viking holds back its next swing for a roll it's about to make (see DodgeRules.HoldsSwing)
		/// </summary>
		/// <param name="target">What it would swing at, or null</param>
		/// <returns>True while it does</returns>
		public bool HoldsSwing(Character target)
		{
			return(plan != null && DodgeRules.HoldsSwing(rollAt - Time.time, target != null && target.IsStaggering()));
		}

		/// <summary>
		/// When the viking was last too tired to roll out of the way of an enemy's attack, in Time.time seconds
		/// </summary>
		private float tiredAt = float.NegativeInfinity;

		/// <summary>
		/// Gets how long ago the viking was last too tired to roll out of the way of an enemy's attack
		/// </summary>
		/// <returns>The time, in seconds - infinite when it never was</returns>
		public float SinceTired()
		{
			return(Time.time - tiredAt);
		}

		/// <summary>
		/// Notes for the test log that a hit landed on the viking
		/// </summary>
		public void NoteHit()
		{
			hitSince = true;
		}

		/// <summary>
		/// Looks for new attacks on the viking and makes up its mind about each a look after it first saw it, by when it
		/// has raised its shield if it's going to - and again after each blow of an attack that lands several
		/// </summary>
		/// <param name="now">The time, in Time.time seconds</param>
		private void Look(float now)
		{
			List<Humanoid> attacking = Attacking(now);
			over.Clear();
			foreach (KeyValuePair<Humanoid, Coming> each in seen)
			{
				if (each.Key == null || !attacking.Contains(each.Key) || each.Key.m_currentAttack != each.Value.Attack)
				{
					over.Add(each.Key);
				}
			}
			foreach (Humanoid attacker in over)
			{
				seen.Remove(attacker);
			}
			foreach (Humanoid attacker in attacking)
			{
				if (attacker == null || attacker == body)
				{
					continue;
				}
				if (!seen.TryGetValue(attacker, out Coming coming))
				{
					if (InReach(attacker, attacker.m_currentAttack))
					{
						seen[attacker] = new Coming { Attacker = attacker, Attack = attacker.m_currentAttack, SeenAt = now, Enemy = Utils.GetPrefabName(attacker.gameObject) };
					}
				}
				else if (plan == null && !body.InDodge() && (!coming.Weighed || (AttackTimes.Blows(coming.Attack) > coming.Blows && InReach(attacker, coming.Attack))))
				{
					bool again = coming.Weighed;
					coming.Weighed = true;
					coming.Blows = AttackTimes.Blows(coming.Attack);
					Weigh(coming, now, again);
				}
			}
		}

		/// <summary>
		/// Lists the creatures attacking anyone now that a viking may roll out of the way of - not players or living vikings
		/// </summary>
		/// <param name="now">The time, in Time.time seconds</param>
		/// <returns>The creatures, as of LookInterval ago at most</returns>
		private static List<Humanoid> Attacking(float now)
		{
			if (attackersAt >= 0f && now >= attackersAt && now - attackersAt < LookInterval)
			{
				return(attackers);
			}
			attackersAt = now;
			attackers.Clear();
			foreach (Character character in Character.GetAllCharacters())
			{
				if (character is Humanoid armed && !(character is LivingVikingBody) && !character.IsPlayer() && !character.IsDead() && character.InAttack())
				{
					attackers.Add(armed);
				}
			}
			return(attackers);
		}

		/// <summary>
		/// Checks whether an attack is coming at the viking from an enemy, or the training dummy it spars with, from any
		/// side - a blow it's within reach of that's aimed at it or toward it, or a shot aimed at it
		/// </summary>
		/// <param name="attacker">The attacker</param>
		/// <param name="attack">Its attack, or null when another client runs it</param>
		/// <returns>True when it is</returns>
		private bool InReach(Humanoid attacker, Attack attack)
		{
			Vector3 toward = attacker.transform.position - body.transform.position;
			if (toward.sqrMagnitude > ShotRange * ShotRange || !(VillageTraining.IsDummy(attacker) ? SparsWith(attacker) : BaseAI.IsEnemy(body, attacker)))
			{
				return(false);
			}
			bool shot = (attack != null && MonsterThreat.IsShot(attack.m_attackType));
			float range = ShotRange;
			if (!shot)
			{
				float reach = ((attack != null) ? attack.m_attackRange + attack.m_attackRayWidth + attack.m_attackRayWidthCharExtra + attacker.GetRadius() : MonsterThreat.Reach(attacker));
				range = reach + body.GetRadius() + Lunge;
			}
			BaseAI ai = attacker.GetBaseAI();
			bool aimed = (ai != null && ai.GetTargetCreature() == body);
			bool around = (attack != null && attack.m_attackType == Attack.AttackType.Area);
			// Facing the attacker, since a roll gets clear of an attack from behind as well
			return(VikingCore.WatchesFor(toward, toward, attacker.transform.forward, range, shot, false, aimed || around));
		}

		/// <summary>
		/// Checks whether the viking is training on a dummy
		/// </summary>
		/// <param name="dummy">The dummy</param>
		/// <returns>True when it is</returns>
		private bool SparsWith(Character dummy)
		{
			return(body.TryGetComponent(out VillageLife life) && life.SparringPartner() == dummy);
		}

		/// <summary>
		/// Checks whether the viking has a shield in hand
		/// </summary>
		/// <returns>True when it does</returns>
		private bool HoldsShield()
		{
			return(body.m_leftItem != null && body.m_leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield);
		}

		/// <summary>
		/// Makes up the viking's mind about an attack - when it's worth a roll and the viking's skill has it try, or by
		/// DodgeRules.SparChance for a training dummy's, judges when the hit lands and plans the roll by it, while it has
		/// the stamina for one
		/// </summary>
		/// <param name="coming">The attack</param>
		/// <param name="now">The time, in Time.time seconds</param>
		/// <param name="again">Whether it weighed one of the attack's earlier blows, so there may be none left</param>
		private void Weigh(Coming coming, float now, bool again)
		{
			float until = AttackTimes.Until(coming.Attacker, coming.Attack, now - coming.SeenAt);
			if (again && until < 0f)
			{
				return;
			}
			ItemDrop.ItemData weapon = ((coming.Attack != null) ? coming.Attack.m_weapon : null);
			// A taunt has damage it never deals
			bool harmless = (coming.Attack != null && coming.Attack.m_attackType == Attack.AttackType.None);
			if (harmless || (weapon != null && (!weapon.m_shared.m_dodgeable || weapon.m_shared.m_aiTargetType != ItemDrop.ItemData.AiTarget.Enemy)))
			{
				return;
			}
			bool sparring = VillageTraining.IsDummy(coming.Attacker);
			if (!sparring && !DodgeRules.Worth(Taken(coming), body.GetHealth(), body.GetMaxHealth(), BadlyHurt()))
			{
				return;
			}
			string enemy = coming.Enemy;
			float level = Mathf.Max(0f, body.Core().SkillLevel(Skills.SkillType.Dodge));
			if (Random.value >= (sparring ? DodgeRules.SparChance(HoldsShield()) : DodgeRules.TryChance(level)))
			{
				Count(enemy, (sparring ? "left to block" : "didn't try, by Dodge skill"));
				return;
			}
			if (body.Stamina() < body.RollCost())
			{
				tiredAt = (sparring ? tiredAt : now);
				Count(enemy, "too tired to roll");
				return;
			}
			if (until < 0f)
			{
				Count(enemy, "saw it too late");
				return;
			}
			if (coming.Attack != null && MonsterThreat.IsShot(coming.Attack.m_attackType))
			{
				until += FlightTime(coming);
			}
			float misjudges = DodgeRules.Misjudges(level);
			plan = coming;
			landsAt = now + until + Random.Range(-misjudges, misjudges);
			rollAt = landsAt - DodgeRules.RollAhead;
		}

		/// <summary>
		/// Works out what an attack would take from the viking - through its shield when it's raising it against one from
		/// in front, its resistances and its armor
		/// </summary>
		/// <param name="coming">The attack</param>
		/// <returns>The health it would lose</returns>
		private float Taken(Coming coming)
		{
			float raw;
			ItemDrop.ItemData weapon = ((coming.Attack != null) ? coming.Attack.m_weapon : null);
			if (weapon == null || VikingCore.IsZombieViking(coming.Attacker))
			{
				raw = MonsterThreat.Hit(coming.Attacker);
			}
			else
			{
				HitData hit = new HitData();
				hit.m_damage = weapon.GetDamage();
				if (coming.Attack.m_ammoItem != null)
				{
					hit.m_damage.Add(coming.Attack.m_ammoItem.GetDamage());
				}
				hit.ApplyResistance(body.GetDamageModifiers(), out HitData.DamageModifier _);
				raw = MonsterThreat.SwingHit(hit.m_damage, coming.Attack.m_damageMultiplier) * MonsterThreat.LevelFactor(coming.Attacker.GetLevel());
			}
			VikingCore core = body.Core();
			bool front = (Vector3.Dot(coming.Attacker.transform.position - body.transform.position, body.transform.forward) > 0f);
			float blockPower = ((front && core.RaisesShield()) ? core.BlockPower() : 0f);
			return(DodgeRules.Taken(raw * Game.m_enemyDamageRate, blockPower, body.GetBodyArmor()));
		}

		/// <summary>
		/// Works out how long a shot takes to reach the viking once it's let loose
		/// </summary>
		/// <param name="coming">The attack</param>
		/// <returns>The time, in seconds</returns>
		private float FlightTime(Coming coming)
		{
			float speed = coming.Attack.m_projectileVel;
			ItemDrop.ItemData ammo = coming.Attack.m_ammoItem;
			if (ammo != null && ammo.m_shared.m_attack.m_attackProjectile != null)
			{
				speed += ammo.m_shared.m_attack.m_projectileVel;
			}
			return((speed > 0f) ? Vector3.Distance(coming.Attacker.transform.position, body.transform.position) / speed : 0f);
		}

		/// <summary>
		/// Checks whether the viking is badly hurt, the way its village life has it hang back and flee (see
		/// VillageLife.BadlyHurt), or by HurtShare without one
		/// </summary>
		/// <returns>True when it is</returns>
		private bool BadlyHurt()
		{
			return(body.TryGetComponent(out VillageLife life) ? life.BadlyHurt() : body.GetHealthPercentage() < HurtShare);
		}

		/// <summary>
		/// Rolls out of the way of the attack it planned to once it's time - a little late when a swing keeps it, but not
		/// once it takes the hit to have landed, and not when the attack has been called off or there's nowhere safe to
		/// roll
		/// </summary>
		/// <param name="now">The time, in Time.time seconds</param>
		private void TryRoll(float now)
		{
			if (now < rollAt)
			{
				return;
			}
			Humanoid attacker = plan.Attacker;
			string enemy = plan.Enemy;
			string calledOff = CalledOff(attacker);
			if (calledOff != null)
			{
				Count(enemy, "didn't need to roll", calledOff);
				plan = null;
				return;
			}
			string why = body.Roll.WhyNot();
			if (why != null)
			{
				if (now > landsAt)
				{
					Count(enemy, "couldn't roll", why);
					plan = null;
				}
				return;
			}
			plan = null;
			bool away = (!VillageTraining.IsDummy(attacker) && (BadlyHurt() || VikingCore.IsRanged(body.GetCurrentWeapon())));
			Vector3[] ways = DodgeRules.Ways(attacker.transform.position - body.transform.position, away, Random.value < 0.5f);
			if (!RollGround.Find(body, ways, out Vector3 heading, out why))
			{
				Count(enemy, "nowhere safe to roll", why);
				return;
			}
			if (body.Roll.Start(heading))
			{
				rolledFor = enemy;
				rolledAt = now;
				hitSince = false;
			}
		}

		/// <summary>
		/// Checks whether the attack the viking planned a roll for won't reach it - a shot already on its way still does
		/// whatever happens to the one who shot it, as long as they live
		/// </summary>
		/// <param name="attacker">Whose attack it is, or null when they're gone</param>
		/// <returns>Why it won't, or null when it will</returns>
		private string CalledOff(Humanoid attacker)
		{
			if (attacker == null || attacker.IsDead())
			{
				return("the enemy died");
			}
			if (plan.Attack != null && MonsterThreat.IsShot(plan.Attack.m_attackType))
			{
				return(null);
			}
			if (attacker.IsStaggering())
			{
				return("the enemy staggered");
			}
			return(InReach(attacker, plan.Attack) ? null : "out of its reach");
		}

		/// <summary>
		/// Counts how an attack worth a roll went, for the test log - by enemy, and by the viking's Dodge skill with
		/// training apart from fights
		/// </summary>
		/// <param name="enemy">Whose attack it was</param>
		/// <param name="how">How it went</param>
		/// <param name="why">Why, which only the list by enemy says, or null when there's nothing to add</param>
		private void Count(string enemy, string how, string why = null)
		{
			if (!TestLog.On)
			{
				return;
			}
			TestLog.Count(LogList, enemy + " - " + how + ((why != null) ? " - " + why : ""));
			string against = ((enemy == VillageTraining.DummyPrefab) ? "training" : "enemies");
			TestLog.Count(SkillLogList, against + ", " + DodgeRules.LevelBand("Dodge", body.Core().SkillLevel(Skills.SkillType.Dodge)) + " - " + how);
		}
	}
}
