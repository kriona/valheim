using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace KrionaDevTools
{
	/// <summary>
	/// Lets the hammer take down boats with nobody aboard while build costs are off. The game marks every boat's piece as
	/// one that can't be removed
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	public static class BoatRemovalPatch
	{
		/// <summary>
		/// Has the game ask CanBeRemoved whether the piece can be removed, in place of reading Piece.m_canBeRemoved
		/// </summary>
		/// <param name="instructions">The method's instructions</param>
		/// <returns>The instructions with the reads replaced</returns>
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo field = AccessTools.Field(typeof(Piece), nameof(Piece.m_canBeRemoved));
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.LoadsField(field))
				{
					instruction.opcode = OpCodes.Call;
					instruction.operand = AccessTools.Method(typeof(BoatRemovalPatch), nameof(CanBeRemoved));
				}
				yield return instruction;
			}
		}

		/// <summary>
		/// Checks whether the hammer can take a piece down, counting boats while build costs are off. A boat with a player
		/// aboard stays, with the game's message for it - Piece.CanBeRemoved checks for players only on a boat with no
		/// storage
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True if it can</returns>
		private static bool CanBeRemoved(Piece piece)
		{
			if (piece.m_canBeRemoved)
			{
				return(true);
			}
			Player player = Player.m_localPlayer;
			Ship ship = piece.GetComponent<Ship>();
			if (ship == null || player == null || !player.NoCostCheat())
			{
				return(false);
			}
			if (!ship.CanBeRemoved())
			{
				player.Message(MessageHud.MessageType.Center, "$msg_cantremovenow");
				return(false);
			}
			return(true);
		}
	}
}
