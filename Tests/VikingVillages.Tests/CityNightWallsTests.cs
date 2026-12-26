using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests a city's vikings keeping inside the walls at night - leaving the monsters outside them alone from inside,
	/// and running in from a fight outside them
	/// </summary>
	public class CityNightWallsTests
	{
		/// <summary>
		/// Checks that a viking inside the walls that isn't on watch up on them leaves a monster outside them alone however
		/// near it is, that one on watch up there takes on only a monster that comes near and keeps it a little farther,
		/// that one outside the walls itself doesn't leave it alone, and that a monster inside them never is this way
		/// </summary>
		/// <param name="enemyOutside">Whether the monster is outside the walls at night</param>
		/// <param name="vikingOutside">Whether the viking is outside the walls too</param>
		/// <param name="watchesOnWalls">Whether the viking is on watch up on the walls</param>
		/// <param name="distance">How far the monster is, in meters</param>
		/// <param name="held">Whether the viking is already after it</param>
		/// <param name="expected">True when it leaves the monster alone</param>
		[Theory]
		[InlineData(true, false, false, 10f, false, true)]
		[InlineData(true, false, false, 10f, true, true)]
		[InlineData(true, false, true, 20f, false, false)]
		[InlineData(true, false, true, 30f, false, false)]
		[InlineData(true, false, true, 31f, false, true)]
		[InlineData(true, false, true, 45f, false, true)]
		[InlineData(true, false, true, 32f, true, false)]
		[InlineData(true, false, true, 36f, true, true)]
		[InlineData(true, true, false, 45f, false, false)]
		[InlineData(false, false, false, 45f, false, false)]
		[InlineData(false, false, true, 45f, true, false)]
		[InlineData(false, true, false, 45f, false, false)]
		public void LeavesTheMonstersOutsideToTheWatch(bool enemyOutside, bool vikingOutside, bool watchesOnWalls, float distance, bool held, bool expected)
		{
			Assert.Equal(expected, VillageLife.LeavesOutsideAlone(enemyOutside, vikingOutside, watchesOnWalls, distance, held));
		}

		/// <summary>
		/// Checks that a viking on watch up on the walls takes on a monster before it's in bowshot, and keeps one it took on
		/// past where it would take it on
		/// </summary>
		[Fact]
		public void TheWatchIsReadyBeforeBowshot()
		{
			Assert.True(VillageLife.WallWatchTake > Kriona.Vikings.VikingCore.RangedAttackRange);
			Assert.True(VillageLife.WallWatchKeep > VillageLife.WallWatchTake);
		}

		/// <summary>
		/// Checks that a viking outside the walls at night runs in once it's after an enemy or was just hurt, and not
		/// otherwise, nor once it's inside or it's day, nor while it's a Farm Guard guarding a Farmer outside
		/// </summary>
		/// <param name="shutOut">Whether it's outside the walls at night</param>
		/// <param name="hasTarget">Whether it's after an enemy</param>
		/// <param name="sinceHurt">Seconds since it was last hurt</param>
		/// <param name="guarding">Whether it's a Farm Guard guarding a Farmer outside</param>
		/// <param name="expected">True when it runs in</param>
		[Theory]
		[InlineData(true, true, 100f, false, true)]
		[InlineData(true, false, 1f, false, true)]
		[InlineData(true, false, 100f, false, false)]
		[InlineData(false, true, 1f, false, false)]
		[InlineData(true, true, 1f, true, false)]
		public void RunsInFromAFightOutside(bool shutOut, bool hasTarget, float sinceHurt, bool guarding, bool expected)
		{
			Assert.Equal(expected, VillageLife.RunsInAtNight(shutOut, hasTarget, sinceHurt, guarding));
		}

		/// <summary>
		/// Checks that a viking kept outside moves away from any enemy that's after it, and from others only when they're
		/// nearer than it keeps - farther off for one that shoots and for a viking running from danger
		/// </summary>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <param name="runs">Whether the viking is running from danger, or is an NPC viking</param>
		/// <param name="expected">True when it moves away</param>
		[Theory]
		[InlineData(28f, true, false, false, true)]
		[InlineData(28f, false, true, true, false)]
		[InlineData(12f, false, false, false, false)]
		[InlineData(4f, false, false, false, true)]
		[InlineData(12f, false, true, false, true)]
		[InlineData(12f, false, false, true, true)]
		public void MovesAwayFromAnEnemyOutside(float distance, bool afterIt, bool shoots, bool runs, bool expected)
		{
			Assert.Equal(expected, VillageLife.MovesAway(distance, afterIt, shoots, runs));
		}

		/// <summary>
		/// Checks that a viking running from danger leaves its place at a shut gate for an enemy close by, and from farther
		/// off for one that's after it or shoots
		/// </summary>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="afterIt">Whether the enemy is after the viking</param>
		/// <param name="shoots">Whether the enemy shoots or throws</param>
		/// <param name="expected">True when it leaves</param>
		[Theory]
		[InlineData(15f, false, false, false)]
		[InlineData(9f, false, false, true)]
		[InlineData(15f, true, false, true)]
		[InlineData(15f, false, true, true)]
		[InlineData(25f, true, true, false)]
		public void LeavesAShutGateForAnEnemyComing(float distance, bool afterIt, bool shoots, bool expected)
		{
			Assert.Equal(expected, VillageLife.LeavesGateCall(distance, afterIt, shoots));
		}

		/// <summary>
		/// Checks that a viking inside the walls at night takes loot only to chests inside them, while one still outside, one
		/// working late in the fields, and any by day or in a raid take it to the chests outside too
		/// </summary>
		/// <param name="cityNight">Whether it's night at its city, outside a raid</param>
		/// <param name="outside">Whether it's outside the walls</param>
		/// <param name="lateOutside">Whether it's working late in the fields</param>
		/// <param name="expected">True when it keeps to the chests inside</param>
		[Theory]
		[InlineData(true, false, false, true)]
		[InlineData(true, true, false, false)]
		[InlineData(true, false, true, false)]
		[InlineData(true, true, true, false)]
		[InlineData(false, false, false, false)]
		[InlineData(false, true, false, false)]
		public void KeepsLootInsideTheWallsAtNight(bool cityNight, bool outside, bool lateOutside, bool expected)
		{
			Assert.Equal(expected, VillageLife.KeepsLootInside(cityNight, outside, lateOutside));
		}

		/// <summary>
		/// Checks that an enemy blocks a viking's way in while it's near the way to where the viking calls from, and not
		/// off to the side of it, behind the viking or by another gate
		/// </summary>
		[Fact]
		public void EnemiesOnTheWayInBlockIt()
		{
			Vector2 here = new Vector2(0f, 100f);
			Vector2 call = new Vector2(0f, 51f);
			Assert.True(VillageLife.BlocksWayIn(here, call, new Vector2(0f, 45f)));
			Assert.True(VillageLife.BlocksWayIn(here, call, new Vector2(15f, 75f)));
			Assert.False(VillageLife.BlocksWayIn(here, call, new Vector2(25f, 51f)));
			Assert.False(VillageLife.BlocksWayIn(here, call, new Vector2(0f, 125f)));
			Assert.False(VillageLife.BlocksWayIn(here, call, new Vector2(60f, 0f)));
		}

		/// <summary>
		/// Checks that a viking inside the walls lets go of an enemy outside them it's after, but keeps one it doesn't
		/// leave alone, one close enough to be hitting it at the gateway, and one while it was just hurt
		/// </summary>
		/// <param name="leftOutside">Whether it leaves the enemy alone as outside the walls</param>
		/// <param name="distance">How far the enemy is, in meters</param>
		/// <param name="sinceHurt">Seconds since it was last hurt</param>
		/// <param name="expected">True when it lets go of the enemy</param>
		[Theory]
		[InlineData(true, 100f, 100f, true)]
		[InlineData(true, 7f, 100f, true)]
		[InlineData(false, 100f, 100f, false)]
		[InlineData(true, 3f, 100f, false)]
		[InlineData(true, 100f, 1f, false)]
		public void LetsGoOfAnEnemyOutside(bool leftOutside, float distance, float sinceHurt, bool expected)
		{
			Assert.Equal(expected, VillageLife.DropsOutsideTarget(leftOutside, distance, sinceHurt));
		}

		/// <summary>
		/// Checks that a viking running in through a gateway in the walls' line only counts as far enough in once it's
		/// RunInDepth inside the line
		/// </summary>
		/// <param name="y">How far north of the city's middle it stands, with the line's north side at 40m</param>
		/// <param name="expected">True when it's far enough in</param>
		[Theory]
		[InlineData(40f, false)]
		[InlineData(39f, false)]
		[InlineData(36.5f, true)]
		[InlineData(0f, true)]
		[InlineData(41f, false)]
		public void RunsInClearOfTheGateway(float y, bool expected)
		{
			CityLayout.Box line = new CityLayout.Box { Min = new Vector2(-50f, -40f), Max = new Vector2(50f, 40f) };
			Assert.Equal(expected, CityGates.InsideBy(line, new Vector2(0f, y), VillageLife.RunInDepth));
		}
	}
}
