using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VikingVillages
{
	/// <summary>
	/// What keeps a field, pen or windmill from standing at a spot on a farm (see FarmPlots.Fits), or a sitting log at
	/// one around a village's fire (see VillageSeats)
	/// </summary>
	internal enum SpotRefusal
	{
		None,
		Plaza,
		Plot,
		House,
		Oak,
		Location,
		Room,
		PastEdge,
		Burning,
		TooLow,
		Uneven,
		NothingGrows,
		NoWater,
		Log,
		Cook,
		Path,
		Blocked
	}

	/// <summary>
	/// Counts what ruled out the spots tried for a field, pen, windmill or sitting log, for the log - each spot by the
	/// first thing found in its way
	/// </summary>
	internal class SpotTally
	{
		/// <summary>
		/// How many spots each thing ruled out
		/// </summary>
		private readonly Dictionary<SpotRefusal, int> counts = new Dictionary<SpotRefusal, int>();

		/// <summary>
		/// The least the ground rose and fell at a spot ruled out by that, in meters
		/// </summary>
		private float flattest = float.MaxValue;

		/// <summary>
		/// The least the ground fell short of high enough at a spot ruled out by that, in meters
		/// </summary>
		private float nearest = float.MaxValue;

		/// <summary>
		/// How many spots were ruled out
		/// </summary>
		internal int Total => counts.Values.Sum();

		/// <summary>
		/// Whether every spot was ruled out because the crop doesn't grow on its ground
		/// </summary>
		internal bool OnlyNothingGrows => (Total > 0 && counts.Keys.All((SpotRefusal refusal) => refusal == SpotRefusal.NothingGrows));

		/// <summary>
		/// Counts a spot ruled out
		/// </summary>
		/// <param name="refusal">What ruled it out</param>
		/// <param name="rise">How far its ground rises and falls, in meters, when that's what ruled it out</param>
		/// <param name="shortfall">How far its ground is under the height it needs, in meters, when that's what ruled it
		/// out and the log is to say so</param>
		internal void Add(SpotRefusal refusal, float rise = float.MaxValue, float shortfall = float.MaxValue)
		{
			counts.TryGetValue(refusal, out int count);
			counts[refusal] = count + 1;
			if (refusal == SpotRefusal.Uneven && rise < flattest)
			{
				flattest = rise;
			}
			if (refusal == SpotRefusal.TooLow && shortfall < nearest)
			{
				nearest = shortfall;
			}
		}

		/// <summary>
		/// Describes what ruled out the spots, the most common first, like "in 120 spots - 80 crowding a house, 40 on
		/// uneven ground, the flattest rising and falling 3.4m" - and with the shortfalls given, "12 too low, the nearest
		/// by 0.04m"
		/// </summary>
		/// <returns>The description</returns>
		internal string Describe()
		{
			List<string> parts = new List<string>();
			foreach (KeyValuePair<SpotRefusal, int> each in counts.OrderByDescending((KeyValuePair<SpotRefusal, int> pair) => pair.Value).ThenBy((KeyValuePair<SpotRefusal, int> pair) => pair.Key))
			{
				string flat = ((each.Key == SpotRefusal.Uneven && flattest < float.MaxValue) ? ", the flattest rising and falling " + flattest.ToString("F1", CultureInfo.InvariantCulture) + "m" : "");
				string low = ((each.Key == SpotRefusal.TooLow && nearest < float.MaxValue) ? ", the nearest by " + nearest.ToString("F2", CultureInfo.InvariantCulture) + "m" : "");
				parts.Add(each.Value + " " + NameOf(each.Key) + flat + low);
			}
			return("in " + Total + " spots" + ((parts.Count > 0) ? " - " + string.Join(", ", parts) : ""));
		}

		/// <summary>
		/// Names what ruled out a spot
		/// </summary>
		/// <param name="refusal">What ruled it out</param>
		/// <returns>The words for it</returns>
		private static string NameOf(SpotRefusal refusal)
		{
			switch (refusal)
			{
				case SpotRefusal.Plaza:
					return("over the plaza");
				case SpotRefusal.Plot:
					return("over a field, pen or windmill");
				case SpotRefusal.House:
					return("crowding a house");
				case SpotRefusal.Oak:
					return("crowding an oak");
				case SpotRefusal.Location:
					return("crowding a location");
				case SpotRefusal.Room:
					return("over a room");
				case SpotRefusal.PastEdge:
					return("past the farm's edge");
				case SpotRefusal.Burning:
					return("on ground that burns");
				case SpotRefusal.TooLow:
					return("too low");
				case SpotRefusal.Uneven:
					return("on uneven ground");
				case SpotRefusal.NothingGrows:
					return("on ground it doesn't grow on");
				case SpotRefusal.NoWater:
					return("with no water beside it");
				case SpotRefusal.Log:
					return("crowding another sitting log");
				case SpotRefusal.Cook:
					return("in a cook's way");
				case SpotRefusal.Path:
					return("on a path");
				case SpotRefusal.Blocked:
					return("with something in the way");
				default:
					return("open");
			}
		}
	}
}
