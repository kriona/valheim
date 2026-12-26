using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The arrows a city's Smith crafts for the barracks (see CITIES.md's Smith) - any its barracks' arrow chests keep,
	/// the good arrows and the practice arrows - and which chest its vikings fetch arrows from
	/// </summary>
	internal static class CityArrows
	{
		/// <summary>
		/// Arrows whose ammo type is the one the Smith crafts
		/// </summary>
		internal const string AmmoSample = "ArrowWood";

		/// <summary>
		/// The barracks' chests of arrows, by their roles' names - the good arrows, then the practice arrows
		/// </summary>
		internal const string PracticeChest = CityDesigns.BarracksName + ":2";
		internal static readonly string[] Chests = { CityDesigns.BarracksName + ":1", PracticeChest };

		/// <summary>
		/// How many training sessions' worth of wooden arrows the Smith keeps in the practice chest - one for each of the
		/// barracks' training dummies
		/// </summary>
		internal const int PracticeSessions = 4;

		/// <summary>
		/// What sends the Smith off to the barracks with the arrows they carry (see TripFor), None while they hold on to
		/// them
		/// </summary>
		internal enum Trip
		{
			None,
			Raid,
			BarracksOut,
			WorkOver,
			Full,
			PracticeStocked,
			NothingLeft
		}

		/// <summary>
		/// The barracks' chest that keeps each item looked up so far, by prefab name, null for one neither keeps (see
		/// ChestFor)
		/// </summary>
		private static readonly Dictionary<string, string> chestsFound = new Dictionary<string, string>();

		/// <summary>
		/// Finds the barracks' chest that keeps some arrows
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <returns>The chest's role's name, or null when no barracks chest keeps them</returns>
		internal static string ChestFor(string prefab)
		{
			if (chestsFound.TryGetValue(prefab, out string found))
			{
				return(found);
			}
			CityChests.Facts facts = new CityChests.Facts { Prefab = prefab, MaxStack = 100 };
			foreach (string role in Chests)
			{
				CityChests.Kept[] keeps = CityChests.RoleFrom(role);
				if (keeps != null && CityChests.KeptBy(keeps, facts) != null)
				{
					found = role;
					break;
				}
			}
			chestsFound[prefab] = found;
			return(found);
		}

		/// <summary>
		/// Decides whether the Smith takes the arrows they carry to the barracks now - in a raid, with none left in the
		/// barracks' chest for them, once their work time is over, once they can't carry another batch, once the wooden
		/// arrows among them fill up the practice chest's stock (see WantsPractice), or once there's nothing left to craft.
		/// Until then they hold on to them, so one trip takes them all
		/// </summary>
		/// <param name="carried">How many arrows they carry for the barracks</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="held">How many the barracks' chest for them holds, or -1 when it can't be seen</param>
		/// <param name="working">Whether it's their work time</param>
		/// <param name="room">How many more they can carry</param>
		/// <param name="batch">How many a craft makes</param>
		/// <param name="practiceStocked">Whether they carry the last wooden arrows the practice chest is short of</param>
		/// <param name="craftingLeft">Whether there may be something left to craft</param>
		/// <returns>What sends them off, or None to hold on to the arrows</returns>
		internal static Trip TripFor(int carried, bool raid, int held, bool working, int room, int batch, bool practiceStocked, bool craftingLeft)
		{
			if (carried <= 0)
			{
				return(Trip.None);
			}
			if (raid)
			{
				return(Trip.Raid);
			}
			if (held == 0)
			{
				return(Trip.BarracksOut);
			}
			if (!working)
			{
				return(Trip.WorkOver);
			}
			if (room < batch)
			{
				return(Trip.Full);
			}
			if (practiceStocked)
			{
				return(Trip.PracticeStocked);
			}
			return(craftingLeft ? Trip.None : Trip.NothingLeft);
		}

		/// <summary>
		/// Checks whether the Smith crafts another batch of wooden arrows for the practice chest - they start once it's
		/// short of a whole session's worth, and then go on until it has PracticeSessions of them, so they don't set out
		/// for a batch at a time
		/// </summary>
		/// <param name="held">How many wooden arrows the chest holds</param>
		/// <param name="coming">How many are on their way to it, carried or being crafted, the Smith's included</param>
		/// <param name="started">Whether the Smith carries some for it already</param>
		/// <param name="session">How many a training session takes</param>
		/// <returns>True when they do</returns>
		internal static bool WantsPractice(int held, int coming, bool started, int session)
		{
			int shortBy = PracticeSessions * session - held - coming;
			return(shortBy >= (started ? 1 : session));
		}

		/// <summary>
		/// Some arrows the city's chests hold - the damage one deals, whether they're silver and how many there are
		/// </summary>
		internal struct Stored
		{
			public float Damage;
			public bool Silver;
			public int Count;
		}

		/// <summary>
		/// How many arrows at least as strong as one in the city's chests are enough that the Merchant doesn't buy it
		/// </summary>
		internal const int Plenty = 1000;

		/// <summary>
		/// Checks whether the Merchant buys an arrow when the barracks run low on it - of the practice arrows only the
		/// wooden ones, which the city's vikings train with, and of the rest only while the city's chests hold fewer than
		/// Plenty that are as strong or stronger. Archers take the arrows that deal the most damage and keep silver ones
		/// apart for the undead, so silver arrows are only weighed against silver ones
		/// </summary>
		/// <param name="prefab">The arrow's prefab name</param>
		/// <param name="damage">The damage one deals</param>
		/// <param name="silver">Whether it's silver (see VikingSilver.IsSilverArrows)</param>
		/// <param name="stored">The arrows the city's chests hold</param>
		/// <returns>True when they do</returns>
		internal static bool Buys(string prefab, float damage, bool silver, List<Stored> stored)
		{
			if (ChestFor(prefab) == PracticeChest)
			{
				return(prefab == AmmoSample);
			}
			int enough = 0;
			foreach (Stored arrows in stored)
			{
				if (arrows.Silver == silver && arrows.Damage >= damage)
				{
					enough += arrows.Count;
				}
			}
			return(enough < Plenty);
		}

		/// <summary>
		/// Counts the arrows among what a viking carries that go in one of the barracks' chests, whatever their kind,
		/// since they share its slots
		/// </summary>
		/// <param name="role">The chest's role's name</param>
		/// <param name="carried">How many of each item it carries, by prefab name</param>
		/// <returns>How many</returns>
		internal static int Waiting(string role, Dictionary<string, int> carried)
		{
			int count = 0;
			foreach (KeyValuePair<string, int> item in carried)
			{
				if (ChestFor(item.Key) == role)
				{
					count += item.Value;
				}
			}
			return(count);
		}

		/// <summary>
		/// Checks whether a barracks' chest has room for another batch past the arrows already on their way to it
		/// </summary>
		/// <param name="room">How many more the chest takes, or int.MaxValue when it can't be seen</param>
		/// <param name="waiting">How many the city's vikings carry for it</param>
		/// <param name="batch">How many a craft makes</param>
		/// <returns>True when it has</returns>
		internal static bool WantsBatch(int room, int waiting, int batch)
		{
			return(room != int.MaxValue && room - waiting >= batch);
		}

		/// <summary>
		/// How near the way to a chest an enemy inside the walls has to be to cut it off, in meters
		/// </summary>
		internal const float CutReach = 10f;

		/// <summary>
		/// A chest holding arrows a city's viking could fetch (see PickChest)
		/// </summary>
		internal struct Source
		{
			/// <summary>
			/// The chest's role's name, or "" for none
			/// </summary>
			public string Role;

			/// <summary>
			/// How far off it is, in meters
			/// </summary>
			public float Distance;

			/// <summary>
			/// Whether an enemy inside the walls cuts off the way to it (see WayCut)
			/// </summary>
			public bool Cut;
		}

		/// <summary>
		/// Picks the chest a city's viking fetches arrows from - the barracks' good arrows, then its practice arrows, then
		/// the nearest other chest, leaving those an enemy cuts off for last, the nearest of them first
		/// </summary>
		/// <param name="sources">The chests holding arrows it needs</param>
		/// <returns>The chest's index in the list, or -1 when the list is empty</returns>
		internal static int PickChest(List<Source> sources)
		{
			int best = -1;
			int bestRank = int.MaxValue;
			for (int i = 0; i < sources.Count; i++)
			{
				int inBarracks = System.Array.IndexOf(Chests, sources[i].Role);
				int rank = (sources[i].Cut ? Chests.Length + 1 : ((inBarracks >= 0) ? inBarracks : Chests.Length));
				if (rank < bestRank || (rank == bestRank && sources[i].Distance < sources[best].Distance))
				{
					best = i;
					bestRank = rank;
				}
			}
			return(best);
		}

		/// <summary>
		/// Checks whether an enemy cuts off the way to a chest - one stands within CutReach of the line to it
		/// </summary>
		/// <param name="from">Where the viking stands</param>
		/// <param name="to">Where the chest stands</param>
		/// <param name="enemies">Where the enemies inside the walls stand</param>
		/// <returns>True when one does</returns>
		internal static bool WayCut(Vector2 from, Vector2 to, List<Vector2> enemies)
		{
			return(enemies.Exists((Vector2 enemy) => VillageStakeWall.DistanceToSegment(enemy, from, to) <= CutReach));
		}

		/// <summary>
		/// Checks whether a chest still has arrows worth fetching once those already on their way to it have taken theirs,
		/// the best first
		/// </summary>
		/// <param name="arrows">The chest's arrows the viking would take, sorted in place, best first</param>
		/// <param name="spokenFor">How many the others on their way take</param>
		/// <param name="betterThan">The damage an arrow has to beat to be worth fetching</param>
		/// <returns>True when it has</returns>
		internal static bool LeavesArrows(List<VillageLife.ArrowStack> arrows, int spokenFor, float betterThan)
		{
			arrows.Sort((VillageLife.ArrowStack a, VillageLife.ArrowStack b) => b.Damage.CompareTo(a.Damage));
			foreach (VillageLife.ArrowStack stack in arrows)
			{
				if (stack.Stack > spokenFor)
				{
					return(stack.Damage > betterThan);
				}
				spokenFor -= stack.Stack;
			}
			return(false);
		}
	}
}
