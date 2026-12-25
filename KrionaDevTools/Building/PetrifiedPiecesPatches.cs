using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KrionaDevTools
{
	/// <summary>
	/// Gives a petrified gammeltroll or a split gold vein its Piece as it loads (see PetrifiedPieces)
	/// </summary>
	[HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Awake))]
	internal static class PetrifiedRockPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(PetrifiedPieces.HasPlanBuild());
		}

		/// <summary>
		/// Adds the piece
		/// </summary>
		/// <param name="__instance">The rock</param>
		private static void Postfix(MineRock5 __instance)
		{
			PetrifiedPieces.Add(__instance.gameObject);
		}
	}

	/// <summary>
	/// Gives a whole gold vein its Piece as it loads (see PetrifiedPieces)
	/// </summary>
	[HarmonyPatch(typeof(Destructible), nameof(Destructible.Awake))]
	internal static class GoldVeinPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(PetrifiedPieces.HasPlanBuild());
		}

		/// <summary>
		/// Adds the piece
		/// </summary>
		/// <param name="__instance">The vein, or anything else that breaks</param>
		private static void Postfix(Destructible __instance)
		{
			PetrifiedPieces.Add(__instance.gameObject);
		}
	}

	/// <summary>
	/// Colors a petrified gammeltroll or gold vein as PlanBuild shows it as selected
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedHighlightPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there and has the method
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(TargetMethod() != null);
		}

		/// <summary>
		/// Finds PlanBuild's method that colors something selected
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.SelectionMethod("Highlight"));
		}

		/// <summary>
		/// Colors it
		/// </summary>
		/// <param name="__1">What's selected, or null when it isn't loaded</param>
		private static void Postfix(GameObject __1)
		{
			PetrifiedPieces.ColorSelected(__1);
		}
	}

	/// <summary>
	/// Takes the color away from a petrified gammeltroll or gold vein taken out of PlanBuild's selection
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedUnhighlightPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there and has the method
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(TargetMethod() != null);
		}

		/// <summary>
		/// Finds PlanBuild's method that takes the color away
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.SelectionMethod("Unhighlight"));
		}

		/// <summary>
		/// Takes the color away
		/// </summary>
		/// <param name="__1">What was selected, or null when it isn't loaded</param>
		private static void Postfix(GameObject __1)
		{
			PetrifiedPieces.ClearColor(__1);
		}
	}

	/// <summary>
	/// Takes the colors away as PlanBuild stops showing its selection, when a selecting tool is put away - PlanBuild
	/// itself only goes through the building pieces it colored
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedStopHighlightPatch
	{
		/// <summary>
		/// Checks that PlanBuild is there and has the method
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(TargetMethod() != null);
		}

		/// <summary>
		/// Finds PlanBuild's method that stops showing the selection
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.SelectionMethod("StopHighlightSelection"));
		}

		/// <summary>
		/// Takes the colors away
		/// </summary>
		private static void Postfix()
		{
			PetrifiedPieces.ClearColors();
		}
	}
}
