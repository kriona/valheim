using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// What the test log counts of a village's progress toward its goals (see GoalLedger)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// What Haldor sells the vikings, by the quest that buys it, in the order the log lists them
		/// </summary>
		private static readonly KeyValuePair<QuestKind, string>[] GoalPurchases =
		{
			new KeyValuePair<QuestKind, string>(QuestKind.BuyBelt, "belts"),
			new KeyValuePair<QuestKind, string>(QuestKind.BuyCirclet, "circlets"),
			new KeyValuePair<QuestKind, string>(QuestKind.BuyWiderPockets, "wider pockets"),
			new KeyValuePair<QuestKind, string>(QuestKind.BuyDeeperPockets, "deeper pockets")
		};

		/// <summary>
		/// Counts how far a village has come - its wood against what its chests keep, the quality of its PC vikings' gear,
		/// how many vikings have each thing Haldor sells that a village in its biome can buy, by the rules it shops by (see
		/// VillageQuests.MeantFor), and its coins for them. A piece the Smith holds to upgrade counts too
		/// </summary>
		/// <param name="village">The village, wholly loaded</param>
		/// <returns>The count, without its goal</returns>
		internal static GoalTally CountGoals(Village village)
		{
			VillageHoldings holdings = HoldingsOf(village);
			List<Character> vikings = village.Vikings();
			CityLedger ledger = CityLedger.Of(village);
			GoalTally tally = new GoalTally
			{
				Wood = holdings.Count(CityNeeds.Wood),
				WoodWanted = ((ledger != null) ? CityLedger.Get(ledger.Kept, CityNeeds.Wood) : 0),
				Budget = holdings.GearBudget,
				Vikings = vikings.Count,
				Away = VillageQuests.AwayCount(village, vikings.ConvertAll((Character viking) => viking.m_nview.GetZDO()))
			};
			foreach (Character viking in vikings)
			{
				if (viking is Humanoid humanoid)
				{
					CountGear(tally, humanoid);
				}
			}
			ResourceBook book = ResourceBookGame.Get();
			foreach (KeyValuePair<QuestKind, string> purchase in GoalPurchases)
			{
				QuestRule rule = book.RuleOf(purchase.Key);
				if (rule == null || holdings.Biome < rule.MinBiome)
				{
					continue;
				}
				GoalTally.Share share = new GoalTally.Share();
				foreach (Character viking in vikings)
				{
					if (viking is Humanoid humanoid && VillageQuests.MeantFor(purchase.Key, humanoid))
					{
						share.Add(VillageQuests.HasBought(purchase.Key, humanoid));
					}
				}
				tally.Bought.Add(new KeyValuePair<string, GoalTally.Share>(purchase.Value, share));
			}
			return(tally);
		}

		/// <summary>
		/// Counts a viking's gear that can be upgraded - a PC viking's own, worn or not, and what a Smith holds to upgrade
		/// for another (see StillWanted)
		/// </summary>
		/// <param name="tally">The count, added to</param>
		/// <param name="humanoid">The viking</param>
		private static void CountGear(GoalTally tally, Humanoid humanoid)
		{
			bool pc = !VikingCore.IsNPCViking(humanoid);
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				bool own = pc && !VikingItems.IsCarried(item) && !VikingItems.IsProp(item);
				if ((own || IsCarriedFor(item, CarryOrder)) && item.m_dropPrefab != null && item.m_shared.m_maxQuality > 1 && CraftedGearKind(item) != null && CraftRecipe(PrefabNames.Of(item.m_dropPrefab)) != null)
				{
					tally.AddGear(item.m_quality, item.m_shared.m_maxQuality);
				}
			}
		}
	}
}
