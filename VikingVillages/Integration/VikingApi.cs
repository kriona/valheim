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

		/// <summary>
		/// Adds a woman's name new Vikings can be given, along with the mod's own. Call it from your plugin's Awake
		/// </summary>
		/// <param name="name">The name - one word of up to 24 characters. Vikings pick their own bynames</param>
		/// <returns>True when it's added, false when it can't be or is already one of the names, which is logged</returns>
		public static bool AddFemaleName(string name)
		{
			return(AddName(name, true));
		}

		/// <summary>
		/// Adds a man's name new Vikings can be given, along with the mod's own. Call it from your plugin's Awake
		/// </summary>
		/// <param name="name">The name - one word of up to 24 characters. Vikings pick their own bynames</param>
		/// <returns>True when it's added, false when it can't be or is already one of the names, which is logged</returns>
		public static bool AddMaleName(string name)
		{
			return(AddName(name, false));
		}

		/// <summary>
		/// Adds something for Vikings to say, picked at random along with the mod's own lines
		/// </summary>
		/// <param name="when">When they say it</param>
		/// <param name="who">Who says it</param>
		/// <param name="line">The line, of up to 200 characters. It can use the placeholders listed for the moment, like
		/// {player}</param>
		/// <returns>True when it's added, false when it can't be said, which is logged</returns>
		public static bool AddLine(VikingMoment when, VikingSpeakers who, string line)
		{
			string problem = AddedLines.All.Add(when, who, line);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the " + when + " line \"" + line + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Adds a talk two Vikings can have, picked at random along with the mod's own
		/// </summary>
		/// <param name="who">Who can have it - both of them have to be one of these</param>
		/// <param name="lines">Its 2 to 4 lines, which the two say in turn. {name} is the one being spoken to, and
		/// {village} their village. Dvergr never have a talk that names the village</param>
		/// <returns>True when it's added, false when it can't be said, which is logged</returns>
		public static bool AddTalk(VikingSpeakers who, params string[] lines)
		{
			string problem = AddedLines.All.AddTalk(who, lines);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add a talk - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Adds a name new Vikings can be given
		/// </summary>
		/// <param name="name">The name</param>
		/// <param name="woman">Whether it's a woman's, or a man's</param>
		/// <returns>True when it's added</returns>
		private static bool AddName(string name, bool woman)
		{
			string problem = AddedNames.All.Add(name, woman);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the name \"" + name + "\" - " + problem);
			}
			return(problem == null);
		}
	}
}
