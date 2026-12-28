using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Measures every spot on a grid across the world for a city (see CitySites.Measure), a few milliseconds at a time -
	/// how the world's cities are picked and what the vv_scancities command reports on (see CitySites and
	/// CitySiteScan), so the two always agree
	/// </summary>
	internal class CitySiteSearch
	{
		/// <summary>
		/// The spots to measure and the next of them
		/// </summary>
		private readonly List<Vector2> spots;
		private int next;

		/// <summary>
		/// How far a city on one of the spots may reach, which each is measured for
		/// </summary>
		internal readonly CitySize Size;

		/// <summary>
		/// What was found at each spot nothing turned down, how many spots were turned down for each reason, and how
		/// many of those not turned down have each flaw (see CitySites.Survey.Flaw)
		/// </summary>
		internal readonly List<CitySites.Survey> Passed = new List<CitySites.Survey>();
		internal readonly Dictionary<string, int> TurnedDown = new Dictionary<string, int>();
		internal readonly Dictionary<string, int> Flawed = new Dictionary<string, int>();

		/// <summary>
		/// The Stopwatch time the search has taken, in all and in its slowest step, and how many steps it has taken
		/// </summary>
		internal long Ticks;
		internal long Worst;
		internal int Frames;

		/// <summary>
		/// Starts a search of the spots on a grid across the world
		/// </summary>
		/// <param name="step">How far apart the spots are, in meters</param>
		/// <param name="size">How far a city on one may reach</param>
		internal CitySiteSearch(float step, CitySize size)
		{
			spots = Grid(step, CitySites.WorldReach);
			Size = size;
		}

		/// <summary>
		/// Gets how many spots there are to measure, and how many have been
		/// </summary>
		internal int Count => spots.Count;
		internal int Measured => next;

		/// <summary>
		/// Lists the spots on a grid across the world, out to a reach from its middle
		/// </summary>
		/// <param name="gap">How far apart they are</param>
		/// <param name="reach">How far from the world's middle they go</param>
		/// <returns>The spots, seen from above</returns>
		internal static List<Vector2> Grid(float gap, float reach)
		{
			List<Vector2> grid = new List<Vector2>();
			for (float x = -reach; x <= reach; x += gap)
			{
				for (float z = -reach; z <= reach; z += gap)
				{
					if (x * x + z * z <= reach * reach)
					{
						grid.Add(new Vector2(x, z));
					}
				}
			}
			return(grid);
		}

		/// <summary>
		/// Measures the next spots for as long as it's given
		/// </summary>
		/// <param name="budget">How long to take, in milliseconds</param>
		/// <returns>True once every spot has been measured</returns>
		internal bool Step(double budget)
		{
			long start = Stopwatch.GetTimestamp();
			long most = (long)(budget * Stopwatch.Frequency / 1000.0);
			while (next < spots.Count && Stopwatch.GetTimestamp() - start < most)
			{
				CitySites.Survey survey = CitySites.Measure(spots[next], Size);
				if (survey.Failed == null)
				{
					Passed.Add(survey);
					if (survey.Flaw != null)
					{
						Flawed.TryGetValue(survey.Flaw, out int flawed);
						Flawed[survey.Flaw] = flawed + 1;
					}
				}
				else
				{
					TurnedDown.TryGetValue(survey.Failed, out int count);
					TurnedDown[survey.Failed] = count + 1;
				}
				next++;
			}
			long ticks = Stopwatch.GetTimestamp() - start;
			Ticks += ticks;
			Worst = System.Math.Max(Worst, ticks);
			Frames++;
			return(next >= spots.Count);
		}

		/// <summary>
		/// Lists the spots that fit a city with the limits given on how far the ground around its walls and past its
		/// farms' sides stands from its height, the flattest first
		/// </summary>
		/// <param name="bank">How far the ground around the walls may stand from the city's height</param>
		/// <param name="farm">How far the ground past the farms' sides may</param>
		/// <returns>The spots, seen from above</returns>
		internal List<Vector2> Fitting(float bank, float farm)
		{
			List<Vector2> fitting = new List<Vector2>();
			foreach (CitySites.Survey survey in Flattest())
			{
				if (CitySites.Fits(survey, bank, farm))
				{
					fitting.Add(survey.Spot);
				}
			}
			return(fitting);
		}

		/// <summary>
		/// Finds what was found at a spot nothing turned down
		/// </summary>
		/// <param name="spot">The spot, seen from above</param>
		/// <param name="survey">What was found there</param>
		/// <returns>True when the spot is one nothing turned down</returns>
		internal bool Found(Vector2 spot, out CitySites.Survey survey)
		{
			foreach (CitySites.Survey passed in Passed)
			{
				if (passed.Spot == spot)
				{
					survey = passed;
					return(true);
				}
			}
			survey = default(CitySites.Survey);
			return(false);
		}

		/// <summary>
		/// Lists the spots nothing turned down whose flaw is no worse than given, however far their ground stands from
		/// the city's height, the flattest first
		/// </summary>
		/// <param name="worstFlaw">The worst flaw allowed (see CitySites.NoFlaw, BiomeFlaw and WaterFlaw)</param>
		/// <returns>The spots, seen from above</returns>
		internal List<Vector2> Usable(int worstFlaw)
		{
			List<Vector2> usable = new List<Vector2>();
			foreach (CitySites.Survey survey in Flattest())
			{
				if (survey.FlawRank <= worstFlaw)
				{
					usable.Add(survey.Spot);
				}
			}
			return(usable);
		}

		/// <summary>
		/// Lists what was found at each spot nothing turned down, the flattest first (see Flatter)
		/// </summary>
		/// <returns>The surveys</returns>
		internal List<CitySites.Survey> Flattest()
		{
			List<CitySites.Survey> sorted = new List<CitySites.Survey>(Passed);
			sorted.Sort(Flatter);
			return(sorted);
		}

		/// <summary>
		/// Orders two surveys the flattest first - by the farther the ground around the walls or past the farms' sides
		/// stands from the city's height, then by the two together
		/// </summary>
		/// <param name="a">One survey</param>
		/// <param name="b">The other</param>
		/// <returns>Less than 0 when the first comes first</returns>
		internal static int Flatter(CitySites.Survey a, CitySites.Survey b)
		{
			float aMost = Mathf.Max(a.BankRise, a.FarmRise);
			float bMost = Mathf.Max(b.BankRise, b.FarmRise);
			return((aMost != bMost) ? aMost.CompareTo(bMost) : (a.BankRise + a.FarmRise).CompareTo(b.BankRise + b.FarmRise));
		}
	}
}
