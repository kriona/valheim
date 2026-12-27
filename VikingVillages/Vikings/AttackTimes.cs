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
		/// The times learned, by the attack (see Key) and which of its blows it is, from 0, in seconds from its start
		/// </summary>
		private static readonly Dictionary<string, float> learned = new Dictionary<string, float>();

		/// <summary>
		/// When each animation lands its attack's blows, in seconds from its start, soonest first
		/// </summary>
		private static readonly Dictionary<AnimationClip, float[]> clips = new Dictionary<AnimationClip, float[]>();

		/// <summary>
		/// How many blows an attack has landed
		/// </summary>
		private class Landed
		{
			public int Blows;
		}

		/// <summary>
		/// How many blows each attack under way has landed, as some land several, like the GoblinBrute's rage attack
		/// </summary>
		private static readonly ConditionalWeakTable<Attack, Landed> landed = new ConditionalWeakTable<Attack, Landed>();

		/// <summary>
		/// Learns from an enemy's attack as one of its blows lands
		/// </summary>
		/// <param name="attack">The attack</param>
		public static void Note(Attack attack)
		{
			if (attack.m_character == null || attack.m_time <= 0f)
			{
				return;
			}
			string key = Key(attack);
			if (key != null)
			{
				key += " " + Blows(attack);
				learned[key] = (learned.TryGetValue(key, out float known) ? Mathf.Lerp(known, attack.m_time, Learn) : attack.m_time);
			}
			landed.GetOrCreateValue(attack).Blows++;
		}

		/// <summary>
		/// Counts the blows an attack has landed so far, whether or not they hit anyone
		/// </summary>
		/// <param name="attack">The attack, or null when another client runs the attacker</param>
		/// <returns>How many, or 0 when another client runs the attacker</returns>
		public static int Blows(Attack attack)
		{
			return((attack != null && landed.TryGetValue(attack, out Landed so)) ? so.Blows : 0);
		}

		/// <summary>
		/// Works out how long until an attack under way lands its next blow, or lets loose what it shoots
		/// </summary>
		/// <param name="attacker">Whose attack it is</param>
		/// <param name="attack">The attack, or null when another client runs the attacker</param>
		/// <param name="seenFor">How long ago the attack was first seen, in seconds</param>
		/// <returns>The time, in seconds, or below 0 once its last blow has landed</returns>
		public static float Until(Character attacker, Attack attack, float seenFor)
		{
			int blows = Blows(attack);
			string key = ((attack != null) ? Key(attack) : null);
			if (key != null && learned.TryGetValue(key + " " + blows, out float known))
			{
				return(known - attack.m_time);
			}
			if (FromAnimation(attacker.m_animator, out float until))
			{
				return(until);
			}
			if (blows > 0)
			{
				return(-1f);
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
		/// Reads how long until a creature's attack lands its next blow from the animations it's playing or going into
		/// </summary>
		/// <param name="animator">The creature's animator</param>
		/// <param name="until">Set to the time, in seconds, or below 0 once its last blow has landed</param>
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
					float[] blows = ((info.clip != null) ? LandsAt(info.clip) : null);
					if (blows != null && blows.Length > 0)
					{
						float played = state.normalizedTime * info.clip.length;
						until = (DodgeRules.NextBlow(blows, played) - played) / Mathf.Max(SlowestPace, state.speed * state.speedMultiplier * animator.speed);
						return(true);
					}
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds when an animation lands an attack's blows
		/// </summary>
		/// <param name="clip">The animation</param>
		/// <returns>The times from its start, in seconds, soonest first, or none when it lands none</returns>
		private static float[] LandsAt(AnimationClip clip)
		{
			if (clips.TryGetValue(clip, out float[] known))
			{
				return(known);
			}
			List<float> times = new List<float>();
			foreach (AnimationEvent each in clip.events)
			{
				if (each.functionName == HitEvent || each.functionName == TriggerEvent)
				{
					times.Add(each.time);
				}
			}
			times.Sort();
			clips[clip] = times.ToArray();
			return(clips[clip]);
		}
	}
}
