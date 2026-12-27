using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A PC viking's body - a viking of a village who lives the way a player does and fights for it, built on the body
	/// every such viking shares (see PlayerLikeVikingBody)
	/// </summary>
	internal class PCVikingBody : PlayerLikeVikingBody
	{
		/// <summary>
		/// Has a mage wait StaffInterval seconds from one cast of its staff to the next, whatever it casts at, and holds a
		/// staff that casts for as long as a player holds the button to StaffBursts shards a cast
		/// </summary>
		/// <param name="target">What it attacks, or null</param>
		/// <param name="secondaryAttack">Whether it's the weapon's secondary attack</param>
		/// <returns>Whether the attack started</returns>
		public override bool StartAttack(Character target, bool secondaryAttack)
		{
			ItemDrop.ItemData weapon = GetCurrentWeapon();
			bool casts = VikingItems.IsAttackStaff(weapon);
			if (casts && weapon.m_lastAttackTime > 0f && Time.time - weapon.m_lastAttackTime < VikingCore.StaffInterval)
			{
				return(false);
			}
			if (!base.StartAttack(target, secondaryAttack))
			{
				return(false);
			}
			if (casts && m_currentAttack != null && m_currentAttack.m_loopingAttack)
			{
				m_currentAttack.m_projectileBursts = Mathf.Min(m_currentAttack.m_projectileBursts, VikingCore.StaffBursts);
			}
			return(true);
		}

		/// <summary>
		/// Ends a mage's cast that loops once it has loosed its shards, since only a player's released button does in the
		/// game
		/// </summary>
		/// <param name="fixedDeltaTime">Seconds since the last physics update</param>
		public override void CustomFixedUpdate(float fixedDeltaTime)
		{
			base.CustomFixedUpdate(fixedDeltaTime);
			Attack cast = m_currentAttack;
			if (cast != null && cast.m_loopingAttack && !cast.IsDone() && VikingItems.IsAttackStaff(cast.m_weapon) && cast.m_projectileBurstsFired >= cast.m_projectileBursts)
			{
				cast.Stop();
			}
		}
	}
}
