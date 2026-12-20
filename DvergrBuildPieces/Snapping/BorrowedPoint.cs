using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Marks a snap point this mod gave a piece (see BorrowedSnapPoints), telling it apart from the piece's own - one
	/// taken from another piece keeps that piece's name, so the game shows it the same way when cycling through snap
	/// points by hand
	/// </summary>
	internal class BorrowedPoint : MonoBehaviour
	{
	}
}
