using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city viking who lost a spouse says of them now and then when a player talks to it (see
	/// CitySuccession.PastSpousesKey)
	/// </summary>
	internal static class CitySpouseSpeech
	{
		/// <summary>
		/// The share of the time a viking who lost a spouse talks of them
		/// </summary>
		private const float ChatChance = 0.15f;

		/// <summary>
		/// What it says, with "{0}" for the player's name and "{spouse}" for its late spouse's
		/// </summary>
		internal static readonly string[] Chat =
		{
			"I still think of {spouse} every evening, {0}.",
			"{spouse} and I were married, {0}. The house is quiet without that laugh.",
			"Not a day goes by I don't miss {spouse}, {0}.",
			"{spouse} would have liked you, {0}. We'd have had you over for supper.",
			"I kept {spouse}'s cup by the hearth, {0}. Silly, I know."
		};

		/// <summary>
		/// Picks what a viking says of a spouse it lost, ChatChance of the time when it has lost one
		/// </summary>
		/// <param name="viking">The viking</param>
		/// <param name="zdo">Its ZDO</param>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		public static string ChatFor(Character viking, ZDO zdo, string player)
		{
			string past = ((zdo != null) ? zdo.GetString(CitySuccession.PastSpousesKey) : "");
			if (past.Length == 0 || Random.value >= ChatChance)
			{
				return(null);
			}
			string[] spouses = past.Split('\n');
			string spouse = spouses[Random.Range(0, spouses.Length)];
			return(LineMemory.ChooseFor(viking, Chat).Replace("{spouse}", spouse).Replace("{0}", player));
		}
	}
}
