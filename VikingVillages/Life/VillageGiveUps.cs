using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What the vikings a client runs have all given up on reaching - loot, a bush, a chest, a piece or a missing piece
	/// they set out to build back - once Tries
	/// tries by at least Vikings of them have failed within Window, so every viking leaves it alone for AvoidTime,
	/// longer each time they give up on it again, up to AvoidMax, rather than each of them walking to it and failing
	/// again as soon as it's forgotten its own try
	/// </summary>
	/// <remarks>
	/// The times are passed in, so the counting can be tested outside the game. One made for a single viking, needing
	/// tries by only that one, is what that viking alone has given up on
	/// </remarks>
	internal class VillageGiveUps
	{
		/// <summary>
		/// How many failed tries, by how many different vikings at least, within how many seconds, make them all give up
		/// on something
		/// </summary>
		public const int Tries = 3;
		public const int Vikings = 2;
		public const float Window = 600f;

		/// <summary>
		/// How long the vikings leave something alone the first time they all give up on it, and the longest they leave
		/// it alone after giving up on it again and again, in seconds
		/// </summary>
		public const float AvoidTime = 1800f;
		public const float AvoidMax = 7200f;

		/// <summary>
		/// The failed tries at something since the count began, by whom, when the count began, until when it's left
		/// alone, and how many times the vikings have given up on it
		/// </summary>
		private class Record
		{
			public float Since;
			public int Tries;
			public readonly HashSet<ZDOID> Vikings = new HashSet<ZDOID>();
			public float Until;
			public int Strikes;
		}

		private readonly Dictionary<ZDOID, Record> records = new Dictionary<ZDOID, Record>();

		/// <summary>
		/// The same for missing pieces, which have no ZDO, by where they were noted (see VillageLife.RecordKey)
		/// </summary>
		private readonly Dictionary<Vector3Int, Record> missing = new Dictionary<Vector3Int, Record>();

		/// <summary>
		/// How many different vikings at least have to have failed for them to give up on something
		/// </summary>
		private readonly int needed;

		/// <summary>
		/// Makes a count of failed tries that gives up on something once enough different vikings have failed
		/// </summary>
		/// <param name="vikings">How many different vikings at least, Vikings for a village and 1 for a viking of its
		/// own</param>
		public VillageGiveUps(int vikings = Vikings)
		{
			needed = vikings;
		}

		/// <summary>
		/// Notes a viking's failed try at something, giving up on it for every viking when it's the last of Tries by at
		/// least as many of them as it needs within Window
		/// </summary>
		/// <param name="thing">What it couldn't reach</param>
		/// <param name="viking">The viking</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>How long every viking now leaves it alone, in seconds, or 0 when they haven't given up on it</returns>
		public float Fail(ZDOID thing, ZDOID viking, float now)
		{
			return(Fail(RecordOf(records, thing, now), viking, now));
		}

		/// <summary>
		/// Notes a viking's failed try at a missing piece it set out to build back, the way Fail(ZDOID, ZDOID, float) does
		/// for what stands
		/// </summary>
		/// <param name="spot">Where the piece was noted (see VillageLife.RecordKey)</param>
		/// <param name="viking">The viking</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>How long every viking now leaves it alone, in seconds, or 0 when they haven't given up on it</returns>
		public float Fail(Vector3Int spot, ZDOID viking, float now)
		{
			return(Fail(RecordOf(missing, spot, now), viking, now));
		}

		/// <summary>
		/// Gets the failed tries at something, starting its count when it has none
		/// </summary>
		/// <typeparam name="T">What tells the things apart</typeparam>
		/// <param name="list">The records, by thing</param>
		/// <param name="thing">The thing</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>Its record</returns>
		private static Record RecordOf<T>(Dictionary<T, Record> list, T thing, float now)
		{
			if (!list.TryGetValue(thing, out Record record))
			{
				record = new Record { Since = now };
				list[thing] = record;
			}
			return(record);
		}

		/// <summary>
		/// Notes a viking's failed try in something's record (see Fail(ZDOID, ZDOID, float))
		/// </summary>
		/// <param name="record">The thing's record</param>
		/// <param name="viking">The viking</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>How long every viking now leaves it alone, in seconds, or 0 when they haven't given up on it</returns>
		private float Fail(Record record, ZDOID viking, float now)
		{
			if (now - record.Since > Window)
			{
				record.Since = now;
				record.Tries = 0;
				record.Vikings.Clear();
			}
			record.Tries++;
			record.Vikings.Add(viking);
			if (record.Tries < Tries || record.Vikings.Count < needed)
			{
				return(0f);
			}
			record.Strikes++;
			float seconds = LeftAlone(record.Strikes);
			record.Until = now + seconds;
			record.Since = now;
			record.Tries = 0;
			record.Vikings.Clear();
			return(seconds);
		}

		/// <summary>
		/// Checks whether every viking leaves something alone, having given up on it
		/// </summary>
		/// <param name="thing">The thing</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True while they do</returns>
		public bool GivenUp(ZDOID thing, float now)
		{
			return(records.TryGetValue(thing, out Record record) && now < record.Until);
		}

		/// <summary>
		/// Checks whether every viking leaves a missing piece alone, having given up on building it back
		/// </summary>
		/// <param name="spot">Where the piece was noted (see VillageLife.RecordKey)</param>
		/// <param name="now">The time now, in seconds</param>
		/// <returns>True while they do</returns>
		public bool GivenUp(Vector3Int spot, float now)
		{
			return(missing.TryGetValue(spot, out Record record) && now < record.Until);
		}

		/// <summary>
		/// Forgets what has had no failed try for a whole Window and hasn't been left alone for AvoidMax - until then it's
		/// kept, so giving up on it again leaves it alone longer
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		public void Prune(float now)
		{
			Prune(records, now);
			Prune(missing, now);
		}

		/// <summary>
		/// Forgets from a list of records what Prune(float) forgets
		/// </summary>
		/// <typeparam name="T">What tells the things apart</typeparam>
		/// <param name="list">The records, by thing</param>
		/// <param name="now">The time now, in seconds</param>
		private static void Prune<T>(Dictionary<T, Record> list, float now)
		{
			List<T> done = new List<T>();
			foreach (KeyValuePair<T, Record> entry in list)
			{
				if (now - entry.Value.Since > Window && now >= entry.Value.Until + AvoidMax)
				{
					done.Add(entry.Key);
				}
			}
			foreach (T thing in done)
			{
				list.Remove(thing);
			}
		}

		/// <summary>
		/// Works out how long the vikings leave something alone the times they've given up on it - AvoidTime for each
		/// time, up to AvoidMax
		/// </summary>
		/// <param name="strikes">How many times they've given up on it</param>
		/// <returns>How long, in seconds</returns>
		internal static float LeftAlone(int strikes)
		{
			float seconds = AvoidTime * strikes;
			return((seconds < AvoidMax) ? seconds : AvoidMax);
		}
	}
}
