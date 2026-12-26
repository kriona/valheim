using Xunit;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests of archers meeting before they go in against a monster that throws vikings far, and of charging a weak one
	/// </summary>
	public class MeetTests
	{
		/// <summary>
		/// Checks that a monster is weak enough to charge at a third of its health and below, and not above
		/// </summary>
		/// <param name="health">Its health, of 1000</param>
		/// <param name="expected">Whether it's weak enough</param>
		[Theory]
		[InlineData(217f, true)]
		[InlineData(333f, true)]
		[InlineData(334f, false)]
		[InlineData(622f, false)]
		[InlineData(1000f, false)]
		public void WeakAtAThirdOfItsHealth(float health, bool expected)
		{
			Assert.Equal(expected, VillageLife.WeakEnough(health, 1000f));
		}

		/// <summary>
		/// Checks that a weak monster that throws vikings far is charged once enough are there, and by those charging
		/// already while they're no more than one short, but never by one alone
		/// </summary>
		/// <param name="weak">Whether it's weak</param>
		/// <param name="needed">How many it takes</param>
		/// <param name="gathered">How many are there</param>
		/// <param name="charging">Whether the viking is already charging it</param>
		/// <param name="expected">Whether it charges</param>
		[Theory]
		[InlineData(true, 3, 3, false, true)]
		[InlineData(true, 3, 6, false, true)]
		[InlineData(true, 3, 2, false, false)]
		[InlineData(true, 3, 2, true, true)]
		[InlineData(true, 4, 2, true, false)]
		[InlineData(true, 2, 1, true, false)]
		[InlineData(true, 1, 1, false, false)]
		[InlineData(true, 1, 2, false, true)]
		[InlineData(false, 3, 6, true, false)]
		public void ChargesAWeakFlingerTogether(bool weak, int needed, int gathered, bool charging, bool expected)
		{
			Assert.Equal(expected, VillageLife.ChargesFlinger(weak, needed, gathered, charging));
			string decision = VillageLife.ToughDecision(needed, gathered, 8, true, true, 8, charging, true, false, false, false, weak);
			Assert.Equal((expected ? VillageLife.ChargeDecision : VillageLife.ShotDecision), decision);
		}

		/// <summary>
		/// Checks that an archer waiting for the rest does so rather than hold the monster off or shoot it, keeping clear
		/// of it and counting as waiting on it - but charges a weak one enough are there for
		/// </summary>
		/// <param name="holder">Whether the viking could hold it off behind its shield</param>
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void WaitsForTheRestBeforeGoingIn(bool holder)
		{
			Assert.Equal(VillageLife.MeetDecision, VillageLife.ToughDecision(4, 1, 2, true, true, 8, false, true, holder, false, false, false, true));
			Assert.Equal(VillageLife.ChargeDecision, VillageLife.ToughDecision(3, 3, 3, true, true, 8, false, true, holder, false, false, true, true));
			Assert.True(VillageLife.KeepsClear(VillageLife.MeetDecision));
			Assert.True(VillageLife.WaitsOn(VillageLife.MeetDecision));
		}

		/// <summary>
		/// Checks that an archer starts waiting only with others to wait for, keeps waiting once it has, and never waits
		/// while it's going in
		/// </summary>
		/// <param name="goingIn">Whether it's going in</param>
		/// <param name="waiting">Whether it was already waiting</param>
		/// <param name="expects">Whether it has others to wait for</param>
		/// <param name="expected">Whether it waits</param>
		[Theory]
		[InlineData(false, false, false, false)]
		[InlineData(false, false, true, true)]
		[InlineData(false, true, false, true)]
		[InlineData(true, true, true, false)]
		[InlineData(true, false, true, false)]
		public void KeepsWaitingUntilItGoesIn(bool goingIn, bool waiting, bool expects, bool expected)
		{
			Assert.Equal(expected, VillageLife.Meets(goingIn, waiting, expects));
		}

		/// <summary>
		/// Checks that an archer has others to wait for when it was sent, when a fellow waits, or when enough are after
		/// the monster - and not when too few of them happen on it
		/// </summary>
		[Fact]
		public void ExpectsOthersOnlyWhenTheyreComing()
		{
			Assert.True(VillageLife.ExpectsOthers(true, false, 1, 4));
			Assert.True(VillageLife.ExpectsOthers(false, true, 1, 4));
			Assert.True(VillageLife.ExpectsOthers(false, false, 4, 4));
			Assert.False(VillageLife.ExpectsOthers(false, false, 3, 4));
		}

		/// <summary>
		/// Checks that an archer's walk to meet the rest starts its wait over each 5 meters nearer, and standing still or
		/// shifting about doesn't
		/// </summary>
		[Fact]
		public void WalkingThereIsntWaiting()
		{
			Assert.True(VillageLife.GotNearer(95f, 100f));
			Assert.False(VillageLife.GotNearer(96f, 100f));
			Assert.False(VillageLife.GotNearer(105f, 100f));
			Assert.True(VillageLife.KeepClearHeadway(false, false, false, false, true));
			Assert.False(VillageLife.KeepClearHeadway(false, false, false, false, false));
		}
	}
}
