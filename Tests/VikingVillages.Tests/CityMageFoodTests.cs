using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the eitr food the cities past the Plains make and keep for their mages (see CityMageFood)
	/// </summary>
	public class CityMageFoodTests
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
		/// Checks that a city keeps 3 days of each food for its mages, none without any, and that a new one starts with what
		/// 3 mages take
		/// </summary>
		[Fact]
		public void KeepsThreeDaysForEachMage()
		{
			Assert.Equal(CityMageFood.StartingAspic, CityMageFood.Kept(CityFood.SeekerAspic, 3, Day, AspicBurn));
			Assert.Equal(CityMageFood.StartingPorridge, CityMageFood.Kept(CityFood.Porridge, 3, Day, PorridgeBurn));
			Assert.Equal(CityMageFood.StartingGreens, CityMageFood.Kept(CityFood.MarinatedGreens, 3, Day, AspicBurn));
			Assert.Equal(CityMageFood.StartingBroth, CityMageFood.Kept(CityFood.BerryBroth, 3, Day, PorridgeBurn));
			Assert.Equal(CityMageFood.StartingPancakes, CityMageFood.Kept(CityFood.OvenPancake, 3, Day, AspicBurn));
			Assert.Equal(CityMageFood.StartingMeatballs, CityMageFood.Kept(CityFood.Meatballs, 3, Day, PorridgeBurn));
			Assert.Equal(0, CityMageFood.Kept(CityFood.SeekerAspic, 0, Day, AspicBurn));
			Assert.Equal(0, CityMageFood.Kept(CityFood.CookedSeekerMeat, 3, Day, AspicBurn));
			Assert.Equal(2f, CityMageFood.Eaten(CityFood.Porridge, 1f, 1, Day, PorridgeBurn), 0.01f);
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
			Assert.Equal(expected, CityMageFood.Room(room, kept, held, feastShort));
		}

		/// <summary>
		/// Checks that what the feasts take is made first, and then whichever food the mages have fewer days of, ahead of
		/// the city's other meals
		/// </summary>
		[Fact]
		public void MakesTheFeastsFoodFirst()
		{
			Assert.Equal(CityFood.Porridge, CityMageFood.First(CityKind.Mistlands, 1, (string food) => 3f));
			Assert.Equal(CityFood.SeekerAspic, CityMageFood.First(CityKind.Mistlands, 0, (string food) => ((food == CityFood.SeekerAspic) ? 1f : 2f)));
			Assert.Equal(CityFood.Porridge, CityMageFood.First(CityKind.Mistlands, 0, (string food) => ((food == CityFood.SeekerAspic) ? 2f : 1f)));
			Assert.Equal(CityFood.ScorchingMedley, CityMageFood.First(CityKind.Ashlands, 1, (string food) => 0f));
			Assert.Equal(CityFood.MarinatedGreens, CityMageFood.First(CityKind.Ashlands, 0, (string food) => ((food == CityFood.MarinatedGreens) ? 1f : 2f)));
			Assert.Null(CityMageFood.ForFeasts(CityKind.DeepNorth));
			Assert.Equal(CityFood.OvenPancake, CityMageFood.First(CityKind.DeepNorth, 0, (string food) => ((food == CityFood.OvenPancake) ? 1f : 2f)));
			Assert.Null(CityMageFood.First(CityKind.Plains, 0, (string food) => 0f));
			float first = CityMageFood.ExtraFeeds(CityFood.ScorchingMedley, CityFood.ScorchingMedley, CityKind.Ashlands);
			float mages = CityMageFood.ExtraFeeds(CityFood.BerryBroth, CityFood.ScorchingMedley, CityKind.Ashlands);
			Assert.True(first > mages && mages > 0f);
			Assert.Equal(0f, CityMageFood.ExtraFeeds(CityFood.OnionSoup, CityFood.ScorchingMedley, CityKind.Ashlands));
			Assert.Equal(0f, CityMageFood.ExtraFeeds(CityFood.OnionSoup, null, CityKind.Plains));
		}

		/// <summary>
		/// Checks that only the mages' food leaves the feasts their ingredients, as much as the food the feasts lack and
		/// the feasts themselves take, a whole craft at a time
		/// </summary>
		[Fact]
		public void MagesLeaveTheFeastsTheirIngredients()
		{
			Assert.True(CityMageFood.LeavesForFeasts(CityFood.SeekerAspic, CityKind.Mistlands));
			Assert.False(CityMageFood.LeavesForFeasts(CityFood.Porridge, CityKind.Mistlands));
			Assert.True(CityMageFood.LeavesForFeasts(CityFood.BerryBroth, CityKind.Ashlands));
			Assert.False(CityMageFood.LeavesForFeasts(CityFood.ScorchingMedley, CityKind.Ashlands));
			Assert.False(CityMageFood.LeavesForFeasts(CityFood.OnionSoup, CityKind.Ashlands));
			Assert.True(CityMageFood.LeavesForFeasts(CityFood.Meatballs, CityKind.DeepNorth));
			Assert.True(CityMageFood.LeavesForFeasts(CityFood.OvenPancake, CityKind.DeepNorth));
			Assert.False(CityMageFood.LeavesForFeasts(CityFood.OnionSoup, CityKind.Plains));
			Assert.Equal(8, CityMageFood.LeftForFeasts(4, 2, 1, 0, 0));
			Assert.Equal(6, CityMageFood.LeftForFeasts(4, 3, 3, 0, 0));
			Assert.Equal(10, CityMageFood.LeftForFeasts(0, 3, 3, 2, 5));
			Assert.Equal(0, CityMageFood.LeftForFeasts(0, 2, 1, 0, 5));
		}

		/// <summary>
		/// Checks that a harbor's mage takes a day of eitr food on waking and none of the others' food, with seeker meat for
		/// its health food only while there are no feasts, and that a Plains city's mage takes its city's food
		/// </summary>
		[Fact]
		public void MagesTakeTheirOwnFood()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.MistlandsFeast, CityFood.Diet.Mistlands })
			{
				Assert.Equal(2, CityRestock.Kept(CityFood.SeekerAspic, false, Day, AspicBurn, diet, true));
				Assert.Equal(2, CityRestock.Kept(CityFood.Porridge, false, Day, PorridgeBurn, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.Porridge, false, Day, PorridgeBurn, diet));
				Assert.Equal(0, CityRestock.Kept(CityFood.CookedFish, false, Day, 1200f, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.CookedHareMeat, false, Day, 1200f, diet, true));
				Assert.Equal(CityRestock.MeadKept, CityRestock.Kept(CityBrewing.HarborHealingMead, false, Day, 0f, diet, true));
			}
			Assert.Equal(0, CityRestock.Kept(CityFood.CookedSeekerMeat, false, Day, Day, CityFood.Diet.MistlandsFeast, true));
			Assert.Equal(2, CityRestock.Kept(CityFood.CookedSeekerMeat, false, Day, Day, CityFood.Diet.Mistlands, true));
			Assert.Equal(1, CityRestock.Wanted(CityFood.SeekerAspic, false, Day, AspicBurn, 1, 10, CityFood.Diet.MistlandsFeast, true));
			Assert.Equal(3, CityRestock.Kept("OnionSoup", false, Day, 1200f, CityFood.Diet.Feast, true));
		}

		/// <summary>
		/// Checks that an Ashlands city's mage takes its eitr food and the city's healing mead on waking, with asksvin tail
		/// only while there are no feasts
		/// </summary>
		[Fact]
		public void AshlandsMagesTakeTheirOwnFood()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.AshlandsFeast, CityFood.Diet.Ashlands })
			{
				Assert.Equal(2, CityRestock.Kept(CityFood.MarinatedGreens, false, Day, AspicBurn, diet, true));
				Assert.Equal(2, CityRestock.Kept(CityFood.BerryBroth, false, Day, PorridgeBurn, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.BerryBroth, false, Day, PorridgeBurn, diet));
				Assert.Equal(0, CityRestock.Kept(CityFood.SeekerAspic, false, Day, AspicBurn, diet, true));
				Assert.Equal(CityRestock.MeadKept, CityRestock.Kept(CityBrewing.HarborHealingMead, false, Day, 0f, diet, true));
			}
			Assert.Equal(0, CityRestock.Kept(CityFood.CookedAsksvin, false, Day, 1200f, CityFood.Diet.AshlandsFeast, true));
			Assert.Equal(3, CityRestock.Kept(CityFood.CookedAsksvin, false, Day, 1200f, CityFood.Diet.Ashlands, true));
		}

		/// <summary>
		/// Checks that a Deep North city's mage takes its eitr food on waking, with moose meat only while there are no
		/// feasts
		/// </summary>
		[Fact]
		public void DeepNorthMagesTakeTheirOwnFood()
		{
			foreach (CityFood.Diet diet in new[] { CityFood.Diet.DeepNorthFeast, CityFood.Diet.DeepNorth })
			{
				Assert.Equal(2, CityRestock.Kept(CityFood.OvenPancake, false, Day, AspicBurn, diet, true));
				Assert.Equal(2, CityRestock.Kept(CityFood.Meatballs, false, Day, PorridgeBurn, diet, true));
				Assert.Equal(0, CityRestock.Kept(CityFood.Meatballs, false, Day, PorridgeBurn, diet));
				Assert.Equal(0, CityRestock.Kept(CityFood.MarinatedGreens, false, Day, AspicBurn, diet, true));
			}
			Assert.Equal(0, CityRestock.Kept(CityFood.CookedMoose, false, Day, 1200f, CityFood.Diet.DeepNorthFeast, true));
			Assert.Equal(3, CityRestock.Kept(CityFood.CookedMoose, false, Day, 1200f, CityFood.Diet.DeepNorth, true));
		}

		/// <summary>
		/// Checks that the mages' chest has room for 3 days of each food for every Viking of the city who can be a mage,
		/// beside its wood, and that a Plains city's keeps none of it
		/// </summary>
		/// <param name="id">The kind of city (see CityKind.Id)</param>
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		[InlineData(3)]
		public void ChestHoldsEnoughForEveryMage(int id)
		{
			CityKind city = CityKind.ById(id);
			CityChests.Kept[] role = CityChests.RoleFrom(CityMageFood.Chest, city);
			int most = 0;
			foreach (CityProfessions.Role viking in CityKindTests.Fill(city))
			{
				most += ((!viking.Dvergr && CityGear.MayBeMage(viking.Profession)) ? 1 : 0);
			}
			Assert.True(most >= 3);
			foreach (string food in CityMageFood.FoodsOf(city))
			{
				CityChests.Kept kept = CityChests.KeptBy(role, Item(food));
				Assert.NotNull(kept);
				Assert.True(CityChests.Limit(role, kept, 24, 10) >= CityMageFood.Kept(food, most, Day, PorridgeBurn), food);
				Assert.Null(CityChests.KeptBy(CityChests.RoleFrom(CityMageFood.Chest), Item(food)));
			}
			Assert.Equal(200, CityChests.WoodShort(role, 0, out bool _));
			Assert.True((200 / 50) + (CityMageFood.FoodsOf(city).Length * CityMageFood.Slots) <= 24);
		}

		/// <summary>
		/// Checks that a new harbor's chest starts with wood and the mages' food, and a Plains city's with none of the food
		/// </summary>
		[Fact]
		public void StartsWithTheMagesFood()
		{
			CityStock.Chest chest = new CityStock.Chest { Role = CityMageFood.Chest };
			chest.Entries.AddRange(CityStock.Buildings["Cookhouse"][5]);
			Assert.Contains(CityStock.EntriesFor(CityKind.Mistlands, chest), (CityStock.Entry entry) => entry.Item == "Wood" && entry.Count == 50);
			Assert.Contains(CityStock.EntriesFor(CityKind.Mistlands, chest), (CityStock.Entry entry) => entry.Item == CityFood.SeekerAspic && entry.Count == CityMageFood.StartingAspic);
			Assert.Contains(CityStock.EntriesFor(CityKind.Mistlands, chest), (CityStock.Entry entry) => entry.Item == CityFood.Porridge && entry.Count == CityMageFood.StartingPorridge);
			Assert.DoesNotContain(CityStock.EntriesFor(CityKind.Plains, chest), (CityStock.Entry entry) => CityMageFood.Is(entry.Item));
		}
	}
}
