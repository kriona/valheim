using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a wandering trader or their guard says when they're an NPC or PC Dvergr, in place of a party of vikings' lines
	/// (see DvergrMerchantSpeech) - they spend their visit as any party does (see ChooseMerchantJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Checks whether the viking is a Dvergr of a wandering trader's party
		/// </summary>
		/// <returns>True when it is</returns>
		private bool DvergrOfParty()
		{
			return(IsDvergr() && InMerchantParty());
		}

		/// <summary>
		/// Gets a set of a Dvergr party's lines as this one says them - the Ashlands' own for one from there, and without
		/// those about the cart when they came through a portal
		/// </summary>
		/// <param name="lines">The lines</param>
		/// <returns>The lines it can say</returns>
		private string[] PartyLines(string[] lines)
		{
			return(DvergrMerchantSpeech.Keep(AshlandsDvergrSpeech.For(lines, DvergrHome()), CamePortal()));
		}

		/// <summary>
		/// Gets a set of a Dvergr party's talks as this one has them (see PartyLines)
		/// </summary>
		/// <param name="talks">The talks</param>
		/// <returns>The talks it can have</returns>
		private string[][] PartyTalks(string[][] talks)
		{
			return(DvergrMerchantSpeech.Keep(AshlandsDvergrSpeech.For(talks, DvergrHome()), CamePortal()));
		}

		/// <summary>
		/// Picks what a Dvergr trader or guard says when a player they know talks to them - the trader putting them off
		/// while in danger, either now and then about the city's Harvest Festival or its hard times, and otherwise about
		/// the road and the trade, and by day what they grumble to themselves
		/// </summary>
		/// <param name="player">The player</param>
		/// <returns>The line, or null when none fits</returns>
		private string DvergrPartyAnswer(Player player)
		{
			bool trader = IsMerchant();
			Dictionary<string, string> values = MerchantValues(player.GetPlayerName());
			if (trader && InDanger())
			{
				return(MerchantSpeech.Pick(PartyLines(DvergrMerchantSpeech.MerchantDangerAnswers), values));
			}
			string[] city = DvergrPartyCityAnswers(trader);
			if (city != null)
			{
				return(MerchantSpeech.Pick(PartyLines(city), values));
			}
			List<string> answers = new List<string>(trader ? DvergrMerchantSpeech.MerchantAnswersFor(nview.GetZDO().GetInt(PCDvergr.Key, 0), CamePortal(), PCDvergr.PastMistlands(DvergrHome())) : PartyLines(DvergrMerchantSpeech.GuardAnswers));
			if (!IsNight())
			{
				answers.AddRange(PartyLines(trader ? DvergrMerchantSpeech.MerchantIdleTalk : DvergrMerchantSpeech.GuardIdleTalk));
			}
			return(MerchantSpeech.Pick(answers.ToArray(), values));
		}

		/// <summary>
		/// Picks the lines a Dvergr trader or guard answers a player from about their city - on the Harvest Festival's day
		/// about the festival FestivalSpeech.AnswerChance of the time, and in a city low on food about its hard times
		/// MerchantSpeech.LowFoodAnswerChance of the time
		/// </summary>
		/// <param name="trader">Whether it's the trader</param>
		/// <returns>The lines, or null for its other answers</returns>
		private string[] DvergrPartyCityAnswers(bool trader)
		{
			if (!CityGuest())
			{
				return(null);
			}
			bool low = CityLowOnFood();
			if (Random.value < FestivalSpeech.AnswerChance && FestivalOn(out bool preparing) && !preparing)
			{
				return(low ? DvergrMerchantSpeech.FestivalLowAnswers : DvergrMerchantSpeech.FestivalStockedAnswers);
			}
			if (low && Random.value < MerchantSpeech.LowFoodAnswerChance)
			{
				return(trader ? DvergrMerchantSpeech.LowFoodMerchantAnswers : DvergrMerchantSpeech.LowFoodGuardAnswers);
			}
			return(null);
		}

		/// <summary>
		/// Picks a talk with a Dvergr of a trader's party in it - one the two of a party have, a party of
		/// vikings' when only one of them is a Dvergr, one either starts with a viking of the village, or one a viking of
		/// the village starts with either, a city's Jarl welcoming the trader first (see WelcomeTalk)
		/// </summary>
		/// <param name="leader">The one that started the talk</param>
		/// <param name="partner">The one it talks to</param>
		/// <returns>The talk's lines, or null for any other two</returns>
		private static string[] DvergrPartyTalk(VillageLife leader, VillageLife partner)
		{
			if (leader.DvergrOfParty() && partner.DvergrOfParty())
			{
				if (!leader.IsMerchant() && !partner.IsMerchant())
				{
					return(MerchantSpeech.PickTalk(leader.PartyTalks(DvergrMerchantSpeech.FellowGuardTalks), leader.MerchantValues("")));
				}
				return(MerchantSpeech.PickTalk(leader.PartyTalks(leader.IsMerchant() ? DvergrMerchantSpeech.MerchantPartyTalks : DvergrMerchantSpeech.GuardPartyTalks), leader.MerchantValues("")));
			}
			if ((leader.DvergrOfParty() && partner.InMerchantParty()) || (partner.DvergrOfParty() && leader.InMerchantParty()))
			{
				return(MerchantTalk(leader, partner));
			}
			if (leader.DvergrOfParty() && !partner.IsDvergr() && !partner.IsTraveler())
			{
				return(MerchantSpeech.PickTalk(leader.PartyTalks(leader.IsMerchant() ? DvergrMerchantSpeech.MerchantTalks : DvergrMerchantSpeech.GuardTalks), leader.MerchantValues("")));
			}
			if (partner.DvergrOfParty() && !leader.IsDvergr() && !leader.IsTraveler())
			{
				return(WelcomeTalk(leader, partner) ?? MerchantSpeech.PickTalk(partner.PartyTalks(partner.IsMerchant() ? DvergrMerchantSpeech.VillagerMerchantTalks : DvergrMerchantSpeech.VillagerGuardTalks), partner.MerchantValues("")));
			}
			return(null);
		}
	}
}
