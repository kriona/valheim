namespace VikingVillages
{
	/// <summary>
	/// When a harbor raids infested mines for the royal jelly and blood clots its food and meads take (see
	/// MISTLANDS_CITIES.md's Blood Clots and Royal Jelly). Every raid brings home both, whichever it goes for
	/// </summary>
	internal static class HarborMines
	{
		internal const string RoyalJelly = "RoyalJelly";
		internal const string BloodClot = "GiantBloodSack";

		/// <summary>
		/// One of the finds a harbor raids for - its prefab name, how few of it put the raid ahead of the harbor's goal,
		/// how many the harbor keeps, and about how many a raid brings home (see QuestLoot.Sources)
		/// </summary>
		internal struct Find
		{
			public string Item;
			public int LowAt;
			public int Kept;
			public int Haul;
		}

		/// <summary>
		/// What a harbor raids for, the first first. The feasts, 3 mages and the healing mead take up to 26 royal jelly a
		/// day, and the mead 4 blood clots, so it's low on either with under 3 days of it
		/// </summary>
		internal static readonly Find[] Finds =
		{
			new Find { Item = RoyalJelly, LowAt = 78, Kept = 200, Haul = 52 },
			new Find { Item = BloodClot, LowAt = 12, Kept = 50, Haul = 22 }
		};

		/// <summary>
		/// Works out what a harbor raids an infested mine for - the first of Finds it's low on, or with none low, the first
		/// with room for a whole raid's in what it keeps
		/// </summary>
		/// <param name="heldOf">Counts how much of an item the harbor has or is on its way home, by prefab name</param>
		/// <param name="low">Set to whether it's low on it, so the raid goes ahead of the harbor's goal</param>
		/// <returns>The find, or null when it has enough of both</returns>
		internal static Find? Wanted(System.Func<string, int> heldOf, out bool low)
		{
			foreach (Find find in Finds)
			{
				if (heldOf(find.Item) < find.LowAt)
				{
					low = true;
					return(find);
				}
			}
			low = false;
			foreach (Find find in Finds)
			{
				if (heldOf(find.Item) + find.Haul <= find.Kept)
				{
					return(find);
				}
			}
			return(null);
		}

		/// <summary>
		/// Gets how many of a find a harbor keeps
		/// </summary>
		/// <param name="item">The find's prefab name</param>
		/// <returns>How many, 0 for what isn't one of Finds</returns>
		internal static int KeptOf(string item)
		{
			return(System.Array.Find(Finds, (Find find) => find.Item == item).Kept);
		}
	}
}
