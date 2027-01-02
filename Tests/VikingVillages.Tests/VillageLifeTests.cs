using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules a PC viking's daily life follows - storing things in chests, sharing out jobs, running from
	/// fights, gathering around fires, jumping fences, filling a quiver, claiming beds, chairs and fires, and how far
	/// loot takes a city's vikings
	/// </summary>
	public class VillageLifeTests
	{
		/// <summary>
		/// How long a day is in the tests, in seconds - the game's own
		/// </summary>
		private const float Day = 1200f;

		/// <summary>
		/// Checks that a viking carries up to 20 wood, and all of it for a job that takes more, like a windmill's 30
		/// </summary>
		/// <param name="needed">The wood the job takes</param>
		/// <param name="expected">The most wood it carries</param>
		[Theory]
		[InlineData(0, 20)]
		[InlineData(10, 20)]
		[InlineData(20, 20)]
		[InlineData(25, 25)]
		[InlineData(30, 30)]
		public void CarriesAllTheWoodAJobTakes(int needed, int expected)
		{
			Assert.Equal(expected, VillageLife.WoodLoad(needed));
		}

		/// <summary>
		/// Checks that a viking takes no more wood than it can carry, but all the wood a piece it builds back takes however
		/// laden that leaves it, as long as it has slots - and only what the piece takes past what it can carry, not a load
		/// </summary>
		/// <param name="carried">The wood it carries</param>
		/// <param name="load">The most wood it carries</param>
		/// <param name="laden">How much wood it carries however laden that leaves it</param>
		/// <param name="slots">How much more wood it has slots for</param>
		/// <param name="weight">How much more wood it can carry before it's too heavily laden</param>
		/// <param name="expected">How much it takes</param>
		[Theory]
		[InlineData(0, 20, 0, 100, 50, 20)]
		[InlineData(5, 20, 0, 100, 50, 15)]
		[InlineData(0, 20, 0, 100, 3, 3)]
		[InlineData(0, 20, 0, 100, 0, 0)]
		[InlineData(0, 20, 0, 8, 50, 8)]
		[InlineData(0, 30, 30, 100, 0, 30)]
		[InlineData(10, 30, 30, 100, 4, 20)]
		[InlineData(0, 30, 30, 12, 0, 12)]
		[InlineData(0, 20, 4, 100, 0, 4)]
		[InlineData(0, 20, 4, 100, 50, 20)]
		[InlineData(4, 20, 4, 100, 0, 0)]
		public void OnlyRebuildingTakesWoodPastWhatAVikingCanCarry(int carried, int load, int laden, int slots, int weight, int expected)
		{
			Assert.Equal(expected, VillageLife.WoodRoomFor(carried, load, laden, slots, weight));
		}

		/// <summary>
		/// Checks that an empty chest takes one first stack of loot, keeping a slot for wood and one for food, and none
		/// once the chest or the village has enough stacks of it
		/// </summary>
		/// <param name="holdsItem">Whether the chest holds the item already</param>
		/// <param name="villageStacks">How many stacks of it the village's chests hold</param>
		/// <param name="stackRoom">How many more its stacks of the item take</param>
		/// <param name="expected">How many fit</param>
		[Theory]
		[InlineData(false, 0, 0, 50)]
		[InlineData(false, 1, 0, 50)]
		[InlineData(false, 2, 0, 0)]
		[InlineData(false, 3, 0, 0)]
		[InlineData(true, 1, 20, 20)]
		[InlineData(true, 0, 0, 0)]
		public void StoresLootAsOneFirstStack(bool holdsItem, int villageStacks, int stackRoom, int expected)
		{
			Assert.Equal(expected, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, (holdsItem ? 1 : 0), 0, false, holdsItem, villageStacks, 2, stackRoom, 50));
		}

		/// <summary>
		/// Checks that a village's coins go in any chest with a slot for loot however many stacks the village holds, one
		/// stack to a chest, leaving the slots kept for wood and food
		/// </summary>
		/// <param name="used">How many of the chest's 10 slots hold something</param>
		/// <param name="holdsCoins">Whether the chest holds coins already</param>
		/// <param name="villageStacks">How many stacks of coins the village's chests hold</param>
		/// <param name="stackRoom">How many more coins the chest's stack takes</param>
		/// <param name="expected">How many fit</param>
		[Theory]
		[InlineData(0, false, 2, 0, 999)]
		[InlineData(7, false, 15, 0, 999)]
		[InlineData(8, false, 2, 0, 0)]
		[InlineData(1, true, 2, 296, 296)]
		[InlineData(1, true, 2, 0, 0)]
		public void StoresCoinsAStackToAChest(int used, bool holdsCoins, int villageStacks, int stackRoom, int expected)
		{
			int coinsKept = VillageLife.StacksKeptFor(false, false, false, false, true);
			Assert.Equal(expected, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, used, 0, false, holdsCoins, villageStacks, coinsKept, stackRoom, 999));
		}

		/// <summary>
		/// Checks that a viking takes only as much wood or food from a pile as the chests have room for past what it
		/// carries of it, and the whole pile of anything else
		/// </summary>
		/// <param name="kind">What kind of thing the loot is, as a VillageLife.StoreKind</param>
		/// <param name="stack">How many lie in the pile</param>
		/// <param name="chestRoom">How many the chests take</param>
		/// <param name="carried">How many the viking carries</param>
		/// <param name="expected">How many it takes</param>
		[Theory]
		[InlineData((int)VillageLife.StoreKind.Food, 50, 4, 0, 4)]
		[InlineData((int)VillageLife.StoreKind.Food, 50, 200, 0, 50)]
		[InlineData((int)VillageLife.StoreKind.Food, 50, 60, 20, 40)]
		[InlineData((int)VillageLife.StoreKind.Food, 50, 4, 4, 0)]
		[InlineData((int)VillageLife.StoreKind.Food, 50, 4, 30, 0)]
		[InlineData((int)VillageLife.StoreKind.Wood, 50, 10, 0, 10)]
		[InlineData((int)VillageLife.StoreKind.Other, 50, 0, 30, 50)]
		public void TakesOnlyWhatTheChestsHaveRoomFor(int kind, int stack, int chestRoom, int carried, int expected)
		{
			Assert.Equal(expected, VillageLife.LootTake((VillageLife.StoreKind)kind, stack, chestRoom, carried));
		}

		/// <summary>
		/// Checks that a viking leaves the chests' room to what others already carry there, taking only what fits past it
		/// - and that of what the vikings don't use, one that may leave the village takes the whole pile and one that may
		/// not only what fits
		/// </summary>
		/// <param name="kind">What kind of thing the loot is, as a VillageLife.StoreKind</param>
		/// <param name="chestRoom">How many the chests take</param>
		/// <param name="carried">How many the viking carries</param>
		/// <param name="coming">How many the others carry</param>
		/// <param name="mayLeave">Whether the viking may leave the village</param>
		/// <param name="expected">How many it takes of a pile of 50</param>
		[Theory]
		[InlineData((int)VillageLife.StoreKind.Food, 30, 0, 30, true, 0)]
		[InlineData((int)VillageLife.StoreKind.Food, 30, 0, 10, true, 20)]
		[InlineData((int)VillageLife.StoreKind.Food, 30, 10, 10, true, 10)]
		[InlineData((int)VillageLife.StoreKind.Food, 30, 0, 90, true, 0)]
		[InlineData((int)VillageLife.StoreKind.Other, 1, 0, 0, true, 50)]
		[InlineData((int)VillageLife.StoreKind.Other, 1, 0, 0, false, 1)]
		[InlineData((int)VillageLife.StoreKind.Other, 40, 5, 20, false, 15)]
		[InlineData((int)VillageLife.StoreKind.Other, 0, 0, 0, false, 0)]
		public void LeavesTheRoomToWhatOthersCarry(int kind, int chestRoom, int carried, int coming, bool mayLeave, int expected)
		{
			Assert.Equal(expected, VillageLife.LootTake((VillageLife.StoreKind)kind, 50, chestRoom, carried, false, false, coming, mayLeave));
		}

		/// <summary>
		/// Checks that a viking carrying a stack out of the village turns back only once the chests have room for all of
		/// it, past what others carry there
		/// </summary>
		/// <param name="stack">How many it carries out</param>
		/// <param name="chestRoom">How many the chests take</param>
		/// <param name="coming">How many the others carry</param>
		/// <param name="expected">Whether it turns back</param>
		[Theory]
		[InlineData(169, 900, 0, true)]
		[InlineData(169, 169, 0, true)]
		[InlineData(50, 1, 0, false)]
		[InlineData(50, 0, 0, false)]
		[InlineData(50, 60, 20, false)]
		[InlineData(50, 70, 20, true)]
		public void TurnsBackOnlyWithRoomForAllOfIt(int stack, int chestRoom, int coming, bool expected)
		{
			Assert.Equal(expected, VillageLife.FitsAfterAll(stack, chestRoom, coming));
		}

		/// <summary>
		/// Checks that what a viking tending the fields is about to plant doesn't count as on its way to a chest, but for
		/// what it carries to plant with, which is planted first
		/// </summary>
		/// <param name="loot">How many it carries as loot</param>
		/// <param name="craft">How many it carries to plant with</param>
		/// <param name="toPlant">How many the spots it's about to plant take</param>
		/// <param name="expected">How many are on their way to a chest</param>
		[Theory]
		[InlineData(60, 0, 0, 60)]
		[InlineData(60, 0, 20, 40)]
		[InlineData(60, 15, 20, 55)]
		[InlineData(60, 30, 20, 60)]
		[InlineData(10, 0, 20, 0)]
		public void WhatIsAboutToBePlantedIsNotBoundForTheChests(int loot, int craft, int toPlant, int expected)
		{
			Assert.Equal(expected, VillageLife.BoundForChests(loot, craft, toPlant));
		}

		/// <summary>
		/// Checks that what the vikings tending the fields carry to plant with counts as on its way to the chests only past
		/// what the spots left to plant take, added to the loot already on its way
		/// </summary>
		/// <param name="onTheWay">How many are on their way as loot</param>
		/// <param name="spare">How many they carry to plant with</param>
		/// <param name="toPlant">How many the spots left to plant take</param>
		/// <param name="expected">How many are on their way in all</param>
		[Theory]
		[InlineData(0, 300, 400, 0)]
		[InlineData(0, 300, 300, 0)]
		[InlineData(0, 300, 100, 200)]
		[InlineData(50, 300, 100, 250)]
		[InlineData(50, 300, 400, 50)]
		public void WhatIsLeftUnplantedComesBackToTheChests(int onTheWay, int spare, int toPlant, int expected)
		{
			Dictionary<string, int> total = new Dictionary<string, int> { { "OnionSeeds", onTheWay } };
			VillageLife.AddComingBack(total, new Dictionary<string, int> { { "OnionSeeds", spare } }, new Dictionary<string, int> { { "OnionSeeds", toPlant }, { "Barley", 500 } });
			Assert.Equal(expected, total["OnionSeeds"]);
			Assert.Single(total);
		}

		/// <summary>
		/// Checks that all of what no spot is left to plant with comes back, with none of it on its way as loot
		/// </summary>
		[Fact]
		public void WithNoSpotLeftAllOfItComesBack()
		{
			Dictionary<string, int> total = new Dictionary<string, int>();
			VillageLife.AddComingBack(total, new Dictionary<string, int> { { "Barley", 130 } }, new Dictionary<string, int>());
			Assert.Equal(130, total["Barley"]);
		}

		/// <summary>
		/// Checks that a viking takes only as much of a kill's loot as the chests have room for past what it carries of
		/// it, whatever kind of thing it is
		/// </summary>
		/// <param name="kind">What kind of thing the loot is, as a VillageLife.StoreKind</param>
		/// <param name="chestRoom">How many the chests take</param>
		/// <param name="carried">How many the viking carries</param>
		/// <param name="expected">How many it takes of a pile of 50</param>
		[Theory]
		[InlineData((int)VillageLife.StoreKind.Other, 0, 0, 0)]
		[InlineData((int)VillageLife.StoreKind.Other, 5, 0, 5)]
		[InlineData((int)VillageLife.StoreKind.Other, 30, 20, 10)]
		[InlineData((int)VillageLife.StoreKind.Other, 30, 30, 0)]
		[InlineData((int)VillageLife.StoreKind.Other, 100, 0, 50)]
		[InlineData((int)VillageLife.StoreKind.Food, 5, 0, 5)]
		public void TakesOnlyKillLootTheChestsHaveRoomFor(int kind, int chestRoom, int carried, int expected)
		{
			Assert.Equal(expected, VillageLife.LootTake((VillageLife.StoreKind)kind, 50, chestRoom, carried, true));
		}

		/// <summary>
		/// Checks that a viking takes a piece of gear from a kill that it would put on whether or not the chests have room
		/// for it, and leaves one it wouldn't when they have none
		/// </summary>
		/// <param name="chestRoom">How many the chests take</param>
		/// <param name="carried">How many the viking carries for a chest</param>
		/// <param name="putsOn">Whether it would put it on</param>
		/// <param name="expected">How many it takes of the one lying there</param>
		[Theory]
		[InlineData(0, 0, true, 1)]
		[InlineData(0, 1, true, 1)]
		[InlineData(5, 0, true, 1)]
		[InlineData(0, 0, false, 0)]
		[InlineData(1, 0, false, 1)]
		public void TakesKillGearItWouldPutOnWithNoChestRoom(int chestRoom, int carried, bool putsOn, int expected)
		{
			Assert.Equal(expected, VillageLife.LootTake(VillageLife.StoreKind.Other, 1, chestRoom, carried, true, putsOn));
		}

		/// <summary>
		/// Checks that loot leaves a chest's last free slots for wood and food until it holds some of each
		/// </summary>
		[Fact]
		public void KeepsSlotsFreeForWoodAndFood()
		{
			// Ten slots with eight used and no wood or food leave the last two for them
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, 8, 0, false, false, 0, 2, 0, 50));
			// Holding wood, only the food slot is kept
			Assert.Equal(50, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, 8, 1, false, false, 0, 2, 0, 50));
			// Holding both, the last slot takes loot
			Assert.Equal(50, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, 9, 1, true, false, 0, 2, 0, 50));
		}

		/// <summary>
		/// Checks that food fills a chest's empty slots but one kept for wood, and wood those but one kept for food
		/// </summary>
		[Fact]
		public void KeepsTheOtherSlotForWoodAndFood()
		{
			Assert.Equal(180, VillageLife.ChestRoomFor(VillageLife.StoreKind.Food, 10, 0, 0, false, false, 0, 2, 0, 20));
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Food, 10, 9, 0, false, false, 0, 2, 0, 20));
			Assert.Equal(20, VillageLife.ChestRoomFor(VillageLife.StoreKind.Food, 10, 9, 1, false, false, 0, 2, 0, 20));
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 9, 3, false, false, 0, 2, 0, 50));
			Assert.Equal(50, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 9, 3, true, false, 0, 2, 0, 50));
		}

		/// <summary>
		/// Checks that wood fills no more than half a chest's slots, with the room on its stacks still taken once it
		/// does
		/// </summary>
		[Fact]
		public void CapsWoodAtItsShare()
		{
			// Nine slots free past the food slot, but only five may hold wood
			Assert.Equal(250, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 0, 0, false, false, 0, 2, 0, 50));
			Assert.Equal(100, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 3, 3, false, true, 0, 2, 0, 50));
			Assert.Equal(10, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 5, 5, false, true, 0, 2, 10, 50));
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 7, 4, 4, true, true, 0, 2, 0, 50));
		}

		/// <summary>
		/// Checks that a chest keeps a slot for wood until it holds wood and one for food until it holds food, neither
		/// kept from the kind it's kept for
		/// </summary>
		/// <param name="kind">What kind of thing goes in, as a StoreKind's number, since a public test can't take the
		/// internal enum</param>
		/// <param name="woodSlots">How many of the chest's slots hold wood</param>
		/// <param name="holdsFood">Whether the chest holds food</param>
		/// <param name="expected">How many slots are kept from it</param>
		[Theory]
		[InlineData((int)VillageLife.StoreKind.Other, 0, false, 2)]
		[InlineData((int)VillageLife.StoreKind.Other, 1, false, 1)]
		[InlineData((int)VillageLife.StoreKind.Other, 0, true, 1)]
		[InlineData((int)VillageLife.StoreKind.Other, 3, true, 0)]
		[InlineData((int)VillageLife.StoreKind.Wood, 0, false, 1)]
		[InlineData((int)VillageLife.StoreKind.Wood, 0, true, 0)]
		[InlineData((int)VillageLife.StoreKind.Food, 0, false, 1)]
		[InlineData((int)VillageLife.StoreKind.Food, 2, false, 0)]
		public void KeepsSlotsByKind(int kind, int woodSlots, bool holdsFood, int expected)
		{
			Assert.Equal(expected, VillageLife.ReservedSlots((VillageLife.StoreKind)kind, woodSlots, holdsFood));
		}

		/// <summary>
		/// Checks that a chest whose unfinished stacks take all of an item ranks first, then one with a stack to top up,
		/// one holding some and any that takes all of it, then those taking only part of it in the same order, and one
		/// taking none of it not at all
		/// </summary>
		/// <param name="room">How many the chest takes</param>
		/// <param name="stackRoom">How many more its unfinished stacks take</param>
		/// <param name="holdsItem">Whether it holds some</param>
		/// <param name="expected">The rank</param>
		[Theory]
		[InlineData(100, 100, true, 0)]
		[InlineData(140, 40, true, 1)]
		[InlineData(100, 0, true, 2)]
		[InlineData(100, 0, false, 3)]
		[InlineData(40, 40, true, 5)]
		[InlineData(40, 0, true, 6)]
		[InlineData(40, 0, false, 7)]
		[InlineData(0, 0, true, -1)]
		public void RanksChestsForPuttingIn(int room, int stackRoom, bool holdsItem, int expected)
		{
			Assert.Equal(expected, VillageLife.ChestRankFor(room, stackRoom, holdsItem, 100));
		}

		/// <summary>
		/// Checks that a chest taking all of an item always ranks before one taking only part of it, and that nothing
		/// to put in ranks nowhere
		/// </summary>
		[Fact]
		public void RanksWholeBeforePart()
		{
			int worstWhole = VillageLife.ChestRankFor(100, 0, false, 100);
			int bestPart = VillageLife.ChestRankFor(99, 99, true, 100);
			Assert.True(worstWhole < bestPart);
			Assert.Equal(-1, VillageLife.ChestRankFor(50, 0, false, 0));
		}

		/// <summary>
		/// Checks that a chest's slots free for loot are its empty ones less those kept for wood and food, never less
		/// than none
		/// </summary>
		[Fact]
		public void CountsSlotsFreeForLoot()
		{
			Assert.Equal(8, VillageLife.LootSlotsFreeFor(10, 0, 0, false));
			Assert.Equal(1, VillageLife.LootSlotsFreeFor(10, 8, 1, false));
			Assert.Equal(2, VillageLife.LootSlotsFreeFor(10, 8, 1, true));
			// One empty slot, kept for food, leaves none for loot
			Assert.Equal(0, VillageLife.LootSlotsFreeFor(10, 9, 1, false));
			Assert.Equal(0, VillageLife.LootSlotsFreeFor(10, 10, 0, false));
		}

		/// <summary>
		/// Checks that something no chest takes is said to be held enough of once the chests hold the stacks the
		/// village keeps of it, and to have no room before then - and that gear, kept while the chests have room, only
		/// ever has no room
		/// </summary>
		[Fact]
		public void SaysWhyNoChestTakesLoot()
		{
			Assert.Equal(VillageLife.HoldEnoughWhy, VillageLife.NoChestWhyFor(2, 2));
			Assert.Equal(VillageLife.HoldEnoughWhy, VillageLife.NoChestWhyFor(3, 2));
			Assert.Equal(VillageLife.NoRoomWhy, VillageLife.NoChestWhyFor(1, 2));
			Assert.Equal(VillageLife.NoRoomWhy, VillageLife.NoChestWhyFor(0, 2));
			int gearKept = VillageLife.StacksKeptFor(false, false, false, true);
			Assert.Equal(VillageLife.NoRoomWhy, VillageLife.NoChestWhyFor(40, gearKept));
		}

		/// <summary>
		/// Checks that a full chest has no room, never less, and still takes what fits on its stacks
		/// </summary>
		[Fact]
		public void FullChestHasNoRoom()
		{
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, 10, 0, false, false, 0, 2, 0, 50));
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Food, 10, 10, 0, false, false, 0, 2, 0, 20));
			Assert.Equal(0, VillageLife.ChestRoomFor(VillageLife.StoreKind.Wood, 10, 10, 8, false, true, 0, 2, 0, 50));
			Assert.Equal(7, VillageLife.ChestRoomFor(VillageLife.StoreKind.Food, 10, 10, 0, false, true, 0, 2, 7, 20));
		}

		/// <summary>
		/// Checks that tools, which don't stack, go into a chest beside one already there, until the village keeps as
		/// many as it wants
		/// </summary>
		/// <param name="villageStacks">How many of the tool the village's chests hold</param>
		/// <param name="expected">How many fit</param>
		[Theory]
		[InlineData(1, 1)]
		[InlineData(3, 1)]
		[InlineData(4, 0)]
		public void KeepsToolsBesideEachOther(int villageStacks, int expected)
		{
			Assert.Equal(expected, VillageLife.ChestRoomFor(VillageLife.StoreKind.Other, 10, 1, 1, true, true, villageStacks, VillageLife.PickaxesWanted, 0, 1));
		}

		/// <summary>
		/// Checks that one viking does a job for every so many, rounded up, and always at least one
		/// </summary>
		/// <param name="vikings">How many vikings the village has</param>
		/// <param name="perJob">How many there are for each one doing the job</param>
		/// <param name="expected">How many may do it at once</param>
		[Theory]
		[InlineData(0, 4, 1)]
		[InlineData(1, 4, 1)]
		[InlineData(4, 4, 1)]
		[InlineData(5, 4, 2)]
		[InlineData(8, 4, 2)]
		[InlineData(9, 4, 3)]
		[InlineData(0, int.MaxValue, 1)]
		[InlineData(100, int.MaxValue, 1)]
		[InlineData(3, 1, 3)]
		public void SharesOutJobs(int vikings, int perJob, int expected)
		{
			Assert.Equal(expected, VillageLife.AllowedDoing(vikings, perJob));
		}

		/// <summary>
		/// Checks that fueling the lights, adding a torch, filling the fires from the chests, keeping a lookout and picking
		/// wisps are done by one viking at a time, in a village of a dozen and in a city of 62
		/// </summary>
		/// <param name="vikings">How many vikings the village has</param>
		[Theory]
		[InlineData(1)]
		[InlineData(12)]
		[InlineData(62)]
		public void OneAtATimeJobsAllowOne(int vikings)
		{
			Assert.Equal(1, VillageLife.AllowedFor(VillageLife.LightFuelKey, vikings));
			Assert.Equal(1, VillageLife.AllowedFor(VillageLife.LightBuildKey, vikings));
			Assert.Equal(1, VillageLife.AllowedFor(VillageLife.AutoFillKey, vikings));
			Assert.Equal(1, VillageLife.AllowedFor(VillageLife.LookoutKey, vikings));
			Assert.Equal(1, VillageLife.AllowedFor(VillageLife.WispKey, vikings));
		}

		/// <summary>
		/// Checks that stocking the chests is still shared out, one viking for every 4, and that a job with no limit of
		/// its own may be done by every viking
		/// </summary>
		[Fact]
		public void SharedJobsAllowMore()
		{
			Assert.Equal(16, VillageLife.AllowedFor(VillageLife.StockingKey, 62));
			Assert.Equal(62, VillageLife.AllowedFor(12345, 62));
		}

		/// <summary>
		/// Checks that a viking at home starts hanging back below a quarter of its health and keeps on until it's back
		/// to two fifths
		/// </summary>
		/// <param name="health">Its share of its health</param>
		/// <param name="hangingBack">Whether it's hanging back already</param>
		/// <param name="expected">Whether it hangs back</param>
		[Theory]
		[InlineData(0.2f, false, true)]
		[InlineData(0.25f, false, false)]
		[InlineData(0.3f, false, false)]
		[InlineData(0.3f, true, true)]
		[InlineData(0.39f, true, true)]
		[InlineData(0.4f, true, false)]
		[InlineData(0.9f, true, false)]
		public void HangsBackUntilRecovered(float health, bool hangingBack, bool expected)
		{
			Assert.Equal(expected, VillageLife.HangsBack(health, 0.25f, hangingBack, 1, 2));
		}

		/// <summary>
		/// Checks that a viking hangs back below a higher line too, keeping on until it's back 15 points above it
		/// </summary>
		[Fact]
		public void HangsBackBelowAHigherLine()
		{
			Assert.True(VillageLife.HangsBack(0.55f, 0.6f, false, 1, 2));
			Assert.False(VillageLife.HangsBack(0.65f, 0.6f, false, 1, 2));
			Assert.True(VillageLife.HangsBack(0.7f, 0.6f, true, 1, 2));
			Assert.False(VillageLife.HangsBack(0.76f, 0.6f, true, 1, 2));
		}

		/// <summary>
		/// Checks the badly hurt line against the run's enemies on a viking with 175 health - a one-star Mountains zombie
		/// hitting for about 70 through Fenris armor gives 105, capped at 60%, an unstarred one at about 40 gives 60, and
		/// a wolf at about 20 leaves it at the 25% floor
		/// </summary>
		/// <param name="taken">The enemy's hardest hit through the viking's armor</param>
		/// <param name="expected">The health below which it's badly hurt</param>
		[Theory]
		[InlineData(70f, 105f)]
		[InlineData(40f, 60f)]
		[InlineData(20f, 43.75f)]
		[InlineData(0f, 43.75f)]
		[InlineData(200f, 105f)]
		public void PutsTheBadlyHurtLineAboveTheNextHit(float taken, float expected)
		{
			Assert.Equal(expected, VillageLife.BadlyHurtLine(175f, taken, 0.25f, 1.5f, 0.6f) * 175f, 2);
		}

		/// <summary>
		/// Checks that a viking with no max health is left at the floor rather than dividing by nothing
		/// </summary>
		[Fact]
		public void LeavesTheLineAtTheFloorWithNoHealth()
		{
			Assert.Equal(0.25f, VillageLife.BadlyHurtLine(0f, 50f, 0.25f, 1.5f, 0.6f), 3);
		}

		/// <summary>
		/// Checks that a viking counts as badly hurt below its line, and once it does, until it's back above the line
		/// and the recovered margin
		/// </summary>
		/// <param name="health">Its share of its health</param>
		/// <param name="recovering">Whether it already counts as badly hurt</param>
		/// <param name="expected">Whether it's badly hurt</param>
		[Theory]
		[InlineData(0.3f, false, true)]
		[InlineData(0.35f, false, false)]
		[InlineData(0.45f, true, true)]
		[InlineData(0.5f, true, false)]
		public void StaysBadlyHurtUntilRecovered(float health, bool recovering, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsBadlyHurt(health, 0.34f, recovering, 0.15f));
		}

		/// <summary>
		/// Checks that a badly hurt viking at home still fights when it's needed - with no healthy ally, or more enemies
		/// than healthy allies
		/// </summary>
		[Fact]
		public void FightsOnWhenNeeded()
		{
			Assert.True(VillageLife.HangsBack(0.1f, 0.25f, false, 1, 1));
			Assert.True(VillageLife.HangsBack(0.1f, 0.25f, false, 0, 1));
			Assert.False(VillageLife.HangsBack(0.1f, 0.25f, false, 2, 1));
			Assert.False(VillageLife.HangsBack(0.1f, 0.25f, false, 0, 0));
			Assert.False(VillageLife.HangsBack(0.1f, 0.25f, true, 3, 2));
		}

		/// <summary>
		/// Checks that a viking recovering at 32% of its health, above its line of 25%, still counts as badly hurt while
		/// it fights on outnumbered, and hangs back again once its fellows can take the fight
		/// </summary>
		[Fact]
		public void HangsBackAgainOnceNoLongerOutnumbered()
		{
			bool badlyHurt = VillageLife.IsBadlyHurt(0.14f, 0.25f, false, 0.15f);
			Assert.False(VillageLife.HangsBack(0.32f, 0.25f, badlyHurt, 3, 2));
			badlyHurt = VillageLife.IsBadlyHurt(0.32f, 0.25f, badlyHurt, 0.15f);
			Assert.True(VillageLife.HangsBack(0.32f, 0.25f, badlyHurt, 1, 2));
		}

		/// <summary>
		/// Checks how far a badly hurt viking hanging back keeps from an enemy - an archer 8 meters, 11 once it's backing
		/// away, and 20 only from a shooter after it, and one without a bow 5 meters, or 20 from any shooter
		/// </summary>
		/// <param name="archer">Whether the viking has a bow</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="backing">Whether the viking is backing away already</param>
		/// <param name="expected">The distance it keeps, in meters</param>
		[Theory]
		[InlineData(true, false, false, false, 8f)]
		[InlineData(true, false, true, false, 8f)]
		[InlineData(true, false, true, true, 11f)]
		[InlineData(true, true, false, false, 8f)]
		[InlineData(true, true, false, true, 11f)]
		[InlineData(true, true, true, false, 20f)]
		[InlineData(true, true, true, true, 20f)]
		[InlineData(false, false, false, false, 5f)]
		[InlineData(false, false, true, false, 5f)]
		[InlineData(false, true, false, false, 20f)]
		[InlineData(false, true, true, false, 20f)]
		public void KeepsItsDistanceHangingBack(bool archer, bool shoots, bool afterIt, bool backing, float expected)
		{
			Assert.Equal(expected, VillageLife.HangBackKeep(archer, shoots, afterIt, backing));
		}

		/// <summary>
		/// Checks that only a viking that ran for being alone stops running, and only once another viking is beside it
		/// </summary>
		[Fact]
		public void StopsRunningOnceNotAlone()
		{
			Assert.True(VillageLife.StopsFleeing(VillageLife.FleeReason.Alone, 1));
			Assert.False(VillageLife.StopsFleeing(VillageLife.FleeReason.Alone, 0));
			Assert.False(VillageLife.StopsFleeing(VillageLife.FleeReason.Wounded, 3));
			Assert.False(VillageLife.StopsFleeing(VillageLife.FleeReason.Outnumbered, 2));
			Assert.False(VillageLife.StopsFleeing(VillageLife.FleeReason.Escort, 2));
		}

		/// <summary>
		/// Checks that a viking away from home runs below a quarter of its health, and a hunter below half
		/// </summary>
		[Fact]
		public void RunsWhenBadlyHurt()
		{
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.2f, 0.25f, false, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(0.25f, 0.25f, false, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(0.4f, 0.25f, false, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.4f, 0.25f, true, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.49f, 0.25f, true, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(0.5f, 0.25f, true, false, 0, false));
		}

		/// <summary>
		/// Checks that a viking away from home runs below a higher badly hurt line too, and a hunter below that line
		/// when it's above half
		/// </summary>
		[Fact]
		public void RunsBelowAHigherLine()
		{
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.4f, 0.6f, false, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(0.6f, 0.6f, false, false, 0, false));
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.55f, 0.6f, true, false, 0, false));
		}

		/// <summary>
		/// Checks that a viking away from home runs from four or more enemies, not three
		/// </summary>
		[Fact]
		public void RunsWhenOutnumbered()
		{
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(1f, 0.25f, false, false, 3, false));
			Assert.Equal(VillageLife.FleeReason.Outnumbered, VillageLife.FleeFor(1f, 0.25f, false, false, 4, false));
			Assert.Equal(VillageLife.FleeReason.Outnumbered, VillageLife.FleeFor(1f, 0.25f, true, false, 9, false));
		}

		/// <summary>
		/// Checks that running for being hurt comes before escorting a hurt ally, that before running from being
		/// outnumbered, and that before running for being attacked alone
		/// </summary>
		[Fact]
		public void WeighsReasonsInOrder()
		{
			Assert.Equal(VillageLife.FleeReason.Wounded, VillageLife.FleeFor(0.1f, 0.25f, false, true, 5, true));
			Assert.Equal(VillageLife.FleeReason.Escort, VillageLife.FleeFor(1f, 0.25f, false, true, 5, true));
			Assert.Equal(VillageLife.FleeReason.Outnumbered, VillageLife.FleeFor(1f, 0.25f, false, false, 5, true));
			Assert.Equal(VillageLife.FleeReason.Alone, VillageLife.FleeFor(1f, 0.25f, false, false, 1, true));
			Assert.Equal(VillageLife.FleeReason.None, VillageLife.FleeFor(1f, 0.25f, false, false, 1, false));
		}

		/// <summary>
		/// Checks how long the night watch's shift has left - the first's until midnight from noon, the second's until
		/// dawn from midnight, and none between dawn and noon
		/// </summary>
		/// <param name="fraction">The time of day on the clock</param>
		/// <param name="expected">The seconds left</param>
		[Theory]
		[InlineData(0.5f, 600f)]
		[InlineData(0.75f, 180f)]
		[InlineData(0.9f, 72f)]
		[InlineData(0f, 180f)]
		[InlineData(0.1f, 108f)]
		[InlineData(0.25f, 0f)]
		[InlineData(0.3f, 0f)]
		[InlineData(0.49f, 0f)]
		public void CountsDownTheWatchShift(float fraction, float expected)
		{
			Assert.Equal(expected, VillageLife.ShiftLeft(fraction, Day), 2);
		}

		/// <summary>
		/// Checks that the time left runs out where VillageWatch's shift of that time ends - midnight for the first
		/// shift, dawn for the second
		/// </summary>
		[Fact]
		public void ShiftEndsWhereTheWatchChanges()
		{
			for (int i = 0; i < 100; i++)
			{
				float fraction = i / 100f;
				float left = VillageLife.ShiftLeft(fraction, Day);
				if (left <= 0f)
				{
					continue;
				}
				float end = DayClock.Scaled(DayClock.Unscaled(fraction) + left / Day);
				Assert.Equal(((VillageWatch.Shift(fraction) == 0) ? 1f : 0.25f), end, 3);
			}
		}

		/// <summary>
		/// Checks that the ring around a fire stays as it is while the fire has room for everyone gathering
		/// </summary>
		/// <param name="crowd">How many gather</param>
		/// <param name="room">How many it has room for</param>
		[Theory]
		[InlineData(1, 10)]
		[InlineData(10, 10)]
		[InlineData(0, 1)]
		public void KeepsTheRingWithRoom(int crowd, int room)
		{
			Assert.Equal(3.5f, VillageLife.WidenRing(2.5f, 3.5f, crowd, room), 4);
		}

		/// <summary>
		/// Checks that a ring twice as crowded as it has room for widens to twice the area, keeping its inside
		/// </summary>
		[Fact]
		public void WidensTheRingInStepWithTheCrowd()
		{
			float max = VillageLife.WidenRing(2f, 4f, 10, 5);
			// The ring's area was 4 * 4 - 2 * 2 = 12, twice that is 24, so its outside is the square root of 28
			Assert.Equal((float)System.Math.Sqrt(28.0), max, 4);
			Assert.Equal(24f, max * max - 2f * 2f, 3);
			// Half as crowded again, the ring's area of 16 grows to 24, around an inside of 3 squared
			Assert.Equal((float)System.Math.Sqrt(33.0), VillageLife.WidenRing(3f, 5f, 3, 2), 4);
			Assert.Equal(8f, VillageLife.WidenRing(0f, 4f, 4, 1), 3);
		}

		/// <summary>
		/// Checks that a point's clearance is its distance across the ground to the nearest place, and unlimited with no
		/// places
		/// </summary>
		[Fact]
		public void MeasuresClearanceToTheNearestPlace()
		{
			List<Vector3> places = new List<Vector3> { new Vector3(3f, 0f, 0f), new Vector3(0f, 5f, 1f), new Vector3(-2f, 0f, -2f) };
			// The second place is 1 meter away across the ground, however far above
			Assert.Equal(1f, VillageLife.Clearance(Vector3.zero, places), 4);
			Assert.Equal(float.MaxValue, VillageLife.Clearance(Vector3.zero, new List<Vector3>()));
		}

		/// <summary>
		/// Checks that a ring around a fire narrows to within its warmth and clear of its flames, each by half a meter
		/// </summary>
		/// <param name="warmth">How far the warmth reaches</param>
		/// <param name="flames">How far the flames reach</param>
		/// <param name="min">The ring's inside</param>
		/// <param name="max">The ring's outside</param>
		/// <param name="expectedMin">Its inside after</param>
		/// <param name="expectedMax">Its outside after</param>
		[Theory]
		// No warmth or flames leave a campfire's ring as it is
		[InlineData(0f, 0f, 2.5f, 3.5f, 2.5f, 3.5f)]
		// Warmth reaching 3 pulls the outside in to 2.5, and the inside to a meter within it
		[InlineData(3f, 0f, 2.5f, 3.5f, 1.5f, 2.5f)]
		// A bonfire's ring within warmth reaching 5, clear of flames reaching 1.5
		[InlineData(5f, 1.5f, 4f, 5.5f, 3.5f, 4.5f)]
		// Flames reaching 2.5 push the inside out to 3
		[InlineData(0f, 2.5f, 2.5f, 3.5f, 3f, 3.5f)]
		// Warmth reaching less than the flames leaves the ring a single line clear of them
		[InlineData(1f, 2f, 2.5f, 3.5f, 2.5f, 2.5f)]
		public void NarrowsTheRingToTheWarmth(float warmth, float flames, float min, float max, float expectedMin, float expectedMax)
		{
			VillageLife.WarmRingWithin(warmth, flames, ref min, ref max);
			Assert.Equal(expectedMin, min, 4);
			Assert.Equal(expectedMax, max, 4);
		}

		/// <summary>
		/// Checks that a narrowed ring's inside is never past its outside, whatever the fire's warmth and flames
		/// </summary>
		[Fact]
		public void NarrowedRingKeepsItsInsideIn()
		{
			for (float warmth = 0f; warmth <= 8f; warmth += 0.5f)
			{
				for (float flames = 0f; flames <= 8f; flames += 0.5f)
				{
					float min = 2.5f;
					float max = 3.5f;
					VillageLife.WarmRingWithin(warmth, flames, ref min, ref max);
					Assert.True(min <= max);
					Assert.True(min >= flames + 0.5f);
				}
			}
		}

		/// <summary>
		/// Checks that a jump that can't get high enough is made from right in front of the fence, also when it only
		/// just reaches the top
		/// </summary>
		[Fact]
		public void JumpsFromInFrontWhenItCantClear()
		{
			Assert.Equal(0.1f, VillageLife.JumpFrom(5f, 10f, 2f, 5f, 1f), 4);
			Assert.Equal(0.1f, VillageLife.JumpFrom(10f, 10f, 5f, 5f, 1f), 4);
		}

		/// <summary>
		/// Checks how far out a jump clears a fence, worked by hand for a jump going up at 10 meters a second against
		/// gravity of 10 to clear 3 meters
		/// </summary>
		[Fact]
		public void JumpsFarEnoughOut()
		{
			// Standing still it jumps from where it is
			Assert.Equal(0f, VillageLife.JumpFrom(10f, 10f, 3f, 0f, 1f), 4);
			// It's above 3 meters from (10 - sqrt 40) / 10 = 0.3675 seconds for 2 sqrt 40 / 10 = 1.2649 seconds, so at 5
			// meters a second it jumps 1.8377 out, and 2.6623 farther for half the 5.3246 it carries past the fence
			Assert.Equal(4.5f, VillageLife.JumpFrom(10f, 10f, 3f, 5f, 1f), 3);
			// Too slow to carry past the fence, it jumps from where it gets above the top in time
			Assert.Equal((float)(0.5 * (10.0 - System.Math.Sqrt(40.0)) / 10.0), VillageLife.JumpFrom(10f, 10f, 3f, 0.5f, 1f), 4);
		}

		/// <summary>
		/// Checks that a fence is jumped from ground its top stands up to 1.3 meters above - the 1.4 a viking jumps less
		/// the margin - and not from the foot of a bank below it, like a hillside pen's downhill side, 1.85 meters under
		/// the top
		/// </summary>
		[Fact]
		public void JumpsAFenceOnlyFromGroundNearItsTop()
		{
			Assert.True(VillageLife.HopFrom(103f, 104.25f));
			Assert.True(VillageLife.HopFrom(102.97f, 104.25f));
			Assert.False(VillageLife.HopFrom(102.9f, 104.25f));
			Assert.False(VillageLife.HopFrom(102.4f, 104.25f));
			// A fence sunk into the hillside, its top level with the ground outside, is jumped
			Assert.True(VillageLife.HopFrom(104.6f, 104.53f));
		}

		/// <summary>
		/// Checks that a viking backs up for a run-up over level or rising ground, and ground falling up to 0.3 meters,
		/// but not down a slope falling away from the fence
		/// </summary>
		[Fact]
		public void BacksUpOnlyWhereTheGroundDoesntFallAway()
		{
			Assert.True(VillageLife.RunUpLevel(103f, 103f));
			Assert.True(VillageLife.RunUpLevel(103f, 104f));
			Assert.True(VillageLife.RunUpLevel(103f, 102.75f));
			Assert.False(VillageLife.RunUpLevel(103f, 102.6f));
			Assert.False(VillageLife.RunUpLevel(103f, 100.1f));
		}

		/// <summary>
		/// Checks that a viking jumps a fence onto ground level with it, above it or up to 2 meters below, like a pen's
		/// fence on a slope or a low step, but not a wall walkway's parapet with the moat or a slope far below it
		/// </summary>
		[Fact]
		public void JumpsDownOnlyALittle()
		{
			Assert.True(VillageLife.HopDropSafe(44.5f, 44.5f));
			Assert.True(VillageLife.HopDropSafe(44.5f, 45.2f));
			Assert.True(VillageLife.HopDropSafe(44.5f, 43.3f));
			Assert.True(VillageLife.HopDropSafe(44.5f, 42.5f));
			Assert.False(VillageLife.HopDropSafe(44.5f, 42.4f));
			Assert.False(VillageLife.HopDropSafe(44.5f, 39.5f));
			Assert.False(VillageLife.HopDropSafe(44.5f, 29.9f));
		}

		/// <summary>
		/// Checks that the ground past a fence a viking could come down on is looked at a step apart from the nearest out
		/// to the farthest, with the farthest always among them
		/// </summary>
		[Fact]
		public void LooksForTheLandingAllTheWayPastTheFence()
		{
			Assert.Equal(new List<float> { 1f, 1.5f, 2f, 2.5f }, VillageLife.LandingDistances(1f, 2.5f, 0.5f));
			Assert.Equal(new List<float> { 1f, 1.5f, 2f, 2.2f }, VillageLife.LandingDistances(1f, 2.2f, 0.5f));
			Assert.Equal(new List<float> { 1f }, VillageLife.LandingDistances(1f, 1f, 0.5f));
		}

		/// <summary>
		/// Checks that a viking backing up for a jump or running at a fence moves straight along the line it jumps along
		/// while on it, is bent back toward the line from either side, and never more than 45 degrees off it
		/// </summary>
		[Fact]
		public void KeepsAJumpsRunUpOnItsLine()
		{
			Vector3 point = new Vector3(10f, 5f, 20f);
			Vector3 direction = new Vector3(0f, 0f, -1f);
			// On the line, it runs straight at the fence and backs straight away from it
			AssertVector(direction, VillageLife.LineWay(new Vector3(10f, 4.3f, 22f), point, direction, direction));
			AssertVector(-direction, VillageLife.LineWay(new Vector3(10f, 4.3f, 22f), point, direction, -direction));
			// A quarter meter off to +x, it's bent back toward -x both ways, by half a meter for each meter along
			AssertVector(new Vector3(-0.5f, 0f, -1f).normalized, VillageLife.LineWay(new Vector3(10.25f, 4.3f, 22f), point, direction, direction));
			AssertVector(new Vector3(-0.5f, 0f, 1f).normalized, VillageLife.LineWay(new Vector3(10.25f, 4.3f, 22f), point, direction, -direction));
			// Off to -x, it's bent toward +x
			Assert.True(VillageLife.LineWay(new Vector3(9.75f, 4.3f, 22f), point, direction, direction).x > 0f);
			// A meter off, it's bent no more than 45 degrees
			AssertVector(new Vector3(-1f, 0f, -1f).normalized, VillageLife.LineWay(new Vector3(11f, 4.3f, 22f), point, direction, direction));
		}

		/// <summary>
		/// Checks that a viking takes off for a jump only facing within 15 degrees of the way it jumps, not while still
		/// turning toward it - like the Vikings in the Plains-13 test run who jumped the Tavern's door sill 60 degrees
		/// into their turn and came down beside the doorway
		/// </summary>
		[Fact]
		public void JumpsOnlyFacingTheFence()
		{
			Vector3 direction = new Vector3(0f, 0f, -1f);
			Assert.True(VillageLife.FacesToJump(direction, direction));
			Assert.True(VillageLife.FacesToJump(new Vector3(Mathf.Sin(14f * Mathf.Deg2Rad), 0.2f, -Mathf.Cos(14f * Mathf.Deg2Rad)), direction));
			Assert.False(VillageLife.FacesToJump(new Vector3(Mathf.Sin(16f * Mathf.Deg2Rad), 0f, -Mathf.Cos(16f * Mathf.Deg2Rad)), direction));
			Assert.False(VillageLife.FacesToJump(new Vector3(Mathf.Sin(60f * Mathf.Deg2Rad), 0f, -Mathf.Cos(60f * Mathf.Deg2Rad)), direction));
			Assert.False(VillageLife.FacesToJump(-direction, direction));
			Assert.False(VillageLife.FacesToJump(Vector3.up, direction));
		}

		/// <summary>
		/// Checks that a viking taking off for a jump keeps only what it was moving toward the fence and up or down,
		/// dropping what it was moving to the side or away from the fence
		/// </summary>
		[Fact]
		public void JumpsWithoutDriftingSideways()
		{
			Vector3 direction = new Vector3(0f, 0f, -1f);
			AssertVector(new Vector3(0f, 0.5f, -1f), VillageLife.JumpVelocity(new Vector3(2f, 0.5f, -1f), direction));
			AssertVector(new Vector3(0f, 0f, 0f), VillageLife.JumpVelocity(new Vector3(-2f, 0f, 3f), direction));
			AssertVector(new Vector3(0f, -1f, -7f), VillageLife.JumpVelocity(new Vector3(0f, -1f, -7f), direction));
		}

		/// <summary>
		/// Checks that a viking steps up onto a doorway's sill only to a spot past the sill's face, at its top, and within
		/// a jump's reach - the Tavern's 0.7 meter sill in the Plains-13 test run, not the ground in front of it or a
		/// floor far past it
		/// </summary>
		[Fact]
		public void StepsUpOnlyOntoTheSill()
		{
			Vector3 feet = new Vector3(3689f, 46.4f, 2630.7f);
			Vector3 face = new Vector3(3689f, 46.8f, 2630f);
			Vector3 direction = new Vector3(0f, 0f, -1f);
			Assert.True(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689f, 47.1f, 2629.2f)));
			Assert.True(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689.4f, 47.3f, 2628.8f)));
			// Back in front of the sill, or down on the ground beside it
			Assert.False(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689f, 47.1f, 2630.2f)));
			Assert.False(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689f, 46.4f, 2629.2f)));
			// Up on a floor above the sill, or too far in
			Assert.False(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689f, 47.5f, 2629.2f)));
			Assert.False(VillageLife.SillSpot(feet, face, direction, 0.7f, new Vector3(3689f, 47.1f, 2627.9f)));
		}

		/// <summary>
		/// Checks that a viking's body reaches out its collider's own radius at its usual scale - 0.49 meters, not the
		/// 0.85 the game's GetRadius gives a non-player, which left the Vikings in the Plains-13 test run 0.36 meters
		/// farther from the Tavern's sill than they reckoned - and grows with the wider of its scale across, not its height
		/// </summary>
		[Fact]
		public void MeasuresAVikingsBodyFromItsCollider()
		{
			Assert.Equal(0.49f, VillageLife.CapsuleRadius(0.49f, Vector3.one), 4);
			Assert.Equal(0.49f, VillageLife.CapsuleRadius(0.49f, new Vector3(1f, 2f, 1f)), 4);
			Assert.Equal(0.98f, VillageLife.CapsuleRadius(0.49f, new Vector3(1f, 1f, 2f)), 4);
			Assert.Equal(0.735f, VillageLife.CapsuleRadius(0.49f, new Vector3(-1.5f, 1f, 1f)), 4);
		}

		/// <summary>
		/// Checks that two vectors are the same to four decimal places
		/// </summary>
		/// <param name="expected">The vector expected</param>
		/// <param name="actual">The vector found</param>
		private static void AssertVector(Vector3 expected, Vector3 actual)
		{
			Assert.Equal(expected.x, actual.x, 4);
			Assert.Equal(expected.y, actual.y, 4);
			Assert.Equal(expected.z, actual.z, 4);
		}

		/// <summary>
		/// Checks that a flying enemy is out of a viking's reach only while it flies more than 4 meters above its feet -
		/// the Deathsquito 34 meters up past the city's wall in the Plains-10 test run, but not one diving at it - and
		/// that an enemy on the ground never is, however high it stands
		/// </summary>
		[Fact]
		public void TellsAFlierOutOfReach()
		{
			Assert.True(VillageLife.FlierOutOfReach(true, 34f));
			Assert.True(VillageLife.FlierOutOfReach(true, 4.5f));
			Assert.False(VillageLife.FlierOutOfReach(true, 4f));
			Assert.False(VillageLife.FlierOutOfReach(true, 1f));
			Assert.False(VillageLife.FlierOutOfReach(false, 34f));
		}

		/// <summary>
		/// Checks that a point counts as inside a field's fence as the field is turned, with the slack past the fence
		/// counted only when it's given - the carrot field of the Plains-5 test run holding its middle but neither the
		/// hen pen beyond it nor the barrels beside it
		/// </summary>
		[Fact]
		public void TellsWhatStandsInsideAField()
		{
			Vector3 center = new Vector3(2890.1f, 50.5f, 1089.6f);
			Vector2 half = new Vector2(4f, 4f);
			Assert.True(VillageLife.InFencedArea(center, -46f, half, center, 0f));
			Assert.True(VillageLife.InFencedArea(center, -46f, half, new Vector3(2887.8f, 50.5f, 1091.3f), 0f));
			Assert.False(VillageLife.InFencedArea(center, -46f, half, new Vector3(2908.9f, 51.9f, 1069.0f), 1f));
			Assert.False(VillageLife.InFencedArea(center, -46f, half, new Vector3(2886.9f, 50.3f, 1095.5f), 1f));
			Vector3 square = new Vector3(100f, 0f, 100f);
			Assert.False(VillageLife.InFencedArea(square, 0f, half, new Vector3(100f, 0f, 104.5f), 0f));
			Assert.True(VillageLife.InFencedArea(square, 0f, half, new Vector3(100f, 0f, 104.5f), 1f));
			Assert.False(VillageLife.InFencedArea(square, 0f, half, new Vector3(105.5f, 0f, 100f), 1f));
		}

		/// <summary>
		/// Checks that a viking shut in a pen climbs over its fence on its fourth jump out, however far apart they come,
		/// and counts from none again after it
		/// </summary>
		[Fact]
		public void ClimbsOutOfAPenOnTheFourthJump()
		{
			int hops = 0;
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.True(VillageLife.PenHopDue(ref hops, true));
			Assert.Equal(0, hops);
			Assert.False(VillageLife.PenHopDue(ref hops, true));
		}

		/// <summary>
		/// Checks that a jump made while not shut in, like one into a pen or one that got out, starts the count over
		/// </summary>
		[Fact]
		public void StartsCountingPenJumpsOverOnceOut()
		{
			int hops = 0;
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, false));
			Assert.Equal(0, hops);
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.False(VillageLife.PenHopDue(ref hops, true));
			Assert.True(VillageLife.PenHopDue(ref hops, true));
		}

		/// <summary>
		/// Checks that a viking shut in a pen goes over the lowest side around it that leads out, and over none when no
		/// side does
		/// </summary>
		[Fact]
		public void GoesOutOfAPenOverItsLowestSideThatLeadsOut()
		{
			Assert.Equal(1, VillageLife.PickWayOut(new List<float> { 32.83f, 32.65f, 33.38f }, new List<bool> { true, true, true }));
			Assert.Equal(0, VillageLife.PickWayOut(new List<float> { 32.83f, 32.65f, 33.38f }, new List<bool> { true, false, true }));
			Assert.Equal(2, VillageLife.PickWayOut(new List<float> { 32.83f, 32.65f, 33.38f }, new List<bool> { false, false, true }));
			Assert.Equal(-1, VillageLife.PickWayOut(new List<float> { 32.83f, 32.65f }, new List<bool> { false, false }));
			Assert.Equal(-1, VillageLife.PickWayOut(new List<float>(), new List<bool>()));
		}

		/// <summary>
		/// Checks that a viking that found no way out of a pen looks again from the same spot only after the longer
		/// retry, but from a meter or more away as soon as a look would have been due, and one that found a way looks on
		/// its usual interval
		/// </summary>
		[Fact]
		public void LooksForAWayOutOfAPenAgainOnceMovedOrRetried()
		{
			Vector3 spot = new Vector3(10f, 30f, 10f);
			// Looked at 100 and found none, so the next look is due at 105, and a meter away at 101
			Assert.False(VillageLife.PenWayOutDue(101f, 105f, spot, spot));
			Assert.False(VillageLife.PenWayOutDue(104.9f, 105f, spot + new Vector3(0.5f, 0f, 0f), spot));
			Assert.True(VillageLife.PenWayOutDue(105f, 105f, spot, spot));
			Assert.False(VillageLife.PenWayOutDue(100.5f, 105f, spot + new Vector3(2f, 0f, 0f), spot));
			Assert.True(VillageLife.PenWayOutDue(101f, 105f, spot + new Vector3(2f, 0f, 0f), spot));
			// Looked at 100 and found one, so the next look is due at 101 wherever it stands
			Assert.False(VillageLife.PenWayOutDue(100.5f, 101f, spot + new Vector3(5f, 0f, 0f), Vector3.positiveInfinity));
			Assert.True(VillageLife.PenWayOutDue(101f, 101f, spot, Vector3.positiveInfinity));
		}

		/// <summary>
		/// Checks that a viking pacing between the two ends of the patch of navmesh Ragnheid was shut on, 2.5m apart, never
		/// strays from where its tries at walking started counting, while one 4m or more off, measured level, has -
		/// however much higher or lower
		/// </summary>
		[Fact]
		public void PacingOnAPatchOfNavmeshNeverStrays()
		{
			Vector3 from = new Vector3(2065.3f, 218.5f, 2439.4f);
			Assert.False(VillageLife.Strayed(new Vector3(2063.4f, 218.5f, 2437.7f), from));
			Assert.False(VillageLife.Strayed(from, from));
			Assert.False(VillageLife.Strayed(new Vector3(2065.3f, 228.5f, 2443.3f), from));
			Assert.True(VillageLife.Strayed(new Vector3(2065.3f, 208.5f, 2443.5f), from));
			Assert.True(VillageLife.Strayed(new Vector3(2044.0f, 208.8f, 2469.0f), from));
		}

		/// <summary>
		/// Checks that a side of a pen's fence the viking could jump back out over comes before one it couldn't, however
		/// much nearer that one is, and that the nearer comes first otherwise
		/// </summary>
		[Fact]
		public void GoesIntoAPenOverASideItCanJumpBackOutOf()
		{
			Assert.True(VillageLife.CompareWaysIn(true, 30f, false, 5f) < 0);
			Assert.True(VillageLife.CompareWaysIn(false, 5f, true, 30f) > 0);
			Assert.True(VillageLife.CompareWaysIn(true, 5f, true, 30f) < 0);
			Assert.True(VillageLife.CompareWaysIn(false, 30f, false, 5f) > 0);
			Assert.Equal(0, VillageLife.CompareWaysIn(true, 5f, true, 5f));
		}

		/// <summary>
		/// Checks that a way into a pen is logged again only when it went another way, what the viking is after has
		/// moved more than 5 meters from where it was then, or the spot outside the fence has moved more than half a
		/// meter - not each half meter an animal walks around its pen
		/// </summary>
		[Fact]
		public void LogsAWayIntoAPenOnlyWhenItChanges()
		{
			Vector3 target = new Vector3(2100f, 30f, 1800f);
			Vector3 spot = new Vector3(2106f, 30f, 1800f);
			// Nothing logged yet
			Assert.True(VillageLife.PenWayNews("none found", false, target, target, null, Vector3.positiveInfinity, Vector3.zero));
			// The animal walking a little, and a few meters, finding none each time
			Assert.False(VillageLife.PenWayNews("none found", false, target + new Vector3(0.6f, 0f, 0f), target + new Vector3(0.6f, 0f, 0f), "none found", target, target));
			Assert.False(VillageLife.PenWayNews("none found", false, target + new Vector3(3f, 0.5f, -3f), target + new Vector3(3f, 0.5f, -3f), "none found", target, target));
			// Across the pen, or into another
			Assert.True(VillageLife.PenWayNews("none found", false, target + new Vector3(4f, 0f, -4f), target + new Vector3(4f, 0f, -4f), "none found", target, target));
			// Going another way
			Assert.True(VillageLife.PenWayNews("found", true, target, spot, "none found", target, target));
			Assert.True(VillageLife.PenWayNews("gate", false, target, target, "found", target, spot));
			// The same spot found as the animal walks, and another spot
			Assert.False(VillageLife.PenWayNews("found", true, target + new Vector3(1f, 0f, 0f), spot + new Vector3(0.3f, 0f, 0.3f), "found", target, spot));
			Assert.True(VillageLife.PenWayNews("found", true, target + new Vector3(1f, 0f, 0f), spot + new Vector3(0f, 0f, 2f), "found", target, spot));
		}

		/// <summary>
		/// Checks the sunken pen's fence, its top at 32.62 - jumped into from the bank outside at 31.6, but too high to
		/// jump back out of from the pen's floor at 31.3
		/// </summary>
		[Fact]
		public void SunkenPensFenceIsTooHighFromInside()
		{
			Assert.True(VillageLife.HopFrom(31.6f, 32.62f));
			Assert.False(VillageLife.HopFrom(31.3f, 32.62f));
		}

		/// <summary>
		/// Checks that a jump over a fence is over once the viking is down 0.4 meters past its face, or has stayed down
		/// short of it for 0.4 seconds - not while it's in the air, or touching a post's top for a moment on the way
		/// </summary>
		[Fact]
		public void JumpsEndOnceSettled()
		{
			Assert.True(VillageLife.HopSettled(true, 0f, 0.4f));
			Assert.True(VillageLife.HopSettled(true, 0.4f, -0.5f));
			Assert.False(VillageLife.HopSettled(true, 0.1f, -0.5f));
			Assert.False(VillageLife.HopSettled(true, 0.39f, 0.3f));
			Assert.False(VillageLife.HopSettled(false, 1f, 1f));
		}

		/// <summary>
		/// Checks that a jump east over a fence whose face is at x 10 and whose top is 1.3 meters up counts as over once
		/// the viking is 0.4 meters past the face, whatever the ground's height there, when its feet rose to within 0.3
		/// meters of the top
		/// </summary>
		[Fact]
		public void JumpsCountOverPastTheFence()
		{
			Vector3 face = new Vector3(10f, 0.4f, 5f);
			Assert.Equal(VillageLife.HopOutcome.Over, VillageLife.HopResult(face, Vector3.right, new Vector3(11.5f, -0.1f, 5f), 1.3f, 1.6f));
			Assert.Equal(VillageLife.HopOutcome.Over, VillageLife.HopResult(face, Vector3.right, new Vector3(10.45f, 0f, 5f), 1.3f, 1.3f));
			Assert.Equal(VillageLife.HopOutcome.Over, VillageLife.HopResult(face, Vector3.right, new Vector3(10.6f, 1.3f, 5f), 1.3f, 1.4f));
			Assert.Equal(VillageLife.HopOutcome.Over, VillageLife.HopResult(face, Vector3.right, new Vector3(11f, 0f, 5f), 1.3f, 1.05f));
		}

		/// <summary>
		/// Checks that a viking past a fence's face whose feet never rose to within 0.3 meters of its top counts as having
		/// gone around it - like the hillside pen's jumps that came down past the fence's end, 0.44 and 2.46 meters short
		/// of its top
		/// </summary>
		[Fact]
		public void JumpsCountAroundPastTheFenceWithoutClearingIt()
		{
			Vector3 face = new Vector3(10f, 0.4f, 5f);
			Assert.Equal(VillageLife.HopOutcome.Around, VillageLife.HopResult(face, Vector3.right, new Vector3(11f, 0f, 5f), 1.3f, 0.86f));
			Assert.Equal(VillageLife.HopOutcome.Around, VillageLife.HopResult(face, Vector3.right, new Vector3(11.2f, -1f, 6.5f), 1.3f, -1.16f));
			Assert.Equal(VillageLife.HopOutcome.Around, VillageLife.HopResult(face, Vector3.right, new Vector3(10.5f, 0.9f, 5f), 1.3f, 0.95f));
		}

		/// <summary>
		/// Checks that a viking short of 0.4 meters past a fence's face counts as on top of it with its feet within 0.3
		/// meters of the fence's top, and as fallen back below that - including one that ended up off to the side
		/// </summary>
		[Fact]
		public void JumpsCountOnTopOrFallenBack()
		{
			Vector3 face = new Vector3(10f, 0.4f, 5f);
			Assert.Equal(VillageLife.HopOutcome.OnTop, VillageLife.HopResult(face, Vector3.right, new Vector3(10.2f, 1.35f, 5f), 1.3f, 1.6f));
			Assert.Equal(VillageLife.HopOutcome.OnTop, VillageLife.HopResult(face, Vector3.right, new Vector3(10.1f, 1.05f, 5f), 1.3f, 1.4f));
			Assert.Equal(VillageLife.HopOutcome.FellBack, VillageLife.HopResult(face, Vector3.right, new Vector3(9f, 0f, 5f), 1.3f, 1.2f));
			Assert.Equal(VillageLife.HopOutcome.FellBack, VillageLife.HopResult(face, Vector3.right, new Vector3(10.2f, 0.9f, 5f), 1.3f, 1.2f));
			Assert.Equal(VillageLife.HopOutcome.FellBack, VillageLife.HopResult(face, Vector3.right, new Vector3(10f, 0f, 8f), 1.3f, 0.5f));
		}

		/// <summary>
		/// Checks the words each way a jump over a fence can end is logged with
		/// </summary>
		[Fact]
		public void NamesHowJumpsEnd()
		{
			Assert.Equal("got over", VillageLife.HopOutcomeName(VillageLife.HopOutcome.Over));
			Assert.Equal("ended up on top of it", VillageLife.HopOutcomeName(VillageLife.HopOutcome.OnTop));
			Assert.Equal("fell back", VillageLife.HopOutcomeName(VillageLife.HopOutcome.FellBack));
			Assert.Equal("went around it", VillageLife.HopOutcomeName(VillageLife.HopOutcome.Around));
		}

		/// <summary>
		/// Checks that a jump aimed at a spot is named by whether it came down there - landed on lower ground beside it,
		/// missed back on the floor above it, and never off the ground at all
		/// </summary>
		[Fact]
		public void NamesHowAimedJumpsEnd()
		{
			Assert.Equal("landed", VillageLife.AimedOutcomeName(true, new Vector3(3199.3f, 30.1f, -266.5f), new Vector3(3199.2f, 30f, -266.1f)));
			Assert.Equal("missed", VillageLife.AimedOutcomeName(true, new Vector3(3201.1f, 30.7f, -243.6f), new Vector3(3201.9f, 31.4f, -241.7f)));
			Assert.Equal("never left the ground", VillageLife.AimedOutcomeName(false, new Vector3(0f, 0f, 1f), Vector3.zero));
		}

		/// <summary>
		/// Checks that an archer whose own best arrows already fill its quiver takes none from the chest and keeps all
		/// its own
		/// </summary>
		[Fact]
		public void KeepsAFullQuiverOfTheBest()
		{
			List<VillageLife.ArrowStack> stacks = new List<VillageLife.ArrowStack>
			{
				new VillageLife.ArrowStack(null, 10f, false, 50),
				new VillageLife.ArrowStack(null, 20f, true, 100)
			};
			VillageLife.FillQuiver(stacks, 100);
			Assert.True(stacks[0].Own);
			Assert.Equal(100, stacks[0].Keep);
			Assert.Equal(0, stacks[1].Keep);
		}

		/// <summary>
		/// Checks that an archer takes a chest's better arrows first and puts back its own that no longer fit
		/// </summary>
		[Fact]
		public void TakesBetterArrowsAndPutsBackItsOwn()
		{
			List<VillageLife.ArrowStack> stacks = new List<VillageLife.ArrowStack>
			{
				new VillageLife.ArrowStack(null, 10f, true, 80),
				new VillageLife.ArrowStack(null, 20f, false, 50)
			};
			VillageLife.FillQuiver(stacks, 100);
			Assert.False(stacks[0].Own);
			Assert.Equal(50, stacks[0].Keep);
			Assert.True(stacks[1].Own);
			Assert.Equal(50, stacks[1].Keep);
			Assert.Equal(30, stacks[1].Stack - stacks[1].Keep);
		}

		/// <summary>
		/// Checks that of arrows as good as a chest's, the archer keeps its own and tops up from the chest
		/// </summary>
		[Fact]
		public void KeepsItsOwnOfEqualArrows()
		{
			List<VillageLife.ArrowStack> stacks = new List<VillageLife.ArrowStack>
			{
				new VillageLife.ArrowStack(null, 10f, false, 100),
				new VillageLife.ArrowStack(null, 10f, true, 60)
			};
			VillageLife.FillQuiver(stacks, 100);
			Assert.True(stacks[0].Own);
			Assert.Equal(60, stacks[0].Keep);
			Assert.Equal(40, stacks[1].Keep);
		}

		/// <summary>
		/// Checks that with fewer arrows than the quiver holds, the archer takes them all, best first
		/// </summary>
		[Fact]
		public void TakesAllWhenTheyFit()
		{
			List<VillageLife.ArrowStack> stacks = new List<VillageLife.ArrowStack>
			{
				new VillageLife.ArrowStack(null, 10f, true, 20),
				new VillageLife.ArrowStack(null, 5f, false, 30),
				new VillageLife.ArrowStack(null, 15f, false, 10)
			};
			VillageLife.FillQuiver(stacks, 100);
			Assert.Equal(15f, stacks[0].Damage);
			Assert.Equal(10f, stacks[1].Damage);
			Assert.Equal(5f, stacks[2].Damage);
			Assert.All(stacks, (VillageLife.ArrowStack arrows) => Assert.Equal(arrows.Stack, arrows.Keep));
		}

		/// <summary>
		/// Checks when a bed, chair or fire is free for a viking - unclaimed, claimed by itself, its claim run out or
		/// its holder dead, and not while another PC viking's claim lasts
		/// </summary>
		[Fact]
		public void FreesClaimsThatLapse()
		{
			ZDOID me = new ZDOID(5L, 1u);
			ZDOID other = new ZDOID(6L, 2u);
			Assert.True(VillageLife.ClaimFree(ZDOID.None, me, 100L, 50L, false));
			Assert.True(VillageLife.ClaimFree(me, me, 100L, 50L, true));
			Assert.False(VillageLife.ClaimFree(other, me, 100L, 99L, true));
			Assert.True(VillageLife.ClaimFree(other, me, 100L, 100L, true));
			Assert.True(VillageLife.ClaimFree(other, me, 100L, 101L, true));
			Assert.True(VillageLife.ClaimFree(other, me, 100L, 50L, false));
		}

		/// <summary>
		/// Checks that a work claim counts only while the job it's held for is its holder's, and a pending one only
		/// while the look that made it goes on
		/// </summary>
		[Fact]
		public void WorkClaimsLastAsLongAsTheirJob()
		{
			object repair = new object();
			object stroll = new object();
			Assert.True(VillageLife.ClaimCounts(repair, repair, false));
			Assert.False(VillageLife.ClaimCounts(repair, stroll, false));
			Assert.False(VillageLife.ClaimCounts(repair, null, true));
			Assert.True(VillageLife.ClaimCounts(null, stroll, true));
			Assert.False(VillageLife.ClaimCounts(null, stroll, false));
		}

		/// <summary>
		/// Checks that vikings spread out on either side of a line in turn, a step farther for each pair
		/// </summary>
		/// <param name="i">Which of them it is</param>
		/// <param name="expected">How far it turns, in degrees</param>
		[Theory]
		[InlineData(0, 0f)]
		[InlineData(1, -25f)]
		[InlineData(2, 25f)]
		[InlineData(3, -50f)]
		[InlineData(4, 50f)]
		[InlineData(5, -75f)]
		public void FansOutOnEitherSide(int i, float expected)
		{
			Assert.Equal(expected, VillageLife.Fan(i, 25f), 4);
		}

		/// <summary>
		/// Checks that vikings gather farther around a bonfire than any other fire, whatever its name's case
		/// </summary>
		[Fact]
		public void GathersFartherAroundABonfire()
		{
			Assert.Equal(4f, VillageLife.FireRingFor("bonfire", 0f), 4);
			Assert.Equal(5.5f, VillageLife.FireRingFor("Bonfire", 1f), 4);
			Assert.Equal(4.75f, VillageLife.FireRingFor("BONFIRE", 0.5f), 4);
			Assert.Equal(2.5f, VillageLife.FireRingFor("fire_pit", 0f), 4);
			Assert.Equal(3f, VillageLife.FireRingFor("hearth", 0.5f), 4);
			Assert.Equal(3.5f, VillageLife.FireRingFor("fire_pit", 2f), 4);
		}

		/// <summary>
		/// Checks how many vikings fit around a circle 1.75 meters apart, and always at least one
		/// </summary>
		/// <param name="radius">The circle's radius</param>
		/// <param name="expected">How many fit</param>
		[Theory]
		// A campfire's middle, 2 pi 3 / 1.75 = 10.77
		[InlineData(3f, 10)]
		// A bonfire's middle, 2 pi 4.75 / 1.75 = 17.05
		[InlineData(4.75f, 17)]
		[InlineData(0.2f, 1)]
		[InlineData(0f, 1)]
		public void FitsVikingsAroundARing(float radius, int expected)
		{
			Assert.Equal(expected, VillageLife.RingRoom(radius));
		}

		/// <summary>
		/// Checks how near an archer gets to prey before it shoots, by the bows' arrow speeds and spreads from the game
		/// - the crude bow, the finewood bow, the huntsman bow, the 60 m/s bows and the crossbows
		/// </summary>
		/// <param name="speed">How fast the arrows fly, in meters a second</param>
		/// <param name="spread">How far they stray, in degrees</param>
		/// <param name="expected">The range, in meters</param>
		[Theory]
		[InlineData(35f, 1f, 24.5f)]
		[InlineData(50f, 1f, 29.79f)]
		[InlineData(50f, 0f, 35f)]
		[InlineData(60f, 0f, 42f)]
		[InlineData(200f, 0f, 50f)]
		public void SnipeRangeFollowsTheBow(float speed, float spread, float expected)
		{
			Assert.InRange(VillageLife.SnipeRangeFor(speed, spread), expected - 0.01f, expected + 0.01f);
		}

		/// <summary>
		/// Checks that a slow or wild bow still shoots from no nearer than the least range
		/// </summary>
		[Fact]
		public void SnipeRangeHasAFloor()
		{
			Assert.Equal(15f, VillageLife.SnipeRangeFor(10f, 0f));
			Assert.Equal(15f, VillageLife.SnipeRangeFor(60f, 20f));
		}

		/// <summary>
		/// Checks that vikings charge a tough monster together once enough of them have gathered against it, whoever
		/// can shoot
		/// </summary>
		/// <param name="shooters">Whether someone near can shoot it</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ChargesOnceEnoughHaveGathered(bool shooters)
		{
			Assert.False(VillageLife.KeepsClear(3, 3, 3, shooters, true, 8, false, false, false, false));
			Assert.False(VillageLife.KeepsClear(3, 5, 6, shooters, true, 8, false, false, false, false));
			Assert.False(VillageLife.KeepsClear(3, 3, 3, shooters, false, 8, false, false, false, false));
			Assert.Equal(VillageLife.ChargeDecision, VillageLife.ToughDecision(3, 3, 3, shooters, true, 8, false, false, true, false));
		}

		/// <summary>
		/// Checks that a viking keeps clear of a tough monster while enough fellows are within call to gather against
		/// it, even with no one to shoot it, and whether or not it could be kited
		/// </summary>
		/// <param name="kitable">Whether the monster can be kited</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void KeepsClearWhileTheOthersGather(bool kitable)
		{
			Assert.True(VillageLife.KeepsClear(3, 1, 3, false, kitable, 8, false, false, false, false));
			Assert.True(VillageLife.KeepsClear(3, 2, 4, false, kitable, 8, false, false, false, false));
			Assert.Equal(VillageLife.GatherDecision, VillageLife.ToughDecision(3, 1, 3, false, kitable, 8, false, false, false, false));
		}

		/// <summary>
		/// Checks that with too few to take a tough monster on, a viking keeps clear of it while someone can shoot it,
		/// and fights it anyway otherwise
		/// </summary>
		[Fact]
		public void TooFewKiteOnlyWithShooters()
		{
			Assert.True(VillageLife.KeepsClear(4, 1, 2, true, true, 8, false, false, false, false));
			Assert.False(VillageLife.KeepsClear(4, 1, 2, false, true, 8, false, false, false, false));
		}

		/// <summary>
		/// Checks that with too few to take on a tough monster that can't be kited, a viking takes cover from it rather
		/// than keep clear while it's shot or fight it anyway
		/// </summary>
		/// <param name="shooters">Whether someone near can shoot it</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void TakesCoverFromWhatItCantKite(bool shooters)
		{
			Assert.Equal(VillageLife.CoverDecision, VillageLife.ToughDecision(4, 1, 2, shooters, false, 8, false, false, false, false));
			Assert.True(VillageLife.KeepsClear(4, 1, 2, shooters, false, 8, false, false, false, false));
		}

		/// <summary>
		/// Checks that an archer shoots a monster that shoots back, like a troll, once enough archers can, whether or not
		/// it throws vikings far - and that one with no bow, or with too few archers, still takes cover from it
		/// </summary>
		/// <param name="flings">Whether it throws vikings far</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void EnoughArchersShootATroll(bool flings)
		{
			Assert.Equal(VillageLife.VolleyDecision, VillageLife.ToughDecision(8, 6, 7, false, false, 15, false, flings, false, false, true));
			Assert.True(VillageLife.KeepsClear(VillageLife.VolleyDecision));
			Assert.Equal(VillageLife.CoverDecision, VillageLife.ToughDecision(8, 6, 7, false, false, 15, false, flings, false, false, false));
		}

		/// <summary>
		/// Checks that a viking takes cover from a tough monster that takes more vikings than its village has loaded,
		/// even one it could kite and with fellows enough within call - the 1-star zombie viking needing 48 of a village
		/// with 4 loaded
		/// </summary>
		[Fact]
		public void TakesCoverWhenTheVillageHasTooFew()
		{
			Assert.Equal(VillageLife.CoverDecision, VillageLife.ToughDecision(48, 1, 4, true, true, 4, false, false, false, false));
			Assert.Equal(VillageLife.CoverDecision, VillageLife.ToughDecision(5, 1, 6, false, true, 4, false, false, false, false));
			Assert.Equal(VillageLife.GatherDecision, VillageLife.ToughDecision(4, 1, 4, false, true, 4, false, false, false, false));
		}

		/// <summary>
		/// Checks that what the test log says a viking does about a tough monster matches whether it keeps clear - it
		/// charges or fights it anyway only when it doesn't
		/// </summary>
		/// <param name="needed">How many vikings it takes</param>
		/// <param name="gathered">How many have gathered</param>
		/// <param name="called">How many are within call</param>
		/// <param name="shooters">Whether someone near can shoot it</param>
		/// <param name="kitable">Whether the monster can be kited</param>
		/// <param name="fighters">How many of the village's PC vikings are loaded</param>
		/// <param name="charging">Whether it's already charging</param>
		/// <param name="flings">Whether the monster throws vikings far</param>
		/// <param name="holder">Whether the viking blocks its hits best of those within call</param>
		/// <param name="heldOff">Whether a fellow holds it off behind its shield</param>
		/// <param name="expected">What it's written as doing</param>
		[Theory]
		[InlineData(3, 3, 3, false, true, 8, false, false, false, false, "charges it together")]
		[InlineData(3, 5, 6, true, false, 8, false, false, false, false, "charges it together")]
		[InlineData(3, 2, 3, false, true, 8, true, false, false, false, "charges it together")]
		[InlineData(3, 1, 3, false, true, 8, false, false, false, false, "keeps clear while the rest gather")]
		[InlineData(3, 1, 3, false, true, 8, true, false, false, false, "keeps clear while the rest gather")]
		[InlineData(4, 1, 2, true, true, 8, false, false, false, false, "keeps clear while it's shot")]
		[InlineData(4, 1, 2, false, true, 8, false, false, false, false, "fights it anyway, with too few and no one to shoot it")]
		[InlineData(4, 1, 2, true, false, 8, false, false, false, false, "takes cover")]
		[InlineData(9, 1, 9, true, true, 8, false, false, false, false, "takes cover")]
		[InlineData(3, 5, 6, true, true, 8, false, true, false, false, "keeps clear while it's shot")]
		[InlineData(4, 1, 2, false, true, 8, false, true, false, false, "takes cover")]
		[InlineData(4, 1, 2, false, false, 8, false, false, true, false, "holds it off behind its shield")]
		[InlineData(48, 1, 4, true, true, 4, false, true, true, false, "holds it off behind its shield")]
		[InlineData(4, 1, 2, true, false, 8, false, true, false, true, "keeps clear while it's shot")]
		[InlineData(9, 1, 9, true, false, 8, false, false, false, true, "keeps clear while it's shot")]
		[InlineData(4, 1, 2, false, false, 8, false, true, false, true, "takes cover")]
		public void WritesWhatItDoesAboutAToughMonster(int needed, int gathered, int called, bool shooters, bool kitable, int fighters, bool charging, bool flings, bool holder, bool heldOff, string expected)
		{
			Assert.Equal(expected, VillageLife.ToughDecision(needed, gathered, called, shooters, kitable, fighters, charging, flings, holder, heldOff));
			bool fights = (expected.StartsWith("charges") || expected.StartsWith("fights"));
			Assert.Equal(!fights, VillageLife.KeepsClear(needed, gathered, called, shooters, kitable, fighters, charging, flings, holder, heldOff));
		}

		/// <summary>
		/// Checks that a viking waits on a tough monster only while it keeps clear as its fellows gather, keeps clear
		/// while it's shot or takes cover - never while it charges it, holds it off, fights it anyway, stands by a city's
		/// farm or lets it go for being too far off to take cover from
		/// </summary>
		[Fact]
		public void WaitsOnlyWhileKeepingClear()
		{
			Assert.True(VillageLife.WaitsOn(VillageLife.GatherDecision));
			Assert.True(VillageLife.WaitsOn(VillageLife.ShotDecision));
			Assert.True(VillageLife.WaitsOn(VillageLife.VolleyDecision));
			Assert.True(VillageLife.WaitsOn(VillageLife.CoverDecision));
			Assert.False(VillageLife.WaitsOn(VillageLife.ChargeDecision));
			Assert.False(VillageLife.WaitsOn(VillageLife.HoldOffDecision));
			Assert.False(VillageLife.WaitsOn(VillageLife.FightDecision));
			Assert.False(VillageLife.WaitsOn(VillageLife.FarmStandDecision));
			Assert.False(VillageLife.WaitsOn(VillageLife.AfarDecision));
		}

		/// <summary>
		/// Checks that a viking waiting on a tough monster gets somewhere against it when more of its fellows gather, the
		/// monster is hurt or goes after someone, or the viking is hurt - and nowhere while none of those happen, like
		/// against a goblin idling outside a city's walls
		/// </summary>
		/// <param name="gatheredMore">Whether more have gathered</param>
		/// <param name="weakened">Whether the monster was hurt</param>
		/// <param name="afterSomeone">Whether the monster is after someone</param>
		/// <param name="hurt">Whether the viking was hurt</param>
		/// <param name="expected">Whether it got anywhere</param>
		[Theory]
		[InlineData(false, false, false, false, false)]
		[InlineData(true, false, false, false, true)]
		[InlineData(false, true, false, false, true)]
		[InlineData(false, false, true, false, true)]
		[InlineData(false, false, false, true, true)]
		public void GetsAnywhereAgainstAToughMonster(bool gatheredMore, bool weakened, bool afterSomeone, bool hurt, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepClearHeadway(gatheredMore, weakened, afterSomeone, hurt));
		}

		/// <summary>
		/// Checks that a viking gives up waiting on a tough monster after a minute of getting nowhere against it, and not
		/// before
		/// </summary>
		[Fact]
		public void GivesUpWaitingAfterAMinute()
		{
			Assert.False(VillageLife.KeepClearGivesUp(100f, 100f));
			Assert.False(VillageLife.KeepClearGivesUp(100f, 159.9f));
			Assert.True(VillageLife.KeepClearGivesUp(100f, 160f));
			Assert.True(VillageLife.KeepClearGivesUp(100f, 2700f));
		}

		/// <summary>
		/// Checks that a viking leaves the tough monster it let go alone until its time is up, and not once the monster
		/// is after someone, nor any other monster
		/// </summary>
		[Fact]
		public void LeavesAMonsterItLetGoAlone()
		{
			Assert.True(VillageLife.LetsGoOf(true, 700f, 100f, false));
			Assert.False(VillageLife.LetsGoOf(true, 700f, 700f, false));
			Assert.False(VillageLife.LetsGoOf(true, 700f, 100f, true));
			Assert.False(VillageLife.LetsGoOf(false, 700f, 100f, false));
		}

		/// <summary>
		/// Checks that a viking takes cover only from a tough monster within 30 meters of it or after a viking, letting
		/// any other go, and that whatever else it does about a monster far off stays as it is
		/// </summary>
		/// <param name="decision">What it would do (see ToughDecision)</param>
		/// <param name="distance">How far off the monster is, in meters</param>
		/// <param name="afterViking">Whether the monster is after a viking</param>
		/// <param name="expected">What it does</param>
		[Theory]
		[InlineData(VillageLife.CoverDecision, 5f, false, VillageLife.CoverDecision)]
		[InlineData(VillageLife.CoverDecision, 30f, false, VillageLife.CoverDecision)]
		[InlineData(VillageLife.CoverDecision, 31f, false, VillageLife.AfarDecision)]
		[InlineData(VillageLife.CoverDecision, 194f, false, VillageLife.AfarDecision)]
		[InlineData(VillageLife.CoverDecision, 194f, true, VillageLife.CoverDecision)]
		[InlineData(VillageLife.GatherDecision, 194f, false, VillageLife.GatherDecision)]
		[InlineData(VillageLife.ShotDecision, 194f, false, VillageLife.ShotDecision)]
		[InlineData(VillageLife.ChargeDecision, 194f, false, VillageLife.ChargeDecision)]
		[InlineData(VillageLife.HoldOffDecision, 194f, false, VillageLife.HoldOffDecision)]
		[InlineData(VillageLife.FightDecision, 194f, false, VillageLife.FightDecision)]
		public void TakesCoverOnlyFromAMonsterNearOrAfterAViking(string decision, float distance, bool afterViking, string expected)
		{
			Assert.Equal(expected, VillageLife.CoverByDistance(decision, distance, afterViking));
			Assert.Equal(distance <= 30f || afterViking, VillageLife.TakesCoverAt(distance, afterViking));
		}

		/// <summary>
		/// Checks that a viking's stillness counts from whichever came last - standing where it is, resting or working
		/// there - so a lookout who stood at its post for 1000 seconds before an alarm called it off isn't stuck
		/// </summary>
		/// <param name="stillSince">Since when it has stood where it is, in seconds</param>
		/// <param name="restedAt">When it last rested, in seconds</param>
		/// <param name="workedAt">When it last worked where it stands, in seconds, or -1 when it hasn't</param>
		/// <param name="expected">How long it has stood still, in seconds</param>
		[Theory]
		[InlineData(0f, 0f, 1000f, 7f)]
		[InlineData(0f, 0f, -1f, 1007f)]
		[InlineData(0f, 900f, 500f, 107f)]
		[InlineData(950f, 0f, 900f, 57f)]
		public void StandsStillSinceItLastStoodRestedOrWorked(float stillSince, float restedAt, float workedAt, float expected)
		{
			Assert.Equal(expected, VillageLife.StillFor(1007f, stillSince, restedAt, workedAt));
		}

		/// <summary>
		/// Checks that a viking's tries at walking without getting anywhere add up only while it walks, and start over
		/// with each piece of work it does
		/// </summary>
		/// <param name="walked">Whether it tried to walk this update</param>
		/// <param name="worked">Whether it did a piece of work since the last one</param>
		/// <param name="expected">How long it has tried, in seconds</param>
		[Theory]
		[InlineData(true, false, 29.5f)]
		[InlineData(false, false, 29f)]
		[InlineData(true, true, 0f)]
		[InlineData(false, true, 0f)]
		public void WalkingStillStartsOverWithWork(bool walked, bool worked, float expected)
		{
			Assert.Equal(expected, VillageLife.CountWalkingStill(29f, 0.5f, walked, worked));
		}

		/// <summary>
		/// Checks that a Baker who steps between the ovens and the food preparation table for ten minutes, working every
		/// few seconds, never counts as held up, while one who walks as long with no work done does
		/// </summary>
		[Fact]
		public void BakerAtWorkIsntHeldUp()
		{
			float working = 0f;
			float stuck = 0f;
			float longest = 0f;
			for (int second = 1; second <= 600; second++)
			{
				working = VillageLife.CountWalkingStill(working, 1f, true, second % 5 == 0);
				stuck = VillageLife.CountWalkingStill(stuck, 1f, true, false);
				longest = Mathf.Max(longest, working);
			}
			Assert.Equal(4f, longest);
			Assert.Equal(600f, stuck);
		}

		/// <summary>
		/// Checks that the viking best able to block a tough monster's hits holds it off behind its shield, even one that
		/// outruns it, throws vikings far or takes more than the village has, rather than keep clear or take cover - but
		/// a group strong enough to charge one that doesn't throw them still charges
		/// </summary>
		/// <param name="kitable">Whether the monster can be kited</param>
		/// <param name="flings">Whether it throws vikings far</param>
		[Theory]
		[InlineData(true, false)]
		[InlineData(false, false)]
		[InlineData(true, true)]
		[InlineData(false, true)]
		public void TheBestBlockerHoldsItOff(bool kitable, bool flings)
		{
			Assert.Equal(VillageLife.HoldOffDecision, VillageLife.ToughDecision(4, 1, 2, true, kitable, 8, false, flings, true, false));
			Assert.Equal(VillageLife.HoldOffDecision, VillageLife.ToughDecision(48, 1, 2, false, kitable, 4, false, flings, true, false));
			Assert.True(VillageLife.KeepsClear(4, 1, 2, true, kitable, 8, false, flings, true, false));
			string strong = VillageLife.ToughDecision(3, 4, 4, true, kitable, 8, false, flings, true, false);
			Assert.Equal((flings ? VillageLife.HoldOffDecision : VillageLife.ChargeDecision), strong);
		}

		/// <summary>
		/// Checks that a fellow holds a tough monster off rather than the viking only when it can take more of its blocked
		/// hits, or as many with the lower instance ID, and never when it can't block them at all
		/// </summary>
		[Fact]
		public void TheFellowWhoBlocksBestHoldsItOff()
		{
			Assert.True(VillageLife.BlocksBetter(8f, 5, 6f, 3));
			Assert.False(VillageLife.BlocksBetter(6f, 5, 8f, 3));
			Assert.True(VillageLife.BlocksBetter(6f, 3, 6f, 5));
			Assert.False(VillageLife.BlocksBetter(6f, 5, 6f, 3));
			Assert.True(VillageLife.BlocksBetter(6f, 5, 0f, 3));
			Assert.False(VillageLife.BlocksBetter(0f, 3, 0f, 5));
		}

		/// <summary>
		/// Checks that a flyer goes at its fast flight and anything else at its run - a deathsquito, which runs at 5,
		/// flies at 10
		/// </summary>
		[Fact]
		public void FlyersGoAtTheirFlight()
		{
			Assert.Equal(10f, VillageLife.TopSpeed(true, 5f, 10f));
			Assert.Equal(7f, VillageLife.TopSpeed(false, 7f, 12f));
			Assert.True(VillageLife.Outruns(VillageLife.TopSpeed(true, 5f, 10f), 5f));
		}

		/// <summary>
		/// Checks that a monster that throws vikings far isn't charged while it isn't weak, however many have gathered or
		/// are charging already - it's kept clear of while it's shot when it can be kited and someone can shoot it, and
		/// taken cover from otherwise, rather than fought anyway
		/// </summary>
		/// <param name="shooters">Whether someone near can shoot it</param>
		/// <param name="kitable">Whether it can be kited</param>
		/// <param name="expected">What the vikings do</param>
		[Theory]
		[InlineData(true, true, "keeps clear while it's shot")]
		[InlineData(false, true, "takes cover")]
		[InlineData(true, false, "takes cover")]
		[InlineData(false, false, "takes cover")]
		public void DoesntChargeAStrongFlinger(bool shooters, bool kitable, string expected)
		{
			Assert.Equal(expected, VillageLife.ToughDecision(3, 8, 8, shooters, kitable, 8, true, true, false, false));
			Assert.Equal(expected, VillageLife.ToughDecision(1, 1, 1, shooters, kitable, 8, false, true, false, false));
			Assert.True(VillageLife.KeepsClear(3, 8, 8, shooters, kitable, 8, true, true, false, false));
		}

		/// <summary>
		/// Checks that a viking counts as someone to shoot a tough monster only with a bow, within 30 meters of it or sent
		/// after it to clear its city's way, from however far off, and with its shot at it not blocked with nowhere to
		/// shoot it from - one that hasn't weighed a shot yet counting
		/// </summary>
		/// <param name="hasBow">Whether it has a bow</param>
		/// <param name="distance">How far it is from the monster, in meters</param>
		/// <param name="blocked">Whether its shot is blocked with nowhere to shoot from</param>
		/// <param name="clearing">Whether it was sent after the monster to clear its city's way</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData(true, 10f, false, false, true)]
		[InlineData(true, 30f, false, false, true)]
		[InlineData(true, 30.1f, false, false, false)]
		[InlineData(true, 100f, false, false, false)]
		[InlineData(true, 10f, true, false, false)]
		[InlineData(false, 10f, false, false, false)]
		[InlineData(true, 180f, false, true, true)]
		[InlineData(false, 180f, false, true, false)]
		[InlineData(false, 10f, false, true, false)]
		[InlineData(true, 180f, true, true, false)]
		public void CountsAShooterOnlyWithAShot(bool hasBow, float distance, bool blocked, bool clearing, bool expected)
		{
			Assert.Equal(expected, VillageLife.CountsAsShooter(hasBow, distance, blocked, clearing));
		}

		/// <summary>
		/// Checks that a viking turns on a monster coming at it or hurting it only when it's more than 3 meters nearer
		/// than the enemy it's after - a lox 4 meters off over one 18 meters off down in a moat, but not one about as
		/// far as its enemy, nor one farther
		/// </summary>
		/// <param name="attackerDistance">How far the monster is, in meters</param>
		/// <param name="targetDistance">How far its enemy is, in meters</param>
		/// <param name="expected">Whether it turns on the monster</param>
		[Theory]
		[InlineData(4f, 18f, true)]
		[InlineData(14.9f, 18f, true)]
		[InlineData(15f, 18f, false)]
		[InlineData(18f, 18f, false)]
		[InlineData(20f, 18f, false)]
		public void TurnsOnANearerAttacker(float attackerDistance, float targetDistance, bool expected)
		{
			Assert.Equal(expected, VillageLife.SwitchesTo(attackerDistance, targetDistance));
		}

		/// <summary>
		/// Checks that a viking charges once enough have gathered, and once charging keeps on while it's no more than one
		/// short - with 6 needed, 5 gathered doesn't start it but keeps it going, and 4 stops it
		/// </summary>
		/// <param name="gathered">How many have gathered</param>
		/// <param name="charging">Whether it's already charging</param>
		/// <param name="expected">Whether it charges</param>
		[Theory]
		[InlineData(6, false, true)]
		[InlineData(7, false, true)]
		[InlineData(5, false, false)]
		[InlineData(6, true, true)]
		[InlineData(5, true, true)]
		[InlineData(4, true, false)]
		public void KeepsChargingWhileOneShort(int gathered, bool charging, bool expected)
		{
			Assert.Equal(expected, VillageLife.Charges(6, gathered, charging));
		}

		/// <summary>
		/// Checks that a viking counts as gathered against a tough monster only near it and after it, or near it with
		/// its life run on another client, where what it's after isn't known
		/// </summary>
		/// <param name="near">Whether it's near the monster</param>
		/// <param name="after">Whether it's known to be after it</param>
		/// <param name="elsewhere">Whether its life runs on another client</param>
		/// <param name="expected">Whether it counts</param>
		[Theory]
		[InlineData(true, true, false, true)]
		[InlineData(true, false, false, false)]
		[InlineData(true, false, true, true)]
		[InlineData(false, true, false, false)]
		[InlineData(false, false, true, false)]
		public void GatheredOnlyAfterTheSameMonster(bool near, bool after, bool elsewhere, bool expected)
		{
			Assert.Equal(expected, VillageLife.CountsAsGathered(near, after, elsewhere));
		}

		/// <summary>
		/// Checks the Mountains-65 run's fight with a 1-star wolf that took 3 - Disa and Osk keep clear of it while
		/// Eldrid, near it, isn't after it, and charge once Eldrid is
		/// </summary>
		/// <param name="eldridAfter">Whether Eldrid is after the wolf</param>
		/// <param name="expected">What Disa does</param>
		[Theory]
		[InlineData(false, VillageLife.GatherDecision)]
		[InlineData(true, VillageLife.ChargeDecision)]
		public void WaitsForAFellowNotAfterTheMonster(bool eldridAfter, string expected)
		{
			int gathered = 2 + (VillageLife.CountsAsGathered(true, eldridAfter, false) ? 1 : 0);
			Assert.Equal(expected, VillageLife.ToughDecision(3, gathered, 3, false, true, 13, false, false, false, false));
		}

		/// <summary>
		/// Checks that a group pools what each of them brings against a tough monster, going by the harmonic mean of
		/// their counts rounded up - Fridgerd's 6 with 7, 10 and 9 takes 8, a group all counting on 6 takes 6, and a
		/// fellow that hasn't weighed it up leaves the count as it is
		/// </summary>
		[Fact]
		public void GroupPoolsWhatEachBrings()
		{
			Assert.Equal(8, VillageLife.GroupNeeded(6, new List<int> { 7, 10, 9 }, 45));
			Assert.Equal(6, VillageLife.GroupNeeded(6, new List<int> { 6, 6 }, 45));
			Assert.Equal(6, VillageLife.GroupNeeded(6, new List<int> { 0, 5 }, 45));
			Assert.Equal(6, VillageLife.GroupNeeded(6, new List<int>(), 45));
		}

		/// <summary>
		/// Checks that a fellow counting on more vikings like itself than the village has loaded is left out of the
		/// group's count, and that a viking that does takes its own count, so it takes cover itself
		/// </summary>
		[Fact]
		public void TooWeakLeftOutOfTheGroup()
		{
			Assert.True(VillageLife.TooWeakToCount(46, 45));
			Assert.False(VillageLife.TooWeakToCount(45, 45));
			Assert.False(VillageLife.TooWeakToCount(0, 45));
			Assert.Equal(12, VillageLife.GroupNeeded(12, new List<int> { 12, 222 }, 45));
			Assert.Equal(222, VillageLife.GroupNeeded(222, new List<int> { 12, 12 }, 45));
		}

		/// <summary>
		/// Checks the Plains-22 run's fight with a 1-star zombie viking in its city: Hrafnhild's 11 among 29 fellows, 7 of
		/// them too weak to count, one of those Embla's 222 - the group takes 22, which the 25 left gathered reach
		/// </summary>
		[Fact]
		public void StarvedFellowDoesntHoldTheCityBack()
		{
			List<int> fellows = new List<int> { 23, 19, 23, 23, 24, 42, 33, 12, 12, 45, 13, 17, 76, 21, 38, 39, 44, 32, 59, 26, 29, 84, 97, 222, 23, 89, 33, 13, 73 };
			int needed = VillageLife.GroupNeeded(11, fellows, 45);
			Assert.Equal(22, needed);
			Assert.True(VillageLife.Charges(needed, 25, false));
		}

		/// <summary>
		/// Checks that only a monster that neither shoots nor outruns the viking can be kited
		/// </summary>
		/// <param name="shoots">Whether it shoots or throws</param>
		/// <param name="faster">Whether it outruns the viking</param>
		/// <param name="expected">Whether it can be kited</param>
		[Theory]
		[InlineData(false, false, true)]
		[InlineData(true, false, false)]
		[InlineData(false, true, false)]
		[InlineData(true, true, false)]
		public void KitesOnlyWhatItCanKeepAwayFrom(bool shoots, bool faster, bool expected)
		{
			Assert.Equal(expected, VillageLife.Kitable(shoots, faster));
		}

		/// <summary>
		/// Checks that a viking backing away tries the turn it's taking first, then straight away, then the side it turned
		/// to last, or the right when it hasn't turned, then the other side - each once
		/// </summary>
		[Fact]
		public void TriesTheWaysBackInOrder()
		{
			float[] turns = new float[4];
			Assert.Equal(3, VillageLife.KiteTurns(0f, 70f, turns));
			Assert.Equal(new[] { 0f, 70f, -70f }, turns[0..3]);
			Assert.Equal(3, VillageLife.KiteTurns(-70f, 70f, turns));
			Assert.Equal(new[] { -70f, 0f, 70f }, turns[0..3]);
			Assert.Equal(3, VillageLife.KiteTurns(70f, 70f, turns));
			Assert.Equal(new[] { 70f, 0f, -70f }, turns[0..3]);
		}

		/// <summary>
		/// Checks that a monster outruns a viking only when it's more than a little faster - a night zombie viking at 7
		/// or a troll at 6 outruns a viking at 5, a stone golem at 4 or a brute at 5 doesn't
		/// </summary>
		/// <param name="monsterSpeed">The monster's run speed</param>
		/// <param name="vikingSpeed">The viking's run speed</param>
		/// <param name="expected">Whether it outruns the viking</param>
		[Theory]
		[InlineData(7f, 5f, true)]
		[InlineData(6f, 5f, true)]
		[InlineData(4f, 5f, false)]
		[InlineData(5f, 5f, false)]
		[InlineData(5.2f, 5f, false)]
		[InlineData(6f, 5.8f, false)]
		public void OutrunsOnlyWhenFaster(float monsterSpeed, float vikingSpeed, bool expected)
		{
			Assert.Equal(expected, VillageLife.Outruns(monsterSpeed, vikingSpeed));
		}

		/// <summary>
		/// Checks that a viking kites a poison blob only when it doesn't resist poison and someone can shoot the blob
		/// </summary>
		[Fact]
		public void KitesPoisonBlobsWithoutResistance()
		{
			Assert.True(VillageLife.KitesBlob(true, true, HitData.DamageModifier.Normal, true));
			Assert.True(VillageLife.KitesBlob(true, true, HitData.DamageModifier.Weak, true));
			Assert.False(VillageLife.KitesBlob(true, true, HitData.DamageModifier.Normal, false));
			Assert.False(VillageLife.KitesBlob(true, true, HitData.DamageModifier.Resistant, true));
			Assert.False(VillageLife.KitesBlob(true, false, HitData.DamageModifier.Normal, true));
			Assert.False(VillageLife.KitesBlob(false, true, HitData.DamageModifier.Normal, true));
		}

		/// <summary>
		/// Checks which poison damage modifiers count as resisting poison
		/// </summary>
		/// <param name="poison">The modifier</param>
		/// <param name="expected">Whether it resists</param>
		[Theory]
		[InlineData(HitData.DamageModifier.Normal, false)]
		[InlineData(HitData.DamageModifier.Weak, false)]
		[InlineData(HitData.DamageModifier.VeryWeak, false)]
		[InlineData(HitData.DamageModifier.SlightlyWeak, false)]
		[InlineData(HitData.DamageModifier.SlightlyResistant, true)]
		[InlineData(HitData.DamageModifier.Resistant, true)]
		[InlineData(HitData.DamageModifier.VeryResistant, true)]
		[InlineData(HitData.DamageModifier.Immune, true)]
		[InlineData(HitData.DamageModifier.Ignore, true)]
		public void ResistsPoison(HitData.DamageModifier poison, bool expected)
		{
			Assert.Equal(expected, VillageLife.ResistsPoison(poison));
		}

		/// <summary>
		/// Checks that the game's blobs are told apart by their prefab names
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <param name="expected">Whether it's a blob</param>
		[Theory]
		[InlineData("Blob", true)]
		[InlineData("BlobElite", true)]
		[InlineData("BlobTar", true)]
		[InlineData("Draugr", false)]
		[InlineData("blob", false)]
		[InlineData(null, false)]
		public void TellsBlobs(string prefab, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsBlob(prefab));
		}

		/// <summary>
		/// Checks that a hunter swings around its prey only as far as it takes to come at its back - none when it's
		/// already behind it, just enough when that's within reach either way, and none when the prey faces it, rather
		/// than circling all the way around
		/// </summary>
		[Theory]
		[InlineData(0f, 0f)]
		[InlineData(20f, 0f)]
		[InlineData(-30f, 0f)]
		[InlineData(50f, 20f)]
		[InlineData(-50f, -20f)]
		[InlineData(90f, 60f)]
		[InlineData(-90f, -60f)]
		[InlineData(120f, 0f)]
		[InlineData(180f, 0f)]
		[InlineData(-150f, 0f)]
		public void StalksFromBehindWithoutCircling(float around, float expected)
		{
			Assert.Equal(expected, VillageLife.StalkSwing(around), 4);
		}

		/// <summary>
		/// Checks that a hunter never swings far around its prey, whichever way it faces
		/// </summary>
		[Fact]
		public void NeverSwingsFarAround()
		{
			for (float around = -180f; around <= 180f; around += 5f)
			{
				Assert.InRange(Mathf.Abs(VillageLife.StalkSwing(around)), 0f, 60f);
			}
		}

		/// <summary>
		/// Checks that a viking archer counts an enemy archer a little nearer than it is, and every other enemy at its
		/// distance
		/// </summary>
		/// <param name="distance">How far the enemy is</param>
		/// <param name="preferred">Whether it's an enemy archer and the viking an archer</param>
		/// <param name="expected">The distance it counts as</param>
		[Theory]
		[InlineData(10f, false, 10f)]
		[InlineData(10f, true, 8f)]
		[InlineData(0f, true, 0f)]
		public void ArcherCountsEnemyArchersNearer(float distance, bool preferred, float expected)
		{
			Assert.Equal(expected, VillageLife.TargetDistance(distance, preferred), 4);
		}

		/// <summary>
		/// Checks that the preference is slight - an enemy archer a little farther off is picked over a nearer enemy,
		/// but not one much farther off
		/// </summary>
		[Fact]
		public void PrefersEnemyArchersOnlySlightly()
		{
			Assert.True(VillageLife.TargetDistance(11f, true) < VillageLife.TargetDistance(10f, false));
			Assert.False(VillageLife.TargetDistance(15f, true) < VillageLife.TargetDistance(10f, false));
		}

		/// <summary>
		/// Checks that a viking stopping as near the spot it stands at as it walks to has a piece on the ground at its
		/// feet within its hammer's reach - whether the spot is near the piece or, as when a sitting log's own ground
		/// can't be stood on, 2.5m off
		/// </summary>
		/// <param name="offset">How far the spot is from the piece, seen from above, in meters</param>
		[Theory]
		[InlineData(0f)]
		[InlineData(0.5f)]
		[InlineData(1.5f)]
		[InlineData(2f)]
		[InlineData(2.5f)]
		public void StoppingAtTheStandReachKeepsThePieceInReach(float offset)
		{
			// The farthest it can stop from the piece is the spot's offset plus how near it walks to the spot
			float across = offset + VillageLife.StandReach(offset);
			float eyeHeight = 1.6f;
			Assert.True(VillageLife.WithinHammerReach(Mathf.Sqrt(across * across + eyeHeight * eyeHeight)));
		}

		/// <summary>
		/// Checks who of two vikings holding each other up steps aside - never one crossing a doorway when the other
		/// isn't, then the one leaving its room, as one done at a chest walks out past the next coming in, then the one
		/// with the lower instance ID
		/// </summary>
		/// <param name="firstCrossing">Whether the first is crossing a doorway</param>
		/// <param name="firstLeaving">Whether the first is leaving its room</param>
		/// <param name="firstId">The first's instance ID</param>
		/// <param name="secondCrossing">Whether the second is crossing a doorway</param>
		/// <param name="secondLeaving">Whether the second is leaving its room</param>
		/// <param name="secondId">The second's instance ID</param>
		/// <param name="expected">Whether the first steps aside</param>
		[Theory]
		[InlineData(true, false, 1, false, false, 2, false)]
		[InlineData(false, true, 1, true, false, 2, true)]
		[InlineData(false, true, 2, false, false, 1, true)]
		[InlineData(false, false, 1, false, true, 2, false)]
		[InlineData(true, true, 2, true, false, 1, true)]
		[InlineData(false, false, 1, false, false, 2, true)]
		[InlineData(false, false, 2, false, false, 1, false)]
		[InlineData(true, true, 1, true, true, 2, true)]
		public void OneOfTwoHeldUpHeadOnStepsAside(bool firstCrossing, bool firstLeaving, int firstId, bool secondCrossing, bool secondLeaving, int secondId, bool expected)
		{
			Assert.Equal(expected, VillageLife.FirstGivesWay(firstCrossing, firstLeaving, firstId, secondCrossing, secondLeaving, secondId));
		}

		/// <summary>
		/// Checks that asked from either side, exactly one of two vikings holding each other up steps aside, whatever
		/// each is doing, so they never both step aside or both stand their ground
		/// </summary>
		[Fact]
		public void ExactlyOneOfTwoHeldUpHeadOnStepsAside()
		{
			bool[] flags = { false, true };
			foreach (bool firstCrossing in flags)
			{
				foreach (bool firstLeaving in flags)
				{
					foreach (bool secondCrossing in flags)
					{
						foreach (bool secondLeaving in flags)
						{
							bool first = VillageLife.FirstGivesWay(firstCrossing, firstLeaving, -40, secondCrossing, secondLeaving, 72);
							bool second = VillageLife.FirstGivesWay(secondCrossing, secondLeaving, 72, firstCrossing, firstLeaving, -40);
							Assert.NotEqual(first, second);
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that a point counts as in a viking's way ahead of it within 2.5m and 1.2m to either side, and not
		/// behind it, past that reach or off to the side - as with a viking walking into a room and one walking out
		/// </summary>
		/// <param name="x">The point's offset across the viking's way, in meters</param>
		/// <param name="z">The point's offset along it, in meters</param>
		/// <param name="expected">Whether it's in the way</param>
		[Theory]
		[InlineData(0f, 0.5f, true)]
		[InlineData(1.1f, 2.5f, true)]
		[InlineData(-1f, 1f, true)]
		[InlineData(0f, -0.3f, false)]
		[InlineData(0f, 2.6f, false)]
		[InlineData(1.3f, 1f, false)]
		public void TellsWhoStandsInTheWayAhead(float x, float z, bool expected)
		{
			Vector3 from = new Vector3(10f, 42f, 20f);
			Assert.Equal(expected, VillageLife.InWayAhead(from, new Vector3(0f, 0f, 1f), from + new Vector3(x, 0.3f, z)));
		}

		/// <summary>
		/// Checks that a spot on the piece's own ground is walked to within the usual reach, and one far from the piece
		/// is walked right up to
		/// </summary>
		[Fact]
		public void StandReachShrinksAsTheSpotMovesOff()
		{
			Assert.Equal(2.5f, VillageLife.StandReach(0f));
			Assert.Equal(1.5f, VillageLife.StandReach(1f));
			Assert.Equal(1f, VillageLife.StandReach(2f));
		}

		/// <summary>
		/// Checks that a viking walking to hammer work gets somewhere on its first look at how far it is and each time it's
		/// 2m nearer the spot than it has been, but not for a step nearer or a step back, like when it paces short of a
		/// spot it can't reach
		/// </summary>
		/// <param name="nearest">The nearest it had been to the spot</param>
		/// <param name="toStand">How far it is from the spot now</param>
		/// <param name="expected">Whether it got somewhere</param>
		[Theory]
		[InlineData(float.MaxValue, 190f, true)]
		[InlineData(190f, 188f, true)]
		[InlineData(190f, 120f, true)]
		[InlineData(190f, 188.5f, false)]
		[InlineData(190f, 195f, false)]
		[InlineData(3f, 1f, true)]
		[InlineData(3f, 2f, false)]
		public void HammerWorkHeadwayCountsGettingNearer(float nearest, float toStand, bool expected)
		{
			Assert.Equal(expected, VillageLife.HammerHeadway(nearest, toStand));
		}

		/// <summary>
		/// Checks that food counts as scarce with less than a food for each viking, so the village sends vikings out for
		/// more, that a village with no vikings loaded counts as one, and that food never counts as scarce while the
		/// village is still loading
		/// </summary>
		[Theory]
		[InlineData(7, 8, true, true)]
		[InlineData(8, 8, true, false)]
		[InlineData(20, 8, true, false)]
		[InlineData(0, 0, true, true)]
		[InlineData(1, 0, true, false)]
		[InlineData(7, 8, false, false)]
		[InlineData(0, 8, false, false)]
		public void FoodScarceBelowOneEach(int food, int vikings, bool settled, bool expected)
		{
			Assert.Equal(expected, VillageLife.FoodScarceFor(food, vikings, settled));
		}

		/// <summary>
		/// Checks that there's food enough to go around with three foods for every viking, and not with fewer, and that a
		/// village with no vikings loaded still needs three
		/// </summary>
		[Theory]
		[InlineData(18, 6, true)]
		[InlineData(30, 6, true)]
		[InlineData(17, 6, false)]
		[InlineData(0, 6, false)]
		[InlineData(3, 0, true)]
		[InlineData(2, 0, false)]
		public void FoodEnoughForThreeEach(int food, int vikings, bool expected)
		{
			Assert.Equal(expected, VillageLife.FoodEnough(food, vikings));
		}

		/// <summary>
		/// Checks that a viking finding no food counts each free place once, a place freed later as one more, a place it
		/// found food for as none, and a place filled and freed again as another
		/// </summary>
		[Fact]
		public void MealsGoneWithoutCountEachFreePlaceOnce()
		{
			int noted = 0;
			Assert.Equal(0, VillageLife.MealsGoneWithout(0, false, ref noted));
			Assert.Equal(1, VillageLife.MealsGoneWithout(1, false, ref noted));
			Assert.Equal(0, VillageLife.MealsGoneWithout(1, false, ref noted));
			Assert.Equal(1, VillageLife.MealsGoneWithout(2, false, ref noted));
			Assert.Equal(2, noted);
			Assert.Equal(0, VillageLife.MealsGoneWithout(3, true, ref noted));
			Assert.Equal(2, noted);
			Assert.Equal(0, VillageLife.MealsGoneWithout(1, false, ref noted));
			Assert.Equal(1, noted);
			Assert.Equal(1, VillageLife.MealsGoneWithout(2, false, ref noted));
			Assert.Equal(0, VillageLife.MealsGoneWithout(0, true, ref noted));
			Assert.Equal(0, noted);
			Assert.Equal(3, VillageLife.MealsGoneWithout(3, false, ref noted));
		}

		/// <summary>
		/// Checks that a viking keeping its foods up looks through the chests again at once after finding a chest to eat
		/// from, and 15 seconds later after finding nothing
		/// </summary>
		/// <param name="found">Whether the look found a chest</param>
		/// <param name="expected">When it next looks</param>
		[Theory]
		[InlineData(true, 100f)]
		[InlineData(false, 115f)]
		public void TopUpLooksAgainLaterAfterFindingNothing(bool found, float expected)
		{
			Assert.Equal(expected, VillageLife.NextTopUpLook(found, 100f));
		}

		/// <summary>
		/// Checks that the food the vikings may eat leaves out what the fields hold back of each kind, counting the rest
		/// of a kind the chests hold more of, and nothing of a kind they hold less of
		/// </summary>
		[Fact]
		public void FoodLeavesOutWhatTheFieldsHoldBack()
		{
			Dictionary<string, int> stored = new Dictionary<string, int> { { "Carrot", 12 }, { "Turnip", 3 }, { "CookedMeat", 20 } };
			Dictionary<string, int> held = new Dictionary<string, int> { { "Carrot", 10 }, { "Turnip", 8 } };
			Assert.Equal(22, VillageLife.FoodBeyondHeld(stored, held));
		}

		/// <summary>
		/// Checks that with nothing held back for the fields all the food counts
		/// </summary>
		[Fact]
		public void FoodCountsWholeWithNothingHeldBack()
		{
			Dictionary<string, int> stored = new Dictionary<string, int> { { "Carrot", 12 }, { "CookedMeat", 20 } };
			Assert.Equal(32, VillageLife.FoodBeyondHeld(stored, new Dictionary<string, int>()));
		}

		/// <summary>
		/// Checks that the snapshot's food line shows how far short of three foods each the chests are, and says when no
		/// viking is loaded to look for wild prey
		/// </summary>
		[Fact]
		public void FoodLineShowsHowShortTheChestsAre()
		{
			Assert.Equal("Food: 14 in the chests for 7 vikings loaded, low, 7 short of 21, 0 raw, 1 livestock, no wild prey that drops food near", VillageLife.DescribeFoodFor(14, 0, 7, 0, 1, false, true, 0f));
			Assert.Equal("Food: 30 in the chests for 6 vikings loaded, enough, 4 raw, 0 livestock, wild prey that drops food near", VillageLife.DescribeFoodFor(30, 0, 6, 4, 0, true, true, 0f));
			Assert.Equal("Food: 0 in the chests for 0 vikings loaded, low, 3 short of 3, 0 raw, 2 livestock, no viking loaded to look for wild prey", VillageLife.DescribeFoodFor(0, 0, 0, 0, 2, null, true, 0f));
		}

		/// <summary>
		/// Checks that the snapshot's food line says how long the chests have been short since the village's last quest
		/// for food, once they have been
		/// </summary>
		[Fact]
		public void FoodLineShowsHowLongTheChestsWereShort()
		{
			Assert.Equal("Food: 28 in the chests for 10 vikings loaded, low, 2 short of 30, 0 raw, 0 livestock, wild prey that drops food near, short for 12m 5s in all since its last quest for food", VillageLife.DescribeFoodFor(28, 0, 10, 0, 0, true, true, 725f));
		}

		/// <summary>
		/// Checks that the time between two counts of a village's food counts toward its chests being short, and that
		/// nothing counts with no count before, a time going backward or a gap longer than counts are ever apart
		/// </summary>
		[Fact]
		public void FoodShortCountsOnlyTheTimeBetweenCounts()
		{
			long second = System.TimeSpan.TicksPerSecond;
			Assert.Equal(10f, VillageLife.CountedSeconds(1000L * second, 1010L * second, 30f), 3);
			Assert.Equal(30f, VillageLife.CountedSeconds(1000L * second, 1030L * second, 30f), 3);
			Assert.Equal(0f, VillageLife.CountedSeconds(1000L * second, 1031L * second, 30f));
			Assert.Equal(0f, VillageLife.CountedSeconds(0L, 1010L * second, 30f));
			Assert.Equal(0f, VillageLife.CountedSeconds(1010L * second, 1000L * second, 30f));
		}

		/// <summary>
		/// Checks that the time the chests are short of food adds up while they're short, is kept while they've been
		/// stocked for less than a day, and is forgotten once they've stayed stocked a whole day
		/// </summary>
		[Theory]
		[InlineData(100f, 10f, true, 0f, 110f)]
		[InlineData(100f, 10f, true, 5000f, 110f)]
		[InlineData(100f, 10f, false, 1799f, 100f)]
		[InlineData(100f, 10f, false, 1800f, 0f)]
		[InlineData(0f, 0f, true, 0f, 0f)]
		public void FoodShortTimeAddsUpUntilStockedADay(float had, float elapsed, bool low, float stockedFor, float expected)
		{
			Assert.Equal(expected, VillageLife.FoodShortTimeAfter(had, elapsed, low, stockedFor, 1800f), 3);
		}

		/// <summary>
		/// Checks that chests short of food for half a day in all are short long enough to go on a quest for food, and
		/// not before
		/// </summary>
		[Theory]
		[InlineData(899f, false)]
		[InlineData(900f, true)]
		[InlineData(1500f, true)]
		[InlineData(0f, false)]
		public void FoodShortLongAfterHalfADay(float shortSeconds, bool expected)
		{
			Assert.Equal(expected, VillageLife.FoodShortLongFor(shortSeconds, 1800f));
		}

		/// <summary>
		/// Checks that a village's food runs down below six foods for each viking, raw food counted too, and never while
		/// it's still loading
		/// </summary>
		[Theory]
		[InlineData(59, 0, 10, true, true)]
		[InlineData(60, 0, 10, true, false)]
		[InlineData(20, 39, 10, true, true)]
		[InlineData(20, 40, 10, true, false)]
		[InlineData(0, 0, 10, false, false)]
		public void FoodRunsDownBelowSixEach(int food, int raw, int vikings, bool settled, bool expected)
		{
			Assert.Equal(expected, VillageLife.RunsDownFor(food, raw, vikings, settled));
		}

		/// <summary>
		/// Checks that wild prey counts as gone once none has been near for a game hour, 75 seconds of a 30 minute day
		/// </summary>
		[Theory]
		[InlineData(0, false)]
		[InlineData(74, false)]
		[InlineData(76, true)]
		[InlineData(1800, true)]
		public void PreyIsGoneAfterAGameHour(int seconds, bool expected)
		{
			long second = System.TimeSpan.TicksPerSecond;
			Assert.Equal(expected, VillageLife.PreyGoneFor(1000L * second, (1000L + seconds) * second, 1800L * second));
		}

		/// <summary>
		/// Checks that the snapshot's food line says how much food was left out in chests out of reach, and counts the
		/// village as short of food without it
		/// </summary>
		[Fact]
		public void FoodLineShowsFoodOutOfReach()
		{
			Assert.Equal("Food: 0 in the chests (10 more left out, in chests a viking couldn't get to lately) for 1 vikings loaded, low, 3 short of 3, 0 raw, 1 livestock, no wild prey that drops food near", VillageLife.DescribeFoodFor(0, 10, 1, 0, 1, false, true, 0f));
		}

		/// <summary>
		/// Checks that the snapshot's food line says food short while the village is still loading counts as enough, and
		/// that food enough reads the same either way
		/// </summary>
		[Fact]
		public void FoodLineCountsShortFoodAsEnoughWhileLoading()
		{
			Assert.Equal("Food: 14 in the chests for 7 vikings loaded, counted as enough while the village loads, 7 short of 21, 0 raw, 1 livestock, no wild prey that drops food near", VillageLife.DescribeFoodFor(14, 0, 7, 0, 1, false, false, 0f));
			Assert.Equal("Food: 30 in the chests for 6 vikings loaded, enough, 4 raw, 0 livestock, wild prey that drops food near", VillageLife.DescribeFoodFor(30, 0, 6, 4, 0, true, false, 0f));
		}

		/// <summary>
		/// Checks that a city's snapshot food line gives its level and meals against the days it wants, as the line
		/// about its food running low does, with the raw food, livestock, wild prey and time short after
		/// </summary>
		[Fact]
		public void CityFoodLineShowsItsMealsAndDays()
		{
			CityFood.Count veryLow = new CityFood.Count { Food = 69, Days = 0.2f, PCs = 46, NPCs = 12 };
			Assert.Equal("Food: very low - 69 meals, 0.2 days for its 46 Vikings on the PC diet and 12 on the NPC diet, wanting 3.0 days, 14 raw, 2 livestock, no wild prey that drops food near, short for 10m 21s in all since its last quest for food", VillageLife.DescribeCityFoodFor(true, CityFood.Level.VeryLow, veryLow, true, 14, 2, false, 621f));
			CityFood.Count enough = new CityFood.Count { Food = 1562, Days = 16.3f, PCs = 11, NPCs = 5 };
			Assert.Equal("Food: enough - 1562 meals, 16.3 days for its 11 Vikings on the PC diet and 5 on the NPC diet, wanting 3.0 days, 0 raw, 0 livestock, wild prey that drops food near", VillageLife.DescribeCityFoodFor(true, CityFood.Level.Enough, enough, true, 0, 0, true, 0f));
		}

		/// <summary>
		/// Checks that a city's snapshot food line says food low while the city is still loading counts as enough, that
		/// food enough reads the same either way, and that a city not yet counted says so
		/// </summary>
		[Fact]
		public void CityFoodLineCountsLowFoodAsEnoughWhileLoading()
		{
			CityFood.Count low = new CityFood.Count { Food = 300, Days = 2.5f, PCs = 10, NPCs = 4 };
			Assert.Equal("Food: low - 300 meals, 2.5 days for its 10 Vikings on the PC diet and 4 on the NPC diet, wanting 3.0 days, counted as enough while the city loads, 0 raw, 1 livestock, no viking loaded to look for wild prey", VillageLife.DescribeCityFoodFor(true, CityFood.Level.Low, low, false, 0, 1, null, 0f));
			CityFood.Count enough = new CityFood.Count { Food = 500, Days = 4.0f, PCs = 10, NPCs = 4 };
			Assert.Equal("Food: enough - 500 meals, 4.0 days for its 10 Vikings on the PC diet and 4 on the NPC diet, wanting 3.0 days, 0 raw, 1 livestock, no viking loaded to look for wild prey", VillageLife.DescribeCityFoodFor(true, CityFood.Level.Enough, enough, false, 0, 1, null, 0f));
			Assert.Equal("Food: not counted yet, with none of its vikings loaded, 0 raw, 0 livestock, no viking loaded to look for wild prey", VillageLife.DescribeCityFoodFor(false, CityFood.Level.Enough, new CityFood.Count(), true, 0, 0, null, 0f));
		}

		/// <summary>
		/// Checks that a village is short of food with fewer than three foods for each viking once it has settled, and
		/// never while it's still loading, when its chests may not all be there yet
		/// </summary>
		[Theory]
		[InlineData(17, 6, true, true)]
		[InlineData(18, 6, true, false)]
		[InlineData(0, 6, false, false)]
		[InlineData(17, 6, false, false)]
		[InlineData(30, 6, false, false)]
		[InlineData(2, 0, true, true)]
		public void FoodShortOnlyOnceSettled(int food, int vikings, bool settled, bool expected)
		{
			Assert.Equal(expected, VillageLife.FoodShort(food, vikings, settled));
		}

		/// <summary>
		/// Checks that a chest a viking couldn't get to stays out of reach for its village's food for ten minutes after
		/// </summary>
		/// <param name="since">How long ago a viking couldn't get to it, in seconds</param>
		/// <param name="expected">Whether it's still out of reach</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(599f, true)]
		[InlineData(600f, false)]
		[InlineData(3600f, false)]
		public void ChestOutOfReachForTenMinutes(float since, bool expected)
		{
			Assert.Equal(expected, VillageLife.OutOfReach(1000f, 1000f + since));
		}

		/// <summary>
		/// Checks that a viking's failure to get to a chest leaves the chest's food out of its village's only until it
		/// has failed to get to the two chests before it too
		/// </summary>
		/// <param name="missesInRow">How many chests in a row it failed to get to before this one</param>
		/// <param name="expected">Whether this failure counts for the village</param>
		[Theory]
		[InlineData(0, true)]
		[InlineData(1, true)]
		[InlineData(2, false)]
		[InlineData(10, false)]
		public void AVikingsMissCountsUntilItMissedTheTwoBeforeIt(int missesInRow, bool expected)
		{
			Assert.Equal(expected, VillageLife.ChestMissCounts(missesInRow));
		}

		/// <summary>
		/// Checks that a doorway is the chest's house's only at its walls, not across the village at a field's gate, and
		/// that a chest in no house shares none
		/// </summary>
		[Fact]
		public void ADoorwayIsTheChestsHousesOnlyAtItsWalls()
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { new VillagePaths.House { Center = new Vector3(0f, 30f, 0f), HalfSize = 6f, Half = new Vector2(4f, 6f) } };
			Vector3 chest = new Vector3(-2f, 30f, 3f);
			Assert.True(VillageLife.SharesHouse(houses, chest, new Vector3(1f, 30f, 6.2f)));
			Assert.False(VillageLife.SharesHouse(houses, chest, new Vector3(-3f, 30f, 24f)));
			Assert.False(VillageLife.SharesHouse(houses, new Vector3(20f, 30f, 0f), new Vector3(1f, 30f, 6.2f)));
		}

		/// <summary>
		/// Checks that a viking that couldn't get to a chest was held up near it within 10 meters of it, whichever floor
		/// it's on, or in or at its house however large, and not across the village from it or at another house
		/// </summary>
		/// <param name="chestX">How far east the chest stands of the middle of a house 24 by 12 meters, in meters</param>
		/// <param name="feetX">How far east of it the viking was held up, in meters</param>
		/// <param name="feetY">How high the viking stood, with the chest at 30, in meters</param>
		/// <param name="expected">Whether that's near the chest</param>
		[Theory]
		[InlineData(-11f, -11f, 30f, true)]
		[InlineData(-11f, -20.9f, 30f, true)]
		[InlineData(-11f, -21.1f, 30f, false)]
		[InlineData(-11f, 11f, 30f, true)]
		[InlineData(-11f, 13.5f, 30f, true)]
		[InlineData(-11f, 14.5f, 30f, false)]
		[InlineData(-11f, 37f, 30f, false)]
		[InlineData(40f, 49f, 30f, true)]
		[InlineData(40f, 49f, 36f, true)]
		[InlineData(40f, 51f, 30f, false)]
		[InlineData(40f, 11f, 30f, false)]
		public void AChestMissIsNearOnlyByTheChestOrItsHouse(float chestX, float feetX, float feetY, bool expected)
		{
			List<VillagePaths.House> houses = new List<VillagePaths.House> { new VillagePaths.House { Center = new Vector3(0f, 30f, 0f), HalfSize = 12f, Half = new Vector2(12f, 6f) } };
			Assert.Equal(expected, VillageLife.ChestMissNear(houses, new Vector3(chestX, 30f, 0f), new Vector3(feetX, feetY, 0f)));
		}

		/// <summary>
		/// Checks that an item counts as just dropped, so no navmesh by it says nothing about it, only for its first 10
		/// seconds lying
		/// </summary>
		/// <param name="lying">How long it has been lying, in seconds</param>
		/// <param name="expected">Whether it counts as just dropped</param>
		[Theory]
		[InlineData(0.0, true)]
		[InlineData(9.9, true)]
		[InlineData(10.0, false)]
		[InlineData(600.0, false)]
		public void ItemJustDroppedForItsFirstTenSeconds(double lying, bool expected)
		{
			Assert.Equal(expected, VillageLife.DroppedJustNow(lying));
		}

		/// <summary>
		/// Checks that a failed walk to loot counts toward giving up on it only when the viking got somewhere on it - 5
		/// meters nearer than where it set out, or within 10 meters of the loot - and not when it was held up far off
		/// </summary>
		/// <param name="setOut">How far it was from the loot as it set out, in meters</param>
		/// <param name="ended">How far it was from the loot where its walk failed, in meters</param>
		/// <param name="expected">Whether the try counts</param>
		[Theory]
		[InlineData(80.3f, 80.3f, false)]
		[InlineData(80f, 76f, false)]
		[InlineData(80f, 75f, true)]
		[InlineData(80f, 30f, true)]
		[InlineData(12f, 10f, true)]
		[InlineData(8f, 8f, true)]
		[InlineData(20f, 25f, false)]
		public void ALootWalkCountsOnlyWhenItGotSomewhere(float setOut, float ended, bool expected)
		{
			Assert.Equal(expected, VillageLife.WalkTryCounts(setOut, ended));
		}

		/// <summary>
		/// Checks that what a city's farm worker handles in a loot job is sorted by what it was and why they had it - a
		/// farm tool however they came by it, a crop they carried in as their own harvest, and what they picked up by
		/// whether a fight dropped it
		/// </summary>
		[Theory]
		[InlineData(true, false, false, false, "farm tools")]
		[InlineData(true, false, true, true, "farm tools")]
		[InlineData(false, true, false, false, "its own harvest")]
		[InlineData(false, false, false, true, "other things it carried")]
		[InlineData(false, true, true, false, "crops lying about")]
		[InlineData(false, false, true, false, "others' drops")]
		[InlineData(false, true, true, true, "loot after a fight")]
		public void SortsAFarmWorkersLoot(bool tool, bool crop, bool pickedUp, bool afterFight, string expected)
		{
			Assert.Equal(expected, VillageLife.FarmLootKind(tool, crop, pickedUp, afterFight));
		}

		/// <summary>
		/// Checks that a farm worker's loot job is counted under its profession and each kind it handled once, in order,
		/// or "nothing" when it handled nothing
		/// </summary>
		[Fact]
		public void KeysAFarmWorkersLootJob()
		{
			Assert.Equal("Farmer: farm tools, its own harvest", VillageLife.FarmLootKey("Farmer", new List<string> { "its own harvest", "farm tools", "its own harvest" }));
			Assert.Equal("Farm Guard: nothing", VillageLife.FarmLootKey("Farm Guard", new List<string>()));
		}

		/// <summary>
		/// Checks that loot near what another viking is going for, seen from above, is left to that viking, and loot
		/// farther off, or with no one going for anything, isn't
		/// </summary>
		[Fact]
		public void LeavesAPileToTheVikingGoingForIt()
		{
			List<Vector3> gathering = new List<Vector3> { new Vector3(10f, 0f, 10f), new Vector3(-40f, 5f, 0f) };
			Assert.True(VillageLife.InCluster(new Vector3(12f, 3f, 11f), gathering));
			Assert.True(VillageLife.InCluster(new Vector3(10f + VillageLife.LootClusterReach, 0f, 10f), gathering));
			Assert.True(VillageLife.InCluster(new Vector3(-38f, 0f, 2f), gathering));
			Assert.False(VillageLife.InCluster(new Vector3(10f, 0f, 10.1f + VillageLife.LootClusterReach), gathering));
			Assert.False(VillageLife.InCluster(new Vector3(0f, 0f, 0f), gathering));
			Assert.False(VillageLife.InCluster(new Vector3(10f, 0f, 10f), new List<Vector3>()));
		}

		/// <summary>
		/// Checks that a viking only gets food as day work while food is low and it may hunt, hunting wild prey that drops
		/// food when it can, and slaughtering livestock only with no such prey about for any of the village's hunters
		/// </summary>
		/// <param name="foodLow">Whether the chests hold too little food</param>
		/// <param name="mayHunt">Whether the viking may hunt</param>
		/// <param name="preyNear">Whether there's prey that drops food the viking hunts</param>
		/// <param name="wildFoodNear">Whether there's prey that drops food for any of the village's hunters</param>
		/// <param name="livestock">Whether there's livestock to slaughter</param>
		/// <param name="expected">The name of what it does, since the test can't take the internal enum itself</param>
		[Theory]
		[InlineData(false, true, true, true, true, "None")]
		[InlineData(true, false, true, true, true, "None")]
		[InlineData(true, true, true, true, true, "Hunt")]
		[InlineData(true, true, true, true, false, "Hunt")]
		[InlineData(true, true, false, false, true, "Slaughter")]
		[InlineData(true, true, false, true, true, "None")]
		[InlineData(true, true, false, false, false, "None")]
		public void FoodWorkHuntsFirstThenSlaughters(bool foodLow, bool mayHunt, bool preyNear, bool wildFoodNear, bool livestock, string expected)
		{
			Assert.Equal(expected, VillageLife.PickFoodWork(foodLow, mayHunt, preyNear, wildFoodNear, livestock).ToString());
		}

		/// <summary>
		/// Checks that a cook only sets off for a chest for more raw food with nothing on its stations done or still
		/// cooking, room on them, none carried, no chest tried since it last took food off, and by day
		/// </summary>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="carries">Whether it carries raw food</param>
		/// <param name="cooking">Whether food is still cooking on its stations</param>
		/// <param name="room">Whether a station has room</param>
		/// <param name="tried">Whether it has tried a chest</param>
		/// <param name="evening">Whether it's dusk or night</param>
		/// <param name="expected">Whether it fetches</param>
		[Theory]
		[InlineData(false, false, false, true, false, false, true)]
		[InlineData(false, false, true, true, false, false, false)]
		[InlineData(true, false, false, true, false, false, false)]
		[InlineData(false, true, false, true, false, false, false)]
		[InlineData(false, false, false, false, false, false, false)]
		[InlineData(false, false, false, true, true, false, false)]
		[InlineData(false, false, false, true, false, true, false)]
		public void CookFetchesOnlyWithNothingCooking(bool done, bool carries, bool cooking, bool room, bool tried, bool evening, bool expected)
		{
			Assert.Equal(expected, VillageLife.FetchesRaw(done, carries, cooking, room, tried, evening));
		}

		/// <summary>
		/// Checks that a cook works on a meal only with nothing done on its stations and nothing to put on, starting one
		/// only while its food cooks and it makes meals, and going on with one under way after the stations empty
		/// </summary>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="raw">Whether it carries raw food to put on</param>
		/// <param name="cooking">Whether food is still cooking on its stations</param>
		/// <param name="underWay">Whether it has a meal under way</param>
		/// <param name="makesMeals">Whether it makes meals while its food cooks</param>
		/// <param name="expected">Whether it works on the meal</param>
		[Theory]
		[InlineData(false, false, true, false, true, true)]
		[InlineData(false, false, true, false, false, false)]
		[InlineData(false, false, false, false, true, false)]
		[InlineData(false, false, false, true, false, true)]
		[InlineData(false, false, true, true, true, true)]
		[InlineData(true, false, true, true, true, false)]
		[InlineData(false, true, true, true, true, false)]
		public void CookMakesAMealOnlyWhileFoodCooks(bool done, bool raw, bool cooking, bool underWay, bool makesMeals, bool expected)
		{
			Assert.Equal(expected, VillageLife.WorksOnSideMeal(done, raw, cooking, underWay, makesMeals));
		}

		/// <summary>
		/// Checks that a city's cook puts food away partway through a round only once it has loaded its stations more than
		/// once over and has enough the chests have room for
		/// </summary>
		/// <param name="putOn">How many pieces it has put on this round</param>
		/// <param name="slots">How many its stations hold</param>
		/// <param name="stowable">How many it carries that the chests have room for</param>
		/// <param name="expected">Whether it puts them away</param>
		[Theory]
		[InlineData(9, 8, 10, true)]
		[InlineData(80, 8, 84, true)]
		[InlineData(8, 8, 40, false)]
		[InlineData(80, 8, 9, false)]
		[InlineData(80, 8, 0, false)]
		public void CookStowsPartwayThroughALongRound(int putOn, int slots, int stowable, bool expected)
		{
			Assert.Equal(expected, VillageLife.StowsMidRound(putOn, slots, stowable));
		}

		/// <summary>
		/// Checks that a cook leaves a trip to put food away for done food only partway through a round and once the trip
		/// has taken long
		/// </summary>
		/// <param name="midRound">Whether it's partway through a round</param>
		/// <param name="done">Whether done food is on its stations</param>
		/// <param name="seconds">How long the trip has taken</param>
		/// <param name="expected">Whether it leaves it</param>
		[Theory]
		[InlineData(true, true, VillageLife.StowTripMost, true)]
		[InlineData(true, true, 3f, false)]
		[InlineData(true, false, 30f, false)]
		[InlineData(false, true, 30f, false)]
		public void CookLeavesALongTripForDoneFood(bool midRound, bool done, float seconds, bool expected)
		{
			Assert.Equal(expected, VillageLife.LeavesStow(midRound, done, seconds));
		}

		/// <summary>
		/// Checks that a city's cook lets other work take over between rounds only after taking food off or making a meal
		/// ahead of cooking, with no meal under way, and once a round
		/// </summary>
		/// <param name="takenOff">How many pieces it has taken off</param>
		/// <param name="mealsAhead">How many meals it has made ahead of cooking</param>
		/// <param name="mealUnderWay">Whether it has a meal under way</param>
		/// <param name="asked">Whether it has let the look for work in this round</param>
		/// <param name="expected">Whether it does</param>
		[Theory]
		[InlineData(5, 0, false, false, true)]
		[InlineData(0, 0, false, false, false)]
		[InlineData(0, 1, false, false, true)]
		[InlineData(5, 0, true, false, false)]
		[InlineData(0, 1, true, false, false)]
		[InlineData(5, 0, false, true, false)]
		[InlineData(0, 1, false, true, false)]
		public void CookBreaksRoundOnceAfterTakingFoodOff(int takenOff, int mealsAhead, bool mealUnderWay, bool asked, bool expected)
		{
			Assert.Equal(expected, VillageLife.CookBreaksRound(takenOff, mealsAhead, mealUnderWay, asked));
		}

		/// <summary>
		/// Checks that a cook's job ending with nothing left on its stations is put down to a station it couldn't get to
		/// first, then to dusk, then to having no lit station with room, then to what went wrong on its last trip for raw
		/// food, and otherwise to nothing more to cook
		/// </summary>
		/// <param name="cutOff">Whether it gave up on a station and did nothing at any other</param>
		/// <param name="evening">Whether it's dusk or night</param>
		/// <param name="room">Whether a lit station has room</param>
		/// <param name="fetchMiss">What went wrong on its last trip, or null</param>
		/// <param name="expected">Why the job ended</param>
		[Theory]
		[InlineData(true, true, false, "no chest held raw food it cooks", "couldn't get to a station")]
		[InlineData(true, false, true, null, "couldn't get to a station")]
		[InlineData(false, true, true, "no chest held raw food it cooks", "its stations empty at dusk or night")]
		[InlineData(false, false, false, "no chest held raw food it cooks", "no lit station with room")]
		[InlineData(false, false, true, "no chest held raw food it cooks", "no chest held raw food it cooks")]
		[InlineData(false, false, true, null, "nothing more to cook")]
		public void CookEndingNamesTheFirstReason(bool cutOff, bool evening, bool room, string fetchMiss, string expected)
		{
			Assert.Equal(expected, VillageLife.CookEnding(cutOff, evening, room, fetchMiss));
		}

		/// <summary>
		/// Checks that a city's cook puts food on only when it's done 10 seconds or more before its work ends
		/// </summary>
		/// <param name="secondsLeft">How long until its work ends</param>
		/// <param name="cookTime">How long the food takes to cook</param>
		/// <param name="expected">Whether it puts it on</param>
		[Theory]
		[InlineData(600f, 60f, true)]
		[InlineData(70f, 60f, true)]
		[InlineData(69f, 60f, false)]
		[InlineData(30f, 60f, false)]
		[InlineData(0f, 0f, false)]
		public void CookPutsFoodOnOnlyIfDoneBeforeWorkEnds(float secondsLeft, float cookTime, bool expected)
		{
			Assert.Equal(expected, VillageLife.CookFitsWork(secondsLeft, cookTime));
		}

		/// <summary>
		/// Checks that a cook that never left its stations for a chest says so, with how long it has held them
		/// </summary>
		[Fact]
		public void CookTripSaysWhenItNeverLeft()
		{
			Assert.Equal("it hasn't left its stations for a chest, holding them for 42s", VillageLife.DescribeCookTrip(42f, -1f, 0f, 0f, -1f));
		}

		/// <summary>
		/// Checks that a cook's last trip to a chest gives how long ago it set off, how far it got and when it turned back
		/// </summary>
		[Fact]
		public void CookTripGivesWhenAndHowFar()
		{
			Assert.Equal("it last left its stations for a chest 53.8m off 74s ago, getting 41.2m from them and turning back after 52s, holding them for 120s", VillageLife.DescribeCookTrip(120f, 74f, 53.8f, 41.2f, 52f));
		}

		/// <summary>
		/// Checks that a cook still on its way to a chest says so
		/// </summary>
		[Fact]
		public void CookTripSaysWhenStillOnItsWay()
		{
			Assert.EndsWith("getting 10.0m from them and still on its way, holding them for 30s", VillageLife.DescribeCookTrip(30f, 12f, 20f, 10f, -1f));
		}

		/// <summary>
		/// Checks that a cook's round gives its whole time and each part's, in the parts' order, leaving out parts that took
		/// less than half a second, with the pieces it put on and took off
		/// </summary>
		[Fact]
		public void CookRoundGivesEachPartsTime()
		{
			float[] seconds = new float[8];
			seconds[(int)VillageLife.CookRoundPart.Fetch] = 20.2f;
			seconds[(int)VillageLife.CookRoundPart.Walk] = 0.3f;
			seconds[(int)VillageLife.CookRoundPart.Load] = 12.1f;
			seconds[(int)VillageLife.CookRoundPart.Idle] = 80f;
			seconds[(int)VillageLife.CookRoundPart.Stow] = 6.2f;
			Assert.Equal("119s: fetch 20s, load 12s, idle 80s, stow 6s; put on 10, took off 10", VillageLife.DescribeCookRound(seconds, 10, 10));
			seconds[(int)VillageLife.CookRoundPart.MealAhead] = 38.3f;
			Assert.Equal("157s: fetch 20s, load 12s, idle 80s, stow 6s, meal ahead of cooking 38s; put on 10, took off 10", VillageLife.DescribeCookRound(seconds, 10, 10));
		}

		/// <summary>
		/// Checks that a cook's round with no part timed says so
		/// </summary>
		[Fact]
		public void CookRoundSaysWhenNothingWasTimed()
		{
			Assert.Equal("0s: nothing timed; put on 0, took off 3", VillageLife.DescribeCookRound(new float[8], 0, 3));
		}

		/// <summary>
		/// Checks that the oven with the least fuel is the one fueled, the first of those alike, and only once it's down
		/// to half
		/// </summary>
		/// <param name="first">How full of fuel the first oven is, from 0 to 1</param>
		/// <param name="second">How full the second is</param>
		/// <param name="third">How full the third is</param>
		/// <param name="expected">The index of the oven fueled, or -1 for none</param>
		[Theory]
		[InlineData(1f, 0f, 0.2f, 1)]
		[InlineData(0.4f, 0.5f, 0.1f, 2)]
		[InlineData(0.9f, 0.3f, 0.3f, 1)]
		[InlineData(0.5f, 0.6f, 0.7f, 0)]
		[InlineData(0.51f, 1f, 0.8f, -1)]
		public void TheEmptiestOvenIsFueled(float first, float second, float third, int expected)
		{
			Assert.Equal(expected, VillageLife.OvenToFuel(new List<float> { first, second, third }));
		}

		/// <summary>
		/// Checks that a village with no oven has none to fuel
		/// </summary>
		[Fact]
		public void NoOvenIsFueledWithoutOne()
		{
			Assert.Equal(-1, VillageLife.OvenToFuel(new List<float>()));
		}

		/// <summary>
		/// Checks that raw food goes in the order of how well it feeds cooked, the best first, stacks that feed alike
		/// keeping their order
		/// </summary>
		[Fact]
		public void RawFoodThatFeedsBestGoesFirst()
		{
			Dictionary<string, float> feeds = new Dictionary<string, float> { { "dough 1", 93f }, { "dough 2", 93f }, { "pie 1", 99f }, { "pie 2", 99f }, { "coal", 0f } };
			List<string> stacks = new List<string> { "dough 1", "coal", "pie 1", "dough 2", "pie 2" };
			Assert.Equal(new List<string> { "pie 1", "pie 2", "dough 1", "dough 2", "coal" }, VillageLife.BestFirst(stacks, (string stack) => feeds[stack]));
			Assert.Equal(new List<string> { "coal" }, VillageLife.BestFirst(new List<string> { "coal" }, (string stack) => feeds[stack]));
			Assert.Empty(VillageLife.BestFirst(new List<string>(), (string stack) => feeds[stack]));
		}

		/// <summary>
		/// Checks that a smelter is given as much ore as it has room for, and the coal to smelt that and what it already
		/// holds, as much as it has room for
		/// </summary>
		/// <param name="wanted">How much ore is wanted smelted</param>
		/// <param name="queued">How much it holds already</param>
		/// <param name="fuel">The fuel it holds</param>
		/// <param name="expectedOre">How much ore goes in</param>
		/// <param name="expectedFuel">How much fuel goes in</param>
		[Theory]
		[InlineData(5, 0, 0f, 5, 10)]
		[InlineData(20, 0, 0f, 10, 20)]
		[InlineData(20, 4, 0f, 6, 20)]
		[InlineData(3, 0, 4f, 3, 2)]
		[InlineData(3, 0, 1.5f, 3, 5)]
		[InlineData(0, 3, 0f, 0, 6)]
		[InlineData(0, 3, 6f, 0, 0)]
		[InlineData(0, 10, 15f, 0, 5)]
		public void LoadsASmelterWithTheFuelForItsOre(int wanted, int queued, float fuel, int expectedOre, int expectedFuel)
		{
			VillageLife.SmeltLoad(wanted, queued, 10, fuel, 20, 2, out int ore, out int fuelAdd);
			Assert.Equal(expectedOre, ore);
			Assert.Equal(expectedFuel, fuelAdd);
		}

		/// <summary>
		/// Checks that a kiln, which burns nothing, is given only what it smelts
		/// </summary>
		[Fact]
		public void LoadsAKilnWithNoFuel()
		{
			VillageLife.SmeltLoad(30, 5, 25, 0f, 0, 0, out int ore, out int fuelAdd);
			Assert.Equal(20, ore);
			Assert.Equal(0, fuelAdd);
		}

		/// <summary>
		/// Checks that a viking puts in no more each time it reaches into a smelter than it carries, has left to put in and
		/// the smelter has whole room for, and none once it's full
		/// </summary>
		/// <param name="left">How many of its load it still has to put in</param>
		/// <param name="carried">How many it carries</param>
		/// <param name="room">How much more the smelter holds</param>
		/// <param name="expected">How many go in with Quick Fill</param>
		/// <param name="expectedWithout">How many go in without it</param>
		[Theory]
		[InlineData(10, 10, 20f, 10, 1)]
		[InlineData(10, 6, 20f, 6, 1)]
		[InlineData(4, 10, 20f, 4, 1)]
		[InlineData(10, 10, 3.9f, 3, 1)]
		[InlineData(10, 10, 1f, 1, 1)]
		[InlineData(10, 10, 0.5f, 0, 0)]
		[InlineData(10, 10, 0f, 0, 0)]
		[InlineData(10, 10, -0.5f, 0, 0)]
		[InlineData(10, 10, -1f, 0, 0)]
		[InlineData(0, 10, 20f, 0, 0)]
		[InlineData(10, 0, 20f, 0, 0)]
		public void PutsInOnlyWhatFitsInASmelter(int left, int carried, float room, int expected, int expectedWithout)
		{
			Assert.Equal(expected, VillageLife.SmelterReachCount(left, carried, room, true));
			Assert.Equal(expectedWithout, VillageLife.SmelterReachCount(left, carried, room, false));
		}

		/// <summary>
		/// Checks that every village keeps axes, and only one that can go mining keeps pickaxes
		/// </summary>
		[Fact]
		public void KeepsPickaxesOnlyWhereThereIsOre()
		{
			Assert.Equal(VillageLife.AxesWanted, VillageLife.ToolsWanted(ToolKind.Axe, ResourceBook.Meadows));
			Assert.Equal(0, VillageLife.ToolsWanted(ToolKind.Pickaxe, ResourceBook.Meadows));
			Assert.Equal(VillageLife.PickaxesWanted, VillageLife.ToolsWanted(ToolKind.Pickaxe, ResourceBook.BlackForest));
			Assert.Equal(VillageLife.PickaxesWanted, VillageLife.ToolsWanted(ToolKind.Pickaxe, ResourceBook.AshLands));
			Assert.Equal(0, VillageLife.ToolsWanted(ToolKind.None, ResourceBook.Plains));
		}

		/// <summary>
		/// Checks that a village keeps a cultivator for one field and two for more, and a city one besides its
		/// Farmhouses' own
		/// </summary>
		/// <param name="fields">How many fields it has</param>
		/// <param name="city">Whether it's a city</param>
		/// <param name="expected">How many cultivators it keeps</param>
		[Theory]
		[InlineData(0, false, 0)]
		[InlineData(1, false, 1)]
		[InlineData(2, false, 2)]
		[InlineData(6, false, 2)]
		[InlineData(0, true, 0)]
		[InlineData(8, true, 1)]
		public void KeepsASecondCultivatorForSeveralFields(int fields, bool city, int expected)
		{
			Assert.Equal(expected, VillageLife.CultivatorsWanted(fields, city));
		}

		/// <summary>
		/// Checks that a village makes its second cultivator only once it has the first and its axes and pickaxes
		/// </summary>
		/// <param name="held">How many cultivators it has</param>
		/// <param name="wanted">How many it keeps</param>
		/// <param name="toolsShort">Whether it's short of an axe or a pickaxe</param>
		/// <param name="expected">Whether it makes one</param>
		[Theory]
		[InlineData(1, 2, false, true)]
		[InlineData(1, 2, true, false)]
		[InlineData(0, 2, false, false)]
		[InlineData(2, 2, false, false)]
		[InlineData(3, 2, false, false)]
		[InlineData(1, 1, false, false)]
		public void MakesTheSecondCultivatorAfterItsOtherTools(int held, int wanted, bool toolsShort, bool expected)
		{
			Assert.Equal(expected, VillageLife.CraftsSpareCultivator(held, wanted, toolsShort));
		}

		/// <summary>
		/// Checks that the chests and a trade with a merchant both keep as many cultivators as a village wants
		/// </summary>
		[Fact]
		public void KeepsEveryCultivatorItWants()
		{
			Assert.True(VillageLife.StacksKeptFor(false, false, false, false) >= VillageLife.CultivatorsMost);
			Assert.True(TraderVillage.Kept(VillageLife.CultivatorPrefab, false, 1) >= VillageLife.CultivatorsMost);
		}

		/// <summary>
		/// Checks how much more of something its vikings don't use a village keeps - up to its two stacks less what it
		/// holds, and none once it holds that many, as with the deer hides hunts brought home only to have them dropped
		/// </summary>
		[Theory]
		[InlineData(0, 2, 50, 100)]
		[InlineData(60, 2, 50, 40)]
		[InlineData(100, 2, 50, 0)]
		[InlineData(150, 2, 50, 0)]
		[InlineData(0, 2, 1, 2)]
		public void KeepRoomIsWhatTheStacksHaveLeft(int held, int stacksKept, int maxStack, int expected)
		{
			Assert.Equal(expected, VillageLife.KeepRoomFor(held, stacksKept, maxStack));
		}

		/// <summary>
		/// Checks that the village keeps one stack of each trophy, as many axes and pickaxes as it wants, every piece of
		/// other gear, all its coins, and two stacks of anything else its vikings don't use
		/// </summary>
		[Fact]
		public void KeepsOneStackOfATrophy()
		{
			Assert.Equal(1, VillageLife.StacksKeptFor(true, false, false, false));
			Assert.Equal(VillageLife.PickaxesWanted, VillageLife.StacksKeptFor(false, true, false, true));
			Assert.Equal(VillageLife.AxesWanted, VillageLife.StacksKeptFor(false, false, true, true));
			Assert.Equal(int.MaxValue, VillageLife.StacksKeptFor(false, false, false, true));
			Assert.Equal(int.MaxValue, VillageLife.StacksKeptFor(false, false, false, false, true));
			Assert.Equal(2, VillageLife.StacksKeptFor(false, false, false, false));
		}

		/// <summary>
		/// Checks that the village keeps a torch for each of its vikings, and never fewer than two
		/// </summary>
		/// <param name="vikings">How many vikings the village has</param>
		/// <param name="expected">How many torches it keeps</param>
		[Theory]
		[InlineData(14, 14)]
		[InlineData(1, 2)]
		[InlineData(0, 2)]
		public void KeepsATorchForEachViking(int vikings, int expected)
		{
			Assert.Equal(expected, VillageLife.StacksKeptFor(false, false, false, false, false, vikings));
		}

		/// <summary>
		/// Checks that gear, kept without limit, leaves room for as much more as could come
		/// </summary>
		[Fact]
		public void KeepsRoomForAnyGear()
		{
			Assert.Equal(int.MaxValue - 5, VillageLife.KeepRoomFor(5, int.MaxValue, 1));
			Assert.Equal(int.MaxValue, VillageLife.KeepRoomFor(5, int.MaxValue, 50));
		}

		/// <summary>
		/// Checks that a viking jumps fences and low walls, but not roofs or beams, which it would end up stuck on top of
		/// </summary>
		[Theory]
		[InlineData("wood_fence", true)]
		[InlineData("stone_fence", true)]
		[InlineData("stone_wall_1x1", true)]
		[InlineData("wood_roof_45", false)]
		[InlineData("wood_roof_top_45", false)]
		[InlineData("wood_wall_roof_45", false)]
		[InlineData("wood_beam_45", false)]
		public void JumpsFencesButNotRoofs(string name, bool expected)
		{
			Assert.Equal(expected, VillageLife.HoppableName(name));
		}

		/// <summary>
		/// Checks that a path whose next corner lies just past a field's fence against the viking's knees counts as
		/// running through it - as at the Plains field, where vikings half a meter from its stone fence were told of a
		/// whole path to the crops past it
		/// </summary>
		[Fact]
		public void PathJustPastAFieldFenceRunsThroughIt()
		{
			Assert.True(VillageLife.PathThroughFence(true, true, false, 0.5f, 1.2f));
			Assert.True(VillageLife.PathThroughFence(true, true, false, 0.8f, 1.8f));
		}

		/// <summary>
		/// Checks that a path that starts past a fence with open ground on both sides counts as running through it, and
		/// not when it's a gate - as in the strip between a city's moat and its farm's fence, where a viking half a meter
		/// from the fence had the nearest navmesh 1.2m away across it
		/// </summary>
		[Fact]
		public void PathStartingPastAFenceRunsThroughIt()
		{
			Vector3 feet = new Vector3(4362f, 41f, -1331.9f);
			Vector3 corner = new Vector3(4362f, 41f, -1330.7f);
			bool startsPast = VillageLife.StartsPastFence(feet, corner, corner, 0.5f);
			Assert.True(startsPast);
			Assert.True(VillageLife.PathThroughFence(true, false, startsPast, 0.5f, 1.2f));
			Assert.False(VillageLife.PathThroughFence(false, false, startsPast, 0.5f, 1.2f));
			Assert.False(VillageLife.PathThroughFence(true, false, startsPast, 1.2f, 1.6f));
			Assert.False(VillageLife.PathThroughFence(true, false, startsPast, 0.5f, 1.6f));
		}

		/// <summary>
		/// Checks that a path doesn't start past a fence when there's navmesh on the viking's own side of it - underfoot,
		/// beside it along the fence, or just short of the fence with the corner just past it
		/// </summary>
		/// <param name="nearestX">How far along the fence the nearest navmesh is, in meters</param>
		/// <param name="nearestZ">How far toward the fence it is, in meters</param>
		/// <param name="cornerZ">How far past the viking its path's next corner is, in meters</param>
		[Theory]
		[InlineData(0f, 0f, 1.2f)]
		[InlineData(1f, 0f, 1.2f)]
		[InlineData(0f, -0.6f, 1.2f)]
		[InlineData(0f, 0.45f, 0.6f)]
		public void PathFromTheVikingsOwnSideDoesntStartPastAFence(float nearestX, float nearestZ, float cornerZ)
		{
			Assert.False(VillageLife.StartsPastFence(Vector3.zero, new Vector3(nearestX, 0f, nearestZ), new Vector3(0f, 0f, cornerZ), 0.5f));
		}

		/// <summary>
		/// Checks that a jump out of the strip between a city's moat and its farm's fence is taken to land short of where
		/// the farm's fields and pens start, even with the viking as near the fence as its body lets it and the corner as
		/// far past it as counts, while any other jump is taken to land 2.5m on
		/// </summary>
		[Fact]
		public void JumpFromBesideTheMoatLandsShortOfTheFarm()
		{
			float stands = CityPlan.MoatFenceOut - VikingDoors.BodyRadius;
			Assert.Equal(1.2f, VillageLife.LandingDistance(true, 1.2f), 3);
			Assert.True(stands + VillageLife.LandingDistance(true, VillageLife.FenceContact + VillageLife.FencePast) < CityFarms.StartPastMoat);
			Assert.Equal(2.5f, VillageLife.LandingDistance(true, 4f), 3);
			Assert.Equal(2.5f, VillageLife.LandingDistance(false, 1.2f), 3);
		}

		/// <summary>
		/// Checks that a path that doesn't start past a fence doesn't count as running through it when the fence isn't one
		/// it jumps, like a gate, doesn't part a field or pen from outside it, stands off its knees, or the next corner
		/// lies short of it or more than a meter past it
		/// </summary>
		/// <param name="fence">Whether it's a fence it jumps</param>
		/// <param name="fieldOrPen">Whether it parts a field or pen from outside it</param>
		/// <param name="toFence">How far the fence is from its knees, in meters</param>
		/// <param name="toCorner">How far the corner is, in meters</param>
		[Theory]
		[InlineData(false, true, 0.5f, 1.2f)]
		[InlineData(true, false, 0.5f, 1.2f)]
		[InlineData(true, true, 1.2f, 1.6f)]
		[InlineData(true, true, 0.5f, 0.4f)]
		[InlineData(true, true, 0.5f, 1.6f)]
		public void PathAroundAFenceDoesntRunThroughIt(bool fence, bool fieldOrPen, float toFence, float toCorner)
		{
			Assert.False(VillageLife.PathThroughFence(fence, fieldOrPen, false, toFence, toCorner));
		}

		/// <summary>
		/// Checks that a viking counts as stuck on top of something only well above the next point of its path and close
		/// to it, as on the roof of the house at Black Forest's workbench, 4m above its path's next point, and not when
		/// it's level with it, or the point is far off
		/// </summary>
		[Theory]
		[InlineData(1481.6f, 39.6f, 52.3f, 1483.1f, 35.5f, 52.8f, true)]
		[InlineData(1447.1f, 40.0f, 71.0f, 1445.3f, 37.5f, 71.2f, true)]
		[InlineData(1430.7f, 36.0f, 81.8f, 1430.7f, 36.4f, 81.3f, false)]
		[InlineData(1447.1f, 40.0f, 71.0f, 1441.0f, 37.5f, 71.0f, false)]
		[InlineData(0f, 1f, 0f, 0f, 0f, 0f, false)]
		public void StrandedOnlyWellAboveAndNearItsPath(float atX, float atY, float atZ, float nextX, float nextY, float nextZ, bool expected)
		{
			Assert.Equal(expected, VillageLife.Stranded(new Vector3(atX, atY, atZ), new Vector3(nextX, nextY, nextZ)));
		}

		/// <summary>
		/// Checks that a viking standing on a mountain slope doesn't count as stuck on top of something when the next
		/// point of its path lies inside the hill, as Harek's 1.2m under the ground and Halldis' 4.7m uphill of her in
		/// the Mountain run, while one on a roof still does, its next point lifted to the ground when it lies under it
		/// </summary>
		[Theory]
		[InlineData(2045.5f, 205.3f, 2451.6f, 2046.0f, 203.7f, 2452.9f, 205.0f, false)]
		[InlineData(2035.2f, 219.7f, 2496.5f, 2034.9f, 216.3f, 2498.0f, 221.1f, false)]
		[InlineData(1481.6f, 39.6f, 52.3f, 1483.1f, 35.5f, 52.8f, 35.0f, true)]
		[InlineData(1481.6f, 39.6f, 52.3f, 1483.1f, 35.5f, 52.8f, 36.5f, true)]
		public void StrandedOnlyAboveTheGroundUnderItsPath(float atX, float atY, float atZ, float nextX, float nextY, float nextZ, float ground, bool expected)
		{
			Vector3 next = VillageLife.AboveGround(new Vector3(nextX, nextY, nextZ), ground);
			Assert.Equal(expected, VillageLife.Stranded(new Vector3(atX, atY, atZ), next));
		}

		/// <summary>
		/// Checks that a point of a path is lifted to the terrain only when it lies under it
		/// </summary>
		[Theory]
		[InlineData(203.7f, 205.0f, 205.0f)]
		[InlineData(208.4f, 205.0f, 208.4f)]
		[InlineData(205.0f, 205.0f, 205.0f)]
		public void AboveGroundLiftsOnlyPointsUnderIt(float y, float ground, float expected)
		{
			Vector3 point = VillageLife.AboveGround(new Vector3(10f, y, 20f), ground);
			Assert.Equal(expected, point.y, 3);
			Assert.Equal(10f, point.x);
			Assert.Equal(20f, point.z);
		}

		/// <summary>
		/// Checks that a viking on a roof climbs straight down when the ground found for it is right beside it seen from
		/// above, as on the low edge of the Swamp farmhouse's roof, or well below it close by, as on its ridge over the
		/// floor inside, and walks when the ground is further off
		/// </summary>
		[Theory]
		[InlineData(5279.5f, 31.9f, 1642.0f, 5279.5f, 31.1f, 1641.2f, true)]
		[InlineData(5277.5f, 35.0f, 1646.5f, 5276.6f, 31.3f, 1645.6f, true)]
		[InlineData(5280.0f, 34.7f, 1644.7f, 5279.5f, 31.3f, 1646.4f, true)]
		[InlineData(5277.5f, 35.0f, 1646.5f, 5273.0f, 31.1f, 1646.0f, false)]
		[InlineData(5284.0f, 32.5f, 1648.0f, 5284.0f, 31.1f, 1650.5f, false)]
		public void ClimbsOffRoofOnlyRightOverOrWellAboveTheGround(float atX, float atY, float atZ, float exitX, float exitY, float exitZ, bool expected)
		{
			Assert.Equal(expected, VillageLife.ClimbsOffRoof(new Vector3(atX, atY, atZ), new Vector3(exitX, exitY, exitZ)));
		}

		/// <summary>
		/// Checks that the Hungry line names the chests with food a viking leaves alone, by why, with the nearest - and
		/// says nothing more when there are none
		/// </summary>
		/// <param name="avoidedChests">How many it couldn't get to lately</param>
		/// <param name="heldChests">How many a player holds</param>
		/// <param name="openChests">How many are open for another viking</param>
		/// <param name="expected">The description</param>
		[Theory]
		[InlineData(0, 0, 0, "")]
		[InlineData(1, 0, 0, " - 1 more does, which it leaves alone (1 it couldn't get to lately), at (5284, 31, 1648)")]
		[InlineData(2, 0, 1, " - 3 more do, which it leaves alone (2 it couldn't get to lately, 1 open for another viking), the nearest at (5284, 31, 1648)")]
		[InlineData(0, 1, 1, " - 2 more do, which it leaves alone (1 held by a player, 1 open for another viking), the nearest at (5284, 31, 1648)")]
		public void DescribesFoodLeftAloneByWhy(int avoidedChests, int heldChests, int openChests, string expected)
		{
			Assert.Equal(expected, VillageLife.DescribeLeftFood(avoidedChests, heldChests, openChests, "(5284, 31, 1648)"));
		}

		/// <summary>
		/// Checks that stacks of the same item are counted together in the order each kind first comes
		/// </summary>
		[Fact]
		public void DescribesStacksByKind()
		{
			List<KeyValuePair<string, int>> stacks = new List<KeyValuePair<string, int>>
			{
				new KeyValuePair<string, int>("Wolf Meat", 3),
				new KeyValuePair<string, int>("Leather Scraps", 2),
				new KeyValuePair<string, int>("Wolf Meat", 1)
			};
			Assert.Equal("Wolf Meat x4, Leather Scraps x2", VillageLife.DescribeStacks(stacks));
		}

		/// <summary>
		/// Checks that no stacks describe as an empty string
		/// </summary>
		[Fact]
		public void DescribesNoStacksAsEmpty()
		{
			Assert.Equal("", VillageLife.DescribeStacks(new List<KeyValuePair<string, int>>()));
		}

		/// <summary>
		/// Checks what's counted as keeping a viking from a spot - off its navmesh before anything, then held up at
		/// another house than the thing's, no whole path to a spot in its own room before having no way out to the open
		/// ground, which a shut door causes, and the rest in their order
		/// </summary>
		/// <param name="offMesh">Whether the viking stands off its navmesh</param>
		/// <param name="elsewhere">Whether the viking is held up at another house than the thing's</param>
		/// <param name="toOpen">Whether it has a whole path to the open ground</param>
		/// <param name="outsideHouse">Whether the spot lies outside the thing's house</param>
		/// <param name="toSpot">Whether it has a whole path to the spot</param>
		/// <param name="oneRoom">Whether it and the spot share a room</param>
		/// <param name="expected">What's counted</param>
		[Theory]
		[InlineData(true, true, false, true, false, true, "the viking off its navmesh")]
		[InlineData(false, true, false, true, false, true, "the viking held up at another house")]
		[InlineData(false, true, true, false, true, true, "the viking held up at another house")]
		[InlineData(false, false, false, false, false, true, "no whole path to the spot")]
		[InlineData(false, false, false, false, false, false, "the viking with no way to the open ground")]
		[InlineData(false, false, false, false, true, true, "the viking with no way to the open ground")]
		[InlineData(false, false, true, true, false, false, "the spot outside the house")]
		[InlineData(false, false, true, false, false, false, "no whole path to the spot")]
		[InlineData(false, false, true, false, true, true, "a whole path to the spot")]
		public void RanksWhatKeptAVikingFromASpot(bool offMesh, bool elsewhere, bool toOpen, bool outsideHouse, bool toSpot, bool oneRoom, string expected)
		{
			Assert.Equal(expected, VillageLife.MissTrouble(offMesh, elsewhere, toOpen, outsideHouse, toSpot, oneRoom));
		}

		/// <summary>
		/// Checks how a spot in a house that a viking couldn't get to is counted against the house's outer doors - a
		/// house with none before anything, then whether any of them has a whole path to the spot
		/// </summary>
		/// <param name="outer">How many outer doors the house has</param>
		/// <param name="whole">Whether the path from inside any of them is whole</param>
		/// <param name="expected">What's counted</param>
		[Theory]
		[InlineData(0, false, "no outer door")]
		[InlineData(0, true, "no outer door")]
		[InlineData(1, false, "no whole path from any outer door")]
		[InlineData(2, true, "a whole path from an outer door")]
		public void CountsTheWayToAHouseSpotFromItsOuterDoors(int outer, bool whole, string expected)
		{
			Assert.Equal(expected, VillageLife.HouseWayTrouble(outer, whole));
		}

		/// <summary>
		/// Checks how the end of a cut-off spot's patch of navmesh is counted - no way found from the spot before
		/// anything, then by a tile edge, a ladder run's end, both or neither
		/// </summary>
		/// <param name="found">Whether a way toward the open ground was found from the spot</param>
		/// <param name="nearEdge">Whether the patch ends by a tile edge</param>
		/// <param name="nearLadder">Whether it ends by a ladder run's end</param>
		/// <param name="expected">What's counted</param>
		[Theory]
		[InlineData(false, true, true, "no way found from the spot")]
		[InlineData(true, true, true, "by a tile edge and a ladder run's end")]
		[InlineData(true, true, false, "by a tile edge")]
		[InlineData(true, false, true, "by a ladder run's end")]
		[InlineData(true, false, false, "away from tile edges and ladders")]
		public void CountsWhereACutOffSpotsPatchEnds(bool found, bool nearEdge, bool nearLadder, string expected)
		{
			Assert.Equal(expected, VillageLife.PatchEndKind(found, nearEdge, nearLadder));
		}

		/// <summary>
		/// Checks what's counted as keeping a viking from something to forage - a missing path or no spot to stand at,
		/// each told apart by whether the navmesh tiles it needed were built
		/// </summary>
		/// <param name="noPath">Whether only the whole path was missing</param>
		/// <param name="tilesNotBuilt">Whether any of the tiles it needed were never built</param>
		/// <param name="expected">What's counted</param>
		[Theory]
		[InlineData(true, true, "no whole path, tiles on the way not built")]
		[InlineData(true, false, "no whole path, the tiles on the way built")]
		[InlineData(false, true, "no navmesh by it, its tiles not built")]
		[InlineData(false, false, "no navmesh within reach of it, its tiles built")]
		public void TellsWhatKeptAVikingFromForage(bool noPath, bool tilesNotBuilt, string expected)
		{
			Assert.Equal(expected, VillageLife.ForageMissTrouble(noPath, tilesNotBuilt));
		}

		/// <summary>
		/// Checks how many vikings go after one enemy together - one spare over as many as it takes, and never fewer than
		/// two, so a fuling draws two and a group against a tough monster still gathers in full
		/// </summary>
		/// <param name="needed">How many it takes to fight it</param>
		/// <param name="expected">How many go after it</param>
		[Theory]
		[InlineData(0, 2)]
		[InlineData(1, 2)]
		[InlineData(4, 5)]
		[InlineData(13, 14)]
		public void SendsEnoughAfterAnEnemy(int needed, int expected)
		{
			Assert.Equal(expected, VillageLife.HelpWanted(needed));
		}

		/// <summary>
		/// Checks that a slaughtered boar about to rise draws two vikings, a tougher zombie as many as go after it, and
		/// one that can't be weighed up everyone
		/// </summary>
		/// <param name="ready">How many stand ready by the corpse already</param>
		/// <param name="needed">How many it takes to fight its zombie, or 0 when that can't be told</param>
		/// <param name="expected">Whether another stands ready by it</param>
		[Theory]
		[InlineData(0, 1, true)]
		[InlineData(1, 1, true)]
		[InlineData(2, 1, false)]
		[InlineData(4, 4, true)]
		[InlineData(5, 4, false)]
		[InlineData(12, 0, true)]
		public void SendsEnoughToACorpseAboutToRise(int ready, int needed, bool expected)
		{
			Assert.Equal(expected, VillageLife.StandsReady(ready, needed));
		}

		/// <summary>
		/// Checks what's counted as having a shopkeeper mind its shop from outside it - giving up on the way, a spot
		/// picked outdoors, or standing off the height of an indoor spot, short of it or at it
		/// </summary>
		/// <param name="gaveUp">Whether it gave up on the way</param>
		/// <param name="spotIndoors">Whether its spot was picked indoors</param>
		/// <param name="offHeight">Whether it stands off its spot's height</param>
		/// <param name="shortOf">Whether it stands short of its spot</param>
		/// <param name="expected">What's counted</param>
		[Theory]
		[InlineData(true, true, true, true, "gave up on the way to a spot indoors")]
		[InlineData(true, false, false, false, "gave up on the way to a spot outdoors")]
		[InlineData(false, false, true, true, "its spot picked outdoors")]
		[InlineData(false, true, true, false, "by its indoor spot, off its height")]
		[InlineData(false, true, false, true, "short of its indoor spot")]
		[InlineData(false, true, false, false, "at its indoor spot, which isn't indoors")]
		public void TellsWhyAShopIsMindedFromOutside(bool gaveUp, bool spotIndoors, bool offHeight, bool shortOf, string expected)
		{
			Assert.Equal(expected, VillageLife.ShopMissTrouble(gaveUp, spotIndoors, offHeight, shortOf));
		}

		/// <summary>
		/// Checks that a shopkeeper keeps its spot in its shop only while no one else stands on it, it has one in this
		/// shop, the spot is still on the navmesh, it isn't on the floor while a spot a sign marks is free and it isn't
		/// moving on to another - so a spot it gave up on, one off the navmesh, one on the floor with a marked spot free,
		/// or one it has kept long enough, is picked again
		/// </summary>
		/// <param name="taken">Whether another viking minding the shop stands on it</param>
		/// <param name="unpicked">Whether it has no spot in this shop</param>
		/// <param name="lost">Whether its spot is off the navmesh</param>
		/// <param name="idleWaits">Whether it's on the floor while a spot a sign marks is free</param>
		/// <param name="movesOn">Whether it moves on to another spot a sign marks</param>
		/// <param name="expected">Whether it picks again</param>
		[Theory]
		[InlineData(false, false, false, false, false, false)]
		[InlineData(true, false, false, false, false, true)]
		[InlineData(false, true, false, false, false, true)]
		[InlineData(false, false, true, false, false, true)]
		[InlineData(false, false, false, true, false, true)]
		[InlineData(false, false, false, false, true, true)]
		[InlineData(true, true, true, true, true, true)]
		public void PicksAShopSpotAgainOnlyWhenItIsntKept(bool taken, bool unpicked, bool lost, bool idleWaits, bool movesOn, bool expected)
		{
			Assert.Equal(expected, VillageLife.RepickShopSpot(taken, unpicked, lost, idleWaits, movesOn));
		}

		/// <summary>
		/// Checks that a Smith's turn at the forge ends with their work time, as anyone comes to the forge and once it's
		/// up, and goes on otherwise
		/// </summary>
		/// <param name="atWork">Whether it's still their time to mind the shop</param>
		/// <param name="others">Whether anyone else is at the forge or on their way to it</param>
		/// <param name="left">How much of the turn is left, in seconds</param>
		/// <param name="expected">Why the turn is over, or null while it goes on</param>
		[Theory]
		[InlineData(true, false, 10f, null)]
		[InlineData(true, false, 0f, "the turn was up")]
		[InlineData(true, true, 10f, "someone came to the forge")]
		[InlineData(false, false, 10f, "work time is over")]
		[InlineData(false, true, 0f, "work time is over")]
		public void ASmithsTurnAtTheForgeGivesWay(bool atWork, bool others, float left, string expected)
		{
			Assert.Equal(expected, VillageLife.ForgeTurnOver(atWork, others, left));
		}

		/// <summary>
		/// Checks that a viking minding its shop at a spot a sign marks looks up to 60 degrees either side of the way the
		/// sign faces, and anywhere at a spot no sign marks
		/// </summary>
		[Fact]
		public void LooksAroundTheWayAnIdleSignFaces()
		{
			Vector3 ahead = VillageLife.MindShopLook(90f, 0f, Vector2.zero);
			Assert.Equal(1f, ahead.x, 3);
			Assert.Equal(0f, ahead.z, 3);
			Vector3 side = VillageLife.MindShopLook(0f, 1f, Vector2.zero);
			Assert.Equal(Mathf.Sin(60f * Mathf.Deg2Rad), side.x, 3);
			Assert.Equal(Mathf.Cos(60f * Mathf.Deg2Rad), side.z, 3);
			Vector3 anywhere = VillageLife.MindShopLook(float.NaN, 0.5f, new Vector2(0f, -3f));
			Assert.Equal(0f, anywhere.x, 3);
			Assert.Equal(-1f, anywhere.z, 3);
			Assert.Equal(0f, anywhere.y, 3);
		}

		/// <summary>
		/// Checks that the log's account of the spots tried on a house's floor adds up the spots off it and on it, counting
		/// those by a fire as on it, and gives each count, how far off the floor's height those off it stood and what was
		/// taken
		/// </summary>
		[Fact]
		public void DescribesTheFloorSpotsTried()
		{
			string text = VillageLife.DescribeFloorSpotMisses(new int[] { 3, 1, 2, 0, 2 }, new int[] { 0, 0, 0, 3, 1 }, new List<float> { 5.04f, -1.3f }, "the best spot outdoors, of rank 3");
			Assert.Equal("12 spots tried: 3 off the navmesh, 1 outside the house's bounds, 2 off its floor's height (+5.0m, -1.3m), 0 on its roof; of the 6 on its floor, 2 by a fire, 0 indoors with room around, 0 indoors by the navmesh's edge, 0 indoors by a door, 3 outdoors and 1 outdoors by a door; took the best spot outdoors, of rank 3", text);
			Assert.DoesNotContain("(", VillageLife.DescribeFloorSpotMisses(new int[] { 0, 0, 0, 0, 0 }, new int[] { 1, 0, 0, 0, 0 }, new List<float>(), "the first spot indoors with room around it"));
		}

		/// <summary>
		/// Checks that a pick gives its bonus the way the game's does - only when picking it raises a skill, as often as
		/// its chance at full skill scaled by the picker's skill, and never a negative one
		/// </summary>
		/// <param name="skill">The skill picking it raises</param>
		/// <param name="skillFactor">How far up that skill the picker is</param>
		/// <param name="roll">The random roll</param>
		/// <param name="bonusYieldAmount">How much more a bonus gives</param>
		/// <param name="expected">The bonus</param>
		[Theory]
		[InlineData(Skills.SkillType.Farming, 1f, 0.2f, 1, 1)]
		[InlineData(Skills.SkillType.Farming, 1f, 0.25f, 1, 0)]
		[InlineData(Skills.SkillType.Farming, 0.5f, 0.1f, 2, 2)]
		[InlineData(Skills.SkillType.Farming, 0.5f, 0.15f, 1, 0)]
		[InlineData(Skills.SkillType.Farming, 0f, 0f, 1, 0)]
		[InlineData(Skills.SkillType.Farming, 1f, 0f, -1, 0)]
		[InlineData(Skills.SkillType.None, 1f, 0f, 1, 0)]
		public void GivesAPickBonusOnlyForASkillThatPickingRaises(Skills.SkillType skill, float skillFactor, float roll, int bonusYieldAmount, int expected)
		{
			Assert.Equal(expected, VillageLife.ForageBonus(skill, skillFactor, 0.25f, bonusYieldAmount, roll));
		}

		/// <summary>
		/// Checks that forage, wood and loot count as past the danger that turned a viking back at a village's east edge
		/// only out that way, not on the village's other sides, however high they lie - and on every side when it turned back
		/// before it had left the village
		/// </summary>
		/// <param name="x">How far east the thing is</param>
		/// <param name="y">How high the thing is</param>
		/// <param name="z">How far north the thing is</param>
		/// <param name="inVillage">Whether the viking turned back in the village</param>
		/// <param name="expected">Whether it's past the danger</param>
		[Theory]
		[InlineData(2442f, 73f, 3640f, false, true)]
		[InlineData(2442f, 273f, 3640f, false, true)]
		[InlineData(2354f, 57f, 3614f, false, false)]
		[InlineData(2317f, 46f, 3594f, false, false)]
		[InlineData(2442f, 73f, 3640f, true, true)]
		[InlineData(2317f, 46f, 3594f, true, true)]
		public void PastDangerOnlyOutThatWay(float x, float y, float z, bool inVillage, bool expected)
		{
			Assert.Equal(expected, VillageLife.PastDanger(new Vector3(x, y, z), new Vector3(2412f, 73f, 3664f), new Vector3(2368f, 67f, 3657f), inVillage));
		}

		/// <summary>
		/// Checks that a viking gets as near something on open ground as it always does, and reaches something tucked
		/// away from where it can stand - like a bush under a house's roof 1.6m from the floor, or one behind a windmill
		/// 1.97m from the nearest spot - from that spot, never further than the most a stand spot is let lie from it
		/// </summary>
		/// <param name="standOff">How far the spot it can stand at is from the thing</param>
		/// <param name="expected">How near it has to get</param>
		[Theory]
		[InlineData(0f, 1.2f)]
		[InlineData(0.5f, 1.2f)]
		[InlineData(1f, 1.3f)]
		[InlineData(1.6f, 1.9f)]
		[InlineData(1.97f, 2.27f)]
		[InlineData(2f, 2.3f)]
		[InlineData(5f, 2.3f)]
		public void ReachesFromWhereItCanStand(float standOff, float expected)
		{
			Assert.Equal(expected, VillageLife.ReachFromStand(standOff), 3);
		}

		/// <summary>
		/// Checks that a stand spot is always within reach, so a viking that gets to it never stops short of what it's
		/// after
		/// </summary>
		[Fact]
		public void StandSpotIsAlwaysWithinReach()
		{
			for (float standOff = 0f; standOff <= 2f; standOff += 0.05f)
			{
				Assert.True(VillageLife.ReachFromStand(standOff) > standOff);
			}
		}

		/// <summary>
		/// Checks that loot lying around keeps a city's NPC vikings inside the walls whatever their range, but for the
		/// Farmers, Baker and Maintenance Worker, who loot out on the farms too - never past them, and never outside the
		/// walls while their range keeps them in - and a PC viking to its own range
		/// </summary>
		[Fact]
		public void LootKeepsNPCVikingsInsideTheWalls()
		{
			CityProfessions.Profession[] farmLooters = { CityProfessions.Profession.Farmer, CityProfessions.Profession.Baker, CityProfessions.Profession.MaintenanceWorker };
			foreach (CityRange.Range range in new[] { CityRange.Range.City, CityRange.Range.CityAndFarm, CityRange.Range.Anywhere })
			{
				Assert.Equal(CityRange.Range.City, VillageLife.LootRange(range, true, CityProfessions.Profession.Chef));
				Assert.Equal(CityRange.Range.City, VillageLife.LootRange(range, true, CityProfessions.Profession.Tavernkeeper));
				Assert.Equal(range, VillageLife.LootRange(range, false, CityProfessions.Profession.Hunter));
				foreach (CityProfessions.Profession looter in farmLooters)
				{
					Assert.Equal(((range == CityRange.Range.City) ? CityRange.Range.City : CityRange.Range.CityAndFarm), VillageLife.LootRange(range, true, looter));
				}
			}
		}

		/// <summary>
		/// Checks that a city viking outside its range is left to cross that ground only while its job walked it lately
		/// toward a spot within its range, like from one farm to the other
		/// </summary>
		[Fact]
		public void AJobsWalkCrossesGroundOutsideItsRange()
		{
			Assert.True(VillageLife.CrossesOnItsWay(0f, true));
			Assert.True(VillageLife.CrossesOnItsWay(1f, true));
			Assert.False(VillageLife.CrossesOnItsWay(1.5f, true));
			Assert.False(VillageLife.CrossesOnItsWay(-1f, true));
			Assert.False(VillageLife.CrossesOnItsWay(0f, false));
		}

		/// <summary>
		/// Checks that a viking whose tool chest another has open goes to a free chest holding one whenever there is one,
		/// and otherwise waits by it until it has waited ToolBusyWait seconds
		/// </summary>
		[Fact]
		public void ABusyToolChestIsWaitedForOrSwitched()
		{
			Assert.Equal(VillageLife.BusyToolStep.Wait, VillageLife.ToolChestBusyStep(false, 0f));
			Assert.Equal(VillageLife.BusyToolStep.Wait, VillageLife.ToolChestBusyStep(false, VillageLife.ToolBusyWait - 0.1f));
			Assert.Equal(VillageLife.BusyToolStep.GiveUp, VillageLife.ToolChestBusyStep(false, VillageLife.ToolBusyWait));
			Assert.Equal(VillageLife.BusyToolStep.Switch, VillageLife.ToolChestBusyStep(true, 0f));
			Assert.Equal(VillageLife.BusyToolStep.Switch, VillageLife.ToolChestBusyStep(true, VillageLife.ToolBusyWait));
		}

		/// <summary>
		/// Checks that a cultivator or scythe goes to the forge before the swing that would take it under its reserve, or
		/// once broken, and never when it doesn't wear down
		/// </summary>
		[Fact]
		public void FarmToolsAreRepairedBeforeTheyWearOut()
		{
			float reserve = 200f * VillageLife.ToolRepairReserve;
			Assert.False(VillageLife.RepairsBeforeSwing(true, 200f, 200f, 1f));
			Assert.False(VillageLife.RepairsBeforeSwing(true, reserve + 1f, 200f, 1f));
			Assert.True(VillageLife.RepairsBeforeSwing(true, reserve + 0.5f, 200f, 1f));
			Assert.True(VillageLife.RepairsBeforeSwing(true, 1f, 200f, 1f));
			Assert.True(VillageLife.RepairsBeforeSwing(true, 0f, 200f, 0f));
			Assert.False(VillageLife.RepairsBeforeSwing(false, 0f, 200f, 1f));
			Assert.False(VillageLife.RepairsBeforeSwing(true, 0f, 0f, 1f));
		}

		/// <summary>
		/// Checks that a worn weapon is repaired before it's trained with when a station can repair it, trained with on
		/// when none can, and never trained with once its next swing would take it under its reserve
		/// </summary>
		/// <param name="spent">Whether its next swing would take it under its reserve</param>
		/// <param name="share">The share of its durability left</param>
		/// <param name="repairable">Whether a station can repair it</param>
		/// <param name="expected">Whether it's fit to train with</param>
		[Theory]
		[InlineData(false, 1f, true, true)]
		[InlineData(false, 0.75f, true, true)]
		[InlineData(false, 0.74f, true, false)]
		[InlineData(false, 0.74f, false, true)]
		[InlineData(false, 0.11f, false, true)]
		[InlineData(true, 0.1f, false, false)]
		[InlineData(true, 0.1f, true, false)]
		public void AWornWeaponIsRepairedBeforeItsTrainedWith(bool spent, float share, bool repairable, bool expected)
		{
			Assert.Equal(expected, VillageLife.FitToTrain(spent, share, repairable));
		}

		/// <summary>
		/// Checks that a viking that reached a tool chest and took nothing is told which check failed, in the order the
		/// tool is taken - the chest free to use, a tool left in it, an empty slot, then room in what it can carry
		/// </summary>
		[Fact]
		public void ATakenNothingNamesTheFirstCheckThatFailed()
		{
			Assert.Equal(VillageLife.ToolMiss.None, VillageLife.ToolMissFor(true, 1, true, 1));
			Assert.Equal(VillageLife.ToolMiss.Unusable, VillageLife.ToolMissFor(false, 0, false, 0));
			Assert.Equal(VillageLife.ToolMiss.NoneLeft, VillageLife.ToolMissFor(true, 0, false, 0));
			Assert.Equal(VillageLife.ToolMiss.NoSlot, VillageLife.ToolMissFor(true, 2, false, 0));
			Assert.Equal(VillageLife.ToolMiss.TooLaden, VillageLife.ToolMissFor(true, 2, true, 0));
			Assert.Equal(VillageLife.ToolMiss.None, VillageLife.ToolMissFor(true, 2, true, int.MaxValue));
		}

		/// <summary>
		/// Checks that an item's durability is worked out as a share of its most, and that an item with none counts as
		/// unworn, so it's never taken for repairs
		/// </summary>
		[Fact]
		public void DurabilityIsAShareOfTheMost()
		{
			Assert.Equal(0.5f, VillageLife.DurabilityShare(50f, 100f), 4);
			Assert.Equal(0f, VillageLife.DurabilityShare(0f, 200f), 4);
			Assert.Equal(1f, VillageLife.DurabilityShare(0f, 0f), 4);
		}

		/// <summary>
		/// Checks that weaving a few degrees either side of the way it's going, as a viking steering around the others
		/// does, counts as no turning back
		/// </summary>
		[Fact]
		public void TurnBacksLeaveOutASmallWeave()
		{
			List<float> yaws = new List<float> { 0f, 5f, 0f, 355f, 0f, 5f, 0f, 355f, 0f, 5f, 0f, 355f, 0f, 4f, 359f, 1f, 356f };
			Assert.Equal(0, VillageLife.CountTurnBacks(yaws, 15f));
		}

		/// <summary>
		/// Checks that turning round and round the same way counts as no turning back
		/// </summary>
		[Fact]
		public void TurnBacksLeaveOutTurningOneWay()
		{
			List<float> yaws = new List<float>();
			for (int i = 0; i < 40; i++)
			{
				yaws.Add((i * 20f) % 360f);
			}
			Assert.Equal(0, VillageLife.CountTurnBacks(yaws, 15f));
		}

		/// <summary>
		/// Checks that each swing back of at least the angle counts once, however many updates it takes
		/// </summary>
		[Fact]
		public void TurnBacksCountEachSwingBack()
		{
			List<float> yaws = new List<float> { 0f, 10f, 20f, 30f, 20f, 10f, 0f, 10f, 20f, 30f, 20f, 10f, 0f };
			Assert.Equal(3, VillageLife.CountTurnBacks(yaws, 15f));
		}

		/// <summary>
		/// Checks that swinging back and forth across north, where the heading wraps from 359 to 0 degrees, counts each
		/// swing back
		/// </summary>
		[Fact]
		public void TurnBacksCountAcrossNorth()
		{
			List<float> yaws = new List<float> { 350f, 10f, 350f, 10f };
			Assert.Equal(2, VillageLife.CountTurnBacks(yaws, 15f));
		}

		/// <summary>
		/// Checks that the spots a viking tries to mourn a corpse from start 1.8 meters off on the side it comes from,
		/// turn 30 degrees at a time one way and then the other round to the far side, then go on to rings 3.6 and 5.4
		/// meters out and last one 6 meters out
		/// </summary>
		[Fact]
		public void MournOffsetsTurnAroundTheCorpseThenGoFartherOut()
		{
			List<Vector2> offsets = VillageLife.MournOffsets(90f, 1.8f, 6f, 30f);
			Assert.Equal(48, offsets.Count);
			Assert.Equal(1.8f, offsets[0].x, 4);
			Assert.Equal(0f, offsets[0].y, 4);
			float[] turns = { 0f, -30f, 30f, -60f, 60f, -90f, 90f, -120f, 120f, -150f, 150f, -180f };
			float[] rings = { 1.8f, 3.6f, 5.4f, 6f };
			for (int ring = 0; ring < rings.Length; ring++)
			{
				for (int i = 0; i < turns.Length; i++)
				{
					Vector2 offset = offsets[ring * turns.Length + i];
					float angle = (90f + turns[i]) * Mathf.Deg2Rad;
					Assert.Equal(rings[ring], offset.magnitude, 3);
					Assert.Equal(Mathf.Sin(angle) * rings[ring], offset.x, 3);
					Assert.Equal(Mathf.Cos(angle) * rings[ring], offset.y, 3);
				}
			}
		}

		/// <summary>
		/// Checks that a city's Adventurer joins the gate guards against an enemy near the city only in its work or free
		/// time, and never while it's due in bed, getting up, at the tavern or celebrating, or off a city's schedule
		/// </summary>
		[Fact]
		public void AdventurersDefendTheCityOnlyInWorkOrFreeTime()
		{
			Assert.True(VillageLife.DefendsCityAt(CitySchedule.Activity.Work));
			Assert.True(VillageLife.DefendsCityAt(CitySchedule.Activity.Free));
			Assert.False(VillageLife.DefendsCityAt(CitySchedule.Activity.Sleep));
			Assert.False(VillageLife.DefendsCityAt(CitySchedule.Activity.WakeUp));
			Assert.False(VillageLife.DefendsCityAt(CitySchedule.Activity.Tavern));
			Assert.False(VillageLife.DefendsCityAt(CitySchedule.Activity.Celebrate));
			Assert.False(VillageLife.DefendsCityAt(null));
		}

		/// <summary>
		/// Checks that a viking the game stopped short of the navmesh nearest a spot steps on to it when that point is
		/// within the walk's reach of the spot - like a Baker stopped 0.4 meters short of the floor 1.77 meters from an
		/// oven she cooks within 2 meters of - and farther short when running, which the game stops farther off
		/// </summary>
		[Fact]
		public void StepsOnToThePathEndWithinReach()
		{
			Assert.True(VillageLife.StepsOnToPathEnd(0.4f, 0.1f, 1.77f, 2f, false));
			Assert.True(VillageLife.StepsOnToPathEnd(0.7f, 0f, 2f, 2f, false));
			Assert.True(VillageLife.StepsOnToPathEnd(1.1f, 0f, 1.5f, 2f, true));
			Assert.True(VillageLife.StepsOnToPathEnd(0.4f, 0f, 0.9f, 0.5f, false));
		}

		/// <summary>
		/// Checks that a viking doesn't step on when the navmesh nearest the spot is out of the walk's reach of it, so
		/// standing there wouldn't count it there
		/// </summary>
		[Fact]
		public void DoesntStepOnToAPathEndOutOfReach()
		{
			Assert.False(VillageLife.StepsOnToPathEnd(0.4f, 0f, 2.1f, 2f, false));
			Assert.False(VillageLife.StepsOnToPathEnd(0.4f, 0f, 1.2f, 0.5f, false));
		}

		/// <summary>
		/// Checks that a walk checked every update, or after a hitch of a few seconds, keeps its count toward giving up
		/// </summary>
		[Fact]
		public void WalkCheckedOftenIsntPaused()
		{
			Assert.False(VillageLife.WalkPaused(100f, 100.05f));
			Assert.False(VillageLife.WalkPaused(100f, 100f + WalkProgress.Gap));
		}

		/// <summary>
		/// Checks that a walk left unchecked for longer than WalkProgress.Gap, like a Baker's meal put off while they tend
		/// the ovens or a walk broken off for a fight, counts as paused, so its count toward giving up starts over
		/// </summary>
		[Fact]
		public void WalkUncheckedForAWhileIsPaused()
		{
			Assert.True(VillageLife.WalkPaused(100f, 100.1f + WalkProgress.Gap));
			Assert.True(VillageLife.WalkPaused(100f, 160f));
		}

		/// <summary>
		/// Checks that a viking's first walk isn't counted as paused
		/// </summary>
		[Fact]
		public void FirstWalkIsntPaused()
		{
			Assert.False(VillageLife.WalkPaused(-1f, 500f));
		}

		/// <summary>
		/// Checks that a viking doesn't step on when it's already on the navmesh nearest the spot, farther from it than the
		/// game stops a walk, or on another floor than it
		/// </summary>
		[Fact]
		public void DoesntStepOnFromOnOrFarFromThePathEnd()
		{
			Assert.False(VillageLife.StepsOnToPathEnd(0.02f, 0f, 1.77f, 2f, false));
			Assert.False(VillageLife.StepsOnToPathEnd(0.9f, 0f, 1.77f, 2f, false));
			Assert.False(VillageLife.StepsOnToPathEnd(1.4f, 0f, 1.77f, 2f, true));
			Assert.False(VillageLife.StepsOnToPathEnd(0.4f, 2.5f, 1.77f, 2f, false));
		}

		/// <summary>
		/// Checks that the debug loot line keeps one answer for items of the same kind, and a separate one for an item of
		/// another prefab, name, quality or world level, or for a viking that may or may not leave the village
		/// </summary>
		[Fact]
		public void KeysLootWantsByKindAndLeaving()
		{
			string key = VillageLife.LootWantKey("BlackMetalScrap", "$item_blackmetalscrap", 1, 0, true);
			Assert.Equal(key, VillageLife.LootWantKey("BlackMetalScrap", "$item_blackmetalscrap", 1, 0, true));
			HashSet<string> others = new HashSet<string>
			{
				key,
				VillageLife.LootWantKey("Iron", "$item_blackmetalscrap", 1, 0, true),
				VillageLife.LootWantKey("BlackMetalScrap", "$item_iron", 1, 0, true),
				VillageLife.LootWantKey("BlackMetalScrap", "$item_blackmetalscrap", 2, 0, true),
				VillageLife.LootWantKey("BlackMetalScrap", "$item_blackmetalscrap", 1, 1, true),
				VillageLife.LootWantKey("BlackMetalScrap", "$item_blackmetalscrap", 1, 0, false),
				VillageLife.LootWantKey(null, "$item_blackmetalscrap", 1, 0, true)
			};
			Assert.Equal(7, others.Count);
		}

		/// <summary>
		/// Checks that a Watch viking owing its wake-up jobs on watch eats from a chest before taking its post only when
		/// it's wounded or out of food
		/// </summary>
		[Fact]
		public void WatchEatsBeforeItsPostOnlyWhenWoundedOrUnfed()
		{
			Assert.True(VillageLife.WatchEatsFirst(true, true));
			Assert.True(VillageLife.WatchEatsFirst(false, false));
			Assert.True(VillageLife.WatchEatsFirst(true, false));
			Assert.False(VillageLife.WatchEatsFirst(false, true));
		}

		/// <summary>
		/// Checks that a Watch viking owing its wake-up jobs on watch fills its quiver before taking its post only when
		/// it has fewer than the 40 arrows it needs
		/// </summary>
		[Fact]
		public void WatchFillsItsQuiverBeforeItsPostOnlyWhenShort()
		{
			Assert.True(VillageLife.WatchFillsQuiverFirst(0));
			Assert.True(VillageLife.WatchFillsQuiverFirst(39));
			Assert.False(VillageLife.WatchFillsQuiverFirst(40));
			Assert.False(VillageLife.WatchFillsQuiverFirst(100));
		}

		/// <summary>
		/// Checks that the game minutes a Watch viking's job ahead of its post took are counted within a day and on past
		/// midnight
		/// </summary>
		[Fact]
		public void GameMinutesGoOnPastMidnight()
		{
			Assert.Equal(60f, VillageLife.GameMinutesBetween(0.5f, 0.5f + 1f / 24f), 2);
			Assert.Equal(40f, VillageLife.GameMinutesBetween(1f - 20f / 1440f, 20f / 1440f), 2);
			Assert.Equal(0f, VillageLife.GameMinutesBetween(0.25f, 0.25f), 2);
		}
	}
}
