using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The maps a wandering merchant sells - each marks places on the buyer's own map, and is only offered to a player
	/// with something on it they haven't found yet (see TRADER.md)
	/// </summary>
	/// <remarks>
	/// What a map marks is found from the village - the nearest of its places whose spot is still under the buyer's fog.
	/// Its biome goes by the village's, like the merchant's stock, and a map of the traders, the biome's boss or the next
	/// biome is sold in every biome it can mark something in
	/// </remarks>
	internal static class TraderMaps
	{
		/// <summary>
		/// What a map marks - the game's locations, the leviathans that haven't sunk, the biome after the village's, the
		/// world's cities (see CitySites) or the villages near the trader's
		/// </summary>
		internal enum Kind
		{
			Places,
			Leviathan,
			NextBiome,
			City,
			Village
		}

		/// <summary>
		/// The pin a map puts on the buyer's map - the boss's for a boss, the game's own icon of a trader's camp for a
		/// trader, the city's icon for a city (see CityMapIcon), the Home pin for a village (see VillageMapPins), the small
		/// dot for anything else
		/// </summary>
		internal enum Pin
		{
			Dot,
			Boss,
			Trader,
			City,
			Village
		}

		/// <summary>
		/// How far from the trader's village a village a map of villages marks can stand, and how near it one has to stand
		/// to be the trader's village itself, in meters - farms stand at least VillageSites.FarmGap apart
		/// </summary>
		internal const float VillageReach = 2000f;
		internal const float OwnVillageReach = 250f;

		/// <summary>
		/// One map - its ID, the name it's sold as after "Map: ", what each place is called on the buyer's map, what it
		/// marks and how many of them, the game's names of the locations it marks, the village biomes it's sold in, its
		/// pin and its price in coins
		/// </summary>
		internal class Offer
		{
			public string Id;
			public string Name;
			public string PinName;
			public Kind Kind;
			public int Count;
			public string[] Locations;
			public int EasiestBiome;
			public int HardestBiome;
			public Pin Pin;
			public int Price;

			/// <summary>
			/// The name it's sold as
			/// </summary>
			public string Title
			{
				get
				{
					return(Prefix + Name);
				}
			}
		}

		/// <summary>
		/// What every map's name starts with
		/// </summary>
		internal const string Prefix = "Map: ";

		/// <summary>
		/// What a map's copies are kept under in a merchant's stock, beside its wares, which no item's name looks like
		/// </summary>
		private const string StockPrefix = "map:";

		/// <summary>
		/// Checks whether a merchant carries one copy of a map a visit - the first player to buy it has it, and it's sold
		/// out for everyone else. That's every map but a trader's or a boss's (see NearestOnly), which each player buys
		/// while the nearest is unmarked on their own map
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>True when it does</returns>
		internal static bool IsOneCopy(Offer offer)
		{
			return(offer != null && !NearestOnly(offer));
		}

		/// <summary>
		/// Gets what a map's copies are kept under in a merchant's stock
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>The key</returns>
		internal static string StockKey(Offer offer)
		{
			return(StockPrefix + offer.Id);
		}

		/// <summary>
		/// Makes a map of places - the nearest few of some locations - sold in one village biome or a range of them
		/// </summary>
		/// <param name="id">Its ID</param>
		/// <param name="name">Its name after "Map: "</param>
		/// <param name="pinName">What each place is called on the map</param>
		/// <param name="count">How many places it marks</param>
		/// <param name="easiest">The easiest village biome it's sold in</param>
		/// <param name="hardest">The hardest village biome it's sold in</param>
		/// <param name="pin">Its pin</param>
		/// <param name="price">Its price</param>
		/// <param name="locations">The game's names of the locations it marks</param>
		/// <returns>The map</returns>
		private static Offer Places(string id, string name, string pinName, int count, int easiest, int hardest, Pin pin, int price, params string[] locations)
		{
			return(new Offer { Id = id, Name = name, PinName = pinName, Kind = Kind.Places, Count = count, Locations = locations, EasiestBiome = easiest, HardestBiome = hardest, Pin = pin, Price = price });
		}

		/// <summary>
		/// Every map a merchant can sell
		/// </summary>
		internal static readonly Offer[] All = new Offer[]
		{
			Places("haldor", "Haldor", "Haldor", 1, TraderStock.Meadows, TraderStock.DeepNorth, Pin.Trader, 250, "Vendor_BlackForest"),
			Places("hildir", "Hildir", "Hildir", 1, TraderStock.Meadows, TraderStock.DeepNorth, Pin.Trader, 250, "Hildir_camp"),
			Places("bogwitch", "Bog Witch", "Bog Witch", 1, TraderStock.Meadows, TraderStock.DeepNorth, Pin.Trader, 250, "BogWitch_Camp"),
			Places("boss.meadows", "Eikthyr", "Eikthyr", 1, TraderStock.Meadows, TraderStock.Meadows, Pin.Boss, 30, "Eikthyrnir"),
			Places("boss.blackforest", "The Elder", "The Elder", 1, TraderStock.BlackForest, TraderStock.BlackForest, Pin.Boss, 60, "GDKing"),
			Places("boss.swamp", "Bonemass", "Bonemass", 1, TraderStock.Swamp, TraderStock.Swamp, Pin.Boss, 100, "Bonemass"),
			Places("boss.mountains", "Moder", "Moder", 1, TraderStock.Mountains, TraderStock.Mountains, Pin.Boss, 150, "Dragonqueen"),
			Places("boss.plains", "Yagluth", "Yagluth", 1, TraderStock.Plains, TraderStock.Plains, Pin.Boss, 200, "GoblinKing"),
			Places("boss.mistlands", "The Queen", "The Queen", 1, TraderStock.Mistlands, TraderStock.Mistlands, Pin.Boss, 250, "Mistlands_DvergrBossEntrance1"),
			Places("boss.ashlands", "Fader", "Fader", 1, TraderStock.Ashlands, TraderStock.Ashlands, Pin.Boss, 300, "FaderLocation"),
			Places("boss.deepnorth", "The Prison", "The Prison", 1, TraderStock.DeepNorth, TraderStock.DeepNorth, Pin.Boss, 350, "bosslocation"),
			Places("burialchambers", "Burial Chambers", "Burial Chambers", 3, TraderStock.BlackForest, TraderStock.BlackForest, Pin.Dot, 60, "Crypt2", "Crypt3", "Crypt4"),
			Places("trollcave", "Troll Cave", "Troll Cave", 1, TraderStock.BlackForest, TraderStock.BlackForest, Pin.Dot, 40, "TrollCave02"),
			Places("sunkencrypts", "Sunken Crypts", "Sunken Crypt", 3, TraderStock.Swamp, TraderStock.Swamp, Pin.Dot, 80, "SunkenCrypt4"),
			new Offer { Id = "leviathan", Name = "Leviathan", PinName = "Leviathan", Kind = Kind.Leviathan, Count = 1, Locations = new string[] { "Leviathan" }, EasiestBiome = TraderStock.Swamp, HardestBiome = TraderStock.Swamp, Pin = Pin.Dot, Price = 60 },
			Places("frostcaves", "Frost Caves", "Frost Caves", 2, TraderStock.Mountains, TraderStock.Mountains, Pin.Dot, 80, "MountainCave02"),
			Places("fulingvillages", "Fuling Villages", "Fuling Village", 2, TraderStock.Plains, TraderStock.Plains, Pin.Dot, 80, "GoblinCamp2"),
			Places("tarpits", "Tar Pits", "Tar Pit", 2, TraderStock.Plains, TraderStock.Plains, Pin.Dot, 60, "TarPit1", "TarPit2", "TarPit3"),
			new Offer { Id = "city", Name = "City", PinName = "City", Kind = Kind.City, Count = 1, Locations = new string[0], EasiestBiome = TraderStock.Meadows, HardestBiome = TraderStock.DeepNorth, Pin = Pin.City, Price = 100 },
			new Offer { Id = "village", Name = "Village", PinName = "Village", Kind = Kind.Village, Count = 1, Locations = new string[0], EasiestBiome = TraderStock.Meadows, HardestBiome = TraderStock.DeepNorth, Pin = Pin.Village, Price = 50 },
			Places("dvergroutpost", "Dvergr Outpost", "Dvergr Outpost", 1, TraderStock.Mistlands, TraderStock.Mistlands, Pin.Dot, 100, "Mistlands_GuardTower1_new", "Mistlands_GuardTower2_new", "Mistlands_GuardTower3_new", "Mistlands_Lighthouse1_new"),
			Places("infestedmine", "Infested Mine", "Infested Mine", 1, TraderStock.Mistlands, TraderStock.Mistlands, Pin.Dot, 120, "Mistlands_DvergrTownEntrance1", "Mistlands_DvergrTownEntrance2"),
			Places("putridhole", "Putrid Hole", "Putrid Hole", 1, TraderStock.Ashlands, TraderStock.Ashlands, Pin.Dot, 120, "MorgenHole1", "MorgenHole2", "MorgenHole3"),
			Places("charredfortress", "Charred Fortress", "Charred Fortress", 1, TraderStock.Ashlands, TraderStock.Ashlands, Pin.Dot, 150, "CharredFortress"),
			Places("lavaleviathan", "Lava Leviathan", "Lava Leviathan", 1, TraderStock.Ashlands, TraderStock.Ashlands, Pin.Dot, 100, "LeviathanLava"),
			Places("tomb", "Tomb of Lord Reto", "Tomb of Lord Reto", 1, TraderStock.Ashlands, TraderStock.Ashlands, Pin.Dot, 200, "PlaceofMystery1"),
			Places("abandonedvillage", "Abandoned Village", "Abandoned Village", 1, TraderStock.DeepNorth, TraderStock.DeepNorth, Pin.Dot, 150, "NorthVillage"),
			Places("morkhalla", "Mörkhalla", "Mörkhalla", 1, TraderStock.DeepNorth, TraderStock.DeepNorth, Pin.Dot, 200, "morkborg"),
			new Offer { Id = "nextbiome", Name = "", PinName = "", Kind = Kind.NextBiome, Count = 1, Locations = new string[0], EasiestBiome = TraderStock.Meadows, HardestBiome = TraderStock.Plains, Pin = Pin.Dot, Price = 0 }
		};

		/// <summary>
		/// The names of the biomes, the way a map of the next biome is called after them
		/// </summary>
		internal static readonly string[] BiomeNames = { "Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands", "Deep North" };

		/// <summary>
		/// What a map of the next biome costs from each village biome, easiest first
		/// </summary>
		internal static readonly int[] NextBiomePrices = { 20, 40, 60, 80, 100 };

		/// <summary>
		/// Lists the maps sold at a village of a biome
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <returns>The maps, in the order of All</returns>
		internal static List<Offer> For(int biome)
		{
			List<Offer> offers = new List<Offer>();
			foreach (Offer offer in All)
			{
				if (biome >= offer.EasiestBiome && biome <= offer.HardestBiome)
				{
					offers.Add((offer.Kind == Kind.NextBiome) ? NextBiome(biome) : offer);
				}
			}
			return(offers);
		}

		/// <summary>
		/// Makes the map of the biome after a village's
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <returns>The map</returns>
		internal static Offer NextBiome(int biome)
		{
			int next = Mathf.Clamp(biome + 1, 0, BiomeNames.Length - 1);
			return(new Offer { Id = "nextbiome", Name = BiomeNames[next], PinName = BiomeNames[next], Kind = Kind.NextBiome, Count = 1, Locations = new string[0], EasiestBiome = biome, HardestBiome = biome, Pin = Pin.Dot, Price = NextBiomePrices[Mathf.Clamp(biome, 0, NextBiomePrices.Length - 1)] });
		}

		/// <summary>
		/// Checks whether a map marks a place by its name - a city or a village
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>True when it does</returns>
		private static bool Named(Offer offer)
		{
			return(offer.Kind == Kind.City || offer.Kind == Kind.Village);
		}

		/// <summary>
		/// Gets the name a map is sold as for the places it marks - a city's or village's map by its name, with "(City)"
		/// or "(Village)" after it, or plain "City" or "Village" while it has no name
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="placeName">The name of the place it marks, or "" or null when it has none</param>
		/// <returns>The name</returns>
		internal static string TitleFor(Offer offer, string placeName)
		{
			if (!Named(offer) || string.IsNullOrEmpty(placeName))
			{
				return(offer.Title);
			}
			return(Prefix + placeName + " (" + offer.Name + ")");
		}

		/// <summary>
		/// Gets what a place a map marks is called on the buyer's map - a city or village by its name, or the map's own
		/// name for its places
		/// </summary>
		/// <param name="offer">The map</param>
		/// <param name="placeName">The name of the place, or "" or null when it has none</param>
		/// <returns>The pin's name</returns>
		internal static string PinNameFor(Offer offer, string placeName)
		{
			return((Named(offer) && !string.IsNullOrEmpty(placeName)) ? placeName : offer.PinName);
		}

		/// <summary>
		/// Checks whether a village is one a map of villages can mark - within VillageReach of the trader's village, and
		/// not the trader's village itself
		/// </summary>
		/// <param name="distance">How far the village stands from the trader's, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool InVillageReach(float distance)
		{
			return(distance > OwnVillageReach && distance <= VillageReach);
		}

		/// <summary>
		/// Gets the map of a city, which a city's Merchant sells of each of the world's other cities (see ShopCities)
		/// </summary>
		/// <returns>The map</returns>
		internal static Offer CityMap()
		{
			return(System.Array.Find(All, (Offer offer) => offer.Kind == Kind.City));
		}

		/// <summary>
		/// The IDs of the maps a city's Merchant sells besides those of the world's cities - Yagluth's, since a city may
		/// be built over ruins in the Plains whose vegvisir shows the way to his altar
		/// </summary>
		private static readonly string[] ShopPlaceMapIds = { "boss.plains" };

		/// <summary>
		/// Lists the maps a city's Merchant sells besides those of the world's cities (see ShopPlaceMapIds), sold as a
		/// wandering trader sells them
		/// </summary>
		/// <returns>The maps</returns>
		internal static List<Offer> ShopPlaceMaps()
		{
			List<Offer> maps = new List<Offer>();
			foreach (string id in ShopPlaceMapIds)
			{
				Offer map = System.Array.Find(All, (Offer offer) => offer.Id == id);
				if (map != null)
				{
					maps.Add(map);
				}
			}
			return(maps);
		}

		/// <summary>
		/// Lists every map a city's Merchant sells - the map of each of the world's other cities and those of
		/// ShopPlaceMaps
		/// </summary>
		/// <returns>The maps</returns>
		internal static List<Offer> ShopMaps()
		{
			List<Offer> maps = new List<Offer> { CityMap() };
			maps.AddRange(ShopPlaceMaps());
			return(maps);
		}

		/// <summary>
		/// Picks the cities a city's Merchant sells maps of to a player - every one of the world's cities but their own
		/// that the player hasn't found, each a map of its own, with no limit to how many are sold
		/// </summary>
		/// <param name="places">Where the cities' anchors stand</param>
		/// <param name="home">Where the Merchant's own city's anchor stands</param>
		/// <param name="hidden">Whether each city is still to be found by the player</param>
		/// <returns>The indexes of the cities picked</returns>
		internal static List<int> ShopCities(IList<Vector3> places, Vector3 home, IList<bool> hidden)
		{
			List<int> picked = new List<int>();
			for (int i = 0; i < places.Count; i++)
			{
				if (i < hidden.Count && hidden[i] && Utils.DistanceXZ(places[i], home) > HomeMatch)
				{
					picked.Add(i);
				}
			}
			return(picked);
		}

		/// <summary>
		/// How near a city's anchor stands to the Merchant's own city's to be theirs, in meters
		/// </summary>
		private const float HomeMatch = 1f;

		/// <summary>
		/// Finds a map by its ID among those sold at a village of a biome
		/// </summary>
		/// <param name="biome">The village's biome</param>
		/// <param name="id">The ID</param>
		/// <returns>The map, or null</returns>
		internal static Offer Find(int biome, string id)
		{
			return(For(biome).Find((Offer offer) => offer.Id == id));
		}

		/// <summary>
		/// Checks whether a map only marks the nearest of its places, and is only sold while that one has no marker of
		/// its kind on the buyer's map - a map of a trader or a boss, so a player who has it marked has no use for it, and
		/// one who has a farther one marked still does
		/// </summary>
		/// <param name="offer">The map</param>
		/// <returns>True when it does</returns>
		internal static bool NearestOnly(Offer offer)
		{
			return(offer.Kind == Kind.Places && (offer.Pin == Pin.Boss || offer.Pin == Pin.Trader));
		}

		/// <summary>
		/// Picks which of a map's places a player gets - the nearest of those still to be found, as many as the map
		/// marks, or for a map that marks only the nearest (see NearestOnly), that one while it's still to be found
		/// </summary>
		/// <param name="distances">How far each place is from the village</param>
		/// <param name="hidden">Whether each place is still to be found by the player</param>
		/// <param name="count">How many the map marks</param>
		/// <param name="nearestOnly">Whether it only marks the nearest place</param>
		/// <returns>The indexes of the places picked, nearest first - none when there's nothing left to find</returns>
		internal static List<int> Pick(IList<float> distances, IList<bool> hidden, int count, bool nearestOnly)
		{
			List<int> order = new List<int>();
			for (int i = 0; i < distances.Count; i++)
			{
				if (nearestOnly || (i < hidden.Count && hidden[i]))
				{
					order.Add(i);
				}
			}
			order.Sort((int a, int b) => distances[a].CompareTo(distances[b]));
			if (nearestOnly)
			{
				return((order.Count > 0 && order[0] < hidden.Count && hidden[order[0]]) ? order.GetRange(0, 1) : new List<int>());
			}
			if (order.Count > count)
			{
				order.RemoveRange(count, order.Count - count);
			}
			return(order);
		}
	}
}
