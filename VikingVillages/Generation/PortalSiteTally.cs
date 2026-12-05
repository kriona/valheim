using System.Collections.Generic;
using System.Globalization;

namespace VikingVillages
{
	/// <summary>
	/// Counts why the planned farms and the spots looked at for the village a portal leads to were turned down, for the
	/// log when none will do (see VillagePortalSites)
	/// </summary>
	internal sealed class PortalSiteTally
	{
		/// <summary>
		/// Why a planned farm or a spot was turned down, in the order the log lists them - None for one that will do
		/// </summary>
		internal enum Reason
		{
			None,
			LeftAbandoned,
			Placed,
			WorldEdge,
			ZoneGenerated,
			ZoneNotGenerated,
			ZoneHasLocation,
			Biome,
			BiomeArea,
			NearStart,
			Altitude,
			TerrainDelta,
			NearSimilar,
			NotClear,
			BehindPortal
		}

		/// <summary>
		/// What the log says of the planned farms or spots turned down for each reason, by Reason
		/// </summary>
		private static readonly string[] Labels =
		{
			"",
			"left abandoned",
			"placed",
			"too near the world's edge",
			"in a zone already generated",
			"in a zone never generated",
			"in a zone with a location",
			"in another biome",
			"in the wrong part of their biome",
			"near the start",
			"too low or high",
			"too uneven",
			"near a similar location",
			"near something built or another location",
			"behind a portal already"
		};

		/// <summary>
		/// How many were turned down for each reason, by Reason
		/// </summary>
		private readonly int[] counts = new int[Labels.Length];

		/// <summary>
		/// How many planned farms or spots were looked at
		/// </summary>
		internal int Tried;

		/// <summary>
		/// The least the ground rose and fell across a spot turned down as too uneven, and the most allowed, in meters
		/// </summary>
		private float flattest = float.MaxValue;
		private float allowed;

		/// <summary>
		/// Counts a planned farm or spot turned down
		/// </summary>
		/// <param name="reason">Why</param>
		internal void Add(Reason reason)
		{
			counts[(int)reason]++;
		}

		/// <summary>
		/// Counts a spot turned down as too uneven, keeping the flattest of them
		/// </summary>
		/// <param name="delta">How much the ground rose and fell across it, in meters</param>
		/// <param name="most">The most allowed, in meters</param>
		internal void AddUneven(float delta, float most)
		{
			Add(Reason.TerrainDelta);
			allowed = most;
			if (delta < flattest)
			{
				flattest = delta;
			}
		}

		/// <summary>
		/// Gets how many were turned down for a reason
		/// </summary>
		/// <param name="reason">The reason</param>
		/// <returns>The count</returns>
		internal int Count(Reason reason)
		{
			return(counts[(int)reason]);
		}

		/// <summary>
		/// Describes what was looked at and why it was turned down, for the log - like "of 2000 spots where no one has
		/// been: 610 in a zone already generated, 67 too uneven (the flattest 5.3m, 4.0m allowed)" - listing only the
		/// reasons that turned something down
		/// </summary>
		/// <param name="what">What was looked at, like "planned farms"</param>
		/// <returns>The description</returns>
		internal string Describe(string what)
		{
			List<string> parts = new List<string>();
			for (int i = 1; i < counts.Length; i++)
			{
				if (counts[i] == 0)
				{
					continue;
				}
				string part = counts[i] + " " + Labels[i];
				if (i == (int)Reason.TerrainDelta)
				{
					part += " (the flattest " + flattest.ToString("F1", CultureInfo.InvariantCulture) + "m, " + allowed.ToString("F1", CultureInfo.InvariantCulture) + "m allowed)";
				}
				parts.Add(part);
			}
			string described = "of " + Tried + " " + what;
			return((parts.Count > 0) ? (described + ": " + string.Join(", ", parts)) : described);
		}
	}
}
