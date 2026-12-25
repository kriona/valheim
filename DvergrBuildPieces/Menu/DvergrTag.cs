using System.Collections.Generic;
using Kriona.Shared;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Lists every Dvergr piece on the hammer under a Dvergr tag, last among the build menu's categories, while Jotunn
	/// isn't there to show the Dvergr category (see DvergrCategory). The pieces keep the game's tags too. The game's old
	/// build menu has tabs in place of tags, so it shows none
	/// </summary>
	internal static class DvergrTag
	{
		/// <summary>
		/// The tag's ID in the build menu, where each of the game's tags has its place among them, from 0, and the "All"
		/// and "Add category" buttons have IDs below 0
		/// </summary>
		internal const int Id = 1000;

		/// <summary>
		/// Checks whether the build menu shows the tag for a tool - the hammer, while the Dvergr wood pieces are buildable
		/// (see DvergrPieces.Buildable), Jotunn doesn't show the category and the player has any Dvergr piece
		/// </summary>
		/// <param name="table">The tool's piece list</param>
		/// <returns>True when it does</returns>
		public static bool IsShown(PieceTable table)
		{
			if (!ModSwitch.IsOn || table == null || table != DvergrPieces.Hammer || !DvergrPieces.Buildable() || DvergrCategory.IsShownByJotunn())
			{
				return(false);
			}
			foreach (Piece piece in table.m_availablePieces)
			{
				if (IsDvergr(piece))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Lists the pieces under the tag - the Dvergr pieces the player has, and the hammer's repair and remove tools,
		/// which the game lists under every tag
		/// </summary>
		/// <param name="table">The tool's piece list</param>
		/// <param name="pieces">Gets the pieces</param>
		public static void AddPieces(PieceTable table, IList<Piece> pieces)
		{
			foreach (Piece piece in table.m_availablePieces)
			{
				if (piece.m_repairPiece || piece.m_removePiece || IsDvergr(piece))
				{
					pieces.Add(piece);
				}
			}
		}

		/// <summary>
		/// Checks whether a piece on the hammer is a Dvergr piece, by its prefab name (see DvergrCategory.IsDvergr)
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		private static bool IsDvergr(Piece piece)
		{
			return(piece != null && DvergrCategory.IsDvergr(piece.gameObject.name));
		}
	}
}
