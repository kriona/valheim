using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The 2-day rotation of the Brewery's fermenters (see CITIES.md's Brewer) - mead takes 1.33 days to ferment, so each
	/// fermenter is set to ferment on one day and tapped on the next, with the Brewery's 4 in 2 pairs a day apart, so 2
	/// are tapped and set again each day. A new city starts with each pair holding a medium healing and a medium stamina
	/// mead base, the first pair just set and the second set a day before. Each fermenter keeps the day it's set on,
	/// odd or even, and the Brewer only sets it on such a day, waiting when setting it then would break the pattern
	/// </summary>
	internal static class CityBrewing
	{
		/// <summary>
		/// The fermenter's prefab, and the building whose fermenters run the rotation
		/// </summary>
		internal const string FermenterPrefab = "fermenter";
		internal const string BreweryName = "Brewery";

		/// <summary>
		/// The mead bases the Brewer ferments, and the meads they turn into, in the same order
		/// </summary>
		internal static readonly string[] Bases = { "MeadBaseHealthMedium", "MeadBaseStaminaMedium" };
		internal static readonly string[] Meads = { "MeadHealthMedium", "MeadStaminaMedium" };

		/// <summary>
		/// How long the game's day is, in seconds, which the second pair of a new city's fermenters is set before the
		/// first
		/// </summary>
		internal const float DayLength = 1800f;

		/// <summary>
		/// On a fermenter of a city's Brewery, which days it's set on - 1 for even days, 2 for odd ones - unset for any
		/// other fermenter
		/// </summary>
		public static readonly int DaysKey = "kriona.VikingVillages.fermenterDays".GetStableHashCode();

		/// <summary>
		/// Works out the mead base a new city's fermenter starts with - healing and stamina in turn
		/// </summary>
		/// <param name="index">The fermenter's place among the Brewery's, from 0</param>
		/// <returns>The mead base's prefab name</returns>
		internal static string StartBase(int index)
		{
			return(Bases[index % Bases.Length]);
		}

		/// <summary>
		/// Works out how long ago a new city's fermenter was set - the first pair just now, the second a day before
		/// </summary>
		/// <param name="index">The fermenter's place among the Brewery's, from 0</param>
		/// <returns>How long ago, in seconds</returns>
		internal static float StartAge(int index)
		{
			return(((index / 2) % 2 == 1) ? DayLength : 0f);
		}

		/// <summary>
		/// Works out which days a new city's fermenter is set on, as noted on it (see DaysKey) - the day the city is
		/// built for the first pair, the day before for the second
		/// </summary>
		/// <param name="index">The fermenter's place among the Brewery's, from 0</param>
		/// <param name="day">The game's day the city is built</param>
		/// <returns>1 for even days, 2 for odd ones</returns>
		internal static int DaysFor(int index, int day)
		{
			int set = day - (((index / 2) % 2 == 1) ? 1 : 0);
			return(((set % 2 + 2) % 2) + 1);
		}

		/// <summary>
		/// Checks whether a fermenter is set on a day
		/// </summary>
		/// <param name="days">Which days it's set on (see DaysKey)</param>
		/// <param name="day">The game's day</param>
		/// <returns>True when it is, and always for a fermenter that keeps no days</returns>
		internal static bool SetsOn(int days, int day)
		{
			return(days <= 0 || ((day % 2 + 2) % 2) + 1 == days);
		}

		/// <summary>
		/// Picks the mead base to ferment next - the one whose mead has the most room left in its chest once what's
		/// already fermenting is counted
		/// </summary>
		/// <param name="room">How many more of each mead its chest takes, in the order of Meads</param>
		/// <param name="fermenting">How many of each mead are fermenting, counting what each fermenter makes</param>
		/// <returns>The index into Bases, or -1 when no mead has room left</returns>
		internal static int BrewNext(int[] room, int[] fermenting)
		{
			int best = -1;
			int bestRoom = 0;
			for (int i = 0; i < Meads.Length; i++)
			{
				int left = room[i] - fermenting[i];
				if (left > bestRoom)
				{
					best = i;
					bestRoom = left;
				}
			}
			return(best);
		}

		/// <summary>
		/// How many of each mead base the Brewer keeps made ahead, one for each fermenter of the pair set each day
		/// </summary>
		internal const int BasesKept = 2;

		/// <summary>
		/// Checks whether the Brewer makes another of a mead base - while the chests hold fewer than BasesKept of it, and
		/// its mead has room left for what the bases already made would ferment into
		/// </summary>
		/// <param name="held">How many of the base the chests hold</param>
		/// <param name="roomLeft">How many more of its mead its chest takes, less what's fermenting</param>
		/// <param name="perBase">How many meads a base ferments into</param>
		/// <returns>True when it makes one</returns>
		internal static bool BaseWanted(int held, int roomLeft, int perBase)
		{
			return(held < BasesKept && roomLeft > held * perBase);
		}

		/// <summary>
		/// Numbers a design's fermenters in the order they stand, the way its chests are (see CityStock.ChestsOf) -
		/// only for the Brewery, whose fermenters run the rotation
		/// </summary>
		/// <param name="design">The design</param>
		/// <returns>Each fermenter's place, from 0, by its part</returns>
		internal static Dictionary<VillageBlueprints.Part, int> FermentersOf(VillageBlueprints.Design design)
		{
			Dictionary<VillageBlueprints.Part, int> fermenters = new Dictionary<VillageBlueprints.Part, int>();
			string name = ((design.File != null) ? System.IO.Path.GetFileNameWithoutExtension(design.File) : design.Name);
			if (name == null || !CityDesigns.Is(name, BreweryName))
			{
				return(fermenters);
			}
			List<VillageBlueprints.Part> parts = design.Parts.FindAll((VillageBlueprints.Part part) => part.Prefab == FermenterPrefab);
			parts.Sort(CityStock.Compare);
			for (int i = 0; i < parts.Count; i++)
			{
				fermenters[parts[i]] = i;
			}
			return(fermenters);
		}

		/// <summary>
		/// Sets a new city's fermenter fermenting its mead base as long ago as its place in the rotation, noting which
		/// days it's set on
		/// </summary>
		/// <param name="zdo">The fermenter's ZDO</param>
		/// <param name="index">Its place among the Brewery's, from 0</param>
		internal static void Start(ZDO zdo, int index)
		{
			if (ZNet.instance == null || EnvMan.instance == null)
			{
				return;
			}
			long age = (long)(StartAge(index) * System.TimeSpan.TicksPerSecond);
			zdo.Set(ZDOVars.s_content, StartBase(index).GetStableHashCode());
			zdo.Set(ZDOVars.s_startTime, ZNet.instance.GetTime().Ticks - age);
			zdo.Set(DaysKey, DaysFor(index, EnvMan.instance.GetDay()));
		}

		/// <summary>
		/// Checks whether a fermenter's mead is ready to tap, the way the game works it out (see Fermenter.GetStatus)
		/// </summary>
		/// <param name="fermenter">The fermenter</param>
		/// <returns>True when it is</returns>
		internal static bool Ready(Fermenter fermenter)
		{
			return(fermenter.GetContent() != 0 && fermenter.GetFermentationTime() > fermenter.m_fermentationDuration);
		}

		/// <summary>
		/// Finds which of the meads a fermenter is making
		/// </summary>
		/// <param name="fermenter">The fermenter</param>
		/// <returns>The index into Meads, or -1 when it's empty or making another</returns>
		internal static int Making(Fermenter fermenter)
		{
			int content = fermenter.GetContent();
			for (int i = 0; i < Bases.Length; i++)
			{
				if (content != 0 && Bases[i].GetStableHashCode() == content)
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Finds how many meads a fermenter makes of a mead base
		/// </summary>
		/// <param name="fermenter">The fermenter</param>
		/// <param name="mead">The mead base's prefab name</param>
		/// <returns>How many, 0 when it doesn't take it</returns>
		internal static int Makes(Fermenter fermenter, string mead)
		{
			Fermenter.ItemConversion conversion = fermenter.m_conversion.Find((Fermenter.ItemConversion found) => found.m_from != null && found.m_from.gameObject.name == mead);
			return((conversion != null) ? conversion.m_producedItems : 0);
		}

		/// <summary>
		/// Lists a city's Brewery fermenters that are loaded (see DaysKey)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The fermenters</returns>
		internal static List<Fermenter> Fermenters(Village village)
		{
			return(FermentersWhere(village, true));
		}

		/// <summary>
		/// Lists a city's other fermenters that are loaded - the taverns', which run no rotation
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The fermenters</returns>
		internal static List<Fermenter> TavernFermenters(Village village)
		{
			return(FermentersWhere(village, false));
		}

		/// <summary>
		/// Lists a city's loaded fermenters, the Brewery's or the rest
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="brewery">True for the Brewery's, which run the rotation (see DaysKey), false for the rest</param>
		/// <returns>The fermenters</returns>
		private static List<Fermenter> FermentersWhere(Village village, bool brewery)
		{
			List<Fermenter> found = new List<Fermenter>();
			int hash = FermenterPrefab.GetStableHashCode();
			foreach (KeyValuePair<ZDO, ZNetView> instance in ZNetScene.instance.m_instances)
			{
				if (instance.Key.GetPrefab() != hash || instance.Value == null || !instance.Value.IsValid() || (instance.Key.GetInt(DaysKey) > 0) != brewery || !village.OwnsPiece(instance.Value.transform.position))
				{
					continue;
				}
				Fermenter fermenter = instance.Value.GetComponent<Fermenter>();
				if (fermenter != null)
				{
					found.Add(fermenter);
				}
			}
			return(found);
		}
	}
}
