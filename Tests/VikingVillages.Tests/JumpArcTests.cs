using UnityEngine;

namespace VikingVillages.Tests
{
	/// <summary>
	/// Tests the rules for where a viking can jump to - how high and low, how far out, how steep a landing and what a
	/// jump costs its paths
	/// </summary>
	public class JumpArcTests
	{
		/// <summary>
		/// Checks that a spot counts as within reach up to UpMost above the feet and DropMost below them
		/// </summary>
		/// <param name="rise">How far above the feet the spot lies</param>
		/// <param name="expected">Whether it's within reach</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(1.2f, true)]
		[InlineData(1.25f, false)]
		[InlineData(-1.8f, true)]
		[InlineData(-1.9f, false)]
		public void ReachesUpAndDown(float rise, bool expected)
		{
			Assert.Equal(expected, JumpArc.InReach(rise));
		}

		/// <summary>
		/// Checks that ground up to 50 degrees steep can be landed on, and steeper can't
		/// </summary>
		/// <param name="degrees">How steep the ground is</param>
		/// <param name="expected">Whether it can be landed on</param>
		[Theory]
		[InlineData(0f, true)]
		[InlineData(45f, true)]
		[InlineData(55f, false)]
		[InlineData(90f, false)]
		public void LandsOnlyOnGroundFlatEnough(float degrees, bool expected)
		{
			Assert.Equal(expected, JumpArc.FlatEnough(Mathf.Cos(degrees * Mathf.Deg2Rad)));
		}

		/// <summary>
		/// Checks that only the stone fence counts as one a jump never lands on top of, not a wood fence or a stone wall
		/// </summary>
		/// <param name="name">The piece's prefab name</param>
		/// <param name="expected">Whether it's the stone fence</param>
		[Theory]
		[InlineData("stone_fence", true)]
		[InlineData("wood_fence", false)]
		[InlineData("stone_wall_1x1", false)]
		[InlineData("stone_floor_2x2", false)]
		public void KnowsAStoneFence(string name, bool expected)
		{
			Assert.Equal(expected, JumpArc.StoneFenceName(name));
		}

		/// <summary>
		/// Checks that a viking on top of a stone fence jumps down toward where it's going first, then the village's open
		/// ground, then a spot that leads nowhere, and last into a field or pen it isn't going to - though a field with a
		/// way on through it still comes before a spot that leads nowhere
		/// </summary>
		[Fact]
		public void RanksTheWaysDownOffAFence()
		{
			int[] ranks = { VillageLife.FenceDownRank(true, false, false), VillageLife.FenceDownRank(false, true, false), VillageLife.FenceDownRank(false, false, false), VillageLife.FenceDownRank(false, false, true) };
			for (int i = 1; i < ranks.Length; i++)
			{
				Assert.True(ranks[i - 1] < ranks[i]);
			}
			Assert.Equal(ranks[0], VillageLife.FenceDownRank(true, false, true));
			Assert.Equal(ranks[1], VillageLife.FenceDownRank(false, true, true));
		}

		/// <summary>
		/// Checks that a spot takes a jump when it lies a step's rise or more above or below, or can't be walked to
		/// straight across the navmesh, and not when it's level and can
		/// </summary>
		/// <param name="rise">How far above the feet the spot lies</param>
		/// <param name="walks">Whether it can be walked to straight across the navmesh</param>
		/// <param name="expected">Whether it takes a jump</param>
		[Theory]
		[InlineData(0f, true, false)]
		[InlineData(0.2f, true, false)]
		[InlineData(0.3f, true, true)]
		[InlineData(-0.5f, true, true)]
		[InlineData(0f, false, true)]
		public void NeedsAJumpOnlyWhereItCantStep(float rise, bool walks, bool expected)
		{
			Assert.Equal(expected, JumpArc.NeedsJump(rise, walks));
		}

