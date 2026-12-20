using HarmonyLib;

namespace DvergrBuildPieces
{
	/// <summary>
	/// Pushes out each build piece's meshes as it loads (see PieceDepth)
	/// </summary>
	[HarmonyPatch(typeof(Piece), nameof(Piece.Awake))]
	public static class PieceAwakePatch
	{
		/// <summary>
		/// Pushes out the piece's meshes
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Postfix(Piece __instance)
		{
			PieceDepth.Shift(__instance);
		}
	}

	/// <summary>
	/// Places a pushed out mesh again once the game turns it a random way, which can come after the piece was pushed out
	/// (see DepthShift.Turned)
	/// </summary>
	[HarmonyPatch(typeof(RandomPieceRotation), nameof(RandomPieceRotation.Awake))]
	public static class RandomPieceRotationAwakePatch
	{
		/// <summary>
		/// Places the mesh again when its piece's meshes are pushed out
		/// </summary>
		/// <param name="__instance">What turned the mesh</param>
		private static void Postfix(RandomPieceRotation __instance)
		{
			DepthShift shift = __instance.GetComponentInParent<DepthShift>();
			if (shift != null)
			{
				shift.Turned(__instance.transform);
			}
		}
	}
}
