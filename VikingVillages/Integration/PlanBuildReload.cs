using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// With PlanBuild installed and the setting on, keeps PlanBuild's own blueprints in step with the files in its
	/// search directory while the game runs - a file added there is loaded, one changed, or whose thumbnail beside it
	/// changed, is loaded again and one deleted is dropped, so a design copied in from Blueprints\ shows on the Blueprint
	/// Rune and in PlanBuild's blueprint list straight away
	/// </summary>
	/// <remarks>
	/// PlanBuild's classes are internal, so its members are found by reflection, and nothing is done when a version
	/// doesn't have one of them. A blueprint is loaded and registered the way BlueprintSync.GetLocalBlueprints does it,
	/// but only for the files not loaded yet - that method reads every file again each time, loading each one's
	/// thumbnail before finding its ID taken. A blueprint is dropped the way BlueprintSync.RemoveLocalBlueprint does it,
	/// with its file locations cleared first, since Blueprint.DestroyBlueprint deletes its files.
	///
	/// The directory is watched for blueprints and thumbnails only, a watcher for each extension, rather than for every
	/// file in it. The game's Mono watches files on Windows by polling, on one thread for every watcher in the game,
	/// looking at the dates of each file a watcher matches on every pass - so a watcher matching everything under
	/// PlanBuild's default search directory, the game's folder with BepInEx's cache of tens of thousands of files,
	/// would hold up every mod's config file watcher for a minute or more at a time
	/// </remarks>
	internal static class PlanBuildReload
	{
		/// <summary>
		/// The setting that turns it on
		/// </summary>
		public const string SettingName = "ReloadPlanBuildBlueprints";
		public static ConfigEntry<bool> Enabled;

		/// <summary>
		/// PlanBuild's GUID, and the section and key of its search directory setting
		/// </summary>
		internal const string Guid = "marcopogo.PlanBuild";
		private const string DirectorySection = "Directories";
		private const string DirectoryKey = "Search directory";

		/// <summary>
		/// Seconds to wait after a file last changed before reading them, since a copy writes a blueprint and its
		/// thumbnail one after the other
		/// </summary>
		private const float ReloadDelay = 1f;

		/// <summary>
		/// The extensions of the files PlanBuild loads as blueprints, and of a blueprint's thumbnail
		/// </summary>
		private static readonly string[] BlueprintExtensions = { ".blueprint", ".vbuild" };
		private const string ThumbnailExtension = ".png";

		/// <summary>
		/// Whether PlanBuild's members have been looked for, and whether they were all found
		/// </summary>
		private static bool looked;
		private static bool found;

		/// <summary>
		/// The last write time of a blueprint's file and of the thumbnail beside it, DateTime.MinValue for a thumbnail
		/// that isn't there
		/// </summary>
		internal struct Written
		{
			public DateTime Blueprint;
			public DateTime Thumbnail;
		}

		/// <summary>
		/// PlanBuild's search directory setting, BlueprintManager.LocalBlueprints, the Blueprint fields, property and
		/// methods used, BlueprintManager.RegisterKnownBlueprints, BlueprintGUI.RefreshBlueprints and
		/// BlueprintLocation.Local
		/// </summary>
		private static ConfigEntry<string> searchDirectory;
		private static FieldInfo localBlueprints;
		private static FieldInfo idField;
		private static FieldInfo fileLocation;
		private static FieldInfo thumbnailLocation;
		private static PropertyInfo thumbnailProperty;
		private static MethodInfo fromFile;
		private static MethodInfo toArray;
		private static MethodInfo destroyBlueprint;
		private static MethodInfo registerKnownBlueprints;
		private static MethodInfo refreshBlueprints;
		private static object localLocation;

		/// <summary>
		/// The watchers, one for each extension (see WatchedPatterns), and the search directory setting's value they
		/// watch, or that couldn't be watched
		/// </summary>
		private static readonly List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
		private static string watchedSetting;

		/// <summary>
		/// Set from a watcher's thread when a blueprint or thumbnail in the directory changes
		/// </summary>
		private static volatile bool filesChanged;

		/// <summary>
		/// When to read the files, as a Time.realtimeSinceStartup value, or negative when no read is waiting
		/// </summary>
		private static float reloadTime = -1f;

		/// <summary>
		/// The last write times of each loaded blueprint's file and thumbnail when they were last looked at, by the
		/// blueprint file's full path
		/// </summary>
		private static Dictionary<string, Written> seen = new Dictionary<string, Written>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The files a warning was logged for, as their blueprint's ID was already taken, by full path
		/// </summary>
		private static readonly HashSet<string> warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Starts watching PlanBuild's search directory while the setting is on, and stops while it's off, and reads the
		/// files once they've stopped changing - call it from the plugin's Update
		/// </summary>
		public static void Update()
		{
			if (Enabled == null || !Enabled.Value || !Find())
			{
				Stop();
				return;
			}
			if (searchDirectory.Value != watchedSetting)
			{
				Watch(searchDirectory.Value);
			}
			if (filesChanged)
			{
				filesChanged = false;
				reloadTime = Time.realtimeSinceStartup + ReloadDelay;
			}
			if (reloadTime < 0f || Time.realtimeSinceStartup < reloadTime)
			{
				return;
			}
			reloadTime = -1f;
			if (!Reload())
			{
				// A file was still being written, so they're all read again shortly
				reloadTime = Time.realtimeSinceStartup + ReloadDelay;
			}
		}

		/// <summary>
		/// Stops watching the directory - as the setting or the mod is turned off and as the plugin unloads
		/// </summary>
		public static void Stop()
		{
			foreach (FileSystemWatcher each in watchers)
			{
				each.Dispose();
			}
			watchers.Clear();
			watchedSetting = null;
			filesChanged = false;
			reloadTime = -1f;
		}

		/// <summary>
		/// Finds PlanBuild's members the first time, logging whether they were all found
		/// </summary>
		/// <returns>True when PlanBuild is installed and has every member used</returns>
		private static bool Find()
		{
			if (looked)
			{
				return(found);
			}
			looked = true;
			if (!Chainloader.PluginInfos.TryGetValue(Guid, out BepInEx.PluginInfo info) || info.Instance == null)
			{
				Plugin.Log.LogInfo(SettingName + " is on, but PlanBuild isn't installed");
				return(false);
			}
			Assembly assembly = info.Instance.GetType().Assembly;
			Type manager = assembly.GetType("PlanBuild.Blueprints.BlueprintManager");
			Type blueprint = assembly.GetType("PlanBuild.Blueprints.Blueprint");
			Type gui = assembly.GetType("PlanBuild.Blueprints.BlueprintGUI");
			Type location = assembly.GetType("PlanBuild.Blueprints.BlueprintLocation");
			info.Instance.Config.TryGetEntry(DirectorySection, DirectoryKey, out searchDirectory);
			if (manager != null && blueprint != null && gui != null && location != null)
			{
				localBlueprints = AccessTools.Field(manager, "LocalBlueprints");
				registerKnownBlueprints = AccessTools.Method(manager, "RegisterKnownBlueprints");
				idField = AccessTools.Field(blueprint, "ID");
				fileLocation = AccessTools.Field(blueprint, "FileLocation");
				thumbnailLocation = AccessTools.Field(blueprint, "ThumbnailLocation");
				thumbnailProperty = AccessTools.Property(blueprint, "Thumbnail");
				fromFile = AccessTools.Method(blueprint, "FromFile", new Type[] { typeof(string) });
				toArray = AccessTools.Method(blueprint, "ToArray");
				destroyBlueprint = AccessTools.Method(blueprint, "DestroyBlueprint");
				refreshBlueprints = AccessTools.Method(gui, "RefreshBlueprints", new Type[] { location });
				localLocation = (Enum.IsDefined(location, "Local") ? Enum.Parse(location, "Local") : null);
			}
			found = (searchDirectory != null && localBlueprints != null && registerKnownBlueprints != null && idField != null && fileLocation != null && thumbnailLocation != null && thumbnailProperty != null && fromFile != null && toArray != null && destroyBlueprint != null && refreshBlueprints != null && localLocation != null);
			if (found)
			{
				Plugin.Log.LogInfo("Reloading PlanBuild's blueprints as their files change");
			}
			else
			{
				Plugin.Log.LogWarning(SettingName + " is on, but PlanBuild " + info.Metadata.Version + " doesn't have what's needed to reload its blueprints");
			}
			return(found);
		}

		/// <summary>
		/// The file patterns watched, a watcher for each - the blueprints and their thumbnails
		/// </summary>
		/// <returns>The patterns, like "*.blueprint"</returns>
		internal static string[] WatchedPatterns()
		{
			return(BlueprintExtensions.Append(ThumbnailExtension).Select((string extension) => "*" + extension).ToArray());
		}

		/// <summary>
		/// Starts watching a search directory and its folders for blueprints and thumbnails, a watcher for each extension
		/// (see WatchedPatterns), noting the loaded blueprints as they are and reading the files once, for those added
		/// before it started - logging a warning when it can't be watched
		/// </summary>
		/// <param name="setting">The search directory setting's value, relative to the game's folder or full</param>
		private static void Watch(string setting)
		{
			Stop();
			watchedSetting = setting;
			string directory;
			try
			{
				directory = Path.GetFullPath(setting);
				foreach (string pattern in WatchedPatterns())
				{
					FileSystemWatcher watcher = new FileSystemWatcher(directory, pattern);
					watchers.Add(watcher);
					watcher.IncludeSubdirectories = true;
					watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size;
					watcher.Changed += (sender, args) => Noticed(args.FullPath);
					watcher.Created += (sender, args) => Noticed(args.FullPath);
					watcher.Deleted += (sender, args) => Noticed(args.FullPath);
					watcher.Renamed += (sender, args) =>
					{
						Noticed(args.OldFullPath);
						Noticed(args.FullPath);
					};
					watcher.Error += (sender, args) => filesChanged = true;
					watcher.EnableRaisingEvents = true;
				}
			}
			catch (Exception e)
			{
				foreach (FileSystemWatcher each in watchers)
				{
					each.Dispose();
				}
				watchers.Clear();
				Plugin.Log.LogWarning("Couldn't watch PlanBuild's search directory " + setting + " for blueprints: " + e.Message);
				return;
			}
			Plugin.Log.LogInfo("Watching " + directory + " for PlanBuild's blueprints");
			Remember();
			reloadTime = Time.realtimeSinceStartup;
		}

		/// <summary>
		/// Notes a change the watcher saw, when it's to a blueprint, a thumbnail or a folder - called on the watcher's
		/// thread
		/// </summary>
		/// <param name="path">The file or folder changed</param>
		private static void Noticed(string path)
		{
			if (IsWatched(path))
			{
				filesChanged = true;
			}
		}

		/// <summary>
		/// Checks whether a change to a path could change PlanBuild's blueprints - a blueprint file, a thumbnail beside
		/// one, or a folder, which could hold either
		/// </summary>
		/// <param name="path">The file or folder changed</param>
		/// <returns>True when the files should be read again</returns>
		internal static bool IsWatched(string path)
		{
			string extension = Path.GetExtension(path);
			return(extension.Length == 0 || IsBlueprint(path) || string.Equals(extension, ThumbnailExtension, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Checks whether a file is one PlanBuild loads as a blueprint
		/// </summary>
		/// <param name="path">The file</param>
		/// <returns>True for a .blueprint or .vbuild file, in any case</returns>
		internal static bool IsBlueprint(string path)
		{
			string extension = Path.GetExtension(path);
			return(BlueprintExtensions.Any((string each) => string.Equals(extension, each, StringComparison.OrdinalIgnoreCase)));
		}

		/// <summary>
		/// Checks whether a loaded blueprint has to be dropped - when its file is gone, when its file was written since it
		/// was last looked at with lines other than those it holds, as when it's copied over, or when its thumbnail was
		/// written, added or deleted since and isn't the one it holds. A file or thumbnail written the way it's held, as
		/// PlanBuild saves them, is kept
		/// </summary>
		/// <param name="exists">Whether its file is there</param>
		/// <param name="written">Its file's and thumbnail's last write times</param>
		/// <param name="seenWritten">Their last write times when they were last looked at, or null when they weren't</param>
		/// <param name="sameLines">Whether its file holds the lines it would save, only asked when the file was written
		/// since</param>
		/// <param name="sameThumbnail">Whether the thumbnail beside it is the one it holds, only asked when the thumbnail
		/// was written since</param>
		/// <returns>True when it's dropped</returns>
		internal static bool IsStale(bool exists, Written written, Written? seenWritten, Func<bool> sameLines, Func<bool> sameThumbnail)
		{
			if (!exists)
			{
				return(true);
			}
			if (seenWritten?.Blueprint != written.Blueprint && !sameLines())
			{
				return(true);
			}
			return(seenWritten?.Thumbnail != written.Thumbnail && !sameThumbnail());
		}

		/// <summary>
		/// The thumbnail PlanBuild reads beside a blueprint file
		/// </summary>
		/// <param name="path">The blueprint file</param>
		/// <returns>The .png file of the same name in the same folder</returns>
		internal static string ThumbnailPath(string path)
		{
			return(Path.ChangeExtension(path, ThumbnailExtension));
		}

		/// <summary>
		/// Reads the last write times of a blueprint file that's there and of the thumbnail beside it
		/// </summary>
		/// <param name="path">The blueprint file's full path</param>
		/// <returns>The write times, DateTime.MinValue for a thumbnail that isn't there</returns>
		private static Written WrittenAt(string path)
		{
			string thumbnail = ThumbnailPath(path);
			return(new Written { Blueprint = File.GetLastWriteTimeUtc(path), Thumbnail = (File.Exists(thumbnail) ? File.GetLastWriteTimeUtc(thumbnail) : DateTime.MinValue) });
		}

		/// <summary>
		/// Notes the last write times of each loaded blueprint's file and thumbnail, taking them all as loaded the way
		/// they are
		/// </summary>
		private static void Remember()
		{
			seen.Clear();
			IDictionary loaded = localBlueprints.GetValue(null) as IDictionary;
			if (loaded == null)
			{
				return;
			}
			foreach (object blueprint in loaded.Values)
			{
				string path = FullPath(fileLocation.GetValue(blueprint) as string);
				if (path != null && File.Exists(path))
				{
					seen[path] = WrittenAt(path);
				}
			}
		}

		/// <summary>
		/// Drops the loaded blueprints whose files are gone or were changed, loads those in the search directory that
		/// aren't loaded, and when either happened, registers them on the Blueprint Rune and shows them in PlanBuild's
		/// blueprint list, the way PlanBuild does after loading its blueprints
		/// </summary>
		/// <returns>False when a file couldn't be read yet, so they're read again shortly</returns>
		private static bool Reload()
		{
			IDictionary loaded = localBlueprints.GetValue(null) as IDictionary;
			if (loaded == null)
			{
				return(true);
			}
			Dictionary<string, Written> times = new Dictionary<string, Written>(StringComparer.OrdinalIgnoreCase);
			List<string> stale = new List<string>();
			try
			{
				foreach (DictionaryEntry entry in loaded)
				{
					string path = FullPath(fileLocation.GetValue(entry.Value) as string);
					if (path == null)
					{
						continue;
					}
					bool exists = File.Exists(path);
					Written written = (exists ? WrittenAt(path) : new Written());
					Written? seenWritten = (seen.TryGetValue(path, out Written was) ? was : (Written?)null);
					if (IsStale(exists, written, seenWritten, () => SameLines(entry.Value, path), () => SameThumbnail(entry.Value, ThumbnailPath(path))))
					{
						stale.Add((string)entry.Key);
					}
					else if (exists)
					{
						times[path] = written;
					}
				}
			}
			catch (IOException)
			{
				return(false);
			}
			List<string> files = Files();
			if (files == null)
			{
				return(true);
			}
			foreach (string id in stale)
			{
				Drop(loaded, id);
			}
			List<string> added = new List<string>();
			bool retry = false;
			foreach (string file in files)
			{
				string path = FullPath(file);
				if (path == null || times.ContainsKey(path))
				{
					continue;
				}
				string id = Load(loaded, file, path, out Written written, ref retry);
				if (id != null)
				{
					added.Add(id);
					times[path] = written;
				}
			}
			seen = times;
			if (stale.Count > 0 || added.Count > 0)
			{
				registerKnownBlueprints.Invoke(null, null);
				refreshBlueprints.Invoke(null, new object[] { localLocation });
				int reloaded = stale.Intersect(added).Count();
				string summary = Describe(added.Count - reloaded, reloaded, stale.Count - reloaded);
				Plugin.Log.LogInfo("PlanBuild's blueprints: " + summary + " - " + string.Join(", ", stale.Union(added)));
				MessageHud.instance?.ShowMessage(MessageHud.MessageType.TopLeft, "PlanBuild blueprints " + summary);
			}
			return(!retry);
		}

		/// <summary>
		/// Describes what a reload did, for the log and the message on screen
		/// </summary>
		/// <param name="added">How many blueprints were loaded that weren't before</param>
		/// <param name="reloaded">How many were loaded again from their changed files</param>
		/// <param name="removed">How many were dropped, their files gone</param>
		/// <returns>The counts that aren't 0, like "2 added, 1 reloaded"</returns>
		internal static string Describe(int added, int reloaded, int removed)
		{
			List<string> parts = new List<string>();
			if (added > 0)
			{
				parts.Add(added + " added");
			}
			if (reloaded > 0)
			{
				parts.Add(reloaded + " reloaded");
			}
			if (removed > 0)
			{
				parts.Add(removed + " removed");
			}
			return(string.Join(", ", parts));
		}

		/// <summary>
		/// Lists the blueprint files in PlanBuild's search directory and its folders, the way
		/// BlueprintSync.GetLocalBlueprints finds them, logging a warning when it can't be read
		/// </summary>
		/// <returns>The files, relative to the game's folder when the setting is, or null when it can't be read</returns>
		private static List<string> Files()
		{
			try
			{
				return(BlueprintExtensions.SelectMany((string extension) => Directory.EnumerateFiles(searchDirectory.Value, "*" + extension, SearchOption.AllDirectories)).ToList());
			}
			catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
			{
				Plugin.Log.LogWarning("Couldn't list PlanBuild's blueprints in " + searchDirectory.Value + ": " + e.Message);
				return(null);
			}
		}

		/// <summary>
		/// Checks whether a blueprint's file holds the lines it would save
		/// </summary>
		/// <param name="blueprint">PlanBuild's Blueprint</param>
		/// <param name="path">Its file's full path</param>
		/// <returns>True when they're the same</returns>
		/// <exception cref="IOException">The file couldn't be read, as while it's still being copied</exception>
		private static bool SameLines(object blueprint, string path)
		{
			string[] lines = toArray.Invoke(blueprint, null) as string[];
			return(lines != null && lines.SequenceEqual(File.ReadAllLines(path)));
		}

		/// <summary>
		/// Checks whether the thumbnail beside a blueprint's file is the one it holds - both missing, or the file holding
		/// what PlanBuild would save for it
		/// </summary>
		/// <param name="blueprint">PlanBuild's Blueprint</param>
		/// <param name="path">The thumbnail's full path</param>
		/// <returns>True when they're the same</returns>
		/// <exception cref="IOException">The thumbnail couldn't be read, as while it's still being copied</exception>
		private static bool SameThumbnail(object blueprint, string path)
		{
			Texture2D thumbnail = thumbnailProperty.GetValue(blueprint) as Texture2D;
			bool exists = File.Exists(path);
			if (thumbnail == null || !exists)
			{
				return(thumbnail == null && !exists);
			}
			byte[] encoded;
			try
			{
				encoded = thumbnail.EncodeToPNG();
			}
			catch (ArgumentException)
			{
				// A texture that can't be read back can't be compared, so it's taken as changed
				return(false);
			}
			return(encoded != null && encoded.SequenceEqual(File.ReadAllBytes(path)));
		}

		/// <summary>
		/// Drops a loaded blueprint, taking it off the Blueprint Rune without deleting its files
		/// </summary>
		/// <param name="loaded">BlueprintManager.LocalBlueprints</param>
		/// <param name="id">The blueprint's ID</param>
		private static void Drop(IDictionary loaded, string id)
		{
			object blueprint = loaded[id];
			fileLocation.SetValue(blueprint, null);
			thumbnailLocation.SetValue(blueprint, null);
			destroyBlueprint.Invoke(blueprint, null);
			loaded.Remove(id);
		}

		/// <summary>
		/// Loads a blueprint file into PlanBuild's blueprints, unless its ID is taken - logging a warning, once a file,
		/// when it is or the file can't be loaded
		/// </summary>
		/// <param name="loaded">BlueprintManager.LocalBlueprints</param>
		/// <param name="file">The file, as Files lists it</param>
		/// <param name="path">Its full path</param>
		/// <param name="written">Set to its and its thumbnail's last write times before they were read</param>
		/// <param name="retry">Set when it couldn't be read yet, as while it's still being copied</param>
		/// <returns>The blueprint's ID, or null when it wasn't loaded</returns>
		private static string Load(IDictionary loaded, string file, string path, out Written written, ref bool retry)
		{
			written = new Written();
			object blueprint;
			try
			{
				written = WrittenAt(path);
				blueprint = fromFile.Invoke(null, new object[] { file });
			}
			catch (Exception e)
			{
				Exception cause = ((e is TargetInvocationException && e.InnerException != null) ? e.InnerException : e);
				if (cause is IOException)
				{
					retry = true;
				}
				else if (warned.Add(path))
				{
					Plugin.Log.LogWarning("Couldn't load PlanBuild blueprint " + file + ": " + cause.Message);
				}
				return(null);
			}
			string id = idField.GetValue(blueprint) as string;
			if (id == null || loaded.Contains(id))
			{
				if (warned.Add(path))
				{
					Plugin.Log.LogWarning("Didn't load PlanBuild blueprint " + file + ", as another blueprint is already loaded as " + id);
				}
				return(null);
			}
			warned.Remove(path);
			loaded.Add(id, blueprint);
			return(id);
		}

		/// <summary>
		/// Turns a file location PlanBuild noted into a full path
		/// </summary>
		/// <param name="location">The location, relative to the game's folder or full</param>
		/// <returns>The full path, or null when there's no location or it isn't a valid path</returns>
		private static string FullPath(string location)
		{
			if (string.IsNullOrEmpty(location))
			{
				return(null);
			}
			try
			{
				return(Path.GetFullPath(location));
			}
			catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
			{
				return(null);
			}
		}
	}
}
