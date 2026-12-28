namespace VikingVillages
{
	/// <summary>
	/// What other mods can add to Viking Villages. MODDING.md shows how to use it
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so each is kept for as long as the mod is released - a new version can add
	/// members, but never remove one or change its name, parameters or type. VikingApiTests lists them all
	/// </remarks>
	public static class VikingApi
	{
		/// <summary>
		/// Adds the village buildings in a folder, picked at random along with the mod's own as new villages are built.
		/// Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// Only the game that builds a village needs your blueprints, and the village keeps its buildings without them.
		/// Build them from the game's own pieces, or everyone needs the mod that adds the others
		/// </remarks>
		/// <param name="folder">The folder's full path. In it are a folder for each biome, like Meadows, and in those,
		/// Houses and a folder for each station building, like Workbench, with the .blueprint files. MODDING.md has the
		/// rules they follow, and the vv_blueprints command lists what's wrong with them</param>
		/// <returns>True when it's added, false when it's missing, has no blueprints or is already added, which is
		/// logged</returns>
		public static bool AddBlueprints(string folder)
		{
			string problem = AddedBlueprints.Add(folder);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the blueprints in \"" + folder + "\" - " + problem);
			}
			return(problem == null);
		}
	}
}
