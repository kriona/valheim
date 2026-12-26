using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How long each enemy's attacks take to land after they start, so a viking can time its roll by them (see
	/// VikingDodge) - learned from the attacks this client runs, and until one has landed, read from its animation
	/// </summary>
	internal static class AttackTimes
	{
		/// <summary>
		/// How much each attack seen moves what's remembered toward it, and how long one takes to land when nothing says,
		/// in seconds
		/// </summary>
		private const float Learn = 0.3f;
		private const float Unknown = 0.6f;

		/// <summary>
		/// The events in an attack's animation that land it (see CharacterAnimEvent)
		/// </summary>
		private const string HitEvent = "Hit";
		private const string TriggerEvent = "OnAttackTrigger";

		/// <summary>
		/// The slowest an animation is taken to play, as a share of its own pace
		/// </summary>
		private const float SlowestPace = 0.05f;

		/// <summary>
		/// The times learned, by the attack (see Key), in seconds
		/// </summary>
		private static readonly Dictionary<string, float> learned = new Dictionary<string, float>();

		/// <summary>
		/// When each animation lands its attack, in seconds from its start, or below 0 for one that lands none
		/// </summary>
		private static readonly Dictionary<AnimationClip, float> clips = new Dictionary<AnimationClip, float>();

		/// <summary>
		/// The attacks that have landed once, since only the first of an attack's blows says when it lands
		/// </summary>
		private static readonly ConditionalWeakTable<Attack, object> landed = new ConditionalWeakTable<Attack, object>();

		/// <summary>
		/// Learns from an enemy's attack as it lands
		/// </summary>
		/// <param name="attack">The attack</param>
		public static void Note(Attack attack)
		{
			if (attack.m_character == null || attack.m_time <= 0f || landed.TryGetValue(attack, out object _))
			{
				return;
			}
			landed.Add(attack, null);
			string key = Key(attack);
			if (key != null)
			{
				learned[key] = (learned.TryGetValue(key, out float known) ? Mathf.Lerp(known, attack.m_time, Learn) : attack.m_time);
			}
		}

		/// <summary>
		/// Works out how long until an attack under way lands, or lets loose what it shoots
		/// </summary>
		/// <param name="attacker">Whose attack it is</param>
		/// <param name="attack">The attack, or null when another client runs the attacker</param>
		/// <param name="seenFor">How long ago the attack was first seen, in seconds</param>
		/// <returns>The time, in seconds, or below 0 once it has</returns>
		public static float Until(Character attacker, Attack attack, float seenFor)
		{
			string key = ((attack != null) ? Key(attack) : null);
			if (key != null && learned.TryGetValue(key, out float known))
			{
				return(known - attack.m_time);
			}
			if (FromAnimation(attacker.m_animator, out float until))
			{
				return(until);
			}
			return(Unknown - ((attack != null) ? attack.m_time : seenFor));
		}

		/// <summary>
		/// Names an attack by its creature and animation, the way Attack.Start picks the animation
		/// </summary>
		/// <param name="attack">The attack</param>
		/// <returns>The name, or null for one that plays any of a few animations, which take different times</returns>
		private static string Key(Attack attack)
		{
			if (attack.m_attackRandomAnimations >= 2 && attack.m_attackChainLevels <= 1)
			{
				return(null);
			}
			return(Utils.GetPrefabName(attack.m_character.gameObject) + " " + attack.m_attackAnimation + ((attack.m_attackChainLevels > 1) ? attack.m_currentAttackCainLevel.ToString() : ""));
		}

		/// <summary>
		/// Reads how long until a creature's attack lands from the animations it's playing or going into
		/// </summary>
		/// <param name="animator">The creature's animator</param>
		/// <param name="until">Set to the time, in seconds, or below 0 once it has</param>
		/// <returns>True when one of them lands an attack</returns>
		private static bool FromAnimation(Animator animator, out float until)
		{
			until = 0f;
			if (animator == null)
			{
				return(false);
			}
			for (int layer = 0; layer < animator.layerCount; layer++)
			{
				bool next = animator.IsInTransition(layer);
				AnimatorStateInfo state = (next ? animator.GetNextAnimatorStateInfo(layer) : animator.GetCurrentAnimatorStateInfo(layer));
				AnimatorClipInfo[] playing = (next ? animator.GetNextAnimatorClipInfo(layer) : animator.GetCurrentAnimatorClipInfo(layer));
				foreach (AnimatorClipInfo info in playing)
				{
					float at = ((info.clip != null) ? LandsAt(info.clip) : -1f);
					if (at >= 0f)
					{
						until = (at - state.normalizedTime * info.clip.length) / Mathf.Max(SlowestPace, state.speed * state.speedMultiplier * animator.speed);
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds when an animation first lands an attack
		/// </summary>
		/// <param name="clip">The animation</param>
		/// <returns>The time from its start, in seconds, or below 0 when it lands none</returns>
		private static float LandsAt(AnimationClip clip)
		{
			if (clips.TryGetValue(clip, out float known))
			{
				return(known);
			}
			float first = -1f;
			foreach (AnimationEvent each in clip.events)
			{
				if ((each.functionName == HitEvent || each.functionName == TriggerEvent) && (first < 0f || each.time < first))
				{
					first = each.time;
				}
			}
			clips[clip] = first;
			return(first);
		}
	}
}