		/// <summary>
		/// Checks that a spot counts as ahead only out in front of the feet, not too near and not past the farthest a
		/// jump lands
		/// </summary>
		/// <param name="x">How far to the side the spot lies</param>
		/// <param name="z">How far ahead it lies</param>
		/// <param name="expected">Whether it counts as ahead</param>
		[Theory]
		[InlineData(0f, 1f, true)]
		[InlineData(0f, 0.3f, false)]
		[InlineData(0f, -1f, false)]
		[InlineData(0f, 2.7f, true)]
		[InlineData(0f, 2.8f, false)]
		[InlineData(2f, 0.5f, true)]
		public void LandsOutInFront(float x, float z, bool expected)
		{
			Vector3 feet = new Vector3(10f, 30f, 20f);
			Assert.Equal(expected, JumpArc.Ahead(feet, Vector3.forward, feet + new Vector3(x, 1f, z)));
		}

		/// <summary>
		/// Checks that the top of a jump clears the higher of its two ends
		/// </summary>
		[Fact]
		public void ClearsTheHigherEnd()
		{
			Assert.Equal(31.3f, JumpArc.Apex(30f, 31f), 3);
			Assert.Equal(31.3f, JumpArc.Apex(31f, 30f), 3);
		}

		/// <summary>
		/// Checks where a jump's feet are as it takes off, at its top and as it lands 1.8m lower and 2m out - carried
		/// across evenly and up as high as its push takes it
		/// </summary>
		/// <param name="at">How long after it takes off</param>
		/// <param name="along">How far out its feet are</param>
		/// <param name="rise">How far above where it took off they are</param>
		[Theory]
		[InlineData(0f, 0f, 0f)]
		[InlineData(0.5f, 0.8653f, 2.5f)]
		[InlineData(1.1557f, 2f, -1.8f)]
		public void CarriesTheFeetAlongTheJump(float at, float along, float rise)
		{
			Vector3 from = new Vector3(10f, 30f, 20f);
			Vector3 to = from + new Vector3(0f, -1.8f, 2f);
			Vector3 feet = JumpArc.ArcFeet(from, to, 10f, 20f, JumpArc.FlightTime(10f, 20f, -1.8f), at);
			Assert.Equal(from.x, feet.x, 2);
			Assert.Equal(from.y + rise, feet.y, 2);
			Assert.Equal(from.z + along, feet.z, 2);
		}

		/// <summary>
		/// Checks that a jump down 0.7m from just inside a doorway, rising 1.9m at its top, has its head over the bottom of
		/// the wall 2.9m above the floor while its body is still under it, though one rising only ArcClearance would fit
		/// </summary>
		[Fact]
		public void HitsTheWallOverADoorway()
		{
			Vector3 from = new Vector3(0f, 31.4f, -0.15f);
			Vector3 to = new Vector3(0f, 30.7f, 0.92f);
			float lintel = from.y + 2.9f;
			Vector3 feet = JumpArc.ArcFeet(from, to, 8.7f, 20f, JumpArc.FlightTime(8.7f, 20f, to.y - from.y), 0.3f);
			Assert.True(Mathf.Abs(feet.z) < JumpArc.BodyRadius);
			Assert.True(feet.y + JumpArc.BodyHeight > lintel);
			Assert.True(JumpArc.Apex(from.y, to.y) + JumpArc.BodyHeight < lintel);
		}

		/// <summary>
		/// Checks that a jump's link costs JumpCost meters of walking whatever its length, and never less than walking
		/// the same length
		/// </summary>
		/// <param name="length">How long the link is</param>
		[Theory]
		[InlineData(1f)]
		[InlineData(2f)]
		[InlineData(4f)]
		public void CostsTheSameWhateverItsLength(float length)
		{
			Assert.Equal(JumpArc.JumpCost, JumpArc.LinkCost(length) * length, 3);
		}

		/// <summary>
		/// Checks that a link longer than JumpCost costs no less than walking it
		/// </summary>
		[Fact]
		public void NeverCheaperThanWalking()
		{
			Assert.Equal(1f, JumpArc.LinkCost(20f), 3);
		}

		/// <summary>
		/// Checks that a jump is named up, down or across for the log by how far it rises
		/// </summary>
		[Fact]
		public void NamesTheWayItGoes()
		{
			Assert.Equal("up 0.8m", VillageLife.LedgeJumpWay(0.8f));
			Assert.Equal("down 1.5m", VillageLife.LedgeJumpWay(-1.5f));
			Assert.Equal("across", VillageLife.LedgeJumpWay(0.1f));
		}

