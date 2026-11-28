using System.Collections.Generic;

namespace Kriona.Vikings
{
	/// <summary>
	/// Adds lines to what the game's own people say - Haldor and Hildir, and the Dvergr - so each mod can have them talk
	/// about what it adds to the world
	/// </summary>
	internal static class NpcDialog
	{
		/// <summary>
		/// The prefabs of Haldor and Hildir
		/// </summary>
		public const string Haldor = "Haldor";
		public const string Hildir = "Hildir";

		/// <summary>
		/// Gets which trader a trader is, by its prefab
		/// </summary>
		/// <param name="trader">The trader</param>
		/// <returns>Its prefab's name, like "Haldor"</returns>
		public static string TraderOf(Trader trader)
		{
			return((trader != null) ? Utils.GetPrefabName(trader.gameObject) : "");
		}

		/// <summary>
		/// Checks whether someone who talks is one of the Dvergr's own - not a dvergr viking, who has lines of its own
		/// </summary>
		/// <param name="talk">What they say</param>
		/// <returns>True when they are</returns>
		public static bool IsDvergr(NpcTalk talk)
		{
			Character character = ((talk != null) ? (talk.m_character ?? talk.GetComponentInChildren<Character>()) : null);
			return(character != null && character.m_faction == Character.Faction.Dverger && !VikingCore.IsDvergrViking(character));
		}

		/// <summary>
		/// Adds lines to one of what someone says, leaving out those already there
		/// </summary>
		/// <param name="list">What they say</param>
		/// <param name="lines">The lines</param>
		public static void Add(List<string> list, string[] lines)
		{
			if (list == null)
			{
				return;
			}
			foreach (string line in lines)
			{
				if (!list.Contains(line))
				{
					list.Add(line);
				}
			}
		}
	}
}
