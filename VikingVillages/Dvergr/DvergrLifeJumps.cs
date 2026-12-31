using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A dvergr viking's jumps up onto a ledge, down off one or across a gap on its way, wherever its path goes through a
	/// jump link (see JumpLinks)
	/// </summary>
	internal partial class DvergrLife
	{
		/// <summary>
		/// What the test log counts the viking's jumps under
		/// </summary>
		private const string LinkJumps = "Jump link jumps, Dvergr Vikings";

		/// <summary>
		/// How long ago the viking's path can have been found for it to jump a link it leads through - the longest the
		/// game keeps a path for the same spot - and the longest a jump takes, in seconds
		/// </summary>
		private const float LinkPathAge = 6f;
		private const float JumpTime = 1.5f;

		/// <summary>
		/// The jump link the viking is jumping, or null, until when it keeps at it, in Time.time seconds, and whether it
		/// has left the ground
		/// </summary>
		private JumpLinks.Link jumpLink;
		private float jumpUntil;
		private bool jumpLeftGround;

		/// <summary>
		/// The jump link the viking last landed a jump over, or null, and when, for the test log's count of jumps back
		/// over it (see JumpLinks.GoesBack)
		/// </summary>
		private JumpLinks.Link landedLink;
		private float landedLinkAt;

		/// <summary>
		/// Carries on the viking's jump over a jump link until it lands, or starts one its path goes through from where it
		/// stands
		/// </summary>
		/// <returns>True while it's jumping, so the AI's own update is skipped</returns>
		public bool UpdateLinkJump()
		{
			if (body == null || ai == null || viking == null)
			{
				return(false);
			}
			if (jumpLink == null)
			{
				return(StartLinkJump());
			}
			// Moving in the air would push it past where it aimed
			body.SetMoveDir(Vector3.zero);
			bool onGround = body.IsOnGround();
			if (!onGround)
			{
				jumpLeftGround = true;
			}
			if (Time.time < jumpUntil && !(onGround && jumpLeftGround))
			{
				return(true);
			}
			bool made = JumpLinks.Landed(jumpLink, transform.position);
			JumpLinks.Jumped(jumpLink, made);
			TestLog.Count(LinkJumps, (made ? "landed" : "missed"));
			if (made)
			{
				JumpLinks.DropStart(jumpLink.Start, jumpLink.End, ai.m_path);
				landedLink = jumpLink;
				landedLinkAt = Time.time;
			}
			else
			{
				// It finds its way again rather than follow the link it missed while the game keeps the path it found
				ai.m_lastFindPathTime = float.NegativeInfinity;
			}
			jumpLink = null;
			return(false);
		}

		/// <summary>
		/// Starts the viking's jump over the jump link its path goes through from where it stands (see JumpLinks.Next) -
		/// while it walks the path, found lately, toward the link's end - turned to the link's end and moving along the
		/// ground just as it needs to, with its jump's own push, to come down on it (see JumpArc.AimVelocity)
		/// </summary>
		/// <returns>True when it started a jump</returns>
		private bool StartLinkJump()
		{
			if (ai.m_path.Count == 0 || !ai.m_lastFindPathResult || Time.time - ai.m_lastFindPathTime > LinkPathAge)
			{
				return(false);
			}
			if (!body.IsOnGround() || body.InWater() || body.IsAttached() || body.IsEncumbered() || body.InAttack() || body.IsStaggering() || body.InDodge() || body.IsKnockedBack())
			{
				return(false);
			}
			Vector3 feet = transform.position;
			if (!JumpLinks.Next(feet, ai.m_path, out JumpLinks.Link link))
			{
				return(false);
			}
			Vector3 toward = link.End - feet;
			toward.y = 0f;
			Vector3 move = body.GetMoveDir();
			move.y = 0f;
			if (toward.sqrMagnitude < 0.01f || move.sqrMagnitude < 0.01f || Vector3.Dot(move, toward) <= 0f)
			{
				return(false);
			}
			Vector3 direction = toward.normalized;
			float boost = VikingCore.SkillBoost(viking.SkillLevel(Skills.SkillType.Jump), VikingCore.JumpSkillBonus);
			float gravity = Mathf.Max(1f, -Physics.gravity.y);
			transform.rotation = Quaternion.LookRotation(direction);
			body.m_body.rotation = transform.rotation;
			body.m_body.linearVelocity = JumpArc.AimVelocity(direction, toward.magnitude, link.End.y - feet.y, body.m_lastGroundNormal, body.m_jumpForce * boost, body.m_jumpForceForward * boost, gravity, body.m_runSpeed, out float _);
			body.SetMoveDir(Vector3.zero);
			body.Jump(true);
			jumpLink = link;
			jumpUntil = Time.time + JumpTime;
			jumpLeftGround = false;
			TestLog.Count(LinkJumps, "started");
			if (JumpLinks.GoesBack(landedLink, link, Time.time - landedLinkAt))
			{
				TestLog.Count(LinkJumps, "back over the link just jumped");
			}
			return(true);
		}
	}
}
