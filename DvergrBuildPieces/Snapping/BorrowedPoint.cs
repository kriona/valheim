using UnityEngine;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Marks a snap point taken from another piece (see BorrowedSnapPoints) - it keeps that piece's name, so the game
	/// shows it the same way when cycling through snap points by hand, and this tells it apart from the snap points a
	/// piece has of its own
	/// </summary>
	internal class BorrowedPoint : MonoBehaviour
	{
	}
}
