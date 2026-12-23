using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Jarl with no Midsummer Crown, like one who took a dead Jarl's place, getting one from the wardrobe the
	/// city keeps them in - one past those kept for a wedding, which the Weaver crafts (see CityCrafts.CrownsWanted)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between the Jarl's looks for a crown, and when it next looks, in Time.time seconds
		/// </summary>
		private const float JarlCrownInterval = 30f;
		private float nextJarlCrownLook;

		/// <summary>
		/// Checks whether the viking is a city's Jarl with no Midsummer Crown of its own, whatever profession it stands in
		/// for today
		/// </summary>
		/// <returns>True when it is</returns>
		private bool LacksJarlCrown()
		{
			return(CityProfessions.OwnOf(nview.GetZDO()) == CityProfessions.Profession.Jarl && CityFestiveGear.Own(humanoid.GetInventory(), CityCrafts.Crown) == null);
		}

		/// <summary>
		/// Checks whether the Jarl of the viking's city lacks a crown (see LacksJarlCrown) - only one this client runs,
		/// since no other client has its inventory
		/// </summary>
		/// <returns>True when it does</returns>
		private bool CityJarlLacksCrown()
		{
			foreach (VillageLife other in All)
			{
				if (other != null && other.active && other.village == village && other.nview.IsOwner() && !other.humanoid.IsDead() && other.LacksJarlCrown())
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds the job fetching a city's Jarl with no crown one of their own, once the wardrobe holds one to spare (see
		/// CityCrafts.CrownToSpare) - looking every JarlCrownInterval seconds. The Jarl wears it by day from then on (see
		/// VikingCore.UpdateCrown)
		/// </summary>
		/// <returns>The job, or null when the viking needs no crown or there's none to spare</returns>
		private Job FindJarlCrownWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextJarlCrownLook || !LacksJarlCrown())
			{
				return(null);
			}
			nextJarlCrownLook = Time.time + JarlCrownInterval;
			if (!humanoid.GetInventory().HaveEmptySlot())
			{
				return(null);
			}
			List<Container> kept = CityFestiveGear.SourcesOf(UsableChests(), CityCrafts.Crown, null);
			Container source = Nearest(kept.FindAll((Container chest) => CityCrafts.CrownToSpare(CityChests.Held(chest, CityCrafts.Crown))));
			return((source != null) ? new CelebrationGearJob(this, source, CityCrafts.Crown, true, true) : null);
		}
	}
}
