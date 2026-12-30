using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC Dvergr mage casting its spells in a fight (see PCDvergrMage) - at the enemy it fights, or healing and
	/// strengthening those with it - each as often and from as far as the game's own mages cast it. It stands still facing
	/// whom it casts at until the spell is done
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between looks at which spell to cast, how long the mage turns to face whom it casts at before it gives
		/// up on the spell, and the longest a cast holds it still
		/// </summary>
		private const float MageCheckInterval = 0.25f;
		private const float MageTurnTime = 1.5f;
		private const float MageCastTime = 4f;

		/// <summary>
		/// The mage's own copies of its spells, once made, its kind, whether it's from past the Mistlands, and the least
		/// time between any two of its casts, in seconds
		/// </summary>
		private List<ItemDrop.ItemData> mageSpells;
		private int mageKind;
		private bool magePastMistlands;
		private float mageInterval;

		/// <summary>
		/// The spell it's turning to cast, at whom, and when it gives up on it, in Time.time seconds
		/// </summary>
		private ItemDrop.ItemData mageNext;
		private Character mageAt;
		private float mageGivesUpAt;

		/// <summary>
		/// The spell it's casting, when the cast ends at the latest, when it last cast one, and when it next looks for one
		/// to cast, in Time.time seconds
		/// </summary>
		private Attack mageCast;
		private float mageCastUntil;
		private float mageCastAt = float.MinValue;
		private float nextMageCheck;

		/// <summary>
		/// Casts a spell for the fight when the viking is a PC Dvergr mage - carrying on with one it's casting or turning
		/// to cast, or else every MageCheckInterval seconds picking one that's ready, in range and worth casting (see
		/// PCDvergrMage.PickSpell)
		/// </summary>
		/// <param name="target">The enemy it fights, or null</param>
		/// <returns>True while it casts or turns to, so the rest of the update is skipped</returns>
		private bool UpdateMageSpells(Character target)
		{
			if (!PCDvergrMage.Is(humanoid))
			{
				return(false);
			}
			if (CastingMageSpell())
			{
				mover = "casting " + mageCast.m_weapon.m_dropPrefab.name;
				FaceForSpell();
				return(true);
			}
			mageCast = null;
			if (target == null || target.IsDead() || !AbleToCast())
			{
				mageNext = null;
				return(false);
			}
			if (mageNext == null && !PickMageSpell(target))
			{
				return(false);
			}
			if (mageAt == null || mageAt.IsDead() || Time.time >= mageGivesUpAt)
			{
				mageNext = null;
				return(false);
			}
			mover = "turning to cast " + mageNext.m_dropPrefab.name;
			FaceForSpell();
			if (mageAt != humanoid && !ai.IsLookingAt(mageAt.transform.position, mageNext.m_shared.m_aiAttackMaxAngle, mageNext.m_shared.m_aiInvertAngleCheck))
			{
				return(true);
			}
			ItemDrop.ItemData spell = mageNext;
			mageNext = null;
			mageCast = PCDvergrMage.Cast(humanoid, spell);
			if (mageCast == null)
			{
				return(false);
			}
			mageCastAt = Time.time;
			mageCastUntil = Time.time + MageCastTime;
			ai.m_timeSinceAttacking = 0f;
			if (TestLog.On)
			{
				TestLog.Count("Spells cast by Dvergr mages", spell.m_dropPrefab.name);
				FightLog.Begin(humanoid, target);
			}
			if (TestLog.On || Player.m_debugMode)
			{
				Plugin.Log.LogInfo("Mage: " + LogName() + " casts " + spell.m_dropPrefab.name + " at " + ((mageAt == humanoid) ? "themselves" : TestLog.Name(mageAt)) + ", " + Vector3.Distance(mageAt.transform.position, transform.position).ToString("F1") + "m off");
			}
			return(true);
		}

		/// <summary>
		/// Checks whether the mage is still casting the spell it started
		/// </summary>
		/// <returns>True while it is</returns>
		private bool CastingMageSpell()
		{
			return(mageCast != null && !mageCast.IsDone() && humanoid.m_currentAttack == mageCast && Time.time < mageCastUntil);
		}

		/// <summary>
		/// Stands the mage still, facing whom it casts at
		/// </summary>
		private void FaceForSpell()
		{
			ai.StopMoving();
			if (mageAt != null && mageAt != humanoid)
			{
				ai.LookAt(mageAt.GetCenterPoint());
			}
		}

		/// <summary>
		/// Picks the spell the mage casts next and whom at, when it may cast one now
		/// </summary>
		/// <param name="target">The enemy it fights</param>
		/// <returns>True when it picked one</returns>
		private bool PickMageSpell(Character target)
		{
			if (Time.time < nextMageCheck || ZombieState.IsRising(target))
			{
				return(false);
			}
			nextMageCheck = Time.time + MageCheckInterval;
			LearnMageSpells();
			if (Time.time - mageCastAt < mageInterval)
			{
				return(false);
			}
			bool atCity = CityDvergr.AtCity(transform.position);
			bool sees = ai.CanSeeTarget(target);
			float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
			List<PCDvergrMage.Choice> choices = new List<PCDvergrMage.Choice>();
			List<ItemDrop.ItemData> usable = new List<ItemDrop.ItemData>();
			List<Character> at = new List<Character>();
			foreach (ItemDrop.ItemData spell in mageSpells)
			{
				Character aimedAt = MageSpellTarget(spell, target, distance, sees, atCity);
				if (aimedAt != null)
				{
					choices.Add(new PCDvergrMage.Choice { Prioritized = spell.m_shared.m_aiPrioritized });
					usable.Add(spell);
					at.Add(aimedAt);
				}
			}
			int picked = PCDvergrMage.PickSpell(choices, Random.value);
			if (picked < 0)
			{
				return(false);
			}
			mageNext = usable[picked];
			mageAt = at[picked];
			mageGivesUpAt = Time.time + MageTurnTime;
			return(true);
		}

		/// <summary>
		/// Finds whom the mage would cast a spell at now - the enemy it fights, one of its friends or one who's hurt, by
		/// the kind of spell
		/// </summary>
		/// <param name="spell">The spell</param>
		/// <param name="target">The enemy it fights</param>
		/// <param name="distance">How far off the enemy is, in meters</param>
		/// <param name="sees">Whether the mage sees the enemy</param>
		/// <param name="atCity">Whether the mage is at a city, where its Mistile chases an enemy over the walls (see
		/// CityDvergr)</param>
		/// <returns>Whom, or null when it can't cast it now</returns>
		private Character MageSpellTarget(ItemDrop.ItemData spell, Character target, float distance, bool sees, bool atCity)
		{
			ItemDrop.ItemData.SharedData shared = spell.m_shared;
			// The game's own check, which a clusterbomb by a city's farms and a spell wasted on the enemy fail too
			if (Time.time - spell.m_lastAttackTime < shared.m_aiAttackInterval || !ai.CanUseAttack(spell))
			{
				return(null);
			}
			if (shared.m_aiTargetType == ItemDrop.ItemData.AiTarget.FriendHurt)
			{
				return(ai.HaveHurtFriendInRange(shared.m_aiAttackRange));
			}
			if (shared.m_aiTargetType == ItemDrop.ItemData.AiTarget.Friend)
			{
				return(ai.HaveFriendInRange(shared.m_aiAttackRange));
			}
			float nearest = shared.m_aiAttackRangeMin;
			float farthest = shared.m_aiAttackRange;
			if (CityDvergr.IsAttack(spell, CityDvergr.MistileItem))
			{
				if (!PCDvergrMage.CastsMistile(mageKind, magePastMistlands, atCity))
				{
					return(null);
				}
				if (atCity)
				{
					nearest = CityDvergr.MistileMin;
					farthest = CityDvergr.MistileMax;
					sees = true;
				}
			}
			return((sees && distance >= nearest && distance <= farthest) ? target : null);
		}

		/// <summary>
		/// Makes the mage's spells the first time it looks for one to cast, and finds how often the game's mage of its kind
		/// casts
		/// </summary>
		private void LearnMageSpells()
		{
			if (mageSpells != null)
			{
				return;
			}
			ZDO zdo = nview.GetZDO();
			mageKind = PCDvergrMage.Of(zdo);
			magePastMistlands = PCDvergr.PastMistlands(zdo);
			mageSpells = PCDvergrMage.MakeSpells(mageKind, magePastMistlands);
			GameObject mage = ZNetScene.instance.GetPrefab(PCDvergrMage.GameMage(mageKind, magePastMistlands));
			MonsterAI mind = ((mage != null) ? mage.GetComponent<MonsterAI>() : null);
			mageInterval = ((mind != null) ? mind.m_minAttackInterval : 0f);
		}
	}
}
