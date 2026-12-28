using UnityEngine;

namespace FlightOfTheValkyrie
{
	/// <summary>
	/// What other mods can add to Flight of the Valkyrie's valkyries. MODDING.md shows how to use it
	/// </summary>
	/// <remarks>
	/// Mods are built against these members, so each is kept for as long as the mod is released - a new version can add
	/// members, but never remove one or change its name, parameters or type. ValkyrieApiTests lists them all
	/// </remarks>
	public static class ValkyrieApi
	{
		/// <summary>
		/// Adds a color valkyries can be, picked at random as often as each of the others. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// A valkyrie keeps the color by its ID. Without your mod she shows one of the usual colors, and she has yours back
		/// once your mod is installed again
		/// </remarks>
		/// <param name="id">An ID that never changes and that no other mod uses, like "mymod.teal"</param>
		/// <param name="name">Its name, which the fv_spawnvalkyrie command takes, like "teal"</param>
		/// <param name="color">The color her red markings are painted over in. Its alpha isn't used</param>
		/// <returns>True when it's added, false when the ID is taken or the ID or name is empty, which is logged</returns>
		public static bool AddColor(string id, string name, Color32 color)
		{
			string problem = ValkyrieColors.Added.Add(id, name, color);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the valkyrie color \"" + id + "\" - " + problem);
			}
			return(problem == null);
		}

		/// <summary>
		/// Adds lines valkyries say, picked at random along with the mod's own. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// Everyone near her sees the line, whether or not they have your mod
		/// </remarks>
		/// <param name="when">When she says them</param>
		/// <param name="lines">The lines. Hers are at most five words. One that can't be added is logged and left out</param>
		public static void AddLines(ValkyrieLine when, params string[] lines)
		{
			foreach (string line in lines)
			{
				string problem = ValkyrieLines.Added.Add(when, line);
				if (problem != null)
				{
					Plugin.Log.LogWarning("Couldn't add the valkyrie's " + when + " line \"" + line + "\" - " + problem);
				}
			}
		}

		/// <summary>
		/// Adds names valkyries are given, picked at random along with the mod's own. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// A valkyrie keeps her name without your mod
		/// </remarks>
		/// <param name="names">The names. An empty one is logged and left out</param>
		public static void AddNames(params string[] names)
		{
			foreach (string name in names)
			{
				string problem = ValkyrieLines.Added.AddName(name);
				if (problem != null)
				{
					Plugin.Log.LogWarning("Couldn't add a valkyrie's name - " + problem);
				}
			}
		}
	}
}
