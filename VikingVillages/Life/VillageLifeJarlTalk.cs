using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their Jarl, to players and to each other (see JarlSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a city's Jarl among its vikings loaded here, whichever client runs them and whatever they stand in for
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The Jarl, alive, or null when none is loaded</returns>
		private static Character LoadedJarl(Village city)
		{
			return(city.Vikings().Find((Character viking) => viking != null && viking.m_nview != null && viking.m_nview.IsValid() && CityFolk.IsJarl(viking.m_nview.GetZDO())));
		}

		/// <summary>
		/// Checks whether the viking is one of a city's who speaks of its Jarl - any of them but the Jarl, and no guest
		/// </summary>
		/// <returns>True when it is</returns>
		private bool SpeaksOfJarl()
		{
			ZDO zdo = nview.GetZDO();
			return(village != null && village.IsCity() && CityFolk.IsTownsfolk(zdo) && !CityFolk.IsJarl(zdo));
		}

		/// <summary>
		/// Picks a talk two of a city's vikings have speaking well of their Jarl, now and then (see
		/// JarlSpeech.PraiseTalkChance), while the Jarl is loaded and neither of them is the Jarl
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] JarlPraiseTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= JarlSpeech.PraiseTalkChance || !leader.SpeaksOfJarl() || !partner.SpeaksOfJarl())
			{
				return(null);
			}
			string jarl = VikingNames.CallName(LoadedJarl(leader.village));
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.Choose(JarlSpeech.PraiseTalks, VikingSpeech.FirstLine), jarl) : null);
		}

		/// <summary>
		/// Picks what a city's viking says to a player speaking well of its Jarl, now and then (see
		/// JarlSpeech.PraiseChatChance), while the Jarl is loaded
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else, as the Jarl always does</returns>
		private string JarlPraiseAnswer(string player)
		{
			if (Random.value >= JarlSpeech.PraiseChatChance || !SpeaksOfJarl())
			{
				return(null);
			}
			string jarl = VikingNames.CallName(LoadedJarl(village));
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.ChooseFor(humanoid, JarlSpeech.PraiseChat), jarl, player) : null);
		}
	}
}
