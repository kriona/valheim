using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their profession's work, to players and to each other (see CityWorkSpeech)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking is one of a city's own, at home in it, and no guest
		/// </summary>
		/// <returns>True when it is</returns>
		private bool AtHomeInCity()
		{
			return(village != null && village.IsCity() && CityFolk.IsTownsfolk(nview.GetZDO()));
		}

		/// <summary>
		/// Gets the profession whose work the viking talks about - its own, while it isn't standing in for another's (see
		/// CityStandIns)
		/// </summary>
		/// <returns>The profession, or None for a viking standing in or that isn't its city's</returns>
		private CityProfessions.Profession TalksOfWork()
		{
			if (!AtHomeInCity())
			{
				return(CityProfessions.Profession.None);
			}
			CityProfessions.Profession own = CityProfessions.OwnOf(nview.GetZDO());
			return((CityProfessions.Of(nview.GetZDO()) == own) ? own : CityProfessions.Profession.None);
		}

		/// <summary>
		/// Picks a talk two of a city's vikings have about the work of the one that started it, now and then (see
		/// CityWorkSpeech.TalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] WorkTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= CityWorkSpeech.TalkChance || !partner.AtHomeInCity())
			{
				return(null);
			}
			return(LineMemory.Choose(CityWorkSpeech.TalksOf(leader.TalksOfWork()), VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Picks what a city's viking says to a player about its work, now and then (see CityWorkSpeech.ChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		private string WorkAnswer(string player)
		{
			if (Random.value >= CityWorkSpeech.ChatChance)
			{
				return(null);
			}
			string line = LineMemory.ChooseFor(humanoid, CityWorkSpeech.ChatOf(TalksOfWork()));
			return((line != null) ? line.Replace("{0}", player) : null);
		}
	}
}
