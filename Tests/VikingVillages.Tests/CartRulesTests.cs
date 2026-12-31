using System.Collections.Generic;
using UnityEngine;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules of a village's cart - which villages keep one, what becomes of it wherever it ends up, which sides
	/// of a house it's parked beside, and how a quest loads it
	/// </summary>
	public class CartRulesTests
	{
		private const double Day = 1800.0;

		/// <summary>
		/// The weight of each item the loading tests use - heavy ore, wood, and light trophies and feathers
		/// </summary>
		private static readonly Dictionary<string, float> Weights = new Dictionary<string, float>
		{
			{ "Ore", 10f },
			{ "Wood", 2f },
			{ "Trophy", 1f },
			{ "Feather", 0.1f }
		};

		/// <summary>
		/// How many of each item the loading tests use make a stack
		/// </summary>
		private static readonly Dictionary<string, int> Stacks = new Dictionary<string, int>
		{
			{ "Ore", 30 },
			{ "Wood", 50 },
			{ "Trophy", 20 },
			{ "Feather", 100 }
		};

		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.BlackForest, true)]
		[InlineData(ResourceBook.Swamp, true)]
		[InlineData(ResourceBook.Mountain, true)]
		[InlineData(ResourceBook.Plains, true)]
		[InlineData(ResourceBook.Mistlands, true)]
		[InlineData(ResourceBook.AshLands, false)]
		[InlineData(ResourceBook.DeepNorth, true)]
		public void MeadowsAndAshlandsKeepNoCart(int biome, bool expected)
		{
			Assert.Equal(expected, CartRules.Allowed(biome));
		}

		/// <summary>
		/// Checks that a vikings' cart is shut only where both the ground and any village it's by are easier than its load
		/// </summary>
		/// <param name="load">The biome its load comes from</param>
		/// <param name="village">The biome of the village it's by, or -1</param>
		/// <param name="ground">The biome it stands in</param>
		/// <param name="expected">Whether it's shut</param>
		[Theory]
		[InlineData(ResourceBook.AshLands, -1, ResourceBook.Mistlands, true)]
		[InlineData(ResourceBook.AshLands, -1, ResourceBook.AshLands, false)]
		[InlineData(ResourceBook.Swamp, -1, ResourceBook.Plains, false)]
		[InlineData(ResourceBook.BlackForest, ResourceBook.BlackForest, ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.Plains, ResourceBook.Swamp, ResourceBook.Meadows, true)]
		[InlineData(ResourceBook.Meadows, -1, ResourceBook.Meadows, false)]
		public void ShutInAnEasierBiomeThanItsLoad(int load, int village, int ground, bool expected)
		{
			Assert.Equal(expected, CartRules.Shut(load, village, ground));
		}

		/// <summary>
		/// Checks that a cart kept from a player names whose it is, or the vikings when none of them is near
		/// </summary>
		[Fact]
		public void ShutCartNamesItsOwner()
		{
			Assert.Equal("Alice does not want to share this with you.", CartRules.ShutRefusal("Alice"));
			Assert.Equal("The Vikings do not want to share this with you.", CartRules.ShutRefusal(null));
		}

		/// <summary>
		/// Checks that only a click that leaves something of the player's in a vikings' cart counts as putting it in
		/// </summary>
		/// <param name="holding">Whether an item is held</param>
		/// <param name="heldFromCart">Whether the item held is the cart's</param>
		/// <param name="onCart">Whether the click is on the cart's side</param>
		/// <param name="moving">Whether the click moves the item clicked to the other side</param>
		/// <param name="swaps">Whether the item held trades places with the one clicked</param>
		/// <param name="expected">Whether it puts something in the cart</param>
		[Theory]
		// Letting go of the player's item over the cart, on an empty slot or a filled one
		[InlineData(true, false, true, false, false, true)]
		[InlineData(true, false, true, false, true, true)]
		// Letting go of the cart's item over the player's side, which only a swap makes put something in
		[InlineData(true, true, false, false, false, false)]
		[InlineData(true, true, false, false, true, true)]
		// Moving things around inside the cart, or inside the player's own inventory
		[InlineData(true, true, true, false, true, false)]
		[InlineData(true, false, false, false, true, false)]
		// Moving an item across from the player's side, then from the cart's
		[InlineData(false, false, false, true, false, true)]
		[InlineData(false, false, true, true, false, false)]
		// Picking an item up on either side
		[InlineData(false, false, false, false, false, false)]
		[InlineData(false, false, true, false, false, false)]
		public void OnlyWhatEndsUpInTheCartIsPutIn(bool holding, bool heldFromCart, bool onCart, bool moving, bool swaps, bool expected)
		{
			Assert.Equal(expected, CartRules.PutsIn(holding, heldFromCart, onCart, moving, swaps));
		}

		/// <summary>
		/// Checks that a whole stack trades places with an item it can't be stacked with, and that part of one, or one let
		/// go of over nothing, itself or its own kind, doesn't
		/// </summary>
		[Fact]
		public void OnlyAWholeStackSwapsWithWhatItCantStackWith()
		{
			ItemDrop.ItemData wood = Item("Wood", 20, 50, 1, 1);
			Assert.False(CartRules.Swaps(wood, 20, null));
			Assert.False(CartRules.Swaps(wood, 20, wood));
			Assert.False(CartRules.Swaps(wood, 20, Item("Wood", 5, 50, 1, 1)));
			Assert.True(CartRules.Swaps(wood, 20, Item("Stone", 5, 50, 1, 1)));
			Assert.False(CartRules.Swaps(wood, 10, Item("Stone", 5, 50, 1, 1)));
			Assert.True(CartRules.Swaps(Item("Axe", 1, 1, 1, 4), 1, Item("Axe", 1, 1, 1, 4)));
			Assert.True(CartRules.Swaps(Item("Arrow", 5, 100, 1, 4), 5, Item("Arrow", 5, 100, 2, 4)));
		}

		/// <summary>
		/// Makes an item for the swapping tests
		/// </summary>
		/// <param name="name">Its name</param>
		/// <param name="stack">How many of it there are</param>
		/// <param name="maxStack">How many make a full stack</param>
		/// <param name="quality">Its quality</param>
		/// <param name="maxQuality">The highest quality it comes in</param>
		/// <returns>The item</returns>
		private static ItemDrop.ItemData Item(string name, int stack, int maxStack, int quality, int maxQuality)
		{
			ItemDrop.ItemData item = new ItemDrop.ItemData();
			item.m_shared = new ItemDrop.ItemData.SharedData();
			item.m_shared.m_name = name;
			item.m_shared.m_maxStackSize = maxStack;
			item.m_shared.m_maxQuality = maxQuality;
			item.m_stack = stack;
			item.m_quality = quality;
			return(item);
		}

		[Fact]
		public void AVillageThatKeepsNoneHasNone()
		{
			Assert.Equal(CartRules.CartState.None, CartRules.Decide(false, false, true, true, false, true, true, 0, Day));
		}

		[Fact]
		public void NoCartNotedIsMissing()
		{
			Assert.Equal(CartRules.CartState.Missing, CartRules.Decide(true, false, false, false, false, false, false, 0, Day));
		}

		[Fact]
		public void ACartOutOnAQuestIsntMissing()
		{
			Assert.Equal(CartRules.CartState.OnQuest, CartRules.Decide(true, true, false, false, false, false, false, 0, Day));
		}

		[Fact]
		public void ACartUnknownWhereItWasLastSeenWasDestroyed()
		{
			Assert.Equal(CartRules.CartState.Missing, CartRules.Decide(true, false, true, false, true, false, false, 0, Day));
		}

		[Fact]
		public void ACartOutOfReachIsAwayUntilADayHasPassed()
		{
			Assert.Equal(CartRules.CartState.Away, CartRules.Decide(true, false, true, false, false, false, false, Day - 1, Day));
			Assert.Equal(CartRules.CartState.Away, CartRules.Decide(true, false, true, true, false, false, false, 10, Day));
			Assert.Equal(CartRules.CartState.Missing, CartRules.Decide(true, false, true, true, false, false, false, Day, Day));
		}

		[Fact]
		public void ALoadedCartIsHomeInsideAndAstrayOutside()
		{
			Assert.Equal(CartRules.CartState.Home, CartRules.Decide(true, false, true, true, false, true, true, 0, Day));
			Assert.Equal(CartRules.CartState.Astray, CartRules.Decide(true, false, true, true, false, true, false, 0, Day));
		}

		/// <summary>
		/// Checks that a quest takes a cart from home, or from beside a city where no one goes to fetch it, but leaves one
		/// that's being fetched, stands farther off or isn't there
		/// </summary>
		/// <param name="state">What the cart is up to, as a CartState</param>
		/// <param name="near">Whether it stands within the village's reach</param>
		/// <param name="fetched">Whether those who look after the cart go where it stands</param>
		/// <param name="expected">Whether the quest takes it</param>
		[Theory]
		[InlineData(CartRules.CartState.Home, true, true, true)]
		[InlineData(CartRules.CartState.Astray, true, false, true)]
		[InlineData(CartRules.CartState.Astray, true, true, false)]
		[InlineData(CartRules.CartState.Astray, false, false, false)]
		[InlineData(CartRules.CartState.OnQuest, true, false, false)]
		[InlineData(CartRules.CartState.Missing, true, false, false)]
		public void AQuestTakesACartNoOneFetches(object state, bool near, bool fetched, bool expected)
		{
			Assert.Equal(expected, CartRules.QuestTakes((CartRules.CartState)state, near, fetched));
		}

		/// <summary>
		/// Checks that the village's own cart is fetched home with whatever it holds, and emptied only there
		/// </summary>
		/// <param name="inside">Whether it stands in the village</param>
		/// <param name="holds">Whether it holds anything</param>
		/// <param name="unload">Whether what it holds is marked to be put away</param>
		/// <param name="expected">What the vikings do with it, as a CartWork</param>
		[Theory]
		[InlineData(false, true, true, CartRules.CartWork.Fetch)]
		[InlineData(false, false, false, CartRules.CartWork.Fetch)]
		[InlineData(true, true, true, CartRules.CartWork.Unload)]
		[InlineData(true, false, false, CartRules.CartWork.Leave)]
		public void TheVillagesOwnCartIsFetchedHomeAndEmptiedThere(bool inside, bool holds, bool unload, object expected)
		{
			Assert.Equal(expected, CartRules.WorkFor(true, inside, holds, unload, false, false));
		}

		/// <summary>
		/// Checks that an old cart is emptied wherever it stands, then taken down there
		/// </summary>
		/// <param name="inside">Whether it stands in the village</param>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AnOldCartIsEmptiedThenTakenDownWhereItStands(bool inside)
		{
			Assert.Equal(CartRules.CartWork.Unload, CartRules.WorkFor(false, inside, true, true, false, false));
			Assert.Equal(CartRules.CartWork.TakeDown, CartRules.WorkFor(false, inside, false, false, false, false));
			Assert.Equal(CartRules.CartWork.TakeDown, CartRules.WorkFor(false, inside, false, true, false, false));
		}

		/// <summary>
		/// Checks that an old cart holding something not marked to be put away is neither emptied nor taken down
		/// </summary>
		[Fact]
		public void AnOldCartWithALoadThatIsntTheVillagesIsLeft()
		{
			Assert.Equal(CartRules.CartWork.Leave, CartRules.WorkFor(false, false, true, false, false, false));
		}

		/// <summary>
		/// Checks that a cart someone is pulling is left to them, whosever and wherever it is
		/// </summary>
		/// <param name="own">Whether it's the village's own</param>
		/// <param name="inside">Whether it stands in the village</param>
		[Theory]
		[InlineData(true, true)]
		[InlineData(true, false)]
		[InlineData(false, true)]
		[InlineData(false, false)]
		public void ACartBeingPulledIsLeft(bool own, bool inside)
		{
			Assert.Equal(CartRules.CartWork.Leave, CartRules.WorkFor(own, inside, true, true, true, false));
			Assert.Equal(CartRules.CartWork.Leave, CartRules.WorkFor(own, inside, false, false, true, false));
		}

		/// <summary>
		/// Checks that a cart a living viking let go of on its way home is left to it until it stands in the village
		/// </summary>
		[Fact]
		public void ACartALivingVikingBringsIsLeftUntilItsHome()
		{
			Assert.Equal(CartRules.CartWork.Leave, CartRules.WorkFor(false, false, true, true, false, true));
			Assert.Equal(CartRules.CartWork.Leave, CartRules.WorkFor(false, false, false, false, false, true));
			Assert.Equal(CartRules.CartWork.Unload, CartRules.WorkFor(false, true, true, true, false, true));
		}

		[Fact]
		public void TheBackOfTheHouseComesFirstThenItsSides()
		{
			List<Vector2> sides = CartRules.Sides(new Vector2(0f, 3f), true);
			Assert.Equal(3, sides.Count);
			AssertNear(new Vector2(0f, -1f), sides[0]);
			AssertNear(new Vector2(-1f, 0f), sides[1]);
			AssertNear(new Vector2(1f, 0f), sides[2]);
		}

		[Fact]
		public void TheRightSideCanComeBeforeTheLeft()
		{
			List<Vector2> sides = CartRules.Sides(new Vector2(0f, 1f), false);
			AssertNear(new Vector2(1f, 0f), sides[1]);
			AssertNear(new Vector2(-1f, 0f), sides[2]);
		}

		[Fact]
		public void TheDoorsSideIsNeverTried()
		{
			foreach (Vector2 side in CartRules.Sides(new Vector2(2f, 0f), true))
			{
				Assert.True(Vector2.Dot(side, new Vector2(1f, 0f)) < 0.5f);
			}
		}

		[Fact]
		public void AHouseWithNoDoorHasEverySideTried()
		{
			List<Vector2> sides = CartRules.Sides(Vector2.zero, true);
			Assert.Equal(4, sides.Count);
		}

		[Fact]
		public void OnASlopeTheCartFacesAcrossItFirst()
		{
			// The ground rises to the east, so the cart's length runs north and south
			float[] headings = CartRules.Headings(new Vector2(0.3f, 0f), 77f);
			Assert.Equal(4, headings.Length);
			Assert.Equal(0f, Mathf.DeltaAngle(headings[0], 0f) % 180f, 3);
			// The ground rises to the north, so the cart's length runs east and west
			float[] north = CartRules.Headings(new Vector2(0f, 0.3f), 77f);
			Assert.Equal(0f, Mathf.DeltaAngle(north[0], 90f) % 180f, 3);
		}

		[Fact]
		public void TheCartsLengthStaysLevelAlongTheSlope()
		{
			Vector2 rise = new Vector2(0.2f, -0.4f);
			float yaw = CartRules.Headings(rise, 0f)[0] * Mathf.Deg2Rad;
			Vector2 forward = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
			Assert.Equal(0f, Vector2.Dot(forward, rise), 3);
		}

		[Fact]
		public void FlatGroundStartsFromTheSetHeadingAndGoesRound()
		{
			float[] headings = CartRules.Headings(new Vector2(0.01f, 0.01f), 350f);
			Assert.Equal(new[] { 350f, 35f, 80f, 125f }, headings);
		}

		[Theory]
		[InlineData(0f, 1f, "north")]
		[InlineData(1f, 0f, "east")]
		[InlineData(0f, -1f, "south")]
		[InlineData(-1f, 0f, "west")]
		[InlineData(-1f, -1f, "southwest")]
		[InlineData(0.2f, 1f, "north")]
		public void DirectionsAreNamedByTheNearestCompassPoint(float x, float y, string expected)
		{
			Assert.Equal(expected, CartRules.Compass(new Vector2(x, y)));
		}

		[Fact]
		public void MissesAreCountedByWhy()
		{
			CartRules.SpotMisses misses = new CartRules.SpotMisses("north side");
			misses.Note(CartRules.SpotMiss.Door);
			misses.NoteGround(true, 3f, 0.5f, false, 0, new List<string>());
			misses.NoteGround(false, 0.82f, 0.5f, false, 0, new List<string>());
			misses.NoteGround(false, 0.3f, 0.5f, false, 0, new List<string> { "piece_chest_barrel" });
			misses.NoteGround(false, 0.2f, 0.5f, true, 1, new List<string> { "piece_chest_barrel", "the ground" });
			Assert.Equal(5, misses.Tried);
			Assert.Equal(1, misses.Door);
			Assert.Equal(1, misses.InHouse);
			Assert.Equal(1, misses.Steep);
			Assert.Equal(2, misses.Blocked);
			// A spot in a house isn't looked at further, so its ground isn't the flattest
			Assert.Equal(0.2f, misses.Flattest, 3);
			Assert.Equal("north side: 5 tries - 1 too near a door, 1 in a house, 1 too steep, flattest 0.20m, 1 on painted ground, 1 with something growing or lying there, 2 with something that can't be cleared in the way (piece_chest_barrel x2, the ground x1)", misses.Describe());
		}

		[Fact]
		public void APlaceWithNoSpotsTriedSaysSo()
		{
			Assert.Equal("open ground: no spots tried", new CartRules.SpotMisses("open ground").Describe());
		}

		[Fact]
		public void TheCartStandsPastTheWallsAndItsGap()
		{
			Assert.Equal(6.6f, CartRules.SideDistance(4f, 0.6f, 2f), 3);
		}

		[Fact]
		public void ASpotNearADoorBlocksIt()
		{
			List<Vector2> doors = new List<Vector2> { new Vector2(0f, 0f), new Vector2(10f, 0f) };
			Assert.True(CartRules.BlocksDoor(new Vector2(9f, 0f), doors, 2f));
			Assert.False(CartRules.BlocksDoor(new Vector2(5f, 0f), doors, 2f));
			Assert.False(CartRules.BlocksDoor(new Vector2(5f, 0f), new List<Vector2>(), 2f));
		}

		[Fact]
		public void AnEmptyCartDoesntSlowTheTrip()
		{
			Assert.Equal(1f, CartRules.Slowdown(0f), 3);
			Assert.Equal(1f + CartRules.FullSlowdown, CartRules.Slowdown(CartRules.FullWeight), 3);
			Assert.True(CartRules.Slowdown(CartRules.FullWeight * 100f) <= 1.5f);
		}

		/// <summary>
		/// Checks that a road home takes as long at the pace the trip is given as the village works out - the cart's
		/// slowdown counted once, with Moder's power and without, and nothing changed with no cart
		/// </summary>
		/// <param name="load">The weight in the cart, 0 for none</param>
		/// <param name="moder">Whether one of them knows Moder's power</param>
		[Theory]
		[InlineData(0f, false)]
		[InlineData(0f, true)]
		[InlineData(401f, false)]
		[InlineData(800f, false)]
		[InlineData(800f, true)]
		public void ACartSlowsTheRoadHomeOnce(float load, bool moder)
		{
			TravelRoad road = new TravelRoad();
			road.Add(Vector3.zero, TravelLeg.Foot);
			road.Add(new Vector3(2000f, 0f, 0f), TravelLeg.Foot);
			float plain = road.TotalSeconds(10f);
			PowerTimeline powers = new PowerTimeline(new List<PowerTimeline.User> { new PowerTimeline.User { Known = (moder ? 1 << VikingPowers.Moder : 0), Ready = 0f } });
			float slowed = plain * CartRules.Slowdown(load);
			float guessed = powers.Stretch(VikingPowers.Moder, 0f, slowed, 1.1f);
			float pace = guessed / slowed;
			TravelJourney journey = new TravelJourney { BoatSpeed = 10f };
			journey.AddRoad(road, false, true, CartRules.PaceHome(pace, load));
			Assert.Equal(guessed, journey.TotalSeconds(), 2);
			if (load == 0f)
			{
				Assert.Equal(pace, CartRules.PaceHome(pace, load));
			}
		}

		/// <summary>
		/// Checks that a quest pulling a full cart home works less for its slower road, and is still home before night
		/// </summary>
		[Fact]
		public void AFullCartIsHomeBeforeNight()
		{
			double left = (3f + DayClock.Unscaled(12f / 24f)) * 1800.0;
			float back = 100f * CartRules.PaceHome(1f, CartRules.FullWeight);
			float work = QuestRules.WorkOnRoad(QuestKind.ChopTrees, 2000f, left, 100f + back, 1800L);
			Assert.True(work > 0f);
			Assert.Equal(QuestRules.WorkOnRoad(QuestKind.ChopTrees, 2000f, left, 200f, 1800L) - 25f, work, 1);
			Assert.Equal(0f, QuestRules.UntilMorning(left + 100f + work + back, 1800L));
		}

		[Theory]
		[InlineData(1, 1)]
		[InlineData(20, 1)]
		[InlineData(50, 2)]
		[InlineData(100, 5)]
		[InlineData(999, 5)]
		public void LightThingsGoInSmallStacks(int maxStack, int expected)
		{
			Assert.Equal(expected, CartRules.SmallStack(maxStack));
		}

		[Fact]
		public void TheCartsRoomIsSharedOutAmongTheVikings()
		{
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 100f, FreeSlots = 4 }, new CarrySpace { WeightRoom = 50f, FreeSlots = 2 } };
			List<CarrySpace> pooled = CartRules.Pooled(spaces, 7);
			Assert.Equal(100f + CartRules.FullWeight / 4f, pooled[0].WeightRoom, 3);
			Assert.Equal(50f + CartRules.FullWeight / 4f, pooled[1].WeightRoom, 3);
			Assert.Equal(8, pooled[0].FreeSlots);
			Assert.Equal(5, pooled[1].FreeSlots);
			Assert.Equal(100f, spaces[0].WeightRoom);
		}

		[Fact]
		public void TheCartIsntNeededWhenTheVikingsCarryEverything()
		{
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Ore", 5) };
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 300f, FreeSlots = 10 } };
			List<Dictionary<string, int>> shares = CartRules.ShareWithCart(found, "Ore", spaces, 18, WeightOf, StackOf, out Dictionary<string, int> cart);
			Assert.Equal(5, shares[0]["Ore"]);
			Assert.Empty(cart);
		}

		[Fact]
		public void VikingsCarryTheHeaviestThingsFirst()
		{
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Trophy", 10), new KeyValuePair<string, int>("Ore", 10) };
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 100f, FreeSlots = 10 } };
			List<Dictionary<string, int>> shares = CartRules.ShareWithCart(found, "", spaces, 18, WeightOf, StackOf, out Dictionary<string, int> cart);
			Assert.Equal(10, shares[0]["Ore"]);
			Assert.False(shares[0].ContainsKey("Trophy"));
			Assert.Equal(1, cart["Trophy"]);
		}

		[Fact]
		public void TheCartTakesHeavyThingsToHalfItsWeightThenLightOnesInSmallStacks()
		{
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Ore", 200), new KeyValuePair<string, int>("Trophy", 10), new KeyValuePair<string, int>("Feather", 40) };
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 0f, FreeSlots = 0 } };
			CartRules.ShareWithCart(found, "Ore", spaces, 18, WeightOf, StackOf, out Dictionary<string, int> cart);
			Assert.Equal((int)(CartRules.FullWeight / 2f / 10f), cart["Ore"]);
			Assert.Equal(1, cart["Trophy"]);
			Assert.Equal(CartRules.SmallStack(100), cart["Feather"]);
			Assert.True(CartRules.WeightOf(cart, WeightOf) <= CartRules.FullWeight);
		}

		[Theory]
		[InlineData(ResourceBook.Meadows, false)]
		[InlineData(ResourceBook.BlackForest, false)]
		[InlineData(ResourceBook.Swamp, true)]
		[InlineData(ResourceBook.Mountain, true)]
		[InlineData(ResourceBook.Plains, false)]
		[InlineData(ResourceBook.Mistlands, true)]
		[InlineData(ResourceBook.DeepNorth, false)]
		public void SwampsMountainsAndMistlandsAreRoughForACart(int biome, bool expected)
		{
			Assert.Equal(expected, CartRules.Rough(biome));
		}

		[Fact]
		public void FoodComesFirstAndTrophiesLast()
		{
			int food = CartRules.LootRank(true, false, false);
			int wood = CartRules.LootRank(false, true, false);
			int other = CartRules.LootRank(false, false, false);
			int trophy = CartRules.LootRank(false, false, true);
			Assert.True(food < wood);
			Assert.True(wood < other);
			Assert.True(other < trophy);
		}

		[Fact]
		public void TheCartRunsOutOfSlots()
		{
			List<KeyValuePair<string, int>> found = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Wood", 500) };
			List<CarrySpace> spaces = new List<CarrySpace> { new CarrySpace { WeightRoom = 0f, FreeSlots = 0 } };
			CartRules.ShareWithCart(found, "Wood", spaces, 2, WeightOf, StackOf, out Dictionary<string, int> cart);
			Assert.Equal(100, cart["Wood"]);
		}

		/// <summary>
		/// Gets a test item's weight
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>Its weight</returns>
		private static float WeightOf(string item)
		{
			return(Weights[item]);
		}

		/// <summary>
		/// Gets how many of a test item make a stack
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>The stack size</returns>
		private static int StackOf(string item)
		{
			return(Stacks[item]);
		}

		/// <summary>
		/// Checks two directions are the same, give or take rounding
		/// </summary>
		/// <param name="expected">The direction expected</param>
		/// <param name="actual">The direction found</param>
		private static void AssertNear(Vector2 expected, Vector2 actual)
		{
			Assert.True((expected - actual).magnitude < 0.001f, "Expected " + expected + " but got " + actual);
		}
	}
}
