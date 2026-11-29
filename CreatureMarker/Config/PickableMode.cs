using System;
using System.Collections.Generic;

namespace CreatureMarker
{
	/// <summary>
	/// What All Pickables marks - nothing, only treasure, or everything that can be picked
	/// </summary>
	internal enum PickableMode
	{
		Off,
		Treasure,
		All,
	}

	/// <summary>
	/// Reads and writes All Pickables' true/false/Treasure value, and tells treasure from the other things that can be
	/// picked
	/// </summary>
	internal static class PickableModes
	{
		public const string TreasureText = "Treasure";

		/// <summary>
		/// The prefab names of the cores that sit on stands in dungeons, which can't be sold but are found like treasure
		/// </summary>
		private static readonly HashSet<string> coreItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"SurtlingCore",
			"BlackCore",
			"MoltenCore",
			"FrostCore",
		};

		/// <summary>
		/// Parses an All Pickables value, ignoring case
		/// </summary>
		/// <param name="text">true, false or Treasure, or null</param>
		/// <returns>The mode, or null for a missing value or one that doesn't parse</returns>
		public static PickableMode? Parse(string text)
		{
			if (text == null)
			{
				return(null);
			}
			text = text.Trim();
			if (string.Equals(text, TreasureText, StringComparison.OrdinalIgnoreCase))
			{
				return(PickableMode.Treasure);
			}
			if (bool.TryParse(text, out bool value))
			{
				return((value ? PickableMode.All : PickableMode.Off));
			}
			return(null);
		}

		/// <summary>
		/// The text a mode is written as
		/// </summary>
		/// <param name="mode">The mode</param>
		/// <returns>true, false or Treasure</returns>
		public static string Format(PickableMode mode)
		{
			if (mode == PickableMode.Treasure)
			{
				return(TreasureText);
			}
			return(((mode == PickableMode.All) ? "true" : "false"));
		}

		/// <summary>
		/// Whether an item found by picking counts as treasure - a valuable the game lets you sell, like coins, amber,
		/// pearls, rubies, necklaces and gemstones, or a core like a surtling core
		/// </summary>
		/// <remarks>
		/// Valuables are the items with a value, as Inventory.GetValuableItems picks out the ones Haldor buys
		/// </remarks>
		/// <param name="prefabName">The item's prefab name, like SurtlingCore</param>
		/// <param name="value">The item's value in coins, its m_shared.m_value</param>
		/// <returns>True for treasure</returns>
		public static bool IsTreasureItem(string prefabName, int value)
		{
			return(value > 0 || (prefabName != null && coreItems.Contains(prefabName)));
		}
	}
}
