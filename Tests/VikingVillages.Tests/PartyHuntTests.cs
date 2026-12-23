namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests when a hunting party lets its prey go, and when only one of them leaves it to the rest (see
	/// VillageLife.NextPartyStep), and when the other vikings leave prey to its hunters (see VillageLife.LeavesPrey)
	/// </summary>
	public class PartyHuntTests
	{
		/// <summary>
		/// Checks that the others leave prey to those hunting it while it's after no one else, that prey after someone
		/// else or a piece is everyone's fight, and that prey that only runs is always left to them, whoever it runs from
		/// </summary>
		/// <param name="fightsBack">Whether the prey fights back</param>
		/// <param name="afterOther">Whether its AI is after someone who isn't hunting it</param>
		/// <param name="afterPiece">Whether it's after a piece</param>
		/// <param name="expected">True when they leave it</param>
		[Theory]
		[InlineData(true, false, false, true)]
		[InlineData(true, true, false, false)]
		[InlineData(true, false, true, false)]
		[InlineData(false, false, false, true)]
		[InlineData(false, true, false, true)]
		public void OthersLeavePreyToItsHunters(bool fightsBack, bool afterOther, bool afterPiece, bool expected)
		{
			Assert.Equal(expected, VillageLife.LeavesPrey(fightsBack, afterOther, afterPiece));
		}

		/// <summary>
		/// Checks that the party hunts on while the prey is within its reach, in the fight or before it
		/// </summary>
		/// <param name="fighting">Whether the party is fighting the prey already</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void HuntsPreyWithinReach(bool fighting)
		{
			Assert.Equal(VillageLife.PartyStep.Hunt, VillageLife.NextPartyStep(fighting, false, false, false, false));
			Assert.Equal(VillageLife.PartyStep.Hunt, VillageLife.NextPartyStep(fighting, false, false, true, false));
		}

		/// <summary>
		/// Checks that prey too far out breaks the party up, even while it's after one of them
		/// </summary>
		/// <param name="fighting">Whether the party is fighting the prey already</param>
		/// <param name="afterThem">Whether the prey is after one of the party</param>
		[Theory]
		[InlineData(false, false)]
		[InlineData(false, true)]
		[InlineData(true, false)]
		[InlineData(true, true)]
		public void BreaksUpWhenThePreyIsTooFar(bool fighting, bool afterThem)
		{
			Assert.Equal(VillageLife.PartyStep.BreakUp, VillageLife.NextPartyStep(fighting, true, false, afterThem, false));
		}

		/// <summary>
		/// Checks that prey on harder ground breaks the party up, unless it's after one of them
		/// </summary>
		/// <param name="fighting">Whether the party is fighting the prey already</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void LetsPreyGoOnHarderGroundUnlessItIsAfterThem(bool fighting)
		{
			Assert.Equal(VillageLife.PartyStep.BreakUp, VillageLife.NextPartyStep(fighting, false, true, false, false));
			Assert.Equal(VillageLife.PartyStep.Hunt, VillageLife.NextPartyStep(fighting, false, true, true, false));
		}

		/// <summary>
		/// Checks that prey out in deep water breaks the party up before the fight, and in it only has the viking who
		/// can't reach it drop out
		/// </summary>
		[Fact]
		public void LeavesPreyInDeepWaterToTheArchersInAFight()
		{
			Assert.Equal(VillageLife.PartyStep.BreakUp, VillageLife.NextPartyStep(false, false, false, false, true));
			Assert.Equal(VillageLife.PartyStep.DropOut, VillageLife.NextPartyStep(true, false, false, false, true));
			Assert.Equal(VillageLife.PartyStep.DropOut, VillageLife.NextPartyStep(true, false, true, true, true));
		}
	}
}
