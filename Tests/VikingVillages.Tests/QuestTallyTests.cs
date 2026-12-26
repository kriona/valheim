using Xunit;
using Profession = VikingVillages.CityProfessions.Profession;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests what the log says of who can't go on a quest passed over (see QuestTally), and whose professions it counts
	/// </summary>
	public class QuestTallyTests
	{
		/// <summary>
		/// Checks that the reasons add up with those fit to go, each counted together, and none is said for no one
		/// </summary>
		[Fact]
		public void SaysWhyTheRestCantGo()
		{
			QuestTally tally = new QuestTally((ZDO zdo) => true);
			tally.Out("on quests", 2);
			tally.Out("standing in as Farmer", 1);
			tally.Out("too hurt", 0);
			tally.Out("on quests", 1);
			Assert.Equal("1 of the 5 whose professions go on it fit to go - 3 on quests, 1 standing in as Farmer", tally.Describe(1, true));
			Assert.Equal("0 of its 4 fit to go - 3 on quests, 1 standing in as Farmer", tally.Describe(0, false));
		}

		/// <summary>
		/// Checks that a viking who doesn't go on the quest isn't counted
		/// </summary>
		[Fact]
		public void LeavesOutThoseWhoDontGoOnIt()
		{
			QuestTally tally = new QuestTally((ZDO zdo) => false);
			tally.Out((ZDO)null, "too hurt");
			Assert.Equal("1 of the 1 whose professions go on it fit to go", tally.Describe(1, true));
		}

		/// <summary>
		/// Checks that a quest is meant for those of its professions, whatever they stand in for, and for those who stand in
		/// for or took up one of them, and no one else
		/// </summary>
		[Fact]
		public void MiningIsMeantForAdventurers()
		{
			Assert.True(CityQuests.MeantFor(QuestKind.MineSilver, Profession.Adventurer, Profession.Adventurer, Profession.None));
			Assert.True(CityQuests.MeantFor(QuestKind.MineSilver, Profession.Adventurer, Profession.Farmer, Profession.None));
			Assert.True(CityQuests.MeantFor(QuestKind.MineSilver, Profession.Baker, Profession.Adventurer, Profession.None));
			Assert.True(CityQuests.MeantFor(QuestKind.MineSilver, Profession.Hunter, Profession.Hunter, Profession.Adventurer));
			Assert.False(CityQuests.MeantFor(QuestKind.MineSilver, Profession.Hunter, Profession.Hunter, Profession.None));
		}

		/// <summary>
		/// Checks that everyone who goes on a quest is among those it's meant for, whatever they work at and take up
		/// </summary>
		[Fact]
		public void EveryoneWhoGoesIsMeantToGo()
		{
			foreach (QuestKind kind in System.Enum.GetValues<QuestKind>())
			{
				foreach (Profession works in System.Enum.GetValues<Profession>())
				{
					foreach (Profession day in System.Enum.GetValues<Profession>())
					{
						foreach (bool low in new[] { false, true })
						{
							if (CityQuests.Goes(kind, works, day, low) || CityQuests.Goes(kind, works, day, low, true))
							{
								Assert.True(CityQuests.MeantFor(kind, Profession.None, works, day), kind + ", " + works + ", " + day);
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// Checks that an Adventurer kept from mining is said to stand in for another, or to do the food work they took up
		/// </summary>
		[Fact]
		public void SaysWhatWorkKeepsThem()
		{
			Assert.False(CityQuests.Goes(QuestKind.MineSilver, Profession.Farmer, Profession.None, false));
			Assert.Equal("standing in as Farmer", CityQuests.WhyNot(QuestKind.MineSilver, Profession.Farmer, Profession.None));
			Assert.False(CityQuests.Goes(QuestKind.MineSilver, Profession.Adventurer, Profession.Hunter, true));
			Assert.Equal("on food work as Hunter", CityQuests.WhyNot(QuestKind.MineSilver, Profession.Adventurer, Profession.Hunter));
		}
	}
}
