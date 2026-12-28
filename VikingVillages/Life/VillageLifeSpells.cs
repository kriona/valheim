using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A viking named Elsa casting the Dvergr ice mage's spells in a fight (see IceSpells) - a PC viking casting Icebolt
	/// at an enemy at a distance and Nova when enemies crowd her, between swings of her weapon, and an NPC viking
	/// casting Icebolt as she runs for shelter, while no enemy is close - with her hands empty while she casts
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between looks at whether to cast while she fights
		/// </summary>
		private const float CastCheckInterval = 0.25f;

		/// <summary>
		/// The spell she's casting and at whom, when it's let go and when the cast ends, in Time.time seconds, and
		/// whether it has been let go yet
		/// </summary>
		private IceSpells.Spell castSpell;
		private Character castTarget;
		private float castFireAt;
		private float castEndsAt = float.MinValue;
		private bool castFired;

		/// <summary>
		/// Whether her hands are empty for the cast, until it ends (see EndIceCast)
		/// </summary>
		private bool castHandsFree;

		/// <summary>
		/// When she may cast Icebolt and Nova again, and next looks at whether to cast, in Time.time seconds
		/// </summary>
		private float boltReadyAt;
		private float novaReadyAt;
		private float nextCastCheck;

		/// <summary>
		/// Casts whichever spells the viking has for a fight, in its village or away from any - an Elsa's (see
		/// UpdateIceSpells), a PC Dvergr mage's (see UpdateMageSpells) or a mage's shield (see UpdateWard)
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		/// <returns>True while it casts, so the rest of the update is skipped</returns>
		private bool UpdateSpells(Character target)
		{
			return(UpdateIceSpells(target) || UpdateMageSpells(target) || UpdateWard(target));
		}

		/// <summary>
		/// Checks whether the viking is in the middle of casting a spell it has started, any of those UpdateSpells casts
		/// </summary>
		/// <returns>True while it is</returns>
		private bool MidCast()
		{
			return(Time.time < castEndsAt || CastingMageSpell() || wardCast != null);
		}

		/// <summary>
		/// Casts a spell for the fight when she's an Elsa - carrying on with one she's casting, standing still facing
		/// her enemy until it's done, or else every CastCheckInterval seconds starting Nova, for a PC viking with enemies
		/// crowding her (see IceSpellRules.WantsNova), or Icebolt at the enemy she fights, at the right distance (see
		/// IceSpellRules.BoltDistance) with a clear line to it (see BoltClear) - for an NPC viking only while no enemy is
		/// close (see IceSpellRules.TooClose)
		/// </summary>
		/// <param name="target">The enemy she fights or runs from, or null</param>
		/// <returns>True while she casts, so the rest of the update is skipped</returns>
		private bool UpdateIceSpells(Character target)
		{
			if (Time.time < castEndsAt)
			{
				HoldCast();
				return(true);
			}
			if (target == null || target.IsDead() || Time.time < nextCastCheck || !body.CastsIce())
			{
				return(false);
			}
			nextCastCheck = Time.time + CastCheckInterval;
			if (!AbleToCast())
			{
				return(false);
			}
			bool peaceful = Peaceful();
			if (!peaceful && Time.time >= novaReadyAt && IceSpells.Has(IceSpells.Spell.Nova) && IceSpellRules.WantsNova(EnemiesFrostHurts(IceSpells.NovaReach())) && MayCastNova())
			{
				StartCast(IceSpells.Spell.Nova, target, peaceful);
				return(true);
			}
			if (Time.time >= boltReadyAt && IceSpells.Has(IceSpells.Spell.Bolt) && BoltWorthCasting(target, peaceful))
			{
				StartCast(IceSpells.Spell.Bolt, target, peaceful);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Checks whether she can cast now - not dead, mid-swing, staggering, swimming, sitting, asleep or still getting
		/// up as a zombie
		/// </summary>
		/// <returns>True when she can</returns>
		private bool AbleToCast()
		{
			return(!humanoid.IsDead() && !humanoid.InAttack() && !humanoid.IsStaggering() && !humanoid.IsSwimming() && !humanoid.IsAttached() && !VikingSpeech.Asleep(humanoid) && !ZombieState.IsRising(humanoid));
		}

		/// <summary>
		/// Checks whether Icebolt is worth casting at an enemy - frost hurts it (see IceSpellRules.Hurts), it isn't a
		/// zombie still getting up, it's at the right distance, no enemy is too close for an NPC viking, and the bolt
		/// would hit it (see BoltClear)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="peaceful">True for an NPC viking</param>
		/// <returns>True when it is</returns>
		private bool BoltWorthCasting(Character target, bool peaceful)
		{
			if (!IceSpellRules.Hurts(target.GetDamageModifiers().GetModifier(HitData.DamageType.Frost)) || ZombieState.IsRising(target))
			{
				return(false);
			}
			if (!IceSpellRules.BoltDistance(Vector3.Distance(transform.position, target.transform.position), peaceful))
			{
				return(false);
			}
			if (peaceful && IceSpellRules.TooClose(NearestEnemyDistance(IceSpellRules.CloseRange)))
			{
				return(false);
			}
			return(BoltClear(target));
		}

		/// <summary>
		/// Checks whether Icebolt would hit an enemy from where she stands, flying it through the world the way an
		/// archer flies an arrow before shooting (see ArrowHits) - aimed as she'd aim it (see BoltAim), with no spread,
		/// since the spell flies true - and, when she's a mage, would hit no worn piece of the village (see
		/// CastRules.MayCast)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it would</returns>
		private bool BoltClear(Character target)
		{
			if (!ReadBolt(out ShotSetup setup))
			{
				return(false);
			}
			Vector3 start = IceSpells.Start(transform, target.GetCenterPoint());
			Vector3 aim = BoltAim(start, target, setup);
			castHarm = CastHarm.None;
			return(ArrowHits(start, aim, setup, target) && CastRules.MayCast(castHarm));
		}

		/// <summary>
		/// Works out which way she lets Icebolt go at an enemy - at its weak spot when that's better (see PicksWeakSpot),
		/// or its middle
		/// </summary>
		/// <param name="start">Where it's let go from</param>
		/// <param name="target">The enemy</param>
		/// <param name="setup">How it flies</param>
		/// <returns>The direction, of unit length</returns>
		private Vector3 BoltAim(Vector3 start, Character target, ShotSetup setup)
		{
			Vector3 aim = IceSpells.Aim(start, target.GetCenterPoint(), setup.Speed, setup.Gravity);
			if (HasWeakSpots(target))
			{
				TryArrows(start, aim, setup, target, Vector3.zero, false, out float damage, out WeakSpot _);
				if (PicksWeakSpot(start, target, setup, Vector3.zero, damage, out Vector3 toward, out float _))
				{
					return(toward.normalized);
				}
			}
			return(aim);
		}

		/// <summary>
		/// Reads how Icebolt flies, with no spread
		/// </summary>
		/// <param name="setup">Set to how it flies</param>
		/// <returns>False when the bolt can't be found</returns>
		private bool ReadBolt(out ShotSetup setup)
		{
			setup = new ShotSetup();
			Projectile projectile = IceSpells.BoltProjectile(out float speed);
			if (projectile == null || !IceSpells.FullDamage(IceSpells.Spell.Bolt, out setup.Damage))
			{
				return(false);
			}
			setup.Burst = projectile.m_aoe;
			setup.Spares = (viking != null && viking.IsMage());
			setup.Reach = projectile.m_aoe;
			setup.Speed = speed;
			setup.Gravity = projectile.m_gravity;
			setup.Drag = projectile.m_drag;
			setup.Radius = projectile.m_rayRadius;
			setup.Life = ((projectile.m_ttl > 0f) ? projectile.m_ttl : ShotRules.MaxSteps * ShotRules.StepTime);
			return(true);
		}

		/// <summary>
		/// Counts the enemies within a reach of her that frost hurts, leaving out zombies still getting up
		/// </summary>
		/// <param name="reach">How far from her, in meters</param>
		/// <returns>How many</returns>
		private int EnemiesFrostHurts(float reach)
		{
			List<Character> nearby = new List<Character>();
			Character.GetCharactersInRange(transform.position, reach, nearby);
			int count = 0;
			foreach (Character other in nearby)
			{
				if (other != humanoid && !other.IsDead() && BaseAI.IsEnemy(humanoid, other) && !ZombieState.IsRising(other) && IceSpellRules.Hurts(other.GetDamageModifiers().GetModifier(HitData.DamageType.Frost)))
				{
					count++;
				}
			}
			return(count);
		}

		/// <summary>
		/// Finds how far off the nearest enemy within a reach of her is
		/// </summary>
		/// <param name="reach">How far from her to look, in meters</param>
		/// <returns>The distance, in meters, or float.MaxValue with none in reach</returns>
		private float NearestEnemyDistance(float reach)
		{
			List<Character> nearby = new List<Character>();
			Character.GetCharactersInRange(transform.position, reach, nearby);
			float nearest = float.MaxValue;
			foreach (Character other in nearby)
			{
				if (other != humanoid && !other.IsDead() && BaseAI.IsEnemy(humanoid, other))
				{
					nearest = Mathf.Min(nearest, Vector3.Distance(transform.position, other.transform.position));
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Puts her weapon and shield back in her hands once the cast she emptied them for is over, whatever she's doing
		/// by then - her village life calls it before every update
		/// </summary>
		private void EndIceCast()
		{
			if (castHandsFree && Time.time >= castEndsAt)
			{
				castHandsFree = false;
				body.FreeHands(false);
			}
		}

		/// <summary>
		/// Starts casting a spell - standing still facing the enemy with her weapon and shield on her back (see
		/// LivingVikingBody.FreeHands), playing the cast, starting the spell's cooldown, and holding her weapon's next
		/// attack until a moment after the cast (see IceSpellRules.RestedAttackTime)
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <param name="target">The enemy</param>
		/// <param name="peaceful">True for an NPC viking</param>
		private void StartCast(IceSpells.Spell spell, Character target, bool peaceful)
		{
			bool isBolt = (spell == IceSpells.Spell.Bolt);
			castSpell = spell;
			castTarget = target;
			castFired = false;
			castFireAt = Time.time + (isBolt ? IceSpellRules.BoltFireTime : IceSpellRules.NovaFireTime);
			castEndsAt = Time.time + (isBolt ? IceSpellRules.BoltCastTime : IceSpellRules.NovaCastTime);
			if (isBolt)
			{
				boltReadyAt = Time.time + (peaceful ? IceSpellRules.PeacefulBoltCooldown : IceSpellRules.BoltCooldown);
			}
			else
			{
				novaReadyAt = Time.time + IceSpellRules.NovaCooldown;
			}
			ItemDrop.ItemData held = humanoid.GetCurrentWeapon();
			if (held != null)
			{
				held.m_lastAttackTime = IceSpellRules.RestedAttackTime(held.m_lastAttackTime, castEndsAt, held.m_shared.m_aiAttackInterval);
			}
			castHandsFree = true;
			body.FreeHands(true);
			ai.StopMoving();
			ai.LookAt(target.GetCenterPoint());
			IceSpells.Begin(humanoid, spell);
		}

		/// <summary>
		/// Carries on with the spell she's casting - standing still facing her enemy, and letting the spell go once it's
		/// time, Icebolt only while the enemy is still there
		/// </summary>
		private void HoldCast()
		{
			mover = "casting " + IceSpells.Name(castSpell);
			ai.StopMoving();
			bool targetThere = (castTarget != null && !castTarget.IsDead());
			if (targetThere)
			{
				ai.LookAt(castTarget.GetCenterPoint());
			}
			if (castFired || Time.time < castFireAt)
			{
				return;
			}
			castFired = true;
			float frost = 0f;
			if (castSpell == IceSpells.Spell.Nova)
			{
				frost = IceSpells.CastNova(humanoid);
			}
			else if (targetThere && ReadBolt(out ShotSetup setup))
			{
				Vector3 start = IceSpells.HandStart(humanoid, castTarget.GetCenterPoint());
				frost = IceSpells.CastBolt(humanoid, start, BoltAim(start, castTarget, setup));
			}
			if (frost > 0f)
			{
				Plugin.Log.LogInfo("Ice: " + LogName() + " casts " + IceSpells.Name(castSpell) + ((castSpell == IceSpells.Spell.Bolt) ? " at " + TestLog.Name(castTarget) : "") + " for " + frost.ToString("F0") + " frost, at " + IceSpells.DamageScale(humanoid).ToString("F2") + " of the ice mage's - " + LogDoing());
			}
		}
	}
}
