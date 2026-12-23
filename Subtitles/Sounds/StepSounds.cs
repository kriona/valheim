using System.Runtime.CompilerServices;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Remembers which creature each footstep sound belongs to and what it's doing, since many kinds of creature share
	/// the same sounds
	/// </summary>
	internal static class StepSounds
	{
		/// <summary>
		/// A creature's step
		/// </summary>
		internal class Step
		{
			/// <summary>
			/// The creature
			/// </summary>
			public Character Creature { get; }

			/// <summary>
			/// The token of what it's doing
			/// </summary>
			public string Phrase { get; }

			/// <summary>
			/// Creates a step
			/// </summary>
			/// <param name="creature">The creature</param>
			/// <param name="phrase">The token of what it's doing</param>
			public Step(Character creature, string phrase)
			{
				Creature = creature;
				Phrase = phrase;
			}
		}

		private const FootStep.GroundMaterial Liquid = FootStep.GroundMaterial.Water | FootStep.GroundMaterial.Tar;

		/// <summary>
		/// The step of each sound, forgotten along with the sound
		/// </summary>
		private static readonly ConditionalWeakTable<ZSFX, Step> steps = new ConditionalWeakTable<ZSFX, Step>();

		/// <summary>
		/// The step whose effects are being created, or null when it's a player's
		/// </summary>
		private static Step current;

		/// <summary>
		/// Notes the step whose effects are about to be created
		/// </summary>
		/// <param name="creature">Who takes it</param>
		/// <param name="effect">The effect it has</param>
		public static void Begin(Character creature, FootStep.StepEffect effect)
		{
			current = ((creature == null || creature.IsPlayer()) ? null : new Step(creature, PhraseOf(effect.m_motionType, effect.m_material)));
		}

		/// <summary>
		/// Notes the sounds in one of the step's effects
		/// </summary>
		/// <param name="effect">The effect</param>
		public static void Add(GameObject effect)
		{
			if (current == null)
			{
				return;
			}
			foreach (ZSFX sfx in effect.GetComponentsInChildren<ZSFX>())
			{
				steps.Remove(sfx);
				steps.Add(sfx, current);
			}
		}

		/// <summary>
		/// Finds the step a sound belongs to
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <returns>The step, or null when it's a player's or no step at all</returns>
		public static Step Find(ZSFX sfx)
		{
			return(steps.TryGetValue(sfx, out Step step) ? step : null);
		}

		/// <summary>
		/// Gets the phrase for a step effect, by the only ways of moving and ground it's for
		/// </summary>
		/// <param name="motion">The ways of moving it's for</param>
		/// <param name="ground">The kinds of ground it's for</param>
		/// <returns>The phrase's token</returns>
		internal static string PhraseOf(FootStep.MotionType motion, FootStep.GroundMaterial ground)
		{
			bool wet = ground != FootStep.GroundMaterial.None && (ground & ~Liquid) == 0;
			if (motion == FootStep.MotionType.Swimming)
			{
				return("caption_swimming");
			}
			if (motion == FootStep.MotionType.Land)
			{
				return(wet ? "caption_splashing" : "caption_landing");
			}
			return(wet ? "caption_wading" : "caption_footsteps");
		}
	}
}
