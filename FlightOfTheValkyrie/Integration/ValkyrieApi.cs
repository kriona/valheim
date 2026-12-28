using System;
using Kriona.Modding;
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
		/// The usual valkyrie's prefab name, which never changes. Kinds other mods add have their own (see AddKind)
		/// </summary>
		public const string PrefabName = ValkyriePrefab.PrefabName;

		/// <summary>
		/// Checks whether a creature is a valkyrie, of any kind
		/// </summary>
		/// <param name="character">The creature, or null</param>
		/// <returns>True when it is</returns>
		public static bool IsValkyrie(Character character)
		{
			return(character != null && character.GetComponent<ValkyrieFlight>() != null);
		}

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
		/// Adds a kind of valkyrie, with its own prefab, that's befriended, ridden and fights like the usual one but for
		/// what you change. Call it from your plugin's Awake
		/// </summary>
		/// <remarks>
		/// The server and every player need your mod, or they can't join. Taking your mod out of a world destroys its
		/// valkyries of this kind, with what's in their inventories
		/// </remarks>
		/// <param name="prefabName">Its prefab's name, which never changes and that no other mod uses, like
		/// "MyMod_StormValkyrie" - only letters, digits and underscores. The game's spawn command takes it</param>
		/// <param name="change">Changes a copy of the valkyrie's prefab into yours - its Humanoid's m_name, health and
		/// attacks, its scale, your own components. It's called once, as the first world loads, with ZNetScene.instance
		/// ready to find the game's prefabs in. When it throws, that's logged and the kind left out</param>
		/// <returns>True when it's added, false when it can't be, which is logged</returns>
		public static bool AddKind(string prefabName, Action<GameObject> change)
		{
			string problem = ValkyriePrefab.Kinds.Add(prefabName, change);
			if (problem != null)
			{
				Plugin.Log.LogWarning("Couldn't add the valkyrie \"" + prefabName + "\" - " + problem);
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

		/// <summary>
		/// A valkyrie was befriended, with the nearest player within 30 meters, or null when there's none. Raised only for
		/// the player whose game runs her
		/// </summary>
		public static event Action<Character, Player> Befriended;

		/// <summary>
		/// A player got on a valkyrie. Raised only for that player
		/// </summary>
		public static event Action<Character, Player> Mounted;

		/// <summary>
		/// A player got off a valkyrie, in the air or on the ground. Raised only for that player, and not when she dies
		/// under them
		/// </summary>
		public static event Action<Character, Player> Dismounted;

		/// <summary>
		/// A valkyrie caught a player who got off her in the air, right after Dismounted. Raised only for that player
		/// </summary>
		public static event Action<Character, Player> CaughtRider;

		/// <summary>
		/// A valkyrie took off. Raised for every player near her
		/// </summary>
		public static event Action<Character> TookOff;

		/// <summary>
		/// A valkyrie landed. Raised for every player near her
		/// </summary>
		public static event Action<Character> Landed;

		/// <summary>
		/// A valkyrie grabbed an enemy, which can be a player. Raised only for the player whose game runs her
		/// </summary>
		public static event Action<Character, Character> Grabbed;

		/// <summary>
		/// A valkyrie dropped the enemy she grabbed, which is null when it's gone by then. Raised only for the player
		/// whose game runs her
		/// </summary>
		public static event Action<Character, Character> Dropped;

		/// <summary>
		/// Raises Befriended
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">The nearest player, or null</param>
		internal static void OnBefriended(Character valkyrie, Player player)
		{
			ModHandlers.Call(Befriended, (Action<Character, Player> handler) => handler(valkyrie, player), Failed);
		}

		/// <summary>
		/// Raises Mounted
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">Her rider</param>
		internal static void OnMounted(Character valkyrie, Player player)
		{
			ModHandlers.Call(Mounted, (Action<Character, Player> handler) => handler(valkyrie, player), Failed);
		}

		/// <summary>
		/// Raises Dismounted
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">Who rode her</param>
		internal static void OnDismounted(Character valkyrie, Player player)
		{
			ModHandlers.Call(Dismounted, (Action<Character, Player> handler) => handler(valkyrie, player), Failed);
		}

		/// <summary>
		/// Raises CaughtRider
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="player">Who she caught</param>
		internal static void OnCaughtRider(Character valkyrie, Player player)
		{
			ModHandlers.Call(CaughtRider, (Action<Character, Player> handler) => handler(valkyrie, player), Failed);
		}

		/// <summary>
		/// Raises TookOff or Landed
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="flying">Whether she's in the air now</param>
		internal static void OnFlying(Character valkyrie, bool flying)
		{
			ModHandlers.Call((flying ? TookOff : Landed), (Action<Character> handler) => handler(valkyrie), Failed);
		}

		/// <summary>
		/// Raises Grabbed
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="enemy">What she grabbed</param>
		internal static void OnGrabbed(Character valkyrie, Character enemy)
		{
			ModHandlers.Call(Grabbed, (Action<Character, Character> handler) => handler(valkyrie, enemy), Failed);
		}

		/// <summary>
		/// Raises Dropped
		/// </summary>
		/// <param name="valkyrie">The valkyrie</param>
		/// <param name="enemy">What she dropped, or null when it's gone</param>
		internal static void OnDropped(Character valkyrie, Character enemy)
		{
			ModHandlers.Call(Dropped, (Action<Character, Character> handler) => handler(valkyrie, enemy), Failed);
		}

		/// <summary>
		/// Logs an exception from another mod's code, whose stack trace names the mod
		/// </summary>
		/// <param name="e">The exception</param>
		private static void Failed(Exception e)
		{
			Plugin.Log.LogError("A mod using ValkyrieApi failed - " + e);
		}
	}
}
