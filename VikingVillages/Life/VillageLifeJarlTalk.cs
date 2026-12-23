using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their Jarl, and what the Jarl and the Jarl's spouse say, to players and to each other
	/// (see JarlSpeech)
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
		/// Picks a talk a city's Jarl has with one of its vikings about being Jarl, now and then (see
		/// JarlSpeech.OwnTalkChance), by which of them started it
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else, or without the Jarl</returns>
		private static string[] JarlOwnTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= JarlSpeech.OwnTalkChance || !leader.AtHomeInCity() || !partner.AtHomeInCity())
			{
				return(null);
			}
			if (CityFolk.IsJarl(leader.nview.GetZDO()))
			{
				return(LineMemory.Choose(JarlSpeech.OwnTalks, VikingSpeech.FirstLine));
			}
			return(CityFolk.IsJarl(partner.nview.GetZDO()) ? LineMemory.Choose(JarlSpeech.ToJarlTalks, VikingSpeech.FirstLine) : null);
		}

		/// <summary>
		/// Picks what a city's Jarl says to a player about being Jarl, now and then (see JarlSpeech.OwnChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when the Jarl says something else, as any other viking always does</returns>
		private string JarlOwnAnswer(string player)
		{
			if (Random.value >= JarlSpeech.OwnChatChance || !AtHomeInCity() || !CityFolk.IsJarl(nview.GetZDO()))
			{
				return(null);
			}
			return(JarlSpeech.Fill(LineMemory.ChooseFor(humanoid, JarlSpeech.OwnChat), "", player));
		}

		/// <summary>
		/// Gets the first name of the city's Jarl when the viking is married to them, and they're in the city (see
		/// SpouseAtHome)
		/// </summary>
		/// <returns>The Jarl's name, or "" for a viking not married to the Jarl</returns>
		private string JarlMarriedTo()
		{
			ZDO spouse = SpouseAtHome();
			return(CityFolk.IsJarl(spouse) ? VikingNames.CallName(VikingNames.Get(spouse)) : "");
		}

		/// <summary>
		/// Picks a talk the Jarl's spouse starts about being married to the Jarl, now and then (see
		/// JarlSpeech.SpouseTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] JarlSpouseTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= JarlSpeech.SpouseTalkChance || !partner.AtHomeInCity())
			{
				return(null);
			}
			string jarl = leader.JarlMarriedTo();
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.Choose(JarlSpeech.SpouseTalks, VikingSpeech.FirstLine), jarl) : null);
		}

		/// <summary>
		/// Picks what the Jarl's spouse says to a player about being married to the Jarl, now and then (see
		/// JarlSpeech.SpouseChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		private string JarlSpouseAnswer(string player)
		{
			if (Random.value >= JarlSpeech.SpouseChatChance)
			{
				return(null);
			}
			string jarl = JarlMarriedTo();
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.ChooseFor(humanoid, JarlSpeech.SpouseChat), jarl, player) : null);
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

		/// <summary>
		/// Finds the first name of a city's Jarl while the Jarl is away on a quest - until the first of those on it come
		/// home, or the city has a Jarl again, as when another takes up the place of one who died
		/// </summary>
		/// <param name="city">The city</param>
		/// <returns>The Jarl's first name (see VikingNames.CallName), or "" when the Jarl isn't away</returns>
		private static string AwayJarlName(Village city)
		{
			if (LoadedJarl(city) != null)
			{
				return("");
			}
			QuestRecord quest = VillageQuests.ReadAll(city).Find((QuestRecord record) => record.JarlName().Length > 0);
			return((quest != null) ? VikingNames.CallName(quest.JarlName()) : "");
		}

		/// <summary>
		/// Picks a talk two of a city's vikings have about their Jarl being away on a quest, now and then (see
		/// JarlSpeech.AwayTalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] JarlAwayTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= JarlSpeech.AwayTalkChance || !leader.SpeaksOfJarl() || !partner.SpeaksOfJarl())
			{
				return(null);
			}
			string jarl = AwayJarlName(leader.village);
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.Choose(JarlSpeech.AwayTalks, VikingSpeech.FirstLine), jarl) : null);
		}

		/// <summary>
		/// Picks what a city's viking says to a player about its Jarl being away on a quest, now and then (see
		/// JarlSpeech.AwayChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		private string JarlAwayAnswer(string player)
		{
			if (Random.value >= JarlSpeech.AwayChatChance || !SpeaksOfJarl())
			{
				return(null);
			}
			string jarl = AwayJarlName(village);
			return((jarl.Length > 0) ? JarlSpeech.Fill(LineMemory.ChooseFor(humanoid, JarlSpeech.AwayChat), jarl, player) : null);
		}
	}
}
