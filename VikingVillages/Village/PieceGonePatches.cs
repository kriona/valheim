using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Notes the player on this client taking a piece away with the hammer, while they do (see PieceGone)
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	public static class PieceGoneHammerPatch
	{
		/// <summary>
		/// Notes the hammer at work
		/// </summary>
		private static void Prefix()
		{
			PieceGone.Hammering = true;
		}

		/// <summary>
		/// Forgets the hammer once it's done, even when taking the piece away threw
		/// </summary>
		private static void Finalizer()
		{
			PieceGone.Hammering = false;
		}
	}

	/// <summary>
	/// Writes a village's piece the player on this client takes away with the hammer while another client owns it, since
	/// only that client sees it go (see PieceGone)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Remove))]
	public static class PieceGoneAskPatch
	{
		/// <summary>
		/// Writes the piece as the hammer asks its owner to take it away
		/// </summary>
		/// <param name="__instance">The piece</param>
		private static void Prefix(WearNTear __instance)
		{
			if (PieceGone.Hammering && PieceGone.Logging)
			{
				PieceGone.Asking(__instance);
			}
		}
	}

	/// <summary>
	/// Notes whose client asked for a piece to be taken away, while it is (see PieceGone)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Remove))]
	public static class PieceGoneRemovePatch
	{
		/// <summary>
		/// Notes the client that asked
		/// </summary>
		/// <param name="sender">The client's session</param>
		private static void Prefix(long sender)
		{
			PieceGone.RemovedBy = sender;
		}

		/// <summary>
		/// Forgets the client once the piece is gone, even when taking it away threw
		/// </summary>
		private static void Finalizer()
		{
			PieceGone.RemovedBy = 0L;
		}
	}

	/// <summary>
	/// Works out why a piece breaks or is taken away before the game clears its health and support (see PieceGone)
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Destroy), new[] { typeof(HitData), typeof(bool) })]
	public static class PieceGoneBreakPatch
	{
		/// <summary>
		/// Keeps why the piece goes
		/// </summary>
		/// <param name="__instance">The piece</param>
		/// <param name="hitData">The hit that broke it, or null</param>
		private static void Prefix(WearNTear __instance, HitData hitData)
		{
			if (PieceGone.Logging)
			{
				PieceGone.Breaking(__instance, hitData);
			}
		}

		/// <summary>
		/// Forgets the piece once it's gone, even when breaking it threw
		/// </summary>
		private static void Finalizer()
		{
			PieceGone.Broken();
		}
	}

	/// <summary>
	/// Writes a village's piece as this client takes it out of the world for good (see PieceGone) - a piece that only
	/// unloads as the player walks away keeps its ZDO, so it never comes here
	/// </summary>
	[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.DestroyZDO))]
	public static class PieceGonePatch
	{
		/// <summary>
		/// Writes the piece before its ZDO is put on the list to destroy
		/// </summary>
		/// <param name="zdo">The ZDO</param>
		private static void Prefix(ZDO zdo)
		{
			if (PieceGone.Logging)
			{
				PieceGone.Destroying(zdo);
			}
		}
	}
}
