using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Notes each action PlanBuild adds to its undo queue in Jötunn's UndoManager, for zz_undo's history (see
	/// PlanBuildUndo)
	/// </summary>
	[HarmonyPatch]
	public static class PlanBuildUndoAddPatch
	{
		/// <summary>
		/// Checks that PlanBuild and Jötunn's undo queue are there
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(PlanBuildUndo.Hooked());
		}

		/// <summary>
		/// Gets the queue's Add
		/// </summary>
		/// <returns>The method</returns>
		private static MethodBase TargetMethod()
		{
			return(AccessTools.Method(PlanBuildUndo.QueueType(), "Add"));
		}

		/// <summary>
		/// Notes whether the queue is running one of its actions, when it adds nothing
		/// </summary>
		/// <param name="__instance">The queue</param>
		/// <param name="__state">Set to whether it is</param>
		private static void Prefix(object __instance, out bool __state)
		{
			__state = PlanBuildUndo.Executing(__instance);
		}

		/// <summary>
		/// Notes the action added, when the queue is PlanBuild's
		/// </summary>
		/// <param name="__instance">The queue</param>
		/// <param name="__state">Whether it was running one of its actions</param>
		private static void Postfix(object __instance, bool __state)
		{
			if (!__state)
			{
				PlanBuildUndo.Added(__instance);
			}
		}
	}

	/// <summary>
	/// Moves the matching step of zz_undo's history when PlanBuild's bp.undo or bp.redo undoes or redoes an action of
	/// its queue (see PlanBuildUndo)
	/// </summary>
	[HarmonyPatch]
	public static class PlanBuildUndoMovePatch
	{
		/// <summary>
		/// Checks that PlanBuild and Jötunn's undo queue are there
		/// </summary>
		/// <returns>False to leave the patch out</returns>
		private static bool Prepare()
		{
			return(PlanBuildUndo.Hooked());
		}

		/// <summary>
		/// Gets the queue's Undo and Redo
		/// </summary>
		/// <returns>The methods</returns>
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return(AccessTools.Method(PlanBuildUndo.QueueType(), "Undo"));
			yield return(AccessTools.Method(PlanBuildUndo.QueueType(), "Redo"));
		}

		/// <summary>
		/// Notes the queue's position before it moves
		/// </summary>
		/// <param name="__instance">The queue</param>
		/// <param name="__state">Set to its position</param>
		private static void Prefix(object __instance, out int __state)
		{
			__state = PlanBuildUndo.Index(__instance);
		}

		/// <summary>
		/// Moves the matching step once the queue has moved
		/// </summary>
		/// <param name="__instance">The queue</param>
		/// <param name="__state">Its position before</param>
		private static void Postfix(object __instance, int __state)
		{
			PlanBuildUndo.Moved(__instance, __state);
		}
	}

	/// <summary>
	/// Notes that the local player is placing a piece, for zz_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
	public static class UndoPlacePatch
	{
		/// <summary>
		/// Notes that the local player is placing a piece
		/// </summary>
		/// <param name="__instance">The player placing it</param>
		private static void Prefix(Player __instance)
		{
			UndoHistory.Placing = (__instance == Player.m_localPlayer);
		}

		/// <summary>
		/// Notes that the placing is over, whether or not it went through
		/// </summary>
		private static void Finalizer()
		{
			UndoHistory.Placing = false;
		}
	}

	/// <summary>
	/// Notes the piece the local player places, as the game gives it its builder, for zz_undo's history (see
	/// UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
	public static class UndoPlacedPatch
	{
		/// <summary>
		/// Notes the piece, when the local player is placing it
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(Piece __instance)
		{
			if (UndoHistory.Placing)
			{
				UndoHistory.Placing = false;
				UndoHistory.NotePlaced(__instance);
			}
		}
	}

	/// <summary>
	/// Notes that the local player is taking a piece down with the hammer, and once it's gone, what it dropped, for
	/// zz_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	public static class UndoRemovePatch
	{
		/// <summary>
		/// Notes that the local player is taking a piece down
		/// </summary>
		/// <param name="__instance">The player taking it down</param>
		private static void Prefix(Player __instance)
		{
			UndoHistory.Removing = (__instance == Player.m_localPlayer);
		}

		/// <summary>
		/// Notes what the piece dropped once it's gone, whether or not it went
		/// </summary>
		private static void Finalizer()
		{
			UndoHistory.Removing = false;
			UndoHistory.EndRemove();
		}
	}

	/// <summary>
	/// Notes the piece the local player takes down with the hammer as it starts to go, and any other piece taken down
	/// with it, for zz_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Remove))]
	public static class UndoRemovedPatch
	{
		/// <summary>
		/// Notes the piece, when the local player is taking it down or it goes with a piece being taken down
		/// </summary>
		/// <param name="__instance">The piece's wear</param>
		private static void Prefix(WearNTear __instance)
		{
			if (UndoHistory.Removing)
			{
				UndoHistory.Removing = false;
				UndoHistory.BeginRemove(__instance);
			}
			else
			{
				UndoHistory.NoteAlong(__instance);
			}
		}
	}

	/// <summary>
	/// Notes the network objects made while a piece the local player takes down goes - the items and loot sacks it
	/// drops - for zz_undo's history (see UndoHistory)
	/// </summary>
	[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
	public static class UndoMadePatch
	{
		/// <summary>
		/// Notes the object, when a piece is going
		/// </summary>
		/// <param name="__instance">The object's network view</param>
		private static void Postfix(ZNetView __instance)
		{
			UndoHistory.NoteMade(__instance);
		}
	}
}
