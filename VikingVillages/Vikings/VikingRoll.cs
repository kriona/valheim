using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A living viking's roll, the way a player dodges (see Player.UpdateDodge) - for the stamina it takes, the same
	/// animation carries the viking out of the way, and nothing that can be dodged hits it until the animation says so,
	/// about halfway through
	/// </summary>
	internal class VikingRoll
	{
		/// <summary>
		/// The animator's trigger for the roll, and the tag its state carries while it plays
		/// </summary>
		private const string Trigger = "dodge";
		private static readonly int tag = ZSyncAnimation.GetHash(Trigger);

		/// <summary>
		/// The RPC telling the viking's owner that a roll carried it clear of a hit, sent by whoever runs the attacker
		/// </summary>
		private const string EvadedRpc = "VV_RollEvaded";

		/// <summary>
		/// The longest a roll and its protection last, in seconds, should its animation never play or end - past the 0.88
		/// seconds and 0.41 seconds they take
		/// </summary>
		private const float RollMost = 1.5f;
		private const float SafeMost = 0.6f;

		/// <summary>
		/// The noise a roll makes, as far as it carries, in meters, and what it raises the Dodge skill by, and the first
		/// hit it carries the viking clear of, the same as a player's (see Player.Dodge and Player.RPC_HitWhileDodging)
		/// </summary>
		private const float Noise = 5f;
		private const float RollSkill = 0.1f;
		private const float EvadeSkill = 1f;

		private readonly LivingVikingBody body;

		/// <summary>
		/// Whether the viking is rolling, whether nothing can hit it yet, when the roll started, in Time.time seconds, and
		/// whether it has carried the viking clear of a hit yet
		/// </summary>
		private bool rolling;
		private bool safe;
		private float startedAt;
		private bool evaded;

		/// <summary>
		/// Whether the viking's ZDO is known to say what safe does, which it isn't once another client has run the viking
		/// </summary>
		private bool savedKnown;

		/// <summary>
		/// Follows a viking's rolls, listening for the hits they carry it clear of
		/// </summary>
		/// <param name="body">The viking</param>
		public VikingRoll(LivingVikingBody body)
		{
			this.body = body;
			if (body.m_nview != null && body.m_nview.GetZDO() != null)
			{
				body.m_nview.Register(EvadedRpc, RPC_Evaded);
			}
		}

		/// <summary>
		/// Checks whether the viking is rolling, on its owner
		/// </summary>
		/// <returns>True while it is</returns>
		public bool Rolling()
		{
			return(rolling);
		}

		/// <summary>
		/// Checks whether the viking's last roll carried it clear of a hit, on its owner
		/// </summary>
		/// <returns>True when it did</returns>
		public bool Evaded()
		{
			return(evaded);
		}

		/// <summary>
		/// Checks whether the viking's roll keeps it from being hit now - from its ZDO on a client that doesn't run it
		/// </summary>
		/// <returns>True while it does</returns>
		public bool Safe()
		{
			if (body.m_nview == null || !body.m_nview.IsValid())
			{
				return(false);
			}
			return(body.m_nview.IsOwner() ? safe : body.m_nview.GetZDO().GetBool(ZDOVars.s_dodgeinv));
		}

		/// <summary>
		/// Says why the viking can't roll now - for the reasons a player can't, or because it's sitting or lying down
		/// </summary>
		/// <returns>Why, in a few words, or null when it can</returns>
		public string WhyNot()
		{
			if (body.m_nview == null || !body.m_nview.IsValid() || !body.m_nview.IsOwner() || body.IsDead())
			{
				return("not run by this game");
			}
			if (rolling)
			{
				return("rolling already");
			}
			if (body.InAttack())
			{
				return("in the middle of a swing");
			}
			if (body.IsStaggering())
			{
				return("staggering");
			}
			if (body.IsAttached())
			{
				return("sitting or lying down");
			}
			if (body.IsSwimming() || !body.IsOnGround())
			{
				return("off the ground");
			}
			if (body.IsEncumbered())
			{
				return("carrying too much");
			}
			return((body.Stamina() < body.RollCost()) ? "too tired" : null);
		}

		/// <summary>
		/// Has the viking roll, when it can (see WhyNot), whether or not the way is clear (see RollGround)
		/// </summary>
		/// <param name="direction">The way it rolls</param>
		/// <returns>True when it does</returns>
		public bool Start(Vector3 direction)
		{
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.01f || WhyNot() != null)
			{
				return(false);
			}
			rolling = true;
			safe = true;
			evaded = false;
			startedAt = Time.time;
			body.transform.rotation = Quaternion.LookRotation(direction.normalized);
			body.m_body.rotation = body.transform.rotation;
			body.m_zanim.SetTrigger(Trigger);
			body.AddNoise(Noise);
			body.SpendRoll();
			body.RaiseSkill(Skills.SkillType.Dodge, RollSkill);
			Save();
			Player player = VikingAdrenaline.Source();
			if (player != null)
			{
				player.m_dodgeEffects.Create(body.transform.position, Quaternion.identity, body.transform, 1f, -1, body.GetZDOID());
			}
			return(true);
		}

		/// <summary>
		/// Ends the roll once its animation has, and keeps the viking's AI from walking it off the way it rolls, on its
		/// owner
		/// </summary>
		public void Update()
		{
			if (rolling)
			{
				float passed = Time.time - startedAt;
				bool playing = (body.m_animator.GetBool(tag) || body.GetNextOrCurrentAnimHash() == tag);
				// A trigger just set isn't always seen in the update it was set in
				if ((!playing && passed > Time.fixedDeltaTime * 2f) || passed > RollMost || body.IsDead())
				{
					body.m_animator.ResetTrigger(Trigger);
					rolling = false;
					safe = false;
				}
				else
				{
					safe = (safe && passed <= SafeMost);
					body.m_moveDir = Vector3.zero;
				}
			}
			Save();
		}

		/// <summary>
		/// Lets go of the roll while another client runs the viking
		/// </summary>
		public void Forget()
		{
			rolling = false;
			safe = false;
			savedKnown = false;
		}

		/// <summary>
		/// Lets hits land on the viking again, as its animation says to
		/// </summary>
		public void EndSafety()
		{
			safe = false;
		}

		/// <summary>
		/// Writes whether the viking can be hit to its ZDO when it changes, for the clients that run its enemies
		/// </summary>
		private void Save()
		{
			ZDO zdo = body.m_nview.GetZDO();
			if (!savedKnown)
			{
				savedKnown = true;
				savedSafe = zdo.GetBool(ZDOVars.s_dodgeinv);
			}
			if (savedSafe != safe)
			{
				savedSafe = safe;
				zdo.Set(ZDOVars.s_dodgeinv, safe);
			}
		}

		/// <summary>
		/// What the viking's ZDO says safe is
		/// </summary>
		private bool savedSafe;

		/// <summary>
		/// Tells the viking's owner that its roll carried it clear of a hit
		/// </summary>
		public void NoteEvaded()
		{
			if (body.m_nview != null && body.m_nview.IsValid())
			{
				body.m_nview.InvokeRPC(EvadedRpc);
			}
		}

		/// <summary>
		/// Rewards the viking for the first hit a roll carries it clear of the way the game does a player (see
		/// Player.RPC_HitWhileDodging) - with part of the roll's stamina back, adrenaline and Dodge skill
		/// </summary>
		/// <param name="sender">The peer that ran the attack</param>
		private void RPC_Evaded(long sender)
		{
			if (!body.m_nview.IsOwner() || !rolling || evaded)
			{
				return;
			}
			evaded = true;
			body.RaiseSkill(Skills.SkillType.Dodge, EvadeSkill);
			Player player = VikingAdrenaline.Source();
			if (player == null)
			{
				return;
			}
			player.m_perfectDodgeEffects.Create(body.transform.position, Quaternion.identity, body.transform, 1f, -1, body.GetZDOID());
			body.AddStamina(body.RollCost() * player.m_perfectDodgeStaminaReturnMultiplier);
			body.AddAdrenaline(player.m_perfectDodgeAdrenaline);
		}
	}
}
