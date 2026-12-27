using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a traveler who's a PC Dvergr says, with their own lines in place of a traveling viking's (see
	/// DvergrTravelerSpeech) - they spend their visit as any traveler does (see ChooseTravelerJob), but for a city's
	/// nights, which they spend in a tavern's chair
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking is a Dvergr traveling alone, rather than with a wandering trader
		/// </summary>
		/// <returns>True when it is</returns>
		private bool DvergrGuest()
		{
			return(IsDvergr() && IsTraveler() && !InMerchantParty());
		}

		/// <summary>
		/// Checks whether the viking is a Dvergr of the Ashlands
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsAshlandsDvergr()
		{
			return(IsDvergr() && viking != null && viking.OfAshlands());
		}

		/// <summary>
		/// Says a line of its own as a traveler over its head, a Dvergr's as much as a viking's
		/// </summary>
		/// <param name="line">The line, or null for none</param>
		private void SayAsTraveler(string line)
		{
			if (!string.IsNullOrEmpty(line))
			{
				VillageDvergrSpeech.SayLine(humanoid, line, VikingSpeech.TalkTime, VikingSpeech.TalkCull);
			}
		}

		/// <summary>
		/// Picks what a Dvergr traveler says when a player they know talks to them - by day, what they muse about the
		/// village or city as well as their answers - or one of a trader's party (see DvergrPartyAnswer)
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anyone else or when none fits</returns>
		private string DvergrGuestAnswer(Player player)
		{
			if (DvergrOfParty())
			{
				return(DvergrPartyAnswer(player));
			}
			if (!DvergrGuest())
			{
				return(null);
			}
			TravelerSpeech.LineSet lines = TravelerLines();
			List<string> answers = new List<string>(IsNight() ? lines.NightAnswers : lines.DayAnswers);
			if (!IsNight())
			{
				answers.AddRange(AshlandsDvergrSpeech.For((village != null && village.IsCity()) ? DvergrTravelerSpeech.CityIdleTalk : DvergrTravelerSpeech.IdleTalk, IsAshlandsDvergr()));
			}
			return(TravelerSpeech.Pick(answers.ToArray(), TravelerValues(player.GetPlayerName())));
		}

		/// <summary>
		/// Picks how a Dvergr traveler, or one of a trader's party, greets a player they've never met, before giving their
		/// name
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null for anyone else</returns>
		private string DvergrGuestGreeting(Player player)
		{
			if (DvergrOfParty())
			{
				return(MerchantSpeech.Pick(PartyLines(IsMerchant() ? DvergrMerchantSpeech.MerchantGreets : DvergrMerchantSpeech.GuardGreets), MerchantValues(player.GetPlayerName())));
			}
			return(DvergrGuest() ? TravelerSpeech.Pick(AshlandsDvergrSpeech.For(DvergrTravelerSpeech.Greets, IsAshlandsDvergr()), TravelerValues(player.GetPlayerName())) : null);
		}

		/// <summary>
		/// Picks what a viking or Dvergr shouts at a city's closed gate (see CityGates)
		/// </summary>
		/// <returns>The line, or null when none fits</returns>
		private string GateShout()
		{
			if (IsDvergr() && IsTraveler() && !headingOut)
			{
				bool ashlands = IsAshlandsDvergr();
				return(EnvoySpeech.Pick(AshlandsDvergrSpeech.For(EnvoySpeech.DvergrGateCalls, ashlands), EnvoySpeech.Values("", VillageNames.Get(village), "", "", ashlands)));
			}
			return(LineMemory.ChooseFor(humanoid, (headingOut ? CityGates.LetMeOut : CityGates.LetMeIn)));
		}

		/// <summary>
		/// Picks a talk between a Dvergr traveler and one of the village's vikings - a city's Jarl welcoming them first (see
		/// WelcomeTalk)
		/// </summary>
		/// <param name="leader">The one that started the talk</param>
		/// <param name="partner">The one it talks to</param>
		/// <returns>The talk's lines, or null for any other two, like two Dvergr or two travelers</returns>
		private static string[] DvergrGuestTalk(VillageLife leader, VillageLife partner)
		{
			if (leader.DvergrGuest() && !partner.IsDvergr() && !partner.IsTraveler())
			{
				return(TravelerSpeech.PickTalk(leader.TravelerLines().TravelerTalks, leader.TravelerValues("")));
			}
			if (partner.DvergrGuest() && !leader.IsDvergr() && !leader.IsTraveler())
			{
				return(WelcomeTalk(leader, partner) ?? TravelerSpeech.PickTalk(partner.TravelerLines().VillagerTalks, partner.TravelerValues("")));
			}
			return(null);
		}
	}
}
