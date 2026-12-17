using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace Kriona.Ground
{
	/// <summary>
	/// Runs a creature out of a fire's flames the way a PC viking runs out of them - when its body gets within Step of
	/// them, it runs straight out of them until it's Clear clear, and when it gets no farther for StallTime seconds, it
	/// stops past Step of them, or turns along their edge, or gives up on them for Retry seconds
	/// </summary>
	/// <remarks>
	/// Runs on the client that owns the creature, before its AI's update, which the mod skips while the creature runs.
	/// A creature flying, attached or ridden is left alone, since it's over the flames rather than in them, or steered by
	/// someone else. Each mod says which creatures run, and where (see Update)
	/// </remarks>
	internal static class FlameEscape
	{
		/// <summary>
		/// How near a fire's flames a creature's body can get before it runs out, how far clear of them it runs before
		/// it stops, in meters, and seconds between looks for flames while it isn't running from them
		/// </summary>
		internal const float Step = 0.5f;
		internal const float Clear = 1f;
		internal const float CheckInterval = 0.2f;

		/// <summary>
		/// How far a creature running out of flames has to move to count as getting anywhere, in meters, and how long it
		/// goes without before it counts as blocked, in seconds
		/// </summary>
		internal const float StallMove = 0.25f;
		internal const float StallTime = 1.5f;

		/// <summary>
		/// How far along a way out of the flames a blocked creature looks for open ground, and how far from there the
		/// navmesh can be, in meters
		/// </summary>
		internal const float TurnStep = 1.5f;
		internal const float TurnSnap = 0.5f;

		/// <summary>
		/// How long a creature that has no way out of the flames goes without looking for them again, in seconds, so its
		/// own walk gets it out of where it's stuck
		/// </summary>
		internal const float Retry = 5f;

		/// <summary>
		/// The most creatures whose running from the flames is remembered before all are forgotten
		/// </summary>
		private const int EscapesMax = 1024;

		/// <summary>
		/// Writes or counts what a creature does about a fire's flames
		/// </summary>
		/// <param name="character">The creature</param>
		/// <param name="who">What kind of creature it is, for the log</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="what">What it does, written</param>
		/// <param name="counted">What it does, counted</param>
		internal delegate void LogHandler(Character character, string who, Vector3 middle, float reach, string what, string counted);

		/// <summary>
		/// Told what each creature does about the flames, for the mod's log, or null
		/// </summary>
		internal static LogHandler Logged;

		/// <summary>
		/// How a creature is running out of the flames - whether it is, when it next looks for them, the way it runs
		/// instead of straight out when it's blocked, or zero, and where and when it last got anywhere
		/// </summary>
		private class Escape
		{
			public bool Running;
			public float NextCheck;
			public Vector3 Heading;
			public Vector3 MoveFrom;
			public float MoveAt;
		}

		/// <summary>
		/// How each creature that keeps out of the flames is running from them
		/// </summary>
		private static readonly Dictionary<BaseAI, Escape> escapes = new Dictionary<BaseAI, Escape>();

		/// <summary>
		/// Runs a creature that keeps out of the flames out of a fire's flames it has got too near, before its AI's
		/// update - checking every CheckInterval seconds while it isn't running, and every update while it is
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="who">What kind of creature it is, for the log</param>
		/// <param name="avoidsAt">Whether it keeps out of the flames standing at a spot, or null when it does everywhere</param>
		/// <returns>True while it's running out, so the AI's own update is skipped</returns>
		public static bool Update(BaseAI ai, string who, System.Func<Vector3, bool> avoidsAt)
		{
			Character character = ai.m_character;
			if (character == null || character.IsDead() || ai.m_nview == null || !ai.m_nview.IsValid() || !ai.m_nview.IsOwner() || character.IsFlying() || character.IsAttached() || Ridden(ai))
			{
				escapes.Remove(ai);
				return(false);
			}
			if (!escapes.TryGetValue(ai, out Escape escape))
			{
				if (escapes.Count >= EscapesMax)
				{
					escapes.Clear();
				}
				escape = new Escape();
				escapes[ai] = escape;
			}
			if (!escape.Running && Time.time < escape.NextCheck)
			{
				return(false);
			}
			escape.NextCheck = Time.time + CheckInterval;
			Vector3 center = character.GetCenterPoint();
			float radius = FireSafety.Body(character) + (escape.Running ? Clear : Step);
			if (!FireSafety.FlamesNear(center, radius, out Vector3 middle, out float reach) || (avoidsAt != null && !avoidsAt(character.transform.position)))
			{
				escape.Running = false;
				return(false);
			}
			Vector3 position = character.transform.position;
			Vector3 away = position - middle;
			away.y = 0f;
			if (away.sqrMagnitude < 0.01f)
			{
				away = -character.transform.forward;
			}
			if (!escape.Running)
			{
				escape.Running = true;
				escape.Heading = Vector3.zero;
				escape.MoveFrom = position;
				escape.MoveAt = Time.time;
				Logged?.Invoke(character, who, middle, reach, "runs from the flames", "ran from the flames");
			}
			else if (Utils.DistanceXZ(position, escape.MoveFrom) >= StallMove)
			{
				escape.MoveFrom = position;
				escape.MoveAt = Time.time;
			}
			else if (Time.time - escape.MoveAt >= StallTime && !Stalled(ai, escape, who, center, away, middle, reach))
			{
				return(false);
			}
			ai.MoveTowards(((escape.Heading != Vector3.zero) ? escape.Heading : away.normalized), true);
			return(true);
		}

		/// <summary>
		/// Works out how far along a way out of a fire's flames a blocked creature looks for open ground - TurnStep at a
		/// time, out past where it stops running out of them, Step past them, by one more TurnStep, so a creature pinned
		/// between the flames and a wall behind them finds the ground clear of them along the wall
		/// </summary>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="body">How far the creature's body reaches out from its middle, in meters (see FireSafety.Body)</param>
		/// <returns>The distances, nearest first, in meters</returns>
		internal static float[] TurnProbes(float reach, float body)
		{
			int count = Mathf.Max(1, Mathf.CeilToInt((reach + body + Step + TurnStep) / TurnStep));
			float[] probes = new float[count];
			for (int i = 0; i < count; i++)
			{
				probes[i] = TurnStep * (i + 1);
			}
			return(probes);
		}

		/// <summary>
		/// Finds the way along a fire's flames' edge a blocked creature turns to - the first way of
		/// FireSafety.EscapeHeadings with open ground on the navmesh along it (see TurnProbes) that's past Step of the
		/// flames, with nothing solid in between, since farther along a way that's walled off is behind the wall
		/// </summary>
		/// <param name="position">Where the creature stands</param>
		/// <param name="lift">From its feet up to its middle</param>
		/// <param name="away">Straight out from the fire's middle, on the ground</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <param name="body">How far the creature's body reaches out from its middle, in meters</param>
		/// <param name="agentType">The navmesh the creature walks</param>
		/// <param name="heading">Set to the way, or zero when there's none</param>
		/// <param name="spot">Set to the open ground along it</param>
		/// <returns>False when there's none</returns>
		internal static bool TurnHeading(Vector3 position, Vector3 lift, Vector3 away, Vector3 middle, float reach, float body, Pathfinding.AgentType agentType, out Vector3 heading, out Vector3 spot)
		{
			heading = Vector3.zero;
			spot = position;
			float stepRadius = body + Step;
			float[] probes = TurnProbes(reach, body);
			foreach (Vector3 way in FireSafety.EscapeHeadings(away))
			{
				foreach (float distance in probes)
				{
					Vector3 target = position + way * distance;
					if (FireSafety.Walled(position, target, lift.y, middle, reach))
					{
						break;
					}
					if (!NavmeshPoints.FindValidPoint(out Vector3 found, target, TurnSnap, agentType))
					{
						continue;
					}
					// The navmesh point nearest a spot behind whatever blocks it can be right where it stands
					if (Vector3.Dot(found - position, way) < distance - TurnStep / 2f || FireSafety.FlamesNear(found + lift, stepRadius, out Vector3 _, out float _))
					{
						continue;
					}
					heading = way;
					spot = found;
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Deals with a creature getting no farther running out of a fire's flames - past Step of them, it stops there.
		/// Nearer, it turns along their edge the first time (see TurnHeading), and when that's blocked too, or there's no
		/// such way, it gives up for Retry seconds
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <param name="escape">How it's running</param>
		/// <param name="who">What kind of creature it is, for the log</param>
		/// <param name="center">Its middle</param>
		/// <param name="away">Straight out from the fire's middle, on the ground</param>
		/// <param name="middle">The fire's middle</param>
		/// <param name="reach">How far the fire's flames reach from its middle, in meters</param>
		/// <returns>True when it keeps running, along their edge</returns>
		private static bool Stalled(BaseAI ai, Escape escape, string who, Vector3 center, Vector3 away, Vector3 middle, float reach)
		{
			Character character = ai.m_character;
			Vector3 position = character.transform.position;
			float stepRadius = FireSafety.Body(character) + Step;
			if (!FireSafety.FlamesNear(center, stepRadius, out Vector3 _, out float _))
			{
				escape.Running = false;
				Logged?.Invoke(character, who, middle, reach, "is past half a meter of the flames it's blocked running from, so it stops there", "stopped past the half meter");
				return(false);
			}
			if (escape.Heading == Vector3.zero && TurnHeading(position, center - position, away, middle, reach, FireSafety.Body(character), ai.m_pathAgentType, out Vector3 heading, out Vector3 spot))
			{
				escape.Heading = heading;
				escape.MoveFrom = position;
				escape.MoveAt = Time.time;
				Logged?.Invoke(character, who, middle, reach, "is blocked running from the flames, so it turns along their edge toward " + Coords.Of(spot, "F1"), "turned along the edge");
				return(true);
			}
			escape.Running = false;
			escape.NextCheck = Time.time + Retry;
			Logged?.Invoke(character, who, middle, reach, "is blocked running from the flames with no way out along their edge, so it gives up on them for " + Retry.ToString("F0") + "s", "gave up");
			return(false);
		}

		/// <summary>
		/// Checks whether a creature has a rider in its saddle, who steers it
		/// </summary>
		/// <param name="ai">The creature's AI</param>
		/// <returns>True when it does</returns>
		private static bool Ridden(BaseAI ai)
		{
			Tameable tame = ai.m_tamable;
			return(tame != null && tame.m_saddle != null && tame.m_saddle.HaveValidUser());
		}

		/// <summary>
		/// Forgets how each creature was running from the flames
		/// </summary>
		public static void Forget()
		{
			escapes.Clear();
		}
	}
}
