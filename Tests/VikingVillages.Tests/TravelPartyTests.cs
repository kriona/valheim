using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a group of vikings can do on the road together, the places a quest could go, and how a road is
	/// described for the log
	/// </summary>
	public class TravelPartyTests
	{
		[Fact]
		public void PartyKeepsToItsEasiestAndSailsItsHardest()
		{
			TravelParty party = new TravelParty();
			party.Add(3, false, true);
			party.Add(1, false, false);
			party.Add(6, false, false);
			Assert.Equal(1, party.Easiest);
			Assert.Equal(6, party.Hardest);
			Assert.False(party.Unteleportable);
		}

		/// <summary>
		/// Checks that a party with a viking of the Ashlands sails their drakkar, whoever else is along and whichever of
		/// them is added first, and one of the Deep North without them a longship
		/// </summary>
		[Fact]
		public void PartySailsTheBestBoatAmongThem()
		{
			TravelParty party = new TravelParty();
			party.Add(7, false, true);
			party.Add(5, false, false);
			Assert.Equal("longship", TravelTime.BoatName(party.Hardest));
			party.Add(6, false, false);
			Assert.Equal("drakkar", TravelTime.BoatName(party.Hardest));
			party.Add(7, false, false);
			Assert.Equal("drakkar", TravelTime.BoatName(party.Hardest));
		}

		/// <summary>
		/// Checks that one viking setting out alone is timed in a karve, but not with another along, on a quest or when
		/// it's on the road already, where others of its group may be along
		/// </summary>
		[Fact]
		public void OneVikingAloneIsTimedInAKarve()
		{
			TravelParty party = TravelParty.Of(5);
			Assert.Equal(5, party.SailBiome(false));
			party.Count(false);
			Assert.Equal("karve", TravelTime.BoatName(party.SailBiome(false)));
			Assert.Equal(5, party.SailBiome(true));
			party.GoingTo = new Vector3(100f, 0f, 0f);
			Assert.Equal(5, party.SailBiome(false));
			party.GoingTo = Vector3.zero;
			party.Count(true);
			Assert.Equal(5, party.SailBiome(false));
		}

		[Fact]
		public void OneVikingWithOreHoldsTheWholePartyBack()
		{
			TravelParty party = new TravelParty();
			party.Add(2, false, true);
			party.Add(2, true, false);
			party.Add(2, false, false);
			Assert.True(party.Unteleportable);
		}

		[Fact]
		public void TheFirstVikingSetsBothBiomes()
		{
			TravelParty party = new TravelParty();
			party.Add(4, false, true);
			Assert.Equal(4, party.Easiest);
			Assert.Equal(4, party.Hardest);
		}

		[Fact]
		public void PartySwimsAsFarAsItsWeakestSwimmer()
		{
			TravelParty party = new TravelParty();
			party.AddSwimmer(80f, true);
			party.AddSwimmer(45f, false);
			party.AddSwimmer(120f, false);
			Assert.Equal(45f, party.SwimMeters);
		}

		[Fact]
		public void PartySurvivesBeingWrittenAndRead()
		{
			TravelParty party = new TravelParty { Easiest = 1, Hardest = 5, Unteleportable = true, SwimMeters = 62.5f, Cart = true, PCs = 3, NPCs = 2, GoingTo = new Vector3(100f, 30f, -200f) };
			ZPackage pkg = new ZPackage();
			party.Write(pkg);
			TravelParty read = TravelParty.Read(new ZPackage(pkg.GetArray()));
			Assert.Equal(1, read.Easiest);
			Assert.Equal(5, read.Hardest);
			Assert.True(read.Unteleportable);
			Assert.Equal(62.5f, read.SwimMeters);
			Assert.True(read.Cart);
			Assert.Equal(3, read.PCs);
			Assert.Equal(2, read.NPCs);
			Assert.Equal(new Vector3(100f, 30f, -200f), read.GoingTo);
		}

		[Fact]
		public void QuestPlacesAreTheNearestFew()
		{
			List<Vector3> spots = new List<Vector3> { new Vector3(500f, 0f, 0f), new Vector3(100f, 0f, 0f), new Vector3(0f, 0f, 300f), new Vector3(-900f, 0f, 0f) };
			List<Vector3> nearest = QuestTargets.Nearest(spots, Vector3.zero, 3);
			Assert.Equal(new List<Vector3> { new Vector3(100f, 0f, 0f), new Vector3(0f, 0f, 300f), new Vector3(500f, 0f, 0f) }, nearest);
			Assert.Equal(2, QuestTargets.Nearest(spots, Vector3.zero, 2).Count);
			Assert.Empty(QuestTargets.Nearest(new List<Vector3>(), Vector3.zero, 3));
		}

		/// <summary>
		/// Makes a place a quest could go
		/// </summary>
		/// <param name="x">Its x</param>
		/// <param name="biome">The biome it's ground of</param>
		/// <param name="end">The far end it was found from, or -1 for the city</param>
		/// <returns>The place</returns>
		private static QuestPlaces.Place PlaceAt(float x, int biome, int end)
		{
			return(new QuestPlaces.Place { Spot = new Vector3(x, 0f, 0f), Biome = biome, End = end });
		}

		/// <summary>
		/// Makes the far end of a portal standing in a city at the middle of the world
		/// </summary>
		/// <param name="x">The far end's x</param>
		/// <param name="meadows">Whether it leads to a Meadows village</param>
		/// <returns>The far end</returns>
		private static CityHub.FarEnd EndAt(float x, bool meadows)
		{
			return(new CityHub.FarEnd { Entry = new Vector3(20f, 0f, 0f), Exit = new Vector3(x, 0f, 0f), Meadows = meadows });
		}

		/// <summary>
		/// Checks that a place found from two ends is kept once, for the first
		/// </summary>
		[Fact]
		public void PlacesFoundTwiceAreKeptOnce()
		{
			List<QuestPlaces.Place> places = new List<QuestPlaces.Place> { PlaceAt(500f, 0, -1), PlaceAt(510f, 0, 0), PlaceAt(500f + QuestPlaces.SamePlace, 0, 1) };
			Assert.Equal(new List<QuestPlaces.Place> { places[0], places[2] }, QuestPlaces.WithoutDoubles(places));
		}

		/// <summary>
		/// Checks that Meadows foragers keep only the ground by the Meadows portal's far end, and other biomes' ground
		/// </summary>
		[Fact]
		public void MeadowsForagersUseTheMeadowsPortal()
		{
			List<CityHub.FarEnd> ends = new List<CityHub.FarEnd> { EndAt(3000f, true), EndAt(-3000f, false) };
			List<QuestPlaces.Place> places = new List<QuestPlaces.Place> { PlaceAt(100f, ResourceBook.Meadows, -1), PlaceAt(-200f, ResourceBook.BlackForest, -1), PlaceAt(3200f, ResourceBook.Meadows, 0), PlaceAt(-3200f, ResourceBook.Meadows, 1) };
			Assert.Equal(new List<QuestPlaces.Place> { places[1], places[2] }, QuestPlaces.PreferMeadowsPortal(places, ends, Vector3.zero, 7.5f));
		}

		/// <summary>
		/// Checks that Meadows foragers go to any Meadows ground with none by such a portal's far end, or no portals
		/// </summary>
		[Fact]
		public void MeadowsForagersGoAnywhereWithNoGroundByThePortal()
		{
			List<QuestPlaces.Place> places = new List<QuestPlaces.Place> { PlaceAt(800f, ResourceBook.Meadows, -1), PlaceAt(-3200f, ResourceBook.Meadows, 0) };
			Assert.Equal(places, QuestPlaces.PreferMeadowsPortal(places, new List<CityHub.FarEnd> { EndAt(-3000f, false) }, Vector3.zero, 7.5f));
			List<QuestPlaces.Place> own = new List<QuestPlaces.Place> { places[0] };
			Assert.Equal(own, QuestPlaces.PreferMeadowsPortal(own, new List<CityHub.FarEnd>(), Vector3.zero, 7.5f));
		}

		/// <summary>
		/// Checks that ground by the portal's far end that's sooner without the portal is left out, unless it's all there is
		/// </summary>
		[Fact]
		public void MeadowsGroundSoonerWithoutThePortalIsLeftOut()
		{
			List<CityHub.FarEnd> ends = new List<CityHub.FarEnd> { EndAt(1500f, true) };
			QuestPlaces.Place near = PlaceAt(300f, ResourceBook.Meadows, 0);
			QuestPlaces.Place far = PlaceAt(1700f, ResourceBook.Meadows, 0);
			Assert.Equal(new List<QuestPlaces.Place> { far }, QuestPlaces.PreferMeadowsPortal(new List<QuestPlaces.Place> { near, far }, ends, Vector3.zero, 7.5f));
			Assert.Equal(new List<QuestPlaces.Place> { near }, QuestPlaces.PreferMeadowsPortal(new List<QuestPlaces.Place> { near }, ends, Vector3.zero, 7.5f));
		}

		/// <summary>
		/// Checks that a city's trips look among the nearest places to it, then the nearest to each far end, so a camp by
		/// a far end is found however many stand nearer the city
		/// </summary>
		[Fact]
		public void PlacesAreTheNearestToEachEnd()
		{
			List<Vector3> camps = new List<Vector3> { new Vector3(3100f, 0f, 0f), new Vector3(200f, 0f, 0f), new Vector3(100f, 0f, 0f), new Vector3(300f, 0f, 0f) };
			List<List<Vector3>> found = new List<List<Vector3>> { camps };
			List<QuestPlaces.Place> places = QuestTargets.NearestPlaces(found, 2, Vector3.zero, new List<CityHub.FarEnd> { EndAt(3000f, false) });
			Assert.Equal(new List<QuestPlaces.Place> { PlaceAt(100f, -1, -1), PlaceAt(200f, -1, -1), PlaceAt(3100f, -1, 0), PlaceAt(300f, -1, 0) }, places);
			List<QuestPlaces.Place> own = new List<QuestPlaces.Place> { PlaceAt(100f, -1, -1), PlaceAt(200f, -1, -1) };
			Assert.Equal(own, QuestTargets.NearestPlaces(found, 2, Vector3.zero, null));
			Assert.Equal(own, QuestTargets.NearestPlaces(found, 2, Vector3.zero, new List<CityHub.FarEnd>()));
		}

		/// <summary>
		/// Checks that a place near both the city and a far end is offered once
		/// </summary>
		[Fact]
		public void PlacesNearBothEndsAreOfferedOnce()
		{
			List<List<Vector3>> found = new List<List<Vector3>> { new List<Vector3> { new Vector3(100f, 0f, 0f), new Vector3(3100f, 0f, 0f) } };
			List<QuestPlaces.Place> places = QuestTargets.NearestPlaces(found, 6, Vector3.zero, new List<CityHub.FarEnd> { EndAt(3000f, false) });
			Assert.Equal(new List<QuestPlaces.Place> { PlaceAt(100f, -1, -1), PlaceAt(3100f, -1, -1) }, QuestPlaces.WithoutDoubles(places));
		}

		/// <summary>
		/// Checks that a quest from a shore looks for ground only where there's land, the nearest first and none nearer
		/// than it may be
		/// </summary>
		[Fact]
		public void GroundIsFoundOnlyOnLand()
		{
			List<Vector3> spots = QuestTargets.NearestSpots((Vector3 spot) => spot.x < -40f, Vector3.zero, 150f, 6000f);
			Assert.NotEmpty(spots);
			Assert.All(spots, (Vector3 spot) => Assert.True(spot.x < -40f));
			Assert.Equal(150f, spots[0].magnitude, 1);
			for (int i = 1; i < spots.Count; i++)
			{
				Assert.True(spots[i].magnitude >= spots[i - 1].magnitude - 0.01f);
			}
		}

		/// <summary>
		/// Checks that land across the water is found within a ring of its shore, and not when it's farther than a quest
		/// looks
		/// </summary>
		[Fact]
		public void GroundAcrossTheWaterIsFound()
		{
			System.Func<Vector3, bool> land = (Vector3 spot) => spot.x < -1000f;
			Assert.InRange(QuestTargets.NearestSpots(land, Vector3.zero, 150f, 6000f)[0].magnitude, 1000f, 1070f);
			Assert.Empty(QuestTargets.NearestSpots(land, Vector3.zero, 150f, 900f));
		}

		/// <summary>
		/// Checks that treasure is sold only at the camps of traders the village can sell to, and which other quests go to
		/// locations
		/// </summary>
		[Fact]
		public void QuestsGoToTheirOwnSites()
		{
			Assert.Equal(new List<string> { "hildir_camp" }, QuestTargets.SitesOf(QuestKind.SellTreasure, ResourceBook.Meadows));
			Assert.Equal(QuestTargets.TraderCamps, QuestTargets.SitesOf(QuestKind.SellTreasure, ResourceBook.Plains));
			Assert.Equal(new List<string> { "vendor_blackforest" }, QuestTargets.SitesOf(QuestKind.BuyBelt, ResourceBook.Plains));
			Assert.Equal(QuestTargets.RuinSites, QuestTargets.SitesOf(QuestKind.RaidDeepNorthRuins, ResourceBook.DeepNorth));
			Assert.Empty(QuestTargets.SitesOf(QuestKind.Forage, ResourceBook.Plains));
		}

		/// <summary>
		/// Checks that a trade's coins, treasure and what it buys all count toward what its portals have to take
		/// </summary>
		[Fact]
		public void TradesCarryWhatTheyPayAndBuy()
		{
			List<string> hoops = QuestTargets.Carried(QuestKind.BuyBarrelHoops, ResourceBook.BarrelHoops);
			Assert.Single(hoops, ResourceBook.BarrelHoops);
			Assert.Contains(ResourceBook.Coins, hoops);
			Assert.Contains(ResourceBook.Treasure[0], hoops);
			Assert.Contains(FoodTrade.Barley, QuestTargets.Carried(QuestKind.BuyBarley, ""));
			Assert.Equal(new List<string> { "CopperOre" }, QuestTargets.Carried(QuestKind.MineCopper, "CopperOre"));
			Assert.Empty(QuestTargets.Carried(QuestKind.Hunt, ""));
		}

		/// <summary>
		/// Checks that quests' ground keeps clear of every village
		/// </summary>
		[Fact]
		public void QuestGroundKeepsOutOfVillages()
		{
			List<KeyValuePair<Vector3, ZDO>> villages = new List<KeyValuePair<Vector3, ZDO>> { new KeyValuePair<Vector3, ZDO>(new Vector3(1000f, 0f, 0f), null), new KeyValuePair<Vector3, ZDO>(new Vector3(1300f, 0f, 0f), null) };
			Assert.False(QuestTargets.OutsideVillages(new Vector3(1000f, 50f, 100f), villages));
			Assert.False(QuestTargets.OutsideVillages(new Vector3(1200f, 0f, 0f), villages));
			Assert.True(QuestTargets.OutsideVillages(new Vector3(1000f, 0f, 200f), villages));
		}

		[Theory]
		[InlineData(0, 16, 8, 0)]
		[InlineData(1, 16, 8, 0)]
		[InlineData(2, 16, 8, 1)]
		[InlineData(15, 16, 8, 7)]
		[InlineData(5, 10, 8, 4)]
		public void SpotsOnARingFallInEqualSlices(int index, int spots, int sectors, int expected)
		{
			Assert.Equal(expected, QuestTargets.SectorOf(index, spots, sectors));
		}

		/// <summary>
		/// Checks that a party goes with grappling hooks only when each of them has one and none pulls a cart
		/// </summary>
		[Fact]
		public void HooksCountOnlyWhenEveryoneHasOne()
		{
			TravelParty party = new TravelParty();
			party.AddHook(true, true);
			party.AddHook(true, false);
			Assert.True(party.UsesHooks);
			party.Cart = true;
			Assert.False(party.UsesHooks);
			party.Cart = false;
			party.AddHook(false, false);
			party.AddHook(true, false);
			Assert.False(party.UsesHooks);
		}

		[Fact]
		public void RoadIsDescribedByHowItsCrossed()
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(10f, 0f, 0f), TravelLeg.Foot);
			Assert.Equal("road", TravelPlanner.DescribeRoad(road));
			road.Add(new Vector3(20f, 0f, 0f), TravelLeg.Sea);
			Assert.Equal("road and sea", TravelPlanner.DescribeRoad(road));
			road.Add(new Vector3(900f, 0f, 0f), TravelLeg.Portal);
			road.Add(new Vector3(1900f, 0f, 0f), TravelLeg.Portal);
			Assert.Equal("road, sea and 2 portals", TravelPlanner.DescribeRoad(road));
		}
	}
}
