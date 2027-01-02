using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's vikings say of their profession's work, to players and to each other (see CityWorkSpeech), and those
	/// of an Ashlands city of living there (see AshlandsCitySpeech)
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
			CityProfessions.Profession work = leader.TalksOfWork();
			return(LineMemory.Choose((leader.InAshlandsCity() ? AshlandsCitySpeech.TalksOf(work) : CityWorkSpeech.TalksOf(work)), VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Checks whether the viking is one of an Ashlands city's own, at home in it
		/// </summary>
		/// <returns>True when it is</returns>
		private bool InAshlandsCity()
		{
			return(AtHomeInCity() && CityKind.BaseOf(village) == CityKind.Ashlands);
		}

		/// <summary>
		/// Picks a talk two of an Ashlands city's vikings have about living there, now and then (see
		/// AshlandsCitySpeech.TalkChance)
		/// </summary>
		/// <param name="leader">The viking that started the talk</param>
		/// <param name="partner">The viking it talks to</param>
		/// <returns>The talk's lines, or null for a talk about anything else</returns>
		private static string[] AshlandsLifeTalk(VillageLife leader, VillageLife partner)
		{
			if (Random.value >= AshlandsCitySpeech.TalkChance || !leader.InAshlandsCity() || !partner.AtHomeInCity())
			{
				return(null);
			}
			return(LineMemory.Choose(AshlandsCitySpeech.LifeTalks, VikingSpeech.FirstLine));
		}

		/// <summary>
		/// Picks what one of an Ashlands city's vikings says to a player about living there, now and then (see
		/// AshlandsCitySpeech.ChatChance)
		/// </summary>
		/// <param name="player">The player's name</param>
		/// <returns>The line, or null when it says something else</returns>
		private string AshlandsLifeAnswer(string player)
		{
			if (Random.value >= AshlandsCitySpeech.ChatChance || !InAshlandsCity())
			{
				return(null);
			}
			return(LineMemory.ChooseFor(humanoid, AshlandsCitySpeech.LifeChat)?.Replace("{0}", player));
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
			CityProfessions.Profession work = TalksOfWork();
			string line = LineMemory.ChooseFor(humanoid, (InAshlandsCity() ? AshlandsCitySpeech.ChatOf(work) : CityWorkSpeech.ChatOf(work)));
			return((line != null) ? line.Replace("{0}", player) : null);
		}
	}
}
