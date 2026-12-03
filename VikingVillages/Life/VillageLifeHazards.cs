using System.Collections.Generic;
using Kriona.Ground;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a viking keeps clear of while it works - roots, which it calls an archer to, flames and poison clouds
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Keeps a viking out of a root's reach, stepping back out when it's within RootKeepAway, even in a fight - one
		/// fighting hand to hand calls an archer over when a root is within RootCallRange, every ArcherCallInterval
		/// seconds, and an archer keeps the root as its target as it backs off, so it shoots it from out of its reach
		/// </summary>
		/// <returns>True while it's stepping away, so the AI's own update is skipped</returns>
		private bool UpdateRoots()
		{
			bool archer = HasBow(humanoid);
			Character root = NearestRoot(archer ? RootKeepAway : RootCallRange);
			if (root == null)
			{
				return(false);
			}
			if (!archer)
			{
				CallArcher(root);
			}
			Vector3 away = transform.position - root.transform.position;
			away.y = 0f;
			if (away.magnitude > RootKeepAway)
			{
				return(false);
			}
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (!archer && ai.m_targetCreature == root)
			{
				ai.m_targetCreature = null;
			}
			Interrupt("keeping clear of a root");
			mover = (archer ? "backing off from a root to shoot it" : "keeping clear of a root");
			ai.MoveTowards(away.normalized, true);
			return(true);
		}

		/// <summary>
		/// Finds the nearest root hostile to the viking within a range of it
		/// </summary>
		/// <param name="range">The range, in meters</param>
		/// <returns>The root, or null when there's none</returns>
		private Character NearestRoot(float range)
		{
			List<Character> near = new List<Character>();
			Character.GetCharactersInRange(transform.position, range, near);
			Character nearest = null;
			float best = float.MaxValue;
			foreach (Character other in near)
			{
				// A village's training dummy never moves either, but it only spars with whoever trains on it
				if (other == humanoid || other.IsDead() || !MonsterThreat.IsRoot(other) || VillageTraining.IsDummy(other) || !BaseAI.IsEnemy(other, humanoid))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, transform.position);
				if (distance < best)
				{
					nearest = other;
					best = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Calls the village's nearest archer this client runs over to shoot a root, at most every ArcherCallInterval
		/// seconds - giving it the root as its target - with a shout, or a warning to keep clear when there's no archer
		/// </summary>
		/// <param name="root">The root</param>
		private void CallArcher(Character root)
		{
			if (Time.time - lastArcherCall < ArcherCallInterval)
			{
				return;
			}
			lastArcherCall = Time.time;
			VillageLife archer = null;
			float best = float.MaxValue;
			foreach (VillageLife other in All)
			{
				if (other == null || other == this || other.village != village || !other.active || other.humanoid.IsDead() || !HasBow(other.humanoid))
				{
					continue;
				}
				float distance = Utils.DistanceXZ(other.transform.position, root.transform.position);
				if (distance < best)
				{
					archer = other;
					best = distance;
				}
			}
			string[] lines = ((archer != null) ? ArcherCalls : RootWarnings);
			VikingSpeech.Chatter(humanoid, LineMemory.Choose(lines), VikingSpeech.TalkTime);
			if (archer != null && archer.ai.m_targetCreature != root)
			{
				archer.ai.m_targetCreature = root;
				archer.ai.SetAlerted(true);
			}
		}

		/// <summary>
		/// How far a viking running out of flames has to move to count as getting anywhere, in meters, and how long it
		/// goes without before it counts as blocked, in seconds (see FlameEscape)
		/// </summary>
		private const float FlameStallMove = FlameEscape.StallMove;
		private const float FlameStallTime = FlameEscape.StallTime;

		/// <summary>
		/// How far along a way out of the flames a blocked viking looks for open ground, and how far from there the
		/// navmesh can be, in meters (see FlameEscape)
		/// </summary>
		private const float FlameTurnStep = FlameEscape.TurnStep;
		private const float FlameTurnSnap = FlameEscape.TurnSnap;

		/// <summary>
		/// How long a viking that has no way out of the flames goes without looking for them again, in seconds, so its
		/// job's own walk gets it out of where it's stuck (see FlameEscape)
		/// </summary>
		private const float FlameRetry = FlameEscape.Retry;

		/// <summary>
		/// The way a blocked viking runs out of the flames instead of straight out, or zero while it runs straight out,
		/// when it started running, and where and when it last got anywhere
		/// </summary>
		private Vector3 flameHeading;
		private float flameEscapeSince;
		private Vector3 flameMoveFrom;
		private float flameMoveAt;

		/// <summary>
		/// Has the viking run out of a fire's flames when its body gets within FlameStep of them, straight away from the
		/// fire's middle, even in a fight, until it's FlameClear clear of them - or, when it gets no farther for
		/// FlameStallTime seconds, deals with being blocked (see StalledInFlames)
		/// </summary>
		/// <returns>True while it's running out, so the AI's own update is skipped</returns>
		private bool UpdateFlames()
		{
			if (attachPoint != null)
			{
				escapingFlames = false;
				return(false);
			}
			if (!escapingFlames && Time.time < nextFlameCheck)
			{
				return(false);
			}
			nextFlameCheck = Time.time + FlameCheckInterval;
			Vector3 center = humanoid.GetCenterPoint();
			float radius = FireSafety.Body(humanoid) + (escapingFlames ? FlameClear : FlameStep);
			if (!FireSafety.FlamesNear(center, radius, out Vector3 middle, out float reach))
			{
				escapingFlames = false;
				return(false);
			}
			Vector3 away = transform.position - middle;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (!escapingFlames)
			{
				LogFlames(middle, reach);
				escapingFlames = true;
				flameHeading = Vector3.zero;
				flameEscapeSince = Time.time;
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
			}
			else if (Utils.DistanceXZ(transform.position, flameMoveFrom) >= FlameStallMove)
			{
				flameMoveFrom = transform.position;
				flameMoveAt = Time.time;
			}
			else if (Time.time - flameMoveAt >= FlameStallTime && !StalledInFlames(center, away, middle))
			{
				return(false);
			}
			Interrupt("flames");
			mover = "running out of the flames";
			ai.MoveTowards(((flameHeading != Vector3.zero) ? flameHeading : away.normalized), true);
			return(true);
		}

		/// <summary>
		/// Deals with a viking getting no farther running out of a fire's flames - something solid in its way, like a
		/// cauldron's extensions. Past FlameStep of them, it stops there. Nearer, it turns along their edge the first time,
		/// the first way of FireSafety.EscapeHeadings with open ground FlameTurnStep along it that's past FlameStep of
		/// them, and when that's blocked too, or there's no such way, it gives up for FlameRetry seconds
		/// </summary>
		/// <param name="center">The viking's middle</param>
		/// <param name="away">Straight out from the fire's middle, on the ground</param>
		/// <param name="middle">The fire's middle</param>
		/// <returns>True when it keeps running, along its edge</returns>
		private bool StalledInFlames(Vector3 center, Vector3 away, Vector3 middle)
		{
			float stepRadius = FireSafety.Body(humanoid) + FlameStep;
			if (!FireSafety.FlamesNear(center, stepRadius, out Vector3 _, out float _))
			{
				escapingFlames = false;
				LogFlamesStalled(middle, "stopped past the half meter", "past half a meter of them, so it stops there");
				return(false);
			}
			if (flameHeading == Vector3.zero)
			{
				Vector3 lift = center - transform.position;
				foreach (Vector3 heading in FireSafety.EscapeHeadings(away))
				{
					if (!NavmeshPoints.FindValidPoint(out Vector3 spot, transform.position + heading * FlameTurnStep, FlameTurnSnap, Pathfinding.AgentType.Humanoid))
					{
						continue;
					}
					// The navmesh point nearest a spot behind whatever blocks the viking can be right where it stands
					if (Vector3.Dot(spot - transform.position, heading) < FlameTurnStep / 2f || FireSafety.FlamesNear(spot + lift, stepRadius, out Vector3 _, out float _))
					{
						continue;
					}
					LogFlamesStalled(middle, "turned along the edge", "so it turns along their edge toward " + spot.ToString("F1"));
					flameHeading = heading;
					flameMoveFrom = transform.position;
					flameMoveAt = Time.time;
					return(true);
				}
			}
			escapingFlames = false;
			nextFlameCheck = Time.time + FlameRetry;
			LogFlamesStalled(middle, "gave up", "with no way out along their edge, so it gives up on them for " + FlameRetry.ToString("F0") + "s");
			return(false);
		}

		/// <summary>
		/// Has the viking step away from a poison cloud or a zombie's corpse that might leave one when it's too near,
		/// running straight away from it, even in a fight. It keeps its job, picking it up again once it's clear, unless
		/// it's sitting, lying or on a seat, which it has to get up from
		/// </summary>
		/// <returns>True while it's stepping away, so the AI's own update is skipped</returns>
		private bool UpdatePoison()
		{
			if (!VillageHazards.NearestPoison(transform.position, PoisonAvoid, out Vector3 poison))
			{
				steppingFromPoison = false;
				return(false);
			}
			Vector3 away = transform.position - poison;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -transform.forward;
			}
			if (attachPoint != null || VikingPoses.SettledDown(humanoid, out bool _))
			{
				Interrupt("poison");
			}
			if (!steppingFromPoison)
			{
				steppingFromPoison = true;
				TestLog.Count("Stepped away from poison, by job", ((job != null) ? LogJobName() : "none"));
			}
			mover = "stepping away from poison";
			ai.MoveTowards(away.normalized, true);
			return(true);
		}
	}
}
