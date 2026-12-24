using System.Collections.Generic;
using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests how the test log describes a village's progress toward its goals, which the triage scripts read
	/// </summary>
	public class GoalTallyTests
	{
		/// <summary>
		/// Makes a share from how many have something and how many are meant to
		/// </summary>
		/// <param name="has">How many have it</param>
		/// <param name="of">How many are meant to</param>
		/// <returns>The share</returns>
		private static GoalTally.Share ShareOf(int has, int of)
		{
			return(new GoalTally.Share { Has = has, Of = of });
		}

		/// <summary>
		/// Checks that a city's line gives every part in order
		/// </summary>
		[Fact]
		public void ACityGivesEveryPart()
		{
			GoalTally tally = new GoalTally { Wood = 1796, WoodWanted = 3900, Budget = 18245, Vikings = 62, Away = 4, Upgraded = 2, Goal = "ArmorLoxChest q2", Step = "Ready", GoalHours = 26.9 };
			tally.AddGear(1, 4);
			tally.AddGear(3, 3);
			tally.AddGear(1, 3);
			tally.Bought.Add(new KeyValuePair<string, GoalTally.Share>("belts", ShareOf(66, 66)));
			tally.Bought.Add(new KeyValuePair<string, GoalTally.Share>("wider pockets", ShareOf(33, 58)));
			SortedDictionary<string, string> waits = new SortedDictionary<string, string> { { "BuyWiderPockets", "the city is low on food; it waits" } };
			Assert.Equal("wood 1796 of 3900; gear at full quality 1 of 3, by quality q1 2, q3 1; upgraded 2; belts 66 of 66; wider pockets 33 of 58; coins to spend 18245; Vikings 62, away 4; goal ArmorLoxChest q2 for 26 hours, next Ready; waiting: BuyWiderPockets as the city is low on food, it waits", tally.Describe(waits));
		}

		/// <summary>
		/// Checks that a village with no gear, goal or wood target leaves those parts short
		/// </summary>
		[Fact]
		public void AVillageWithNothingYetStaysShort()
		{
			GoalTally tally = new GoalTally { Wood = 40, Vikings = 3 };
			Assert.Equal("wood 40; gear at full quality 0 of 0; upgraded 0; coins to spend 0; Vikings 3, away 0; goal none", tally.Describe(new SortedDictionary<string, string>()));
		}
	}
}
