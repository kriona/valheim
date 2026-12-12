namespace VikingVillages
{
	/// <summary>
	/// Works out whether a viking stands on top of a bed, chair, bench or table - whose top stands above the floor by
	/// more than a step, so a viking up there can't step down off it, and the navmesh on it is an island of its own
	/// with no way from it to anywhere
	/// </summary>
	internal static class FurnitureTops
	{
		/// <summary>
		/// How far above the floor a piece of furniture stands on a viking's feet have to be for it to count as standing
		/// on its top rather than on the floor beside it, in meters - the same as the most the floor beside a bed can
		/// stand above the bed's own floor (see VillageLife.FloorBeside)
		/// </summary>
		internal const float Least = 0.3f;

		/// <summary>
		/// Checks whether a viking's feet stand on top of a piece of furniture rather than on the floor it stands on
		/// </summary>
		/// <param name="feet">The height of the viking's feet</param>
		/// <param name="floor">The height of the floor the piece stands on</param>
		/// <returns>True when they stand at least Least above it</returns>
		internal static bool OnTop(float feet, float floor)
		{
			return(feet - floor >= Least);
		}

		/// <summary>
		/// Checks whether a piece's prefab name is a table's - piece_table, piece_table_round, piece_table_oak or
		/// piece_blackmarble_table, but not a crafting station named for a table, like piece_preptable or the
		/// butcher table
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>True when it's a table</returns>
		internal static bool TableName(string prefab)
		{
			if (string.IsNullOrEmpty(prefab))
			{
				return(false);
			}
			return(prefab == "piece_table" || prefab.StartsWith("piece_table_") || prefab.EndsWith("_table"));
		}

		/// <summary>
		/// Checks whether a building piece is furniture a viking can end up stuck on top of - a bed, a chair or bench
		/// (each of which is a Chair), or a table, though never a crafting station or its extension
		/// </summary>
		/// <param name="piece">The piece</param>
		/// <returns>True when it is</returns>
		internal static bool Furniture(WearNTear piece)
		{
			if (piece == null || piece.GetComponentInChildren<CraftingStation>() != null || piece.GetComponentInChildren<StationExtension>() != null)
			{
				return(false);
			}
			if (piece.GetComponentInChildren<Bed>() != null || piece.GetComponentInChildren<Chair>() != null)
			{
				return(true);
			}
			return(TableName(Utils.GetPrefabName(piece.gameObject)));
		}
	}
}
