using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a player a city doesn't welcome (see VillageFavor) from building in it or taking anything in it down - with
	/// the hammer or by hitting it - while still letting them repair its pieces and build back those waiting to be built
	/// back (see RebuildGhosts), telling them why (see CityBuildingPatches)
	/// </summary>
	internal static class CityBuilding
	{
		/// <summary>
		/// Why the local player's placement ghost can't be placed, as of its last update, or null when the city doesn't
		/// stop it
		/// </summary>
		private static string ghostRefusal;

		/// <summary>
		/// Whether the local player is repairing a piece with the hammer - the game asks whether they can take the piece
		/// down before repairing it, which a city lets them repair whether or not it welcomes them
		/// </summary>
		public static bool Repairing;

		/// <summary>
		/// Says why the local player can't build or take down something at a point - one inside a city that doesn't
		/// welcome them
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>Why, or null when they can</returns>
		public static string WhyNot(Vector3 point)
		{
			Village village = Village.Find(point);
			if (village == null || !village.IsCity() || !village.Contains(point))
			{
				return(null);
			}
			return(VillageFavor.WhyNotLocal(village));
		}

		/// <summary>
		/// Marks the local player's placement ghost as unplaceable, once the game and RebuildGhosts have placed it, when
		/// it stands in a city that doesn't welcome them - unless it's snapped onto a piece waiting to be built back
		/// </summary>
		/// <param name="player">The local player</param>
		public static void CheckGhost(Player player)
		{
			GameObject ghost = player.m_placementGhost;
			ghostRefusal = null;
			if (ghost == null || !ghost.activeSelf || player.m_placementStatus != Player.PlacementStatus.Valid || RebuildGhosts.Snapped())
			{
				return;
			}
			ghostRefusal = WhyNot(ghost.transform.position);
			if (ghostRefusal != null)
			{
				player.m_placementStatus = Player.PlacementStatus.Invalid;
				player.SetPlacementGhostValid(false);
			}
		}

		/// <summary>
		/// Says why the local player's placement ghost can't be placed, as of its last update
		/// </summary>
		/// <returns>Why, or null when the city doesn't stop it</returns>
		public static string GhostRefusal()
		{
			return(ghostRefusal);
		}
	}
}
