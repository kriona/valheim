using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Kriona.Shared;
using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Has PlanBuild save the Dvergr pieces under their own names (see BlueprintCopy)
	/// </summary>
	[HarmonyPatch]
	public static class BlueprintCopyPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there
		/// </summary>
		/// <returns>True when it is</returns>
		private static bool Prepare()
		{
			return(BlueprintCopy.Find() != null);
		}

		/// <summary>
		/// Finds PlanBuild's method that saves the selected pieces
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(BlueprintCopy.Find());
		}

		/// <summary>
		/// Replaces its lookup of each piece's prefab
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions to run instead</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> code = BlueprintCopy.Rename(instructions, out int replaced);
			if (replaced == 0)
			{
				Plugin.Log.LogWarning("This version of PlanBuild names the pieces in a blueprint another way - it copies Dvergr pieces as the game's wood pieces");
			}
			return(code);
		}

		/// <summary>
		/// Takes the curved walls' second halves out of the blueprint
		/// </summary>
		/// <param name="__instance">PlanBuild's blueprint</param>
		private static void Postfix(object __instance)
		{
			BlueprintCopy.DropSecondHalves(__instance);
		}
	}

	/// <summary>
	/// Has Jotunn, which PlanBuild finds a blueprint's pieces through, find the hammer's copy by a Dvergr piece's name -
	/// it would otherwise look through every loaded object, and could take the hammer's preview of the piece for it
	/// </summary>
	[HarmonyPatch]
	public static class BlueprintPrefabPatch
	{
		/// <summary>
		/// Checks that PlanBuild and Jotunn are there
		/// </summary>
		/// <returns>True when both are</returns>
		private static bool Prepare()
		{
			return(BlueprintCopy.Find() != null && TargetMethod() != null);
		}

		/// <summary>
		/// Finds Jotunn's lookup of a prefab by name
		/// </summary>
		/// <returns>The method, or null when it's missing</returns>
		private static MethodBase TargetMethod()
		{
			System.Type manager = AccessTools.TypeByName("Jotunn.Managers.PrefabManager");
			return((manager != null) ? AccessTools.Method(manager, "GetPrefab", new[] { typeof(string) }) : null);
		}

		/// <summary>
		/// Finds a Dvergr piece's copy, leaving any other name to Jotunn
		/// </summary>
		/// <param name="name">The prefab name</param>
		/// <param name="__result">Set to the copy</param>
		/// <returns>True when Jotunn is to look it up</returns>
		private static bool Prefix(string name, ref GameObject __result)
		{
			DvergrPieces.Kind kind = ((name != null) ? DvergrPieces.ByCopy(name.GetStableHashCode()) : null);
			if (kind == null || kind.Prefab == null)
			{
				return(true);
			}
			__result = kind.Prefab;
			return(false);
		}
	}

	/// <summary>
	/// Notes each Dvergr piece's copy another mod places itself, to be made the game's piece (see BlueprintPlacing) -
	/// also while the mod is turned off, since a planned piece can be finished then and the copy can't be loaded again
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	[KeepPatched]
	public static class BlueprintPlacingPatch
	{
		/// <summary>
		/// Notes it after DvergrPiecesLoadPatch has passed over it, since a copy is dressed already
		/// </summary>
		/// <param name="__instance">The object's ZNetView</param>
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(ZNetView __instance)
		{
			BlueprintPlacing.Made(__instance);
		}
	}
}
