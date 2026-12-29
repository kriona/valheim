using HarmonyLib;

namespace VikingVillages
{
	/// <summary>
	/// Marks the local player's placement ghost as unplaceable in a city that doesn't welcome them (see
	/// CityBuilding.CheckGhost) - after RebuildGhostSnapPatch, so a ghost snapped onto a piece waiting to be built back
	/// can still be placed
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost))]
	public static class CityBuildingGhostPatch
	{
		/// <summary>
		/// Checks the ghost once it's placed and snapped
		/// </summary>
		/// <param name="__instance">The player</param>
		[HarmonyPriority(Priority.Low)]
		private static void Postfix(Player __instance)
		{
			if (__instance == Player.m_localPlayer)
			{
				CityBuilding.CheckGhost(__instance);
			}
		}
	}

	/// <summary>
	/// Keeps the local player from placing a piece in a city that doesn't welcome them, telling them why
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
	public static class CityBuildingPlacePatch
	{
		/// <summary>
		/// Turns the piece down when the ghost was last found in such a city
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="__result">Whether the piece was placed</param>
		/// <returns>False to skip placing it</returns>
		private static bool Prefix(Player __instance, ref bool __result)
		{
			string why = ((__instance == Player.m_localPlayer) ? CityBuilding.GhostRefusal() : null);
			if (why == null)
			{
				return(true);
			}
			VillageFavor.Refuse(why);
			__result = false;
			return(false);
		}
	}

	/// <summary>
	/// Keeps the local player from taking a piece down with the hammer in a city that doesn't welcome them, telling them
	/// why - but not from repairing it, which asks the same (see CityBuildingRepairPatch), nor from taking down a boat,
	/// which the game never lets the hammer do and only Kriona Dev Tools does, for testing
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.CheckCanRemovePiece))]
	public static class CityBuildingRemovePatch
	{
		/// <summary>
		/// Turns the removal down when the piece is in such a city
		/// </summary>
		/// <param name="__instance">The player</param>
		/// <param name="piece">The piece</param>
		/// <param name="__result">Whether it can be removed</param>
		private static void Postfix(Player __instance, Piece piece, ref bool __result)
		{
			if (!__result || __instance != Player.m_localPlayer || piece == null || CityBuilding.Repairing || piece.GetComponent<Ship>() != null)
			{
				return;
			}
			string why = CityBuilding.WhyNot(piece.transform.position);
			if (why != null)
			{
				VillageFavor.Refuse(why);
				__result = false;
			}
		}
	}

	/// <summary>
	/// Notes while the local player repairs a piece with the hammer, so CityBuildingRemovePatch lets the repair through
	/// in a city that doesn't welcome them
	/// </summary>
	[HarmonyPatch(typeof(Player), nameof(Player.Repair))]
	public static class CityBuildingRepairPatch
	{
		/// <summary>
		/// Notes the repair as it starts
		/// </summary>
		/// <param name="__instance">The player</param>
		private static void Prefix(Player __instance)
		{
			CityBuilding.Repairing = (__instance == Player.m_localPlayer);
		}

		/// <summary>
		/// Clears the note once the repair is done, even when it throws
		/// </summary>
		private static void Finalizer()
		{
			CityBuilding.Repairing = false;
		}
	}

	/// <summary>
	/// Leaves a city's pieces whole when the local player hits them while the city doesn't welcome them - stopped where
	/// the hit is sent, on the client the swing, throw or arrow comes from
	/// </summary>
	[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Damage))]
	public static class CityBuildingDamagePatch
	{
		/// <summary>
		/// Drops the hit when it's the local player's on a piece in such a city
		/// </summary>
		/// <param name="__instance">The piece hit</param>
		/// <param name="hit">The hit</param>
		/// <returns>False to drop the hit, true to let the game send it</returns>
		private static bool Prefix(WearNTear __instance, HitData hit)
		{
			Player player = Player.m_localPlayer;
			if (hit == null || player == null || __instance == null || hit.GetAttacker() != player)
			{
				return(true);
			}
			return(CityBuilding.WhyNot(__instance.transform.position) == null);
		}
	}
}
