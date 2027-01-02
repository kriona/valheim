using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the eitr food a harbor makes and keeps for its mages (see HarborMageFood)
	/// </summary>
	public class HarborMageFoodTests
	{
		/// <summary>
		/// A day's length, and how long a seeker aspic and a porridge last, in seconds
		/// </summary>
		private const float Day = 1800f;
		private const float AspicBurn = 1800f;
		private const float PorridgeBurn = 1500f;

		/// <summary>
		/// Makes an item to check a chest's room for
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <returns>The item, in stacks of 10</returns>
		private static CityChests.Facts Item(string prefab)
		{
			return(new CityChests.Facts { Prefab = prefab, MaxStack = 10, Group = CityChests.Group.Food });
		}

		/// <summary>
		/// Checks that a harbor keeps 3 days of each food for its mages, none without any, and that a new one starts with
		/// what 3 mages take
		/// </summary>
		[Fact]
		public void KeepsThreeDaysForEachMage()
		{
			Assert.Equal(HarborMageFood.StartingAspic, HarborMageFood.Kept(CityFood.SeekerAspic, 3, Day, AspicBurn));
			Assert.Equal(HarborMageFood.StartingPorridge, HarborMageFood.Kept(CityFood.Porridge, 3, Day, PorridgeBurn));
			Assert.Equal(0, HarborMageFood.Kept(CityFood.SeekerAspic, 0, Day, AspicBurn));
			Assert.Equal(0, HarborMageFood.Kept(CityFood.CookedSeekerMeat, 3, Day, AspicBurn));
			Assert.Equal(2f, HarborMageFood.Eaten(CityFood.Porridge, 1f, 1, Day, PorridgeBurn), 0.01f);
		}

		/// <summary>
		/// Checks that the room for a food is what the mages lack of it, no more than their chest takes, and what the feasts
		/// lack, which is made with no mages too
		/// </summary>
		/// <param name="room">How many more the mages' chest has room for</param>
		/// <param name="kept">How many are kept for the mages</param>
		/// <param name="held">How many their chest holds</param>
		/// <param name="feastShort">How many the feasts lack</param>
		/// <param name="expected">The room</param>
		[Theory]
		[InlineData(80, 18, 0, 0, 18)]
		[InlineData(62, 18, 18, 4, 4)]
		[InlineData(75, 18, 5, 4, 17)]
		[InlineData(50, 18, 30, 4, 4)]
		[InlineData(3, 18, 5, 0, 3)]
		[InlineData(80, 0, 0, 10, 10)]
		[InlineData(80, 0, 0, 0, 0)]
		public void MakesWhatTheMagesAndFeastsLack(int room, int kept, int held, int feastShort, int expected)
		{
			Assert.Equal(expected, HarborMageFood.Room(room, kept, held, feastShort));
		}

		/// <summary>
		/// Checks that the feasts' porridge is made first, and then whichever food the mages have fewer days of
		/// </summary>
		[Fact]
		public void MakesTheFeastsPorridgeFirst()
		{
			Assert.Equal(CityFood.Porridge, HarborMageFood.First(1, 0f, 3f));
			Assert.Equal(CityFood.SeekerAspic, HarborMageFood.First(0, 1f, 2f));
			Assert.Equal(CityFood.Porridge, HarborMageFood.First(0, 2f, 1f));
		}

		/// <summary>
		/// Checks that only seeker aspic leaves royal jelly for the feasts, as much as the porridge they lack takes
		/// </summary>
		[Fact]
		public void AspicLeavesTheFeastsTheirJelly()
		{
			Assert.Equal(8, HarborMageFood.LeftForFeasts(CityFood.SeekerAspic, HarborMines.RoyalJelly, 4, 2));
			Assert.Equal(0, HarborMageFood.LeftForFeasts(CityFood.SeekerAspic, HarborMines.RoyalJelly, 0, 2));
			Assert.Equal(0, HarborMageFood.LeftForFeasts(CityFood.SeekerAspic, CityFood.SeekerMeat, 4, 2));
			Assert.Equal(0, HarborMageFood.LeftForFeasts(CityFood.Porridge, HarborMines.RoyalJelly, 4, 2));
		}

		/// <summary>
		/// Checks that a harbor's mage takes a day of eitr food on waking and none of the others' food, with seeker meat for
		/// its health food only while there are no feasts, and that a Plains city's mage takes its city's food
		/// </summary>
		[Fact]
		public void MagesTakeTheirOwnFood()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.HarborFeast, CityFood.Diet.Harbor })
			{
				Assert.Equal(2, CityRestock.Kept(CityFood.SeekerAspic, false, Day, AspicBurn, diet, true));
				Assert.Equal(2, CityRestock.Kept(CityFood.Porridge, false, Day, PorridgeBurn, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.Porridge, false, Day, PorridgeBurn, diet));
				Assert.Equal(0, CityRestock.Kept(CityFood.CookedFish, false, Day, 1200f, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.CookedHareMeat, false, Day, 1200f, diet, true));
				Assert.Equal(CityRestock.MeadKept, CityRestock.Kept(CityBrewing.HarborHealingMead, false, Day, 0f, diet, true));
			}
			Assert.Equal(0, CityRestock.Kept(CityFood.CookedSeekerMeat, false, Day, Day, CityFood.Diet.HarborFeast, true));
			Assert.Equal(2, CityRestock.Kept(CityFood.CookedSeekerMeat, false, Day, Day, CityFood.Diet.Harbor, true));
			Assert.Equal(1, CityRestock.Wanted(CityFood.SeekerAspic, false, Day, AspicBurn, 1, 10, CityFood.Diet.HarborFeast, true));
			Assert.Equal(3, CityRestock.Kept("OnionSoup", false, Day, 1200f, CityFood.Diet.Feast, true));
		}

		/// <summary>
		/// Checks that the mages' chest has room for 3 days of each food for every Viking of a harbor who can be a mage,
		/// beside its wood, and that a Plains city's keeps none of it
		/// </summary>
		[Fact]
		public void ChestHoldsEnoughForEveryMage()
		{
			CityChests.Kept[] role = CityChests.RoleFrom(HarborMageFood.Chest, CityKind.Harbor);
			int most = 0;
			foreach (CityProfessions.Role viking in CityKindTests.Fill(CityKind.Harbor))
			{
				most += ((!viking.Dvergr && CityGear.MayBeMage(viking.Profession)) ? 1 : 0);
			}
			Assert.True(most >= 3);
			foreach (string food in HarborMageFood.Foods)
			{
				CityChests.Kept kept = CityChests.KeptBy(role, Item(food));
				Assert.NotNull(kept);
				Assert.True(CityChests.Limit(role, kept, 24, 10) >= HarborMageFood.Kept(food, most, Day, PorridgeBurn), food);
				Assert.Null(CityChests.KeptBy(CityChests.RoleFrom(HarborMageFood.Chest), Item(food)));
			}
			Assert.Equal(200, CityChests.WoodShort(role, 0, out bool _));
			Assert.True((200 / 50) + (HarborMageFood.Foods.Length * HarborMageFood.Slots) <= 24);
		}

		/// <summary>
		/// Checks that a new harbor's chest starts with wood and the mages' food, and a Plains city's with none of the food
		/// </summary>
		[Fact]
		public void StartsWithTheMagesFood()
		{
			CityStock.Chest chest = new CityStock.Chest { Role = HarborMageFood.Chest };
			chest.Entries.AddRange(CityStock.Buildings["Cookhouse"][5]);
			Assert.Contains(CityStock.EntriesFor(CityKind.Harbor, chest), (CityStock.Entry entry) => entry.Item == "Wood" && entry.Count == 50);
			Assert.Contains(CityStock.EntriesFor(CityKind.Harbor, chest), (CityStock.Entry entry) => entry.Item == CityFood.SeekerAspic && entry.Count == HarborMageFood.StartingAspic);
			Assert.Contains(CityStock.EntriesFor(CityKind.Harbor, chest), (CityStock.Entry entry) => entry.Item == CityFood.Porridge && entry.Count == HarborMageFood.StartingPorridge);
			Assert.DoesNotContain(CityStock.EntriesFor(CityKind.Plains, chest), (CityStock.Entry entry) => HarborMageFood.Is(entry.Item));
		}
	}
}
