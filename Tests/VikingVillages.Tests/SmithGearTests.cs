using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;
using Shift = VikingVillages.CityProfessions.Shift;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests which of a city's goals its Smith crafts, where the new gear goes and when a city's Watch leaves its gear for
	/// later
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
	}
}
