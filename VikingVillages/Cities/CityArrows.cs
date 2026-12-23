using System.Collections.Generic;

namespace VikingVillages
{
	/// <summary>
	/// The arrows a city's Smith crafts for the barracks (see CITIES.md's Smith) - any its barracks' arrow chests keep,
	/// the good arrows and the practice arrows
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
		internal static readonly string[] Chests = { CityDesigns.BarracksName + ":1", CityDesigns.BarracksName + ":2" };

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
		/// barracks' chest for them, once their work time is over, once they can't carry another batch, or once there's
		/// nothing left to craft. Until then they hold on to them, so one trip takes them all
		/// </summary>
		/// <param name="carried">How many arrows they carry for the barracks</param>
		/// <param name="raid">Whether a raid is on the city</param>
		/// <param name="held">How many the barracks' chest for them holds, or -1 when it can't be seen</param>
		/// <param name="working">Whether it's their work time</param>
		/// <param name="room">How many more they can carry</param>
		/// <param name="batch">How many a craft makes</param>
		/// <param name="craftingLeft">Whether there may be something left to craft</param>
		/// <returns>What sends them off, or None to hold on to the arrows</returns>
		internal static Trip TripFor(int carried, bool raid, int held, bool working, int room, int batch, bool craftingLeft)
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
			return(craftingLeft ? Trip.None : Trip.NothingLeft);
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
	}
}
