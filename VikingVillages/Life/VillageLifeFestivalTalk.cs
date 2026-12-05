using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings and guests say about its Harvest Festival, to players and to each other (see
	/// FestivalSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking's city is preparing for its Harvest Festival or holding it today
		/// </summary>
		/// <param name="preparing">Given true while it prepares, false on the festival's day</param>
		/// <returns>True when it is</returns>
		private bool FestivalOn(out bool preparing)
		{
			CityCelebration.Stage stage = CityCelebration.Of(village);
			preparing = (stage == CityCelebration.Stage.PrepareHarvest);
			return(preparing || stage == CityCelebration.Stage.Harvest);
		}

		/// <summary>
		/// Checks whether the viking's city is low on food, for what's said about its harvest
		/// </summary>
		/// <returns>True when it is</returns>
		private bool CityLowOnFood()
		{
			return(CityFood.Of(village, VillageChests(village)) != CityFood.Level.Enough);
		}

		/// <summary>
		/// Picks what a city viking says to a player about the Harvest Festival while its city prepares for it or holds
		/// it, now and then (see FestivalSpeech.AnswerChance)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anything else</returns>
		private string FestivalAnswer(Player player)
		{
			if (village == null || !village.IsCity() || IsTraveler() || Random.value >= FestivalSpeech.AnswerChance || !FestivalOn(out bool preparing))
			{
				return(null);
			}
			string[] lines = FestivalSpeech.AnswersFor(preparing, CityLowOnFood(), CityProfessions.Of(nview.GetZDO()), Random.value < FestivalSpeech.WorkChance);
			return(FestivalSpeech.Fill(LineMemory.ChooseFor(humanoid, lines), player.GetPlayerName()));
		}

		/// <summary>
		/// Picks what a city's guest - a traveler, or one of a wandering merchant's party - says to a player on the
		/// Harvest Festival's day, now and then (see FestivalSpeech.AnswerChance)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anything else</returns>
		private string FestivalGuestAnswer(Player player)
		{
			if (!CityGuest() || Random.value >= FestivalSpeech.AnswerChance || !FestivalOn(out bool preparing) || preparing)
			{
				return(null);
			}
			string[] lines = FestivalSpeech.GuestAnswersFor(InMerchantParty(), CityLowOnFood());
			return(FestivalSpeech.Fill(LineMemory.ChooseFor(humanoid, lines), player.GetPlayerName()));
		}

		/// <summary>
		/// Picks a talk two of a city's vikings have about the Harvest Festival while their city prepares for it or holds
		/// it, now and then (see FestivalSpeech.TalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] FestivalTalk(VillageLife leader)
		{
			if (leader.village == null || !leader.village.IsCity() || Random.value >= FestivalSpeech.TalkChance || !leader.FestivalOn(out bool preparing))
			{
				return(null);
			}
			string[][] talks = FestivalSpeech.TalksFor(preparing, leader.CityLowOnFood());
			return(talks[Random.Range(0, talks.Length)]);
		}
	}
}
