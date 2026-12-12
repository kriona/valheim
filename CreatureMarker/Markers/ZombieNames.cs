using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace CreatureMarker
{
	/// <summary>
	/// Names Zombie Apocalypse's zombies the way it does - the word it puts in front of a zombie's name, asked of its
	/// Link class's ZombieName when it's installed, found by reflection so Creature Marker runs the same without it or
	/// with a version that doesn't have it
	/// </summary>
	internal static class ZombieNames
	{
		private const string Guid = "kriona.ZombieApocalypse";
		private const string LinkType = "ZombieApocalypse.Link";

		/// <summary>
		/// The word Zombie Apocalypse puts in front of a zombie's name by default, used when it can't be asked
		/// </summary>
		internal const string DefaultWord = "Zombie";

		/// <summary>
		/// The prefab of Zombie Apocalypse's zombie Vikings, whose own name is plain Viking
		/// </summary>
		internal const string ZombieVikingPrefab = "ZombieViking";

		/// <summary>
		/// Whether Zombie Apocalypse has been looked for, and its ZombieName, null without it
		/// </summary>
		private static bool looked;
		private static Func<string> zombieName;

		/// <summary>
		/// Gets the word put in front of a zombie's name
		/// </summary>
		/// <returns>Zombie Apocalypse's word, "" when it leaves zombies' names as they are, or DefaultWord when it can't
		/// be asked</returns>
		public static string Word()
		{
			Find();
			return((zombieName != null) ? (zombieName() ?? "") : DefaultWord);
		}

		/// <summary>
		/// Puts the zombie word in front of a name, the way Zombie Apocalypse names a zombie
		/// </summary>
		/// <param name="name">The name, or a token to localize</param>
		/// <param name="zombie">Whether it names a zombie</param>
		/// <param name="word">The word put in front of a zombie's name, or "" for none</param>
		/// <returns>The name, with the word in front for a zombie</returns>
		internal static string Name(string name, bool zombie, string word)
		{
			return((zombie && !string.IsNullOrEmpty(word)) ? word + " " + name : name);
		}

		/// <summary>
		/// Looks for Zombie Apocalypse's ZombieName the first time it's asked for once a world is loaded, when every
		/// plugin has loaded
		/// </summary>
		private static void Find()
		{
			if (looked || ZNet.instance == null)
			{
				return;
			}
			looked = true;
			if (!Chainloader.PluginInfos.TryGetValue(Guid, out PluginInfo info) || info.Instance == null)
			{
				return;
			}
			Type link = info.Instance.GetType().Assembly.GetType(LinkType);
			MethodInfo method = link?.GetMethod("ZombieName", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
			if (method != null && method.ReturnType == typeof(string))
			{
				zombieName = (Func<string>)Delegate.CreateDelegate(typeof(Func<string>), method, false);
			}
		}
	}
}
