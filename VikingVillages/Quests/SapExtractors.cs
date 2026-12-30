using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;

namespace VikingVillages
{
	/// <summary>
	/// The sap extractors a harbor has on ancient roots out in the Mistlands, which its Foragers empty on a quest. None
	/// stand in the world - each is only what it holds and what its root has left, kept on the harbor's ZDO as of when it
	/// was last emptied and worked out from there when it's asked for
	/// </summary>
	/// <remarks>
	/// The numbers are those of the game's piece_sapcollector and YggdrasilRoot prefabs (see SapCollector and
	/// ResourceRoot)
	/// </remarks>
	internal class SapExtractors
	{
		/// <summary>
		/// The prefab name of the sap
		/// </summary>
		internal const string Sap = "Sap";

		/// <summary>
		/// How many extractors a harbor has, how much sap each holds and how long it takes to draw one, in seconds
		/// </summary>
		internal const int Count = 10;
		internal const int Holds = 10;
		internal const float SecondsPerSap = 60f;

		/// <summary>
		/// How much sap a root holds, and how much of it grows back a second
		/// </summary>
		internal const float RootHolds = 50f;
		internal const float RootRegrows = 0.0025f;

		/// <summary>
		/// The most sap one trip brings home, at the world's default resource rate
		/// </summary>
		internal const int TripHaul = Count * Holds;

		/// <summary>
		/// The sap a harbor keeps, about a week's worth for its feasts and its mages' food, below which its Foragers go
		/// for more ahead of anything else they forage
		/// </summary>
		internal const int Kept = 250;

		/// <summary>
		/// The station a harbor's extractors count as in what it has to work with (see VillageHoldings.AddStation), which
		/// the quest takes, so only a harbor goes on it
		/// </summary>
		internal const string Station = "sap extractor";

		/// <summary>
		/// On a harbor's ZDO, its extractors
		/// </summary>
		private static readonly int ExtractorsKey = "kriona.VikingVillages.citySapExtractors".GetStableHashCode();

		/// <summary>
		/// When the extractors were last worked out, in ZNet time ticks, and what each held and its root had left then
		/// </summary>
		private long at;
		private readonly int[] held = new int[Count];
		private readonly float[] roots = new float[Count];

		/// <summary>
		/// Makes a new harbor's extractors, all full on full roots
		/// </summary>
		/// <param name="now">The time now, in ZNet time ticks</param>
		internal SapExtractors(long now)
		{
			at = now;
			for (int i = 0; i < Count; i++)
			{
				held[i] = Holds;
				roots[i] = RootHolds;
			}
		}

		/// <summary>
		/// Gets how much sap all the extractors hold
		/// </summary>
		internal int Ready
		{
			get
			{
				int ready = 0;
				foreach (int sap in held)
				{
					ready += sap;
				}
				return(ready);
			}
		}

		/// <summary>
		/// Works out the most sap an extractor can draw from a root, which always has some left, like the game's (see
		/// ResourceRoot.CanDrain)
		/// </summary>
		/// <param name="root">What the root has, what grows back meanwhile included</param>
		/// <returns>How much</returns>
		private static int MostFrom(float root)
		{
			return(System.Math.Max(0, (int)System.Math.Ceiling(root) - 1));
		}

		/// <summary>
		/// Has every extractor draw sap, and every root grow back, up to a time
		/// </summary>
		/// <param name="to">The time, in ZNet time ticks</param>
		internal void RunTo(long to)
		{
			if (to <= at)
			{
				return;
			}
			double seconds = (to - at) / (double)NetTime.Ticks(1f);
			at = to;
			for (int i = 0; i < Count; i++)
			{
				float root = roots[i] + (float)(seconds * RootRegrows);
				int drawn = (int)System.Math.Min(Holds - held[i], System.Math.Floor(seconds / SecondsPerSap));
				drawn = System.Math.Min(drawn, MostFrom(root));
				held[i] += drawn;
				roots[i] = System.Math.Min(RootHolds, root - drawn);
			}
		}

		/// <summary>
		/// Takes sap out of the extractors, emptying one before the next
		/// </summary>
		/// <param name="most">The most to take</param>
		/// <returns>How much was taken</returns>
		internal int Take(int most)
		{
			int taken = 0;
			for (int i = 0; i < Count; i++)
			{
				int from = System.Math.Max(0, System.Math.Min(held[i], most - taken));
				held[i] -= from;
				taken += from;
			}
			return(taken);
		}

