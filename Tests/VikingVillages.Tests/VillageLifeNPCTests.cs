namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules an NPC viking's village life goes by - how long a PC viking leaves a chore to an NPC viking,
	/// when an NPC viking running from an enemy is caught, and what keeps one woken by danger up
	/// </summary>
	public class VillageLifeNPCTests
	{
		/// <summary>
		/// Checks that a PC viking leaves a chore it keeps finding to an NPC viking until DeferLimit has passed since it
		/// first found it, then takes it on
		/// </summary>
		[Fact]
		public void LeavesAChoreForAWhile()
		{
			float first = -1f;
			float last = -1f;
			Assert.True(VillageLife.Defers(ref first, ref last, 100f));
			Assert.Equal(100f, first, 3);
			Assert.True(VillageLife.Defers(ref first, ref last, 105f));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.DeferLimit - 1f));
			Assert.False(VillageLife.Defers(ref first, ref last, 100f + VillageLife.DeferLimit + 1f));
			Assert.Equal(100f, first, 3);
		}

		/// <summary>
		/// Checks that a chore that went unseen for longer than DeferGap starts its wait over
		/// </summary>
		[Fact]
		public void StartsOverAfterAGap()
		{
			float first = 100f;
			float last = 100f;
			float later = 100f + VillageLife.DeferGap + 1f;
			Assert.True(VillageLife.Defers(ref first, ref last, later));
			Assert.Equal(later, first, 3);
			Assert.Equal(later, last, 3);
		}

		/// <summary>
		/// Checks when an NPC viking trying to get away is caught - always when it can't get away with the enemy close,
		/// and otherwise only when it was hit while getting less than CornerGain farther in CornerTime
		/// </summary>
		/// <param name="hit">Whether it was hit</param>
		/// <param name="stuck">Whether it can't get away</param>
		/// <param name="gained">How much farther it got</param>
		/// <param name="trying">How long it has tried</param>
		/// <param name="expected">True when it's caught</param>
		[Theory]
		[InlineData(false, true, 5f, 0f, true)]
		[InlineData(true, false, 0f, 3f, true)]
		[InlineData(true, false, 0.5f, 4f, true)]
		[InlineData(true, false, 2f, 3f, false)]
		[InlineData(true, false, 0f, 1f, false)]
		[InlineData(false, false, 0f, 5f, false)]
		public void KnowsWhenCaught(bool hit, bool stuck, float gained, float trying, bool expected)
		{
			Assert.Equal(expected, VillageLife.IsCaught(hit, stuck, gained, trying));
		}

		/// <summary>
		/// Checks which creature near the village keeps an NPC viking woken by danger up - in a city only one inside its
		/// walls, even a threat outside them, and elsewhere only a threat
		/// </summary>
		/// <param name="city">Whether the village is a city</param>
		/// <param name="insideWalls">Whether the creature is inside the city's walls</param>
		/// <param name="threat">Whether the creature is a threat</param>
		/// <param name="expected">True when it keeps the viking up</param>
		[Theory]
		[InlineData(true, true, false, true)]
		[InlineData(true, false, true, false)]
		[InlineData(true, false, false, false)]
		[InlineData(false, false, true, true)]
		[InlineData(false, false, false, false)]
		public void KeepsUpOnlyForDanger(bool city, bool insideWalls, bool threat, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsUp(city, insideWalls, threat));
		}

		/// <summary>
		/// Checks that a PC viking holds off slaughtering for a busy butcher knife until the wait's limit, found busy
		/// at checks further apart than the NPC chores' gap, and starts the wait over once it's gone unseen for its gap
		/// </summary>
		[Fact]
		public void WaitsForTheButcherKnifeUpToItsLimit()
		{
			float first = -1f;
			float last = -1f;
			Assert.True(VillageLife.Defers(ref first, ref last, 100f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit / 2f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.True(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit - 1f, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			Assert.False(VillageLife.Defers(ref first, ref last, 100f + VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
			float later = last + VillageLife.KnifeWaitGap + 1f;
			Assert.True(VillageLife.Defers(ref first, ref last, later, VillageLife.KnifeWaitLimit, VillageLife.KnifeWaitGap));
		}
	}
}
