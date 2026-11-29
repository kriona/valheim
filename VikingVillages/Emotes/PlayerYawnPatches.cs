using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Valheim.UI;

namespace VikingVillages
{
	/// <summary>
	/// Gives every player the yawn (see PlayerYawn) - the local player and the others this client draws
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Awake))]
	internal static class PlayerYawnAddPatch
	{
		/// <summary>
		/// Adds the yawn once the player has woken
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Postfix(Player __instance)
		{
			if (__instance.GetComponent<PlayerYawn>() == null)
			{
				__instance.gameObject.AddComponent<PlayerYawn>();
			}
		}
	}

	/// <summary>
	/// Lists the yawn with the game's emotes in the chat (see PlayerYawn.AddToEmoteList)
	/// </summary>
	[HarmonyPatch(typeof(Chat), nameof(Chat.Awake))]
	internal static class PlayerYawnChatListPatch
	{
		/// <summary>
		/// Adds the yawn once the chat has listed the game's emotes
		/// </summary>
		/// <param name="__instance">The chat</param>
		private static void Postfix(Chat __instance)
		{
			PlayerYawn.AddToEmoteList(__instance);
		}
	}

	/// <summary>
	/// Adds the yawn to the emote wheel (see PlayerYawn.AddToWheel)
	/// </summary>
	[HarmonyPatch(typeof(EmoteGroupConfig), nameof(EmoteGroupConfig.InitRadialConfig))]
	internal static class PlayerYawnWheelPatch
	{
		/// <summary>
		/// Passes the wheel's emotes through PlayerYawn.AddToWheel just before the wheel is built from them, leaving
		/// the method as it is when the call that builds it isn't there
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions with the yawn added</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo construct = AccessTools.Method(typeof(RadialBase), nameof(RadialBase.ConstructRadial));
			MethodInfo add = AccessTools.Method(typeof(PlayerYawn), nameof(PlayerYawn.AddToWheel));
			List<CodeInstruction> result = new List<CodeInstruction>(instructions);
			int found = result.FindAll((CodeInstruction instruction) => construct != null && instruction.Calls(construct)).Count;
			if (found != 1)
			{
				Plugin.Log.LogWarning("Expected one RadialBase.ConstructRadial call in EmoteGroupConfig.InitRadialConfig but found " + found + " - the yawn isn't on the emote wheel");
				return(result);
			}
			int at = result.FindIndex((CodeInstruction instruction) => instruction.Calls(construct));
			// The list of emotes is on top of the stack for the call, so it goes through AddToWheel on its way there
			CodeInstruction call = new CodeInstruction(OpCodes.Call, add);
			call.MoveLabelsFrom(result[at]);
			result.Insert(at, call);
			return(result);
		}
	}
}
