using HarmonyLib;
using UnityEngine;

namespace Subtitles
{
	/// <summary>
	/// Shows a subtitle for each sound the game is about to play, and has other players' trinkets fade with distance
	/// </summary>
	/// <remarks>
	/// ZSFX.Play asks this last, once it knows the sound can play, and a sound left out because too many like it are
	/// playing gets false
	/// </remarks>
	[HarmonyPatch(typeof(AudioMan), nameof(AudioMan.RequestPlaySound))]
	internal static class RequestPlaySoundPatch
	{
		/// <summary>
		/// Has the sound fade with distance when it's another player's trinket, before its subtitle goes by its volume
		/// </summary>
		/// <param name="sfx">The sound</param>
		private static void Prefix(ZSFX sfx)
		{
			TrinketSound.Fade(sfx);
		}

		/// <summary>
		/// Passes on the sound when it's played
		/// </summary>
		/// <param name="sfx">The sound</param>
		/// <param name="__result">Whether it's played</param>
		private static void Postfix(ZSFX sfx, bool __result)
		{
			if (__result)
			{
				Plugin.Listener.Heard(sfx);
			}
		}
	}

	/// <summary>
	/// Notes whose step is about to be heard
	/// </summary>
	[HarmonyPatch(typeof(FootStep), nameof(FootStep.DoEffect))]
	internal static class FootStepDoEffectPatch
	{
		/// <summary>
		/// Notes the step before its effects are created
		/// </summary>
		/// <param name="__instance">The feet taking it</param>
		/// <param name="effect">The effect it has</param>
		private static void Prefix(FootStep __instance, FootStep.StepEffect effect)
		{
			StepSounds.Begin(__instance.m_character, effect);
		}
	}

	/// <summary>
	/// Notes the sounds of the step, which FootStep.DoEffect hands over one effect at a time before they play
	/// </summary>
	[HarmonyPatch(typeof(FootStep), nameof(FootStep.SetEffectCreator))]
	internal static class FootStepSetEffectCreatorPatch
	{
		/// <summary>
		/// Notes the sounds in one of the step's effects
		/// </summary>
		/// <param name="go">The effect</param>
		private static void Postfix(GameObject go)
		{
			StepSounds.Add(go);
		}
	}

	/// <summary>
	/// Notes whether the player is putting an item on or taking it off, before the sound for it plays
	/// </summary>
	[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.TriggerEquipEffect))]
	internal static class HumanoidTriggerEquipEffectPatch
	{
		/// <summary>
		/// Notes what the player did
		/// </summary>
		/// <param name="__instance">Who did it</param>
		/// <param name="item">The item, already on or off</param>
		private static void Prefix(Humanoid __instance, ItemDrop.ItemData item)
		{
			if (__instance == Player.m_localPlayer && item != null)
			{
				EquipSounds.Note(item.m_equipped);
			}
		}
	}

	/// <summary>
	/// Notes that Hugin or Munin leaves
	/// </summary>
	[HarmonyPatch(typeof(Raven), nameof(Raven.FlyAway))]
	internal static class RavenFlyAwayPatch
	{
		/// <summary>
		/// Notes the raven leaving
		/// </summary>
		/// <param name="__instance">The raven</param>
		private static void Prefix(Raven __instance)
		{
			RavenSounds.Note(__instance, true);
		}
	}

	/// <summary>
	/// Notes that Hugin or Munin arrives
	/// </summary>
	[HarmonyPatch(typeof(Raven), nameof(Raven.Spawn))]
	internal static class RavenSpawnPatch
	{
		/// <summary>
		/// Notes the raven arriving
		/// </summary>
		/// <param name="__instance">The raven</param>
		private static void Prefix(Raven __instance)
		{
			RavenSounds.Note(__instance, false);
		}
	}

	/// <summary>
	/// Notes which door is opening or closing, before the sound for it plays
	/// </summary>
	[HarmonyPatch(typeof(Door), nameof(Door.SetState))]
	internal static class DoorSetStatePatch
	{
		/// <summary>
		/// Notes the door
		/// </summary>
		/// <param name="__instance">The door</param>
		/// <param name="state">0 when it closes, 1 or -1 when it opens</param>
		private static void Prefix(Door __instance, int state)
		{
			DoorSounds.Note(__instance, state != 0);
		}
	}

	/// <summary>
	/// Notes a creature going away, which happens before the sound of it dying plays
	/// </summary>
	[HarmonyPatch(typeof(Character), nameof(Character.OnDestroy))]
	internal static class CharacterOnDestroyPatch
	{
		/// <summary>
		/// Notes the creature
		/// </summary>
		/// <param name="__instance">The creature</param>
		private static void Prefix(Character __instance)
		{
			Plugin.Listener.Remember(__instance);
		}
	}
}
