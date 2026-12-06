using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What an NPC viking offers a player for its village (see VillageLife.PlayerTradeOffer), or a city's Merchant in
	/// its shop (see VillageLife.ShopOffer) - what it sells and what it wants, each in sets at a price, and the coins it
	/// has to pay with - written to one string to send between clients
	/// </summary>
	/// <remarks>
	/// The string is the coins on its first line, then what it sells and what it wants on a line each, every item as
	/// "prefab,set,price,sets,count" with ";" between them. Prefab names never hold any of these
	/// </remarks>
	internal class VillageTradeOffer
	{
		/// <summary>
		/// One item of the offer - its prefab, how many a set is, what a set costs, how many whole sets are offered and
		/// how many of the item in all, which a city's shop trades one at a time - or 0 for its whole sets (see Total)
		/// </summary>
		internal class Line
		{
			public string Prefab;
			public int Set;
			public int Price;
			public int Sets;
			public int Count;

			/// <summary>
			/// How many of the item are offered in all - its count, or its whole sets' worth when it has none
			/// </summary>
			public int Total
			{
				get
				{
					return((Count > 0) ? Count : Sets * Set);
				}
			}
		}

		/// <summary>
		/// What the viking sells, what it wants, and the coins it has to pay for what it wants
		/// </summary>
		public readonly List<Line> Sells = new List<Line>();
		public readonly List<Line> Wants = new List<Line>();
		public int Coins;

		/// <summary>
		/// Checks whether the offer has nothing to trade either way
		/// </summary>
		/// <returns>True when it has nothing</returns>
		public bool IsEmpty()
		{
			return(Sells.Count == 0 && Wants.Count == 0);
		}

		/// <summary>
		/// Finds one of a list's items by its prefab
		/// </summary>
		/// <param name="lines">The list</param>
		/// <param name="prefab">The item's prefab</param>
		/// <returns>The item, or null when the list doesn't have it</returns>
		public static Line Find(List<Line> lines, string prefab)
		{
			return(lines.Find((Line line) => line.Prefab == prefab));
		}

		/// <summary>
		/// Works out how many sets of something it wants the viking offers to buy - as many as it wants, its coins pay for
		/// and it has room to carry
		/// </summary>
		/// <param name="wanted">How many sets it wants</param>
		/// <param name="coins">The coins it has</param>
		/// <param name="price">What a set costs</param>
		/// <param name="room">How many of the item it has room to carry</param>
		/// <param name="set">How many a set is</param>
		/// <returns>How many sets</returns>
		internal static int WantedSets(int wanted, int coins, int price, int room, int set)
		{
			int sets = Mathf.Min(wanted, room / Mathf.Max(1, set));
			if (price > 0)
			{
				sets = Mathf.Min(sets, coins / price);
			}
			return(Mathf.Max(0, sets));
		}

		/// <summary>
		/// Writes the offer to a string
		/// </summary>
		/// <returns>The string</returns>
		public string Write()
		{
			return(Coins + "\n" + WriteLines(Sells) + "\n" + WriteLines(Wants));
		}

		/// <summary>
		/// Writes a list's items as "prefab,set,price,sets,count" with ";" between them
		/// </summary>
		/// <param name="lines">The list</param>
		/// <returns>The items written</returns>
		private static string WriteLines(List<Line> lines)
		{
			StringBuilder text = new StringBuilder();
			foreach (Line line in lines)
			{
				if (text.Length > 0)
				{
					text.Append(';');
				}
				text.Append(line.Prefab).Append(',').Append(line.Set).Append(',').Append(line.Price).Append(',').Append(line.Sets).Append(',').Append(line.Total);
			}
			return(text.ToString());
		}

		/// <summary>
		/// Reads an offer from a string Write made, leaving out any item it can't read
		/// </summary>
		/// <param name="text">The string</param>
		/// <returns>The offer</returns>
		public static VillageTradeOffer Read(string text)
		{
			VillageTradeOffer offer = new VillageTradeOffer();
			string[] parts = (text ?? "").Split('\n');
			if (parts.Length > 0 && int.TryParse(parts[0], out int coins))
			{
				offer.Coins = Mathf.Max(0, coins);
			}
			if (parts.Length > 1)
			{
				ReadLines(parts[1], offer.Sells);
			}
			if (parts.Length > 2)
			{
				ReadLines(parts[2], offer.Wants);
			}
			return(offer);
		}

		/// <summary>
		/// Reads a list's items written by WriteLines, leaving out any it can't read or with nothing offered - an item
		/// without its count offers its whole sets
		/// </summary>
		/// <param name="text">The items written</param>
		/// <param name="lines">The list to add them to</param>
		private static void ReadLines(string text, List<Line> lines)
		{
			foreach (string item in text.Split(';'))
			{
				string[] fields = item.Split(',');
				if ((fields.Length != 4 && fields.Length != 5) || fields[0].Length == 0)
				{
					continue;
				}
				if (!int.TryParse(fields[1], out int set) || !int.TryParse(fields[2], out int price) || !int.TryParse(fields[3], out int sets) || set <= 0 || price < 0 || sets < 0)
				{
					continue;
				}
				int count = sets * set;
				if (fields.Length == 5 && !int.TryParse(fields[4], out count))
				{
					continue;
				}
				if (count <= 0)
				{
					continue;
				}
				lines.Add(new Line { Prefab = fields[0], Set = set, Price = price, Sets = sets, Count = count });
			}
		}
	}
}
