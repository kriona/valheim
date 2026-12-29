namespace VikingVillages
{
	/// <summary>
	/// What a city's Weaver and Tavernkeepers craft, and how many of each the city keeps (see PLAINS_CITIES.md's Weaver
	/// and CITIES.md's Tavernkeeper) - the Weaver's Celebratory Caps, lox capes, linen capes and Midsummer Crowns, and the
	/// Tavernkeepers' Tankards and Horn of Celebration
	/// </summary>
	internal static class CityCrafts
	{
		/// <summary>
		/// The items' prefab names
		/// </summary>
		internal const string Cap = "HelmetCelebration";
		internal const string LoxCape = "CapeLox";
		internal const string LinenCape = CityColors.CapePrefab;
		internal const string Crown = "HelmetMidsummerCrown";
		internal const string Tankard = "Tankard";
		internal const string Horn = "TankardAnniversary";

		/// <summary>
		/// What a Midsummer Crown is crafted from, and where, since the game has turned its recipe off
		/// </summary>
		internal const string CrownIngredient = "Dandelion";
		internal const int CrownIngredientAmount = 10;
		internal const string CrownStation = "piece_workbench";

		/// <summary>
		/// How many Midsummer Crowns every city keeps for a wedding
		/// </summary>
		private const int WeddingCrowns = 2;

		/// <summary>
		/// Lists what a profession crafts, in the order it crafts them - the linen capes last, since the city's gear needs
		/// their linen thread too
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The items' prefab names, none for a profession that crafts none of them</returns>
		internal static string[] Makes(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.Weaver:
					return(new[] { LoxCape, Crown, Cap, LinenCape });
				case CityProfessions.Profession.Tavernkeeper:
					return(new[] { Horn, Tankard });
				default:
					return(new string[0]);
			}
		}

		/// <summary>
		/// Lists the chests an item is kept in, by their roles' names - every tavern's Tankard chest sharing its role
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>The roles' names</returns>
		internal static string[] Chests(string item)
		{
			switch (item)
			{
				case Cap:
					return(new[] { CityHomes.WeaverName + ":3", CityHomes.WeaverName + ":4" });
				case LoxCape:
				case LinenCape:
					return(new[] { CityHomes.WeaverName + ":2" });
				case Crown:
				case Horn:
					return(new[] { "Jarl:0" });
				case Tankard:
					return(new[] { CityDesigns.TavernName + ":1" });
				default:
					return(new string[0]);
			}
		}

		/// <summary>
		/// Works out how many of an item the city keeps - a cap and a Tankard for every Viking sleeping in the taverns and
		/// barracks, a lox cape for every Adventurer, 2 linen capes, 2 Midsummer Crowns and 1 Horn of Celebration. Every
		/// city Viking arrives in a linen cape (see CityGear.AddCape), so the spares are only for one who has lost theirs. A
		/// harbor keeps no capes, since its Vikings' feather capes keep them warm and the cold never gets to Dvergr
		/// </summary>
		/// <param name="city">The kind of city</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>How many</returns>
		internal static int Target(CityKind city, string item)
		{
			switch (item)
			{
				case Cap:
				case Tankard:
					return(city.SharedSleepers);
				case LoxCape:
					return((city.Id == CityKind.Harbor.Id) ? 0 : city.CountOf(CityProfessions.Profession.Adventurer, false));
				case LinenCape:
					return((city.Id == CityKind.Harbor.Id) ? 0 : 2);
				case Crown:
					return(WeddingCrowns);
				case Horn:
					return(1);
				default:
					return(0);
			}
		}

		/// <summary>
		/// Works out how many Midsummer Crowns the city wants in the Jarl's wardrobe - those kept for a wedding, and one more
		/// for a Jarl with none, like one who took a dead Jarl's place
		/// </summary>
		/// <param name="jarlLacks">Whether the city's Jarl has no crown</param>
		/// <returns>How many</returns>
		internal static int CrownsWanted(bool jarlLacks)
		{
			return(WeddingCrowns + (jarlLacks ? 1 : 0));
		}

		/// <summary>
		/// Checks whether the Jarl's wardrobe holds a Midsummer Crown for the Jarl past those kept for a wedding
		/// </summary>
		/// <param name="held">How many it holds</param>
		/// <returns>True when it does</returns>
		internal static bool CrownToSpare(int held)
		{
			return(held > WeddingCrowns);
		}
	}
}
