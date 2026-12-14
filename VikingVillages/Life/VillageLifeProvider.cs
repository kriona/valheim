using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A village Provider's food work (see VillageProviders) - getting and making the village's food ahead of its
	/// upkeep until its chests are well stocked
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// The chores a Provider takes on itself rather than leaving them to an NPC viking (see LeavesToNPC), by their
		/// names in NPCFirst
		/// </summary>
		private static readonly HashSet<string> ProviderChores = new HashSet<string> { "Cook", "Meal", "Farm", "Feed", "Forage", "Slaughter" };

		/// <summary>
		/// The jobs only a few vikings of a village do at once that a Provider takes a place at first - counting only the
		/// other Providers doing it, rather than every viking (see OtherDoing)
		/// </summary>
		private static readonly HashSet<int> ProviderFirstKeys = new HashSet<int> { HuntingKey, ForagingKey, FarmingKey };

		/// <summary>
		/// Checks whether the viking is one of its village's Providers - never in a city, which has its professions
		/// </summary>
		/// <returns>True when it is</returns>
		private bool IsProvider()
		{
			return(village != null && !village.IsCity() && VillageProviders.IsProvider(humanoid));
		}

		/// <summary>
		/// Checks whether the viking is a Provider that takes a chore on itself rather than leaving it to an NPC viking
		/// </summary>
		/// <param name="chore">The chore's name, like "Cook" (see NPCFirst)</param>
		/// <returns>True when it does</returns>
		private bool ProvidesChore(string chore)
		{
			return(ProviderChores.Contains(chore) && IsProvider());
		}

		/// <summary>
		/// Checks whether the viking is a Provider that takes a place at a job only a few do at once ahead of the
		/// village's other vikings (see ProviderFirstKeys)
		/// </summary>
		/// <param name="key">The job's mark</param>
		/// <returns>True when it does</returns>
		private bool ProvidesFirst(int key)
		{
			return(ProviderFirstKeys.Contains(key) && IsProvider());
		}

		/// <summary>
		/// Finds a Provider's food work by day while the village's chests aren't well stocked (see FoodPlenty) - the
		/// fields to tend (see FindFarmWork), then hungry hens to feed (see FindFeedWork), then for a PC viking prey that
		/// drops food to hunt (see FindProviderHunt), then something to forage. Cooking and meals at the cauldron come
		/// earlier in the viking's work, and hunting and slaughtering while the village is short of food in FindFoodWork
		/// </summary>
		/// <returns>The job, or null when it isn't a Provider or there's nothing to do</returns>
		private Job FindProviderWork()
		{
			if (!IsProvider() || IsNight() || IsDusk() || FoodPlenty(village))
			{
				return(null);
			}
			Job farm = FindFarmWork();
			if (farm != null)
			{
				return(farm);
			}
			Job feed = FindFeedWork();
			if (feed != null)
			{
				return(feed);
			}
			Job hunt = FindProviderHunt();
			if (hunt != null)
			{
				return(hunt);
			}
			if (!OtherDoing(ForagingKey) && (FindHive() != null || FindForage(null, out Vector3 _) != null))
			{
				return(new ForageJob(this));
			}
			return(null);
		}

		/// <summary>
		/// Finds prey that drops food for a Provider to hunt - leading a hunting party for it from the Plains on, or
		/// alone the prey it hunts alone - when it's a PC viking that isn't wounded
		/// </summary>
		/// <returns>The job, or null when it may not hunt or there's no such prey</returns>
		private Job FindProviderHunt()
		{
			if (Peaceful() || Wounded() || OtherDoing(HuntingKey) || !MayHunt(out bool archer))
			{
				return(null);
			}
			if (CanLeadParty(null, true))
			{
				Job led = LeadParty(null, true);
				if (led != null)
				{
					return(led);
				}
			}
			return(((FindPrey(archer, null, false, false, true) != null) ? new HuntJob(this, archer, null, false, null, true) : null));
		}
	}
}
