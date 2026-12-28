using System;
using System.Collections.Generic;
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
		/// The folder in a pack that holds its village and city buildings (see VikingApi.AddBlueprints), and the file in it
		/// listing those to take out, a name a line (see VikingApi.RemoveBlueprint)
		/// </summary>
		internal const string BlueprintsFolder = "Blueprints";
		internal const string RemovedBlueprintsFile = "Remove.txt";

		/// <summary>
		/// The files in a pack that hold names for new vikings, and lines and talks (see PackText)
		/// </summary>
		internal const string NamesFile = "Names.txt";
		internal const string LinesFile = "Lines.txt";

		/// <summary>
		/// The headings names go under, and the one talks do
		/// </summary>
		private const string FemaleTitle = "Female";
		private const string MaleTitle = "Male";
		private const string TalkTitle = "Talk";

		/// <summary>
		/// The heading names and lines to take out go under
		/// </summary>
		private const string RemoveTitle = "Remove";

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
			string removed = Path.Combine(blueprints, RemovedBlueprintsFile);
			if (Directory.Exists(blueprints) && (!File.Exists(removed) || AddedBlueprints.Files(blueprints).Count > 0))
			{
				VikingApi.AddBlueprints(blueprints);
			}
			AddText(removed, RemoveBlueprints);
			AddText(Path.Combine(pack, NamesFile), AddName);
			AddText(Path.Combine(pack, LinesFile), AddLines);
		}

		/// <summary>
		/// Adds what's in one of a pack's text files, when it has it, logging what couldn't be added
		/// </summary>
		/// <param name="path">The file's path</param>
		/// <param name="add">Adds a section, noting its problems</param>
		private static void AddText(string path, Action<PackText.Section, List<string>> add)
		{
			if (!File.Exists(path))
			{
				return;
			}
			List<string> problems = new List<string>();
			foreach (PackText.Section section in PackText.Read(File.ReadAllLines(path)))
			{
				add(section, problems);
			}
			foreach (string problem in problems)
			{
				Plugin.Log.LogWarning("In " + path + ", " + problem);
			}
		}

		/// <summary>
		/// Takes out the blueprints a section of a pack's Remove.txt lists
		/// </summary>
		/// <param name="section">The section</param>
		/// <param name="problems">The list its problems are added to</param>
		private static void RemoveBlueprints(PackText.Section section, List<string> problems)
		{
			foreach (string name in section.Lines())
			{
				string problem = RemovedBlueprints.Remove(name);
				if (problem != null)
				{
					problems.Add("the blueprint \"" + name + "\" isn't taken out - " + problem);
				}
			}
		}

		/// <summary>
		/// Adds the names of a section of a pack's Names.txt
		/// </summary>
		/// <param name="section">The section</param>
		/// <param name="problems">The list its problems are added to</param>
		private static void AddName(PackText.Section section, List<string> problems)
		{
			AddNames(section, AddedNames.All, problems);
		}

		/// <summary>
		/// Adds the lines or talks of a section of a pack's Lines.txt
		/// </summary>
		/// <param name="section">The section</param>
		/// <param name="problems">The list its problems are added to</param>
		private static void AddLines(PackText.Section section, List<string> problems)
		{
			AddLines(section, AddedLines.All, RemovedLines.All, problems);
		}

		/// <summary>
		/// Adds a section's names, or takes them out, which can be a line each or several on a line with commas between
		/// them
		/// </summary>
		/// <param name="section">The section, titled Female, Male or Remove</param>
		/// <param name="names">Where they're added</param>
		/// <param name="problems">The list its problems are added to</param>
		internal static void AddNames(PackText.Section section, AddedNames names, List<string> problems)
		{
			bool remove = IsRemove(section);
			bool woman = string.Equals(section.Title, FemaleTitle, StringComparison.OrdinalIgnoreCase);
			if (!remove && !woman && !string.Equals(section.Title, MaleTitle, StringComparison.OrdinalIgnoreCase))
			{
				problems.Add("names go under [" + FemaleTitle + "], [" + MaleTitle + "] or [" + RemoveTitle + "], not [" + section.Title + "]");
				return;
			}
			foreach (string line in section.Lines())
			{
				foreach (string name in line.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
				{
					if (name.Trim().Length == 0)
					{
						continue;
					}
					string problem = (remove ? names.Remove(name) : names.Add(name, woman));
					if (problem != null)
					{
						problems.Add("the name \"" + name.Trim() + "\" is left out - " + problem);
					}
				}
			}
		}

		/// <summary>
		/// Checks whether a section takes out what's in it
		/// </summary>
		/// <param name="section">The section</param>
		/// <returns>True when it does</returns>
		private static bool IsRemove(PackText.Section section)
		{
			return(string.Equals(section.Title, RemoveTitle, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Takes out a section's lines, and the talks starting with them - and for a section naming a moment, like
		/// [Remove: ChatDay], every one of the mod's own lines for it, for everyone or for who it names after that
		/// </summary>
		/// <param name="section">The section, titled Remove</param>
		/// <param name="lines">Where a moment's own lines are taken out</param>
		/// <param name="removed">Where the lines are taken out</param>
		/// <param name="problems">The list its problems are added to</param>
		private static void RemoveLines(PackText.Section section, AddedLines lines, RemovedLines removed, List<string> problems)
		{
			if (section.Who.Length > 0)
			{
				int colon = section.Who.IndexOf(':');
				string moment = ((colon < 0) ? section.Who : section.Who.Substring(0, colon)).Trim();
				string speakers = ((colon < 0) ? "" : section.Who.Substring(colon + 1)).Trim();
				VikingSpeakers who = VikingSpeakers.Everyone;
				string problem = null;
				if (!PackText.TryName(moment, out VikingMoment when))
				{
					problem = "\"" + moment + "\" isn't any of " + string.Join(", ", Enum.GetNames(typeof(VikingMoment)));
				}
				else if (speakers.Length > 0 && !PackText.TrySpeakers(speakers, out who))
				{
					problem = "\"" + speakers + "\" isn't any of " + string.Join(", ", Enum.GetNames(typeof(VikingSpeakers)));
				}
				else
				{
					problem = lines.Clear(when, who);
				}
				if (problem != null)
				{
					problems.Add("[" + section.Title + ": " + section.Who + "] takes nothing out - " + problem);
				}
			}
			foreach (string line in section.Lines())
			{
				string problem = removed.Remove(line);
				if (problem != null)
				{
					problems.Add("the line \"" + line + "\" isn't taken out - " + problem);
				}
			}
		}

		/// <summary>
		/// Adds a section's lines, or its talks, which have a blank line between them, or takes lines out
		/// </summary>
		/// <param name="section">The section, titled with one of VikingMoment's names, Talk or Remove</param>
		/// <param name="lines">Where they're added</param>
		/// <param name="removed">Where they're taken out</param>
		/// <param name="problems">The list its problems are added to</param>
		internal static void AddLines(PackText.Section section, AddedLines lines, RemovedLines removed, List<string> problems)
		{
			if (IsRemove(section))
			{
				RemoveLines(section, lines, removed, problems);
				return;
			}
			if (!PackText.TrySpeakers(section.Who, out VikingSpeakers who))
			{
				problems.Add("[" + section.Title + "] is for \"" + section.Who + "\", which isn't any of " + string.Join(", ", Enum.GetNames(typeof(VikingSpeakers))));
				return;
			}
			if (string.Equals(section.Title, TalkTitle, StringComparison.OrdinalIgnoreCase))
			{
				foreach (List<string> talk in section.Groups)
				{
					string problem = lines.AddTalk(who, talk.ToArray());
					if (problem != null)
					{
						problems.Add("the talk starting \"" + talk[0] + "\" is left out - " + problem);
					}
				}
				return;
			}
			if (!PackText.TryName(section.Title, out VikingMoment when))
			{
				problems.Add("[" + section.Title + "] isn't " + TalkTitle + ", " + RemoveTitle + " or any of " + string.Join(", ", Enum.GetNames(typeof(VikingMoment))));
				return;
			}
			foreach (string line in section.Lines())
			{
				string problem = lines.Add(when, who, line);
				if (problem != null)
				{
					problems.Add("the line \"" + line + "\" is left out - " + problem);
				}
			}
		}
	}
}
