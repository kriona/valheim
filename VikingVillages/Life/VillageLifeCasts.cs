using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How a PC viking who's a mage chooses between its attack staff and its knife - sparing the village's worn pieces
	/// (see CastRules), and keeping out of its enemies' reach with its knife out while others fight them
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far from where a clusterbomb hits its bomblets land, in meters - they fly off at 20 to 40 meters a second,
		/// and drag and gravity bring nearly all of them down within this
		/// </summary>
		private const float BombletReach = 6f;

		/// <summary>
		/// How often a mage fighting with its knife looks at whether it has a shot again, in seconds
		/// </summary>
		private const float CastLookInterval = 1f;

		/// <summary>
		/// What the shot last tried would do to the village's pieces, always None for anyone but a mage or an Elsa
		/// (see TryArrows)
		/// </summary>
		private CastHarm castHarm;

		/// <summary>
		/// The enemy the mage holds its casts back at, fighting it with its knife, and when it next looks for a shot, in
		/// Time.time seconds
		/// </summary>
		private Character castHeldAt;
		private float nextCastLook;

		/// <summary>
		/// When a mage keeping out of its enemies' reach next picks its weapon again, in Time.time seconds
		/// </summary>
		private float nextWaryPick;

		/// <summary>
		/// Whether the mage's cast at a point spared the village's worn pieces when it last looked, and when it looks
		/// again, in Time.time seconds (see MayCastAt)
		/// </summary>
		private bool aimSpares = true;
		private float nextAimLook;

		/// <summary>
		/// What's found within a cast's reach of where it hits
		/// </summary>
		private static readonly Collider[] castHits = new Collider[256];

		/// <summary>
		/// Checks whether the viking is a mage holding its casts back at an enemy, so it fights it with its knife until a
		/// shot opens up (see UpdateHeldCast)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True while it is</returns>
		public bool HoldsCast(Character enemy)
		{
			return(enemy != null && enemy == castHeldAt);
		}

		/// <summary>
		/// Notes in castHarm the village's pieces a tried cast would damage
		/// </summary>
		/// <param name="at">Where it hits</param>
		/// <param name="part">What it hits, or null</param>
		/// <param name="reach">How far from there it does damage, in meters, or 0 when it only hurts what it hits</param>
		/// <param name="damage">The damage it does</param>
		private void NoteStruck(Vector3 at, Collider part, float reach, HitData.DamageTypes damage)
		{
			if (reach <= 0f)
			{
				NotePiece(part, damage);
				return;
			}
			int count = Physics.OverlapSphereNonAlloc(at, reach, castHits, ShotMask(), QueryTriggerInteraction.UseGlobal);
			for (int i = 0; i < count && castHarm != CastHarm.Worn; i++)
			{
				NotePiece(castHits[i], damage);
			}
		}

		/// <summary>
		/// Checks whether the viking may cast at a point that isn't an enemy, like a bird, a nest or a wild beehive -
		/// always for anyone but a mage, and for a mage while its cast would hit no worn piece of the village (see
		/// CastRules.MayCast), looked at every ShotCheckInterval seconds
		/// </summary>
		/// <param name="aim">The point it looks at to cast there (see BirdAim)</param>
		/// <returns>True when it may</returns>
		private bool MayCastAt(Vector3 aim)
		{
			if (!VikingItems.IsAttackStaff(humanoid.GetCurrentWeapon()))
			{
				return(true);
			}
			if (Time.time >= nextAimLook)
			{
				nextAimLook = Time.time + ShotCheckInterval;
				aimSpares = true;
				if (ReadShot(humanoid.GetCurrentWeapon(), out ShotSetup setup) && setup.Spares)
				{
					Vector3 start = ShotStart(transform.position, aim, setup);
					// The game casts from the staff, but the way the eyes look
					TryArrows(start, aim - humanoid.m_eye.position, setup, null, Vector3.zero, false, out float _, out WeakSpot _);
					aimSpares = CastRules.MayCast(castHarm, false);
				}
			}
			return(aimSpares);
		}

		/// <summary>
		/// Checks whether hurting an enemy could save the viking's life - it's badly hurt, so the next hit could bring it
		/// down (see BadlyHurtLine), and the enemy is after it, or is a player it's fighting. It then attacks the
		/// enemy whatever that does to the village's pieces (see CastRules.MayCast) and a city's trees and bushes (see
		/// AimSwing, UpdateTreeStep and SpinCuts)
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when it could</returns>
		private bool FightsForLife(Character enemy)
		{
			// Whether an NPC viking is badly hurt isn't weighed up, so it goes by the line alone
			if (enemy == null || !(BadlyHurt() || humanoid.GetHealthPercentage() < badlyHurtLine))
			{
				return(false);
			}
			BaseAI enemyAI = enemy.GetBaseAI();
			return(enemyAI == null || enemyAI.GetTargetCreature() == humanoid);
		}

		/// <summary>
		/// Checks whether an Elsa may cast Nova where she stands, sparing the village's worn pieces around her (see
		/// CastRules.MayCast) unless it hurts an enemy she fights for her life (see FightsForLife)
		/// </summary>
		/// <returns>True when she may</returns>
		private bool MayCastNova()
		{
			if (!IceSpells.FullDamage(IceSpells.Spell.Nova, out HitData.DamageTypes damage))
			{
				return(true);
			}
			castHarm = CastHarm.None;
			NoteStruck(transform.position, null, IceSpells.NovaReach(), damage);
			return(CastRules.MayCast(castHarm, false) || FrostHurts(IceSpells.NovaReach()).Exists(FightsForLife));
		}

		/// <summary>
		/// Notes in castHarm a piece a tried cast would damage, when it's a village's (see VillagePieceHits.VillageOf)
		/// </summary>
		/// <param name="part">The part of it the cast reaches, or of anything else, or null</param>
		/// <param name="damage">The damage the cast does</param>
		private void NotePiece(Collider part, HitData.DamageTypes damage)
		{
			GameObject struck = ((part != null) ? Projectile.FindHitObject(part) : null);
			if (struck == null || !struck.TryGetComponent(out WearNTear piece))
			{
				return;
			}
			CastHarm harm = CastRules.With(castHarm, piece.GetHealthPercentage());
			// Only a piece that makes it worse is worth finding the village of
			if (harm != castHarm && VillagePieceHits.Hurts(piece, damage) && VillagePieceHits.VillageOf(piece) != null)
			{
				castHarm = harm;
			}
		}

		/// <summary>
		/// Has a mage whose shot was just weighed and found wanting take its knife to the enemy until a shot opens up (see
		/// WantsKnife)
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <returns>True when it has drawn it</returns>
		private bool DrawsKnifeAt(Character target)
		{
			if (!WantsKnife(target, false))
			{
				return(false);
			}
			castHeldAt = target;
			nextCastLook = Time.time + CastLookInterval;
			viking.EquipWeapon();
			if (VikingCore.IsRanged(humanoid.GetCurrentWeapon()))
			{
				castHeldAt = null;
				return(false);
			}
			TestLog.Count("Fights", (CastRules.MayCast(castHarm, FightsForLife(target)) ? "mages drawing a knife with no clear shot" : "mages drawing a knife to spare a worn piece"));
			return(true);
		}

		/// <summary>
		/// Checks whether a mage fights an enemy with its knife rather than its staff for now, by its last weighed shot at
		/// it (see CastRules.TakesKnife) - never prey, an enemy it can't walk up to or keeps out of the reach of (see
		/// KeepsOutOfMelee), or any enemy while it hangs back badly hurt
		/// </summary>
		/// <param name="target">The enemy</param>
		/// <param name="clear">Whether enough of its shots would hit the enemy</param>
		/// <returns>True when it does</returns>
		private bool WantsKnife(Character target, bool clear)
		{
			bool forLife = FightsForLife(target);
			if (viking == null || !CastRules.TakesKnife(castHarm, clear, viking.CloseQuarters(target), forLife))
			{
				return(false);
			}
			if (target == hurtShot || MonsterThreat.IsRoot(target) || !FightsBack(target) || KeepsOutOfMelee(target))
			{
				return(false);
			}
			// An enemy just the other side of a wall is out of its knife's reach
			if (CastRules.MayCast(castHarm, forLife) && PieceAcross(transform.position, target.transform.position))
			{
				return(false);
			}
			return(ai.HavePath(target.transform.position));
		}

		/// <summary>
		/// Has a mage fighting with its knife look for a shot with its staff from where it stands, every CastLookInterval
		/// seconds, and take the staff up again once it has one
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		private void UpdateHeldCast(Character target)
		{
			if (castHeldAt == null || viking == null || humanoid.InAttack() || (target == castHeldAt && Time.time < nextCastLook))
			{
				return;
			}
			nextCastLook = Time.time + CastLookInterval;
			ItemDrop.ItemData staff = ((target != null && !target.IsDead()) ? viking.AttackStaff(target) : null);
			if (staff != null && ReadShot(staff, out ShotSetup setup) && Vector3.Distance(target.transform.position, transform.position) - target.GetRadius() <= VikingCore.RangedAttackRange)
			{
				bool clear = ShotRules.WorthShooting(ShotChance(transform.position, target, setup, false));
				if (WantsKnife(target, clear))
				{
					castHeldAt = target;
					return;
				}
			}
			castHeldAt = null;
			viking.EquipWeapon();
		}

		/// <summary>
		/// Keeps a mage with its knife out from being hit while others fight its enemy, since it has less health than they
		/// do - it backs away from any enemy after it, and otherwise works its way behind its enemy and strikes it there
		/// (see Flank). It strikes a staggering enemy from wherever it is, and with no one else in the fight it fights like
		/// anyone would
		/// </summary>
		/// <param name="dt">Seconds since the AI's last update</param>
		/// <param name="target">The enemy it fights</param>
		/// <returns>True while it keeps away or circles, so the AI's own update is skipped</returns>
		private bool UpdateWaryMage(float dt, Character target)
		{
			if (target == null || target.IsDead() || viking == null || humanoid.InAttack() || !FightsBack(target) || !viking.IsMageInMelee())
			{
				return(false);
			}
			Character pursuer = Pursuer();
			if (!OthersFight(pursuer ?? target))
			{
				return(false);
			}
			// Its AI picks its weapon, and keeping away skips the AI's update
			if (Time.time >= nextWaryPick)
			{
				nextWaryPick = Time.time + CastLookInterval;
				viking.EquipWeapon();
				if (!viking.IsMageInMelee())
				{
					return(false);
				}
			}
			if (pursuer != null)
			{
				if (pursuer == target && target.IsStaggering())
				{
					return(false);
				}
				mover = "keeping out of the reach of " + pursuer.GetHoverName();
				HangBack(dt, false);
				return(true);
			}
			return(!target.IsStaggering() && Flank(dt, target));
		}

		/// <summary>
		/// Checks whether anyone but the viking is fighting an enemy within AllyRange of it - a PC viking or a Dvergr after
		/// it, or anyone on the viking's side it's after
		/// </summary>
		/// <param name="enemy">The enemy</param>
		/// <returns>True when someone is</returns>
		private bool OthersFight(Character enemy)
		{
			BaseAI enemyAI = enemy.GetBaseAI();
			Character after = ((enemyAI != null) ? enemyAI.GetTargetCreature() : null);
			List<Character> near = crowdSearch;
			near.Clear();
			Character.GetCharactersInRange(enemy.transform.position, AllyRange, near);
			foreach (Character other in near)
			{
				if (other == null || other == humanoid || other == enemy || other.IsDead() || BaseAI.IsEnemy(humanoid, other))
				{
					continue;
				}
				BaseAI otherAI = other.GetBaseAI();
				bool fighter = (VikingCore.IsPCViking(other) || VikingCore.IsDvergrViking(other));
				if (other == after || (fighter && otherAI != null && otherAI.GetTargetCreature() == enemy))
				{
					return(true);
				}
			}
			return(false);
		}
	}
}
