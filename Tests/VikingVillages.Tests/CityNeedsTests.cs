using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what a city's crafters want its quests to go for (see CityNeeds)
	/// </summary>
	public class CityNeedsTests
	{
		/// <summary>
		/// Checks that only the Vikings away on quests to freezing biomes count as having taken lox capes
		/// </summary>
		[Fact]
		public void CountsCapesAwayInTheCold()
		{
			List<QuestRecord> records = new List<QuestRecord>
			{
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "a", "b" } },
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.DeepNorth, Members = new List<string> { "c" } },
				new QuestRecord { Phase = QuestPhase.Waiting, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "d" } },
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.Plains, Members = new List<string> { "e" } }
			};
			Assert.Equal(3, CityNeeds.CapesOut(records, new HashSet<string>()));
		}

		/// <summary>
		/// Checks that a Viking who has left counts while the rest of their quest is still setting out, and stops counting
		/// once taken off the quest, as one who died before leaving is
		/// </summary>
		[Fact]
		public void CountsTheCapeOfOneWhoLeftFirst()
		{
			QuestRecord record = new QuestRecord { Phase = QuestPhase.Leaving, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "a", "b" } };
			List<QuestRecord> records = new List<QuestRecord> { record };
			HashSet<string> here = new HashSet<string> { "b", "c" };
			Assert.Equal(1, CityNeeds.CapesOut(records, here));
			record.TakeOff("a");
			Assert.Equal(0, CityNeeds.CapesOut(records, here));
		}

		/// <summary>
		/// Checks that the cape of a Viking at home isn't counted as out, whatever their quest is at, and one on two quests
		/// counts once
		/// </summary>
		[Fact]
		public void NeverCountsACapeTwice()
		{
			List<QuestRecord> records = new List<QuestRecord>
			{
				new QuestRecord { Phase = QuestPhase.Away, QuestBiome = ResourceBook.Mountain, Members = new List<string> { "a", "b" } },
				new QuestRecord { Phase = QuestPhase.Leaving, QuestBiome = ResourceBook.DeepNorth, Members = new List<string> { "b", "c" } }
			};
			Assert.Equal(1, CityNeeds.CapesOut(records, new HashSet<string> { "a", "c" }));
			Assert.Equal(0, CityNeeds.CapesOut(records, new HashSet<string> { "a", "b", "c" }));
		}

		/// <summary>
		/// Checks that the capes out on quests are taken off the capes wanted at home, never below none
		/// </summary>
		[Fact]
		public void WantsTheCapesNotAway()
		{
			Assert.Equal(5, CityNeeds.CapesWanted(8, 3));
			Assert.Equal(0, CityNeeds.CapesWanted(2, 3));
		}

		/// <summary>
		/// Checks that an item is wanted only while fewer are held than are kept, for as many as are kept in all
		/// </summary>
		[Fact]
		public void WantsWhatsShort()
		{
			List<KeyValuePair<string, int>> wanted = new List<KeyValuePair<string, int>>();
			CityNeeds.Want(wanted, "Tankard", 10, 10);
			Assert.Empty(wanted);
			CityNeeds.Want(wanted, "Tankard", 10, 4);
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Tankard", 10) }, wanted);
		}

		/// <summary>
		/// Checks that the Foragers go for what the chests keep less all the city has of a plant, lying about and carried
		/// included, and not for less than one forager's least haul
		/// </summary>
		/// <param name="kept">The most the chests keep</param>
		/// <param name="held">How many the city has</param>
		/// <param name="leastHaul">How many one forager brings home at the least</param>
		/// <param name="expected">How many they go for</param>
		[Theory]
		[InlineData(1200, 100, 60, 1100)]
		[InlineData(1200, 1140, 60, 60)]
		[InlineData(1200, 1164, 60, 0)]
		[InlineData(1200, 1731, 60, 0)]
		[InlineData(200, 196, 4, 4)]
		[InlineData(200, 197, 4, 0)]
		[InlineData(200, 199, 0, 1)]
		public void ForagesForWhatTheCityLacks(int kept, int held, int leastHaul, int expected)
		{
			Assert.Equal(expected, CityNeeds.ForageRoom(kept, held, leastHaul));
		}

		/// <summary>
		/// Checks that a quest a city can go on brings home every ingredient of the Brewer's mead bases - the medium
		/// healing base's honey, bloodbags, raspberries and dandelions, the medium stamina base's honey, cloudberries and
		/// yellow mushrooms, and the poison resistance base's honey, thistle and neck tails, past the Smith's coal - so the
		/// city's quests can go for whatever the Brewer runs out of
		/// </summary>
		/// <param name="ingredient">The ingredient's prefab name</param>
		[Theory]
		[InlineData("Honey")]
		[InlineData("Bloodbag")]
		[InlineData("Raspberry")]
		[InlineData("Dandelion")]
		[InlineData("Cloudberry")]
		[InlineData("MushroomYellow")]
		[InlineData("Thistle")]
		[InlineData(ResourceBook.NeckTail)]
		public void QuestsBringMeadBaseIngredients(string ingredient)
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(ingredient), (ResourceSource source) => source.Kind == SourceKind.Quest && source.MinBiome <= ResourceBook.Plains);
		}

		/// <summary>
		/// Checks that the Foragers and Hunters go for what the city lacks past what its quests are bringing home
		/// </summary>
		[Fact]
		public void CountsWhatsOnTheWay()
		{
			int leastHaul = QuestRules.ForagePicksLeast * QuestLoot.FruitPerPick("Cloudberry")[0];
			CityLedger ledger = new CityLedger();
			ledger.Kept["Cloudberry"] = 1000;
			ledger.Stored["Cloudberry"] = 200;
			Assert.Equal(new KeyValuePair<string, int>("Cloudberry", 800), CityNeeds.Forage(ledger).Find((KeyValuePair<string, int> plant) => plant.Key == "Cloudberry"));
			ledger.OnTheWay["Cloudberry"] = 800 - leastHaul + 1;
			Assert.DoesNotContain(CityNeeds.Forage(ledger), (KeyValuePair<string, int> plant) => plant.Key == "Cloudberry");
			Assert.Empty(CityNeeds.Forage(null));
			ledger.LoxMeatShort = 100;
			Assert.Equal(100, CityNeeds.Hunt(ledger));
			ledger.OnTheWay[CityFood.LoxMeat] = 60;
			Assert.Equal(40, CityNeeds.Hunt(ledger));
			ledger.OnTheWay[CityFood.LoxMeat] = 160;
			Assert.Equal(0, CityNeeds.Hunt(ledger));
			Assert.Equal(0, CityNeeds.Hunt(null));
		}

		/// <summary>
		/// Checks that on the deer diet the Hunters go for the raw deer meat the pantry has room for, less what's on the
		/// way, however much is cooked
		/// </summary>
		[Fact]
		public void HuntsDeerForThePantry()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.Deer };
			Assert.Equal(0, CityNeeds.HuntDeer(ledger));
			ledger.Kept[CityFood.DeerMeat] = CityFood.DeerMeatWanted(CityFood.Diet.Deer, 200, 52);
			ledger.Stored[CityFood.CookedDeerMeat] = 300;
			ledger.Stored[CityFood.DeerMeat] = 50;
			Assert.Equal(150, CityNeeds.HuntDeer(ledger));
			Assert.Equal(0.25f, CityNeeds.DeerMeatShare(ledger));
			ledger.LoxMeatShort = 40;
			Assert.Equal(190, CityNeeds.HuntMeat(ledger));
			ledger.OnTheWay[CityFood.DeerMeat] = 160;
			Assert.Equal(0, CityNeeds.HuntDeer(ledger));
			Assert.Equal(1f, CityNeeds.DeerMeatShare(ledger));
			Assert.Equal(0, CityNeeds.HuntDeer(null));
			Assert.Equal(0, CityNeeds.HuntMeat(null));
			Assert.Equal(1f, CityNeeds.DeerMeatShare(null));
			Assert.Equal(1f, CityNeeds.LoxMeatShare(null));
		}

		/// <summary>
		/// Checks that on the feast diet the Hunters go for deer only while the emergency stockpile is short, the raw deer
		/// meat waiting to be cooked counting toward it
		/// </summary>
		[Fact]
		public void HuntsDeerForTheStockpileOnTheFeastDiet()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.Feast };
			ledger.Kept[CityFood.DeerMeat] = CityFood.DeerMeatWanted(CityFood.Diet.Feast, 200, 52);
			ledger.Stored[CityFood.CookedDeerMeat] = 260;
			Assert.Equal(0, CityNeeds.HuntDeer(ledger));
			ledger.Stored[CityFood.CookedDeerMeat] = 160;
			Assert.Equal(100, CityNeeds.HuntDeer(ledger));
			ledger.Stored[CityFood.DeerMeat] = 70;
			Assert.Equal(30, CityNeeds.HuntDeer(ledger));
			ledger.OnTheWay[CityFood.DeerMeat] = 30;
			Assert.Equal(0, CityNeeds.HuntDeer(ledger));
			Assert.Equal(0, CityFood.DeerMeatWanted(CityFood.Diet.Feast, 0, 52));
		}

		/// <summary>
		/// Checks that the Woodcutters go for wood while the chests have room for a trip's worth, and while food is low only
		/// once wood is low too
		/// </summary>
		/// <param name="held">The wood the city has</param>
		/// <param name="onTheWay">The wood its quests are bringing home</param>
		/// <param name="foodLow">Whether the city's food is low</param>
		/// <param name="wants">Whether they go</param>
		/// <param name="low">Whether the city is running low on wood</param>
		[Theory]
		[InlineData(450, 0, false, true, true)]
		[InlineData(550, 0, false, true, false)]
		[InlineData(1900, 0, false, true, false)]
		[InlineData(1901, 0, false, false, false)]
		[InlineData(1700, 300, false, false, false)]
		[InlineData(2600, 0, false, false, false)]
		[InlineData(549, 0, true, true, true)]
		[InlineData(550, 0, true, false, false)]
		[InlineData(400, 300, true, false, false)]
		public void GoesForWoodUntilItsChestsAreFull(int held, int onTheWay, bool foodLow, bool wants, bool low)
		{
			CityLedger ledger = new CityLedger { FoodCounted = true, Food = (foodLow ? CityFood.Level.Low : CityFood.Level.Enough) };
			ledger.Kept["Wood"] = 2200;
			ledger.Stored["Wood"] = held;
			ledger.OnTheWay["Wood"] = onTheWay;
			Assert.Equal(wants, CityNeeds.WantsWood(ledger));
			Assert.Equal(low, CityNeeds.WoodLow(ledger));
		}

		/// <summary>
		/// Checks that a city with no ledger, or no wood chest loaded, goes for no wood
		/// </summary>
		[Fact]
		public void WantsNoWoodWithNoChests()
		{
			Assert.False(CityNeeds.WantsWood(null));
			Assert.False(CityNeeds.WoodLow(null));
			Assert.False(CityNeeds.WantsWood(new CityLedger()));
			Assert.False(CityNeeds.WoodLow(new CityLedger()));
		}

		/// <summary>
		/// Checks that the fields come ahead of a hunt only when the city has a smaller share of the onions or barley it
		/// wants than of the lox meat, counting the onions the farm can spare and what's on the way
		/// </summary>
		[Fact]
		public void FarmsFirstWhenShortestOfCrops()
		{
			Assert.False(CityNeeds.FarmFirst(null));
			Assert.False(CityNeeds.FarmFirst(new CityLedger()));
			CityLedger ledger = new CityLedger { LoxMeatShort = 300 };
			ledger.Stored[CityFood.LoxMeat] = 100;
			Assert.False(CityNeeds.FarmFirst(ledger));
			ledger.HeldBack["Barley"] = 1000;
			ledger.Stored["Barley"] = 200;
			Assert.True(CityNeeds.FarmFirst(ledger));
			ledger.OnTheWay["Barley"] = 300;
			Assert.False(CityNeeds.FarmFirst(ledger));
			ledger.Stored["Onion"] = 100;
			ledger.FetchRoom["Onion"] = 900;
			Assert.True(CityNeeds.FarmFirst(ledger));
			ledger.FarmSpare["Onion"] = 900;
			Assert.False(CityNeeds.FarmFirst(ledger));
			ledger.OnTheWay["Barley"] = 0;
			Assert.True(CityNeeds.FarmFirst(ledger));
			ledger.Kept[CityFood.DeerMeat] = 200;
			ledger.Stored[CityFood.DeerMeat] = 20;
			Assert.False(CityNeeds.FarmFirst(ledger));
		}

		/// <summary>
		/// Checks the share of what a city wants that it has, all of it when it lacks none
		/// </summary>
		/// <param name="held">How many it has</param>
		/// <param name="lacking">How many more it wants</param>
		/// <param name="expected">The share</param>
		[Theory]
		[InlineData(0, 0, 1f)]
		[InlineData(50, -10, 1f)]
		[InlineData(0, 40, 0f)]
		[InlineData(100, 300, 0.25f)]
		public void SharesWhatsHeld(int held, int lacking, float expected)
		{
			Assert.Equal(expected, CityNeeds.ShareHeld(held, lacking));
		}

		/// <summary>
		/// Checks that the hunts and forages come first only while food is low, and only for the profession that has one
		/// </summary>
		[Fact]
		public void FoodComesFirstWhileLow()
		{
			CityLedger ledger = new CityLedger { FoodCounted = true, Food = CityFood.Level.Enough, LoxMeatShort = 50 };
			Assert.False(CityNeeds.FoodFirst(ledger));
			Assert.False(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Hunter));
			ledger.Food = CityFood.Level.Low;
			Assert.True(CityNeeds.FoodFirst(ledger));
			Assert.True(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Hunter));
			ledger.LoxMeatShort = 0;
			Assert.False(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Hunter));
			ledger.Kept[CityFood.DeerMeat] = 200;
			Assert.True(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Hunter));
			Assert.False(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Forager));
			Assert.False(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Woodcutter));
			ledger.Kept["Raspberry"] = 500;
			Assert.True(CityNeeds.QuestWork(ledger, CityProfessions.Profession.Forager));
			ledger.FoodCounted = false;
			Assert.False(CityNeeds.FoodFirst(ledger));
			Assert.False(CityNeeds.FoodFirst(null));
		}

		/// <summary>
		/// Checks that only a harbor's Foragers go for the Mistlands' mushrooms, once there's room for a full day's, 36,
		/// and that both kinds of city go for the other plants
		/// </summary>
		[Fact]
		public void OnlyAHarborForagesForMushrooms()
		{
			foreach (string mushroom in new[] { QuestLoot.JotunPuffs, QuestLoot.Magecap })
			{
				Assert.True(CityNeeds.Forages(CityKind.Mistlands, mushroom));
				Assert.False(CityNeeds.Forages(CityKind.Plains, mushroom));
				Assert.Equal(36, CityNeeds.LeastHaul(mushroom));
				CityLedger ledger = new CityLedger();
				ledger.Kept[mushroom] = CityChests.MushroomsKept;
				ledger.Stored[mushroom] = CityChests.MushroomsKept - 36;
				Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(mushroom, 36) }, CityNeeds.Forage(ledger));
				ledger.OnTheWay[mushroom] = 1;
				Assert.Empty(CityNeeds.Forage(ledger));
			}
			foreach (string plant in new[] { "Cloudberry", "Raspberry", "Dandelion" })
			{
				Assert.True(CityNeeds.Forages(CityKind.Mistlands, plant));
				Assert.True(CityNeeds.Forages(CityKind.Plains, plant));
			}
			Assert.Equal(60, CityNeeds.LeastHaul("Cloudberry"));
			Assert.Equal(4, CityNeeds.LeastHaul("Raspberry"));
		}

		/// <summary>
		/// Checks that only an Ashlands city's Foragers go for fiddleheads and smoke puffs, once there's room for a full
		/// day's, and not for the Mistlands' mushrooms, which it buys
		/// </summary>
		/// <param name="plant">The plant's prefab name</param>
		/// <param name="kept">How many the city keeps</param>
		/// <param name="haul">How many a full day brings home</param>
		[Theory]
		[InlineData(CityFood.Fiddlehead, AshlandsSupplies.FiddleheadsKept, 36)]
		[InlineData(CityFood.SmokePuff, AshlandsSupplies.SmokePuffsKept, 12)]
		public void OnlyAnAshlandsCityForagesForItsPlants(string plant, int kept, int haul)
		{
			Assert.True(CityNeeds.Forages(CityKind.Ashlands, plant));
			Assert.False(CityNeeds.Forages(CityKind.Mistlands, plant));
			Assert.False(CityNeeds.Forages(CityKind.Plains, plant));
			Assert.False(CityNeeds.Forages(CityKind.Ashlands, QuestLoot.Magecap));
			Assert.True(CityNeeds.Forages(CityKind.Ashlands, "Dandelion"));
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.AshlandsFeast };
			ledger.Kept[plant] = kept;
			ledger.Stored[plant] = kept - haul;
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(plant, haul) }, CityNeeds.Forage(ledger));
			ledger.OnTheWay[plant] = 1;
			Assert.Empty(CityNeeds.Forage(ledger));
		}

		/// <summary>
		/// Checks that only a Deep North city's Foragers go for lingonberries, once there's room for a full day's, and that
		/// it goes for cloudberries only once it's low on them and collects no sap
		/// </summary>
		[Fact]
		public void OnlyADeepNorthCityForagesForLingonberries()
		{
			Assert.True(CityNeeds.Forages(CityKind.DeepNorth, CityFood.Lingonberry));
			Assert.False(CityNeeds.Forages(CityKind.Ashlands, CityFood.Lingonberry));
			Assert.False(CityNeeds.Forages(CityKind.Plains, CityFood.Lingonberry));
			Assert.False(CityNeeds.Forages(CityKind.DeepNorth, CityFood.Fiddlehead));
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.DeepNorthFeast };
			ledger.Kept[CityFood.Lingonberry] = 400;
			ledger.Stored[CityFood.Lingonberry] = 388;
			ledger.Kept[CityFood.Cloudberry] = 200;
			ledger.Stored[CityFood.Cloudberry] = CityNeeds.CloudberriesLow;
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(CityFood.Lingonberry, 12) }, CityNeeds.Forage(ledger));
			ledger.OnTheWay[CityFood.Lingonberry] = 1;
			Assert.Empty(CityNeeds.Forage(ledger));
			ledger.Stored[CityFood.Cloudberry] = CityNeeds.CloudberriesLow - 1;
			Assert.Equal(CityFood.Cloudberry, Assert.Single(CityNeeds.Forage(ledger)).Key);
			Assert.False(CityNeeds.SapLow(ledger));
		}

		/// <summary>
		/// Checks that a harbor is low on sap below 250, what its quests are bringing home counted, and collects more past
		/// that only with nothing else to forage and room for a whole trip's
		/// </summary>
		[Fact]
		public void CollectsSpareSapOnlyWithRoomForATrip()
		{
			CityLedger ledger = new CityLedger();
			ledger.Kept[SapExtractors.Sap] = 1200;
			ledger.Stored[SapExtractors.Sap] = 149;
			ledger.OnTheWay[SapExtractors.Sap] = 100;
			Assert.True(CityNeeds.SapLow(ledger));
			ledger.Stored[SapExtractors.Sap] = 150;
			Assert.False(CityNeeds.SapLow(ledger));
			Assert.True(CityNeeds.SapSpare(ledger));
			ledger.Stored[SapExtractors.Sap] = 1001;
			Assert.False(CityNeeds.SapSpare(ledger));
			ledger.Stored[SapExtractors.Sap] = 1000;
			Assert.True(CityNeeds.SapSpare(ledger));
			ledger.Kept["Raspberry"] = 500;
			Assert.False(CityNeeds.SapSpare(ledger));
			Assert.False(CityNeeds.SapLow(null));
			Assert.False(CityNeeds.SapSpare(null));
		}

		/// <summary>
		/// Checks that an Ashlands city never goes out for sap, however little it has
		/// </summary>
		[Fact]
		public void AshlandsCitiesCollectNoSap()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.AshlandsFeast };
			ledger.Kept[SapExtractors.Sap] = 1200;
			Assert.False(CityNeeds.SapLow(ledger));
			Assert.False(CityNeeds.SapSpare(ledger));
		}
	}
}