		/// <summary>
		/// Checks that a landing is measured against a jump link's end along the jump and to its side, seen from above,
		/// and only to the side for a jump straight up or down
		/// </summary>
		[Fact]
		public void MeasuresALandingAgainstTheLinkEnd()
		{
			Vector3 start = new Vector3(0f, 0f, 0f);
			Vector3 end = new Vector3(2f, 0f, 0f);
			VillageLife.LandingAgainstEnd(start, end, new Vector3(7f, 1f, 1f), out float past, out float side);
			Assert.Equal(5f, past, 3);
			Assert.Equal(1f, side, 3);
			VillageLife.LandingAgainstEnd(start, end, new Vector3(0.5f, 0f, -2f), out past, out side);
			Assert.Equal(-1.5f, past, 3);
			Assert.Equal(2f, side, 3);
			VillageLife.LandingAgainstEnd(start, new Vector3(0f, 2f, 0f), new Vector3(0f, 2f, 3f), out past, out side);
			Assert.Equal(0f, past, 3);
			Assert.Equal(3f, side, 3);
		}

		/// <summary>
		/// Checks that a missed jump link's landing is named above or below its end first, then past or short of it, and
		/// otherwise to its side
		/// </summary>
		[Fact]
		public void NamesWhereAMissLanded()
		{
			Assert.Equal("above the end", VillageLife.LinkMissWhere(5f, 1f));
			Assert.Equal("below the end", VillageLife.LinkMissWhere(0f, -1f));
			Assert.Equal("past the far end", VillageLife.LinkMissWhere(5f, 0.2f));
			Assert.Equal("short of the end", VillageLife.LinkMissWhere(-2f, 0f));
			Assert.Equal("to the side of the end", VillageLife.LinkMissWhere(0.5f, 0f));
		}

		/// <summary>
		/// Checks that a jump's speed is told apart toward the spot it aims at and to the side, leaving out how fast it
		/// goes up, and that moving away from the spot shows as less than 0
		/// </summary>
		[Fact]
		public void TellsSpeedTowardTheSpotFromSideways()
		{
			Vector3 direction = new Vector3(0f, 0f, 1f);
			Assert.Equal("1.5m/s toward the spot and 2.0m/s to the side", VillageLife.SpeedToward(new Vector3(-2f, 5f, 1.5f), direction));
			Assert.Equal("-1.0m/s toward the spot and 0.0m/s to the side", VillageLife.SpeedToward(new Vector3(0f, 5f, -1f), direction));
		}

		/// <summary>
		/// Checks that a jumping viking counts as faster when it's thrown across the ground or up, and not as it slows
		/// against a wall, bounces back off one no faster, falls or stops falling
		/// </summary>
		[Fact]
		public void CountsOnlySpeedGainedAsThrown()
		{
			Assert.Equal(4f, VillageLife.SpeedGained(new Vector3(0f, 3f, 3f), new Vector3(0f, 2f, -7f)), 3);
			Assert.Equal(5f, VillageLife.SpeedGained(new Vector3(0f, -2f, 1f), new Vector3(0f, 5f, 1f)), 3);
			Assert.True(VillageLife.SpeedGained(new Vector3(0f, 3f, 2f), new Vector3(0f, 2f, 0f)) <= 0f);
			Assert.True(VillageLife.SpeedGained(new Vector3(0f, 3f, 2f), new Vector3(0f, 2f, -1f)) <= 0f);
			Assert.True(VillageLife.SpeedGained(new Vector3(0f, -3f, 2f), new Vector3(0f, -8f, 2f)) <= 0f);
			Assert.True(VillageLife.SpeedGained(new Vector3(0f, -8f, 2f), new Vector3(0f, 0f, 2f)) <= 0f);
		}

		/// <summary>
		/// Checks that the ground a jump takes off from falls in the band of its slope, each starting at its lower end
		/// </summary>
		/// <param name="slope">How steep the ground is, in degrees</param>
		/// <param name="expected">The band's name</param>
		[Theory]
		[InlineData(0f, "under 10 degrees")]
		[InlineData(10f, "10 to 20 degrees")]
		[InlineData(29.9f, "20 to 30 degrees")]
		[InlineData(30f, "30 degrees or more")]
		public void NamesTheSlopeTakenOffFrom(float slope, string expected)
		{
			Assert.Equal(expected, VillageLife.SlopeBand(slope));
		}

