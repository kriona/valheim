using System.IO;

namespace VikingVillages
{
	/// <summary>
	/// Content packs - what players add to the mod without a plugin, in a folder called VikingVillagesPack anywhere in
	/// BepInEx's plugins folder. MODDING.md shows how to make one
	/// </summary>
	internal static class ContentPacks
	{
		/// <summary>
		/// What a pack's folder is called
		/// </summary>
		internal const string FolderName = "VikingVillagesPack";

		/// <summary>
		/// The folder in a pack that holds its village buildings (see VikingApi.AddBlueprints)
		/// </summary>
		internal const string BlueprintsFolder = "Blueprints";

		/// <summary>
		/// Finds every pack and adds what's in it
		/// </summary>
		/// <param name="plugins">BepInEx's plugins folder</param>
		public static void Load(string plugins)
		{
			string[] packs;
			try
			{
				packs = Directory.GetDirectories(plugins, FolderName, SearchOption.AllDirectories);
			}
			catch (System.Exception e)
			{
				Plugin.Log.LogWarning("Couldn't look for content packs in " + plugins + ": " + e.Message);
				return;
			}
			foreach (string pack in packs)
			{
				Plugin.Log.LogInfo("Adding the content pack in " + pack);
				try
				{
					Add(pack);
				}
				catch (System.Exception e)
				{
					Plugin.Log.LogWarning("Couldn't read all of the content pack in " + pack + ": " + e.Message);
				}
			}
		}

		/// <summary>
		/// Adds what's in a pack
		/// </summary>
		/// <param name="pack">The pack's folder</param>
		private static void Add(string pack)
		{
			string blueprints = Path.Combine(pack, BlueprintsFolder);
			if (Directory.Exists(blueprints))
			{
				VikingApi.AddBlueprints(blueprints);
			}
		}
	}
}
