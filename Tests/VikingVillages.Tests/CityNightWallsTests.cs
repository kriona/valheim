namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's vikings keeping inside the walls at night - leaving the monsters outside them alone from inside,
	/// and running in from a fight outside them
	/// </summary>
	public class CityNightWallsTests
	{
		/// <summary>
		/// Checks that a viking inside the walls on the ground leaves a monster outside them alone, while one up on the
		/// walls or outside them itself doesn't, and that a monster inside the walls is never left alone this way
		/// </summary>
		/// <param name="enemyOutside">Whether the monster is outside the walls at night</param>
		/// <param name="vikingOutside">Whether the viking is outside the walls too</param>
		/// <param name="vikingOnWalls">Whether the viking is up on the walls</param>
		/// <param name="expected">True when it leaves the monster alone</param>
		[Theory]
		[InlineData(true, false, false, true)]
		[InlineData(true, false, true, false)]
		[InlineData(true, true, false, false)]
		[InlineData(false, false, false, false)]
		[InlineData(false, true, false, false)]
		public void LeavesTheMonstersOutsideToTheWalls(bool enemyOutside, bool vikingOutside, bool vikingOnWalls, bool expected)
		{
			Assert.Equal(expected, VillageLife.LeavesOutsideAlone(enemyOutside, vikingOutside, vikingOnWalls));
		}

		/// <summary>
		/// Checks that a viking outside the walls at night runs in once it's after an enemy or was just hurt, and not
		/// otherwise, nor once it's inside or it's day
		/// </summary>
		/// <param name="shutOut">Whether it's outside the walls at night</param>
		/// <param name="hasTarget">Whether it's after an enemy</param>
		/// <param name="sinceHurt">Seconds since it was last hurt</param>
		/// <param name="expected">True when it runs in</param>
		[Theory]
		[InlineData(true, true, 100f, true)]
		[InlineData(true, false, 1f, true)]
		[InlineData(true, false, 100f, false)]
		[InlineData(false, true, 1f, false)]
		public void RunsInFromAFightOutside(bool shutOut, bool hasTarget, float sinceHurt, bool expected)
		{
			Assert.Equal(expected, VillageLife.RunsInAtNight(shutOut, hasTarget, sinceHurt));
		}
	}
}
