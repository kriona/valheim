using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The 2-day rotation of the Brewery's fermenters (see PLAINS_CITIES.md's Brewer) - mead takes 1.33 days to ferment, so
	/// each fermenter is set to ferment on one day and tapped on the next, with the Brewery's 4 in 2 pairs a day apart, so 2
	/// are tapped and set again each day. A new city starts with each pair holding the base of its healing mead and a medium
	/// stamina mead base, the first pair just set and the second set a day before. Each fermenter keeps the day it's set on,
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
		/// The healing mead a Plains city drinks and the one a harbor does, and the stamina mead both do
		/// </summary>
		internal const string HealingMead = "MeadHealthMedium";
		internal const string HarborHealingMead = "MeadHealthMajor";
		internal const string StaminaMead = "MeadStaminaMedium";

		/// <summary>
		/// The mead bases a Brewer of either kind of city ferments, and the meads they turn into, in the same order. Which
		/// of them it makes goes by its city (see MadeIn)
		/// </summary>
		internal static readonly string[] Bases = { "MeadBaseHealthMedium", "MeadBaseStaminaMedium", "MeadBasePoisonResist", "MeadBaseHealthMajor" };
		internal static readonly string[] Meads = { HealingMead, StaminaMead, PoisonMead, HarborHealingMead };

		/// <summary>
		/// The meads a Plains city's Brewer makes, those a harbor's does and those an Ashlands or Deep North city's does, the
		/// healing and stamina meads first (see StartBase)
		/// </summary>
		private static readonly string[] PlainsMeads = { HealingMead, StaminaMead, PoisonMead };
		private static readonly string[] MistlandsMeads = { HarborHealingMead, StaminaMead };
		private static readonly string[] AshlandsMeads = { StaminaMead };

		/// <summary>
		/// The poison resistance mead, kept in the Brewery for the city's Vikings to take on quests (see
		/// QuestFightGame), and the most of it kept. A harbor's Merchants buy it (see CityBuying)
		/// </summary>
		internal const string PoisonMead = "MeadPoisonResist";
		internal const int PoisonMeadKept = 20;

		/// <summary>
		/// How many of the meads its Brewer makes a new city's fermenters start with, from the first - healing and stamina
		/// </summary>
		private const int StartBases = 2;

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
		/// Lists the meads a city's Brewer makes - a Plains city's medium healing and stamina meads and poison resistance
		/// mead, a harbor's major healing mead and medium stamina mead, or an Ashlands or Deep North city's medium stamina
		/// mead alone, as it has no blood clots or royal jelly and buys its major healing mead
		/// </summary>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The meads' prefab names</returns>
		internal static string[] MadeIn(CityKind city)
		{
			if (city == CityKind.Ashlands || city == CityKind.DeepNorth)
			{
				return(AshlandsMeads);
			}
			return((city == CityKind.Mistlands) ? MistlandsMeads : PlainsMeads);
		}

		/// <summary>
		/// Gets the mead base a mead ferments from
		/// </summary>
		/// <param name="mead">The mead's prefab name, one of Meads</param>
		/// <returns>The mead base's prefab name</returns>
		internal static string BaseOf(string mead)
		{
			return(Bases[System.Array.IndexOf(Meads, mead)]);
		}

		/// <summary>
		/// Works out the mead base a new city's fermenter starts with - healing and stamina in turn, or only stamina in an
		/// Ashlands city
		/// </summary>
		/// <param name="index">The fermenter's place among the Brewery's, from 0</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		/// <returns>The mead base's prefab name</returns>
		internal static string StartBase(int index, CityKind city)
		{
			string[] meads = MadeIn(city);
			return(BaseOf(meads[index % System.Math.Min(StartBases, meads.Length)]));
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
		/// Works out when a new city's fermenter was set, as long ago as its age (see StartAge) but no earlier than the
		/// start of the game's clock (see NetTime.Before)
		/// </summary>
		/// <param name="now">The game's time, in ticks</param>
		/// <param name="index">The fermenter's place among the Brewery's, from 0</param>
		/// <returns>The time it was set, in ticks</returns>
		internal static long StartedAt(long now, int index)
		{
			return(NetTime.Before(now, StartAge(index)));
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
		/// Picks the mead base to ferment next - of those a chest holds, the one whose mead has the largest share of its
		/// place in the chest left to fill once what's already fermenting is counted, with room for all a base makes. By
		/// the share, a mead kept in small numbers has its turn too
		/// </summary>
		/// <param name="room">How many more of each mead its chest takes, in the order of Meads</param>
		/// <param name="kept">The most of each mead its chest keeps, in the order of Meads</param>
		/// <param name="fermenting">How many of each mead are fermenting, counting what each fermenter makes</param>
		/// <param name="held">Whether a chest holds each mead base, in the order of Bases</param>
		/// <param name="perBase">How many meads each base makes, in the order of Bases</param>
		/// <returns>The index into Bases, or -1 when no mead whose base is held has the room</returns>
		internal static int BrewNext(int[] room, int[] kept, int[] fermenting, bool[] held, int[] perBase)
		{
			int best = -1;
			float bestShare = 0f;
			for (int i = 0; i < room.Length; i++)
			{
				int left = room[i] - fermenting[i];
				float share = left / (float)Mathf.Max(1, kept[i]);
				if (held[i] && left >= perBase[i] && share > bestShare)
				{
					best = i;
					bestShare = share;
				}
			}
			return(best);
		}

		/// <summary>
		/// How many of each mead base the Brewer keeps made ahead, one for each fermenter of the pair set each day
		/// </summary>
		internal const int BasesKept = 2;

		/// <summary>
		/// Checks whether the Brewer makes another of a mead base - while there are fewer than BasesKept of it, and the
		/// city's Make order for its mead takes all that a base ferments into
		/// </summary>
		/// <param name="held">How many of the base are made and not fermenting yet</param>
		/// <param name="order">How many more of its mead the Brewer is to make (see CityWorkOrders.MakeRoom)</param>
		/// <param name="perBase">How many meads a base ferments into</param>
		/// <returns>True when it makes one</returns>
		internal static bool BaseWanted(int held, int order, int perBase)
		{
			return(held < BasesKept && order >= perBase);
		}

		/// <summary>
		/// Works out how much of a mead's room is left once its bases and the fermenters have turned into mead
		/// </summary>
		/// <param name="room">How many more of the mead its chest takes, or int.MaxValue when that isn't known</param>
		/// <param name="fermenting">How many of it are fermenting</param>
		/// <param name="held">How many of its base are made and not fermenting yet</param>
		/// <param name="perBase">How many meads a base ferments into</param>
		/// <returns>How many more, below 0 when they don't all fit, or int.MaxValue when the room isn't known</returns>
		internal static int RoomLeft(int room, int fermenting, int held, int perBase)
		{
			return((room == int.MaxValue) ? room : room - fermenting - held * perBase);
		}

		/// <summary>
		/// Counts the meads under way in the city for its ledger, each once (see CityLedger.Brewing and Coming) - what
		/// its mead bases, wherever they are, and its fermenters turn into, and the meads carried to be put away or lying
		/// about, leaving out those its vikings carry to drink
		/// </summary>
		/// <param name="ledger">The ledger, with its items counted, filled</param>
		/// <param name="fermenting">How many of each mead are fermenting, in the order of Meads</param>
		/// <param name="putAway">How many of each mead the city's vikings carry to put away, in the order of Meads</param>
		/// <param name="perBase">How many meads each base makes, in the order of Bases</param>
		internal static void CountUnderWay(CityLedger ledger, int[] fermenting, int[] putAway, int[] perBase)
		{
			for (int i = 0; i < Meads.Length; i++)
			{
				CityLedger.Add(ledger.Brewing, Meads[i], fermenting[i] + ledger.Total(Bases[i]) * perBase[i]);
				CityLedger.Add(ledger.Coming, Meads[i], putAway[i] + CityLedger.Get(ledger.Lying, Meads[i]));
			}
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
		/// <param name="city">The kind of city (see CityKind.BaseOf)</param>
		internal static void Start(ZDO zdo, int index, CityKind city)
		{
			if (ZNet.instance == null || EnvMan.instance == null)
			{
				return;
			}
			zdo.Set(ZDOVars.s_content, StartBase(index, city).GetStableHashCode());
			zdo.Set(ZDOVars.s_startTime, StartedAt(ZNet.instance.GetTime().Ticks, index));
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
		/// Checks whether the Brewer is done waiting by a fermenter it tapped - once the meads have poured, which the game
		/// does a moment after the tap, and none is left to pick up, or once the longest wait is over
		/// </summary>
		/// <param name="now">The time now, in seconds</param>
		/// <param name="poursAt">When the meads pour</param>
		/// <param name="waitUntil">When the longest wait is over</param>
		/// <param name="seen">Whether any mead has lain by the spout since they poured</param>
		/// <param name="waiting">Whether a mead the Brewer has room for still lies there</param>
		/// <returns>True when it is</returns>
		internal static bool DonePouring(float now, float poursAt, float waitUntil, bool seen, bool waiting)
		{
			return(now >= waitUntil || (now >= poursAt && seen && !waiting));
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
		/// Finds how many meads each mead base makes, by the fermenter's prefab, so it's known with none loaded
		/// </summary>
		/// <returns>How many, at least 1, in the order of Bases</returns>
		internal static int[] PerBase()
		{
			GameObject prefab = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(FermenterPrefab) : null);
			Fermenter fermenter = ((prefab != null) ? prefab.GetComponent<Fermenter>() : null);
			int[] perBase = new int[Bases.Length];
			for (int i = 0; i < Bases.Length; i++)
			{
				perBase[i] = Mathf.Max(1, ((fermenter != null) ? Makes(fermenter, Bases[i]) : 0));
			}
			return(perBase);
		}

		/// <summary>
		/// Counts how many of each mead some fermenters are making, those ready to tap included
		/// </summary>
		/// <param name="fermenters">The fermenters</param>
		/// <returns>How many, in the order of Meads</returns>
		internal static int[] Fermenting(List<Fermenter> fermenters)
		{
			int[] fermenting = new int[Meads.Length];
			foreach (Fermenter fermenter in fermenters)
			{
				int making = Making(fermenter);
				if (making >= 0)
				{
					fermenting[making] += Makes(fermenter, Bases[making]);
				}
			}
			return(fermenting);
		}

		/// <summary>
		/// Lists a city's Brewery fermenters that are loaded (see DaysKey)
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>The fermenters</returns>
		internal static List<Fermenter> Fermenters(Village village)
		{
			return(LoadedObjects.Fermenters.Loaded().FindAll((Fermenter fermenter) => fermenter.m_nview != null && fermenter.m_nview.GetZDO().GetInt(DaysKey) > 0 && village.OwnsPiece(fermenter.transform.position)));
		}
	}
}
