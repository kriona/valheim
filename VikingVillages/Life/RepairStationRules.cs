using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The rules for which of a village's crafting stations a viking repairs at - in a city, the Smithy's for its gear
	/// and a farm's for the tools it works the fields with, and in any other village the nearest (see
	/// VillageLife.FindRepairStation)
	/// </summary>
	internal static class RepairStationRules
	{
		/// <summary>
		/// Where a station stands - in a village that isn't a city, or in a city in its Smithy, elsewhere inside its
		/// walls, or out on a farm past them
		/// </summary>
		internal enum Place
		{
			Village,
			Smithy,
			InWalls,
			Farm
		}

		/// <summary>
		/// A station upgraded far enough to repair an item
		/// </summary>
		internal struct Station
		{
			/// <summary>
			/// Where it stands
			/// </summary>
			public Place Place;

			/// <summary>
			/// Whether the viking's profession lets its jobs take it there (see CityRange)
			/// </summary>
			public bool InRange;

			/// <summary>
			/// Whether the walls stand between it and the viking for the night (see VillageLife.PastGatesTonight)
			/// </summary>
			public bool PastGates;

			/// <summary>
			/// How far it is from the viking, in meters
			/// </summary>
			public float Distance;
		}

		/// <summary>
		/// Checks whether a viking repairs an item at a station standing somewhere - anything anywhere but on a city's
		/// farm, which is only for the tools it works the fields with
		/// </summary>
		/// <param name="place">Where the station stands</param>
		/// <param name="farmTool">Whether the item is a tool to work the fields with</param>
		/// <returns>True when it does</returns>
		internal static bool RepairsAt(Place place, bool farmTool)
		{
			return(farmTool || place != Place.Farm);
		}

		/// <summary>
		/// Picks the station a viking repairs an item at, among those upgraded far enough for it - in a city a farm's
		/// first for a tool it works the fields with, then the Smithy's, then any other inside the walls, the nearest of
		/// those as good. It never picks one its profession keeps it from, or one past the gates for the night
		/// </summary>
		/// <param name="stations">The stations</param>
		/// <param name="farmTool">Whether the item is a tool to work the fields with</param>
		/// <returns>The station's index in the list, or -1 when it can repair the item at none</returns>
		internal static int Pick(List<Station> stations, bool farmTool)
		{
			int best = -1;
			for (int i = 0; i < stations.Count; i++)
			{
				Station station = stations[i];
				if (!RepairsAt(station.Place, farmTool) || !station.InRange || station.PastGates)
				{
					continue;
				}
				int order = ((best >= 0) ? Order(station.Place).CompareTo(Order(stations[best].Place)) : -1);
				if (order < 0 || (order == 0 && station.Distance < stations[best].Distance))
				{
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Works out how early a viking goes to a station by where it stands, among those it repairs the item at (see
		/// RepairsAt)
		/// </summary>
		/// <param name="place">Where the station stands</param>
		/// <returns>Its place in the order, the lowest first</returns>
		private static int Order(Place place)
		{
			switch (place)
			{
				case Place.Smithy:
					return(1);
				case Place.InWalls:
					return(2);
				default:
					return(0);
			}
		}
	}
}
