using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the meads a harbor's Brewer makes and where what they take comes from (see CityBrewing, CityChests.MistlandsRoles
	/// and CityNeeds)
	/// </summary>
	public class HarborBrewingTests
	{
		/// <summary>
		/// The chests of a Brewery that keep what its meads take, their bases and the meads, by their roles' names
		/// </summary>
		private const string HoneyChest = "Brewery:0";
		private const string IngredientsChest = "Brewery:1";
		private const string MeadsChest = "Brewery:3";

		/// <summary>
		/// Makes an item to check a chest's room for
		/// </summary>
		/// <param name="prefab">Its prefab name</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>The item</returns>
		private static CityChests.Facts Item(string prefab, int maxStack = 50)
		{
			return(new CityChests.Facts { Prefab = prefab, MaxStack = maxStack });
		}

		/// <summary>
		/// Works out the most of an item a chest of 24 slots keeps by its name
		/// </summary>
		/// <param name="role">The chest's role's name</param>
		/// <param name="harbor">Whether it's a harbor's</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="maxStack">How many make a stack</param>
		/// <returns>How many, 0 when it doesn't keep it</returns>
		private static int Limit(string role, bool harbor, string prefab, int maxStack = 50)
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(role, (harbor ? CityKind.Mistlands : CityKind.Plains));
			CityChests.Kept kept = CityChests.KeptBy(keeps, Item(prefab, maxStack));
			return((kept != null) ? CityChests.Limit(keeps, kept, 24, maxStack) : 0);
		}

		/// <summary>
		/// Checks that a harbor's Brewer makes and delivers major healing mead in place of medium, and no poison resistance
		/// mead, and a Plains city's no major healing mead
		/// </summary>
		[Fact]
		public void MakesMajorHealingMead()
		{
			Assert.Equal(new[] { "MeadHealthMajor", "MeadStaminaMedium" }, CityWorkOrders.Makes(CityProfessions.Profession.Brewer, CityKind.Mistlands));
			Assert.Equal(new[] { "MeadHealthMedium", "MeadStaminaMedium", "MeadPoisonResist" }, CityWorkOrders.Makes(CityProfessions.Profession.Brewer, CityKind.Plains));
			Assert.Equal(new[] { "MeadStaminaMedium", "MeadHealthMajor" }, CityDeliveries.Delivers(CityProfessions.Profession.Brewer, CityKind.Mistlands));
			Assert.Equal(new[] { "MeadStaminaMedium", "MeadHealthMedium" }, CityDeliveries.Delivers(CityProfessions.Profession.Brewer));
			Assert.Equal(CityProfessions.Profession.Brewer, CityWorkOrders.Deliverer("MeadHealthMajor"));
			Assert.Equal("MeadBaseHealthMajor", CityBrewing.BaseOf("MeadHealthMajor"));
		}

		/// <summary>
		/// Checks that every mead is made by one kind of city or the other, and that a new harbor's fermenters start with
		/// the bases of its own 2
		/// </summary>
		[Fact]
		public void StartsWithItsOwnBases()
		{
			foreach (string mead in CityBrewing.Meads)
			{
				Assert.True(System.Array.Exists(CityKind.All, (CityKind city) => System.Array.IndexOf(CityBrewing.MadeIn(city), mead) >= 0), mead);
			}
			Assert.Equal("MeadBaseHealthMajor", CityBrewing.StartBase(0, CityKind.Mistlands));
			Assert.Equal("MeadBaseStaminaMedium", CityBrewing.StartBase(1, CityKind.Mistlands));
			Assert.Equal("MeadBaseHealthMajor", CityBrewing.StartBase(2, CityKind.Mistlands));
			Assert.Equal("MeadBaseStaminaMedium", CityBrewing.StartBase(3, CityKind.Mistlands));
		}

		/// <summary>
		/// Checks that a harbor's Brewery keeps major healing mead where a Plains city's keeps medium, with the 20 poison
		/// resistance meads its Merchants buy, and that every place they're delivered to keeps it too
		/// </summary>
		[Fact]
		public void KeepsMajorHealingMead()
		{
			Assert.Equal(110, Limit(MeadsChest, true, "MeadHealthMajor", 10));
			Assert.Equal(110, Limit(MeadsChest, true, "MeadStaminaMedium", 10));
			Assert.Equal(CityBrewing.PoisonMeadKept, Limit(MeadsChest, true, CityBrewing.PoisonMead, 10));
			Assert.Equal(0, Limit(MeadsChest, true, "MeadHealthMedium", 10));
			Assert.Equal(0, Limit(MeadsChest, false, "MeadHealthMajor", 10));
			Dictionary<string, bool> kept = new Dictionary<string, bool>();
			foreach (string role in CityDeliveries.Destinations)
			{
				string building = role.Substring(0, role.IndexOf(':'));
				kept[building] = ((kept.TryGetValue(building, out bool already) && already) || Limit(role, true, "MeadHealthMajor", 10) > 0);
			}
			foreach (KeyValuePair<string, bool> building in kept)
			{
				Assert.True(building.Value, building.Key);
			}
		}

		/// <summary>
		/// Checks that a harbor's Brewery keeps what its meads take, the royal jelly and blood clots up to what the harbor
		/// keeps in all, a stack of dandelions for the Midsummer Crowns, and none of what only a Plains city's meads take
		/// </summary>
		[Fact]
		public void KeepsItsOwnIngredients()
		{
			Assert.Equal(600, Limit(HoneyChest, true, MistlandsSupplies.Honey));
			Assert.Equal(200, Limit(IngredientsChest, true, HarborMines.RoyalJelly));
			Assert.Equal(50, Limit(IngredientsChest, true, HarborMines.BloodClot));
			Assert.Equal(350, Limit(IngredientsChest, true, "MushroomYellow"));
			Assert.Equal(50, Limit(IngredientsChest, true, CityCrafts.CrownIngredient));
			foreach (string plains in new[] { "Raspberry", "Bloodbag", "Thistle", ResourceBook.NeckTail })
			{
				Assert.Equal(0, Limit(HoneyChest, true, plains));
				Assert.Equal(0, Limit(IngredientsChest, true, plains));
			}
		}

		/// <summary>
		/// Checks that a new harbor's Brewery starts with its own ingredients and meads, in chests that keep them, with
		/// enough royal jelly and blood clots that it isn't low on either
		/// </summary>
		[Fact]
		public void StartsWithItsOwnIngredients()
		{
			Dictionary<string, int> stacks = new Dictionary<string, int>();
			for (int i = 0; i < CityStock.Buildings["Brewery"].Length; i++)
			{
				CityStock.Chest chest = new CityStock.Chest { Role = CityChests.RoleName("Brewery", i) };
				chest.Entries.AddRange(CityStock.Buildings["Brewery"][i]);
				foreach (CityStock.Entry entry in CityStock.EntriesFor(CityKind.Mistlands, chest))
				{
					if (entry.Stacks)
					{
						stacks[entry.Item] = entry.Count;
						Assert.True(Limit(chest.Role, true, entry.Item, 10) > 0, chest.Role + " " + entry.Item);
					}
				}
			}
			foreach (string item in new[] { MistlandsSupplies.Honey, HarborMines.BloodClot, "MushroomYellow", CityCrafts.CrownIngredient, "MeadStaminaMedium", "MeadHealthMajor", CityBrewing.PoisonMead })
			{
				Assert.Equal(1, stacks[item]);
			}
			Assert.Equal(2, stacks[HarborMines.RoyalJelly]);
			foreach (string plains in new[] { "Raspberry", "Bloodbag", "MeadHealthMedium" })
			{
				Assert.False(stacks.ContainsKey(plains), plains);
			}
			HarborMines.Wanted((string item) => stacks[item] * 50, out bool low);
			Assert.False(low);
		}

		/// <summary>
		/// Checks that the harbor's quests go for the bases of its own meads, and a Plains city's for its own
		/// </summary>
		[Fact]
		public void WantsItsOwnBases()
		{
			List<string> harbor = CityNeeds.Crafts(CityKind.Mistlands, new VillageHoldings()).ConvertAll((KeyValuePair<string, int> wanted) => wanted.Key);
			Assert.Contains("MeadBaseHealthMajor", harbor);
			Assert.Contains("MeadBaseStaminaMedium", harbor);
			Assert.DoesNotContain("MeadBaseHealthMedium", harbor);
			Assert.DoesNotContain("MeadBasePoisonResist", harbor);
			List<string> plains = CityNeeds.Crafts(CityKind.Plains, new VillageHoldings()).ConvertAll((KeyValuePair<string, int> wanted) => wanted.Key);
			Assert.Contains("MeadBaseHealthMedium", plains);
			Assert.Contains("MeadBasePoisonResist", plains);
			Assert.DoesNotContain("MeadBaseHealthMajor", plains);
		}

		/// <summary>
		/// Checks that a quest from the Mistlands or easier brings home the major healing mead's own ingredients
		/// </summary>
		/// <param name="ingredient">The ingredient's prefab name</param>
		[Theory]
		[InlineData(HarborMines.RoyalJelly)]
		[InlineData(HarborMines.BloodClot)]
		public void QuestsBringItsIngredients(string ingredient)
		{
			ResourceBook book = new ResourceBook();
			book.AddQuests();
			Assert.Contains(book.SourcesOf(ingredient), (ResourceSource source) => source.Kind == SourceKind.Quest && source.MinBiome <= ResourceBook.Mistlands);
		}

		/// <summary>
		/// Checks that a harbor's Foragers go for cloudberries only with under 3 batches of stamina mead's worth, counting
		/// those on their way home, and a Plains city's whenever there's room for a haul
		/// </summary>
		[Fact]
		public void ForagesCloudberriesOnlyWhenLow()
		{
			CityLedger ledger = new CityLedger { Diet = CityFood.Diet.MistlandsFeast };
			ledger.Kept[CityFood.Cloudberry] = 1200;
			ledger.Stored[CityFood.Cloudberry] = CityNeeds.CloudberriesLow;
			Assert.Empty(CityNeeds.Forage(ledger));
			ledger.Stored[CityFood.Cloudberry] = CityNeeds.CloudberriesLow - 1;
			Assert.Equal(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(CityFood.Cloudberry, 1171) }, CityNeeds.Forage(ledger));
			ledger.OnTheWay[CityFood.Cloudberry] = 100;
			Assert.Empty(CityNeeds.Forage(ledger));
			ledger.Diet = CityFood.Diet.Feast;
			Assert.Single(CityNeeds.Forage(ledger));
		}

		/// <summary>
		/// Checks that the Brewer leaves the royal jelly the feasts' and mages' food still takes, by whole crafts, and none
		/// once their chests are full
		/// </summary>
		/// <param name="porridge">How much porridge is still to be made</param>
		/// <param name="aspic">How much seeker aspic is still to be made</param>
		/// <param name="left">How much jelly is left, at 2 a porridge and 2 for every 2 aspics</param>
		[Theory]
		[InlineData(0, 0, 0)]
		[InlineData(5, 0, 10)]
		[InlineData(0, 4, 4)]
		[InlineData(0, 5, 6)]
		[InlineData(18, 15, 52)]
		[InlineData(-3, -2, 0)]
		public void LeavesTheChefTheirJelly(int porridge, int aspic, int left)
		{
			Assert.Equal(left, CityMageFood.LeftByBrewer(porridge, 2, aspic, 2, 2));
		}
	}
}
