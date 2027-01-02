using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What an Ashlands city keeps of the plants and sap its cooks make its mages' food and feasts from, what of them its
	/// Merchants buy, and the hides they sell to pay for it (see ASHLANDS_CITIES.md's What the City Needs a Day) - the sap,
	/// magecaps and jotun puffs only the Mistlands have, 6 days of each so that two missed visits from a Mistlands trader
	/// leave enough, and the fiddleheads and smoke puffs its Foragers pick, a week or so of each
	/// </summary>
	internal static class AshlandsSupplies
	{
		/// <summary>
		/// The asksvin hides a city's hunts bring home, which it sells
		/// </summary>
		internal const string AsksvinHide = "AskHide";

		/// <summary>
		/// How much of each the Cookhouse keeps
		/// </summary>
		internal const int SapKept = 200;
		internal const int MagecapsKept = 60;
		internal const int JotunPuffsKept = 24;
		internal const int FiddleheadsKept = 200;
		internal const int SmokePuffsKept = 100;

		/// <summary>
		/// How many asksvin hides the city keeps on top of what its goal has set aside, a stack
		/// </summary>
		internal const int HidesKept = 50;

		/// <summary>
		/// What the city tops up to all it keeps whenever a trader has it, and how much that is - its cooks can't go without
		/// it, and nothing in the Ashlands gives it
		/// </summary>
		internal static readonly Dictionary<string, int> Bought = new Dictionary<string, int>
		{
			{ SapExtractors.Sap, SapKept },
			{ QuestLoot.Magecap, MagecapsKept },
			{ QuestLoot.JotunPuffs, JotunPuffsKept }
		};

		/// <summary>
		/// Works out how much of one of its supplies the city buys from a trader (see Bought)
		/// </summary>
		/// <param name="item">The supply's prefab name</param>
		/// <param name="held">How much the city has or is on its way home</param>
		/// <returns>How much, 0 while it has all it keeps and for anything else</returns>
		internal static int ToBuy(string item, int held)
		{
			return(Bought.TryGetValue(item, out int kept) ? System.Math.Max(0, kept - held) : 0);
		}

		/// <summary>
		/// Works out how many asksvin hides the city sells a trader - what its chests hold past what it keeps and what its
		/// goal has set aside
		/// </summary>
		/// <param name="held">How many its chests hold</param>
		/// <param name="aside">How many its goal has set aside (see VillageLife.GoalSetAside)</param>
		/// <returns>How many</returns>
		internal static int HidesToSell(int held, int aside)
		{
			return(TraderVillage.Surplus(held, HidesKept + aside));
		}
	}
}
