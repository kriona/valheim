using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which maps a wandering merchant sells in each biome and which places a map marks for a player
	/// </summary>
	public class TraderMapsTests
	{
		/// <summary>
		/// Checks that the traders' maps are sold everywhere, and a boss's map only in its own biome
		/// </summary>
		[Fact]
		public void MapsFollowTheVillagesBiome()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				Assert.NotNull(TraderMaps.Find(biome, "haldor"));
				Assert.NotNull(TraderMaps.Find(biome, "bogwitch"));
			}
			Assert.NotNull(TraderMaps.Find(TraderStock.Mountains, "boss.mountains"));
			Assert.Null(TraderMaps.Find(TraderStock.Plains, "boss.mountains"));
			Assert.NotNull(TraderMaps.Find(TraderStock.DeepNorth, "boss.deepnorth"));
		}

		/// <summary>
		/// Checks that a city's Merchant sells the maps of the world's cities and Yagluth's, the boss map marking the
		/// nearest altar as a wandering trader's does
		/// </summary>
		[Fact]
		public void ACitysMerchantSellsCityMapsAndYagluths()
		{
			List<TraderMaps.Offer> maps = TraderMaps.ShopMaps();
			Assert.Equal(new List<string> { "city", "boss.plains" }, maps.ConvertAll((TraderMaps.Offer offer) => offer.Id));
			TraderMaps.Offer yagluth = TraderMaps.ShopPlaceMaps().Find((TraderMaps.Offer offer) => offer.Id == "boss.plains");
			Assert.Same(TraderMaps.Find(TraderStock.Plains, "boss.plains"), yagluth);
			Assert.Equal("Map: Yagluth", yagluth.Title);
			Assert.True(TraderMaps.NearestOnly(yagluth));
			Assert.DoesNotContain(TraderMaps.ShopPlaceMaps(), (TraderMaps.Offer offer) => offer.Kind == TraderMaps.Kind.City);
		}

		/// <summary>
		/// Checks that a city's map is sold in every biome, one copy a visit, marking the nearest city still to be found,
		/// which the server looks for among the world's cities
		/// </summary>
		[Fact]
		public void ACitysMapIsSoldInEveryBiome()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				TraderMaps.Offer city = TraderMaps.Find(biome, "city");
				Assert.NotNull(city);
				Assert.Equal("Map: City", city.Title);
				Assert.Equal(1, city.Count);
				Assert.False(TraderMaps.NearestOnly(city));
				Assert.True(TraderMaps.IsOneCopy(city));
			}
			Assert.Equal(2, TraderMapSearch.SearchFor(TraderMaps.Kind.City));
			Assert.Equal(1, TraderMapSearch.SearchFor(TraderMaps.Kind.Leviathan));
			Assert.Equal(0, TraderMapSearch.SearchFor(TraderMaps.Kind.Places));
		}

		/// <summary>
		/// Checks that a city's map is sold by the city's name with "(City)" after it and pins it by its name with the
		/// house, falling back to "City" while it has no name, and that other maps keep their own names
		/// </summary>
		[Fact]
		public void ACitysMapGoesByTheCitysName()
		{
			TraderMaps.Offer city = TraderMaps.Find(TraderStock.Plains, "city");
			Assert.Equal(TraderMaps.Pin.City, city.Pin);
			Assert.Equal("Map: Sundby (City)", TraderMaps.TitleFor(city, "Sundby"));
			Assert.Equal("Sundby", TraderMaps.PinNameFor(city, "Sundby"));
			Assert.Equal("Map: City", TraderMaps.TitleFor(city, ""));
			Assert.Equal("City", TraderMaps.PinNameFor(city, null));
			TraderMaps.Offer pits = TraderMaps.Find(TraderStock.Plains, "tarpits");
			Assert.Equal("Map: Tar Pits", TraderMaps.TitleFor(pits, "Sundby"));
			Assert.Equal("Tar Pit", TraderMaps.PinNameFor(pits, "Sundby"));
		}

		/// <summary>
		/// Checks that a village's map is sold in every biome, one copy a visit, by the village's name with "(Village)"
		/// after it, pinning it by its name with the house, and that the server looks for it among the world's villages
		/// </summary>
		[Fact]
		public void AVillagesMapIsSoldInEveryBiome()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				TraderMaps.Offer village = TraderMaps.Find(biome, "village");
				Assert.NotNull(village);
				Assert.Equal(1, village.Count);
				Assert.True(TraderMaps.IsOneCopy(village));
			}
			TraderMaps.Offer map = TraderMaps.Find(TraderStock.Swamp, "village");
			Assert.Equal(TraderMaps.Pin.Village, map.Pin);
			Assert.Equal("Map: Hedeby (Village)", TraderMaps.TitleFor(map, "Hedeby"));
			Assert.Equal("Hedeby", TraderMaps.PinNameFor(map, "Hedeby"));
			Assert.Equal("Map: Village", TraderMaps.TitleFor(map, ""));
			Assert.Equal("Village", TraderMaps.PinNameFor(map, null));
			Assert.Equal(3, TraderMapSearch.SearchFor(TraderMaps.Kind.Village));
			Assert.DoesNotContain(TraderMaps.ShopMaps(), (TraderMaps.Offer offer) => offer.Kind == TraderMaps.Kind.Village);
		}

		/// <summary>
		/// Checks that a village's map marks villages within 2000 meters of the trader's, leaving out the trader's own
		/// </summary>
		[Fact]
		public void AVillagesMapReachesTwoThousandMeters()
		{
			Assert.False(TraderMaps.InVillageReach(0f));
			Assert.False(TraderMaps.InVillageReach(200f));
			Assert.True(TraderMaps.InVillageReach(500f));
			Assert.True(TraderMaps.InVillageReach(2000f));
			Assert.False(TraderMaps.InVillageReach(2001f));
		}

		/// <summary>
		/// Checks that a map of the next biome is named after it and isn't sold from the Mistlands on
		/// </summary>
		[Fact]
		public void TheNextBiomesMapStopsAtTheMistlands()
		{
			TraderMaps.Offer swamp = TraderMaps.Find(TraderStock.BlackForest, "nextbiome");
			Assert.Equal("Map: Swamp", swamp.Title);
			Assert.Equal(40, swamp.Price);
			Assert.NotNull(TraderMaps.Find(TraderStock.Plains, "nextbiome"));
			Assert.Null(TraderMaps.Find(TraderStock.Mistlands, "nextbiome"));
		}

		/// <summary>
		/// Checks that every map has a name starting "Map: ", an ID of its own in each biome, and a price
		/// </summary>
		[Fact]
		public void MapsAreTidy()
		{
			for (int biome = TraderStock.Meadows; biome <= TraderStock.DeepNorth; biome++)
			{
				HashSet<string> ids = new HashSet<string>();
				foreach (TraderMaps.Offer offer in TraderMaps.For(biome))
				{
					Assert.StartsWith("Map: ", offer.Title);
					Assert.True(ids.Add(offer.Id));
					Assert.True(offer.Price > 0);
				}
			}
		}

		/// <summary>
		/// Checks that a map marks the nearest places still under the player's fog, as many as it marks
		/// </summary>
		[Fact]
		public void MarksTheNearestHiddenPlaces()
		{
			List<float> distances = new List<float> { 500f, 100f, 300f, 200f, 50f };
			List<bool> hidden = new List<bool> { true, true, true, true, false };
			Assert.Equal(new List<int> { 1, 3, 2 }, TraderMaps.Pick(distances, hidden, 3, false));
			Assert.Empty(TraderMaps.Pick(distances, new List<bool> { false, false, false, false, false }, 3, false));
		}

		/// <summary>
		/// Checks that a boss's map is only sold while the nearest boss place is unknown, even when a farther one is too
		/// </summary>
		[Fact]
		public void ABossMapOnlyMarksTheNearest()
		{
			List<float> distances = new List<float> { 900f, 400f };
			Assert.Equal(new List<int> { 1 }, TraderMaps.Pick(distances, new List<bool> { false, true }, 1, true));
			Assert.Empty(TraderMaps.Pick(distances, new List<bool> { true, false }, 1, true));
			Assert.True(TraderMaps.NearestOnly(TraderMaps.Find(TraderStock.Swamp, "boss.swamp")));
			Assert.False(TraderMaps.NearestOnly(TraderMaps.Find(TraderStock.Swamp, "sunkencrypts")));
		}

		/// <summary>
		/// Checks that a merchant carries one copy of every map but the traders' and bosses' maps, each kept under its own
		/// stock key that no item shares
		/// </summary>
		[Fact]
		public void MapsAreOneCopyButTradersAndBosses()
		{
			HashSet<string> keys = new HashSet<string>();
			foreach (TraderMaps.Offer offer in TraderMaps.All)
			{
				bool eachPlayer = (offer.Pin == TraderMaps.Pin.Trader || offer.Pin == TraderMaps.Pin.Boss);
				Assert.Equal(!eachPlayer, TraderMaps.IsOneCopy(offer));
				Assert.True(keys.Add(TraderMaps.StockKey(offer)));
				Assert.StartsWith("map:", TraderMaps.StockKey(offer));
			}
			Assert.True(TraderMaps.IsOneCopy(TraderMaps.Find(TraderStock.Plains, "fulingvillages")));
			Assert.True(TraderMaps.IsOneCopy(TraderMaps.Find(TraderStock.Meadows, "nextbiome")));
			Assert.False(TraderMaps.IsOneCopy(TraderMaps.Find(TraderStock.Plains, "boss.plains")));
			Assert.False(TraderMaps.IsOneCopy(TraderMaps.Find(TraderStock.Plains, "hildir")));
		}

		/// <summary>
		/// Checks that the traders' maps mark only the nearest camp, with its icon
		/// </summary>
		[Fact]
		public void TraderMapsUseTheTradersIcons()
		{
			foreach (string id in new string[] { "haldor", "hildir", "bogwitch" })
			{
				TraderMaps.Offer offer = TraderMaps.Find(TraderStock.Meadows, id);
				Assert.Equal(TraderMaps.Pin.Trader, offer.Pin);
				Assert.True(TraderMaps.NearestOnly(offer));
			}
		}

		/// <summary>
		/// Checks that a city's Merchant sells a map of every other city the player hasn't found, and never of their own
		/// </summary>
		[Fact]
		public void ACitysShopSellsTheOtherCitiesNotFound()
		{
			List<UnityEngine.Vector3> cities = new List<UnityEngine.Vector3> { new UnityEngine.Vector3(100f, 30f, 100f), new UnityEngine.Vector3(-2000f, 40f, 500f), new UnityEngine.Vector3(3000f, 35f, -900f) };
			UnityEngine.Vector3 home = new UnityEngine.Vector3(100.5f, 31f, 100f);
			Assert.Equal(new List<int> { 1, 2 }, TraderMaps.ShopCities(cities, home, new List<bool> { true, true, true }));
			Assert.Equal(new List<int> { 2 }, TraderMaps.ShopCities(cities, home, new List<bool> { true, false, true }));
			Assert.Empty(TraderMaps.ShopCities(cities, home, new List<bool> { false, false, false }));
			Assert.Equal(TraderMaps.Kind.City, TraderMaps.CityMap().Kind);
		}

		/// <summary>
		/// Checks that two answers of map places count as the same only with the same places for the same maps, in the
		/// same order
		/// </summary>
		[Fact]
		public void TellsWhenMapPlacesChanged()
		{
			UnityEngine.Vector3 home = new UnityEngine.Vector3(100f, 30f, 100f);
			UnityEngine.Vector3 far = new UnityEngine.Vector3(3700f, 43f, 2650f);
			Dictionary<string, List<UnityEngine.Vector3>> one = new Dictionary<string, List<UnityEngine.Vector3>> { { "city", new List<UnityEngine.Vector3> { home } } };
			Dictionary<string, List<UnityEngine.Vector3>> same = new Dictionary<string, List<UnityEngine.Vector3>> { { "city", new List<UnityEngine.Vector3> { home } } };
			Dictionary<string, List<UnityEngine.Vector3>> more = new Dictionary<string, List<UnityEngine.Vector3>> { { "city", new List<UnityEngine.Vector3> { home, far } } };
			Assert.True(TraderWindow.SamePlaces(one, same));
			Assert.False(TraderWindow.SamePlaces(one, more));
			Assert.False(TraderWindow.SamePlaces(one, new Dictionary<string, List<UnityEngine.Vector3>>()));
			Assert.False(TraderWindow.SamePlaces(one, null));
			Assert.True(TraderWindow.SamePlaces(null, null));
		}
	}
}
