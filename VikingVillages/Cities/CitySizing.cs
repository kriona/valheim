using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Works out how large the sites of a world's new cities have to be before any are looked for (see CitySites), from
	/// the designs each will be built from - the usual size, unless one is built from designs other mods or content packs
	/// add that need more room
	/// </summary>
	/// <remarks>
	/// How far a city's walls reach depends on which of its sides have gates, which goes by the ground of the spot it's
	/// given. So each city is laid out with every set of gates it could have, and the site is made large enough for the
	/// largest. That takes seconds, so it runs in the background, off the game's own thread. A city can still come out a
	/// little larger on ground that suits its gates in another order, and then has its largest added building left out
	/// (see CityBuilder.Fitting)
	/// </remarks>
	internal class CitySizing
	{
		/// <summary>
		/// The seeds of the cities it was worked out for, which are the ones to save them with
		/// </summary>
		internal readonly List<int> Seeds = new List<int>();

		/// <summary>
		/// The laying out, or null when no city needs it
		/// </summary>
		private readonly Task<CitySize> layingOut;

		/// <summary>
		/// Picks the seeds of a world's new cities and starts working out the size they need
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="count">How many cities there will be</param>
		internal CitySizing(CityKind city, int count)
		{
			List<KeyValuePair<CityDesigns, int>> added = new List<KeyValuePair<CityDesigns, int>>();
			for (int i = 0; i < count; i++)
			{
				int seed = Random.Range(1, int.MaxValue);
				Seeds.Add(seed);
				string picks = CityDesigns.Pick(city, seed);
				CityDesigns designs = (HasAdded(picks) ? CityDesigns.Get(city, picks) : null);
				if (designs != null && designs.Missing == null)
				{
					added.Add(new KeyValuePair<CityDesigns, int>(designs, seed));
				}
			}
			if (added.Count > 0)
			{
				layingOut = Task.Run(() => SizeFor(added));
			}
		}

		/// <summary>
		/// Gets whether the size has been worked out
		/// </summary>
		internal bool Done => (layingOut == null || layingOut.IsCompleted);

		/// <summary>
		/// Gets the size every one of the cities fits, once it's Done - the usual one when it couldn't be worked out,
		/// which writes why to the log
		/// </summary>
		/// <returns>The size</returns>
		internal CitySize Result()
		{
			if (layingOut == null)
			{
				return(CitySize.Usual);
			}
			if (layingOut.IsFaulted)
			{
				Plugin.Log.LogError("City: couldn't work out how much room the added buildings need, so cities get the usual size: " + layingOut.Exception);
				return(CitySize.Usual);
			}
			return(layingOut.Result);
		}

		/// <summary>
		/// Checks whether any of the designs a city is built from was added by another mod or a content pack
		/// </summary>
		/// <param name="picks">The city's picks (see CityAnchor.DesignsKey)</param>
		/// <returns>True when one was</returns>
		internal static bool HasAdded(string picks)
		{
			return(CityPicks.Read(picks).Exists(CityPicks.IsAdded));
		}

		/// <summary>
		/// Works out the smallest size that fits every one of a number of cities, whichever sides their gates are on
		/// </summary>
		/// <param name="cities">Each city's designs and seed</param>
		/// <returns>The size, or the largest there is when one can come out larger</returns>
		internal static CitySize SizeFor(List<KeyValuePair<CityDesigns, int>> cities)
		{
			CitySize size = CitySize.Usual;
			foreach (KeyValuePair<CityDesigns, int> city in cities)
			{
				foreach (int[] ratings in GateSets())
				{
					CitySize needed = CitySize.ForWalls(CityPlan.WallsReachOf(city.Key, city.Value, ratings));
					size = ((needed.Room > size.Room) ? needed : size);
					if (size == CitySize.Largest)
					{
						return(size);
					}
				}
			}
			return(size);
		}

		/// <summary>
		/// Lists every set of sides a city's gates can be on, from two of them to all four, as the ratings that put them
		/// there (see CityLayout.PickGates)
		/// </summary>
		/// <returns>Each set's ratings, by side</returns>
		internal static List<int[]> GateSets()
		{
			List<int[]> sets = new List<int[]>();
			int sides = CityLayout.Sides.Length;
			for (int set = 0; set < 1 << sides; set++)
			{
				int[] ratings = new int[sides];
				int gates = 0;
				for (int side = 0; side < sides; side++)
				{
					bool gate = ((set & (1 << side)) != 0);
					ratings[side] = (gate ? CityGateSides.Open : CityGateSides.Steeper);
					gates += (gate ? 1 : 0);
				}
				if (gates >= CityLayout.GateCount)
				{
					sets.Add(ratings);
				}
			}
			return(sets);
		}
	}
}
