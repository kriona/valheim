using System.Collections.Generic;
using Kriona.Shared;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a village's own piece drops when it breaks or is taken down - what it's built from, all of it as a player's
	/// piece drops, since the vikings pay for it as a player does (see PieceCosts), but for its boss drops, which go into
	/// the village's hidden store (see BossStore), so no player breaks its pieces for boss loot (see PieceDropPatches)
	/// </summary>
	/// <remarks>
	/// A piece is the village's own when no player built it and it's one the mod placed or built back, the village's
	/// fire, or one standing on the village's ground (see Village.OwnsPiece), like the pieces it was generated with
	/// </remarks>
	internal static class PieceDrops
	{
		/// <summary>
		/// The village piece dropping what it's built from just now, which the game counts as placed by a player so it
		/// drops all of it (see PieceDropPlacedPatch)
		/// </summary>
		internal static Piece Dropping;

		/// <summary>
		/// Finds the village whose own piece a piece is
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>The village, or null when it's no village's own or its village isn't loaded</returns>
		internal static Village VillageOf(Piece piece)
		{
			ZNetView view = ((piece != null) ? piece.m_nview : null);
			ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
			if (zdo == null || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L)
			{
				return(null);
			}
			Vector3 position = piece.transform.position;
			Village village = Village.Find(position);
			if (village == null)
			{
				if ((zdo.GetBool(VillageRecords.BuiltKey) || zdo.GetBool(VillagePaths.BonfireKey)) && TakesBossDrop(piece))
				{
					Plugin.Log.LogWarning("Boss drops: a village's " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(position) + " broke with its village not loaded");
				}
				return(null);
			}
			bool own = (zdo.GetBool(VillageRecords.BuiltKey) || zdo.GetBool(VillagePaths.BonfireKey) || village.OwnsPiece(position));
			return(own ? village : null);
		}

		/// <summary>
		/// Checks whether a piece is one the mod built that takes no boss drops, so it drops all of what it's built from
		/// with no village around it too, like the portal of a city's farm in the Meadows
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool BuiltAway(Piece piece)
		{
			ZNetView view = ((piece != null) ? piece.m_nview : null);
			ZDO zdo = ((view != null && view.IsValid()) ? view.GetZDO() : null);
			return(zdo != null && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L && zdo.GetBool(VillageRecords.BuiltKey) && !TakesBossDrop(piece));
		}

		/// <summary>
		/// Checks whether a piece takes a boss drop to build
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it does</returns>
		private static bool TakesBossDrop(Piece piece)
		{
			return(System.Array.Exists(piece.m_resources, (Piece.Requirement requirement) => requirement.m_resItem != null && BossStore.IsBossDrop(requirement.m_resItem.gameObject.name)));
		}

		/// <summary>
		/// Splits what a piece drops into what it still drops and the boss drops, putting the boss drops into the
		/// village's store
		/// </summary>
		/// <param name="village">The village whose piece it is</param>
		/// <param name="piece">The piece</param>
		/// <returns>What it still drops, which the game drops in place of its own list</returns>
		internal static Piece.Requirement[] KeepBossDrops(Village village, Piece piece)
		{
			List<Piece.Requirement> kept = new List<Piece.Requirement>();
			foreach (Piece.Requirement requirement in piece.m_resources)
			{
				string item = ((requirement.m_resItem != null) ? requirement.m_resItem.gameObject.name : null);
				if (!BossStore.IsBossDrop(item))
				{
					kept.Add(requirement);
					continue;
				}
				if (requirement.m_recover && requirement.m_amount > 0)
				{
					BossStore.Add(village, item, requirement.m_amount, "from its " + Utils.GetPrefabName(piece.gameObject) + " at " + Coords.Of(piece.transform.position) + " as it broke");
				}
			}
			return(kept.ToArray());
		}
	}
}
