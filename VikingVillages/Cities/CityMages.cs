using System.Collections.Generic;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Keeps a city's number of mages what it started with - whoever takes a dead mage's place is a mage, and whoever
	/// takes anyone else's isn't. The city notes how many mages it has in each place once its first vikings have all come
	/// (see Note), and a new one is a mage while it's short of them (see Replaces)
	/// </summary>
	internal static class CityMages
	{
		/// <summary>
		/// What picking whether a new viking is a mage needs to know of one of its people's places in the city - how many
		/// mages it started with and has, and how many of the place are open
		/// </summary>
		internal struct Place
		{
			public CityProfessions.Profession Profession;
			public int Started;
			public int Has;
			public int Open;

			/// <summary>
			/// How many mages it's short of
			/// </summary>
			public int Missing
			{
				get { return(Mathf.Max(0, Started - Has)); }
			}
		}

		/// <summary>
		/// The places mages have in a city - the Dvergr's only in the Watch, where each shift needs one
		/// </summary>
		private static readonly CityProfessions.Role[] Roles =
		{
			(CityProfessions.Profession.Watch, false),
			(CityProfessions.Profession.Hunter, false),
			(CityProfessions.Profession.Adventurer, false),
			new CityProfessions.Role { Profession = CityProfessions.Profession.Watch, Dvergr = true }
		};

		/// <summary>
		/// On a city's anchor, how many mages it started with in each of Roles
		/// </summary>
		private static readonly int[] StartedKeys = System.Array.ConvertAll(Roles, (CityProfessions.Role role) => ("kriona.VikingVillages.cityMages" + role.Profession + (role.Dvergr ? "Dvergr" : "")).GetStableHashCode());

		/// <summary>
		/// Notes on a city's anchor how many mages it started with
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="vikings">Its first vikings' ZDOs</param>
		public static void Note(Village village, List<ZDO> vikings)
		{
			if (!VikingGear.HasMages(CityKind.Of(village).Biome))
			{
				return;
			}
			int[] counts = Count(MagesOf(village, vikings));
			for (int i = 0; i < Roles.Length; i++)
			{
				village.Zdo.Set(StartedKeys[i], counts[i]);
			}
		}

		/// <summary>
		/// Counts the Viking mages a city started with, and keeps, leaving out its Dvergr - so those out on quests and the
		/// dead soon to be replaced count too
		/// </summary>
		/// <param name="village">The city</param>
		/// <returns>How many, 0 until its first vikings have all come (see Note)</returns>
		public static int StartedVikings(Village village)
		{
			return(VikingsAmong(System.Array.ConvertAll(StartedKeys, (int key) => village.Zdo.GetInt(key))));
		}

		/// <summary>
		/// Adds up the Viking mages among counts of a city's mages, leaving out its Dvergr
		/// </summary>
		/// <param name="counts">How many mages it has, by the same index as Roles</param>
		/// <returns>How many are Vikings</returns>
		internal static int VikingsAmong(int[] counts)
		{
			int mages = 0;
			for (int i = 0; i < Roles.Length; i++)
			{
				mages += (Roles[i].Dvergr ? 0 : counts[i]);
			}
			return(mages);
		}

		/// <summary>
		/// Counts a city's mages in each of Roles
		/// </summary>
		/// <param name="mages">What each of the city's mages is</param>
		/// <returns>How many, by the same index as Roles</returns>
		internal static int[] Count(List<CityProfessions.Role> mages)
		{
			return(System.Array.ConvertAll(Roles, (CityProfessions.Role role) => mages.FindAll((CityProfessions.Role mage) => mage.Equals(role)).Count));
		}

		/// <summary>
		/// Lists what each of a city's mages is, those out on its quests too
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">Its vikings' ZDOs</param>
		/// <returns>What each is</returns>
		private static List<CityProfessions.Role> MagesOf(Village village, List<ZDO> vikings)
		{
			List<CityProfessions.Role> mages = vikings.FindAll(VikingCore.IsMage).ConvertAll(CityProfessions.RoleOf);
			mages.AddRange(VillageQuests.MagesAway(village, vikings));
			return(mages);
		}

		/// <summary>
		/// Checks whether a viking coming to replace one of a city's dead comes for a mage (see TakesMagesPlace)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="vikings">The city's other vikings' ZDOs</param>
		/// <param name="profession">The new one's profession</param>
		/// <param name="dvergr">Whether it's one of a harbor's Dvergr</param>
		/// <returns>True when it does, and is to be a mage</returns>
		public static bool Replaces(Village village, List<ZDO> vikings, CityProfessions.Profession profession, bool dvergr)
		{
			int[] started = System.Array.ConvertAll(StartedKeys, (int key) => village.Zdo.GetInt(key));
			return(TakesMagesPlace(PlacesOf(CityKind.Of(village), started, CityProfessions.FilledIn(village, vikings), MagesOf(village, vikings), dvergr), profession));
		}

		/// <summary>
		/// Lists the places of one of a city's peoples that have mages, with its mages in any other profession, like one who
		/// has become Jarl, as one place more
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="started">How many mages it started with, by the same index as Roles</param>
		/// <param name="filled">What each of the city's vikings is</param>
		/// <param name="mages">What each of its mages is</param>
		/// <param name="dvergr">Whether to list the Dvergr's places</param>
		/// <returns>The places</returns>
		internal static List<Place> PlacesOf(CityKind city, int[] started, List<CityProfessions.Role> filled, List<CityProfessions.Role> mages, bool dvergr)
		{
			int[] has = Count(mages);
			List<Place> places = new List<Place>();
			int elsewhere = mages.FindAll((CityProfessions.Role mage) => mage.Dvergr == dvergr).Count;
			for (int i = 0; i < Roles.Length; i++)
			{
				CityProfessions.Role role = Roles[i];
				if (role.Dvergr != dvergr)
				{
					continue;
				}
				int open = 0;
				foreach (CityProfessions.Slot slot in city.Slots)
				{
					open += (slot.Role.Equals(role) ? Mathf.Max(0, slot.Count - city.CountIn(slot, filled)) : 0);
				}
				places.Add(new Place { Profession = role.Profession, Started = started[i], Has = has[i], Open = open });
				elsewhere -= has[i];
			}
			places.Add(new Place { Has = elsewhere });
			return(places);
		}

		/// <summary>
		/// Works out whether a new viking takes a mage's place - when the city is short of mages of its people, and either
		/// its own profession is, or the open places of the others that are can't make up for all of them, as when someone
		/// else in the city took up the dead mage's place and left theirs open
		/// </summary>
		/// <param name="places">Its people's places, with the mages in any other profession as one place</param>
		/// <param name="profession">The new one's profession, its place still open</param>
		/// <returns>True when it does</returns>
		internal static bool TakesMagesPlace(List<Place> places, CityProfessions.Profession profession)
		{
			int missing = 0;
			int own = 0;
			int others = 0;
			foreach (Place place in places)
			{
				missing += place.Started - place.Has;
				if (place.Profession == profession)
				{
					own = place.Missing;
				}
				else
				{
					others += Mathf.Min(place.Open, place.Missing);
				}
			}
			return(missing > 0 && (own > 0 || missing > others));
		}
	}
}
