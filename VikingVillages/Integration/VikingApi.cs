using System;
using System.Collections.Generic;
using Kriona.Modding;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What other mods can add to Viking Villages, look up in it and be told of. MODDING.md shows how to use it
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so each is kept for as long as the mod is released - a new version can add
	/// members, but never remove one or change its name, parameters or type. VikingApiTests lists them all
	/// </remarks>
	public static class VikingApi
	{
		/// <summary>
		/// Adds the village and city buildings in a folder, picked at random along with the mod's own as new villages and
		/// cities are built. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// Only the game that builds a village needs your village blueprints, and the village keeps its buildings without
		/// them. The server and every player need the same city blueprints, or they can't join. Build them from the game's
		/// own pieces, or everyone needs the mod that adds the others
		/// </remarks>
		/// <param name="folder">The folder's full path. In it are a folder for each biome, like Meadows, and in those,
		/// Houses and a folder for each station building, like Workbench, with the .blueprint files. City buildings go in
		/// Cities\Plains. MODDING.md has the rules they follow, and the vv_blueprints command lists what's wrong with
		/// them</param>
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
		/// Takes out a village or city building, so new villages and cities are never built with it. Those already in the
		/// world stay as they are. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// The last blueprint of something every village or city needs stays, which is logged. Add another to replace it
		/// </remarks>
		/// <param name="name">The blueprint's file name as vv_blueprints lists it, like Meadows_House_A_1. When there's
		/// more than one by that name, put its folder before it, like Plains/Gate</param>
		/// <returns>True when it's taken out, false when it's empty, which is logged</returns>
		public static bool RemoveBlueprint(string name)
		{
			string problem = RemovedBlueprints.Remove(name);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't take out the blueprint \"" + name + "\" - " + problem);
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
		public static bool AddLine(VikingMoment when, VikingKinds who, string line)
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
		public static bool AddTalk(VikingKinds who, params string[] lines)
		{
			string problem = AddedLines.All.AddTalk(who, lines);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add a talk - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Takes out a name, so new Vikings are never given it. Those already named keep theirs. Call it from your plugin's
		/// Awake
		/// </summary>
		/// <param name="name">The name, without a byname</param>
		/// <returns>True when it's taken out, false when it's empty, which is logged</returns>
		public static bool RemoveName(string name)
		{
			string problem = AddedNames.All.Remove(name);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't take out the name \"" + name + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Takes out a line, or the whole talk or story that starts with it. When nothing is left to say, they say nothing
		/// </summary>
		/// <param name="line">The line as DIALOG.md has it, with its placeholders</param>
		/// <returns>True when it's taken out, false when it can't be, which is logged</returns>
		public static bool RemoveLine(string line)
		{
			string problem = RemovedLines.All.Remove(line);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't take out the line \"" + line + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Takes out every line of the mod's own for a moment, leaving those mods and content packs add. When nothing is
		/// left to say, they say nothing
		/// </summary>
		/// <param name="when">When they say them</param>
		/// <param name="who">Who stops saying them</param>
		/// <returns>True when they're taken out, false when they can't be, which is logged</returns>
		public static bool RemoveLines(VikingMoment when, VikingKinds who)
		{
			string problem = AddedLines.All.Clear(when, who);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't take out the " + when + " lines - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Adds an event villages can have on a day, rolled for along with the mod's own. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// The server and every player need your mod, or they can't join. When your code throws, that's logged and the
		/// event left out until the game restarts
		/// </remarks>
		/// <param name="added">The event</param>
		/// <returns>True when it's added, false when it can't be, which is logged</returns>
		public static bool AddEvent(VikingEvent added)
		{
			string problem = ((ZNet.instance != null) ? "a world is already loaded, so add it from your plugin's Awake" : AddedEvents.All.Add(added, Failed));
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the event \"" + added?.Id + "\" - " + problem);
				return(false);
			}
			VillageEvents.All.Add(AddedEvents.All.Events[AddedEvents.All.Events.Count - 1]);
			return(true);
		}

		/// <summary>
		/// Adds a job Vikings can do, along with their own. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// The server and every player need your mod, or they can't join. When your code throws, that's logged and the job
		/// left out until the game restarts
		/// </remarks>
		/// <param name="added">The job</param>
		/// <returns>True when it's added, false when it can't be, which is logged</returns>
		public static bool AddJob(VikingJob added)
		{
			string problem = ((ZNet.instance != null) ? "a world is already loaded, so add it from your plugin's Awake" : AddedJobs.All.Add(added));
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the job \"" + added?.Id + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Adds a profession for the Vikings of new cities. Call it from your plugin's Awake, before adding its jobs
		/// </summary>
		/// <remarks>
		/// The server and every player need your mod, or they can't join
		/// </remarks>
		/// <param name="added">The profession</param>
		/// <returns>True when it's added, false when it can't be, which is logged</returns>
		public static bool AddProfession(VikingProfession added)
		{
			string problem = ((ZNet.instance != null) ? "a world is already loaded, so add it from your plugin's Awake" : AddedProfessions.All.Add(added));
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the profession \"" + added?.Id + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Checks whether a creature is one of the Vikings or Dvergr of the villages and cities, or one traveling between
		/// them
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsViking(Character character)
		{
			return(ModSwitch.IsOn && VikingCore.IsPlayerLikeViking(character));
		}

		/// <summary>
		/// Checks whether a creature is one of the Vikings or Dvergr who stay home and run from danger
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsNPCViking(Character character)
		{
			return(ModSwitch.IsOn && VikingCore.IsNPCViking(character));
		}

		/// <summary>
		/// Checks whether a creature is one of the Dvergr of the villages and cities
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsDvergr(Character character)
		{
			return(ModSwitch.IsOn && VikingCore.IsVillageDvergr(character));
		}

		/// <summary>
		/// Gets a Viking's name
		/// </summary>
		/// <param name="viking">The Viking, or null</param>
		/// <returns>The name, or "" when they have none or aren't a Viking</returns>
		public static string GetName(Character viking)
		{
			return(IsViking(viking) ? VikingNames.Get(viking) : "");
		}

		/// <summary>
		/// Checks whether a Viking has met a player
		/// </summary>
		/// <param name="viking">The Viking, or null</param>
		/// <param name="player">The player, or null</param>
		/// <returns>True when they have</returns>
		public static bool Knows(Character viking, Player player)
		{
			return(IsViking(viking) && player != null && VikingSpeech.Knows(viking, player.GetPlayerID()));
		}

		/// <summary>
		/// Finds the village a Viking lives in
		/// </summary>
		/// <param name="viking">The Viking, or null</param>
		/// <returns>The village, or null when they have none or it isn't loaded</returns>
		public static VikingVillage GetVillage(Character viking)
		{
			if (!IsViking(viking) || viking.m_nview == null || !viking.m_nview.IsValid() || !VillageRespawn.FarmOf(viking, out Vector3 farm))
			{
				return(null);
			}
			return(VikingVillage.Of(Village.ForFarm(farm)));
		}

		/// <summary>
		/// Finds the village or city a point is in
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The village, or null when the point isn't in one that's loaded</returns>
		public static VikingVillage FindVillage(Vector3 point)
		{
			Village village = (ModSwitch.IsOn ? Village.Find(point) : null);
			return((village != null && village.Contains(point)) ? VikingVillage.Of(village) : null);
		}

		/// <summary>
		/// Lists the villages and cities loaded in this game
		/// </summary>
		/// <returns>A new list of them</returns>
		public static List<VikingVillage> LoadedVillages()
		{
			List<VikingVillage> villages = new List<VikingVillage>();
			if (ModSwitch.IsOn)
			{
				foreach (Village village in Village.Loaded())
				{
					villages.Add(VikingVillage.Of(village));
				}
			}
			return(villages);
		}

		/// <summary>
		/// A Viking met a player for the first time. Raised only in the game that runs the Viking
		/// </summary>
		public static event Action<Character, Player> MetPlayer;

		/// <summary>
		/// A Viking is dying, with the village they lived in, or null when they had none or it isn't loaded. Raised only
		/// in the game that runs the Viking, and not for one who falls on a quest, away from the world
		/// </summary>
		public static event Action<Character, VikingVillage> Died;

		/// <summary>
		/// A Viking came home alive from a quest, with their village, or null when it isn't loaded. Raised only in the
		/// game that runs the Viking
		/// </summary>
		public static event Action<Character, VikingVillage> ReturnedFromQuest;

		/// <summary>
		/// Raises MetPlayer
		/// </summary>
		/// <param name="viking">The creature that met them, which it isn't raised for when it's no Viking</param>
		/// <param name="player">The player</param>
		internal static void OnMetPlayer(Character viking, Player player)
		{
			if (MetPlayer != null && player != null && IsViking(viking))
			{
				ModHandlers.Call(MetPlayer, (Action<Character, Player> handler) => handler(viking, player), Failed);
			}
		}

		/// <summary>
		/// Raises Died
		/// </summary>
		/// <param name="viking">The creature dying, which it isn't raised for when it's no Viking or another game runs it</param>
		internal static void OnDied(Character viking)
		{
			if (Died != null && IsViking(viking) && viking.m_nview != null && viking.m_nview.IsValid() && viking.m_nview.IsOwner())
			{
				VikingVillage village = GetVillage(viking);
				ModHandlers.Call(Died, (Action<Character, VikingVillage> handler) => handler(viking, village), Failed);
			}
		}

		/// <summary>
		/// Raises ReturnedFromQuest
		/// </summary>
		/// <param name="viking">The Viking</param>
		/// <param name="village">Their village, or null</param>
		internal static void OnReturnedFromQuest(Character viking, Village village)
		{
			if (ReturnedFromQuest != null)
			{
				VikingVillage home = VikingVillage.Of(village);
				ModHandlers.Call(ReturnedFromQuest, (Action<Character, VikingVillage> handler) => handler(viking, home), Failed);
			}
		}

		/// <summary>
		/// Logs an exception from another mod's code, whose stack trace names the mod
		/// </summary>
		/// <param name="e">The exception</param>
		internal static void Failed(Exception e)
		{
			Plugin.Log.LogError("A mod using VikingApi failed - " + e);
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
