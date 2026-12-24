using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;

namespace Subtitles
{
	/// <summary>
	/// Finds the files that give other mods' sounds their subtitles
	/// </summary>
	/// <remarks>
	/// A mod's come from a Subtitles folder embedded in its DLL, or one beside it. A mod with neither gets those this
	/// plugin carries for it, in Mods\(the mod's GUID)
	/// </remarks>
	internal static class ModFiles
	{
		private const string FolderName = "Subtitles";

		/// <summary>
		/// Finds the files of every mod that's loaded
		/// </summary>
		/// <param name="log">Where to say which mods have some, and which couldn't be read</param>
		/// <returns>The files</returns>
		public static List<ModFile> Find(ManualLogSource log)
		{
			List<ModFile> files = new List<ModFile>();
			// DLLs put directly in the plugins folder all have the same folder beside them
			HashSet<string> folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, PluginInfo> entry in Chainloader.PluginInfos)
			{
				if (entry.Value.Instance == null || entry.Key == Plugin.PluginGuid)
				{
					continue;
				}
				string mod = entry.Value.Metadata.Name;
				List<ModFile> found = new List<ModFile>();
				try
				{
					AddEmbedded(found, mod, entry.Value.Instance.GetType().Assembly, ModFile.NameOf);
					string folder = Path.Combine(Path.GetDirectoryName(entry.Value.Location), FolderName);
					if (found.Count == 0 && Directory.Exists(folder) && folders.Add(folder))
					{
						AddFolder(found, mod, folder);
					}
					if (found.Count == 0)
					{
						string start = "Mods/" + entry.Key + "/";
						AddEmbedded(found, mod, typeof(ModFiles).Assembly, (string resource) => (resource.StartsWith(start) ? resource.Substring(start.Length) : null));
					}
				}
				catch (Exception exception)
				{
					log.LogWarning("Couldn't read the subtitles of " + mod + ": " + exception.Message);
				}
				if (found.Count > 0)
				{
					log.LogInfo("Added the subtitles of " + mod);
					files.AddRange(found);
				}
			}
			return(files);
		}

		/// <summary>
		/// Adds the files embedded in a DLL
		/// </summary>
		/// <param name="files">The files to add to</param>
		/// <param name="mod">The mod's name</param>
		/// <param name="assembly">The DLL</param>
		/// <param name="nameOf">Gets a file's name from the one it's embedded under, or null for one to leave out</param>
		private static void AddEmbedded(List<ModFile> files, string mod, Assembly assembly, Func<string, string> nameOf)
		{
			foreach (string resource in assembly.GetManifestResourceNames())
			{
				string name = nameOf(resource);
				if (name == null)
				{
					continue;
				}
				using (StreamReader reader = new StreamReader(assembly.GetManifestResourceStream(resource)))
				{
					files.Add(new ModFile(mod, name, reader.ReadToEnd()));
				}
			}
		}

		/// <summary>
		/// Adds the files in a folder
		/// </summary>
		/// <param name="files">The files to add to</param>
		/// <param name="mod">The mod's name</param>
		/// <param name="folder">The folder's path</param>
		internal static void AddFolder(List<ModFile> files, string mod, string folder)
		{
			foreach (string path in Directory.GetFiles(folder))
			{
				string name = ModFile.NameOf(FolderName + "/" + Path.GetFileName(path));
				if (name != null)
				{
					files.Add(new ModFile(mod, name, File.ReadAllText(path)));
				}
			}
		}
	}
}
