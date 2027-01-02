using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// What a Deep North city keeps of the crops its farm in the Meadows grows, what it buys of them when it runs short, and
	/// the hides and sinew from its hunts that it sells (see DEEP_NORTH_CITIES.md's What the City Needs a Day)
	/// </summary>
	internal static class DeepNorthSupplies
	{
		/// <summary>
		/// What its moose and seals give beside the meat and blubber, which it sells
		/// </summary>
		internal const string MooseHide = "MooseHide";
		internal const string MooseSinew = "MooseSinew";
		internal const string SealPelt = "SealHide";

		/// <summary>
		/// How much of each crop it keeps for its cooks, about 6 days of each, the oats counting those ground into flour
		/// </summary>
		internal const int PoteitrKept = 200;
		internal const int OatsKept = 150;
		internal const int KaleKept = 120;

		/// <summary>
		/// How much of each crop is 3 days' worth - with less of any, a trader from the Deep North comes the next day (see
		/// MerchantEvent.SupplierDue), and the city buys that crop
		/// </summary>
		internal static readonly Dictionary<string, int> Low = new Dictionary<string, int>
		{
			{ CityFood.Poteitr, 96 },
			{ CityFood.Oat, 72 },
			{ CityFood.Kale, 60 }
		};

		/// <summary>
		/// How much of each crop the city tops up to once it's short of it
		/// </summary>
		private static readonly Dictionary<string, int> Kept = new Dictionary<string, int>
		{
			{ CityFood.Poteitr, PoteitrKept },
			{ CityFood.Oat, OatsKept },
			{ CityFood.Kale, KaleKept }
		};

		/// <summary>
		/// Counts how much of a crop the city has or is bringing home, the oats with those ground into flour
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="crop">The crop's prefab name</param>
		/// <returns>How much</returns>
		internal static int Held(CityLedger ledger, string crop)
		{
			return(MistlandsSupplies.Held(ledger, crop) + ((crop == CityFood.Oat) ? MistlandsSupplies.Held(ledger, CityFood.OatFlour) : 0));
		}

		/// <summary>
		/// Works out how much of a crop the city buys from a trader - none until it has under 3 days of it, since its farm
		/// grows all it eats, and then all it has room for
		/// </summary>
		/// <param name="crop">The crop's prefab name</param>
		/// <param name="held">How much the city has (see Held)</param>
		/// <returns>How much, 0 for anything else</returns>
		internal static int ToBuy(string crop, int held)
		{
			return((Low.TryGetValue(crop, out int low) && held < low) ? Kept[crop] - held : 0);
		}

		/// <summary>
		/// Checks whether the city has under 3 days of any of its crops
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>True when it has</returns>
		internal static bool Short(CityLedger ledger)
		{
			foreach (string crop in Low.Keys)
			{
				if (ToBuy(crop, Held(ledger, crop)) > 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether an item is one of the hides or sinew the city sells, past a stack of each and what its goal has set
		/// aside (see AshlandsSupplies.HidesToSell)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Sells(string item)
		{
			return(item == MooseHide || item == MooseSinew || item == SealPelt);
		}
	}
}
