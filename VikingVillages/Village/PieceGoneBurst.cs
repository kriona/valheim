using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// Keeps many pieces going at once, like a wall falling or a house torn down, from flooding the log - the first
	/// Handful are written one by one, and the rest summed up by prefab and why they went (see PieceGone)
	/// </summary>
	internal class PieceGoneBurst
	{
		/// <summary>
		/// How many pieces of a burst are written one by one
		/// </summary>
		internal const int Handful = 6;

		/// <summary>
		/// How long after the last piece went a burst is over, in seconds
		/// </summary>
		internal const float Quiet = 5f;

		/// <summary>
		/// The longest pieces are summed up before the sum is written, in seconds, while the burst goes on
		/// </summary>
		internal const float Longest = 30f;

		/// <summary>
		/// How many pieces the burst has had, when the last one went and when the first one summed up did
		/// </summary>
		private int gone;
		private float lastAt = float.MinValue;
		private float summedFrom;

		/// <summary>
		/// The pieces summed up, by what they are and why they went, in the order each came first
		/// </summary>
		private readonly List<string> order = new List<string>();
		private readonly Dictionary<string, int> sums = new Dictionary<string, int>();

		/// <summary>
		/// Notes a piece going, summing it up when the burst has had its handful
		/// </summary>
		/// <param name="prefab">The piece's prefab name</param>
		/// <param name="why">Why it went</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when it's to be written on its own</returns>
		public bool Note(string prefab, string why, float now)
		{
			if (now - lastAt >= Quiet)
			{
				gone = 0;
			}
			lastAt = now;
			gone++;
			if (gone <= Handful)
			{
				return(true);
			}
			if (sums.Count == 0)
			{
				summedFrom = now;
			}
			string key = prefab + " " + why;
			if (!sums.TryGetValue(key, out int count))
			{
				order.Add(key);
			}
			sums[key] = count + 1;
			return(false);
		}

		/// <summary>
		/// Checks whether the pieces summed up are to be written - once the burst is over, or has gone on for Longest
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True when there are some and it's time</returns>
		public bool Due(float now)
		{
			return(sums.Count > 0 && (now - lastAt >= Quiet || now - summedFrom >= Longest));
		}

		/// <summary>
		/// Describes the pieces summed up and starts the sum over
		/// </summary>
		/// <returns>The description, like "12 more - 10x stake_wall fell for lack of support, 2x wood_gate wore down", or
		/// null when none were summed up</returns>
		public string Take()
		{
			if (sums.Count == 0)
			{
				return(null);
			}
			int total = 0;
			List<string> parts = new List<string>();
			foreach (string key in order)
			{
				total += sums[key];
				parts.Add(sums[key] + "x " + key);
			}
			order.Clear();
			sums.Clear();
			return(total + " more - " + string.Join(", ", parts));
		}
	}
}
