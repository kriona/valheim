using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How many of a village's own vikings a player has met - those who've greeted them (see VikingSpeech.Knows) - shown
	/// under the village's name at its fire (see VillageArea.HoverLine), and counted for a city's Player House (see
	/// CityPlayerHouse)
	/// </summary>
	internal static class VillageAcquaintances
	{
		/// <summary>
		/// How long a count shown at a fire is kept before it's counted again, in seconds, since the hover text is asked
		/// for every frame
		/// </summary>
		private const float RecountTime = 1f;

		/// <summary>
		/// The last count shown - the village and player it's for, when it was counted, how many of the village's vikings
		/// the player has met and how many there are
		/// </summary>
		private static Village countedVillage;
		private static long countedPlayer;
		private static float countedAt = -1f;
		private static int countedMet;
		private static int countedLiving;

		/// <summary>
		/// Lists the vikings this client has that live in a village, in and around it - for a city its townsfolk, and for
		/// a village the PC and NPC vikings that note it as theirs, leaving out one leaving it and a traveler, which only
		/// visits
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The vikings' ZDOs</returns>
		public static List<ZDO> Residents(Village village)
		{
			List<ZDO> zdos = new List<ZDO>();
			VillageRespawn.ZdosNear(village.Middle, village.Radius + Village.FarmReach, zdos);
			bool city = village.IsCity();
			List<ZDO> residents = new List<ZDO>();
			foreach (ZDO zdo in zdos)
			{
				if (!VikingCore.IsPlayerLikePrefab(zdo.GetPrefab()) || Utils.DistanceXZ(zdo.GetVec3(Village.VillageKey, Vector3.zero), village.Farm) > Village.FarmReach)
				{
					continue;
				}
				if (city ? !CityFolk.IsTownsfolk(zdo) : (zdo.GetBool(VillageFounding.LeavingKey) || Traveler.Is(zdo)))
				{
					continue;
				}
				residents.Add(zdo);
			}
			return(residents);
		}

		/// <summary>
		/// The line a village's fire shows under its name for the local player, counted again every RecountTime seconds
		/// (see Line)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The line, or null when there's no local player or the village has no vikings</returns>
		public static string HoverLine(Village village)
		{
			Player player = Player.m_localPlayer;
			if (player == null || village == null)
			{
				return(null);
			}
			long playerId = player.GetPlayerID();
			if (village != countedVillage || playerId != countedPlayer || countedAt < 0f || Time.time - countedAt >= RecountTime)
			{
				List<ZDO> residents = Residents(village);
				countedLiving = residents.Count;
				countedMet = residents.FindAll((ZDO zdo) => VikingSpeech.Knows(zdo, playerId)).Count;
				countedVillage = village;
				countedPlayer = playerId;
				countedAt = Time.time;
			}
			return(Line(countedMet, countedLiving, village.IsCity()));
		}

		/// <summary>
		/// Words how many of a village's vikings a player has met - none, some of them out of how many, or all - as
		/// townsfolk in a city
		/// </summary>
		/// <param name="met">How many they've met</param>
		/// <param name="living">How many live there</param>
		/// <param name="city">Whether the village is a city</param>
		/// <returns>The line, or null when no vikings live there</returns>
		internal static string Line(int met, int living, bool city)
		{
			if (living <= 0)
			{
				return(null);
			}
			if (met <= 0)
			{
				return("You haven't met any of the " + (city ? "townsfolk" : "villagers") + " yet.");
			}
			if (met >= living)
			{
				return("You've met everyone in this " + (city ? "city" : "village") + ".");
			}
			return((city ? "Townsfolk" : "Vikings") + " met: " + met + " of " + living);
		}
	}
}
