using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a city's crafters want that its quests go for (see CITIES.md's Keeping Warm, Weaver and Brewer) - keeping
	/// warm first, the frost resistance mead base while nothing in the city keeps the cold off and then wolf capes for
	/// the Adventurers, and after that the rest of what the Weaver, Tavernkeepers and Brewer keep. Each is worked back
	/// through ResourcePlanner, so a quest goes for the first thing it lacks, like thistle for the mead base or wolf pelts
	/// for the capes
	/// </summary>
	internal static class CityNeeds
	{
		/// <summary>
		/// Works out what a city wants to keep warm - one frost resistance mead base while nothing in its chests keeps the
		/// cold off and none is made or fermenting, and once something does, a wolf cape for every Adventurer
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="holdings">What it has</param>
		/// <returns>The item and how many it wants in all, or null when it wants nothing</returns>
		internal static KeyValuePair<string, int>? Warmth(Village village, VillageHoldings holdings)
		{
			if (!VillageLife.CityKeepsWarm(VillageLife.VillageChests(village)))
			{
				if (holdings.Count(CityWarmth.FrostBase) > 0 || CityBrewing.TavernFermenters(village).Exists((Fermenter fermenter) => fermenter.GetContent() == CityWarmth.FrostBase.GetStableHashCode()))
				{
					return(null);
				}
				return(new KeyValuePair<string, int>(CityWarmth.FrostBase, 1));
			}
			int capes = CapesWanted(CityCrafts.Target(CityCrafts.WolfCape), CapesOut(VillageQuests.ReadAll(village)));
			return((holdings.Count(CityCrafts.WolfCape) < capes) ? new KeyValuePair<string, int>(CityCrafts.WolfCape, capes) : (KeyValuePair<string, int>?)null);
		}

		/// <summary>
		/// Lists the rest of what a city's crafters keep that it holds fewer of than it keeps, each with how many it wants
		/// in all - the Weaver's and Tavernkeepers' crafts past the wolf capes (see CityCrafts), and the Brewer's mead
		/// bases
		/// </summary>
		/// <param name="holdings">What it has</param>
		/// <returns>Each item and how many it wants in all, in the order they're gone for</returns>
		internal static List<KeyValuePair<string, int>> Crafts(VillageHoldings holdings)
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			foreach (string item in new[] { CityCrafts.Crown, CityCrafts.Cap, CityCrafts.Horn, CityCrafts.Tankard })
			{
				Want(wanted, item, CityCrafts.Target(item), holdings.Count(item));
			}
			foreach (string meadBase in CityBrewing.Bases)
			{
				Want(wanted, meadBase, CityBrewing.BasesKept, holdings.Count(meadBase));
			}
			return(wanted);
		}

		/// <summary>
		/// Adds an item to a list of what's wanted when fewer are held than are kept
		/// </summary>
		/// <param name="wanted">The list, added to</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="kept">How many are kept</param>
		/// <param name="held">How many are held</param>
		internal static void Want(List<KeyValuePair<string, int>> wanted, string item, int kept, int held)
		{
			if (held < kept)
			{
				wanted.Add(new KeyValuePair<string, int>(item, kept));
			}
		}

		/// <summary>
		/// Counts the wolf capes out on quests - one for each Viking away on a quest to a freezing biome, who swapped their
		/// linen cape for one before they left (see CityWarmth.FreezingQuest)
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <returns>How many</returns>
		internal static int CapesOut(List<QuestRecord> records)
		{
			int capes = 0;
			foreach (QuestRecord record in records)
			{
				if (record.Phase == QuestPhase.Away && CityWarmth.FreezingQuest(record.QuestBiome))
				{
					capes += record.Members.Count;
				}
			}
			return(capes);
		}

		/// <summary>
		/// Works out how many wolf capes a city wants at home - what it keeps less those out on quests
		/// </summary>
		/// <param name="kept">How many it keeps</param>
		/// <param name="away">How many are out on quests</param>
		/// <returns>How many</returns>
		internal static int CapesWanted(int kept, int away)
		{
			return(System.Math.Max(0, kept - away));
		}
	}
}
