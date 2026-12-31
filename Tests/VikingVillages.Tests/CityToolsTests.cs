using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the farm tools a city keeps for its Farmhouses (see CityTools)
	/// </summary>
	public class CityToolsTests
	{
		/// <summary>
		/// Checks how many of each farm tool a Farmhouse keeps, and that anything else isn't one
		/// </summary>
		[Fact]
		public void KeepsEachToolPerFarm()
		{
			Assert.Equal(4, CityTools.PerFarm(VillageLife.ScythePrefab));
			Assert.Equal(5, CityTools.PerFarm(VillageLife.CultivatorPrefab));
			Assert.Equal(1, CityTools.PerFarm(VillageLife.ButcherKnifePrefab));
			Assert.Equal(0, CityTools.PerFarm("Hammer"));
		}

		/// <summary>
		/// Checks that a city with two farms is short of a tool until it has what both Farmhouses keep - the scythes
		/// first - and short of nothing once it has them, tools carried by its vikings counted by the caller
		/// </summary>
		[Fact]
		public void FindsToolsShort()
		{
			Dictionary<string, int> held = new Dictionary<string, int>
			{
				{ VillageLife.ScythePrefab, 7 },
				{ VillageLife.CultivatorPrefab, 10 }
			};
			Assert.Equal(new List<string> { VillageLife.ScythePrefab, VillageLife.ButcherKnifePrefab }, CityTools.Short(held, 2));
			held[VillageLife.ScythePrefab] = 8;
			held[VillageLife.CultivatorPrefab] = 9;
			held[VillageLife.ButcherKnifePrefab] = 2;
			Assert.Equal(new List<string> { VillageLife.CultivatorPrefab }, CityTools.Short(held, 2));
			held[VillageLife.CultivatorPrefab] = 10;
			Assert.Empty(CityTools.Short(held, 2));
			Assert.Equal(new List<string> { VillageLife.ScythePrefab, VillageLife.CultivatorPrefab, VillageLife.ButcherKnifePrefab }, CityTools.Short(new Dictionary<string, int>(), 1));
		}

		/// <summary>
		/// Checks which farm tools each profession keeps through its workday - the Farmer a cultivator and a scythe, the
		/// Farm Guard a cultivator, and no one else any tool, the Weaver included
		/// </summary>
		[Fact]
		public void KeepsToolsByProfession()
		{
			Assert.True(CityTools.Keeps(CityProfessions.Profession.Farmer, VillageLife.CultivatorPrefab));
			Assert.True(CityTools.Keeps(CityProfessions.Profession.Farmer, VillageLife.ScythePrefab));
			Assert.True(CityTools.Keeps(CityProfessions.Profession.FarmGuard, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.Keeps(CityProfessions.Profession.FarmGuard, VillageLife.ScythePrefab));
			Assert.False(CityTools.Keeps(CityProfessions.Profession.Weaver, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.Keeps(CityProfessions.Profession.Weaver, VillageLife.ScythePrefab));
			foreach (CityProfessions.Profession profession in System.Enum.GetValues(typeof(CityProfessions.Profession)))
			{
				Assert.False(CityTools.Keeps(profession, VillageLife.ButcherKnifePrefab));
				Assert.False(CityTools.Keeps(profession, "Hammer"));
				if (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard)
				{
					Assert.False(CityTools.Keeps(profession, VillageLife.CultivatorPrefab));
					Assert.False(CityTools.Keeps(profession, VillageLife.ScythePrefab));
				}
			}
		}

		/// <summary>
		/// Checks that a Farmhouse keeps at least as many of each tool as the professions keeping one take, even with 2
		/// Farmers, a Farm Guard and a Weaver to each farm
		/// </summary>
		[Fact]
		public void AFarmhouseKeepsWhatItsKeepersTake()
		{
			CityProfessions.Profession[] keepers = { CityProfessions.Profession.Farmer, CityProfessions.Profession.Farmer, CityProfessions.Profession.FarmGuard, CityProfessions.Profession.Weaver };
			foreach (string tool in CityTools.Tools)
			{
				int kept = 0;
				foreach (CityProfessions.Profession keeper in keepers)
				{
					kept += (CityTools.Keeps(keeper, tool) ? 1 : 0);
				}
				Assert.True(kept <= CityTools.PerFarm(tool), tool);
			}
		}

		/// <summary>
		/// Checks that only a profession that neither keeps a scythe or cultivator nor is the Weaver leaves the chests'
		/// set-aside ones to those they're kept for, and that no other tool is held back
		/// </summary>
		[Fact]
		public void HoldsBackFarmToolsFromThoseTheyArentKeptFor()
		{
			Assert.True(CityTools.HeldBackFor(CityProfessions.Profession.Hunter, VillageLife.CultivatorPrefab));
			Assert.True(CityTools.HeldBackFor(CityProfessions.Profession.Woodcutter, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Farmer, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.FarmGuard, VillageLife.CultivatorPrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Weaver, VillageLife.CultivatorPrefab));
			Assert.True(CityTools.HeldBackFor(CityProfessions.Profession.Hunter, VillageLife.ScythePrefab));
			Assert.True(CityTools.HeldBackFor(CityProfessions.Profession.Adventurer, VillageLife.ScythePrefab));
			Assert.True(CityTools.HeldBackFor(CityProfessions.Profession.FarmGuard, VillageLife.ScythePrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Farmer, VillageLife.ScythePrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Weaver, VillageLife.ScythePrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Hunter, VillageLife.ButcherKnifePrefab));
			Assert.False(CityTools.HeldBackFor(CityProfessions.Profession.Hunter, "Hammer"));
		}

		/// <summary>
		/// Checks how many scythes or cultivators are set aside - one for each keeper without one and one per Farmhouse
		/// for the Weaver less any it holds - so with every keeper holding theirs, a city with two farms leaves just the
		/// extra one of each Farmhouse to anyone else
		/// </summary>
		[Theory]
		[InlineData(0, true, 0, 2, 2)]
		[InlineData(0, true, 1, 2, 1)]
		[InlineData(0, true, 2, 2, 0)]
		[InlineData(0, true, 3, 2, 0)]
		[InlineData(2, true, 0, 2, 4)]
		[InlineData(4, true, 1, 2, 5)]
		[InlineData(2, false, 0, 2, 2)]
		[InlineData(0, false, 0, 2, 0)]
		public void SetsFarmToolsAsideForTheirKeepers(int keepersWithout, bool weaver, int weaverHolds, int farms, int expected)
		{
			Assert.Equal(expected, CityTools.Reserved(VillageLife.ScythePrefab, keepersWithout, weaver, weaverHolds, farms));
			Assert.Equal(expected, CityTools.Reserved(VillageLife.CultivatorPrefab, keepersWithout, weaver, weaverHolds, farms));
			Assert.Equal(0, CityTools.Reserved(VillageLife.ButcherKnifePrefab, keepersWithout, weaver, weaverHolds, farms));
		}

		/// <summary>
		/// Checks that each Farmhouse's extra scythe and cultivator are left to anyone else once the Farmers, Farm Guards
		/// and Weaver have theirs - and only those
		/// </summary>
		[Fact]
		public void LeavesOnlyTheExtraToolsToOthers()
		{
			const int farms = 2;
			// Four Farmers each keeping a scythe, and the Weaver holding none
			int scythesInChests = CityTools.ScythesPerFarm * farms - 4;
			int scythesSetAside = CityTools.Reserved(VillageLife.ScythePrefab, 0, true, 0, farms);
			Assert.Equal(farms, scythesInChests - scythesSetAside);
			// Four Farmers and two Farm Guards each keeping a cultivator, and the Weaver holding one for its flax
			int cultivatorsInChests = CityTools.CultivatorsPerFarm * farms - 7;
			int cultivatorsSetAside = CityTools.Reserved(VillageLife.CultivatorPrefab, 0, true, 1, farms);
			Assert.Equal(farms, cultivatorsInChests - cultivatorsSetAside);
		}

		/// <summary>
		/// Checks that the chests' tools are all set aside while they hold no more than are set aside, and never when none
		/// are
		/// </summary>
		[Theory]
		[InlineData(0, 0, false)]
		[InlineData(3, 0, false)]
		[InlineData(0, 1, true)]
		[InlineData(1, 1, true)]
		[InlineData(2, 1, false)]
		[InlineData(2, 2, true)]
		[InlineData(3, 2, false)]
		public void LeavesToolsToKeepersWithoutOne(int inChests, int reserved, bool expected)
		{
			Assert.Equal(expected, CityTools.LeftToKeepers(inChests, reserved));
		}

		/// <summary>
		/// Counts hammers, hoes and axes the way CityTools.SmithyCraft takes them
		/// </summary>
		/// <param name="hammers">How many hammers</param>
		/// <param name="hoes">How many hoes</param>
		/// <param name="axes">How many axes</param>
		/// <returns>The count, by prefab name</returns>
		private static Dictionary<string, int> SmithyCount(int hammers, int hoes, int axes)
		{
			return(new Dictionary<string, int> { { VikingHammers.Prefab, hammers }, { VillageLife.HoePrefab, hoes }, { CityTools.AxePrefab, axes } });
		}

		/// <summary>
		/// Checks that the Smith makes a hammer, then a hoe, then an axe, while the city has fewer than the Smithy keeps,
		/// counting those on their way back to a chest
		/// </summary>
		/// <param name="hammers">The hammers in the chests</param>
		/// <param name="hoes">The hoes in the chests</param>
		/// <param name="axes">The axes in the Smithy's chest</param>
		/// <param name="hammersBack">The hammers vikings bring back</param>
		/// <param name="hoesBack">The hoes vikings bring back</param>
		/// <param name="axesBack">The axes vikings bring back or have on a quest</param>
		/// <param name="expected">What the Smith makes, or null</param>
		[Theory]
		[InlineData(2, 2, 2, 0, 0, 0, null)]
		[InlineData(1, 1, 1, 0, 0, 0, VikingHammers.Prefab)]
		[InlineData(2, 1, 1, 0, 0, 0, VillageLife.HoePrefab)]
		[InlineData(2, 1, 2, 0, 1, 0, null)]
		[InlineData(1, 2, 2, 1, 0, 0, null)]
		[InlineData(0, 2, 2, 1, 0, 0, VikingHammers.Prefab)]
		[InlineData(3, 0, 2, 0, 2, 0, null)]
		[InlineData(2, 2, 1, 0, 0, 0, CityTools.AxePrefab)]
		[InlineData(2, 2, 1, 0, 0, 1, null)]
		[InlineData(2, 2, 0, 0, 0, 1, CityTools.AxePrefab)]
		public void MakesWhatTheSmithyIsShortOf(int hammers, int hoes, int axes, int hammersBack, int hoesBack, int axesBack, string expected)
		{
			Assert.Equal(expected, CityTools.SmithyCraft(SmithyCount(hammers, hoes, axes), SmithyCount(hammersBack, hoesBack, axesBack), (string tool) => 2, (string tool) => true));
		}

		/// <summary>
		/// Checks that a tool the city can't make is passed over for the next, one it isn't short of is never asked about,
		/// and none is made without room in the chest past those coming back
		/// </summary>
		[Fact]
		public void MakesOnlyWhatItCanAndHasRoomFor()
		{
			Dictionary<string, int> none = new Dictionary<string, int>();
			Assert.Equal(VillageLife.HoePrefab, CityTools.SmithyCraft(none, none, (string tool) => 2, (string tool) => tool != VikingHammers.Prefab));
			Assert.Null(CityTools.SmithyCraft(none, none, (string tool) => 2, (string tool) => false));
			Assert.Null(CityTools.SmithyCraft(none, none, (string tool) => 0, (string tool) => true));
			Assert.Null(CityTools.SmithyCraft(none, SmithyCount(1, 1, 1), (string tool) => 1, (string tool) => true));
			List<string> asked = new List<string>();
			CityTools.SmithyCraft(SmithyCount(2, 0, 2), none, (string tool) => 2, (string tool) =>
			{
				asked.Add(tool);
				return(false);
			});
			Assert.Equal(new List<string> { VillageLife.HoePrefab }, asked);
		}

		/// <summary>
		/// Checks that a hoe always comes back to a chest, and a hammer or axe only when it's carried for one, since a
		/// viking keeps the hammer it works with and an axe it wields
		/// </summary>
		[Fact]
		public void CountsToolsComingBack()
		{
			Assert.True(CityTools.ComesBack(VillageLife.HoePrefab, false));
			Assert.True(CityTools.ComesBack(VillageLife.HoePrefab, true));
			Assert.False(CityTools.ComesBack(VikingHammers.Prefab, false));
			Assert.True(CityTools.ComesBack(VikingHammers.Prefab, true));
			Assert.False(CityTools.ComesBack(CityTools.AxePrefab, false));
			Assert.True(CityTools.ComesBack(CityTools.AxePrefab, true));
		}

		/// <summary>
		/// Checks that the Smithy's chest keeps its tools from being taken up as gear, while the same axe in another chest
		/// and other gear in the Smithy's can be
		/// </summary>
		/// <param name="role">The name of the chest's role</param>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="expected">Whether the chest keeps it as a tool</param>
		[Theory]
		[InlineData(CityTools.SmithyChest, CityTools.AxePrefab, true)]
		[InlineData(CityTools.SmithyChest, CityTools.PickaxePrefab, true)]
		[InlineData(CityTools.SmithyChest, VillageLife.ButcherKnifePrefab, true)]
		[InlineData(CityTools.SmithyChest, "SwordBlackmetal", false)]
		[InlineData(CityTools.SmithyChest, "HelmetCelebration", false)]
		[InlineData(CityTools.SmithyChest, null, false)]
		[InlineData(CityHomes.SmithName + ":1", CityTools.AxePrefab, false)]
		[InlineData("", CityTools.AxePrefab, false)]
		[InlineData(CityChests.ToolChest, HarborFishing.Rod, true)]
		[InlineData(CityChests.ToolChest, Kriona.Vikings.VikingGear.HookPrefab, true)]
		[InlineData("", Kriona.Vikings.VikingGear.HookPrefab, true)]
		public void KeepsTheSmithysToolsFromBeingTakenUp(string role, string prefab, bool expected)
		{
			Assert.Equal(expected, CityTools.KeptAsTool(role, prefab));
		}

		/// <summary>
		/// Checks that everything the Smithy's chest keeps by name past what the Weaver Shop's misc chest does - caps,
		/// tankards and food - counts as a tool, so one added to the chest is kept from being taken up too
		/// </summary>
		[Fact]
		public void EveryToolTheSmithysChestNamesIsKept()
		{
			CityChests.Kept[] misc = CityChests.RoleFrom(CityHomes.WeaverName + ":5");
			List<string> tools = new List<string>();
			foreach (CityChests.Kept kept in CityChests.RoleFrom(CityTools.SmithyChest))
			{
				if (kept.Item != null && !System.Array.Exists(misc, (CityChests.Kept other) => other.Item == kept.Item))
				{
					tools.Add(kept.Item);
				}
			}
			Assert.Equal(7, tools.Count);
			Assert.All(tools, (string tool) => Assert.True(CityTools.KeptAsTool(CityTools.SmithyChest, tool), tool));
		}

		/// <summary>
		/// Checks that the tools a city's viking works with are the city's, but an axe it wields is its own
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="carried">Whether the viking carries it rather than owns it</param>
		/// <param name="expected">Whether it's the city's</param>
		[Theory]
		[InlineData(VikingHammers.Prefab, false, true)]
		[InlineData(VillageLife.ScythePrefab, false, true)]
		[InlineData(VillageLife.CultivatorPrefab, true, true)]
		[InlineData(CityTools.PickaxePrefab, false, true)]
		[InlineData(CityTools.AxePrefab, true, true)]
		[InlineData(CityTools.AxePrefab, false, false)]
		[InlineData("SwordIron", true, false)]
		[InlineData(Kriona.Vikings.VikingGear.HookPrefab, true, true)]
		[InlineData(null, false, false)]
		public void KnowsTheCitysTools(string prefab, bool carried, bool expected)
		{
			Assert.Equal(expected, CityTools.IsCitys(prefab, carried));
		}

		/// <summary>
		/// Checks that the Smithy's chest takes each hammer, hoe and axe it keeps and no more
		/// </summary>
		[Fact]
		public void SmithyChestTakesItsTools()
		{
			CityChests.Kept[] smithy = CityChests.RoleFrom(CityTools.SmithyChest);
			foreach (string tool in CityTools.SmithyTools)
			{
				CityChests.Facts facts = new CityChests.Facts { Prefab = tool, MaxStack = 1 };
				Assert.Equal(2, CityTools.SmithyKeeps(tool));
				Assert.Equal(CityTools.SmithyKeeps(tool), CityChests.Room(smithy, facts, 24, 0, 0, 0));
				Assert.Equal(0, CityChests.Room(smithy, facts, 24, 2, CityTools.SmithyKeeps(tool), 0));
			}
			Assert.Equal(0, CityTools.SmithyKeeps(VillageLife.ScythePrefab));
		}
	}
}