		/// <summary>
		/// Checks that a jump is in the air until it comes back down to the height it lands at - longer for a landing
		/// below, shorter for one above, and 0 for one higher than it gets
		/// </summary>
		/// <param name="rise">How far above where it's taken it lands</param>
		/// <param name="expected">How long it's in the air, in seconds</param>
		[Theory]
		[InlineData(0f, 1f)]
		[InlineData(1f, 0.8873f)]
		[InlineData(-1.8f, 1.1557f)]
		[InlineData(3f, 0f)]
		public void TimesAJumpToItsLanding(float rise, float expected)
		{
			Assert.Equal(expected, JumpArc.FlightTime(10f, 20f, rise), 3);
		}

		/// <summary>
		/// Checks that a jump aimed from level ground takes off moving just fast enough to come down where it aims, less
		/// its own push forward - moving back when that push alone would carry it past, and taking the push alone for a
		/// landing higher than it gets
		/// </summary>
		/// <param name="distance">How far away it lands</param>
		/// <param name="rise">How far above where it's taken it lands</param>
		/// <param name="forward">How fast its own push carries it forward</param>
		/// <param name="expected">How fast it moves toward where it lands as it takes off</param>
		[Theory]
		[InlineData(1.3f, 0f, 0f, 1.3f)]
		[InlineData(2f, 0f, 0.5f, 1.5f)]
		[InlineData(1.3f, 0f, 2f, -0.7f)]
		[InlineData(2f, -1.8f, 0f, 1.7305f)]
		[InlineData(1f, 3f, 1f, 0f)]
		public void AimsAJumpFromLevelGround(float distance, float rise, float forward, float expected)
		{
			Vector3 velocity = JumpArc.AimVelocity(Vector3.forward, distance, rise, Vector3.up, 10f, forward, 20f, 7f, out float needs);
			Assert.Equal(0f, velocity.x, 3);
			Assert.Equal(0f, velocity.y, 3);
			Assert.Equal(expected, velocity.z, 3);
			Assert.Equal(expected + forward, needs, 3);
		}

		/// <summary>
		/// Checks that a jump aimed from a slope moves along the ground as it takes off, and that the game's push then
		/// leaves it moving only toward where it aims, coming down there, whichever way the slope falls
		/// </summary>
		/// <param name="slope">How steep the ground is, in degrees</param>
		/// <param name="turn">Which way the slope falls, in degrees around from the way to where it lands</param>
		/// <param name="distance">How far away it lands</param>
		/// <param name="rise">How far above where it's taken it lands</param>
		[Theory]
		[InlineData(38f, 110f, 1.77f, 1.1f)]
		[InlineData(39f, 58f, 1.22f, 1.1f)]
		[InlineData(27f, 110f, 0.81f, 0.3f)]
		[InlineData(27f, -90f, 1.5f, 0f)]
		[InlineData(39f, 0f, 1.5f, -1.5f)]
		[InlineData(39f, 180f, 1.5f, 0.8f)]
		public void AimsAJumpFromASlope(float slope, float turn, float distance, float rise)
		{
			Vector3 ground = Ground(slope, turn);
			Vector3 velocity = JumpArc.AimVelocity(Vector3.forward, distance, rise, ground, 8.3f, 2.1f, 20f, 7f, out float needs);
			Assert.Equal(0f, Vector3.Dot(velocity, ground), 3);
			Vector3 launch = GameJump(velocity, ground, Vector3.forward, 8.3f, 2.1f);
			Assert.Equal(0f, launch.x, 2);
			Assert.Equal(needs, launch.z, 2);
			Assert.Equal(distance, launch.z * JumpArc.FlightTime(launch.y, 20f, rise), 2);
		}

		/// <summary>
		/// Checks that a viking against something nearly upright moves no faster up it than the game lets anyone climb, and
		/// no faster in all than it can move
		/// </summary>
		[Fact]
		public void HoldsAnAimedJumpToHowFastAVikingMoves()
		{
			Vector3 climbing = JumpArc.AimVelocity(Vector3.forward, 1.5f, 0f, Ground(84f, 90f), 8.3f, 2.1f, 20f, 7f, out float _);
			Assert.InRange(climbing.y, 0f, 3.001f);
			Vector3 slow = JumpArc.AimVelocity(Vector3.forward, 1.5f, 0f, Ground(39f, 90f), 8.3f, 2.1f, 20f, 1f, out float _);
			Assert.Equal(1f, slow.magnitude, 3);
		}

