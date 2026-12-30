using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules of a city's second party for something it already has a quest out for (see QUESTS.md's Second Parties) -
	/// which quests send one, and when what's on its way home leaves the city short
	/// </summary>
	internal static class SecondParties
	{
		/// <summary>
		/// The most parties a city has out on the same quest for the same thing
		/// </summary>
		internal const int MostParties = 2;

		/// <summary>
		/// The quests for bosses, each fought by one party at a time
		/// </summary>
		private static readonly QuestKind[] Bosses = { QuestKind.KillEikthyr, QuestKind.KillElder, QuestKind.KillBonemass, QuestKind.KillModer, QuestKind.KillYagluth, QuestKind.KillQueen, QuestKind.KillFader };

		/// <summary>
		/// Checks whether a city ever sends a second party on a quest - on none for a boss, none that trades, none for
		/// sap, since the first party empties the extractors, and none for coins, which have their own rule (see
		/// GearTrips.GoesForMoreCoins)
		/// </summary>
		/// <param name="kind">The quest</param>
		/// <param name="item">What it's for, or "" or null</param>
		/// <returns>True when it does</returns>
		internal static bool Allows(QuestKind kind, string item)
		{
			return(kind != QuestKind.CollectSap && item != ResourceBook.Coins && !ResourceBook.IsTrade(kind) && System.Array.IndexOf(Bosses, kind) < 0);
		}

		/// <summary>
		/// Checks whether another party can join those on a quest - fewer than MostParties are on it, and each has set
		/// out, so what they bring home is known
		/// </summary>
		/// <param name="same">The city's quests of the same kind for the same thing</param>
		/// <returns>True when one can</returns>
		internal static bool CanJoin(List<QuestRecord> same)
		{
			return(same.Count < MostParties && same.TrueForAll((QuestRecord record) => record.Plans.Count > 0));
		}

		/// <summary>
		/// Works out how many of an item a city is still short of once all its quests are home, whichever of them bring it
		/// </summary>
		/// <param name="records">The city's quests</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="wanted">How many it's short of now</param>
		/// <returns>How many, never less than none</returns>
		internal static int StillShort(List<QuestRecord> records, string item, int wanted)
		{
			int coming = 0;
			foreach (QuestRecord record in records)
			{
				foreach (KeyValuePair<string, int> brought in VillageLife.QuestBringsHome(record))
				{
					coming += ((brought.Key == item) ? brought.Value : 0);
				}
			}
			return(System.Math.Max(0, wanted - coming));
		}
	}
}
