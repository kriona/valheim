using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The AI of a viking who lives the way a player does - a PC or NPC viking - which lets its village life go first
	/// and calms it down once it has slept on being hurt by a player (see VikingCalm)
	/// </summary>
	internal abstract class PlayerLikeVikingAI : VikingAI
	{
		/// <summary>
		/// The viking's life in its village, found once VikingCore has added it
		/// </summary>
		private VillageLife life;

		/// <summary>
		/// Gets the viking's life in its village
		/// </summary>
		/// <returns>Its life, or null before it has one</returns>
		private VillageLife Life()
		{
			if (life == null)
			{
				life = GetComponent<VillageLife>();
			}
			return(life);
		}

		/// <summary>
		/// Updates the AI with the viking noted as the one lines are picked for (see VikingSpeech.Speaker), so an NPC
		/// viking only says what NPC vikings say
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>Whether the AI handled the update</returns>
		public override bool UpdateAI(float dt)
		{
			VikingSpeech.Speaker = m_character;
			try
			{
				return(base.UpdateAI(dt));
			}
			finally
			{
				VikingSpeech.Speaker = null;
				VikingSpeech.Listener = null;
			}
		}

		/// <summary>
		/// Keeps the viking's paths off the navmesh areas it avoids (see VikingCore.AvoidedAreas) and out of the water
		/// while it needs to be (see VikingCore.UpdatePathing), and lets them up and down ladders (see LadderLinks) and
		/// over the jumps it can make (see JumpLinks) - none while it's encumbered, when it walks around instead
		/// </summary>
		protected override void StartPathing()
		{
			NavmeshRoofs.StartAvoiding(viking.AvoidedAreas(), LadderLinks.AreaMask | (m_character.IsEncumbered() ? 0 : JumpLinks.AreaMask));
			viking.UpdatePathing();
		}

		/// <summary>
		/// Lets the navmesh areas the viking avoided back into the paths of the creatures that come after it
		/// </summary>
		protected override void StopPathing()
		{
			NavmeshRoofs.StopAvoiding();
		}

		/// <summary>
		/// Lets the viking's village life go first - keeping it off a village's roofs out of a fight and out of the water while
		/// it chases an enemy, and taking the update over while it walks back, gets off a roof or raises the alarm. On a
		/// client that doesn't own the viking, its village life lets go of what the viking was doing, which it notices
		/// here
		/// </summary>
		/// <param name="dt">Seconds since the last update</param>
		/// <returns>True to skip the game's update</returns>
		protected override bool TakeOver(float dt)
		{
			VillageLife own = Life();
			long start = PerfLog.Start();
			try
			{
				return(own != null && own.BeforeAI(dt));
			}
			finally
			{
				PerfLog.End(PerfLog.LifeGroup, "before the AI", start);
			}
		}

		/// <summary>
		/// Notes how the viking moved once its AI and its village life have both had their say, to tell when it's
		/// twitching, and calms it once its day is up
		/// </summary>
		protected override void AfterUpdate()
		{
			VillageLife own = Life();
			long start = PerfLog.Start();
			if (own != null)
			{
				own.AfterAI();
			}
			VikingCalm.Update(this);
			PerfLog.End(PerfLog.LifeGroup, "after the AI", start);
		}

		/// <summary>
		/// Restarts the viking's day until it calms down when a player hurt it. A blow from a village's training dummy it
		/// spars with is shrugged off - it doesn't take the dummy for an enemy or stop training (see VillageTraining).
		/// Drowning only costs it health - counted as an attack, it would have the viking run home across the water rather
		/// than make for the nearest ground (see VillageLife.UpdateTiredSwim) - and so do a refinery's sparks, so it gets its
		/// work there done (see ShrugsOffSparks)
		/// </summary>
		/// <param name="damage">How much it was hurt</param>
		/// <param name="attacker">Who hurt it, or null</param>
		public override void OnDamaged(float damage, Character attacker)
		{
			if (VillageTraining.IsDummy(attacker) || (attacker == null && ((m_character is LivingVikingBody swimmer && swimmer.Drowning()) || ShrugsOffSparks())))
			{
				return;
			}
			base.OnDamaged(damage, attacker);
			VikingCalm.OnHurt(this, attacker);
		}

		/// <summary>
		/// When the viking was last hurt by nobody inside a refinery's room, in Time.time seconds
		/// </summary>
		private float sparkedAt = float.NegativeInfinity;

		/// <summary>
		/// Checks whether the viking, just hurt by nobody, shrugs it off as a refinery's sparks or the poison they leave
		/// (see RefineryRoom.ShrugsOff)
		/// </summary>
		/// <returns>True when it does</returns>
		private bool ShrugsOffSparks()
		{
			bool inside = RefineryRooms.Inside(transform.position);
			if (inside)
			{
				sparkedAt = Time.time;
			}
			bool poisoned = (m_character.m_lastHit != null && m_character.m_lastHit.m_hitType == HitData.HitType.Poisoned);
			return(RefineryRoom.ShrugsOff(inside, poisoned, Time.time - sparkedAt, m_character.GetHealthPercentage()));
		}
	}
}
