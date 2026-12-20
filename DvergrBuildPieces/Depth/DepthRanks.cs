using System;
using System.Collections.Generic;
using System.Globalization;

namespace DvergrBuildPieces
{
	/// <summary>
	/// The ranks set in the Ranks setting - which build pieces are drawn in front of others where they overlap, by
	/// prefab name, like "piece_dvergr_pole:2, wood_beam*:1". A name ending in * covers every prefab starting with what
	/// comes before it, and a piece no entry covers is rank 0
	/// </summary>
	internal sealed class DepthRanks
	{
		/// <summary>
		/// The highest rank a piece can be given, keeping the most a piece is pushed out to a few centimeters
		/// </summary>
		public const int MaxRank = 10;

		/// <summary>
		/// The rank of each prefab named in full
		/// </summary>
		private readonly Dictionary<string, int> named = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// The rank of each name ending in *, by what comes before the *, the longest first so the most exact one wins
		/// </summary>
		private readonly List<KeyValuePair<string, int>> starts = new List<KeyValuePair<string, int>>();

		/// <summary>
		/// Reads the Ranks setting - entries split by commas, semicolons or line breaks, each a prefab name, a colon or
		/// an equals sign, and a whole number from 0 to MaxRank
		/// </summary>
		/// <param name="text">The setting's text</param>
		/// <param name="problems">Given a line for each entry that couldn't be read, or whose rank was out of range</param>
		/// <returns>The ranks</returns>
		public static DepthRanks Parse(string text, List<string> problems)
		{
			DepthRanks ranks = new DepthRanks();
			if (string.IsNullOrEmpty(text))
			{
				return(ranks);
			}
			foreach (string part in text.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
			{
				string entry = part.Trim();
				if (entry.Length == 0)
				{
					continue;
				}
				int split = entry.IndexOfAny(new[] { ':', '=' });
				if (split < 0)
				{
					problems.Add("\"" + entry + "\" has no rank - write it like wood_beam:1");
					continue;
				}
				string name = entry.Substring(0, split).Trim();
				string number = entry.Substring(split + 1).Trim();
				if (name.Length == 0 || name == "*")
				{
					problems.Add("\"" + entry + "\" has no prefab name");
					continue;
				}
				if (!int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rank))
				{
					problems.Add("\"" + entry + "\" has no whole number for its rank");
					continue;
				}
				if (rank < 0 || rank > MaxRank)
				{
					int kept = ((rank < 0) ? 0 : MaxRank);
					problems.Add("\"" + entry + "\" is outside 0 to " + MaxRank + ", so " + kept + " is used");
					rank = kept;
				}
				ranks.Add(name, rank);
			}
			ranks.starts.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
			return(ranks);
		}

		/// <summary>
		/// Notes one entry's rank, a later entry for the same name taking its place
		/// </summary>
		/// <param name="name">The prefab name, or the start of one followed by *</param>
		/// <param name="rank">Its rank</param>
		private void Add(string name, int rank)
		{
			if (!name.EndsWith("*", StringComparison.Ordinal))
			{
				named[name] = rank;
				return;
			}
			string start = name.Substring(0, name.Length - 1);
			starts.RemoveAll(entry => entry.Key.Equals(start, StringComparison.OrdinalIgnoreCase));
			starts.Add(new KeyValuePair<string, int>(start, rank));
		}

		/// <summary>
		/// The rank of a piece - its own name's entry, or else the entry ending in * that matches the most of it
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <returns>Its rank, or 0 when no entry covers it</returns>
		public int RankOf(string prefab)
		{
			if (named.TryGetValue(prefab, out int rank))
			{
				return(rank);
			}
			foreach (KeyValuePair<string, int> entry in starts)
			{
				if (prefab.StartsWith(entry.Key, StringComparison.OrdinalIgnoreCase))
				{
					return(entry.Value);
				}
			}
			return(0);
		}
	}
}