		/// <summary>
		/// Moves each emptied extractor whose root won't fill it by the next trip, a day from now at the soonest, to a new
		/// root
		/// </summary>
		/// <param name="daySeconds">How long a game day is, in seconds</param>
		/// <returns>How many were moved</returns>
		internal int Move(float daySeconds)
		{
			int moved = 0;
			for (int i = 0; i < Count; i++)
			{
				if (held[i] == 0 && MostFrom(roots[i] + daySeconds * RootRegrows) < Holds)
				{
					roots[i] = RootHolds;
					moved++;
				}
			}
			return(moved);
		}

		/// <summary>
		/// Works out how much sap a trip's extractors gave from what it brings home, which the world's resource rate scales
		/// </summary>
		/// <param name="brought">What it brings home</param>
		/// <param name="ready">What the extractors held</param>
		/// <param name="scaled">What all they held would bring home</param>
		/// <returns>How much they gave</returns>
		internal static int GivenFor(int brought, int ready, int scaled)
		{
			if (brought >= scaled)
			{
				return(ready);
			}
			return((int)System.Math.Ceiling(ready * (double)System.Math.Max(0, brought) / scaled));
		}

		/// <summary>
		/// Writes the extractors as bytes
		/// </summary>
		/// <returns>The bytes</returns>
		internal byte[] ToBytes()
		{
			ZPackage pkg = new ZPackage();
			pkg.Write(at);
			for (int i = 0; i < Count; i++)
			{
				pkg.Write(held[i]);
				pkg.Write(roots[i]);
			}
			return(pkg.GetArray());
		}

		/// <summary>
		/// Reads extractors back from bytes
		/// </summary>
		/// <param name="bytes">The bytes, or null for a harbor that has never emptied them</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		/// <returns>The extractors as they were written, or a new harbor's</returns>
		internal static SapExtractors FromBytes(byte[] bytes, long now)
		{
			SapExtractors extractors = new SapExtractors(now);
			if (bytes == null || bytes.Length == 0)
			{
				return(extractors);
			}
			ZPackage pkg = new ZPackage(bytes);
			extractors.at = pkg.ReadLong();
			for (int i = 0; i < Count; i++)
			{
				extractors.held[i] = pkg.ReadInt();
				extractors.roots[i] = pkg.ReadSingle();
			}
			return(extractors);
		}

		/// <summary>
		/// Gets a harbor's extractors as they'll be when a trip reaches them
		/// </summary>
		/// <param name="village">The harbor</param>
		/// <param name="arrival">When it does, in ZNet time ticks</param>
		/// <returns>The extractors, a copy to change</returns>
		internal static SapExtractors Of(Village village, long arrival)
		{
			SapExtractors extractors = FromBytes(village.Zdo.GetByteArray(ExtractorsKey), arrival);
			extractors.RunTo(arrival);
			return(extractors);
		}

		/// <summary>
		/// Empties a harbor's extractors by the sap a trip setting out brings home, and has the trip move those whose roots
		/// have run low
		/// </summary>
		/// <param name="village">The harbor, run by this client</param>
		/// <param name="record">The trip, let go to leave</param>
		/// <param name="now">The time now, in ZNet time ticks</param>
		internal static void Empty(Village village, QuestRecord record, long now)
		{
			int brought = 0;
			foreach (MemberPlan plan in record.Plans)
			{
				foreach (KeyValuePair<string, int> loot in plan.Loot)
				{
					brought += ((loot.Key == Sap) ? loot.Value : 0);
				}
				foreach (KeyValuePair<string, int> loot in plan.CartLoot)
				{
					brought += ((loot.Key == Sap) ? loot.Value : 0);
				}
			}
			long road = System.Math.Max(0L, record.Due - now - NetTime.Ticks(record.ActiveSeconds));
			SapExtractors extractors = Of(village, now + road / 2);
			int ready = extractors.Ready;
			int taken = extractors.Take(GivenFor(brought, ready, QuestGame.Scale(Sap, ready)));
			int moved = extractors.Move((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			village.Zdo.Set(ExtractorsKey, extractors.ToBytes());
			Plugin.Log.LogInfo("Quest: " + record.Kind + " from the village at " + Coords.Of(village.Farm) + " empties the extractors of " + taken + " of their " + ready + " sap and moves " + moved + " to new roots");
			TestLog.Count("Quests", "sap extractors moved to a new root", moved);
		}
	}
}