		/// <summary>
		/// Checks that someone counts as in the way of a jump 1.3 meters forward only when its body would meet theirs, on
		/// the way or where it lands
		/// </summary>
		/// <param name="x">How far to the side of the jump they stand</param>
		/// <param name="y">How far above where it takes off their feet are</param>
		/// <param name="z">How far along the jump they stand</param>
		/// <param name="tall">How tall they are</param>
		/// <param name="expected">Whether they're in the way</param>
		[Theory]
		[InlineData(0f, 0.3f, 1.3f, 1.85f, true)]
		[InlineData(0.2f, 0.2f, 1f, 1.85f, true)]
		[InlineData(0f, 0.3f, 2f, 1.85f, true)]
		[InlineData(0f, 0.3f, 2.3f, 1.85f, false)]
		[InlineData(0.95f, 0.2f, 0.7f, 1.85f, false)]
		[InlineData(0f, 0f, -0.8f, 1.85f, false)]
		[InlineData(0.8f, 0f, 0f, 1.85f, false)]
		[InlineData(0f, 4f, 1.3f, 1.85f, false)]
		[InlineData(0f, -3f, 1.3f, 1.85f, false)]
		public void FindsWhoAJumpWouldMeet(float x, float y, float z, float tall, bool expected)
		{
			Assert.Equal(expected, JumpArc.Meets(Vector3.zero, new Vector3(0f, 0.3f, 1.3f), 8.3f, 20f, 1.85f, 0.98f, new Vector3(x, y, z), tall));
		}

		/// <summary>
		/// Checks that a jump over something low, like a hen, passes above it, while landing on it meets it
		/// </summary>
		[Fact]
		public void JumpsOverSomethingLow()
		{
			Vector3 landing = new Vector3(0f, 0f, 2.2f);
			Assert.False(JumpArc.Meets(Vector3.zero, landing, 8.3f, 20f, 1.85f, 0.7f, new Vector3(0f, 0f, 1.1f), 0.5f));
			Assert.True(JumpArc.Meets(Vector3.zero, landing, 8.3f, 20f, 1.85f, 0.7f, landing, 0.5f));
		}

		/// <summary>
		/// Checks that no one is in the way of a jump to a spot higher than it gets
		/// </summary>
		[Fact]
		public void MeetsNoOneOnAJumpItCannotMake()
		{
			Assert.False(JumpArc.Meets(Vector3.zero, new Vector3(0f, 3f, 1f), 8.3f, 20f, 1.85f, 0.98f, new Vector3(0f, 3f, 1f), 1.85f));
		}

		/// <summary>
		/// Works out the way sloping ground faces
		/// </summary>
		/// <param name="slope">How steep it is, in degrees</param>
		/// <param name="turn">Which way it falls, in degrees around from forward</param>
		/// <returns>The way it faces, of length 1</returns>
		private static Vector3 Ground(float slope, float turn)
		{
			float tilt = slope * Mathf.Deg2Rad;
			float way = turn * Mathf.Deg2Rad;
			return(new Vector3(Mathf.Sin(tilt) * Mathf.Sin(way), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Cos(way)));
		}

		/// <summary>
		/// Works out how the game's jump sends off a creature with the stamina for it (see Character.Jump)
		/// </summary>
		/// <param name="velocity">How it's moving as it jumps</param>
		/// <param name="ground">The way the ground under it faces, of length 1</param>
		/// <param name="facing">The way it faces, level and of length 1</param>
		/// <param name="force">How hard its jump pushes</param>
		/// <param name="forward">How fast its jump pushes it forward</param>
		/// <returns>How it leaves the ground</returns>
		private static Vector3 GameJump(Vector3 velocity, Vector3 ground, Vector3 facing, float force, float forward)
		{
			Vector3 push = (ground + Vector3.up).normalized;
			float already = Vector3.Dot(push, velocity);
			if (already < force)
			{
				velocity += push * (force - already);
			}
			return(velocity + facing * forward);
		}
	}
}
