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
	/// Gives an unmined petrified gammeltroll or gold vein its Piece as it loads (see PetrifiedPieces)
	/// </summary>
	[HarmonyPatch(typeof(Destructible), nameof(Destructible.Awake))]
	internal static class PetrifiedWholePatch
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
		/// <param name="__instance">The troll or vein, or anything else that breaks</param>
		private static void Postfix(Destructible __instance)
		{
			PetrifiedPieces.Add(__instance.gameObject);
		}
	}

	/// <summary>
	/// Adds the petrified gammeltrolls and gold veins PlanBuild's circle touches to its selection
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedAddCirclePatch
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
		/// Finds PlanBuild's method that selects what's in its circle
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.SelectionMethod("AddPiecesInRadius"));
		}

		/// <summary>
		/// Adds them, unless only planned pieces are wanted
		/// </summary>
		/// <param name="__instance">PlanBuild's selection</param>
		/// <param name="__0">The circle's middle</param>
		/// <param name="__1">Its radius</param>
		/// <param name="__2">Whether only planned pieces are wanted</param>
		private static void Postfix(object __instance, Vector3 __0, float __1, bool __2)
		{
			if (!__2)
			{
				PetrifiedPieces.SelectInCircle(__instance, "AddPiece", __0, __1);
			}
		}
	}

	/// <summary>
	/// Takes the petrified gammeltrolls and gold veins PlanBuild's circle touches out of its selection
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedRemoveCirclePatch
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
		/// Finds PlanBuild's method that takes what's in its circle out of the selection
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.SelectionMethod("RemovePiecesInRadius"));
		}

		/// <summary>
		/// Takes them out, unless only planned pieces are wanted
		/// </summary>
		/// <param name="__instance">PlanBuild's selection</param>
		/// <param name="__0">The circle's middle</param>
		/// <param name="__1">Its radius</param>
		/// <param name="__2">Whether only planned pieces are wanted</param>
		private static void Postfix(object __instance, Vector3 __0, float __1, bool __2)
		{
			if (!__2)
			{
				PetrifiedPieces.SelectInCircle(__instance, "RemovePiece", __0, __1);
			}
		}
	}

	/// <summary>
	/// Colors the petrified gammeltrolls and gold veins PlanBuild's circle would capture, while it shows what's in it
	/// </summary>
	[HarmonyPatch]
	internal static class PetrifiedPreviewPatch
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
		/// Finds PlanBuild's method that colors what's in its circle
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(PetrifiedPieces.PlanBuildMethod("PlanBuild.Blueprints.BlueprintManager", "HighlightPiecesInRadius"));
		}

		/// <summary>
		/// Colors them, unless only planned pieces are wanted
		/// </summary>
		/// <param name="__0">The circle's middle</param>
		/// <param name="__1">Its radius</param>
		/// <param name="__2">The color</param>
		/// <param name="__3">Whether only planned pieces are wanted</param>
		private static void Postfix(Vector3 __0, float __1, Color __2, bool __3)
		{
			if (!__3)
			{
				PetrifiedPieces.Preview(__0, __1, __2);
			}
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
