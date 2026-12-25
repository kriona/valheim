using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;
using Shift = VikingVillages.CityProfessions.Shift;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's goals its Smith crafts, where the new gear goes, when a city's Watch leaves its gear for
	/// later, how many vikings upgrade at once and what they leave in the chests
	/// </summary>
	public class SmithGearTests
	{
		/// <summary>
		/// Checks that only a new piece of gear is the Smith's to craft for the goal - an upgrade or a lining is left to the
		/// viking whose piece it is, and the rest isn't gear for a viking
		/// </summary>
		/// <param name="goal">The goal</param>
		/// <param name="quality">The quality it's to be at</param>
		/// <param name="expected">Whether it's a new piece of gear</param>
		[Theory]
		[InlineData("SwordIron", 1, true)]
		[InlineData("ArmorIronChest", 3, false)]
		[InlineData("", 1, false)]
		[InlineData(VillageLife.LiningGoalPrefix + "AxeIron", 1, false)]
		[InlineData(VillageLife.BuildGoalPrefix + "piece_workbench", 1, false)]
		[InlineData(VillageLife.ToolGoalPrefix + VillageLife.ScythePrefab, 1, false)]
		[InlineData(VillageLife.ButcherKnifePrefab, 1, false)]
		public void KnowsNewGearGoals(string goal, int quality, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsNewGearGoal(goal, quality));
		}

		/// <summary>
		/// Checks that each kind of new gear has a chest that keeps it for good, with room for one while it's empty
		/// </summary>
		/// <param name="role">The chest's role</param>
		/// <param name="prefab">The piece</param>
		/// <param name="group">The group its type puts it in</param>
		[Theory]
		[InlineData(CityDesigns.BarracksName + ":0", "SwordBlackmetal", (int)CityChests.Group.Weapons)]
		[InlineData(CityDesigns.BarracksName + ":0", "BowDraugrFang", (int)CityChests.Group.Weapons)]
		[InlineData(CityDesigns.BarracksName + ":0", "ShieldBlackmetal", (int)CityChests.Group.Weapons)]
		[InlineData(CityDesigns.BarracksName + ":0", "TrinketBlackStamina", (int)CityChests.Group.Weapons)]
		[InlineData("Weaver:2", "ArmorPaddedCuirass", (int)CityChests.Group.Clothes)]
		[InlineData("Weaver:2", "ArmorLoxLegs", (int)CityChests.Group.Clothes)]
		[InlineData("Weaver:2", "HelmetPadded", (int)CityChests.Group.Clothes)]
		public void KeepsNewGear(string role, string prefab, int group)
		{
			CityChests.Kept[] keeps = CityChests.RoleFrom(role);
			CityChests.Facts piece = new CityChests.Facts { Prefab = prefab, Group = (CityChests.Group)group, MaxStack = 1 };
			Assert.NotNull(keeps);
			Assert.False(CityChests.Misplaced(keeps, piece));
			Assert.True(CityChests.Room(keeps, piece, 24, 0, 0, 0) > 0);
			Assert.Equal(0, CityChests.Room(keeps, piece, 24, 24, 0, 0));
		}

		/// <summary>
		/// Checks that a black metal axe fits only among the Smithy's tools, which has no room for a third, so the Smith
		/// crafts none as a weapon while it holds its 2
		/// </summary>
		[Fact]
		public void HasNoRoomForAThirdAxe()
		{
			CityChests.Facts axe = new CityChests.Facts { Prefab = "AxeBlackMetal", Group = CityChests.Group.Weapons, MaxStack = 1 };
			CityChests.Kept[] smithy = CityChests.RoleFrom(CityHomes.SmithName + ":4");
			Assert.Equal(1, CityChests.Room(smithy, axe, 24, 1, 1, 0));
			Assert.Equal(0, CityChests.Room(smithy, axe, 24, 2, 2, 0));
			Assert.Equal(0, CityChests.Room(CityChests.RoleFrom(CityDesigns.BarracksName + ":0"), axe, 24, 0, 0, 0));
		}

		/// <summary>
		/// Checks that only the afternoon shift, free right before its watch, has to leave its gear for later toward the end
		/// of its free time, and that a viking at work isn't about to start
		/// </summary>
		/// <param name="shift">The shift</param>
		/// <param name="hour">The hour</param>
		/// <param name="expected">Whether its watch starts soon</param>
		[Theory]
		[InlineData((int)Shift.Afternoon, 8.5f, false)]
		[InlineData((int)Shift.Afternoon, 10f, true)]
		[InlineData((int)Shift.Afternoon, 12f, false)]
		[InlineData((int)Shift.Night, 15f, false)]
		[InlineData((int)Shift.Morning, 18f, false)]
		[InlineData((int)Shift.Morning, 21f, false)]
		public void KnowsWhenTheWatchIsNear(int shift, float hour, bool expected)
		{
			Assert.Equal(expected, CitySchedule.WorkStartsWithin(Profession.Watch, (Shift)shift, hour, VillageLife.GearWorkBeforeWatch));
		}

		/// <summary>
		/// Checks that a city has a viking upgrading its gear for every 25 it has, and a village only one however big
		/// </summary>
		/// <param name="city">Whether it's a city</param>
		/// <param name="vikings">How many vikings it has</param>
		/// <param name="expected">How many may upgrade at once</param>
		[Theory]
		[InlineData(true, 5, 1)]
		[InlineData(true, 25, 1)]
		[InlineData(true, 26, 2)]
		[InlineData(true, 63, 3)]
		[InlineData(false, 5, 1)]
		[InlineData(false, 63, 1)]
		public void LimitsUpgraders(bool city, int vikings, int expected)
		{
			Assert.Equal(expected, VillageLife.UpgradersAllowed(city, vikings));
		}

		/// <summary>
		/// Checks that work on gear leaves the city's reserve of a material alone, and that the city's goal doesn't,
		/// whether it's an upgrade, a new piece or a lining
		/// </summary>
		[Fact]
		public void LeavesTheReserveUnlessGoal()
		{
			string lining = VillageLife.LiningGoalPrefix + "SwordIron";
			Assert.Equal(20, VillageLife.ReserveFor("Iron", "", 1, "SwordIron", 2));
			Assert.Equal(20, VillageLife.ReserveFor("Iron", "SwordIron", 3, "SwordIron", 2));
			Assert.Equal(20, VillageLife.ReserveFor("Iron", lining, 1, "SwordIron", 1));
			Assert.Equal(0, VillageLife.ReserveFor("Iron", "SwordIron", 2, "SwordIron", 2));
			Assert.Equal(0, VillageLife.ReserveFor("Iron", "SwordIron", 1, "SwordIron", 1));
			Assert.Equal(0, VillageLife.ReserveFor("Iron", lining, 1, lining, 1));
			Assert.Equal(0, VillageLife.ReserveFor("LoxPelt", "", 1, "ArmorLoxChest", 2));
		}

		/// <summary>
		/// Checks that what a viking is crafting with is spoken for only until it carries it
		/// </summary>
		/// <param name="needed">How much it takes</param>
		/// <param name="carried">How much the viking carries for it</param>
		/// <param name="expected">How much is still spoken for</param>
		[Theory]
		[InlineData(10, 0, 10)]
		[InlineData(10, 4, 6)]
		[InlineData(10, 10, 0)]
		[InlineData(10, 14, 0)]
		public void CountsWhatIsLeftToTake(int needed, int carried, int expected)
		{
			Assert.Equal(expected, VillageLife.StillToTake(needed, carried));
		}
	}
}
